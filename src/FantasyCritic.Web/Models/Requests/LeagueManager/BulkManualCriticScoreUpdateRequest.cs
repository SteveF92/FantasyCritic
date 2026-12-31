namespace FantasyCritic.Web.Models.Requests.LeagueManager;

public record BulkManualCriticScoreUpdateRequest(Guid LeagueID, int Year, List<ManualCriticScoreUpdateRequest> ScoreUpdates);
public record ManualCriticScoreUpdateRequest(Guid MasterGameID, decimal? CriticScore);
