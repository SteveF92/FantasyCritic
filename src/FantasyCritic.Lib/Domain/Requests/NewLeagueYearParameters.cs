namespace FantasyCritic.Lib.Domain.Requests;

public record NewLeagueYearParameters(LeagueYearParameters LeagueYearParameters, IReadOnlyList<DraftParameters> Drafts);
