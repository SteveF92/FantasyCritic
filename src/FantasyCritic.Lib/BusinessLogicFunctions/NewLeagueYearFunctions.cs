using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Domain.Requests;

namespace FantasyCritic.Lib.BusinessLogicFunctions;

public static class NewLeagueYearFunctions
{
    public static Result<IReadOnlyList<LeagueDraft>> CheckNewLeagueYear(LeagueYearKey leagueYearKey, LeagueOptions options, IReadOnlyList<DraftParameters> draftParameters, SupportedYear newYear)
    {
        var validateOptions = options.Validate(newYear);
        if (validateOptions.IsFailure)
        {
            return Result.Failure<IReadOnlyList<LeagueDraft>>(validateOptions.Error);
        }

        if (!options.ScoringSystem.SupportedInYear(leagueYearKey.Year))
        {
            return Result.Failure<IReadOnlyList<LeagueDraft>>("That scoring mode is no longer supported.");
        }

        var drafts = BuildNewDrafts(leagueYearKey, draftParameters);
        var draftValidationResult = DraftFunctions.ValidateDrafts(drafts);
        if (draftValidationResult.Any())
        {
            return Result.Failure<IReadOnlyList<LeagueDraft>>(string.Join("\n", draftValidationResult));
        }

        return Result.Success(drafts);
    }

    private static IReadOnlyList<LeagueDraft> BuildNewDrafts(LeagueYearKey leagueYearKey, IReadOnlyList<DraftParameters> drafts)
    {
        return drafts.Select((d, i) => new LeagueDraft(
                Guid.NewGuid(), leagueYearKey, i + 1,
                d.Name ?? (i == 0 ? "Initial Draft" : $"Draft {i + 1}"),
                d.ScheduledDate, d.GamesToDraft, d.CounterPicksToDraft, d.CounterPicksMustBeFromThisDraft,
                d.StandardGameDraftOrderMode, d.CounterPickDraftOrderMode,
                false, PlayStatus.NotStartedDraft, new List<PublisherDraftInfo>(), null))
            .ToList();
    }
}
