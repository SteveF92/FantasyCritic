using FantasyCritic.Lib.Domain.LeagueActions;

namespace FantasyCritic.Lib.BusinessLogicFunctions;

public static class BidSlotPathFunctions
{
    public const string NoSlotPathError =
        "You have no open roster spots. Place a drop request or add a conditional drop to this bid.";

    public const string DropRemovalBlockedError =
        "You can't cancel this drop while you have active bids that depend on it.";

    public static bool HasBidSlotAcquisitionPath(
        Publisher publisher,
        LeagueYear leagueYear,
        bool counterPick,
        LocalDate acquisitionDate,
        PublisherGame? conditionalDropOnBid,
        IReadOnlyList<DropRequest> activeDropRequests)
    {
        var openSlots = publisher.GetPublisherSlots(leagueYear)
            .Where(x => x.CounterPick == counterPick && x.PublisherGame is null);
        var openSlotsThatCanBeFilled = openSlots.Where(x => leagueYear.SlotCanBeFilled(x.LeagueSlot, acquisitionDate));
        if (openSlotsThatCanBeFilled.Any())
        {
            return true;
        }

        if (counterPick)
        {
            return false;
        }

        //Dropping a game only helps if its slot can be filled again.
        if (conditionalDropOnBid is not null && SlotThatGameOccupiesCouldBeRefilled(conditionalDropOnBid, leagueYear, acquisitionDate))
        {
            return true;
        }

        foreach (var activeDrop in activeDropRequests)
        {
            var gameBeingDropped = publisher.GetPublisherGame(activeDrop.MasterGame, false);
            if (gameBeingDropped is null)
            {
                //This is probably a pending drop that got traded or manager dropped
                continue;
            }

            if (SlotThatGameOccupiesCouldBeRefilled(gameBeingDropped, leagueYear, acquisitionDate))
            {
                return true;
            }
        }

        return false;
    }

    public static bool WouldBlockDropRemoval(
        Publisher publisher,
        LeagueYear leagueYear,
        DropRequest dropToRemove,
        LocalDate acquisitionDate,
        IReadOnlyList<DropRequest> activeDropRequests,
        IReadOnlyList<PickupBid> activeBids)
    {
        var anyBidsThatCouldCauseABlock = activeBids.Any(x => !x.CounterPick && x.ConditionalDropPublisherGame is null);
        if (!anyBidsThatCouldCauseABlock)
        {
            return false;
        }

        var gameAttemptingToBeDropped = publisher.GetPublisherGame(dropToRemove.MasterGame, false);
        if (gameAttemptingToBeDropped is null)
        {
            //Publisher doesn't even have this game anymore, this drop makes no difference
            return false;
        }

        var slotCouldBeRefilled = SlotThatGameOccupiesCouldBeRefilled(gameAttemptingToBeDropped, leagueYear, acquisitionDate);
        if (!slotCouldBeRefilled)
        {
            //This drop doesn't affect the ability of other bids to succeed, since the slot can't be filled anyway. It makes no difference if the drop is cancelled.
            return false;
        }

        var remainingDrops = activeDropRequests
            .Where(x => x.DropRequestID != dropToRemove.DropRequestID)
            .ToList();

        var openNonCounterPickSlots = publisher.GetPublisherSlots(leagueYear)
            .Where(x => !x.CounterPick && x.PublisherGame is null);
        var openNonCounterPickSlotsThatCanBeFilled = openNonCounterPickSlots.Where(x => leagueYear.SlotCanBeFilled(x.LeagueSlot, acquisitionDate));
        if (openNonCounterPickSlotsThatCanBeFilled.Any())
        {
            return false;
        }

        //Having other drops only helps if its slot can be filled again.
        foreach (var otherDrop in remainingDrops)
        {
            var gameBeingDropped = publisher.GetPublisherGame(otherDrop.MasterGame, false);
            if (gameBeingDropped is null)
            {
                //This is probably a pending drop that got traded or manager dropped
                continue;
            }

            if (SlotThatGameOccupiesCouldBeRefilled(gameBeingDropped, leagueYear, acquisitionDate))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SlotThatGameOccupiesCouldBeRefilled(PublisherGame publisherGame, LeagueYear leagueYear, LocalDate acquisitionDate)
    {
        return leagueYear.SlotCanBeFilled(leagueYear.Options.LeagueSlotDictionary[publisherGame.LeagueSlotID], acquisitionDate);
    }
}
