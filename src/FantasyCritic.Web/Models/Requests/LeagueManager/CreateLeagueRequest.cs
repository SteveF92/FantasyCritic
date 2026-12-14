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

        var onlyNewSlots = LeagueYearSettings.Slots.HasOnlyNewSlots();
        if (!onlyNewSlots)
        {
            return Result.Failure("All slots requested must be new slots.");
        }

        if (Drafts.Count < 1)
        {
            return Result.Failure("At least one draft is required.");
        }

        for (int i = 0; i < Drafts.Count; i++)
        {
            if (Drafts[i].GamesToDraft < 1)
            {
                return Result.Failure($"Draft {i + 1}: games to draft must be at least 1.");
            }

            if (Drafts[i].CounterPicksToDraft < 0)
            {
                return Result.Failure($"Draft {i + 1}: counter picks to draft cannot be negative.");
            }
        }

        int totalStandardGamesToDraft = Drafts.Sum(d => d.GamesToDraft);
        var totalStandardGames = LeagueYearSettings.Slots.StandardGameSlots.Count;
        if (totalStandardGamesToDraft > totalStandardGames)
        {
            return Result.Failure($"Total games to draft across all drafts ({totalStandardGamesToDraft}) cannot exceed standard games ({totalStandardGames}).");
        }

        int totalCounterPicksToDraft = Drafts.Sum(d => d.CounterPicksToDraft);
        var totalCounterPicks = LeagueYearSettings.Slots.CounterPickSlots.Count;
        if (totalCounterPicksToDraft > totalCounterPicks)
        {
            return Result.Failure($"Total counter picks to draft across all drafts ({totalCounterPicksToDraft}) cannot exceed counter picks ({totalCounterPicks}).");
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
