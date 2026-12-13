using FantasyCritic.Lib.Domain.Requests;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record CreateLeagueDraftRequest(
    Guid LeagueID,
    int Year,
    string Name,
    LocalDate? ScheduledDate,
    int GamesToDraft,
    int CounterPicksToDraft,
    List<LeagueSlotRequest> AdditionalSlots,
    bool CounterPicksMustBeFromThisDraft)
{
    public Result IsValid()
    {
        if (CounterPicksMustBeFromThisDraft && (CounterPicksToDraft > GamesToDraft))
        {
            return Result.Failure("If counter picks must be from this draft, then you must draft at least as many standard games as counter picks.");
        }

        return Result.Success();
    }

    public CreateLeagueDraftParameters ToDomain(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var additionalSlots = AdditionalSlots.Select((slot, index) => slot.ToDomain(index, tagDictionary)).ToList();

        return new CreateLeagueDraftParameters(new LeagueYearKey(LeagueID, Year), Name, ScheduledDate,
            GamesToDraft, CounterPicksToDraft, CounterPicksMustBeFromThisDraft, additionalSlots);
    }
}
