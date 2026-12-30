using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Results;
using FantasyCritic.Lib.Extensions;

namespace FantasyCritic.Lib.BusinessLogicFunctions;

public static class GameEligibilityFunctions
{
    public static ClaimResult CanClaimGame(ClaimGameDomainRequest request, Instant? nextBidTime, LeagueSlot? validDropSlot, Guid? draftID,
        bool counterPickWillBeConditionallyDropped, LocalDate currentDate, bool allowIneligibleSlot, IReadOnlyList<MasterGameTag> allTags)
    {
        var dateOfPotentialAcquisition = currentDate;
        if (nextBidTime.HasValue)
        {
            dateOfPotentialAcquisition = nextBidTime.Value.ToEasternDate();
        }

        var leagueYear = request.LeagueYear;

        List<ClaimError> claimErrors = [];

        var basicErrors = GetBasicErrors(leagueYear.League, request.Publisher);
        claimErrors.AddRange(basicErrors);

        if (request.MasterGame is not null)
        {
            var masterGameErrors = GetGenericSlotMasterGameErrors(leagueYear, request.MasterGame, request.ClaimType,
                request.CounterPick, request.CounterPickedGameIsManualWillNotRelease, currentDate, dateOfPotentialAcquisition);
            claimErrors.AddRange(masterGameErrors);
        }

        if (counterPickWillBeConditionallyDropped)
        {
            claimErrors.Add(new ClaimError("Game has been dropped by the other player.", false));
            return new ClaimResult(claimErrors, null);
        }

        LeaguePublisherGameSet gameSet = new LeaguePublisherGameSet(request.Publisher.PublisherID, leagueYear.Publishers);
        bool thisPlayerAlreadyHas = gameSet.ThisPlayerStandardGames.ContainsGame(request);
        bool gameAlreadyClaimed = gameSet.OtherPlayerStandardGames.ContainsGame(request);
        if (!request.CounterPick)
        {
            if (gameAlreadyClaimed)
            {
                claimErrors.Add(new ClaimError("Cannot claim a game that someone already has.", false));
            }

            if (thisPlayerAlreadyHas)
            {
                claimErrors.Add(new ClaimError("Cannot claim a game that you already have.", false));
            }
        }

        if (request.CounterPick)
        {
            bool otherPlayerHasCounterPick = gameSet.OtherPlayerCounterPicks.ContainsGame(request);
            if (otherPlayerHasCounterPick)
            {
                claimErrors.Add(new ClaimError("Cannot counter pick a game that someone else has already counter picked.", false));
            }
            bool thisPlayerHasCounterPick = gameSet.ThisPlayerCounterPicks.ContainsGame(request);
            if (thisPlayerHasCounterPick)
            {
                claimErrors.Add(new ClaimError("You already have that counter pick.", false));
            }

            bool otherPlayerHasDraftGame = gameSet.OtherPlayerStandardGames.ContainsGame(request);
            if (!otherPlayerHasDraftGame)
            {
                claimErrors.Add(new ClaimError("Cannot counter pick a game that no other player is publishing.", false));
            }

            if (gameSet.ThisPlayerCounterPicks.Count == request.LeagueYear.Options.CounterPicks)
            {
                claimErrors.Add(new ClaimError("You do not have any available counter pick slots.", false));
            }

            if (draftID.HasValue && request.MasterGame is not null)
            {
                var activeDraft = request.LeagueYear.Drafts.Single(d => d.DraftID == draftID.Value);
                if (activeDraft.CounterPicksMustBeFromThisDraft)
                {
                    bool otherPlayerHasGameFromThisDraft = gameSet.OtherPlayerStandardGames
                        .Any(pg => pg.MasterGame is not null
                            && pg.MasterGame.MasterGame.MasterGameID == request.MasterGame.MasterGameID
                            && pg.DraftID == activeDraft.DraftID);
                    if (!otherPlayerHasGameFromThisDraft)
                    {
                        claimErrors.Add(new ClaimError("That game was not drafted in this draft.", false));
                    }
                }
            }
        }

        MasterGameWithEligibilityFactors? eligibilityFactors = null;
        if (request.MasterGame is not null)
        {
            eligibilityFactors = leagueYear.GetEligibilityFactorsForMasterGame(request.MasterGame, dateOfPotentialAcquisition);
        }

        var slotResult = SlotEligibilityFunctions.GetPublisherSlotAcquisitionResult(request.Publisher, leagueYear, eligibilityFactors,
            request.CounterPick, validDropSlot, request.ClaimType.AcquiringNow, dateOfPotentialAcquisition, request.ManagerOverride, allowIneligibleSlot, allTags);
        if (slotResult.Slot is null)
        {
            claimErrors.AddRange(slotResult.ClaimErrors);
            return new ClaimResult(claimErrors, null);
        }

        var result = new ClaimResult(claimErrors, slotResult.Slot);
        if (result.Overridable && request.ManagerOverride)
        {
            return new ClaimResult(slotResult.Slot);
        }

        return result;
    }

    public static DropResult CanDropGame(DropRequest request, LeagueYear leagueYear, Publisher publisher, LocalDate currentDate, Instant? nextDropTime)
    {
        var dateOfPotentialDrop = currentDate;
        if (nextDropTime.HasValue)
        {
            dateOfPotentialDrop = nextDropTime.Value.ToEasternDate();
        }

        List<ClaimError> dropErrors = [];

        var basicErrors = GetBasicErrors(leagueYear.League, publisher);
        dropErrors.AddRange(basicErrors);

        var masterGameErrors = GetGenericSlotMasterGameErrors(leagueYear, request.MasterGame, ClaimType.Dropping, false, false, currentDate, dateOfPotentialDrop);
        dropErrors.AddRange(masterGameErrors);

        //Drop limits
        var publisherGame = publisher.GetPublisherGame(request.MasterGame, false);
        if (publisherGame is null)
        {
            return new DropResult(Result.Failure("Cannot drop a game that you do not have"));
        }
        if (dropErrors.Any())
        {
            return new DropResult(Result.Failure("Game is no longer eligible for dropping."));
        }
        bool gameWasDrafted = publisherGame.OverallPickNumber.HasValue;
        if (!gameWasDrafted && leagueYear.Options.DropOnlyDraftGames)
        {
            return new DropResult(Result.Failure("You can only drop games that you drafted due to your league settings."));
        }

        var otherPublishers = leagueYear.GetAllPublishersExcept(publisher);
        bool gameWasCounterPicked = otherPublishers
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.CounterPick)
            .ContainsGame(request.MasterGame);
        if (gameWasCounterPicked && leagueYear.Options.CounterPicksBlockDrops)
        {
            return new DropResult(Result.Failure("You cannot drop that game because it was counter picked."));
        }

        var releaseStatus = publisherGame.WillRelease(leagueYear);
        bool gameCouldRelease = releaseStatus.CountAsWillRelease;
        if (releaseStatus == WillReleaseStatus.MightRelease)
        {
            if (leagueYear.Options.MightReleaseDroppableDate.HasValue && dateOfPotentialDrop >=
                leagueYear.Options.MightReleaseDroppableDate.Value.InYear(dateOfPotentialDrop.Year))
            {
                gameCouldRelease = false;
            }
        }

        var acquisitionDate = publisherGame.Timestamp.ToEasternDate();
        bool gameIsEligibleInAnySlots = leagueYear.GameIsEligibleInAnySlot(request.MasterGame, acquisitionDate, false);

        var system = leagueYear.Options.IneligibleGameSystem;
        if (system.Equals(IneligibleGameSystem.FreelyDroppable) && !gameIsEligibleInAnySlots)
        {
            return new DropResult(Result.Success());
        }

        if (system.Equals(IneligibleGameSystem.DroppableAsWillNotRelease) && !gameIsEligibleInAnySlots)
        {
            gameCouldRelease = false;
        }

        var dropResult = publisher.CanDropGame(gameCouldRelease, leagueYear.Options, false);
        return new DropResult(dropResult);
    }

    public static DropResult CanConditionallyDropGame(PickupBid request, LeagueYear leagueYear, Publisher publisher, Instant? nextBidTime, LocalDate currentDate)
    {
        List<ClaimError> dropErrors = [];

        var basicErrors = GetBasicErrors(leagueYear.League, publisher);
        dropErrors.AddRange(basicErrors);

        var dateOfPotentialDrop = currentDate;
        if (nextBidTime.HasValue)
        {
            dateOfPotentialDrop = nextBidTime.Value.ToEasternDate();
        }

        if (request.ConditionalDropPublisherGame?.MasterGame is null)
        {
            throw new Exception($"Invalid conditional drop for bid: {request.BidID}");
        }

        var masterGameErrors = GetGenericSlotMasterGameErrors(leagueYear, request.ConditionalDropPublisherGame.MasterGame.MasterGame, ClaimType.Dropping,
            false, false, currentDate, dateOfPotentialDrop);
        dropErrors.AddRange(masterGameErrors);

        //Drop limits
        var publisherGame = publisher.GetPublisherGameByPublisherGameID(request.ConditionalDropPublisherGame.PublisherGameID);
        if (publisherGame is null)
        {
            return new DropResult(Result.Failure("Cannot drop a game that you do not have"));
        }
        if (dropErrors.Any())
        {
            return new DropResult(Result.Failure("Game is no longer eligible for dropping."));
        }
        bool gameWasDrafted = publisherGame.OverallPickNumber.HasValue;
        if (!gameWasDrafted && leagueYear.Options.DropOnlyDraftGames)
        {
            return new DropResult(Result.Failure("You can only drop games that you drafted due to your league settings."));
        }

        var otherPublishers = leagueYear.GetAllPublishersExcept(publisher);
        bool gameWasCounterPicked = otherPublishers
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.CounterPick)
            .ContainsGame(request.ConditionalDropPublisherGame.MasterGame.MasterGame);
        if (gameWasCounterPicked && leagueYear.Options.CounterPicksBlockDrops)
        {
            return new DropResult(Result.Failure("You cannot drop that game because it was counter picked."));
        }

        var releaseStatus = publisherGame.WillRelease(leagueYear);
        bool gameCouldRelease = releaseStatus.CountAsWillRelease;
        if (releaseStatus == WillReleaseStatus.MightRelease)
        {
            if (leagueYear.Options.MightReleaseDroppableDate.HasValue && dateOfPotentialDrop >=
                leagueYear.Options.MightReleaseDroppableDate.Value.InYear(dateOfPotentialDrop.Year))
            {
                gameCouldRelease = false;
            }
        }

        var conditionalMasterGame = request.ConditionalDropPublisherGame.MasterGame.MasterGame;

        var acquisitionDate = publisherGame.Timestamp.ToEasternDate();
        bool gameIsEligibleInAnySlots = leagueYear.GameIsEligibleInAnySlot(conditionalMasterGame, acquisitionDate, false);

        if (leagueYear.Options.IneligibleGameSystem.Equals(IneligibleGameSystem.FreelyDroppable) && !gameIsEligibleInAnySlots)
        {
            return new DropResult(Result.Success());
        }

        if (leagueYear.Options.IneligibleGameSystem.Equals(IneligibleGameSystem.DroppableAsWillNotRelease) && !gameIsEligibleInAnySlots)
        {
            gameCouldRelease = false;
        }

        var dropResult = publisher.CanDropGame(gameCouldRelease, leagueYear.Options, false);
        return new DropResult(dropResult);
    }

    public static ClaimResult CanAssociateGame(AssociateGameDomainRequest request, LocalDate currentDate)
    {
        List<ClaimError> associationErrors = [];
        var basicErrors = GetBasicErrors(request.LeagueYear.League, request.Publisher);
        associationErrors.AddRange(basicErrors);
        var leagueYear = request.LeagueYear;

        var dateOfPotentialAcquisition = currentDate;

        IReadOnlyList<ClaimError> masterGameErrors = GetGenericSlotMasterGameErrors(leagueYear, request.MasterGame,
            ClaimType.Associating, request.PublisherGame.CounterPick, false, currentDate, dateOfPotentialAcquisition);
        associationErrors.AddRange(masterGameErrors);

        LeaguePublisherGameSet gameSet = new LeaguePublisherGameSet(request.Publisher.PublisherID, request.LeagueYear.Publishers);

        bool thisPlayerAlreadyHas = gameSet.ThisPlayerStandardGames.ContainsGame(request.MasterGame);
        bool gameAlreadyClaimed = gameSet.OtherPlayerStandardGames.ContainsGame(request.MasterGame);
        if (!request.PublisherGame.CounterPick)
        {
            if (gameAlreadyClaimed)
            {
                associationErrors.Add(new ClaimError("Cannot claim a game that someone already has.", false));
            }

            if (thisPlayerAlreadyHas)
            {
                associationErrors.Add(new ClaimError("Cannot claim a game that you already have.", false));
            }
        }

        if (request.PublisherGame.CounterPick)
        {
            bool otherPlayerHasCounterPick = gameSet.OtherPlayerCounterPicks.ContainsGame(request.MasterGame);
            if (otherPlayerHasCounterPick)
            {
                associationErrors.Add(new ClaimError("Cannot counter pick a game that someone else has already counter picked.", false));
            }
            bool thisPlayerHasCounterPick = gameSet.ThisPlayerCounterPicks.ContainsGame(request.MasterGame);
            if (thisPlayerHasCounterPick)
            {
                associationErrors.Add(new ClaimError("You already have that counter pick.", false));
            }

            bool otherPlayerHasDraftGame = gameSet.OtherPlayerStandardGames.ContainsGame(request.MasterGame);
            if (!otherPlayerHasDraftGame)
            {
                associationErrors.Add(new ClaimError("Cannot counter pick a game that no other player is publishing.", false));
            }
        }

        var slot = request.LeagueYear.Options.LeagueSlotDictionary[request.PublisherGame.LeagueSlotID];
        var result = new ClaimResult(associationErrors, slot);
        if (result.Overridable && request.ManagerOverride)
        {
            return new ClaimResult(slot);
        }

        return result;
    }

    private static IReadOnlyList<ClaimError> GetBasicErrors(League league, Publisher publisher)
    {
        List<ClaimError> claimErrors = [];

        bool isInLeague = (publisher.LeagueYearKey.LeagueID == league.LeagueID);
        if (!isInLeague)
        {
            claimErrors.Add(new ClaimError("User is not in that league.", false));
        }

        if (!league.Years.Any(x => x.Year == publisher.LeagueYearKey.Year))
        {
            claimErrors.Add(new ClaimError("League is not active for that year.", false));
        }

        return claimErrors;
    }

    public static IReadOnlyList<ClaimError> GetGenericSlotMasterGameErrors(LeagueYear leagueYear, MasterGame masterGame, ClaimType claimType,
        bool counterPick, bool counterPickedGameIsManualWillNotRelease, LocalDate currentDate, LocalDate dateOfPotentialAcquisition)
    {
        bool drafting = claimType.Equals(ClaimType.Drafting);
        bool bidding = claimType.PartOfBiddingProcess;
        bool dropping = claimType.Equals(ClaimType.Dropping);
        bool partOfSpecialAuction = claimType.PartOfSpecialAuction;

        MasterGameWithEligibilityFactors eligibilityFactors = leagueYear.GetEligibilityFactorsForMasterGame(masterGame, dateOfPotentialAcquisition);
        List<ClaimError> claimErrors = [];

        bool manuallyEligible = eligibilityFactors.OverridenEligibility.HasValue && eligibilityFactors.OverridenEligibility.Value && !dropping;
        bool released = masterGame.IsReleased(currentDate);
        if (released && !partOfSpecialAuction)
        {
            claimErrors.Add(new ClaimError("That game has already been released.", true));
        }

        if (currentDate != dateOfPotentialAcquisition && !partOfSpecialAuction)
        {
            bool releaseBeforeNextBids = masterGame.IsReleased(dateOfPotentialAcquisition);
            if (releaseBeforeNextBids)
            {
                if (!dropping)
                {
                    claimErrors.Add(new ClaimError("That game will release before bids are processed.", true));
                }
                else
                {
                    claimErrors.Add(new ClaimError("That game will release before drops are processed.", true));
                }
            }
        }

        int year = leagueYear.Year;
        if (released && masterGame.ReleaseDate.HasValue && masterGame.ReleaseDate.Value.Year < year)
        {
            claimErrors.Add(new ClaimError($"That game was released prior to the start of {year}.", false));
        }

        bool couldRelease = masterGame.CouldReleaseInYear(year) && !counterPickedGameIsManualWillNotRelease;
        bool couldGetEarlyAccessPoints = leagueYear.Options.ReleaseSystem.Equals(ReleaseSystem.OnlyNeedsScore) &&
            (masterGame.EarlyAccessReleaseDate.HasValue || masterGame.Tags.Any(x => x.Name.Contains("EarlyAccess", StringComparison.InvariantCultureIgnoreCase)));
        if ((!dropping && !released && !couldRelease && !manuallyEligible && !couldGetEarlyAccessPoints) || (counterPick && !couldRelease))
        {
            claimErrors.Add(new ClaimError($"That game is not scheduled to be released in {year}.", true));
        }

        if (counterPick && !drafting)
        {
            bool managerCanOverride = !bidding;
            if (masterGame.DelayContention)
            {
                claimErrors.Add(new ClaimError("That game is in 'delay contention', and therefore cannot be counter picked.", managerCanOverride));
            }

            var releaseStatus = masterGame.GetWillReleaseStatus(year);
            if (releaseStatus == WillReleaseStatus.MightRelease)
            {
                if (leagueYear.MightReleaseDroppableDate.HasValue && dateOfPotentialAcquisition >= leagueYear.MightReleaseDroppableDate.Value)
                {
                    claimErrors.Add(new ClaimError($"That game may not release in {year}, and your league is past the 'might release droppable' date, therefore this game cannot be counter picked.", managerCanOverride));
                }
            }

            bool confirmedWillRelease = masterGame.ReleaseDate.HasValue && masterGame.ReleaseDate.Value.Year == year;
            bool acquiringAfterDeadline = dateOfPotentialAcquisition >= leagueYear.CounterPickDeadline;
            if (!confirmedWillRelease && acquiringAfterDeadline && couldRelease)
            {
                claimErrors.Add(new ClaimError($"That game does not have a confirmed release date in {year}, and the 'counter pick deadline' has already passed (or will have by the time bids process).", managerCanOverride));
            }
        }

        bool willNotRelease = !masterGame.WillReleaseInYear(year);
        bool releaseRequiredForPoints = leagueYear.Options.ReleaseSystem.Equals(ReleaseSystem.MustBeReleased);
        bool willNotReleaseAndMustRelease = willNotRelease && releaseRequiredForPoints;
        bool hasScore = masterGame.CriticScore.HasValue;
        if (dropping)
        {
            if (!willNotReleaseAndMustRelease)
            {
                if (hasScore)
                {
                    claimErrors.Add(new ClaimError("That game already has a score.", true));
                }
                else if (masterGame.HasAnyReviews)
                {
                    claimErrors.Add(new ClaimError("That game already has reviews.", true));
                }
            }
        }
        else
        {
            if (!manuallyEligible && !partOfSpecialAuction)
            {
                if (hasScore)
                {
                    claimErrors.Add(new ClaimError("That game already has a score.", true));
                }
                else if (masterGame.HasAnyReviews)
                {
                    claimErrors.Add(new ClaimError("That game already has reviews.", true));
                }
            }
        }

        if (bidding && leagueYear.Options.EnableBids && leagueYear.Options.BidsOnlyBeforeNextScheduledDraft)
        {
            var pendingDraft = leagueYear.PendingDraft;
            if (pendingDraft is not null)
            {
                if (pendingDraft.ScheduledDate is null)
                {
                    claimErrors.Add(new ClaimError(
                        "Your league only allows bids for games that release before the next scheduled draft, but your next draft does not have a scheduled date.",
                        false));
                }
                else
                {
                    var scheduledDate = pendingDraft.ScheduledDate.Value;
                    var maxRelease = masterGame.MaximumReleaseDate;
                    if (!maxRelease.HasValue || maxRelease.Value >= scheduledDate)
                    {
                        claimErrors.Add(new ClaimError(
                            $"Your league only allows bids for games that release before the next scheduled draft ({scheduledDate.ToLongDate()}).",
                            false));
                    }
                }
            }
        }

        return claimErrors;
    }
}
