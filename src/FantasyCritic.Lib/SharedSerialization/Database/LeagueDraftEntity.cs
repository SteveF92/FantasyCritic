namespace FantasyCritic.Lib.SharedSerialization.Database;

public class LeagueDraftEntity
{
    public LeagueDraftEntity()
    {

    }

    public LeagueDraftEntity(LeagueDraft domain)
    {
        DraftID = domain.DraftID;
        LeagueID = domain.LeagueYearKey.LeagueID;
        Year = domain.LeagueYearKey.Year;
        DraftNumber = domain.DraftNumber;
        Name = domain.Name;
        ScheduledDate = domain.ScheduledDate;
        GamesToDraft = domain.GamesToDraft;
        CounterPicksToDraft = domain.CounterPicksToDraft;
        CounterPicksMustBeFromThisDraft = domain.CounterPicksMustBeFromThisDraft;
        StandardGameDraftOrderMode = domain.StandardGameDraftOrderMode.Value;
        CounterPickDraftOrderMode = domain.CounterPickDraftOrderMode.Value;
        DraftOrderSet = domain.DraftOrderSet;
        PlayStatus = domain.PlayStatus.Value;
        DraftStartedTimestamp = domain.DraftStartedTimestamp;
    }

    public Guid DraftID { get; set; }
    public Guid LeagueID { get; set; }
    public int Year { get; set; }
    public int DraftNumber { get; set; }
    public string Name { get; set; } = null!;
    public LocalDate? ScheduledDate { get; set; }
    public int GamesToDraft { get; set; }
    public int CounterPicksToDraft { get; set; }
    public bool CounterPicksMustBeFromThisDraft { get; set; }
    public string StandardGameDraftOrderMode { get; set; } = null!;
    public string CounterPickDraftOrderMode { get; set; } = null!;
    public bool DraftOrderSet { get; set; }
    public string PlayStatus { get; set; } = null!;
    public Instant? DraftStartedTimestamp { get; set; }

    public LeagueDraft ToDomain(IEnumerable<PublisherDraftInfo> publisherDraftInfos)
    {
        return new LeagueDraft(DraftID, new LeagueYearKey(LeagueID, Year), DraftNumber, Name, ScheduledDate,
            GamesToDraft, CounterPicksToDraft, CounterPicksMustBeFromThisDraft,
            DraftOrderMode.FromValue(StandardGameDraftOrderMode), DraftOrderMode.FromValue(CounterPickDraftOrderMode),
            DraftOrderSet, Lib.Enums.PlayStatus.FromValue(PlayStatus), publisherDraftInfos, DraftStartedTimestamp);
    }
}
