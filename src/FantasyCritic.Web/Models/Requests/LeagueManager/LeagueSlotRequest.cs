using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record LeagueSlotRequest(
    Guid? LeagueSlotID,
    bool CounterPick,
    string? SlotName,
    LeagueSlotRequirementsViewModel Requirements);
