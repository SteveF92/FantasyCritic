using FantasyCritic.Lib.Domain.Requests;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record CreateLeagueDraftRequest(
    Guid LeagueID,
    int Year,
    string Name,
    LocalDate? ScheduledDate,
    int GamesToDraft,
    int CounterPicksToDraft,
    LeagueSlotListsRequest AdditionalSlots,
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

        var onlyNewSlots = AdditionalSlots.HasOnlyNewSlots();
        if (!onlyNewSlots)
        {
            return Result.Failure("All slots requested must be new slots.");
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

        var additionalStandardSlots = LeagueSlotRequest.ToDomain(AdditionalSlots.StandardGameSlots, false, tagDictionary);
        if (additionalStandardSlots.IsFailure)
        {
            return Result.Failure<CreateLeagueDraftParameters>(additionalStandardSlots.Error);
        }

        var additionalCounterPickSlots = LeagueSlotRequest.ToDomain(AdditionalSlots.CounterPickSlots, true, tagDictionary);
        if (additionalCounterPickSlots.IsFailure)
        {
            return Result.Failure<CreateLeagueDraftParameters>(additionalCounterPickSlots.Error);
        }

        return new CreateLeagueDraftParameters(new LeagueYearKey(LeagueID, Year), Name, ScheduledDate,
            GamesToDraft, CounterPicksToDraft, CounterPicksMustBeFromThisDraft,
            DraftOrderMode.FromValue(StandardGameDraftOrderMode), DraftOrderMode.FromValue(CounterPickDraftOrderMode), additionalStandardSlots.Value, additionalCounterPickSlots.Value);
    }
}
