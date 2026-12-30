namespace FantasyCritic.Web.Models.Requests.League;

public record ReorderPublisherGamesRequest(Guid PublisherID, List<PublisherSlotStateRequest> SlotStates);

public record PublisherSlotStateRequest(Guid LeagueSlotID, Guid? PublisherGameID);
