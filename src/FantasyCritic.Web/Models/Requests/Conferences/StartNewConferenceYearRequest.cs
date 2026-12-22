using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Web.Models.Requests.LeagueManager;

namespace FantasyCritic.Web.Models.Requests.Conferences;

public class StartNewConferenceYearRequest
{
    public StartNewConferenceYearRequest(Guid conferenceID, LeagueYearSettingsRequest leagueYearSettings, IReadOnlyList<DraftSettingsRequest> drafts)
    {
        ConferenceID = conferenceID;
        LeagueYearSettings = leagueYearSettings;
        Drafts = drafts;
    }

    public Guid ConferenceID { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public IReadOnlyList<DraftSettingsRequest> Drafts { get; }

    public Result<NewLeagueYearParameters> ToDomain(IReadOnlyDictionary<string, MasterGameTag> tagDictionary) =>
        LeagueYearSettings.ToNewLeagueYear(Drafts, tagDictionary);
}
