using System.Text.Json.Serialization;
using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record LeagueSlotRequest(
    Guid? LeagueSlotID,
    string? SlotName,
    string? SlotShortName,
    string? SlotDescription,
    string? SlotColor,
    bool UsesCustomScores,
    int? OpensStartingWithDraftNumber,
    LocalDate? CanBeFilledStartingOnDate,
    LocalDate? CannotBeFilledStartingOnDate,
    LeagueSlotRequirementsViewModel Requirements)
{
    public static Result<IReadOnlyList<LeagueSlot>> ToDomain(IReadOnlyList<LeagueSlotRequest> slots, bool counterPick, IReadOnlyDictionary<int, Guid> draftIDsByNumber, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var domainResults = slots.Select((slot, index) => slot.ToDomain(index, counterPick, draftIDsByNumber, tagDictionary)).ToList();
        var failures = domainResults.Where(x => x.IsFailure).ToList();
        if (failures.Any())
        {
            return Result.Failure<IReadOnlyList<LeagueSlot>>(failures[0].Error);
        }

        return Result.Success<IReadOnlyList<LeagueSlot>>(domainResults.Select(x => x.Value).ToList());
    }

    private Result<LeagueSlot> ToDomain(int slotNumber, bool counterPick, IReadOnlyDictionary<int, Guid> draftIDsByNumber, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requiredTags = Requirements.GetRequiredTags(tagDictionary);
        if (requiredTags.IsFailure)
        {
            return Result.Failure<LeagueSlot>(requiredTags.Error);
        }

        var bannedTags = Requirements.GetBannedTags(tagDictionary);
        if (bannedTags.IsFailure)
        {
            return Result.Failure<LeagueSlot>(bannedTags.Error);
        }

        Guid? opensStartingWithDraftID = null;
        if (OpensStartingWithDraftNumber.HasValue)
        {
            if (!draftIDsByNumber.TryGetValue(OpensStartingWithDraftNumber.Value, out var draftID))
            {
                return Result.Failure<LeagueSlot>("Draft not found.");
            }

            opensStartingWithDraftID = draftID;
        }

        return new LeagueSlot(LeagueSlotID ?? Guid.NewGuid(), counterPick, slotNumber,
            SlotName, SlotShortName, SlotDescription, SlotColor, UsesCustomScores, opensStartingWithDraftID,
            CanBeFilledStartingOnDate, CannotBeFilledStartingOnDate,
            Requirements.MustBeReleasedAfterOrOnDate, Requirements.MustBeReleasedBeforeOrOnDate,
            requiredTags.Value, bannedTags.Value);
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

    public bool HasOnlyNewSlots()
    {
        return StandardGameSlots.Concat(CounterPickSlots).All(x => !x.LeagueSlotID.HasValue);
    }

    public Result SlotIDsMatchExistingSlots(IReadOnlyList<LeagueSlot> existingSlots)
    {
        var requestedSlotIDs = SlotIDsInList(StandardGameSlots.Concat(CounterPickSlots)).ToList();
        if (requestedSlotIDs.Count != requestedSlotIDs.Distinct().Count())
        {
            return Result.Failure("Invalid duplicate slots requested.");
        }

        var existingSlotDictionary = existingSlots.ToDictionary(x => x.LeagueSlotID);
        if (requestedSlotIDs.Any(x => !existingSlotDictionary.ContainsKey(x)))
        {
            return Result.Failure("Invalid slots requested.");
        }

        var slotChangesKind = SlotIDsInList(StandardGameSlots).Any(x => existingSlotDictionary[x].CounterPick) ||
                              SlotIDsInList(CounterPickSlots).Any(x => !existingSlotDictionary[x].CounterPick);
        if (slotChangesKind)
        {
            return Result.Failure("Invalid change of slot type.");
        }

        return Result.Success();
    }

    private static IEnumerable<Guid> SlotIDsInList(IEnumerable<LeagueSlotRequest> slots)
    {
        return slots.Where(x => x.LeagueSlotID.HasValue).Select(x => x.LeagueSlotID!.Value);
    }
}
