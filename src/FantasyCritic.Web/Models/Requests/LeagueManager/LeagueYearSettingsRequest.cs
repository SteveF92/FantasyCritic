using System.ComponentModel.DataAnnotations;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public class LeagueYearSettingsRequest
{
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

    public Result<LeagueYearParameters> ToDomain(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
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

        var standardGameSlots = LeagueSlotRequest.ToDomain(Slots.StandardGameSlots, false, tagDictionary);
        if (standardGameSlots.IsFailure)
        {
            return Result.Failure<LeagueYearParameters>(standardGameSlots.Error);
        }
        var counterPickSlots = LeagueSlotRequest.ToDomain(Slots.CounterPickSlots, true, tagDictionary);
        if (counterPickSlots.IsFailure)
        {
            return Result.Failure<LeagueYearParameters>(counterPickSlots.Error);
        }

        LeagueYearParameters parameters = new LeagueYearParameters(Year, LeagueYearName,
            unrestrictedReleaseStatusDroppableGames, willNotReleaseDroppableGames, willReleaseDroppableGames, DropOnlyDraftGames, GrantSuperDrops, CounterPicksBlockDrops, AllowMoveIntoIneligible, MinimumBidAmount, EnableBids,
            leagueTags, standardGameSlots.Value, counterPickSlots.Value, pickupSystem, scoringSystem, tradingSystem, tiebreakSystem, releaseSystem, ineligibleGameSystem, counterPickDeadline, mightReleaseDroppableDate, BidsOnlyBeforeNextScheduledDraft);
        return parameters;
    }

}
