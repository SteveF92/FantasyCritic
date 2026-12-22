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
        League = new LeagueViewModel(lastLeagueYear.League, true, true, false);
        var optionsForNewYear = lastLeagueYear.Options.CopyForNewLeagueYear(year);
        LeagueYearSettings = new LeagueYearSettingsRequest(optionsForNewYear, year);
        Drafts = lastLeagueYear.Drafts
            .Select(draft => new DraftSettingsRequest(draft.Name, null, draft.GamesToDraft, draft.CounterPicksToDraft, draft.CounterPicksMustBeFromThisDraft,
                draft.StandardGameDraftOrderMode.Value, draft.CounterPickDraftOrderMode.Value))
            .ToList();
    }

    public int Year { get; }
    public bool OneShotMode { get; }
    public LeagueViewModel League { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public IReadOnlyList<DraftSettingsRequest> Drafts { get; }
}
