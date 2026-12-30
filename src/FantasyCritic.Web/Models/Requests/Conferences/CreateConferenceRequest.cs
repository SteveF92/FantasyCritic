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

        return Result.Success();
    }

    public Result<ConferenceCreationParameters> ToDomain(MinimalFantasyCriticUser manager, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = IsValid();
        if (requestValid.IsFailure)
        {
            return Result.Failure<ConferenceCreationParameters>(requestValid.Error);
        }

        var newLeagueYear = LeagueYearSettings.ToNewLeagueYear(Drafts, tagDictionary);
        if (newLeagueYear.IsFailure)
        {
            return Result.Failure<ConferenceCreationParameters>(newLeagueYear.Error);
        }

        return new ConferenceCreationParameters(manager, ConferenceName, PrimaryLeagueName, CustomRulesConference,
            newLeagueYear.Value.LeagueYearParameters, newLeagueYear.Value.Drafts);
    }
}

public record EditConferenceRequest(Guid ConferenceID, string ConferenceName, bool CustomRulesConference);
