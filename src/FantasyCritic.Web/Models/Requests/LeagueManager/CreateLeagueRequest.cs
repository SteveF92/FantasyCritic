using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public class CreateLeagueRequest
{
    public CreateLeagueRequest(string leagueName, bool publicLeague, bool testLeague, bool customRulesLeague,
        LeagueYearSettingsRequest leagueYearSettings, IReadOnlyList<DraftSettingsRequest> drafts)
    {
        LeagueName = leagueName;
        PublicLeague = publicLeague;
        TestLeague = testLeague;
        CustomRulesLeague = customRulesLeague;
        LeagueYearSettings = leagueYearSettings;
        Drafts = drafts;
    }

    public string LeagueName { get; }
    public bool PublicLeague { get; }
    public bool TestLeague { get; }
    public bool CustomRulesLeague { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public IReadOnlyList<DraftSettingsRequest> Drafts { get; }

    private Result IsValid()
    {
        if (string.IsNullOrWhiteSpace(LeagueName))
        {
            return Result.Failure("You cannot have a blank league name.");
        }

        return LeagueYearSettings.CheckNewLeagueYear(Drafts);
    }

    public Result<LeagueCreationParameters> ToDomain(FantasyCriticUser manager, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = IsValid();
        if (requestValid.IsFailure)
        {
            return Result.Failure<LeagueCreationParameters>(requestValid.Error);
        }

        var leagueYearParameters = LeagueYearSettings.ToDomain(tagDictionary);
        if (leagueYearParameters.IsFailure)
        {
            return Result.Failure<LeagueCreationParameters>(leagueYearParameters.Error);
        }

        var draftParams = Drafts.Select((d, i) => d.ToDomain(i)).ToList();
        return new LeagueCreationParameters(manager, LeagueName, PublicLeague, TestLeague, CustomRulesLeague,
            leagueYearParameters.Value, draftParams);
    }
}
