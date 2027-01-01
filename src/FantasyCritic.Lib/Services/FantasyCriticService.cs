using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Discord;
using FantasyCritic.Lib.Domain.Calculations;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Trades;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Interfaces;

namespace FantasyCritic.Lib.Services;

public class FantasyCriticService
{
    private readonly IFantasyCriticRepo _fantasyCriticRepo;
    private readonly ICombinedDataRepo _combinedDataRepo;
    private readonly IDiscordRepo _discordRepo;
    private readonly IClock _clock;
    private readonly LeagueMemberService _leagueMemberService;
    private readonly InterLeagueService _interLeagueService;
    private readonly DiscordPushService _discordPushService;
    private readonly GameAcquisitionService _gameAcquisitionService;

    public FantasyCriticService(LeagueMemberService leagueMemberService, InterLeagueService interLeagueService, DiscordPushService discordPushService,
        GameAcquisitionService gameAcquisitionService, IFantasyCriticRepo fantasyCriticRepo, ICombinedDataRepo combinedDataRepo, IDiscordRepo discordRepo, IClock clock)
    {
        _fantasyCriticRepo = fantasyCriticRepo;
        _combinedDataRepo = combinedDataRepo;
        _discordRepo = discordRepo;
        _clock = clock;
        _leagueMemberService = leagueMemberService;
        _interLeagueService = interLeagueService;
        _discordPushService = discordPushService;
        _gameAcquisitionService = gameAcquisitionService;
    }

    public Task<HomePageData> GetHomePageData(FantasyCriticUser currentUser)
    {
        return _combinedDataRepo.GetHomePageData(currentUser);
    }

    public Task<League?> GetLeagueByID(Guid leagueID)
    {
        return _fantasyCriticRepo.GetLeague(leagueID);
    }

    public Task<LeagueYear?> GetLeagueYear(Guid leagueID, int year)
    {
        return _combinedDataRepo.GetLeagueYear(leagueID, year);
    }

    public Task<LeagueYearWithUserStatus?> GetLeagueYearWithUserStatus(Guid leagueID, int year)
    {
        return _combinedDataRepo.GetLeagueYearWithUserStatus(leagueID, year);
    }

    public async Task<LeagueYearWithSupplementalData?> GetLeagueYearWithSupplementalData(Guid leagueID, int year, FantasyCriticUser? currentUser)
    {
        var leagueYearWithSupplementalData = await _combinedDataRepo.GetLeagueYearWithSupplementalData(leagueID, year, currentUser);
        if (leagueYearWithSupplementalData is null)
        {
            return null;
        }

        var leagueYear = leagueYearWithSupplementalData.LeagueYear;
        var supplementalDataFromRepo = leagueYearWithSupplementalData.SupplementalData;

        var publicBiddingSet = _gameAcquisitionService.GetPublicBiddingGames(leagueYear, supplementalDataFromRepo.ActivePickupBids,
            supplementalDataFromRepo.ActiveSpecialAuctions, supplementalDataFromRepo.MasterGameYearDictionary);

        var supplementalData = new LeagueYearSupplementalData(supplementalDataFromRepo.SystemWideValues,
            supplementalDataFromRepo.ManagerMessages, supplementalDataFromRepo.PreviousYearWinnerUserID,
            supplementalDataFromRepo.ActiveTrades, supplementalDataFromRepo.ActiveSpecialAuctions, publicBiddingSet,
            supplementalDataFromRepo.UserIsFollowingLeague, supplementalDataFromRepo.AllPublishersForUser,
            supplementalDataFromRepo.PrivatePublisherData, supplementalDataFromRepo.MasterGameYearDictionary);

        return new LeagueYearWithSupplementalData(leagueYear, supplementalData, leagueYearWithSupplementalData.UserStatus);
    }

    public Task<IReadOnlyList<LeagueYear>> GetLeagueYears(int year)
    {
        return _fantasyCriticRepo.GetLeagueYears(year);
    }

    public Task<LeagueYearKey?> GetLeagueYearKeyForPublisherID(Guid publisherID)
    {
        return _fantasyCriticRepo.GetLeagueYearKeyForPublisherID(publisherID);
    }

    public async Task<Result<League>> CreateLeague(LeagueCreationParameters parameters)
    {
        LeagueOptions options = new LeagueOptions(parameters.LeagueYearParameters);
        IEnumerable<MinimalLeagueYearInfo> years = new List<MinimalLeagueYearInfo>() { new MinimalLeagueYearInfo(parameters.LeagueYearParameters.Year, false, false) };
        League newLeague = new League(Guid.NewGuid(), parameters.LeagueName, parameters.Manager.ToMinimal(), null, null, years, parameters.PublicLeague, parameters.TestLeague, parameters.CustomRulesLeague, false, 0);
        var leagueYearKey = new LeagueYearKey(newLeague.LeagueID, parameters.LeagueYearParameters.Year);

        var supportedYear = await _interLeagueService.GetSupportedYear(leagueYearKey.Year);
        var drafts = NewLeagueYearFunctions.CheckNewLeagueYear(leagueYearKey, options, parameters.Drafts, supportedYear);
        if (drafts.IsFailure)
        {
            return Result.Failure<League>(drafts.Error);
        }

        await _fantasyCriticRepo.CreateLeague(newLeague, parameters.LeagueYearParameters.Year, options, drafts.Value);
        return Result.Success(newLeague);
    }

    public async Task<Result> EditLeague(LeagueYear leagueYear, LeagueYearParameters parameters, DraftParameters? firstDraft = null)
    {
        if (leagueYear.SupportedYear.Finished)
        {
            return Result.Failure("You cannot edit a completed year.");
        }

        var league = leagueYear.League;
        LeagueOptions newLeagueOptions = new LeagueOptions(parameters);
        var validateOptions = newLeagueOptions.Validate(leagueYear.SupportedYear);
        if (validateOptions.IsFailure)
        {
            return Result.Failure(validateOptions.Error);
        }

        if (!parameters.ScoringSystem.SupportedInYear(leagueYear.Year))
        {
            return Result.Failure("That scoring mode is no longer supported.");
        }

        IReadOnlyList<Publisher> publishers = leagueYear.Publishers;
        int maxStandardGames = publishers.Select(publisher => publisher.PublisherGames.Count(x => !x.CounterPick)).DefaultIfEmpty(0).Max();
        int maxCounterPicks = publishers.Select(publisher => publisher.PublisherGames.Count(x => x.CounterPick)).DefaultIfEmpty(0).Max();

        if (maxStandardGames > newLeagueOptions.StandardGames)
        {
            return Result.Failure($"Cannot reduce number of standard games to {newLeagueOptions.StandardGames} as a publisher has {maxStandardGames} standard games currently.");
        }
        if (maxCounterPicks > newLeagueOptions.CounterPicks)
        {
            return Result.Failure($"Cannot reduce number of counter picks to {newLeagueOptions.CounterPicks} as a publisher has {maxCounterPicks} counter picks currently.");
        }

        if (leagueYear.Drafts.Count == 1 && firstDraft is not null)
        {
            if (leagueYear.FirstDraft.PlayStatus.PlayStarted && (
                    firstDraft.ScheduledDate != leagueYear.FirstDraft.ScheduledDate ||
                    !firstDraft.StandardGameDraftOrderMode.Equals(leagueYear.FirstDraft.StandardGameDraftOrderMode)
                ))
            {
                return Result.Failure("Cannot edit draft settings once a draft has started. Reset the draft first.");
            }

            if (leagueYear.FirstDraft.PlayStatus.DraftIsActive)
            {
                if (leagueYear.FirstDraft.GamesToDraft > firstDraft.GamesToDraft)
                {
                    return Result.Failure("Cannot decrease the number of drafted games during the draft. Reset the draft if you need to do this.");
                }

                if (leagueYear.FirstDraft.CounterPicksToDraft > firstDraft.CounterPicksToDraft)
                {
                    return Result.Failure("Cannot decrease the number of drafted counter picks during the draft. Reset the draft if you need to do this.");
                }
            }

            if (leagueYear.FirstDraft.PlayStatus.DraftFinished)
            {
                if (leagueYear.FirstDraft.GamesToDraft != firstDraft.GamesToDraft)
                {
                    return Result.Failure("Cannot change the number of drafted games after the draft.");
                }

                if (leagueYear.FirstDraft.CounterPicksToDraft != firstDraft.CounterPicksToDraft)
                {
                    return Result.Failure("Cannot change the number of drafted counter picks after the draft.");
                }
            }

            //The client changes this on its own when the number of counter picks changes, so the manager may not know that they changed it.
            if (leagueYear.FirstDraft.PlayStatus.PlayStarted && !firstDraft.CounterPickDraftOrderMode.Equals(leagueYear.FirstDraft.CounterPickDraftOrderMode))
            {
                return Result.Failure($"You cannot change the draft style after a draft has started. Your chosen settings would change from '{leagueYear.FirstDraft.CounterPickDraftOrderMode}' to '{firstDraft.CounterPickDraftOrderMode}' for counter picks.");
            }
        }

        int maxUnrestrictedReleaseStatusGamesDropped = publishers.Select(publisher => publisher.UnrestrictedReleaseStatusGamesDropped).DefaultIfEmpty(0).Max();
        int maxWillNotReleaseGamesDropped = publishers.Select(publisher => publisher.WillNotReleaseGamesDropped).DefaultIfEmpty(0).Max();
        int maxWillReleaseGamesDropped = publishers.Select(publisher => publisher.WillReleaseGamesDropped).DefaultIfEmpty(0).Max();

        if (maxUnrestrictedReleaseStatusGamesDropped > newLeagueOptions.UnrestrictedReleaseStatusDroppableGames && newLeagueOptions.UnrestrictedReleaseStatusDroppableGames != -1)
        {
            return Result.Failure($"Cannot reduce number of unrestricted droppable games to {newLeagueOptions.UnrestrictedReleaseStatusDroppableGames} as a publisher has already dropped {maxUnrestrictedReleaseStatusGamesDropped} games.");
        }
        if (maxWillNotReleaseGamesDropped > newLeagueOptions.WillNotReleaseDroppableGames && newLeagueOptions.WillNotReleaseDroppableGames != -1)
        {
            return Result.Failure($"Cannot reduce number of 'will not release' droppable games to {newLeagueOptions.WillNotReleaseDroppableGames} as a publisher has already dropped {maxWillNotReleaseGamesDropped} games.");
        }
        if (maxWillReleaseGamesDropped > newLeagueOptions.WillReleaseDroppableGames && newLeagueOptions.WillReleaseDroppableGames != -1)
        {
            return Result.Failure($"Cannot reduce number of 'will release' droppable games to {newLeagueOptions.WillReleaseDroppableGames} as a publisher has already dropped {maxWillReleaseGamesDropped} games.");
        }

        var slotAssignmentsResult = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newLeagueOptions, _clock.GetToday());
        if (slotAssignmentsResult.IsFailure)
        {
            return Result.Failure(slotAssignmentsResult.Error);
        }

        var slotAssignments = slotAssignmentsResult.Value;
        var publishersWithNewSlots = publishers.Select(x => x.GetUpdatedPublisherWithNewSlots(slotAssignments)).ToList();
        var eligibilityOverrides = leagueYear.EligibilityOverrides;
        var tagOverrides = leagueYear.TagOverrides;
        var supportedYear = await _interLeagueService.GetSupportedYear(parameters.Year);

        List<LeagueDraft> leagueDrafts = leagueYear.Drafts.ToList();
        if (leagueYear.Drafts.Count == 1 && firstDraft is not null)
        {
            string resolvedName = firstDraft.Name ?? leagueYear.FirstDraft.Name;
            leagueDrafts = [leagueYear.FirstDraft.UpdateDraft(
                resolvedName, firstDraft.ScheduledDate, firstDraft.GamesToDraft, firstDraft.CounterPicksToDraft,
                firstDraft.CounterPicksMustBeFromThisDraft, firstDraft.StandardGameDraftOrderMode, firstDraft.CounterPickDraftOrderMode)];
        }

        var draftValidationResult = DraftFunctions.ValidateDrafts(leagueDrafts);
        if (draftValidationResult.Any())
        {
            return Result.Failure(string.Join("\n", draftValidationResult));
        }

        LeagueYear newLeagueYear = new LeagueYear(league, supportedYear, newLeagueOptions,
            leagueDrafts, eligibilityOverrides, tagOverrides,
            leagueYear.WinningUser, publishersWithNewSlots, leagueYear.ConferenceLocked,
            leagueYear.UnderReview, parameters.LeagueYearName);

        var optionsDiff = newLeagueOptions.GetDifferences(leagueYear.Options, leagueDrafts);
        var draftDiff = leagueYear.Drafts.Count == 1 && firstDraft is not null
            ? leagueDrafts[0].GetDifferences(leagueYear.FirstDraft)
            : new LeagueOptionsDifferences([]);
        var combined = newLeagueYear.GetNameDifferences(leagueYear).Combine(optionsDiff).Combine(draftDiff);

        if (combined.HasChanges)
        {
            LeagueManagerAction settingsChangeAction = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), "League Year Settings Changed", combined.ToString());
            await _fantasyCriticRepo.EditLeagueYear(newLeagueYear, slotAssignments, settingsChangeAction);
            await _discordPushService.SendLeagueActionMessage(settingsChangeAction);
        }

        return Result.Success();
    }

    public async Task<Result> StartNewLeagueYear(League league, NewLeagueYearParameters parameters, LeagueYear mostRecentLeagueYear)
    {
        var year = parameters.LeagueYearParameters.Year;
        LeagueOptions options = new LeagueOptions(parameters.LeagueYearParameters);
        var supportedYear = await _interLeagueService.GetSupportedYear(year);
        var drafts = NewLeagueYearFunctions.CheckNewLeagueYear(new LeagueYearKey(league.LeagueID, year), options, parameters.Drafts, supportedYear);
        if (drafts.IsFailure)
        {
            return drafts;
        }

        var mostRecentActivePlayers = await _fantasyCriticRepo.GetActivePlayersForLeagueYear(league.LeagueID, mostRecentLeagueYear.Year);
        await _fantasyCriticRepo.AddNewLeagueYear(league, year, options, mostRecentActivePlayers, drafts.Value, parameters.LeagueYearParameters.LeagueYearName);
        return Result.Success();
    }

    public YearCalculatedStatsSet GetCalculatedStatsForYear(int year, IReadOnlyList<LeagueYear> leagueYears, bool recalculateWinners)
    {
        Dictionary<Guid, PublisherGameCalculatedStats> publisherGameCalculatedStats = [];
        IReadOnlyList<Publisher> allPublishersForYear = leagueYears.SelectMany(x => x.Publishers).ToList();
        var leagueYearDictionary = leagueYears.ToDictionary(x => x.Key);

        var currentDate = _clock.GetToday();
        Dictionary<LeagueYearKey, FantasyCriticUser> winningUsers = [];
        var publishersByLeagueYear = allPublishersForYear.GroupBy(x => x.LeagueYearKey);
        foreach (var publishersForLeagueYear in publishersByLeagueYear)
        {
            var leagueYear = leagueYearDictionary[publishersForLeagueYear.Key];
            foreach (var publisher in publishersForLeagueYear)
            {
                var slots = publisher.GetPublisherSlots(leagueYear).Where(x => x.PublisherGame is not null).ToList();
                foreach (var publisherSlot in slots)
                {
                    //Before 2022, games that were 'ineligible' still gave points. It was just a warning.
                    var ineligiblePointsShouldCount = !SupportedYear.Year2022FeatureSupported(year);
                    var gameIsEligible = publisherSlot.SlotIsValid(leagueYear);
                    var pointsShouldCount = gameIsEligible || ineligiblePointsShouldCount;

                    decimal? fantasyPoints = publisherSlot.GetFantasyPoints(pointsShouldCount, leagueYear.Options.ReleaseSystem, leagueYear.Options.ScoringSystem, currentDate);
                    var stats = new PublisherGameCalculatedStats(fantasyPoints);
                    publisherGameCalculatedStats.Add(publisherSlot.PublisherGame!.PublisherGameID, stats);
                }
            }

            if (leagueYear.WinningUser is null || recalculateWinners)
            {
                var winningUser = leagueYear.GetWinningPublisher()?.User;
                if (winningUser is not null)
                {
                    winningUsers[leagueYear.Key] = winningUser;
                }
            }
        }

        return new YearCalculatedStatsSet(publisherGameCalculatedStats, winningUsers);
    }

    /// <summary>
    /// Takes the key instead of the league year, so that the points always come from what has been saved.
    /// </summary>
    public async Task UpdatePublisherGameCalculatedStats(LeagueYearKey leagueYearKey)
    {
        var leagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(leagueYearKey.LeagueID, leagueYearKey.Year);
        Dictionary<Guid, PublisherGameCalculatedStats> calculatedStats = [];

        var currentDate = _clock.GetToday();
        foreach (var publisher in leagueYear.Publishers)
        {
            var slots = publisher.GetPublisherSlots(leagueYear);
            var slotsThatHaveGames = slots.Where(x => x.PublisherGame is not null).ToList();
            foreach (var publisherSlot in slotsThatHaveGames)
            {
                //Before 2022, games that were 'ineligible' still gave points. It was just a warning.
                var ineligiblePointsShouldCount = !SupportedYear.Year2022FeatureSupported(leagueYear.Year);
                var gameIsEligible = publisherSlot.SlotIsValid(leagueYear);
                var pointsShouldCount = gameIsEligible || ineligiblePointsShouldCount;

                decimal? fantasyPoints = publisherSlot.GetFantasyPoints(pointsShouldCount, leagueYear.Options.ReleaseSystem, leagueYear.Options.ScoringSystem, currentDate);
                var stats = new PublisherGameCalculatedStats(fantasyPoints);
                calculatedStats.Add(publisherSlot.PublisherGame!.PublisherGameID, stats);
            }
        }

        await _fantasyCriticRepo.UpdatePublisherGameCalculatedStats(calculatedStats);

        var newLeagueYear = leagueYear.GetUpdatedLeagueYearWithNewScores(calculatedStats);
        var scoreChanges = new LeagueYearScoreChanges(leagueYear, newLeagueYear);
        await _discordPushService.SendLeagueYearScoreUpdateMessage(scoreChanges);
    }

    public async Task ManuallyScoreGame(Publisher publisher, PublisherGame publisherGame, decimal? manualCriticScore, decimal? manualBonusFantasyPoints)
    {
        var now = _clock.GetCurrentInstant();
        List<LeagueAction> actions = [];

        if (manualCriticScore != publisherGame.ManualCriticScore)
        {
            string description = GetManualCriticScoreDescription(publisherGame, manualCriticScore, null);
            actions.Add(new LeagueAction(publisher, now, GetActionType(manualCriticScore), description, true));
        }

        if (manualBonusFantasyPoints != publisherGame.ManualBonusFantasyPoints)
        {
            var description = manualBonusFantasyPoints.HasValue
                ? $"Granted {manualBonusFantasyPoints.Value} bonus points to {publisherGame.GameName}."
                : $"Cleared bonus points for {publisherGame.GameName}.";
            actions.Add(new LeagueAction(publisher, now, GetActionType(manualBonusFantasyPoints), description, true));
        }

        await _fantasyCriticRepo.ManuallyScoreGame(publisherGame, manualCriticScore, manualBonusFantasyPoints, actions);

        static string GetActionType(decimal? newValue) => newValue.HasValue ? "Manually Scored Game" : "Cleared Manual Game Score";
    }

    public async Task BulkManuallyScoreGames(LeagueYear leagueYear, IReadOnlyDictionary<Guid, decimal?> criticScoresByMasterGameID)
    {
        var requestedGames = leagueYear.Publishers
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.MasterGame is not null && criticScoresByMasterGameID.ContainsKey(x.MasterGame.MasterGame.MasterGameID))
            .ToList();
        //Games whose score isn't changing are left out, so that the league's history only lists real changes.
        var gamesToUpdate = requestedGames.Where(x => x.ManualCriticScore != GetNewCriticScore(x)).ToList();
        if (gamesToUpdate.Count == 0)
        {
            return;
        }

        var requestedGamesByMasterGameID = requestedGames.ToLookup(x => x.MasterGame!.MasterGame.MasterGameID);
        List<string> changes = [];
        foreach (var gamesForMasterGame in gamesToUpdate.GroupBy(x => x.MasterGame!.MasterGame.MasterGameID).OrderBy(x => x.First().GameName))
        {
            //A standard game and its counter pick share a line, unless their previous scores differ. Then each line says whose game it is.
            var previousScoresMatch = requestedGamesByMasterGameID[gamesForMasterGame.Key].Select(x => x.GetEffectiveCriticScore()).Distinct().Count() == 1;
            if (previousScoresMatch)
            {
                var publisherGame = gamesForMasterGame.First();
                changes.Add($"• {GetManualCriticScoreDescription(publisherGame, GetNewCriticScore(publisherGame), null)}");
                continue;
            }

            foreach (var publisherGame in gamesForMasterGame.OrderBy(x => x.CounterPick))
            {
                var publisher = leagueYear.GetPublisherByID(publisherGame.PublisherID)!;
                changes.Add($"• {GetManualCriticScoreDescription(publisherGame, GetNewCriticScore(publisherGame), publisher)}");
            }
        }

        var action = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), "Bulk Critic Score Update", string.Join("\n", changes));

        var scoresByPublisherGameID = gamesToUpdate.ToDictionary(x => x.PublisherGameID, GetNewCriticScore);
        await _fantasyCriticRepo.BulkManuallyScoreGames(scoresByPublisherGameID, action);

        decimal? GetNewCriticScore(PublisherGame publisherGame) => criticScoresByMasterGameID[publisherGame.MasterGame!.MasterGame.MasterGameID];
    }

    private static string GetManualCriticScoreDescription(PublisherGame publisherGame, decimal? newManualCriticScore, Publisher? statedPublisher)
    {
        var existingEffectiveCriticScore = publisherGame.GetEffectiveCriticScore();
        string existingEffectiveCriticScoreString = "previously did not have a score";
        if (existingEffectiveCriticScore.HasValue)
        {
            existingEffectiveCriticScoreString = $"was {existingEffectiveCriticScore.Value:G29}";
        }

        string publisherString = "";
        if (statedPublisher is not null)
        {
            publisherString = $"{statedPublisher.PublisherName}'s {(publisherGame.CounterPick ? "counter" : "standard")} pick of ";
        }

        if (newManualCriticScore.HasValue)
        {
            return $"Manually set critic score for {publisherString}{publisherGame.GameName} to {newManualCriticScore.Value} ({existingEffectiveCriticScoreString}).";
        }

        return $"Cleared manual critic score for {publisherString}{publisherGame.GameName} ({existingEffectiveCriticScoreString}).";
    }

    public async Task ManuallySetWillNotRelease(LeagueYear leagueYear, PublisherGame publisherGame, bool willNotRelease)
    {
        string description;
        if (willNotRelease)
        {
            description = $"{publisherGame.GameName}' was manually set as 'Will Not Release'.";
        }
        else
        {
            description = $"{publisherGame.GameName}'s manual 'Will Not Release' setting was cleared.";
        }

        LeagueManagerAction eligibilityAction = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), "'Will not release' Overridden", description);
        await _fantasyCriticRepo.ManuallySetWillNotRelease(publisherGame, willNotRelease, eligibilityAction);
    }

    public Task<IReadOnlyList<LeagueAction>> GetLeagueActions(LeagueYear leagueYear)
    {
        return _fantasyCriticRepo.GetLeagueActions(leagueYear);
    }

    public Task<IReadOnlyList<LeagueManagerAction>> GetLeagueManagerActions(LeagueYear leagueYear)
    {
        return _fantasyCriticRepo.GetLeagueManagerActions(leagueYear);
    }

    public async Task<IReadOnlyList<LeagueActionProcessingSet>> GetLeagueActionProcessingSets(LeagueYear leagueYear)
    {
        var processSets = await _interLeagueService.GetActionProcessingSets();
        var bidsForLeague = await _fantasyCriticRepo.GetProcessedPickupBids(leagueYear);
        var dropsForLeague = await _fantasyCriticRepo.GetProcessedDropRequests(leagueYear);
        var bidsByProcessSet = bidsForLeague.ToLookup(x => x.ProcessSetID);
        var dropsByProcessSet = dropsForLeague.ToLookup(x => x.ProcessSetID);

        List<LeagueActionProcessingSet> processingSets = [];
        foreach (var processSet in processSets)
        {
            var bids = bidsByProcessSet[processSet.ProcessSetID];
            var drops = dropsByProcessSet[processSet.ProcessSetID];
            processingSets.Add(new LeagueActionProcessingSet(leagueYear, processSet.ProcessSetID, processSet.ProcessTime, processSet.ProcessName, drops, bids));
        }

        return processingSets;
    }

    public async Task ChangeLeagueOptions(League league, string leagueName, bool publicLeague, bool testLeague, bool customRulesLeague)
    {
        if (!publicLeague && league.PublicLeague)
        {
            await _discordRepo.RemoveAllLeagueChannelsForLeague(league.LeagueID);
        }

        await _fantasyCriticRepo.ChangeLeagueOptions(league, leagueName, publicLeague, testLeague, customRulesLeague);
    }

    public Task DeleteLeague(League league)
    {
        return _fantasyCriticRepo.DeleteLeague(league);
    }

    public Task<IReadOnlyList<FantasyCriticUser>> GetLeagueFollowers(League league)
    {
        return _fantasyCriticRepo.GetLeagueFollowers(league);
    }

    public async Task<Result> FollowLeague(League league, FantasyCriticUser user)
    {
        if (!league.PublicLeague)
        {
            return Result.Failure("League is not public");
        }

        bool userIsInLeague = await _leagueMemberService.UserIsInLeague(league, user);
        if (userIsInLeague)
        {
            return Result.Failure("Can't follow a league you are in.");
        }

        var leaguesForUser = await _fantasyCriticRepo.GetLeaguesForUser(user);
        bool userIsFollowingLeague = leaguesForUser.Any(x => x.UserIsFollowingLeague && x.League.LeagueID == league.LeagueID);
        if (userIsFollowingLeague)
        {
            return Result.Failure("User is already following that league.");
        }

        await _fantasyCriticRepo.FollowLeague(league, user);
        return Result.Success();
    }

    public async Task<Result> UnfollowLeague(League league, FantasyCriticUser user)
    {
        var leaguesForUser = await _fantasyCriticRepo.GetLeaguesForUser(user);
        bool userIsFollowingLeague = leaguesForUser.Any(x => x.UserIsFollowingLeague && x.League.LeagueID == league.LeagueID);
        if (!userIsFollowingLeague)
        {
            return Result.Failure("User is not following that league.");
        }

        await _fantasyCriticRepo.UnfollowLeague(league, user);
        return Result.Success();
    }

    public Task<IReadOnlyList<PublicLeagueYearStats>> GetPublicLeagueYears(int year, int? count)
    {
        return _fantasyCriticRepo.GetPublicLeagueYears(year, count);
    }

    public async Task SetEligibilityOverride(LeagueYear leagueYear, MasterGame masterGame, bool? eligible)
    {
        string description;
        if (!eligible.HasValue)
        {
            description = $"{masterGame.GameName}'s eligibility setting was reset to normal.";
        }
        else if (eligible.Value)
        {
            description = $"{masterGame.GameName} was manually set to 'Eligible'";
        }
        else
        {
            description = $"{masterGame.GameName} was manually set to 'Ineligible'";
        }

        LeagueManagerAction eligibilityAction = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), "Eligibility Setting Changed", description);
        if (!eligible.HasValue)
        {
            await _fantasyCriticRepo.DeleteEligibilityOverride(leagueYear, masterGame, eligibilityAction);
        }
        else
        {
            await _fantasyCriticRepo.SetEligibilityOverride(leagueYear, masterGame, eligible.Value, eligibilityAction);
        }
    }

    public async Task SetTagOverride(LeagueYear leagueYear, MasterGame masterGame, List<MasterGameTag> requestedTags)
    {
        string actionType;
        string description;
        if (requestedTags.Any())
        {
            var tagNames = string.Join(", ", requestedTags.Select(x => x.ReadableName));
            actionType = "Tags Overriden";
            description = $"{masterGame.GameName}'s tags were set to: '{tagNames}'.";
        }
        else
        {
            actionType = "Tags Override Cleared";
            description = $"{masterGame.GameName}'s tags were reset to default.";
        }

        LeagueManagerAction tagAction = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), actionType, description);
        await _fantasyCriticRepo.SetTagOverride(leagueYear, masterGame, requestedTags, tagAction);
    }

    public async Task PostNewManagerMessage(LeagueYear leagueYear, string message, bool isPublic)
    {
        var domainMessage = new ManagerMessage(Guid.NewGuid(), message, isPublic, _clock.GetCurrentInstant(), new List<Guid>());
        await _fantasyCriticRepo.PostNewManagerMessage(leagueYear, domainMessage);
        await _discordPushService.SendLeagueManagerAnnouncementMessage(leagueYear, message);
    }

    public Task<Result> DeleteManagerMessage(LeagueYear leagueYear, Guid messageID)
    {
        return _fantasyCriticRepo.DeleteManagerMessage(leagueYear, messageID);
    }

    public Task<Result> DismissManagerMessage(Guid messageID, Guid userID)
    {
        return _fantasyCriticRepo.DismissManagerMessage(messageID, userID);
    }

    public Task<bool> HasUnfinishedDraft(Guid leagueID, int year)
    {
        return _fantasyCriticRepo.HasUnfinishedDraft(leagueID, year);
    }

    public async Task<Result> SetUnderReview(LeagueYear leagueYear, bool underReview)
    {
        if (underReview)
        {
            var lastDateToSetReview = new LocalDate(leagueYear.Year + 1, 2, 1);
            var today = _clock.GetToday();
            if (today >= lastDateToSetReview)
            {
                return Result.Failure("Leagues cannot be set to under review after a month has passed.");
            }
        }

        string actionDescription = "Set League to 'under review', which enables manual editing of a finished year.";
        if (!underReview)
        {
            actionDescription = "Turned off 'under review' mode.";
        }

        var action = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), "Set Under Review Status", actionDescription);
        await _fantasyCriticRepo.SetUnderReview(leagueYear, underReview, action);
        return Result.Success();
    }

    public async Task<IReadOnlyList<ConsolidatedLeagueYearData>> GetConsolidatedLeagueYearData(League league)
    {
        List<ConsolidatedLeagueYearData> results = [];
        foreach (MinimalLeagueYearInfo yearInfo in league.Years.OrderBy(x => x.Year))
        {
            LeagueYear? leagueYear = await GetLeagueYear(league.LeagueID, yearInfo.Year);
            if (leagueYear is null)
            {
                continue;
            }

            results.Add(await GetConsolidatedLeagueYearData(league, leagueYear));
        }

        return results;
    }

    public async Task<ConsolidatedLeagueYearData?> GetConsolidatedLeagueYearData(League league, int year)
    {
        if (!league.Years.Any(y => y.Year == year))
        {
            return null;
        }

        LeagueYear? leagueYear = await GetLeagueYear(league.LeagueID, year);
        if (leagueYear is null)
        {
            return null;
        }

        return await GetConsolidatedLeagueYearData(league, leagueYear);
    }

    public Task<ConsolidatedLeagueYearData> GetConsolidatedLeagueYearData(League league, LeagueYear leagueYear)
    {
        return BuildConsolidatedLeagueYearData(league, leagueYear);
    }

    private async Task<ConsolidatedLeagueYearData> BuildConsolidatedLeagueYearData(League league, LeagueYear leagueYear)
    {
        IReadOnlyList<ManagerMessage> managerMessages = await _fantasyCriticRepo.GetManagerMessages(leagueYear);
        IReadOnlyList<LeagueAction> leagueActions = await GetLeagueActions(leagueYear);
        IReadOnlyList<LeagueManagerAction> leagueManagerActions = await GetLeagueManagerActions(leagueYear);
        IReadOnlyList<Trade> trades = await _fantasyCriticRepo.GetTradesForLeague(leagueYear);
        IReadOnlyList<SpecialAuction> specialAuctions = await _fantasyCriticRepo.GetSpecialAuctions(leagueYear);
        IReadOnlyList<LeagueActionProcessingSet> actionProcessingSets = await GetLeagueActionProcessingSets(leagueYear);

        Guid? previousSeasonWinnerUserID = null;
        if (league.Years.Any(y => y.Year == leagueYear.Year - 1))
        {
            FantasyCriticUser? previousWinner = await _fantasyCriticRepo.GetLeagueYearWinner(league.LeagueID, leagueYear.Year - 1);
            previousSeasonWinnerUserID = previousWinner?.UserID;
        }

        return new ConsolidatedLeagueYearData(leagueYear, managerMessages, leagueActions, leagueManagerActions, trades, specialAuctions,
            actionProcessingSets, previousSeasonWinnerUserID);
    }
}
