using FantasyCritic.Lib.Domain.ScoringSystems;

namespace FantasyCritic.Lib.Domain.Requests;

public class LeagueYearParameters
{
    public LeagueYearParameters(int year, string? leagueYearName,
        int unrestrictedReleaseStatusDroppableGames, int willNotReleaseDroppableGames, int willReleaseDroppableGames, bool dropOnlyDraftGames, bool grantSuperDrops,
        bool counterPicksBlockDrops, bool allowMoveIntoIneligible, int minimumBidAmount, bool enableBids,
        IEnumerable<LeagueTagStatus> leagueTags, IEnumerable<LeagueSlot> standardGameSlots, IEnumerable<LeagueSlot> counterPickSlots,
        PickupSystem pickupSystem, ScoringSystem scoringSystem, TradingSystem tradingSystem, TiebreakSystem tiebreakSystem, ReleaseSystem releaseSystem,
        IneligibleGameSystem ineligibleGameSystem,
        AnnualDate counterPickDeadline, AnnualDate? mightReleaseDroppableDate, bool bidsOnlyBeforeNextScheduledDraft)
    {
        Year = year;
        LeagueYearName = leagueYearName;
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
        StandardGameSlots = standardGameSlots.ToList();
        CounterPickSlots = counterPickSlots.ToList();
        if (StandardGameSlots.Any(x => x.CounterPick))
        {
            throw new Exception("Standard slot list cannot contain counter picks.");
        }

        if (CounterPickSlots.Any(x => !x.CounterPick))
        {
            throw new Exception("Counter Pick slot list cannot contain standard games.");
        }

        PickupSystem = pickupSystem;
        ScoringSystem = scoringSystem;
        TradingSystem = tradingSystem;
        TiebreakSystem = tiebreakSystem;
        ReleaseSystem = releaseSystem;
        IneligibleGameSystem = ineligibleGameSystem;
        CounterPickDeadline = counterPickDeadline;
        MightReleaseDroppableDate = mightReleaseDroppableDate;
        BidsOnlyBeforeNextScheduledDraft = bidsOnlyBeforeNextScheduledDraft;
    }

    public int Year { get; }
    public string? LeagueYearName { get; }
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
    public IReadOnlyList<LeagueSlot> StandardGameSlots { get; }
    public IReadOnlyList<LeagueSlot> CounterPickSlots { get; }
    public PickupSystem PickupSystem { get; }
    public ScoringSystem ScoringSystem { get; }
    public TradingSystem TradingSystem { get; }
    public TiebreakSystem TiebreakSystem { get; }
    public ReleaseSystem ReleaseSystem { get; }
    public IneligibleGameSystem IneligibleGameSystem { get; }
    public AnnualDate CounterPickDeadline { get; }
    public AnnualDate? MightReleaseDroppableDate { get; }
    public bool BidsOnlyBeforeNextScheduledDraft { get; }
}
