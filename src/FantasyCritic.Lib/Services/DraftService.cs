using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Discord;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Interfaces;
using Serilog;

namespace FantasyCritic.Lib.Services;

public class DraftService
{
    private static readonly ILogger _logger = Log.ForContext<DraftService>();

    private readonly IFantasyCriticRepo _fantasyCriticRepo;
    private readonly ICombinedDataRepo _combinedDataRepo;
    private readonly IClock _clock;
    private readonly GameAcquisitionService _gameAcquisitionService;
    private readonly PublisherService _publisherService;
    private readonly GameSearchingService _gameSearchingService;
    private readonly DiscordPushService _discordPushService;

    public DraftService(GameAcquisitionService gameAcquisitionService, PublisherService publisherService,
        IFantasyCriticRepo fantasyCriticRepo, ICombinedDataRepo combinedDataRepo, GameSearchingService gameSearchingService, IClock clock,
        DiscordPushService discordPushService)
    {
        _fantasyCriticRepo = fantasyCriticRepo;
        _combinedDataRepo = combinedDataRepo;
        _clock = clock;
        _publisherService = publisherService;
        _gameAcquisitionService = gameAcquisitionService;
        _gameSearchingService = gameSearchingService;
        _discordPushService = discordPushService;
    }

    public async Task<StartDraftResult> StartDraft(LeagueYear leagueYear)
    {
        if (leagueYear.PendingDraft is null)
        {
            throw new Exception($"No pending draft found for league: {leagueYear.Key}");
        }

        await _fantasyCriticRepo.StartDraft(leagueYear, leagueYear.PendingDraft);
        var updatedLeagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(leagueYear.League.LeagueID, leagueYear.Year);
        var autoDraftResult = await AutoDraftForLeague(updatedLeagueYear, 0, 0);
        var draftComplete = await CompleteDraft(autoDraftResult.UpdatedLeagueYear);
        return new StartDraftResult(autoDraftResult, draftComplete);
    }

    public async Task<bool> SetDraftPause(LeagueYear leagueYear, bool pause)
    {
        if (leagueYear.ActiveDraft is null)
        {
            throw new Exception($"No active draft found for league: {leagueYear.Key}");
        }
        await _fantasyCriticRepo.SetDraftPause(leagueYear, leagueYear.ActiveDraft, pause);
        if (pause)
        {
            return false;
        }

        var updatedLeagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(leagueYear.League.LeagueID, leagueYear.Year);
        return await RunAutoDraftAndCheckIfComplete(updatedLeagueYear);
    }

    public async Task<Result<StartDraftResult>> UndoLastDraftAction(LeagueYear leagueYear)
    {
        if (leagueYear.ActiveDraft is null)
        {
            throw new Exception($"No active draft found for league: {leagueYear.Key}");
        }

        if (!leagueYear.ActiveDraft.PlayStatus.PlayStarted || leagueYear.ActiveDraft.PlayStatus.DraftFinished)
        {
            return Result.Failure<StartDraftResult>("Cannot undo a draft action when the draft is not active.");
        }

        var draftStatus = DraftFunctions.GetDraftStatus(leagueYear, _clock.GetToday());
        if (draftStatus?.PreviousPick is null)
        {
            return Result.Failure<StartDraftResult>("There is nothing to undo.");
        }
        var previousPick = draftStatus.PreviousPick;

        if (previousPick.Skipped)
        {
            var slotType = previousPick.CounterPick ? "counter pick" : "standard game";
            var publisherName = previousPick.Publisher.GetPublisherAndUserDisplayName();
            var description = $"Undid skip for {publisherName}, round {previousPick.RoundNumber} ({slotType}).";
            var action = new LeagueAction(previousPick.Publisher, _clock.GetCurrentInstant(), "Draft Skip Undone", description, managerAction: true);
            await _fantasyCriticRepo.RemoveDraftPickSkip(leagueYear.ActiveDraft, previousPick.Publisher, previousPick.CounterPick, previousPick.RoundNumber, action);
        }
        else
        {
            var publisherGamesForDraft = leagueYear.Publishers
                .SelectMany(x => x.PublisherGames.Where(g => g.DraftID == leagueYear.ActiveDraft.DraftID))
                .ToList();

            if (!publisherGamesForDraft.Any())
            {
                return Result.Failure<StartDraftResult>("Cannot undo a draft pick when no games have been drafted yet.");
            }

            var counterPicks = publisherGamesForDraft.Where(x => x.CounterPick).ToList();
            PublisherGame publisherGameToUndo = counterPicks.Any()
                ? counterPicks.MaxBy(x => x.OverallPickNumber)!
                : publisherGamesForDraft.MaxBy(x => x.OverallPickNumber)!;

            var publisher = leagueYear.Publishers.Single(x => x.PublisherID == publisherGameToUndo.PublisherID);
            await _publisherService.UndoDraftPick(leagueYear, publisher, publisherGameToUndo);
        }

        var updatedLeagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(leagueYear.League.LeagueID, leagueYear.Year);
        return Result.Success(new StartDraftResult(new AutoDraftResult(updatedLeagueYear, 0, 0), false));
    }

    public async Task<Result<StartDraftResult>> SkipCurrentDraftPick(LeagueYear leagueYear)
    {
        if (leagueYear.ActiveDraft is null)
        {
            throw new Exception($"No active draft found for league: {leagueYear.Key}");
        }

        var draftStatus = DraftFunctions.GetDraftStatus(leagueYear, _clock.GetToday());
        if (draftStatus is null)
        {
            //Nobody left in the draft has a slot they can fill, such as when the last player's slot closed while it was their turn.
            //There is no pick to skip, so save the remaining auto skips and finish the draft.
            var finalAutoDraftResult = await AutoDraftForLeague(leagueYear, 0, 0);
            var finalDraftComplete = await CompleteDraft(finalAutoDraftResult.UpdatedLeagueYear);
            return Result.Success(new StartDraftResult(finalAutoDraftResult, finalDraftComplete));
        }

        var nextPick = draftStatus.NextPick;
        bool alreadySkipped = nextPick.Publisher.DraftInfos
            .Where(i => i.DraftID == leagueYear.ActiveDraft.DraftID)
            .SelectMany(i => i.PickSkips)
            .Any(s => s.CounterPick == nextPick.CounterPick && s.PickNumber == nextPick.RoundNumber);

        if (alreadySkipped)
        {
            return Result.Failure<StartDraftResult>("That turn has already been skipped.");
        }

        var slotType = nextPick.CounterPick ? "counter pick" : "standard game";
        var publisherName = nextPick.Publisher.GetPublisherAndUserDisplayName();
        var description = $"{publisherName} was skipped for round {nextPick.RoundNumber} ({slotType}).";
        var action = new LeagueAction(nextPick.Publisher, _clock.GetCurrentInstant(), "Draft Pick Skipped", description, managerAction: true);

        await _fantasyCriticRepo.AddDraftPickSkip(leagueYear.ActiveDraft, nextPick.Publisher, nextPick.CounterPick, nextPick.RoundNumber, isManualSkip: true, action);

        var updatedLeagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(leagueYear.League.LeagueID, leagueYear.Year);
        var autoDraftResult = await AutoDraftForLeague(updatedLeagueYear, 0, 0);
        var draftComplete = await CompleteDraft(autoDraftResult.UpdatedLeagueYear);
        return Result.Success(new StartDraftResult(autoDraftResult, draftComplete));
    }

    public async Task<Result> SetDraftOrder(LeagueYear leagueYear, Guid draftID, DraftOrderType draftOrderType, IReadOnlyList<KeyValuePair<Publisher, int>> draftPositions)
    {
        var draft = leagueYear.Drafts.SingleOrDefault(d => d.DraftID == draftID);
        if (draft is null)
        {
            return Result.Failure("Draft not found.");
        }

        int publishersCount = leagueYear.Publishers.Count;
        if (publishersCount != draftPositions.Count)
        {
            return Result.Failure("Not setting all publishers.");
        }

        var requiredNumbers = Enumerable.Range(1, publishersCount).ToList();
        var requestedDraftNumbers = draftPositions.Select(x => x.Value);
        bool allRequiredPresent = new HashSet<int>(requiredNumbers).SetEquals(requestedDraftNumbers);
        if (!allRequiredPresent)
        {
            return Result.Failure("Some of the positions are not valid.");
        }

        string draftOrderDescription = string.Join("\n", draftPositions.Select(x => $"• {x.Value}: {x.Key.GetPublisherAndUserDisplayName()}"));
        string actionDescription = $"{draftOrderType.ActionDescription} \n {draftOrderDescription}";
        LeagueManagerAction draftSetAction = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), "Set Draft Order", actionDescription);
        await _discordPushService.SendLeagueActionMessage(draftSetAction);

        await _fantasyCriticRepo.SetDraftOrder(draftPositions, draft, draftSetAction);
        return Result.Success();
    }

    public async Task<DraftResult> DraftGame(ClaimGameDomainRequest request, LeagueDraft draft, bool managerAction, bool allowIneligibleSlot)
    {
        //A slot can close while the draft is waiting on a player, so there may be skips that haven't been saved yet.
        //They must be saved before this pick, or this pick would be counted as the skipped player's turn.
        var draftStatus = DraftFunctions.GetDraftStatus(request.LeagueYear, _clock.GetToday());
        if (draftStatus is not null)
        {
            await PersistAutoSkips(draft, draftStatus.PicksToSkip);
        }

        var result = await _gameAcquisitionService.ClaimGame(request, managerAction, draft.DraftID, allowIneligibleSlot);
        int standardGamesAdded = 0;
        if (result.Success && !request.CounterPick)
        {
            standardGamesAdded = 1;
        }
        int counterPicksAdded = 0;
        if (result.Success && request.CounterPick)
        {
            counterPicksAdded = 1;
        }

        var autoDraftResult = await AutoDraftForLeague(request.LeagueYear, standardGamesAdded, counterPicksAdded);
        var draftComplete = await CompleteDraft(autoDraftResult.UpdatedLeagueYear);
        return new DraftResult(result, autoDraftResult, draftComplete);
    }

    public async Task<bool> RunAutoDraftAndCheckIfComplete(LeagueYear leagueYear)
    {
        if (leagueYear.ActiveDraft is null)
        {
            return false;
        }

        var autoDraftResult = await AutoDraftForLeague(leagueYear, 0, 0);
        var draftComplete = await CompleteDraft(autoDraftResult.UpdatedLeagueYear);
        return draftComplete;
    }

    private async Task<AutoDraftResult> AutoDraftForLeague(LeagueYear leagueYear, int standardGamesAdded, int counterPicksAdded)
    {
        int depth = 0;
        while (true)
        {
            _logger.Debug($"Autodrafting for league: {leagueYear.League} at depth: {depth}");
            var currentDate = _clock.GetToday();
            var updatedLeagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(leagueYear.League.LeagueID, leagueYear.Year);
            var draftStatus = DraftFunctions.GetDraftStatus(updatedLeagueYear, currentDate);
            if (draftStatus is null)
            {
                var trailingSkips = DraftFunctions.GetTrailingPicksToSkip(updatedLeagueYear, currentDate);
                if (trailingSkips.Any())
                {
                    await PersistAutoSkips(updatedLeagueYear.ActiveDraft!, trailingSkips);
                    depth++;
                    continue;
                }

                return new AutoDraftResult(updatedLeagueYear, standardGamesAdded, counterPicksAdded);
            }

            var nextPublisher = draftStatus.NextDraftPublisher;

            if (draftStatus.DraftPhase.Equals(DraftPhase.Complete))
            {
                return new AutoDraftResult(updatedLeagueYear, standardGamesAdded, counterPicksAdded);
            }

            // Auto-skip publishers who have no open slots (e.g. filled via bids between drafts).
            if (draftStatus.PicksToSkip.Any())
            {
                await PersistAutoSkips(updatedLeagueYear.ActiveDraft!, draftStatus.PicksToSkip);
                depth++;
                continue;
            }

            if (nextPublisher.AutoDraftMode.Equals(AutoDraftMode.Off))
            {
                return new AutoDraftResult(updatedLeagueYear, standardGamesAdded, counterPicksAdded);
            }

            if (draftStatus.DraftPhase.Equals(DraftPhase.StandardGames))
            {
                var publisherWatchList = await _publisherService.GetQueuedGames(nextPublisher);
                var availableGames = await _gameSearchingService.GetTopAvailableGames(updatedLeagueYear, nextPublisher);
                var availableGamesEligibleInRemainingSlots = new List<PossibleMasterGameYear>();
                var openSlots = nextPublisher.GetPublisherSlots(updatedLeagueYear).Where(x => !x.CounterPick && x.PublisherGame is null).ToList();
                var openSlotsThatCanBeFilled = openSlots.Where(x => updatedLeagueYear.SlotCanBeFilled(x.LeagueSlot, currentDate)).ToList();
                foreach (var availableGame in availableGames)
                {
                    foreach (var slot in openSlotsThatCanBeFilled)
                    {
                        var eligibilityFactors = updatedLeagueYear.GetEligibilityFactorsForMasterGame(availableGame.MasterGame.MasterGame, currentDate);
                        var claimErrors = SlotEligibilityFunctions.GetClaimErrorsForSlot(slot, eligibilityFactors);
                        if (!claimErrors.Any())
                        {
                            availableGamesEligibleInRemainingSlots.Add(availableGame);
                            break;
                        }
                    }
                }

                var watchlistGames = publisherWatchList.OrderBy(x => x.Rank).Select(x => x.MasterGame);
                var gamesToTake = (nextPublisher.AutoDraftSettings.OnlyDraftFromWatchlist
                    ? watchlistGames
                    : watchlistGames.Concat(availableGamesEligibleInRemainingSlots.Select(x => x.MasterGame.MasterGame))).ToList();

                bool addedAGame = false;
                foreach (var possibleGame in gamesToTake)
                {
                    var request = new ClaimGameDomainRequest(ClaimType.Drafting, updatedLeagueYear, nextPublisher, possibleGame.GameName, false, false, false, true,
                        possibleGame, draftStatus.RoundNumber, draftStatus.OverallPickNumber);
                    var autoDraftResult = await _gameAcquisitionService.ClaimGame(request, false, draftStatus.Draft.DraftID, false);
                    if (autoDraftResult.Success)
                    {
                        standardGamesAdded++;
                        addedAGame = true;
                        break;
                    }
                }

                if (!addedAGame)
                {
                    return new AutoDraftResult(updatedLeagueYear, standardGamesAdded, counterPicksAdded);
                }
            }
            else if (draftStatus.DraftPhase.Equals(DraftPhase.CounterPicks))
            {
                if (nextPublisher.AutoDraftMode.Equals(AutoDraftMode.StandardGamesOnly))
                {
                    return new AutoDraftResult(updatedLeagueYear, standardGamesAdded, counterPicksAdded);
                }

                var availableCounterPicks = GetAvailableCounterPicks(updatedLeagueYear, nextPublisher, updatedLeagueYear.ActiveDraft)
                    .Where(x => x.MasterGame is not null)
                    .OrderByDescending(x => x.MasterGame!.AdjustedPercentCounterPick ?? 0);

                bool addedAGame = false;
                foreach (var publisherGame in availableCounterPicks)
                {
                    var masterGame = publisherGame.MasterGame!.MasterGame;
                    var request = new ClaimGameDomainRequest(ClaimType.Drafting, updatedLeagueYear, nextPublisher, masterGame.GameName, true, false, false, true,
                        masterGame, draftStatus.RoundNumber, draftStatus.OverallPickNumber);
                    var autoDraftResult = await _gameAcquisitionService.ClaimGame(request, false, draftStatus.Draft.DraftID, false);
                    if (autoDraftResult.Success)
                    {
                        counterPicksAdded++;
                        addedAGame = true;
                        break;
                    }
                }

                if (!addedAGame)
                {
                    return new AutoDraftResult(updatedLeagueYear, standardGamesAdded, counterPicksAdded);
                }
            }
            else
            {
                return new AutoDraftResult(updatedLeagueYear, standardGamesAdded, counterPicksAdded);
            }

            leagueYear = updatedLeagueYear;
            depth++;
        }
    }

    public IReadOnlyList<PublisherGame> GetAvailableCounterPicks(LeagueYear leagueYear, Publisher publisherMakingCounterPick, LeagueDraft? activeDraft)
    {
        IReadOnlyList<Publisher> otherPublishers = leagueYear.GetAllPublishersExcept(publisherMakingCounterPick);
        IReadOnlyList<PublisherGame> gamesForYear = leagueYear.Publishers.SelectMany(x => x.PublisherGames).ToList();
        IReadOnlyList<PublisherGame> otherPlayersGames = otherPublishers.SelectMany(x => x.PublisherGames).Where(x => !x.CounterPick).ToList();

        if (activeDraft?.CounterPicksMustBeFromThisDraft == true)
        {
            otherPlayersGames = otherPlayersGames.Where(x => x.DraftID == activeDraft.DraftID).ToList();
        }

        var alreadyCounterPicked = gamesForYear.Where(x => x.CounterPick).ToList();
        List<PublisherGame> availableCounterPicks = [];
        foreach (var otherPlayerGame in otherPlayersGames)
        {
            bool playerHasCounterPick = alreadyCounterPicked.ContainsGame(otherPlayerGame);
            if (playerHasCounterPick)
            {
                continue;
            }

            availableCounterPicks.Add(otherPlayerGame);
        }

        return availableCounterPicks;
    }

    private async Task PersistAutoSkips(LeagueDraft activeDraft, IReadOnlyList<FutureDraftPick> picksToSkip)
    {
        foreach (var pickToSkip in picksToSkip)
        {
            var slotType = pickToSkip.CounterPick ? "counter pick" : "standard game";
            var publisherName = pickToSkip.Publisher.GetPublisherAndUserDisplayName();
            var description = $"{publisherName} was auto-skipped for round {pickToSkip.RoundNumber} ({slotType}) because they have no open slots.";
            var action = new LeagueAction(pickToSkip.Publisher, _clock.GetCurrentInstant(), "Draft Pick Skipped", description, managerAction: false);
            await _fantasyCriticRepo.AddDraftPickSkip(activeDraft, pickToSkip.Publisher, pickToSkip.CounterPick, pickToSkip.RoundNumber, isManualSkip: false, action);
        }
    }

    private async Task<bool> CompleteDraft(LeagueYear leagueYear)
    {
        if (leagueYear.ActiveDraft is null)
        {
            return false;
        }

        var draftStatus = DraftFunctions.GetDraftStatus(leagueYear, _clock.GetToday());
        if (draftStatus is not null)
        {
            return false;
        }

        await _fantasyCriticRepo.CompleteDraft(leagueYear, leagueYear.ActiveDraft);
        return true;
    }

    public Task ResetDraft(LeagueYear leagueYear)
    {
        if (leagueYear.ActiveDraft is null)
        {
            throw new Exception($"No active draft found for league: {leagueYear.Key}");
        }
        return _fantasyCriticRepo.ResetDraft(leagueYear, leagueYear.ActiveDraft, _clock.GetCurrentInstant());
    }

    public async Task<Result> CreateDraft(LeagueYear leagueYear, CreateLeagueDraftParameters domainRequest)
    {
        if (leagueYear.IsAnyDraftInProgress)
        {
            return Result.Failure("Cannot create a draft while one is in progress.");
        }

        if (domainRequest.GamesToDraft < 0)
        {
            return Result.Failure("Standard games to draft cannot be negative.");
        }
        if (domainRequest.CounterPicksToDraft < 0)
        {
            return Result.Failure("Counter picks to draft cannot be negative.");
        }
        if (domainRequest.CounterPicksMustBeFromThisDraft && domainRequest.CounterPicksToDraft > domainRequest.GamesToDraft)
        {
            return Result.Failure("Can't have more drafted counter picks than drafted games if they must come from this draft.");
        }

        var draftID = Guid.NewGuid();
        int nextDraftNumber = leagueYear.Drafts.Max(d => d.DraftNumber) + 1;
        var newPublisherDraftInfo = new List<PublisherDraftInfo>();
        foreach (var publisher in leagueYear.Publishers)
        {
            var startingDraftPosition = publisher.LastDraftInfo.DraftPosition;
            var draftInfoForPublisher = new PublisherDraftInfo(draftID, nextDraftNumber, publisher.PublisherID, startingDraftPosition, new List<PublisherDraftPickSkip>());
            newPublisherDraftInfo.Add(draftInfoForPublisher);
        }

        var draft = new LeagueDraft(draftID, leagueYear.Key, nextDraftNumber, domainRequest.Name, domainRequest.ScheduledDate,
            domainRequest.GamesToDraft, domainRequest.CounterPicksToDraft, domainRequest.CounterPicksMustBeFromThisDraft,
            domainRequest.StandardGameDraftOrderMode, domainRequest.CounterPickDraftOrderMode,
            false, PlayStatus.NotStartedDraft, newPublisherDraftInfo, null);

        var timestamp = _clock.GetCurrentInstant();
        string description = $"Scheduled new draft: {domainRequest.Name}";
        var newDraftAction = new LeagueManagerAction(leagueYear.Key, timestamp, "Create Draft", description);

        var allDrafts = leagueYear.Drafts.Concat([draft]).ToList();
        var draftValidationResult = DraftFunctions.ValidateDrafts(allDrafts);
        if (draftValidationResult.Any())
        {
            return Result.Failure(string.Join("\n", draftValidationResult));
        }

        NewDraftLeagueSettingsChanges? settingsToChange = leagueYear.Options.WithNewDraftOptions(domainRequest, allDrafts, timestamp);
        var leagueOptions = settingsToChange?.NewLeagueOptions ?? leagueYear.Options;
        if (settingsToChange is not null)
        {
            var optionsValid = leagueOptions.Validate(leagueYear.SupportedYear);
            if (optionsValid.IsFailure)
            {
                return optionsValid;
            }
        }

        await _fantasyCriticRepo.CreateLeagueDraft(draft, newDraftAction, settingsToChange);

        return Result.Success();
    }

    public async Task<Result> EditDraft(LeagueYear leagueYear, Guid draftID, EditLeagueDraftParameters domainRequest)
    {
        var draft = leagueYear.Drafts.SingleOrDefault(d => d.DraftID == draftID);
        if (draft is null)
        {
            return Result.Failure("Draft not found.");
        }

        bool isStarted = draft.PlayStatus.PlayStarted;

        // Name is always editable; other fields only if not started
        if (isStarted && (
                (domainRequest.ScheduledDate != draft.ScheduledDate) ||
                (domainRequest.GamesToDraft != draft.GamesToDraft) ||
                (domainRequest.CounterPicksToDraft != draft.CounterPicksToDraft) ||
                (domainRequest.CounterPicksMustBeFromThisDraft != draft.CounterPicksMustBeFromThisDraft) ||
                (domainRequest.StandardGameDraftOrderMode != draft.StandardGameDraftOrderMode) ||
                (domainRequest.CounterPickDraftOrderMode != draft.CounterPickDraftOrderMode)
            ))
        {
            return Result.Failure("Cannot edit draft settings once a draft has started. Reset the draft first.");
        }

        var updatedDraft = new LeagueDraft(draft.DraftID, draft.LeagueYearKey, draft.DraftNumber, domainRequest.Name,
            domainRequest.ScheduledDate,
            domainRequest.GamesToDraft,
            domainRequest.CounterPicksToDraft,
            domainRequest.CounterPicksMustBeFromThisDraft,
            domainRequest.StandardGameDraftOrderMode,
            domainRequest.CounterPickDraftOrderMode,
            draft.DraftOrderSet, draft.PlayStatus, draft.PublisherDraftInfo, draft.DraftStartedTimestamp);

        var differences = updatedDraft.GetDifferences(draft);
        if (!differences.HasChanges)
        {
            return Result.Success();
        }

        var updatedDraftList = leagueYear.Drafts.ReplaceElement(x => x.DraftID == updatedDraft.DraftID, updatedDraft).ToList();
        var draftValidationResult = DraftFunctions.ValidateDrafts(updatedDraftList);
        if (draftValidationResult.Any())
        {
            return Result.Failure(string.Join("\n", draftValidationResult));
        }

        var timestamp = _clock.GetCurrentInstant();
        var managerAction = new LeagueManagerAction(leagueYear.Key, timestamp, "Edit Draft", differences.ToString());
        await _fantasyCriticRepo.EditLeagueDraft(updatedDraft, managerAction);
        return Result.Success();
    }

    public async Task<Result> DeleteDraft(LeagueYear leagueYear, Guid draftID)
    {
        var draft = leagueYear.Drafts.SingleOrDefault(d => d.DraftID == draftID);
        if (draft is null)
        {
            return Result.Failure("Draft not found.");
        }

        if (draft.DraftNumber == 1)
        {
            return Result.Failure("Cannot delete the first draft. Every league must have at least one draft.");
        }

        if (!draft.PlayStatus.Equals(PlayStatus.NotStartedDraft))
        {
            return Result.Failure("Cannot delete a draft that has already started. Reset the draft first.");
        }

        var timestamp = _clock.GetCurrentInstant();
        string description = $"Deleted draft: {draft.Name}";
        var managerAction = new LeagueManagerAction(leagueYear.Key, timestamp, "Delete Draft", description);
        await _fantasyCriticRepo.DeleteLeagueDraft(draft, managerAction);
        return Result.Success();
    }
}
