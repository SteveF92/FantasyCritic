using FantasyCritic.Web.Models.Requests.LeagueManager;
using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Responses;

/// <summary>
/// A new league year's settings and drafts as last year left them, in the shape of the request that starts the year.
/// The slots are new, and the drafts have no dates, since last year's dates are in last year.
/// </summary>
public class NewLeagueYearStartingPointResponse
{
    public NewLeagueYearStartingPointResponse(LeagueYear lastLeagueYear, int year)
    {
        var options = lastLeagueYear.Options.CopyForNewLeagueYear(year);
        Year = year;
        LeagueYearSettings = new LeagueYearSettingsRequest
        {
            Year = year,
            LeagueYearName = null,
            Slots = new LeagueSlotListsRequest(options.StandardGameSlots.Select(NewSlot).ToList(), options.CounterPickSlots.Select(NewSlot).ToList()),
            UnrestrictedReleaseStatusDroppableGames = Math.Max(options.UnrestrictedReleaseStatusDroppableGames, 0),
            UnlimitedUnrestrictedReleaseStatusDroppableGames = options.UnrestrictedReleaseStatusDroppableGames == -1,
            WillNotReleaseDroppableGames = Math.Max(options.WillNotReleaseDroppableGames, 0),
            UnlimitedWillNotReleaseDroppableGames = options.WillNotReleaseDroppableGames == -1,
            WillReleaseDroppableGames = Math.Max(options.WillReleaseDroppableGames, 0),
            UnlimitedWillReleaseDroppableGames = options.WillReleaseDroppableGames == -1,
            DropOnlyDraftGames = options.DropOnlyDraftGames,
            GrantSuperDrops = options.GrantSuperDrops,
            CounterPicksBlockDrops = options.CounterPicksBlockDrops,
            AllowMoveIntoIneligible = options.AllowMoveIntoIneligible,
            MinimumBidAmount = options.MinimumBidAmount,
            EnableBids = options.EnableBids,
            BidsOnlyBeforeNextScheduledDraft = options.BidsOnlyBeforeNextScheduledDraft,
            PickupSystem = options.PickupSystem.Value,
            ScoringSystem = options.ScoringSystem.Name,
            TradingSystem = options.TradingSystem.Value,
            TiebreakSystem = options.TiebreakSystem.Value,
            ReleaseSystem = options.ReleaseSystem.Value,
            IneligibleGameSystem = options.IneligibleGameSystem.Value,
            CounterPickDeadline = options.CounterPickDeadline.InYear(year),
            MightReleaseDroppableDate = options.MightReleaseDroppableDate?.InYear(year),
            Tags = new LeagueTagOptionsViewModel(
                options.LeagueTags.Where(x => x.Status.Equals(TagStatus.Banned)).Select(x => x.Tag.Name).ToList(),
                options.LeagueTags.Where(x => x.Status.Equals(TagStatus.Required)).Select(x => x.Tag.Name).ToList())
        };
        Drafts = lastLeagueYear.Drafts
            .Select(draft => new DraftSettingsRequest(draft.Name, null, draft.GamesToDraft, draft.CounterPicksToDraft, draft.CounterPicksMustBeFromThisDraft,
                draft.StandardGameDraftOrderMode.Value, draft.CounterPickDraftOrderMode.Value))
            .ToList();
    }

    public int Year { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public IReadOnlyList<DraftSettingsRequest> Drafts { get; }

    private static LeagueSlotRequest NewSlot(LeagueSlot slot) => new(null, slot.SlotName, new LeagueSlotRequirementsViewModel(slot));
}
