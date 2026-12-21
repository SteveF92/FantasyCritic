using FantasyCritic.Lib.Domain.Requests;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public class StartNewLeagueYearRequest
{
    public StartNewLeagueYearRequest(Guid leagueID, LeagueYearSettingsRequest leagueYearSettings, IReadOnlyList<DraftSettingsRequest> drafts)
    {
        LeagueID = leagueID;
        LeagueYearSettings = leagueYearSettings;
        Drafts = drafts;
    }

    public Guid LeagueID { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public IReadOnlyList<DraftSettingsRequest> Drafts { get; }

    public Result<NewLeagueYearParameters> ToDomain(IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var requestValid = LeagueYearSettings.CheckNewLeagueYear(Drafts);
        if (requestValid.IsFailure)
        {
            return Result.Failure<NewLeagueYearParameters>(requestValid.Error);
        }

        var leagueYearParameters = LeagueYearSettings.ToDomain(tagDictionary);
        if (leagueYearParameters.IsFailure)
        {
            return Result.Failure<NewLeagueYearParameters>(leagueYearParameters.Error);
        }

        var draftParams = Drafts.Select((d, i) => d.ToDomain(i)).ToList();
        return new NewLeagueYearParameters(leagueYearParameters.Value, draftParams);
    }
}
