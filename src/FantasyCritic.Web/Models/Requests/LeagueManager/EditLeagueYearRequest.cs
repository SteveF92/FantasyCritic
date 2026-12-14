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
        var parsedResult = LeagueYearSettings.ToDomain(tagDictionary);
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

        var standardGameSlots = LeagueSlotRequest.ToDomain(LeagueYearSettings.Slots.StandardGameSlots, false, tagDictionary);
        if (standardGameSlots.IsFailure)
        {
            return Result.Failure<(LeagueYearParameters settings, DraftParameters? firstDraft)>(standardGameSlots.Error);
        }

        var counterPickSlots = LeagueSlotRequest.ToDomain(LeagueYearSettings.Slots.CounterPickSlots, true, tagDictionary);
        if (counterPickSlots.IsFailure)
        {
            return Result.Failure<(LeagueYearParameters settings, DraftParameters? firstDraft)>(counterPickSlots.Error);
        }

        var settings = new LeagueYearParameters(
            Year, LeagueYearName,
            parsed.UnrestrictedReleaseStatusDroppableGames,
            parsed.WillNotReleaseDroppableGames,
            parsed.WillReleaseDroppableGames,
            parsed.DropOnlyDraftGames, parsed.GrantSuperDrops,
            parsed.CounterPicksBlockDrops, parsed.AllowMoveIntoIneligible,
            parsed.MinimumBidAmount, parsed.EnableBids,
            parsed.LeagueTags, standardGameSlots.Value, counterPickSlots.Value,
            parsed.PickupSystem, parsed.ScoringSystem,
            parsed.TradingSystem, parsed.TiebreakSystem, parsed.ReleaseSystem,
            parsed.IneligibleGameSystem, parsed.CounterPickDeadline,
            parsed.MightReleaseDroppableDate, parsed.BidsOnlyBeforeNextScheduledDraft);
        var firstDraftParams = FirstDraft?.ToDomain(0);
        return (settings, firstDraftParams);
    }
}
