using FantasyCritic.Lib.Domain.Requests;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record DraftSettingsRequest(
    string? Name,
    LocalDate? ScheduledDate,
    int GamesToDraft,
    int CounterPicksToDraft,
    bool CounterPicksMustBeFromThisDraft,
    string StandardGameDraftOrderMode,
    string CounterPickDraftOrderMode)
{
    public DraftParameters ToDomain(int draftIndex, Guid draftID)
    {
        string resolvedName = Name ?? (draftIndex == 0 ? "Initial Draft" : $"Draft {draftIndex + 1}");
        return new DraftParameters(draftID, resolvedName, ScheduledDate, GamesToDraft, CounterPicksToDraft, CounterPicksMustBeFromThisDraft,
            DraftOrderMode.FromValue(StandardGameDraftOrderMode), DraftOrderMode.FromValue(CounterPickDraftOrderMode));
    }
}
