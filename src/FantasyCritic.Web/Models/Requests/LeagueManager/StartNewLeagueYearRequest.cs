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

    public Result<NewLeagueYearParameters> ToDomain(IReadOnlyDictionary<string, MasterGameTag> tagDictionary) =>
        LeagueYearSettings.ToNewLeagueYear(Drafts, tagDictionary);
}
