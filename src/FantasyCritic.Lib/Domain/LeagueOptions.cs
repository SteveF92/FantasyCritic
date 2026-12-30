using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Extensions;

namespace FantasyCritic.Lib.Domain;

public class LeagueOptions
{
    public LeagueOptions(int unrestrictedReleaseStatusDroppableGames, int willNotReleaseDroppableGames,
        int willReleaseDroppableGames, bool dropOnlyDraftGames, bool grantSuperDrops, bool counterPicksBlockDrops, bool allowMoveIntoIneligible, int minimumBidAmount,
        bool enableBids, IEnumerable<LeagueTagStatus> leagueTags, IEnumerable<LeagueSlot> leagueSlots, PickupSystem pickupSystem,
        ScoringSystem scoringSystem, TradingSystem tradingSystem, TiebreakSystem tiebreakSystem, ReleaseSystem releaseSystem,
        IneligibleGameSystem ineligibleGameSystem,
        AnnualDate counterPickDeadline, AnnualDate? mightReleaseDroppableDate, bool bidsOnlyBeforeNextScheduledDraft)
    {
        UnrestrictedReleaseStatusDroppableGames = unrestrictedReleaseStatusDroppableGames;
        WillNotReleaseDroppableGames = willNotReleaseDroppableGames;
        WillReleaseDroppableGames = willReleaseDroppableGames;
        DropOnlyDraftGames = dropOnlyDraftGames;
        GrantSuperDrops = grantSuperDrops;
        CounterPicksBlockDrops = counterPicksBlockDrops;
        AllowMoveIntoIneligible = allowMoveIntoIneligible;
        MinimumBidAmount = minimumBidAmount;
        EnableBids = enableBids;
        LeagueTags = leagueTags.ToList();
        LeagueSlots = leagueSlots.OrderBy(x => x.CounterPick).ThenBy(x => x.SlotNumber).ToList();
        PickupSystem = pickupSystem;
        ScoringSystem = scoringSystem;
        TradingSystem = tradingSystem;
        TiebreakSystem = tiebreakSystem;
        ReleaseSystem = releaseSystem;
        IneligibleGameSystem = ineligibleGameSystem;
        CounterPickDeadline = counterPickDeadline;
        MightReleaseDroppableDate = mightReleaseDroppableDate;
        BidsOnlyBeforeNextScheduledDraft = bidsOnlyBeforeNextScheduledDraft;

        LeagueSlotDictionary = LeagueSlots.ToDictionary(x => x.LeagueSlotID);
        StandardGames = LeagueSlots.Count(x => !x.CounterPick);
        CounterPicks = LeagueSlots.Count(x => x.CounterPick);
        SpecialGameSlots = LeagueSlots.Where(x => x.IsSpecial).ToList();
    }

    public LeagueOptions(LeagueYearParameters parameters)
    {
        UnrestrictedReleaseStatusDroppableGames = parameters.UnrestrictedReleaseStatusDroppableGames;
        WillNotReleaseDroppableGames = parameters.WillNotReleaseDroppableGames;
        WillReleaseDroppableGames = parameters.WillReleaseDroppableGames;
        DropOnlyDraftGames = parameters.DropOnlyDraftGames;
        GrantSuperDrops = parameters.GrantSuperDrops;
        CounterPicksBlockDrops = parameters.CounterPicksBlockDrops;
        AllowMoveIntoIneligible = parameters.AllowMoveIntoIneligible;
        MinimumBidAmount = parameters.MinimumBidAmount;
        EnableBids = parameters.EnableBids;
        LeagueTags = parameters.LeagueTags;
        LeagueSlots =
        [
            ..parameters.StandardGameSlots.Select((slot, index) => slot.WithSlotNumber(index)),
            ..parameters.CounterPickSlots.Select((slot, index) => slot.WithSlotNumber(index))
        ];
        PickupSystem = parameters.PickupSystem;
        ScoringSystem = parameters.ScoringSystem;
        TradingSystem = parameters.TradingSystem;
        TiebreakSystem = parameters.TiebreakSystem;
        ReleaseSystem = parameters.ReleaseSystem;
        IneligibleGameSystem = parameters.IneligibleGameSystem;
        CounterPickDeadline = parameters.CounterPickDeadline;
        MightReleaseDroppableDate = parameters.MightReleaseDroppableDate;
        BidsOnlyBeforeNextScheduledDraft = parameters.BidsOnlyBeforeNextScheduledDraft;

        LeagueSlotDictionary = LeagueSlots.ToDictionary(x => x.LeagueSlotID);
        StandardGames = LeagueSlots.Count(x => !x.CounterPick);
        CounterPicks = LeagueSlots.Count(x => x.CounterPick);
        SpecialGameSlots = LeagueSlots.Where(x => x.IsSpecial).ToList();
    }

    public int StandardGames { get; }
    public int CounterPicks { get; }
    public int UnrestrictedReleaseStatusDroppableGames { get; }
    public int WillNotReleaseDroppableGames { get; }
    public int WillReleaseDroppableGames { get; }
    public bool DropOnlyDraftGames { get; }
    public bool GrantSuperDrops { get; }
    public bool CounterPicksBlockDrops { get; }
    public bool AllowMoveIntoIneligible { get; }
    public int MinimumBidAmount { get; }
    public bool EnableBids { get; }
    public IReadOnlyList<LeagueTagStatus> LeagueTags { get; }
    public IReadOnlyList<LeagueSlot> LeagueSlots { get; }
    public PickupSystem PickupSystem { get; }
    public ScoringSystem ScoringSystem { get; }
    public TradingSystem TradingSystem { get; }
    public TiebreakSystem TiebreakSystem { get; }
    public ReleaseSystem ReleaseSystem { get; }
    public IneligibleGameSystem IneligibleGameSystem { get; }
    public AnnualDate CounterPickDeadline { get; }
    public AnnualDate? MightReleaseDroppableDate { get; }
    public bool BidsOnlyBeforeNextScheduledDraft { get; }
    public IReadOnlyList<LeagueSlot> SpecialGameSlots { get; }
    public bool HasSpecialSlots => SpecialGameSlots.Any();

    public IReadOnlyList<LeagueSlot> GetSearchableSlots()
    {
        // Sorting by UsesCustomScores prioritizes non-custom score slots, if there is a custom and non custom score slot with otherwise identical requirements.
        return StandardGameSlots
        .OrderBy(x => x.UsesCustomScores)
        .ThenBy(x => x.SlotNumber)
        .DistinctBy(x => x.Requirements.ToString())
        .ToList();
    }

    public IReadOnlyDictionary<Guid, LeagueSlot> LeagueSlotDictionary { get; }
    public IReadOnlyList<LeagueSlot> StandardGameSlots => LeagueSlots.Where(x => !x.CounterPick).ToList();
    public IReadOnlyList<LeagueSlot> CounterPickSlots => LeagueSlots.Where(x => x.CounterPick).ToList();

    public Result Validate(SupportedYear newYear)
    {
        if (CounterPicks > StandardGames)
        {
            return Result.Failure("You cannot have more counter picks than standard games.");
        }

        var bannedTags = LeagueTags.Where(x => x.Status.Equals(TagStatus.Banned)).ToList();
        var bannedTagNames = bannedTags.Select(x => x.Tag.Name).ToHashSet();
        if (bannedTagNames.Contains("PlannedForEarlyAccess") && !bannedTagNames.Contains("CurrentlyInEarlyAccess"))
        {
            return Result.Failure("If you ban 'Planned for Early Access' you must also ban 'Currently in Early Access'. See the FAQ page for an explanation.");
        }
        if (bannedTagNames.Contains("WillReleaseInternationallyFirst") && !bannedTagNames.Contains("ReleasedInternationally"))
        {
            return Result.Failure("If you ban 'Will Release Internationally First' you must also ban 'Released Internationally'. See the FAQ page for an explanation.");
        }

        if (bannedTags.Any(x => x.Tag.SystemTagOnly))
        {
            return Result.Failure("You cannot ban 'system only' tags. These are for behind the scenes use only.");
        }

        var requiredSpecialSlotTags = LeagueSlots.SelectMany(x => x.RequiredTags).Distinct().ToList();
        if (requiredSpecialSlotTags.Any(x => x.SystemTagOnly))
        {
            return Result.Failure("You cannot have a slot that requires a 'system only' tag. These are for behind the scenes use only.");
        }
        var bannedSpecialSlotTags = LeagueSlots.SelectMany(x => x.BannedTags).Distinct().ToList();
        if (bannedSpecialSlotTags.Any(x => x.SystemTagOnly))
        {
            return Result.Failure("You cannot have a slot that bans a 'system only' tag. These are for behind the scenes use only.");
        }

        foreach (var slot in LeagueSlots)
        {
            if (slot.SlotDescription?.Length > 300)
            {
                return Result.Failure("Slot descriptions must be 300 or less characters.");
            }

            //Six hex digits, with no '#'.
            if (slot.SlotColor is not null && (slot.SlotColor.Length != 6 || !slot.SlotColor.All(char.IsAsciiHexDigit)))
            {
                return Result.Failure($"{slot.SlotColor} is not a valid color.");
            }

            if (slot.UsesCustomScores &&
                (string.IsNullOrWhiteSpace(slot.SlotName) ||
                string.IsNullOrWhiteSpace(slot.SlotShortName) ||
                string.IsNullOrWhiteSpace(slot.SlotDescription)))
            {
                return Result.Failure("Slots with custom scoring rules need to have a name, short name, and description, so your league can know what your house rules are.");
            }

            var bothRequiredAndBanned = slot.RequiredTags.Intersect(slot.BannedTags).ToList();
            if (bothRequiredAndBanned.Any())
            {
                return Result.Failure("You cannot have a slot that both requires and bans a specific tag.");
            }

            var slotDatesResult = ValidateSlotDates(slot, newYear);
            if (slotDatesResult.IsFailure)
            {
                return slotDatesResult;
            }
        }

        var slotDuplicates = LeagueSlots
            .GroupBy(x => (x.CounterPick, x.SlotNumber))
            .Where(x => x.Count() > 1)
            .ToList();
        if (slotDuplicates.Any())
        {
            return Result.Failure("Some of the slots specified have duplicate positions, which is invalid.");
        }

        var slotNumbersHaveGaps = LeagueSlots
            .GroupBy(x => x.CounterPick)
            .Any(group => !group.Select(x => x.SlotNumber).Order().SequenceEqual(Enumerable.Range(0, group.Count())));
        if (slotNumbersHaveGaps)
        {
            return Result.Failure("Slot positions must run in order from the first slot, with no gaps.");
        }

        return Result.Success();
    }

    //The client has the same rules, in leagueSlots.ts.
    private static Result ValidateSlotDates(LeagueSlot slot, SupportedYear newYear)
    {
        const int minimumDaysOpen = 7;
        const int minimumReleaseDays = 28;
        int year = newYear.Year;

        var firstDayOfYear = new LocalDate(year, 1, 1);
        var lastDayOfYear = new LocalDate(year, 12, 31);
        var openingDate = slot.CanBeFilledStartingOnDate;
        var closingDate = slot.CannotBeFilledStartingOnDate;
        var minimumReleaseDate = slot.MustBeReleasedAfterOrOnDate;
        var maximumReleaseDate = slot.MustBeReleasedBeforeOrOnDate;

        if (slot.OpensStartingWithDraftID.HasValue && (openingDate.HasValue || closingDate.HasValue))
        {
            return Result.Failure("A slot cannot be tied to a draft while also having opening/closing dates.");
        }

        if (openingDate > lastDayOfYear || closingDate > lastDayOfYear)
        {
            return Result.Failure($"All dates must be before the end of {year}.");
        }

        if (openingDate < newYear.StartDate)
        {
            return Result.Failure($"Opening dates must be within the {year} season.");
        }

        if (closingDate < firstDayOfYear)
        {
            return Result.Failure($"Closing date must be in {year}.");
        }

        //Bids are processed once a week, so a slot that is open for less than that could miss them all.
        if (closingDate < openingDate?.PlusDays(minimumDaysOpen))
        {
            return Result.Failure("A slot must be open for at least a week.");
        }

        if (minimumReleaseDate < firstDayOfYear || minimumReleaseDate > lastDayOfYear ||
            maximumReleaseDate < firstDayOfYear || maximumReleaseDate > lastDayOfYear)
        {
            return Result.Failure($"All minimum/maximum release dates must be within {year}.");
        }

        if (minimumReleaseDate > maximumReleaseDate)
        {
            return Result.Failure("'Minimum Release Date' cannot be after 'Maximum Release Date'.");
        }

        //Both the first and the last day count, so that all of February is long enough.
        var firstReleaseDate = minimumReleaseDate ?? firstDayOfYear;
        var lastReleaseDate = maximumReleaseDate ?? lastDayOfYear;
        if (lastReleaseDate < firstReleaseDate.PlusDays(minimumReleaseDays - 1))
        {
            return Result.Failure("The range of dates you've chosen is too short. You must have at least a 28 day window for a game to release in.");
        }

        //Players can't pick up a released game, so without a minimum, the opening date acts as one.
        if (minimumReleaseDate is null && maximumReleaseDate < openingDate?.PlusDays(minimumReleaseDays - 1))
        {
            return Result.Failure("A slot's maximum release date must be at least 28 days after its opening date.");
        }

        if (openingDate > minimumReleaseDate)
        {
            return Result.Failure("A slot's opening date cannot be after its 'Minimum Release Date'.");
        }

        //The closing date is the first day that the slot can't be filled.
        if (closingDate > maximumReleaseDate?.PlusDays(1))
        {
            return Result.Failure("A slot's closing date cannot be after its 'Maximum Release Date'.");
        }

        return Result.Success();
    }

    public LeagueOptionsDifferences GetDifferences(LeagueOptions existingOptions, IReadOnlyList<LeagueDraft> drafts)
    {
        List<string> differences = [];

        if (StandardGames != existingOptions.StandardGames)
        {
            differences.Add($"Number of standard games per publisher changed from {existingOptions.StandardGames} to {StandardGames}.");
        }

        if (CounterPicks != existingOptions.CounterPicks)
        {
            differences.Add($"Number of counter picks per publisher changed from {existingOptions.CounterPicks} to {CounterPicks}.");
        }

        if (EnableBids != existingOptions.EnableBids)
        {
            differences.Add($"'Enable Bids' changed from '{existingOptions.EnableBids.ToYesNoString()}' to '{EnableBids.ToYesNoString()}'.");
        }

        if (BidsOnlyBeforeNextScheduledDraft != existingOptions.BidsOnlyBeforeNextScheduledDraft)
        {
            differences.Add($"'Bids Only Before Next Scheduled Draft' changed from '{existingOptions.BidsOnlyBeforeNextScheduledDraft.ToYesNoString()}' to '{BidsOnlyBeforeNextScheduledDraft.ToYesNoString()}'.");
        }

        if (UnrestrictedReleaseStatusDroppableGames != existingOptions.UnrestrictedReleaseStatusDroppableGames)
        {
            differences.Add($"Number of 'any unreleased' droppable games per publisher changed from {existingOptions.UnrestrictedReleaseStatusDroppableGames.ToDroppableString()} to {UnrestrictedReleaseStatusDroppableGames.ToDroppableString()}.");
        }

        if (WillNotReleaseDroppableGames != existingOptions.WillNotReleaseDroppableGames)
        {
            differences.Add($"Number of 'will not release' droppable games per publisher changed from {existingOptions.WillNotReleaseDroppableGames.ToDroppableString()} to {WillNotReleaseDroppableGames.ToDroppableString()}.");
        }

        if (WillReleaseDroppableGames != existingOptions.WillReleaseDroppableGames)
        {
            differences.Add($"Number of 'will release' droppable games per publisher changed from {existingOptions.WillReleaseDroppableGames.ToDroppableString()} to {WillReleaseDroppableGames.ToDroppableString()}.");
        }

        if (DropOnlyDraftGames != existingOptions.DropOnlyDraftGames)
        {
            differences.Add($"'Drop Only Drafted Games' from '{existingOptions.DropOnlyDraftGames.ToYesNoString()}' to '{DropOnlyDraftGames.ToYesNoString()}'.");
        }

        if (CounterPicksBlockDrops != existingOptions.CounterPicksBlockDrops)
        {
            differences.Add($"'Counter Picks Block Drops' from '{existingOptions.CounterPicksBlockDrops.ToYesNoString()}' to '{CounterPicksBlockDrops.ToYesNoString()}'.");
        }

        if (MinimumBidAmount != existingOptions.MinimumBidAmount)
        {
            differences.Add($"'Minimum Bid Amount' changed from {existingOptions.MinimumBidAmount} to {MinimumBidAmount}.");
        }

        if (!PickupSystem.Equals(existingOptions.PickupSystem))
        {
            differences.Add($"Pickup System changed from {existingOptions.PickupSystem.ReadableName} to {PickupSystem.ReadableName}.");
        }

        if (!TiebreakSystem.Equals(existingOptions.TiebreakSystem))
        {
            differences.Add($"Tiebreak System changed from {existingOptions.TiebreakSystem.Value.CamelCaseToSpaces()} to {TiebreakSystem.Value.CamelCaseToSpaces()}.");
        }

        if (!ScoringSystem.Equals(existingOptions.ScoringSystem))
        {
            differences.Add($"Scoring System changed from {existingOptions.ScoringSystem} to {ScoringSystem}.");
        }

        if (!TradingSystem.Equals(existingOptions.TradingSystem))
        {
            differences.Add($"Trading System changed from {existingOptions.TradingSystem.ReadableName} to {TradingSystem.ReadableName}.");
        }

        if (!ReleaseSystem.Equals(existingOptions.ReleaseSystem))
        {
            differences.Add($"Game Release Rule changed from {existingOptions.ReleaseSystem.ReadableName} to {ReleaseSystem.ReadableName}.");
        }

        if (!IneligibleGameSystem.Equals(existingOptions.IneligibleGameSystem))
        {
            differences.Add($"Ineligible Game Rule changed from {existingOptions.IneligibleGameSystem.ReadableName} to {IneligibleGameSystem.ReadableName}.");
        }

        if (!CounterPickDeadline.Equals(existingOptions.CounterPickDeadline))
        {
            differences.Add($"Counter pick deadline changed from {existingOptions.CounterPickDeadline.ToReadableString()} to {CounterPickDeadline.ToReadableString()}.");
        }

        if (!Equals(MightReleaseDroppableDate, existingOptions.MightReleaseDroppableDate))
        {
            differences.Add($"'Might Release Droppable Date' changed from {existingOptions.MightReleaseDroppableDate.ToReadableString()} to {MightReleaseDroppableDate.ToReadableString()}.");
        }

        if (GrantSuperDrops != existingOptions.GrantSuperDrops)
        {
            differences.Add($"'Grant Super Drops' changed from {existingOptions.GrantSuperDrops.ToYesNoString()} to {GrantSuperDrops.ToYesNoString()}.");
        }

        if (AllowMoveIntoIneligible != existingOptions.AllowMoveIntoIneligible)
        {
            differences.Add($"'Allow Move Into Ineligible' changed from {existingOptions.AllowMoveIntoIneligible.ToYesNoString()} to {AllowMoveIntoIneligible.ToYesNoString()}.");
        }

        var orderedExistingTags = existingOptions.LeagueTags.OrderBy(t => t.Tag.Name).ToList();
        var orderedNewTags = LeagueTags.OrderBy(t => t.Tag.Name).ToList();
        if (!orderedNewTags.SequenceEqual(orderedExistingTags))
        {
            differences.Add($"Banned tags changed from {string.Join(",", orderedExistingTags.Select(x => x.Tag.ReadableName))} to {string.Join(",", orderedNewTags.Select(x => x.Tag.ReadableName))}.");
        }

        differences.AddRange(LeagueSlotDifferenceFunctions.GetSlotDifferences(existingOptions.LeagueSlots, LeagueSlots, drafts));

        return new LeagueOptionsDifferences(differences);
    }

    public LeagueOptions CopyForNewLeagueYear(int oldYear, int newYear, IReadOnlyList<LeagueDraft> oldDrafts, IReadOnlyList<LeagueDraft> newDrafts)
    {
        var newScoringSystem = ScoringSystem.SupportedInYear(newYear) ? ScoringSystem : ScoringSystem.GetDefaultScoringSystem(newYear);
        var newLeagueSlots = LeagueSlots.Select(x =>
        {
            var matchingOldDraft = oldDrafts.SingleOrDefault(y => y.DraftID == x.OpensStartingWithDraftID);
            LeagueDraft? matchingNewDraft = null;
            if (matchingOldDraft is not null)
            {
                matchingNewDraft = newDrafts.SingleOrDefault(y => y.DraftNumber == matchingOldDraft.DraftNumber);
            }
            return x.ForNewYear(Guid.NewGuid(), matchingNewDraft?.DraftID, oldYear, newYear);
        });
        LeagueOptions options = new LeagueOptions(UnrestrictedReleaseStatusDroppableGames,
            WillNotReleaseDroppableGames, WillReleaseDroppableGames, DropOnlyDraftGames, GrantSuperDrops, CounterPicksBlockDrops,
            AllowMoveIntoIneligible, MinimumBidAmount, EnableBids, LeagueTags, newLeagueSlots,
            PickupSystem, newScoringSystem, TradingSystem, TiebreakSystem, ReleaseSystem, IneligibleGameSystem,
            CounterPickDeadline, MightReleaseDroppableDate, BidsOnlyBeforeNextScheduledDraft);
        return options;
    }

    public NewDraftLeagueSettingsChanges? WithNewDraftOptions(CreateLeagueDraftParameters newParameters, IReadOnlyList<LeagueDraft> allDrafts, Instant currentTimestamp)
    {
        List<LeagueSlot> standardSlotsInOrder =
        ((List<LeagueSlot>)[
            ..LeagueSlots.Where(x => !x.CounterPick),
            ..newParameters.AdditionalStandardGameSlots
        ])
        .Select((slot, index) => slot.WithSlotNumber(index))
        .ToList();

        List<LeagueSlot> counterPickSlotsInOrder =
        ((List<LeagueSlot>)[
            ..LeagueSlots.Where(x => x.CounterPick),
            ..newParameters.AdditionalCounterPickSlots
        ])
        .Select((slot, index) => slot.WithSlotNumber(index))
        .ToList();

        var allSlots = standardSlotsInOrder.Concat(counterPickSlotsInOrder).ToList();

        LeagueOptions newOptions = new LeagueOptions(UnrestrictedReleaseStatusDroppableGames,
            WillNotReleaseDroppableGames, WillReleaseDroppableGames, DropOnlyDraftGames, GrantSuperDrops, CounterPicksBlockDrops,
            AllowMoveIntoIneligible, MinimumBidAmount, EnableBids, LeagueTags, allSlots,
            PickupSystem, ScoringSystem, TradingSystem, TiebreakSystem, ReleaseSystem, IneligibleGameSystem,
            CounterPickDeadline, MightReleaseDroppableDate, BidsOnlyBeforeNextScheduledDraft);

        var differences = newOptions.GetDifferences(this, allDrafts);
        if (!differences.HasChanges)
        {
            return null;
        }

        var settingsChangeAction = new LeagueManagerAction(newParameters.LeagueYearKey, currentTimestamp,
            "League Year Settings Changed While Adding New Draft", differences.ToString());
        var settingsChanges = new NewDraftLeagueSettingsChanges(newOptions, settingsChangeAction);
        return settingsChanges;
    }
}
