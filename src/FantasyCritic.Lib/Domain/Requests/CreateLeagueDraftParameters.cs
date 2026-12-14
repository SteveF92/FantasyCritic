namespace FantasyCritic.Lib.Domain.Requests;

public class CreateLeagueDraftParameters
{
    public CreateLeagueDraftParameters(LeagueYearKey leagueYearKey, string name, LocalDate? scheduledDate,
        int gamesToDraft, int counterPicksToDraft, bool counterPicksMustBeFromThisDraft,
        DraftOrderMode standardGameDraftOrderMode, DraftOrderMode counterPickDraftOrderMode,
        IReadOnlyList<LeagueSlot> additionalStandardGameSlots, IReadOnlyList<LeagueSlot> additionalCounterPickSlots)
    {
        if (additionalStandardGameSlots.Any(x => x.CounterPick))
        {
            throw new Exception("Standard slot list cannot contain counter picks.");
        }

        if (additionalCounterPickSlots.Any(x => !x.CounterPick))
        {
            throw new Exception("Counter Pick slot list cannot contain standard games.");
        }

        LeagueYearKey = leagueYearKey;
        Name = name;
        ScheduledDate = scheduledDate;
        GamesToDraft = gamesToDraft;
        CounterPicksToDraft = counterPicksToDraft;
        CounterPicksMustBeFromThisDraft = counterPicksMustBeFromThisDraft;
        StandardGameDraftOrderMode = standardGameDraftOrderMode;
        CounterPickDraftOrderMode = counterPickDraftOrderMode;
        AdditionalStandardGameSlots = additionalStandardGameSlots;
        AdditionalCounterPickSlots = additionalCounterPickSlots;
    }

    public LeagueYearKey LeagueYearKey { get; }
    public string Name { get; }
    public LocalDate? ScheduledDate { get; }
    public int GamesToDraft { get; }
    public int CounterPicksToDraft { get; }
    public bool CounterPicksMustBeFromThisDraft { get; }
    public DraftOrderMode StandardGameDraftOrderMode { get; }
    public DraftOrderMode CounterPickDraftOrderMode { get; }
    public IReadOnlyList<LeagueSlot> AdditionalStandardGameSlots { get; }
    public IReadOnlyList<LeagueSlot> AdditionalCounterPickSlots { get; }
}
