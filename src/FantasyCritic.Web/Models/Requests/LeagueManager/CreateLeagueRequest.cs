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

        return Result.Success();
    }

    public Result<LeagueCreationParameters> ToDomain(FantasyCriticUser manager, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = IsValid();
        if (requestValid.IsFailure)
        {
            return Result.Failure<LeagueCreationParameters>(requestValid.Error);
        }

        var newLeagueYear = LeagueYearSettings.ToNewLeagueYear(Drafts, tagDictionary);
        if (newLeagueYear.IsFailure)
        {
            return Result.Failure<LeagueCreationParameters>(newLeagueYear.Error);
        }

        return new LeagueCreationParameters(manager, LeagueName, PublicLeague, TestLeague, CustomRulesLeague,
            newLeagueYear.Value.LeagueYearParameters, newLeagueYear.Value.Drafts);
    }
}
