using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public class LeagueYearSettingsRequest
{
    [JsonConstructor]
    public LeagueYearSettingsRequest()
    {
    }

    [SetsRequiredMembers]
    public LeagueYearSettingsRequest(LeagueOptions options, IReadOnlyList<LeagueDraft> drafts, int year)
    {
        //New drafts are numbered by their order, while an existing year can have a gap where a draft was deleted.
        var draftNumbersByID = drafts.Select((draft, index) => (draft.DraftID, DraftNumber: index + 1)).ToDictionary(x => x.DraftID, x => x.DraftNumber);

        Year = year;
        LeagueYearName = null;
        Slots = new LeagueSlotListsRequest(
            options.StandardGameSlots.Select(x => NewSlot(x, draftNumbersByID)).ToList(),
            options.CounterPickSlots.Select(x => NewSlot(x, draftNumbersByID)).ToList());
        UnrestrictedReleaseStatusDroppableGames = Math.Max(options.UnrestrictedReleaseStatusDroppableGames, 0);
        UnlimitedUnrestrictedReleaseStatusDroppableGames = options.UnrestrictedReleaseStatusDroppableGames == -1;
        WillNotReleaseDroppableGames = Math.Max(options.WillNotReleaseDroppableGames, 0);
        UnlimitedWillNotReleaseDroppableGames = options.WillNotReleaseDroppableGames == -1;
        WillReleaseDroppableGames = Math.Max(options.WillReleaseDroppableGames, 0);
        UnlimitedWillReleaseDroppableGames = options.WillReleaseDroppableGames == -1;
        DropOnlyDraftGames = options.DropOnlyDraftGames;
        GrantSuperDrops = options.GrantSuperDrops;
        CounterPicksBlockDrops = options.CounterPicksBlockDrops;
        AllowMoveIntoIneligible = options.AllowMoveIntoIneligible;
        MinimumBidAmount = options.MinimumBidAmount;
        EnableBids = options.EnableBids;
        BidsOnlyBeforeNextScheduledDraft = options.BidsOnlyBeforeNextScheduledDraft;
        PickupSystem = options.PickupSystem.Value;
        ScoringSystem = options.ScoringSystem.Name;
        TradingSystem = options.TradingSystem.Value;
        TiebreakSystem = options.TiebreakSystem.Value;
        ReleaseSystem = options.ReleaseSystem.Value;
        IneligibleGameSystem = options.IneligibleGameSystem.Value;
        CounterPickDeadline = options.CounterPickDeadline.InYear(year);
        MightReleaseDroppableDate = options.MightReleaseDroppableDate?.InYear(year);
        Tags = new LeagueTagOptionsViewModel(
            options.LeagueTags.Where(x => x.Status.Equals(TagStatus.Banned)).Select(x => x.Tag.Name).ToList(),
            options.LeagueTags.Where(x => x.Status.Equals(TagStatus.Required)).Select(x => x.Tag.Name).ToList());
    }

    public int Year { get; init; }
    public string? LeagueYearName { get; init; }

    public required LeagueSlotListsRequest Slots { get; init; }

    [Range(0, 100)]
    public int UnrestrictedReleaseStatusDroppableGames { get; init; }
    [Range(0, 100)]
    public int WillNotReleaseDroppableGames { get; init; }
    [Range(0, 100)]
    public int WillReleaseDroppableGames { get; init; }
    public bool UnlimitedUnrestrictedReleaseStatusDroppableGames { get; init; }
    public bool UnlimitedWillNotReleaseDroppableGames { get; init; }
    public bool UnlimitedWillReleaseDroppableGames { get; init; }
    public bool DropOnlyDraftGames { get; init; }
    public bool GrantSuperDrops { get; init; }
    public bool CounterPicksBlockDrops { get; init; }
    public bool AllowMoveIntoIneligible { get; init; }

    [Range(0, 100)]
    public int MinimumBidAmount { get; init; }
    public bool EnableBids { get; init; }
    public bool BidsOnlyBeforeNextScheduledDraft { get; init; }
    public required string PickupSystem { get; init; }
    public required string ScoringSystem { get; init; }
    public required string TradingSystem { get; init; }
    public required string TiebreakSystem { get; init; }
    public required string ReleaseSystem { get; init; }
    public required string IneligibleGameSystem { get; init; }
    public LocalDate CounterPickDeadline { get; init; }
    public LocalDate? MightReleaseDroppableDate { get; init; }

    public required LeagueTagOptionsViewModel Tags { get; init; }

    private Result CheckNewLeagueYear(IReadOnlyList<DraftSettingsRequest> drafts)
    {
        if (!Slots.HasOnlyNewSlots())
        {
            return Result.Failure("All slots requested must be new slots.");
        }

        if (drafts.Count < 1)
        {
            return Result.Failure("At least one draft is required.");
        }

        for (int i = 0; i < drafts.Count; i++)
        {
            if (drafts[i].GamesToDraft < 1)
            {
                return Result.Failure($"Draft {i + 1}: games to draft must be at least 1.");
            }

            if (drafts[i].CounterPicksToDraft < 0)
            {
                return Result.Failure($"Draft {i + 1}: counter picks to draft cannot be negative.");
            }
        }

        int totalStandardGamesToDraft = drafts.Sum(d => d.GamesToDraft);
        var totalStandardGames = Slots.StandardGameSlots.Count;
        if (totalStandardGamesToDraft > totalStandardGames)
        {
            return Result.Failure($"Total games to draft across all drafts ({totalStandardGamesToDraft}) cannot exceed standard games ({totalStandardGames}).");
        }

        int totalCounterPicksToDraft = drafts.Sum(d => d.CounterPicksToDraft);
        var totalCounterPicks = Slots.CounterPickSlots.Count;
        if (totalCounterPicksToDraft > totalCounterPicks)
        {
            return Result.Failure($"Total counter picks to draft across all drafts ({totalCounterPicksToDraft}) cannot exceed counter picks ({totalCounterPicks}).");
        }

        return Result.Success();
    }

    private Result IsValid()
    {
        if (Tags.Required.Any())
        {
            return Result.Failure("Impressive API usage, but required tags are not ready for prime time yet.");
        }

        if (CounterPickDeadline.Year != Year)
        {
            return Result.Failure($"The counter pick deadline must be in {Year}.");
        }

        if (MightReleaseDroppableDate.HasValue && MightReleaseDroppableDate.Value.Year != Year)
        {
            return Result.Failure($"The 'might release droppable date' must be in {Year}.");
        }

        var numberOfStandardGames = Slots.StandardGameSlots.Count;
        var numberOfCounterPicks = Slots.CounterPickSlots.Count;
        if (numberOfStandardGames < 1)
        {
            return Result.Failure("Each publisher must have at least one game.");
        }

        if (numberOfStandardGames > 100)
        {
            return Result.Failure("Each publisher can only have up to 100 games.");
        }

        if (numberOfCounterPicks > numberOfStandardGames)
        {
            return Result.Failure("You cannot have more counter pick slots than standard game slots.");
        }

        return Result.Success();
    }

    public Result<LeagueYearParameters> ToDomain(IReadOnlyDictionary<int, Guid> draftIDsByNumber, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = IsValid();
        if (requestValid.IsFailure)
        {
            return Result.Failure<LeagueYearParameters>(requestValid.Error);
        }

        PickupSystem pickupSystem = Lib.Enums.PickupSystem.FromValue(PickupSystem);
        TradingSystem tradingSystem = Lib.Enums.TradingSystem.FromValue(TradingSystem);
        TiebreakSystem tiebreakSystem = Lib.Enums.TiebreakSystem.FromValue(TiebreakSystem);
        ReleaseSystem releaseSystem = Lib.Enums.ReleaseSystem.FromValue(ReleaseSystem);
        IneligibleGameSystem ineligibleGameSystem = Lib.Enums.IneligibleGameSystem.FromValue(IneligibleGameSystem);
        ScoringSystem scoringSystem = Lib.Domain.ScoringSystems.ScoringSystem.GetScoringSystem(ScoringSystem);

        int unrestrictedReleaseStatusDroppableGames = UnrestrictedReleaseStatusDroppableGames;
        if (UnlimitedUnrestrictedReleaseStatusDroppableGames)
        {
            unrestrictedReleaseStatusDroppableGames = -1;
        }
        int willNotReleaseDroppableGames = WillNotReleaseDroppableGames;
        if (UnlimitedWillNotReleaseDroppableGames)
        {
            willNotReleaseDroppableGames = -1;
        }
        int willReleaseDroppableGames = WillReleaseDroppableGames;
        if (UnlimitedWillReleaseDroppableGames)
        {
            willReleaseDroppableGames = -1;
        }

        var counterPickDeadline = new AnnualDate(CounterPickDeadline.Month, CounterPickDeadline.Day);
        AnnualDate? mightReleaseDroppableDate = null;
        if (MightReleaseDroppableDate.HasValue)
        {
            mightReleaseDroppableDate = new AnnualDate(MightReleaseDroppableDate.Value.Month, MightReleaseDroppableDate.Value.Day);
        }

        var leagueTags = Tags.ToDomain(tagDictionary);

        var standardGameSlots = LeagueSlotRequest.ToDomain(Slots.StandardGameSlots, false, draftIDsByNumber, tagDictionary);
        if (standardGameSlots.IsFailure)
        {
            return Result.Failure<LeagueYearParameters>(standardGameSlots.Error);
        }
        var counterPickSlots = LeagueSlotRequest.ToDomain(Slots.CounterPickSlots, true, draftIDsByNumber, tagDictionary);
        if (counterPickSlots.IsFailure)
        {
            return Result.Failure<LeagueYearParameters>(counterPickSlots.Error);
        }

        LeagueYearParameters parameters = new LeagueYearParameters(Year, LeagueYearName,
            unrestrictedReleaseStatusDroppableGames, willNotReleaseDroppableGames, willReleaseDroppableGames, DropOnlyDraftGames, GrantSuperDrops, CounterPicksBlockDrops, AllowMoveIntoIneligible, MinimumBidAmount, EnableBids,
            leagueTags, standardGameSlots.Value, counterPickSlots.Value, pickupSystem, scoringSystem, tradingSystem, tiebreakSystem, releaseSystem, ineligibleGameSystem, counterPickDeadline, mightReleaseDroppableDate, BidsOnlyBeforeNextScheduledDraft);
        return parameters;
    }

    public Result<NewLeagueYearParameters> ToNewLeagueYear(IReadOnlyList<DraftSettingsRequest> drafts, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = CheckNewLeagueYear(drafts);
        if (requestValid.IsFailure)
        {
            return Result.Failure<NewLeagueYearParameters>(requestValid.Error);
        }

        var draftParams = drafts.Select((d, i) => d.ToDomain(i, Guid.NewGuid())).ToList();
        var draftIDsByNumber = draftParams.Select((draft, index) => (draft.DraftID, DraftNumber: index + 1)).ToDictionary(x => x.DraftNumber, x => x.DraftID);
        var leagueYearParameters = ToDomain(draftIDsByNumber, tagDictionary);
        if (leagueYearParameters.IsFailure)
        {
            return Result.Failure<NewLeagueYearParameters>(leagueYearParameters.Error);
        }

        return new NewLeagueYearParameters(leagueYearParameters.Value, draftParams);
    }

    private static LeagueSlotRequest NewSlot(LeagueSlot slot, IReadOnlyDictionary<Guid, int> draftNumbersByID)
    {
        int? opensStartingWithDraftNumber = slot.OpensStartingWithDraftID.HasValue ? draftNumbersByID[slot.OpensStartingWithDraftID.Value] : null;
        return new LeagueSlotRequest(null, slot.SlotName, slot.SlotShortName, slot.SlotDescription, slot.SlotColor, slot.UsesCustomScores,
            opensStartingWithDraftNumber, slot.CanBeFilledStartingOnDate, slot.CannotBeFilledStartingOnDate,
            new LeagueSlotRequirementsViewModel(slot));
    }
}
