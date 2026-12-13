using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record LeagueSlotRequest(
    Guid? LeagueSlotID,
    bool CounterPick,
    string? SlotName,
    LeagueSlotRequirementsViewModel Requirements)
{
    public LeagueSlot ToDomain(int slotNumber, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requiredTags = Requirements.RequiredTags.Select(x => tagDictionary[x]).ToList();
        return new LeagueSlot(Guid.NewGuid(), CounterPick, slotNumber, SlotName, requiredTags);
    }
}
