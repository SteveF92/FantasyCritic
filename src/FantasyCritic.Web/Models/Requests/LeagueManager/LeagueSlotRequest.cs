using System.Text.Json.Serialization;
using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record LeagueSlotRequest(
    Guid? LeagueSlotID,
    string? SlotName,
    LeagueSlotRequirementsViewModel Requirements)
{
    public static Result<IReadOnlyList<LeagueSlot>> ToDomain(IReadOnlyList<LeagueSlotRequest> slots, bool counterPick, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var domainResults = slots.Select((slot, index) => slot.ToDomain(index, counterPick, tagDictionary)).ToList();
        var failures = domainResults.Where(x => x.IsFailure).ToList();
        if (failures.Any())
        {
            return Result.Failure<IReadOnlyList<LeagueSlot>>(failures[0].Error);
        }

        return Result.Success<IReadOnlyList<LeagueSlot>>(domainResults.Select(x => x.Value).ToList());
    }

    private Result<LeagueSlot> ToDomain(int slotNumber, bool counterPick, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requiredTags = Requirements.GetRequiredTags(tagDictionary);
        if (requiredTags.IsFailure)
        {
            return Result.Failure<LeagueSlot>(requiredTags.Error);
        }

        return new LeagueSlot(LeagueSlotID ?? Guid.NewGuid(), counterPick, slotNumber, SlotName, requiredTags.Value);
    }
}

public class LeagueSlotListsRequest
{
    [JsonConstructor]
    public LeagueSlotListsRequest(List<LeagueSlotRequest> standardGameSlots, List<LeagueSlotRequest> counterPickSlots)
    {
        StandardGameSlots = standardGameSlots;
        CounterPickSlots = counterPickSlots;
    }

    public List<LeagueSlotRequest> StandardGameSlots { get; }
    public List<LeagueSlotRequest> CounterPickSlots { get; }
}
