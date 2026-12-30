using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.Results;
using FantasyCritic.Lib.Extensions;

namespace FantasyCritic.Lib.BusinessLogicFunctions;

public static class SlotEligibilityFunctions
{
    public static bool GameIsEligibleInLeagueYear(MasterGameWithEligibilityFactors eligibilityFactors, bool counterPick)
    {
        var leagueYearClaimErrors = GetClaimErrorsForLeagueYear(eligibilityFactors, counterPick);
        return !leagueYearClaimErrors.Any();
    }

    public static bool GameIsEligibleInOpenSlot(IReadOnlyList<PublisherSlot> openNonCounterPickSlots, MasterGameWithEligibilityFactors eligibilityFactors)
    {
        foreach (var openSlot in openNonCounterPickSlots)
        {
            var claimErrorsForSlot = GetClaimErrorsForSlot(openSlot, eligibilityFactors);
            if (!claimErrorsForSlot.Any())
            {
                return true;
            }
        }

        return false;
    }

    public static PublisherSlotAcquisitionResult GetPublisherSlotAcquisitionResult(Publisher publisher, LeagueYear leagueYear, MasterGameWithEligibilityFactors? eligibilityFactors,
        bool counterPick, LeagueSlot? validDropSlot, bool acquiringNow, LocalDate acquisitionDate, bool managerOverride, bool allowIneligibleSlot, IReadOnlyList<MasterGameTag> allTags)
    {
        string filledSpacesText = !counterPick ? "User's game spaces are filled." : "User's counter pick spaces are filled.";
        string readyToBeFilledSpacesFilledText = !counterPick ? "User's open game spaces are filled." : "User's open counter pick spaces are filled.";

        var slots = publisher.GetPublisherSlots(leagueYear);
        var openSlots = slots.Where(x => x.CounterPick == counterPick && (x.PublisherGame is null || (validDropSlot is not null && validDropSlot.Equals(x.LeagueSlot))))
            .OrderBy(x => x.SlotNumber).ToList();
        var openSlotsThatCouldBeFilledNow = openSlots.Where(x => leagueYear.SlotCanBeFilled(x.LeagueSlot, acquisitionDate)).ToList();
        if (eligibilityFactors is null)
        {
            //This is an unlinked master game
            if (openSlotsThatCouldBeFilledNow.Any())
            {
                var firstSlot = openSlotsThatCouldBeFilledNow.First();
                return new PublisherSlotAcquisitionResult(firstSlot.LeagueSlot);
            }

            if (validDropSlot is not null)
            {
                return new PublisherSlotAcquisitionResult(validDropSlot);
            }

            if (!acquiringNow)
            {
                return new PublisherSlotAcquisitionResult(leagueYear.Options.LeagueSlots.First(x => x.CounterPick == counterPick));
            }

            if (openSlots.Any())
            {
                return new PublisherSlotAcquisitionResult(new List<ClaimError>() { new ClaimError(readyToBeFilledSpacesFilledText, false, true) });
            }

            return new PublisherSlotAcquisitionResult(new List<ClaimError>() { new ClaimError(filledSpacesText, false, true) });
        }

        var leagueYearClaimErrors = GetClaimErrorsForLeagueYear(eligibilityFactors, counterPick);
        var nonOverriddenErrors = leagueYearClaimErrors.Where(x => !x.Overridable || !managerOverride).ToList();
        if (nonOverriddenErrors.Any())
        {
            //This game is not eligible in this league at all
            return new PublisherSlotAcquisitionResult(nonOverriddenErrors);
        }

        //At this point, the game is eligible in the league. Does the publisher have an open slot?
        if (!openSlotsThatCouldBeFilledNow.Any())
        {
            if (!acquiringNow)
            {
                return new PublisherSlotAcquisitionResult(leagueYear.Options.LeagueSlots[0]);
            }

            if (openSlots.Any())
            {
                return new PublisherSlotAcquisitionResult(new List<ClaimError>() { new ClaimError(readyToBeFilledSpacesFilledText, false, true) });
            }

            return new PublisherSlotAcquisitionResult(new List<ClaimError>() { new ClaimError(filledSpacesText, false, true) });
        }

        var bestEligibleSlot = GetBestEligibleSlot(openSlotsThatCouldBeFilledNow, eligibilityFactors, allTags);
        if (bestEligibleSlot is not null)
        {
            return new PublisherSlotAcquisitionResult(bestEligibleSlot.LeagueSlot);
        }

        if (allowIneligibleSlot)
        {
            //This game isn't eligible in any slots, so we will just take the first open one.
            var bestSlot = openSlotsThatCouldBeFilledNow.First();
            return new PublisherSlotAcquisitionResult(bestSlot.LeagueSlot);
        }

        return new PublisherSlotAcquisitionResult(new List<ClaimError>() { new ClaimError("Game is not eligible in any open slots.", false, false, true) });
    }

    private static PublisherSlot? GetBestEligibleSlot(IReadOnlyList<PublisherSlot> openSlots, MasterGameWithEligibilityFactors eligibilityFactors, IReadOnlyList<MasterGameTag> allTags)
    {
        //At this point, the game is eligible in at least one currently open slot. Which one is best?
        //First, we want to find the least permissive slots that this game is eligible in
        //If there is a tie, take the slot type that the publisher has more open of
        //Then further narrow down by date range, if the slot uses that feature.

        var eligibleSlots = openSlots.Where(x => !GetClaimErrorsForSlot(x, eligibilityFactors).Any()).ToList();
        if (!eligibleSlots.Any())
        {
            return null;
        }

        var allEligibleSlotsAreCustomScoreSlots = eligibleSlots.All(x => x.LeagueSlot.UsesCustomScores);
        if (allEligibleSlotsAreCustomScoreSlots)
        {
            return eligibleSlots.FirstOrDefault();
        }

        //There's at least one valid non custom score slot, so we don't need to worry about custom score slots anymore.
        var leastAmountOfAllowedTags = eligibleSlots.Where(x => !x.LeagueSlot.UsesCustomScores).WhereMin(x => x.GetAllowedTags(eligibilityFactors.Options, allTags).Count).ToList();
        var mostNumerousSlotType = leastAmountOfAllowedTags.GroupBy(x => x.GetAllowedTagsKey(eligibilityFactors.Options, allTags)).MaxBy(x => x.Count())!;
        var bestSlotsByTags = mostNumerousSlotType.Select(x => x).ToList();
        var slotsThatFitGameReleaseDateBest = bestSlotsByTags.WhereMax(x => x.LeagueSlot.GetNumberOfDaysGameCouldReleaseOnAndBeAcceptedInSlot(eligibilityFactors.MasterGame, eligibilityFactors.SupportedYear));
        var mostDateRestrictiveSlots = slotsThatFitGameReleaseDateBest.OrderBy(x => x.LeagueSlot.GetNumberOfDaysThatSlotAccepts(eligibilityFactors.SupportedYear));
        return mostDateRestrictiveSlots.FirstOrDefault();
    }

    public static PublisherSlot? GetTradeSlotResult(MasterGameYearWithCounterPick masterGameYearWithCounterPick, MasterGameWithEligibilityFactors eligibilityFactors,
        IReadOnlyList<PublisherSlot> openSlots, IReadOnlyList<MasterGameTag> allTags)
    {
        if (!openSlots.Any())
        {
            return null;
        }

        var bestEligibleSlot = GetBestEligibleSlot(openSlots, eligibilityFactors, allTags);
        if (bestEligibleSlot is not null)
        {
            return bestEligibleSlot;
        }

        //This game isn't eligible in any slots, so we will just take the first open one.
        var bestSlot = openSlots.First();
        return bestSlot;
    }

    public static IReadOnlyList<ClaimError> GetClaimErrorsForLeagueYear(MasterGameWithEligibilityFactors eligibilityFactors, bool counterPick)
    {
        //This function returns a list of errors if a game is not eligible in ANY slot
        if (eligibilityFactors.GameIsSpecificallyAllowed)
        {
            return new List<ClaimError>();
        }

        if (eligibilityFactors.GameIsSpecificallyBanned)
        {
            return new List<ClaimError>() { new ClaimError("That game has been specifically banned by your league.", false) };
        }

        var allowCancelledGames = counterPick;
        var baseEligibilityResult = eligibilityFactors.CheckGameAgainstTags(eligibilityFactors.Options.LeagueTags, new List<LeagueTagStatus>(), allowCancelledGames);
        if (!baseEligibilityResult.Any())
        {
            return baseEligibilityResult;
        }

        var standardSlotsWithRequiredTags = eligibilityFactors.Options.LeagueSlots.Where(x => !x.CounterPick && x.RequiredTags.Any());
        foreach (var slot in standardSlotsWithRequiredTags)
        {
            var dateEligibilityResult = eligibilityFactors.CheckGameAgainstSlotReleaseDateRequirements(slot.Requirements);
            var tagsEligibilityResult = eligibilityFactors.CheckGameAgainstTags(eligibilityFactors.Options.LeagueTags, slot.LeagueTags, allowCancelledGames);
            if (!dateEligibilityResult.Any() && !tagsEligibilityResult.Any())
            {
                return [];
            }
        }

        //In this case, the game did not match the base rules, nor any special slots, so the errors we return will be for the base rules.
        return baseEligibilityResult;
    }

    public static IReadOnlyList<ClaimError> GetClaimErrorsForSlot(PublisherSlot publisherSlot, MasterGameWithEligibilityFactors eligibilityFactors)
    {
        //This function returns a list of errors if a game is not eligible in THIS slot
        if (eligibilityFactors.GameIsSpecificallyAllowed)
        {
            return new List<ClaimError>();
        }

        if (eligibilityFactors.GameIsSpecificallyBanned && !publisherSlot.CounterPick)
        {
            return new List<ClaimError>() { new ClaimError("That game has been specifically banned by your league.", false) };
        }

        //Counter picks don't have tag restrictions unless the slot specifically defines them
        var leagueTagsToUse = !publisherSlot.CounterPick ? eligibilityFactors.Options.LeagueTags : [];
        bool allowCancelledGames = publisherSlot.CounterPick;

        var dateEligibilityResult = eligibilityFactors.CheckGameAgainstSlotReleaseDateRequirements(publisherSlot.LeagueSlot.Requirements);
        var specialEligibilityResult = eligibilityFactors.CheckGameAgainstTags(leagueTagsToUse, publisherSlot.LeagueSlot.LeagueTags, allowCancelledGames);

        return dateEligibilityResult.Concat(specialEligibilityResult).ToList();
    }
}
