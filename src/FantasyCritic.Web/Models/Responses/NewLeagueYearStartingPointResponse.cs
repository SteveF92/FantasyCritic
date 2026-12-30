using FantasyCritic.Web.Models.Requests.LeagueManager;

namespace FantasyCritic.Web.Models.Responses;

/// <summary>
/// A new league year's settings and drafts as last year left them, in the shape of the request that starts the year.
/// The slots are new, and the drafts have no dates, since last year's dates are in last year.
/// </summary>
public class NewLeagueYearStartingPointResponse
{
    public NewLeagueYearStartingPointResponse(LeagueYear lastLeagueYear, int year)
    {
        Year = year;
        OneShotMode = lastLeagueYear.OneShotMode;
        LeagueName = lastLeagueYear.League.LeagueName;
        Drafts = lastLeagueYear.Drafts
            .Select(draft => new DraftSettingsRequest(draft.Name, null, draft.GamesToDraft, draft.CounterPicksToDraft, draft.CounterPicksMustBeFromThisDraft,
                draft.StandardGameDraftOrderMode.Value, draft.CounterPickDraftOrderMode.Value))
            .ToList();
        var optionsForNewYear = lastLeagueYear.Options.CopyForNewLeagueYear(lastLeagueYear.Year, year, lastLeagueYear.Drafts, lastLeagueYear.Drafts);
        LeagueYearSettings = new LeagueYearSettingsRequest(optionsForNewYear, lastLeagueYear.Drafts, year);
    }

    public int Year { get; }
    public bool OneShotMode { get; }
    public string LeagueName { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public IReadOnlyList<DraftSettingsRequest> Drafts { get; }
}
