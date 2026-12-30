namespace FantasyCritic.Lib.Domain.Requests;

public class CreateLeagueDraftParameters
{
    public CreateLeagueDraftParameters(LeagueYearKey leagueYearKey, string name, LocalDate? scheduledDate,
        int gamesToDraft, int counterPicksToDraft, bool counterPicksMustBeFromThisDraft,
        DraftOrderMode standardGameDraftOrderMode, DraftOrderMode counterPickDraftOrderMode)
    {
        LeagueYearKey = leagueYearKey;
        Name = name;
        ScheduledDate = scheduledDate;
        GamesToDraft = gamesToDraft;
        CounterPicksToDraft = counterPicksToDraft;
        CounterPicksMustBeFromThisDraft = counterPicksMustBeFromThisDraft;
        StandardGameDraftOrderMode = standardGameDraftOrderMode;
        CounterPickDraftOrderMode = counterPickDraftOrderMode;
    }

    public LeagueYearKey LeagueYearKey { get; }
    public string Name { get; }
    public LocalDate? ScheduledDate { get; }
    public int GamesToDraft { get; }
    public int CounterPicksToDraft { get; }
    public bool CounterPicksMustBeFromThisDraft { get; }
    public DraftOrderMode StandardGameDraftOrderMode { get; }
    public DraftOrderMode CounterPickDraftOrderMode { get; }
}
