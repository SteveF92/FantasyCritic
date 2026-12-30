using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Discord;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Results;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Interfaces;

namespace FantasyCritic.Lib.Services;

public class GameAcquisitionService
{
    private readonly IFantasyCriticRepo _fantasyCriticRepo;
    private readonly IMasterGameRepo _masterGameRepo;
    private readonly IClock _clock;
    private readonly DiscordPushService _discordPushService;

    public GameAcquisitionService(IFantasyCriticRepo fantasyCriticRepo, IMasterGameRepo masterGameRepo, IClock clock, DiscordPushService discordPushService)
    {
        _fantasyCriticRepo = fantasyCriticRepo;
        _masterGameRepo = masterGameRepo;
        _clock = clock;
        _discordPushService = discordPushService;
    }

    public async Task<ClaimResult> ClaimGame(ClaimGameDomainRequest request, bool managerAction, Guid? draftID, bool allowIneligibleSlot)
    {
        MasterGameYear? masterGameYear = null;
        if (request.MasterGame is not null)
        {
            masterGameYear = new MasterGameYear(request.MasterGame, request.LeagueYear.Year);
        }

        var allTags = await _masterGameRepo.GetMasterGameTags();
        ClaimResult claimResult = GameEligibilityFunctions.CanClaimGame(request, null, null, draftID, false, _clock.GetToday(), allowIneligibleSlot, allTags);
        if (!claimResult.Success)
        {
            return claimResult;
        }

        PublisherGame playerGame = new PublisherGame(request.Publisher.PublisherID, Guid.NewGuid(), request.GameName, _clock.GetCurrentInstant(), request.CounterPick, null, null, false, null,
            masterGameYear, claimResult.BestSlot!.LeagueSlotID, request.PickNumber, request.OverallPickNumber, null, null, draftID);

        LeagueAction leagueAction = new LeagueAction(request, _clock.GetCurrentInstant(), managerAction, draftID.HasValue, request.AutoDraft);
        await _fantasyCriticRepo.AddPublisherGame(playerGame, leagueAction);
        if (managerAction)
        {
            await _discordPushService.SendLeagueManagerManualPublisherGameMessage(request.Publisher, request.GameName, true, request.CounterPick);
        }
        else
        {
            await _discordPushService.SendLeagueActionMessage(leagueAction);
        }

        return claimResult;
    }

    public async Task<ClaimResult> AssociateGame(AssociateGameDomainRequest request)
    {
        ClaimResult claimResult = GameEligibilityFunctions.CanAssociateGame(request, _clock.GetToday());

        if (!claimResult.Success)
        {
            return claimResult;
        }

        LeagueAction leagueAction = new LeagueAction(request, _clock.GetCurrentInstant());
        await _fantasyCriticRepo.AssociatePublisherGame(request.Publisher, request.PublisherGame, request.MasterGame, leagueAction);

        return claimResult;
    }

    public async Task<ClaimResult> MakePickupBid(LeagueYear leagueYear, Publisher publisher, MasterGame masterGame,
        PublisherGame? conditionalDropPublisherGame, bool counterPick, uint bidAmount, bool allowIneligibleSlot)
    {
        if (bidAmount < leagueYear.Options.MinimumBidAmount)
        {
            return new ClaimResult(new List<ClaimError>() { new ClaimError("That bid does not meet the league's minimum bid.", false) }, null);
        }

        if (bidAmount > publisher.Budget)
        {
            return new ClaimResult(new List<ClaimError>() { new ClaimError("You do not have enough budget to make that bid.", false) }, null);
        }

        IReadOnlyList<PickupBid> pickupBids = await _fantasyCriticRepo.GetActivePickupBids(leagueYear, publisher);
        bool alreadyBidFor = pickupBids.Select(x => x.MasterGame.MasterGameID).Contains(masterGame.MasterGameID);
        if (alreadyBidFor)
        {
            return new ClaimResult(new List<ClaimError>() { new ClaimError("You cannot have two active bids for the same game.", false) }, null);
        }

        IReadOnlyList<DropRequest> activeDropRequests = await _fantasyCriticRepo.GetActiveDropRequests(leagueYear, publisher);

        var specialAuctions = await _fantasyCriticRepo.GetSpecialAuctions(leagueYear);
        var activeSpecialAuctionForGame = specialAuctions.SingleOrDefault(x => !x.Processed && x.MasterGameYear.MasterGame.Equals(masterGame));
        Instant bidProcessingTime = GetProcessingTimeForBid(activeSpecialAuctionForGame);
        var dateOfPotentialAcquisition = bidProcessingTime.ToEasternDate();
        var hasBidSlotAcquisitionPath = BidSlotPathFunctions.HasBidSlotAcquisitionPath(publisher, leagueYear, counterPick,
            dateOfPotentialAcquisition, conditionalDropPublisherGame, activeDropRequests);
        if (!hasBidSlotAcquisitionPath)
        {
            return new ClaimResult(new ClaimError(BidSlotPathFunctions.NoSlotPathError, false));
        }
        
        bool partOfSpecialAuction = activeSpecialAuctionForGame is not null;
        bool counterPickedGameIsManualWillNotRelease = PlayerGameExtensions.CounterPickedGameIsManualWillNotRelease(leagueYear, counterPick, masterGame);
        var claimType = partOfSpecialAuction ? ClaimType.PlacingSpecialAuctionBid : ClaimType.PlacingBid;
        var claimRequest = new ClaimGameDomainRequest(claimType, leagueYear, publisher, masterGame.GameName, counterPick,
            counterPickedGameIsManualWillNotRelease, false, false, masterGame, null, null);

        LeagueSlot? validDropSlot = null;
        if (conditionalDropPublisherGame is not null)
        {
            if (counterPick)
            {
                return new ClaimResult("Cannot make a counter pick bid with a conditional drop.");
            }

            var dropResult = await MakeDropRequestInternal(leagueYear, publisher, conditionalDropPublisherGame, true, bidProcessingTime);
            if (dropResult.Result.IsFailure)
            {
                return new ClaimResult(dropResult.Result.Error);
            }

            validDropSlot = leagueYear.Options.LeagueSlotDictionary[conditionalDropPublisherGame.LeagueSlotID];
        }

        var allTags = await _masterGameRepo.GetMasterGameTags();
        var claimResult = GameEligibilityFunctions.CanClaimGame(claimRequest, bidProcessingTime, validDropSlot, null, false, _clock.GetToday(), allowIneligibleSlot, allTags);
        if (!claimResult.Success)
        {
            return claimResult;
        }

        var nextPriority = pickupBids.Count + 1;
        PickupBid currentBid = new PickupBid(Guid.NewGuid(), publisher, leagueYear, masterGame, conditionalDropPublisherGame, counterPick,
            bidAmount, allowIneligibleSlot, nextPriority, _clock.GetCurrentInstant(), null, null, null, null);
        await _fantasyCriticRepo.CreatePickupBid(currentBid);

        return claimResult;
    }

    public async Task<ClaimResult> QueueGame(LeagueYear leagueYear, Publisher publisher, MasterGame masterGame)
    {
        IReadOnlyList<QueuedGame> queuedGames = await _fantasyCriticRepo.GetQueuedGames(publisher);
        bool alreadyQueued = queuedGames.Select(x => x.MasterGame.MasterGameID).Contains(masterGame.MasterGameID);
        if (alreadyQueued)
        {
            return new ClaimResult(new List<ClaimError>() { new ClaimError("You already have that game queued.", false) }, null);
        }

        var claimRequest = new ClaimGameDomainRequest(ClaimType.Watchlisting, leagueYear, publisher, masterGame.GameName, false, false, false, false, masterGame, null, null);
        var allTags = await _masterGameRepo.GetMasterGameTags();
        var claimResult = GameEligibilityFunctions.CanClaimGame(claimRequest, null, null, null, false, _clock.GetToday(), true, allTags);
        if (!claimResult.Success)
        {
            return claimResult;
        }

        var nextRank = queuedGames.Count + 1;
        QueuedGame queuedGame = new QueuedGame(publisher, masterGame, nextRank, null);
        await _fantasyCriticRepo.QueueGame(queuedGame);

        return claimResult;
    }

    public Task RemoveQueuedGame(QueuedGame queuedGame)
    {
        return _fantasyCriticRepo.RemoveQueuedGame(queuedGame);
    }

    public Task<DropResult> MakeDropRequest(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame)
    {
        return MakeDropRequestInternal(leagueYear, publisher, publisherGame, false, _clock.GetNextBidTime());
    }

    private async Task<DropResult> MakeDropRequestInternal(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame, bool justCheck, Instant bidProcessingTime)
    {
        if (publisherGame.CounterPick)
        {
            return new DropResult(Result.Failure("You can't drop a counter pick."));
        }

        if (publisherGame.MasterGame is null)
        {
            return new DropResult(Result.Failure("You can't drop a game that is not linked to a master game. Please see the FAQ section on dropping games."));
        }

        MasterGame masterGame = publisherGame.MasterGame.MasterGame;
        IReadOnlyList<DropRequest> dropRequests = await _fantasyCriticRepo.GetActiveDropRequests(leagueYear, publisher);
        bool alreadyDropping = dropRequests.Select(x => x.MasterGame.MasterGameID).Contains(masterGame.MasterGameID);
        if (alreadyDropping)
        {
            return new DropResult(Result.Failure("You cannot have two active drop requests for the same game."));
        }

        DropRequest dropRequest = new DropRequest(Guid.NewGuid(), publisher, leagueYear, masterGame, _clock.GetCurrentInstant(), null, null);
        var dropResult = GameEligibilityFunctions.CanDropGame(dropRequest, leagueYear, publisher, _clock.GetToday(), bidProcessingTime);
        if (dropResult.Result.IsFailure)
        {
            return dropResult;
        }

        if (!justCheck)
        {
            await _fantasyCriticRepo.CreateDropRequest(dropRequest);
        }

        return dropResult;
    }

    public async Task<DropResult> UseSuperDrop(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame)
    {
        if (publisher.SuperDropsAvailable < 1)
        {
            return new DropResult(Result.Failure("You do not have any super drops available"));
        }

        var now = _clock.GetCurrentInstant();
        var action = new LeagueAction(publisher, now, "Super Dropped Game", $"Super dropped game '{publisherGame.GameName}'", false);
        var formerPublisherGame = publisherGame.GetFormerPublisherGame(now, "Super dropped by player");
        await _fantasyCriticRepo.SuperDropGame(leagueYear, publisher, publisherGame, formerPublisherGame, action);
        return new DropResult(Result.Success());
    }

    public Task<IReadOnlyList<PickupBid>> GetActiveAcquisitionBids(LeagueYear leagueYear, Publisher publisher)
    {
        return _fantasyCriticRepo.GetActivePickupBids(leagueYear, publisher);
    }

    public Task<IReadOnlyDictionary<LeagueYear, IReadOnlyList<PickupBid>>> GetActiveAcquisitionBids(SupportedYear supportedYear, IReadOnlyList<LeagueYear> allLeagueYears)
    {
        return _fantasyCriticRepo.GetActivePickupBids(supportedYear.Year, allLeagueYears);
    }

    public Task<IReadOnlyList<DropRequest>> GetActiveDropRequests(LeagueYear leagueYear, Publisher publisher)
    {
        return _fantasyCriticRepo.GetActiveDropRequests(leagueYear, publisher);
    }

    public Task<IReadOnlyDictionary<LeagueYear, IReadOnlyList<DropRequest>>> GetActiveDropRequests(SupportedYear supportedYear, IReadOnlyList<LeagueYear> allLeagueYears)
    {
        return _fantasyCriticRepo.GetActiveDropRequests(supportedYear.Year, allLeagueYears);
    }

    public Task<PickupBid?> GetPickupBid(Guid bidID)
    {
        return _fantasyCriticRepo.GetPickupBid(bidID);
    }

    public Task<DropRequest?> GetDropRequest(Guid dropRequest)
    {
        return _fantasyCriticRepo.GetDropRequest(dropRequest);
    }

    public async Task<ClaimResult> EditPickupBid(PickupBid bid, PublisherGame? conditionalDropPublisherGame, uint bidAmount, bool allowIneligibleSlot)
    {
        if (bid.Successful != null)
        {
            return new ClaimResult(new ClaimError("Bid has already been processed", false));
        }

        if (bidAmount < bid.LeagueYear.Options.MinimumBidAmount)
        {
            return new ClaimResult(new ClaimError("That bid does not meet the league's minimum bid.", false));
        }

        if (bidAmount > bid.Publisher.Budget)
        {
            return new ClaimResult(new ClaimError("You do not have enough budget to make that bid.", false));
        }

        var now = _clock.GetCurrentInstant();
        var activeSpecialAuctionForGame = await GetActiveSpecialAuctionForGame(bid.LeagueYear, bid.MasterGame);
        if (activeSpecialAuctionForGame is not null && activeSpecialAuctionForGame.IsLocked(now))
        {
            return new ClaimResult(new ClaimError("Can't edit a bid after the special auction has locked.", false));
        }
        var bidProcessingTime = GetProcessingTimeForBid(activeSpecialAuctionForGame);
        var dateOfPotentialAcquisition = bidProcessingTime.ToEasternDate();

        LeagueSlot? validDropSlot = null;
        if (conditionalDropPublisherGame is not null)
        {
            if (bid.CounterPick)
            {
                return new ClaimResult("Cannot make a counter pick bid with a conditional drop.");
            }

            var dropResult = await MakeDropRequestInternal(bid.LeagueYear, bid.Publisher, conditionalDropPublisherGame, true, bidProcessingTime);
            if (dropResult.Result.IsFailure)
            {
                return new ClaimResult(dropResult.Result.Error);
            }

            validDropSlot = bid.LeagueYear.Options.LeagueSlotDictionary[conditionalDropPublisherGame.LeagueSlotID];
        }

        IReadOnlyList<DropRequest> activeDropRequests = await _fantasyCriticRepo.GetActiveDropRequests(bid.LeagueYear, bid.Publisher);

        var hasBidSlotAcquisitionPath = BidSlotPathFunctions.HasBidSlotAcquisitionPath(bid.Publisher, bid.LeagueYear, bid.CounterPick,
            dateOfPotentialAcquisition, conditionalDropPublisherGame, activeDropRequests);
        if (!hasBidSlotAcquisitionPath)
        {
            return new ClaimResult(new ClaimError(BidSlotPathFunctions.NoSlotPathError, false));
        }

        MasterGameWithEligibilityFactors eligibilityFactors = bid.LeagueYear.GetEligibilityFactorsForMasterGame(bid.MasterGame, dateOfPotentialAcquisition);
        
        var allTags = await _masterGameRepo.GetMasterGameTags();
        var slotResult = SlotEligibilityFunctions.GetPublisherSlotAcquisitionResult(bid.Publisher, bid.LeagueYear, eligibilityFactors, bid.CounterPick, validDropSlot, false, dateOfPotentialAcquisition, false, allowIneligibleSlot, allTags);
        if (slotResult.Slot is null)
        {
            return new ClaimResult(slotResult.ClaimErrors, null);
        }

        await _fantasyCriticRepo.EditPickupBid(bid, conditionalDropPublisherGame, bidAmount, allowIneligibleSlot);

        return new ClaimResult(slotResult.Slot);
    }

    public async Task<Result> RemovePickupBid(PickupBid bid)
    {
        bool canCancelBid = CanCancelBid(bid.LeagueYear, bid.CounterPick, bid.Timestamp);
        if (!canCancelBid)
        {
            return Result.Failure("You can't cancel a bid after it has been made public.");
        }

        var now = _clock.GetCurrentInstant();
        var activeSpecialAuctionForGame = await GetActiveSpecialAuctionForGame(bid.LeagueYear, bid.MasterGame);
        if (activeSpecialAuctionForGame is not null && activeSpecialAuctionForGame.IsLocked(now))
        {
            return Result.Failure("Can't cancel a bid after the special auction has locked.");
        }

        if (bid.Successful != null)
        {
            return Result.Failure("Bid has already been processed");
        }

        await _fantasyCriticRepo.RemovePickupBid(bid);
        return Result.Success();
    }

    private bool CanCancelBid(LeagueYear leagueYear, bool counterPick, Instant bidTimestamp)
    {
        bool inPublicBidWindow = IsInPublicBiddingWindow(leagueYear);
        if (!inPublicBidWindow)
        {
            return true;
        }

        if (counterPick && leagueYear.Options.PickupSystem.CounterPickBidsAreUnaffectedByPublicBidding)
        {
            return true;
        }

        bool bidWasPlacedDuringPublicBidWindow = WasBidPlacedDuringPublicBiddingWindow(leagueYear, bidTimestamp);
        if (bidWasPlacedDuringPublicBidWindow)
        {
            return true;
        }

        //At this point, this is a bid placed before bids were revealed, and cannot be cancelled.
        return false;
    }

    public async Task<Result> RemoveDropRequest(DropRequest dropRequest)
    {
        if (dropRequest.Successful != null)
        {
            return Result.Failure("Drop request has already been processed");
        }

        IReadOnlyList<PickupBid> activeBids = await _fantasyCriticRepo.GetActivePickupBids(dropRequest.LeagueYear, dropRequest.Publisher);
        IReadOnlyList<DropRequest> activeDropRequests = await _fantasyCriticRepo.GetActiveDropRequests(dropRequest.LeagueYear, dropRequest.Publisher);

        // A drop can't be part of a special auction, so we can pass null here.
        var dateOfPotentialAcquisition = GetProcessingTimeForBid(null).ToEasternDate();
        var wouldBlockDropRemoval = BidSlotPathFunctions.WouldBlockDropRemoval(dropRequest.Publisher, dropRequest.LeagueYear, dropRequest,
            dateOfPotentialAcquisition, activeDropRequests, activeBids);
        if (wouldBlockDropRemoval)
        {
            return Result.Failure(BidSlotPathFunctions.DropRemovalBlockedError);
        }

        await _fantasyCriticRepo.RemoveDropRequest(dropRequest);
        return Result.Success();
    }

    public async Task<PublicBiddingSet?> GetPublicBiddingGames(LeagueYear leagueYear, IReadOnlyList<SpecialAuction> activeSpecialAuctions)
    {
        var isInPublicWindow = IsInPublicBiddingWindow(leagueYear);
        if (!isInPublicWindow)
        {
            return null;
        }

        var activeBidsForLeague = await _fantasyCriticRepo.GetActivePickupBids(leagueYear);
        var masterGameYears = await _masterGameRepo.GetMasterGameYears(leagueYear.Year);
        var masterGameYearDictionary = masterGameYears.ToDictionary(x => x.MasterGame.MasterGameID);

        return GetPublicBiddingGames(leagueYear, activeBidsForLeague, activeSpecialAuctions, masterGameYearDictionary);
    }

    public PublicBiddingSet? GetPublicBiddingGames(LeagueYear leagueYear, IReadOnlyList<PickupBid> activeBidsForLeague, IReadOnlyList<SpecialAuction> activeSpecialAuctions,
        IReadOnlyDictionary<Guid, MasterGameYear> masterGameYearDictionary)
    {
        var isInPublicWindow = IsInPublicBiddingWindow(leagueYear);
        if (!isInPublicWindow)
        {
            return null;
        }

        var currentDate = _clock.GetToday();
        var dateOfPotentialAcquisition = _clock.GetNextBidTime().ToEasternDate();

        var pickupSystem = leagueYear.Options.PickupSystem;
        var specialAuctionGames = activeSpecialAuctions.Select(x => x.MasterGameYear.MasterGame).ToHashSet();
        var bidsToShow = activeBidsForLeague.Where(x => !specialAuctionGames.Contains(x.MasterGame)).ToList();

        var visibleBids = bidsToShow;
        if (pickupSystem.CounterPickGamesAreHiddenDuringPublicBidding)
        {
            visibleBids = visibleBids.Where(x => !x.CounterPick).ToList();
        }

        var distinctBids = visibleBids.DistinctBy(x => x.MasterGame).OrderBy(x => x.MasterGame.GameName);
        List<PublicBiddingMasterGame> masterGameYears = [];
        foreach (var bid in distinctBids)
        {
            var masterGameYear = masterGameYearDictionary[bid.MasterGame.MasterGameID];
            var claimResult = GameEligibilityFunctions.GetGenericSlotMasterGameErrors(leagueYear, bid.MasterGame, ClaimType.CheckingPublicBids,
                bid.CounterPick, false, currentDate, dateOfPotentialAcquisition);
            masterGameYears.Add(new PublicBiddingMasterGame(masterGameYear, bid.CounterPick, claimResult));
        }

        var publicBidTime = GetCurrentWeekPublicBidTime();
        return new PublicBiddingSet(masterGameYears, publicBidTime, AnyHiddenCounterPickBids(pickupSystem, bidsToShow));
    }

    /// <summary>
    /// Answers the single yes/no question the semi-public counter pick system reveals: is anything at all being counter picked?
    /// Nothing else about those bids - not which games, not how many - leaves this method, so there is nothing for a publisher to
    /// work backwards from.
    /// </summary>
    private static bool AnyHiddenCounterPickBids(PickupSystem pickupSystem, IEnumerable<PickupBid> activeBidsForLeague)
        => pickupSystem.RevealsWhetherAnyCounterPicksExist && activeBidsForLeague.Any(x => x.CounterPick);

    public Result ValidatePublicBid(LeagueYear leagueYear, MasterGame masterGame, bool counterPick, PublicBiddingSet? publicBiddingSet, IEnumerable<SpecialAuction> activeSpecialAuctions)
    {
        if (publicBiddingSet is null)
        {
            return Result.Success();
        }

        var pickupSystem = leagueYear.Options.PickupSystem;
        if (counterPick && pickupSystem.CounterPickBidsAreUnaffectedByPublicBidding)
        {
            return Result.Success();
        }

        if (activeSpecialAuctions.Select(x => x.MasterGameYear.MasterGame).Contains(masterGame))
        {
            return Result.Success();
        }

        if (counterPick && pickupSystem.RevealsWhetherAnyCounterPicksExist)
        {
            //The league was told only whether anything is being counter picked. While that answer is already "yes", one more counter
            //pick bid cannot change it, so bidding stays open. While it is "no", any counter pick bid at all would flip it.
            if (publicBiddingSet.AnyHiddenCounterPickBids)
            {
                return Result.Success();
            }

            return Result.Failure("No counter pick bids were placed before bids were revealed, so counter pick bidding is closed for this week.");
        }

        if (publicBiddingSet.MasterGames.Select(x => x.MasterGameYear.MasterGame).Contains(masterGame))
        {
            return Result.Success();
        }

        return Result.Failure("During the public bidding window, you can only bid on a game that is already being bid on by at least one player.");
    }

    public async Task<IReadOnlyList<LeagueYearPublicBiddingSet>> GetPublicBiddingGames(int year)
    {
        var leagueYears = await _fantasyCriticRepo.GetLeagueYears(year);
        var activeBidsByLeague = await _fantasyCriticRepo.GetActivePickupBids(year, leagueYears);

        var currentDate = _clock.GetToday();
        var dateOfPotentialAcquisition = _clock.GetNextBidTime().ToEasternDate();

        List<LeagueYearPublicBiddingSet> publicBiddingSets = [];
        foreach (var activeBidsForLeague in activeBidsByLeague)
        {
            if (!activeBidsForLeague.Key.IsPublicBiddingValid)
            {
                continue;
            }

            var pickupSystem = activeBidsForLeague.Key.Options.PickupSystem;
            var visibleBids = activeBidsForLeague.Value;
            if (pickupSystem.CounterPickGamesAreHiddenDuringPublicBidding)
            {
                visibleBids = visibleBids.Where(x => !x.CounterPick).ToList();
            }

            var distinctBids = visibleBids.DistinctBy(x => x.MasterGame).OrderBy(x => x.MasterGame.GameName);
            List<PublicBiddingMasterGame> masterGameYears = [];
            foreach (var bid in distinctBids)
            {
                var masterGameYear = await _masterGameRepo.GetMasterGameYearOrThrow(bid.MasterGame.MasterGameID, activeBidsForLeague.Key.Year);
                var claimResult = GameEligibilityFunctions.GetGenericSlotMasterGameErrors(activeBidsForLeague.Key,
                    bid.MasterGame, ClaimType.CheckingPublicBids, bid.CounterPick, false, currentDate, dateOfPotentialAcquisition);
                masterGameYears.Add(new PublicBiddingMasterGame(masterGameYear, bid.CounterPick, claimResult));
            }

            publicBiddingSets.Add(new LeagueYearPublicBiddingSet(activeBidsForLeague.Key, masterGameYears,
                AnyHiddenCounterPickBids(pickupSystem, activeBidsForLeague.Value)));
        }

        return publicBiddingSets;
    }

    public bool IsInPublicBiddingWindow(LeagueYear leagueYear)
    {
        if (!leagueYear.IsPublicBiddingValid)
        {
            return false;
        }

        var currentTime = _clock.GetCurrentInstant();
        var publicBidDateTime = GetCurrentWeekPublicBidTime();

        return currentTime >= publicBidDateTime;
    }

    public bool WasBidPlacedDuringPublicBiddingWindow(LeagueYear leagueYear, Instant bidTimestamp)
    {
        if (!leagueYear.IsPublicBiddingValid)
        {
            return false;
        }

        var publicBidDateTime = GetCurrentWeekPublicBidTime();
        return bidTimestamp >= publicBidDateTime;
    }

    public Instant GetCurrentWeekPublicBidTime()
    {
        var previousBidTime = _clock.GetPreviousBidTime();
        LocalDate previousBidDate = previousBidTime.InZone(TimeExtensions.EasternTimeZone).LocalDateTime.Date;
        var publicBidDate = previousBidDate.Next(TimeExtensions.PublicBiddingRevealDay);
        var publicBidDateTime = (publicBidDate + TimeExtensions.PublicBiddingRevealTime)
            .InZoneStrictly(TimeExtensions.EasternTimeZone)
            .ToInstant();
        return publicBidDateTime;
    }

    public async Task<Result> CreateSpecialAuction(LeagueYear leagueYear, MasterGameYear masterGameYear, Instant scheduledEndTime)
    {
        var now = _clock.GetCurrentInstant();
        var today = now.ToEasternDate();
        var masterGame = masterGameYear.MasterGame;

        if (masterGame.ReleaseDate.HasValue)
        {
            if (masterGame.IsReleased(today) && masterGame.ReleaseDate.Value != today)
            {
                return Result.Failure("That game is already released.");
            }

            var oneDayBufferMaxTime = (masterGame.ReleaseDate.Value.PlusDays(1) + new LocalTime(23, 59, 0)).InZoneStrictly(TimeExtensions.EasternTimeZone).ToInstant();
            if (scheduledEndTime > oneDayBufferMaxTime)
            {
                return Result.Failure("Your scheduled end time is too far after the game's release. The system allows up to a one day buffer.");
            }
        }

        var nextBidTime = _clock.GetNextBidTime();
        if (scheduledEndTime > nextBidTime)
        {
            return Result.Failure("The end time must be before the next time that bids process.");
        }

        var closeToNextBidTime = nextBidTime.Minus(Duration.FromHours(1));
        if (scheduledEndTime > closeToNextBidTime)
        {
            return Result.Failure("The end time must be at least an hour before the next time that bids process.");
        }

        //An hour's margin, like bid time's, so it never locks in the same scheduler wake as the end of year rollover.
        var endOfYear = new LocalDate(leagueYear.Year + 1, 1, 1).AtStartOfDayInZone(TimeExtensions.EasternTimeZone).ToInstant();
        if (scheduledEndTime > endOfYear.Minus(Duration.FromHours(1)))
        {
            return Result.Failure($"The end time must be at least an hour before the end of {leagueYear.Year}.");
        }

        var oneHourAway = now.Plus(Duration.FromHours(1));
        if (scheduledEndTime < oneHourAway)
        {
            return Result.Failure("The end time must be at least one hour from now.");
        }

        var allCurrentPublisherGames = leagueYear.Publishers
            .SelectMany(x => x.PublisherGames)
            .Where(x => !x.CounterPick && x.MasterGame is not null)
            .Select(x => x.MasterGame!.MasterGame)
            .Distinct()
            .ToHashSet();

        if (allCurrentPublisherGames.Contains(masterGame))
        {
            return Result.Failure("A player in the league already has that game.");
        }

        var existingSpecialAuction = await GetActiveSpecialAuctionForGame(leagueYear, masterGame);
        if (existingSpecialAuction is not null)
        {
            return Result.Failure("There is already a special auction for that game.");
        }

        var nycEndDate = scheduledEndTime.ToEasternDate();
        MasterGameWithEligibilityFactors eligibilityFactors = leagueYear.GetEligibilityFactorsForMasterGame(masterGame, nycEndDate);
        var claimErrors = SlotEligibilityFunctions.GetClaimErrorsForLeagueYear(eligibilityFactors, false);
        if (claimErrors.Any())
        {
            string joinedString = string.Join("\n", claimErrors.Select(x => $"• {x.Error}"));
            return Result.Failure(joinedString);
        }

        var specialAuction = new SpecialAuction(Guid.NewGuid(), leagueYear.Key, masterGameYear, now, scheduledEndTime, false);

        string actionDescription = $"Created special auction for '{masterGame.GameName}'.";
        LeagueManagerAction action = new LeagueManagerAction(leagueYear.Key, now, "Created Special Auction", actionDescription);

        await _fantasyCriticRepo.CreateSpecialAuction(specialAuction, action);
        await _discordPushService.SendSpecialAuctionMessage(specialAuction, "create");

        return Result.Success();
    }

    public async Task<IReadOnlyList<SpecialAuction>> GetActiveSpecialAuctionsForLeague(LeagueYear leagueYear)
    {
        var allSpecialAuctions = await _fantasyCriticRepo.GetSpecialAuctions(leagueYear);
        var activeSpecialAuctions = allSpecialAuctions.Where(x => !x.Processed).ToList();
        return activeSpecialAuctions;
    }

    public Task<SpecialAuction?> GetActiveSpecialAuctionForGame(LeagueYear leagueYear, MasterGame masterGame)
    {
        return GetActiveSpecialAuctionForGame(leagueYear, masterGame.MasterGameID);
    }

    public async Task<SpecialAuction?> GetActiveSpecialAuctionForGame(LeagueYear leagueYear, Guid masterGameID)
    {
        var activeSpecialAuctions = await GetActiveSpecialAuctionsForLeague(leagueYear);
        return activeSpecialAuctions.SingleOrDefault(x => x.MasterGameYear.MasterGame.MasterGameID.Equals(masterGameID));
    }

    public async Task<Result> CancelSpecialAuction(LeagueYear leagueYear, SpecialAuction specialAuction)
    {
        var now = _clock.GetCurrentInstant();
        if (specialAuction.Processed || specialAuction.IsLocked(now))
        {
            return Result.Failure("That special auction has already ended.");
        }

        var cutoff = specialAuction.ScheduledEndTime.Minus(Duration.FromMinutes(10));
        if (now > cutoff)
        {
            return Result.Failure("You can't cancel a special auction within 10 minutes of it ending.");
        }

        string actionDescription = $"Cancelled special auction for '{specialAuction.MasterGameYear.MasterGame.GameName}'.";
        LeagueManagerAction action = new LeagueManagerAction(leagueYear.Key, now, "Cancelled Special Auction", actionDescription);

        await _fantasyCriticRepo.CancelSpecialAuction(specialAuction, action);
        await _discordPushService.SendSpecialAuctionMessage(specialAuction, "cancel");
        return Result.Success();
    }

    private Instant GetProcessingTimeForBid(SpecialAuction? specialAuction) => specialAuction?.ScheduledEndTime ?? _clock.GetNextBidTime();
}
