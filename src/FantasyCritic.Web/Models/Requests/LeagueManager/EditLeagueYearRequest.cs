using FantasyCritic.Lib.Domain.Requests;

namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public class EditLeagueYearRequest
{
    public EditLeagueYearRequest(Guid leagueID, int year, string? leagueYearName,
        LeagueYearSettingsRequest leagueYearSettings, DraftSettingsRequest? firstDraft)
    {
        LeagueID = leagueID;
        Year = year;
        LeagueYearName = leagueYearName;
        LeagueYearSettings = leagueYearSettings;
        FirstDraft = firstDraft;
    }

    public Guid LeagueID { get; }
    public int Year { get; }
    public string? LeagueYearName { get; }
    public LeagueYearSettingsRequest LeagueYearSettings { get; }
    public DraftSettingsRequest? FirstDraft { get; }

    public Result<(LeagueYearParameters settings, DraftParameters? firstDraft)> ToDomain(LeagueYear existingLeagueYear, IReadOnlyDictionary<string, MasterGameTag> tagDictionary)
    {
        var draftIDsByNumber = existingLeagueYear.Drafts.ToDictionary(x => x.DraftNumber, x => x.DraftID);
        var parsedResult = LeagueYearSettings.ToDomain(draftIDsByNumber, tagDictionary);
        if (parsedResult.IsFailure)
        {
            return Result.Failure<(LeagueYearParameters settings, DraftParameters? firstDraft)>(parsedResult.Error);
        }
        var parsed = parsedResult.Value;

        var slotIDsMatch = LeagueYearSettings.Slots.SlotIDsMatchExistingSlots(existingLeagueYear.Options.LeagueSlots);
        if (slotIDsMatch.IsFailure)
        {
            return Result.Failure<(LeagueYearParameters settings, DraftParameters? firstDraft)>(slotIDsMatch.Error);
        }

        var settings = new LeagueYearParameters(
            Year, LeagueYearName,
            parsed.UnrestrictedReleaseStatusDroppableGames,
            parsed.WillNotReleaseDroppableGames,
            parsed.WillReleaseDroppableGames,
            parsed.DropOnlyDraftGames, parsed.GrantSuperDrops,
            parsed.CounterPicksBlockDrops, parsed.AllowMoveIntoIneligible,
            parsed.MinimumBidAmount, parsed.EnableBids,
            parsed.LeagueTags, parsed.StandardGameSlots, parsed.CounterPickSlots,
            parsed.PickupSystem, parsed.ScoringSystem,
            parsed.TradingSystem, parsed.TiebreakSystem, parsed.ReleaseSystem,
            parsed.IneligibleGameSystem, parsed.CounterPickDeadline,
            parsed.MightReleaseDroppableDate, parsed.BidsOnlyBeforeNextScheduledDraft);
        //A request without a draft name keeps the current one, rather than going back to the default.
        var firstDraftParams = FirstDraft is null
            ? null
            : (FirstDraft with { Name = FirstDraft.Name ?? existingLeagueYear.FirstDraft.Name }).ToDomain(0, existingLeagueYear.FirstDraft.DraftID);
        return (settings, firstDraftParams);
    }
}
