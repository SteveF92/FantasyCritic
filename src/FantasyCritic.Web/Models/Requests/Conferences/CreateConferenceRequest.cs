using FantasyCritic.Lib.Domain.Conferences;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Web.Models.Requests.LeagueManager;

namespace FantasyCritic.Web.Models.Requests.Conferences;

public class CreateConferenceRequest
{
    public CreateConferenceRequest(string conferenceName, string primaryLeagueName, bool customRulesConference,
        LeagueYearSettingsRequest leagueYearSettings, IReadOnlyList<DraftSettingsRequest> drafts)
    {
        ConferenceName = conferenceName;
        PrimaryLeagueName = primaryLeagueName;
        CustomRulesConference = customRulesConference;
        LeagueYearSettings = leagueYearSettings;
        Drafts = drafts;
    }

    public string ConferenceName { get; }
    public string PrimaryLeagueName { get; }
    public bool CustomRulesConference { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public IReadOnlyList<DraftSettingsRequest> Drafts { get; }

    private Result IsValid()
    {
        if (string.IsNullOrWhiteSpace(ConferenceName))
        {
            return Result.Failure("You cannot have a blank conference name.");
        }

        if (string.IsNullOrWhiteSpace(PrimaryLeagueName))
        {
            return Result.Failure("You cannot have a blank league name.");
        }

        var onlyNewSlots = LeagueYearSettings.Slots.HasOnlyNewSlots();
        if (!onlyNewSlots)
        {
            return Result.Failure("All slots requested must be new slots.");
        }

        if (Drafts.Count < 1)
        {
            return Result.Failure("At least one draft is required.");
        }

        for (int i = 0; i < Drafts.Count; i++)
        {
            if (Drafts[i].GamesToDraft < 1)
            {
                return Result.Failure($"Draft {i + 1}: games to draft must be at least 1.");
            }

            if (Drafts[i].CounterPicksToDraft < 0)
            {
                return Result.Failure($"Draft {i + 1}: counter picks to draft cannot be negative.");
            }
        }

        int totalStandardGamesToDraft = Drafts.Sum(d => d.GamesToDraft);
        var totalStandardGames = LeagueYearSettings.Slots.StandardGameSlots.Count;
        if (totalStandardGamesToDraft > totalStandardGames)
        {
            return Result.Failure($"Total games to draft across all drafts ({totalStandardGamesToDraft}) cannot exceed standard games ({totalStandardGames}).");
        }

        int totalCounterPicksToDraft = Drafts.Sum(d => d.CounterPicksToDraft);
        var totalCounterPicks = LeagueYearSettings.Slots.CounterPickSlots.Count;
        if (totalCounterPicksToDraft > totalCounterPicks)
        {
            return Result.Failure($"Total counter picks to draft across all drafts ({totalCounterPicksToDraft}) cannot exceed counter picks ({totalCounterPicks}).");
        }

        return Result.Success();
    }

    public Result<ConferenceCreationParameters> ToDomain(MinimalFantasyCriticUser manager, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = IsValid();
        if (requestValid.IsFailure)
        {
            return Result.Failure<ConferenceCreationParameters>(requestValid.Error);
        }

        var leagueYearParameters = LeagueYearSettings.ToDomain(tagDictionary);
        if (leagueYearParameters.IsFailure)
        {
            return Result.Failure<ConferenceCreationParameters>(leagueYearParameters.Error);
        }

        var draftParams = Drafts.Select((d, i) => d.ToDomain(i)).ToList();
        return new ConferenceCreationParameters(manager, ConferenceName, PrimaryLeagueName, CustomRulesConference,
            leagueYearParameters.Value, draftParams);
    }
}

public record EditConferenceRequest(Guid ConferenceID, string ConferenceName, bool CustomRulesConference);
