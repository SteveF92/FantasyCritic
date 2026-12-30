namespace FantasyCritic.Lib.Domain.Requests;

public record DraftParameters(
    Guid DraftID,
    string? Name,
    LocalDate? ScheduledDate,
    int GamesToDraft,
    int CounterPicksToDraft,
    bool CounterPicksMustBeFromThisDraft,
    DraftOrderMode StandardGameDraftOrderMode,
    DraftOrderMode CounterPickDraftOrderMode);
