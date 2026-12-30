using FantasyCritic.Lib.Discord;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Interfaces;

namespace FantasyCritic.Lib.Services;

public class PublisherService
{
    private readonly IFantasyCriticRepo _fantasyCriticRepo;
    private readonly DiscordPushService _discordPushService;
    private readonly InterLeagueService _interLeagueService;
    private readonly IClock _clock;

    public PublisherService(IFantasyCriticRepo fantasyCriticRepo, DiscordPushService discordPushService, InterLeagueService interLeagueService, IClock clock)
    {
        _fantasyCriticRepo = fantasyCriticRepo;
        _discordPushService = discordPushService;
        _interLeagueService = interLeagueService;
        _clock = clock;
    }

    public async Task<Publisher> CreatePublisher(LeagueYear leagueYear, FantasyCriticUser user, string publisherName)
    {
        var publisherID = Guid.NewGuid();
        var draftInfos = new List<PublisherDraftInfo>();
        foreach (var draft in leagueYear.Drafts)
        {
            var nextDraftPosition = draft.PublisherDraftInfo.Any() ? draft.PublisherDraftInfo.Max(x => x.DraftPosition) + 1 : 1;
            draftInfos.Add(new PublisherDraftInfo(draft.DraftID, draft.DraftNumber, publisherID, nextDraftPosition, new List<PublisherDraftPickSkip>()));
        }

        Publisher publisher = new Publisher(publisherID, leagueYear.Key, user, publisherName, null, null, draftInfos, new List<PublisherGame>(), new List<FormerPublisherGame>(), 100, 0, 0, 0, 0, new AutoDraftSettings(AutoDraftMode.Off, false));
        await _fantasyCriticRepo.CreatePublisher(publisher);
        await _discordPushService.SendNewPublisherMessage(publisher);
        return publisher;
    }

    public async Task ChangePublisherName(Publisher publisher, string newPublisherName)
    {
        await _fantasyCriticRepo.ChangePublisherName(publisher, newPublisherName);
        await _discordPushService.SendPublisherNameUpdateMessage(publisher, publisher.PublisherName, newPublisherName);
    }

    public Task ChangePublisherIcon(Publisher publisher, string? publisherIcon)
    {
        return _fantasyCriticRepo.ChangePublisherIcon(publisher, publisherIcon);
    }

    public Task ChangePublisherSlogan(Publisher publisher, string? publisherSlogan)
    {
        return _fantasyCriticRepo.ChangePublisherSlogan(publisher, publisherSlogan);
    }

    public Task SetAutoDraft(Publisher publisher, AutoDraftSettings settings)
    {
        return _fantasyCriticRepo.SetAutoDraft(publisher, settings);
    }

    public async Task RemovePublisherGame(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame)
    {
        var now = _clock.GetCurrentInstant();
        var formerPublisherGame = publisherGame.GetFormerPublisherGame(now, "Removed by league manager");
        RemoveGameDomainRequest removeGameRequest = new RemoveGameDomainRequest(publisher, publisherGame);
        LeagueAction leagueAction = new LeagueAction(removeGameRequest, now);
        await _fantasyCriticRepo.ManagerRemovePublisherGame(leagueYear, publisher, publisherGame, formerPublisherGame, leagueAction);
        await _discordPushService.SendLeagueManagerManualPublisherGameMessage(publisher, publisherGame.GameName, false, publisherGame.CounterPick);
    }

    public async Task UndoDraftPick(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame)
    {
        var now = _clock.GetCurrentInstant();
        var formerPublisherGame = publisherGame.GetFormerPublisherGame(now, "Removed by league manager (draft undo)");
        var gameName = publisherGame.GameName ?? "Unknown";
        var leagueAction = new LeagueAction(publisher, now, "Draft Pick Undone",
            $"Undid draft pick: '{gameName}'.", managerAction: true);
        await _fantasyCriticRepo.ManagerRemovePublisherGame(leagueYear, publisher, publisherGame, formerPublisherGame, leagueAction);
    }

    public async Task<Result> EditPublisher(EditPublisherRequest editValues)
    {
        if (!editValues.SomethingChanged())
        {
            return Result.Failure("You need to specify something to change.");
        }

        if (editValues.Budget.HasValue && editValues.Budget.Value > 100)
        {
            return Result.Failure("Budget cannot be set to over $100.");
        }

        if (editValues.Budget.HasValue && editValues.Budget.Value < 0)
        {
            return Result.Failure("Budget cannot be set to under $0.");
        }

        bool allowUnlimitedWillReleaseDrops = editValues.LeagueYear.Options.WillReleaseDroppableGames == -1;
        if (editValues.WillReleaseGamesDropped.HasValue)
        {
            if (allowUnlimitedWillReleaseDrops)
            {
                return Result.Failure("Your league allows unlimited will release drops, so there is no reason to edit this.");
            }
            if (editValues.WillReleaseGamesDropped.Value > editValues.LeagueYear.Options.WillReleaseDroppableGames)
            {
                return Result.Failure("Will release games dropped cannot be set to more than is allowed in the league.");
            }
        }

        bool allowUnlimitedWillNotReleaseDrops = editValues.LeagueYear.Options.WillNotReleaseDroppableGames == -1;
        if (editValues.WillNotReleaseGamesDropped.HasValue)
        {
            if (allowUnlimitedWillNotReleaseDrops)
            {
                return Result.Failure("Your league allows unlimited will not release drops, so there is no reason to edit this.");
            }
            if (editValues.WillNotReleaseGamesDropped.Value > editValues.LeagueYear.Options.WillNotReleaseDroppableGames)
            {
                return Result.Failure("Will not release games dropped cannot be set to more than is allowed in the league.");
            }
        }

        bool allowUnlimitedUnrestrictedReleaseStatusDrops = editValues.LeagueYear.Options.UnrestrictedReleaseStatusDroppableGames == -1;
        if (editValues.UnrestrictedReleaseStatusGamesDropped.HasValue)
        {
            if (allowUnlimitedUnrestrictedReleaseStatusDrops)
            {
                return Result.Failure("Your league allows unlimited unrestricted drops, so there is no reason to edit this.");
            }
            if (editValues.UnrestrictedReleaseStatusGamesDropped.Value > editValues.LeagueYear.Options.UnrestrictedReleaseStatusDroppableGames)
            {
                return Result.Failure("Unrestricted games dropped cannot be set to more than is allowed in the league.");
            }
        }

        LeagueAction leagueAction = new LeagueAction(editValues, _clock.GetCurrentInstant());
        await _fantasyCriticRepo.EditPublisher(editValues, leagueAction);
        await _discordPushService.SendPublisherEditMessage(editValues);
        return Result.Success();
    }

    public async Task<Result> SetBidPriorityOrder(IReadOnlyList<KeyValuePair<PickupBid, int>> bidPriorities)
    {
        var requiredNumbers = Enumerable.Range(1, bidPriorities.Count).ToList();
        var requestedBidNumbers = bidPriorities.Select(x => x.Value);
        bool allRequiredPresent = new HashSet<int>(requiredNumbers).SetEquals(requestedBidNumbers);
        if (!allRequiredPresent)
        {
            return Result.Failure("Some of the positions are not valid.");
        }

        await _fantasyCriticRepo.SetBidPriorityOrder(bidPriorities);
        return Result.Success();
    }

    public async Task<Result> SetQueueRankings(IReadOnlyList<KeyValuePair<QueuedGame, int>> queueRanks)
    {
        if (!queueRanks.Any())
        {
            return Result.Failure("No positions were specified.");
        }
        var requiredNumbers = Enumerable.Range(1, queueRanks.Count).ToList();
        var requestedQueueNumbers = queueRanks.Select(x => x.Value);
        bool allRequiredPresent = new HashSet<int>(requiredNumbers).SetEquals(requestedQueueNumbers);
        if (!allRequiredPresent)
        {
            return Result.Failure("Some of the positions are not valid.");
        }

        await _fantasyCriticRepo.SetQueueRankings(queueRanks);
        return Result.Success();
    }

    public async Task<Result> SetQueuedGameNotes(QueuedGame queuedGame, string? notes)
    {
        var trimmedNotes = notes?.Trim();
        if (string.IsNullOrEmpty(trimmedNotes))
        {
            trimmedNotes = null;
        }

        if (trimmedNotes is not null && trimmedNotes.Length > QueuedGame.MaximumNotesLength)
        {
            return Result.Failure($"Notes cannot be longer than {QueuedGame.MaximumNotesLength} characters.");
        }

        await _fantasyCriticRepo.SetQueuedGameNotes(queuedGame, trimmedNotes);
        return Result.Success();
    }

    public async Task<IReadOnlyList<MinimalPublisher>> GetMinimalPublishersForUser(Guid? userID, int year)
    {
        if (!userID.HasValue)
        {
            return new List<MinimalPublisher>();
        }

        return await _fantasyCriticRepo.GetMinimalPublishersForUser(userID.Value, year);
    }

    public async Task<IReadOnlyList<QueuedGame>> GetQueuedGames(Publisher publisher)
    {
        var queuedGames = await _fantasyCriticRepo.GetQueuedGames(publisher);
        return queuedGames.OrderBy(x => x.Rank).ToList();
    }

    public async Task<Result> ReorderPublisherGames(LeagueYear leagueYear, Publisher publisher, IReadOnlyDictionary<LeagueSlot, PublisherGame?> slotStates)
    {
        var currentDate = _clock.GetToday();
        var requestedPositionsWithGames = slotStates.Where(x => x.Value is not null).ToList();
        var gameDictionary = publisher.PublisherGames.ToDictionary(x => x);
        var slotDictionary = publisher.GetPublisherSlots(leagueYear).ToDictionary(x => x.LeagueSlot.LeagueSlotID);
        foreach (var requestedSlotState in requestedPositionsWithGames)
        {
            var moveIntoSlot = slotDictionary.GetValueOrDefault(requestedSlotState.Key.LeagueSlotID);
            if (moveIntoSlot is null)
            {
                return Result.Failure("Invalid movement.");
            }

            var game = gameDictionary[requestedSlotState.Value!];
            if (game.CounterPick != moveIntoSlot.CounterPick)
            {
                return Result.Failure("Invalid movement.");
            }

            var currentSlot = slotDictionary[game.LeagueSlotID];
            //The request includes games that are staying where they are, and those are allowed to be in a slot that has since closed.
            var gameIsMoving = !currentSlot.LeagueSlot.Equals(moveIntoSlot.LeagueSlot);
            if (gameIsMoving && !leagueYear.SlotCanBeFilled(moveIntoSlot.LeagueSlot, currentDate))
            {
                return Result.Failure("You cannot move a game into a slot that has been closed or hasn't opened yet.");
            }

            var currentSlotIsValid = currentSlot.SlotIsValid(leagueYear);
            var potentialNewSlot = moveIntoSlot.GetWithReplacedGame(game);
            var potentialNewSlotIsValid = potentialNewSlot.SlotIsValid(leagueYear);
            if (currentSlotIsValid && !potentialNewSlotIsValid && !leagueYear.Options.AllowMoveIntoIneligible)
            {
                return Result.Failure("You cannot move a game into a slot that it is not eligible for.");
            }
        }

        await _fantasyCriticRepo.ReorderPublisherGames(publisher, slotStates);
        return Result.Success();
    }

    public async Task<Result> ReassignPublisher(LeagueYear leagueYear, IReadOnlyList<FantasyCriticUser> allUsersInLeague, Guid publisherID, Guid newUserID)
    {
        var userAlreadyHasPublisher = leagueYear.Publishers.Any(x => x.User?.Id == newUserID);
        if (userAlreadyHasPublisher)
        {
            return Result.Failure("That user already has a publisher in this league year.");
        }

        var newUser = allUsersInLeague.SingleOrDefault(x => x.Id == newUserID);
        if (newUser is null)
        {
            return Result.Failure("User must be in the league to assign a publisher to them.");
        }

        var publisherToReassign = leagueYear.GetPublisherByID(publisherID);
        if (publisherToReassign is null)
        {
            return Result.Failure("Publisher not found.");
        }

        await _fantasyCriticRepo.ReassignPublisher(leagueYear, publisherToReassign, newUser);
        return Result.Success();
    }

    public async Task<Result> DisconnectPlayer(LeagueYear leagueYear, Publisher publisher)
    {
        if (publisher.User is null)
        {
            return Result.Failure("That publisher has already been disconnected from its player.");
        }

        if (publisher.User.Id == leagueYear.League.LeagueManager.UserID)
        {
            return Result.Failure("You cannot disconnect yourself from your own publisher. Transfer the league manager role to someone else first.");
        }

        var leagueTrades = await _fantasyCriticRepo.GetTradesForLeague(leagueYear);
        var tradesToReject = leagueTrades
            .Where(x => x.Status.IsActive)
            .Where(x => x.Proposer.PublisherID == publisher.PublisherID || x.CounterParty.PublisherID == publisher.PublisherID)
            .ToList();

        var leagueAction = new LeagueAction(publisher, _clock.GetCurrentInstant(), "Player Disconnected",
            "Disconnected from their player by the league manager.", managerAction: true);
        await _fantasyCriticRepo.DisconnectPlayer(leagueYear, publisher, tradesToReject, leagueAction);
        await _discordPushService.SendLeagueActionMessage(leagueAction);
        return Result.Success();
    }

    public async Task<Result> RemovePublisher(LeagueYear leagueYear, Publisher publisher)
    {
        if (publisher.User is not null)
        {
            return Result.Failure("Only a publisher with no player can be removed. Disconnect the player first.");
        }

        var managerAction = new LeagueManagerAction(leagueYear.Key, _clock.GetCurrentInstant(), "Publisher Removed",
            $"The publisher '{publisher.PublisherName}', which had no player, was removed from the league.");
        await _fantasyCriticRepo.RemovePublisher(publisher, managerAction);
        await _discordPushService.SendLeagueActionMessage(managerAction);
        return Result.Success();
    }

    public Task<IReadOnlyList<SingleGameNews>> GetMyGameNews(FantasyCriticUser user)
    {
        return _fantasyCriticRepo.GetMyGameNews(user);
    }
}
