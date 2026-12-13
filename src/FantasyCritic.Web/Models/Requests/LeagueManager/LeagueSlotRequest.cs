using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record LeagueSlotRequest(
    Guid? LeagueSlotID,
    bool CounterPick,
    string? SlotName,
    LeagueSlotRequirementsViewModel Requirements)
{
    public static Result<IReadOnlyList<LeagueSlot>> ToDomain(IReadOnlyList<LeagueSlotRequest> slots, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var standardSlots = slots.Where(x => !x.CounterPick).Select((slot, index) => slot.ToDomain(index, tagDictionary)).ToList();
        var counterPickSlots = slots.Where(x => x.CounterPick).Select((slot, index) => slot.ToDomain(index, tagDictionary)).ToList();
        var failures = standardSlots.Concat(counterPickSlots).Where(x => x.IsFailure).ToList();
        if (failures.Any())
        {
            return Result.Failure<IReadOnlyList<LeagueSlot>>(failures[0].Error);
        }

        return Result.Success<IReadOnlyList<LeagueSlot>>([..standardSlots.Select(x => x.Value), ..counterPickSlots.Select(x => x.Value)]);
    }

    private Result<LeagueSlot> ToDomain(int slotNumber, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requiredTags = Requirements.GetRequiredTags(tagDictionary);
        if (requiredTags.IsFailure)
        {
            return Result.Failure<LeagueSlot>(requiredTags.Error);
        }

        return new LeagueSlot(Guid.NewGuid(), CounterPick, slotNumber, SlotName, requiredTags.Value);
    }
}
