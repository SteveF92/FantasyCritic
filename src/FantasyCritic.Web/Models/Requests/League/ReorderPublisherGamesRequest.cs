namespace FantasyCritic.Web.Models.Requests.League;

public record ReorderPublisherGamesRequest(Guid PublisherID, Dictionary<Guid, Guid?> SlotStates);
