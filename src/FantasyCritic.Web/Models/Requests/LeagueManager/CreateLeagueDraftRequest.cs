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
    bool CounterPicksMustBeFromThisDraft,
    string StandardGameDraftOrderMode,
    string CounterPickDraftOrderMode)
{
    private Result IsValid()
    {
        if (CounterPicksMustBeFromThisDraft && (CounterPicksToDraft > GamesToDraft))
        {
            return Result.Failure("If counter picks must be from this draft, then you must draft at least as many standard games as counter picks.");
        }

        return Result.Success();
    }

    public Result<CreateLeagueDraftParameters> ToDomain(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = IsValid();
        if (requestValid.IsFailure)
        {
            return Result.Failure<CreateLeagueDraftParameters>(requestValid.Error);
        }

        var additionalSlots = LeagueSlotRequest.ToDomain(AdditionalSlots, tagDictionary);
        if (additionalSlots.IsFailure)
        {
            return Result.Failure<CreateLeagueDraftParameters>(additionalSlots.Error);
        }

        return new CreateLeagueDraftParameters(new LeagueYearKey(LeagueID, Year), Name, ScheduledDate,
            GamesToDraft, CounterPicksToDraft, CounterPicksMustBeFromThisDraft,
            DraftOrderMode.FromValue(StandardGameDraftOrderMode), DraftOrderMode.FromValue(CounterPickDraftOrderMode), additionalSlots.Value);
    }
}
