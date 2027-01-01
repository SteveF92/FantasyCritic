using FantasyCritic.Lib.Domain.Calculations;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Trades;
using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Lib.Interfaces;

public interface IFantasyCriticRepo
{
    Task<League?> GetLeague(Guid id);
    Task<string?> GetLeagueYearDisplayName(LeagueYearKey key);
    Task<LeagueYearKey?> GetLeagueYearKeyForPublisherID(Guid publisherID);
    Task CreateLeague(League league, int initialYear, LeagueOptions options, IReadOnlyList<LeagueDraft> drafts);
    Task AddNewLeagueYear(League league, int year, LeagueOptions options, IReadOnlyList<FantasyCriticUser> mostRecentActivePlayers, IReadOnlyList<LeagueDraft> drafts, string? leagueYearName);
    Task EditLeagueYear(LeagueYear leagueYear, IReadOnlyDictionary<PublisherGame, LeagueSlot> slotAssignments, LeagueManagerAction settingsChangeAction);

    Task CreateLeagueDraft(LeagueDraft draft, LeagueManagerAction newDraftAction);
    Task EditLeagueDraft(LeagueDraft updatedDraft, LeagueManagerAction managerAction);
    Task DeleteLeagueDraft(LeagueDraft draft, LeagueManagerAction managerAction);

    Task<IReadOnlyList<FantasyCriticUser>> GetUsersInLeague(Guid leagueID);
    Task<IReadOnlyList<FantasyCriticUser>> GetActivePlayersForLeagueYear(Guid leagueID, int year);

    Task SetPlayerActiveStatus(LeagueYear leagueYear, IReadOnlyDictionary<FantasyCriticUser, bool> usersToChange);
    Task<IReadOnlyList<FantasyCriticUser>> GetLeagueFollowers(League league);
    Task<bool> UserIsFollowingLeague(FantasyCriticUser currentUser, League league);
    Task<IReadOnlyList<LeagueWithMostRecentYearStatus>> GetLeaguesForUser(FantasyCriticUser user);
    Task<IReadOnlyList<LeaguePublisherRowForUser>> GetLeaguePublisherRowsForUsers(IEnumerable<Guid> userIDs);
    Task<IReadOnlyDictionary<FantasyCriticUser, IReadOnlyList<LeagueYearKey>>> GetUsersWithLeagueYearsWithPublisher();

    Task FollowLeague(League league, FantasyCriticUser user);
    Task UnfollowLeague(League league, FantasyCriticUser user);

    Task<LeagueInvite?> GetInvite(Guid inviteID);
    Task<IReadOnlyList<CompleteLeagueInvite>> GetCompleteLeagueInvites(FantasyCriticUser currentUser);
    Task SetAutoDraft(Publisher publisher, AutoDraftSettings settings);
    Task<IReadOnlyList<LeagueInvite>> GetOutstandingInvitees(League league);
    Task SaveInvite(LeagueInvite leagueInvite);
    Task AcceptInvite(LeagueInvite leagueInvite, FantasyCriticUser user);
    Task DeleteInvite(LeagueInvite leagueInvite);
    Task AddPlayerToLeague(League league, FantasyCriticUser inviteUser);
    Task SaveInviteLink(LeagueInviteLink inviteLink);
    Task DeactivateInviteLink(LeagueInviteLink inviteID);
    Task<IReadOnlyList<LeagueInviteLink>> GetInviteLinks(League league);
    Task<LeagueInviteLink?> GetInviteLinkByInviteCode(Guid inviteCode);
    Task ReassignPublisher(LeagueYear leagueYear, Publisher publisherToReassign, FantasyCriticUser newUser);
    Task DisconnectPlayer(LeagueYear leagueYear, Publisher publisher, IReadOnlyList<Trade> tradesToReject, LeagueAction leagueAction);
    Task RemovePublisher(Publisher publisher, LeagueManagerAction managerAction);
    Task SetArchiveStatusForUser(League league, bool archive, FantasyCriticUser user);

    Task RemovePlayerFromLeague(League league, FantasyCriticUser removeUser);
    Task<bool> UserHasPublisherInLeague(League league, FantasyCriticUser user);
    Task TransferLeagueManager(League league, FantasyCriticUser newManager);

    Task CreatePublisher(Publisher publisher);
    Task AddPublisherGame(PublisherGame publisherGame, LeagueAction leagueAction);
    Task AssociatePublisherGame(Publisher publisher, PublisherGame publisherGame, MasterGame masterGame, LeagueAction leagueAction);
    Task MergeMasterGame(MasterGame removeMasterGame, MasterGame mergeIntoMasterGame);
    Task ReorderPublisherGames(Publisher publisher, IReadOnlyDictionary<LeagueSlot, PublisherGame?> slotsToUpdate);

    Task<IReadOnlyList<SupportedYear>> GetSupportedYears();
    Task<SupportedYear> GetSupportedYear(int year);

    Task<IReadOnlyList<LeagueYear>> GetLeagueYears(int year, bool includeDeleted = false);
    Task<IReadOnlyList<LeagueYear>> GetActiveLeagueYears(IEnumerable<Guid> leagueIDs);

    Task<IReadOnlyList<PublicLeagueYearStats>> GetPublicLeagueYears(int year, int? count);

    Task UpdatePublisherGameCalculatedStats(IReadOnlyDictionary<Guid, PublisherGameCalculatedStats> calculatedStats);
    Task UpdateLeagueWinners(IReadOnlyDictionary<LeagueYearKey, FantasyCriticUser> winningUsers, bool recalculate);

    Task FullyRemovePublisherGame(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame);

    Task ManagerRemovePublisherGame(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame, FormerPublisherGame formerPublisherGame, LeagueAction leagueAction);
    Task SuperDropGame(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame, FormerPublisherGame formerPublisherGame, LeagueAction leagueAction);
    Task ManuallyScoreGame(PublisherGame publisherGame, decimal? manualCriticScore, decimal? manualBonusFantasyPoints, IReadOnlyList<LeagueAction> actions);
    Task BulkManuallyScoreGames(IReadOnlyDictionary<Guid, decimal?> manualCriticScoresByPublisherGameID, LeagueManagerAction action);
    Task ManuallySetWillNotRelease(PublisherGame publisherGame, bool willNotRelease, LeagueManagerAction action);

    Task CreatePickupBid(PickupBid currentBid);
    Task RemovePickupBid(PickupBid bid);
    Task<IReadOnlyList<PickupBid>> GetActivePickupBids(LeagueYear leagueYear, Publisher publisher);
    Task<IReadOnlyDictionary<LeagueYear, IReadOnlyList<PickupBid>>> GetActivePickupBids(int year, IReadOnlyList<LeagueYear> leagueYears);
    Task<IReadOnlyList<PickupBid>> GetActivePickupBids(LeagueYear leagueYear);
    Task<IReadOnlyList<PickupBid>> GetProcessedPickupBids(int year, IReadOnlyList<LeagueYear> allLeagueYears);
    Task<IReadOnlyList<PickupBid>> GetProcessedPickupBids(LeagueYear leagueYear);
    Task<PickupBid?> GetPickupBid(Guid bidID);
    Task SetBidPriorityOrder(IReadOnlyList<KeyValuePair<PickupBid, int>> bidPriorities);

    Task CreateDropRequest(DropRequest currentDropRequest);
    Task RemoveDropRequest(DropRequest dropRequest);
    Task<IReadOnlyList<DropRequest>> GetActiveDropRequests(LeagueYear leagueYear, Publisher publisher);
    Task<IReadOnlyDictionary<LeagueYear, IReadOnlyList<DropRequest>>> GetActiveDropRequests(int year, IReadOnlyList<LeagueYear> allLeagueYears);
    Task<IReadOnlyList<DropRequest>> GetProcessedDropRequests(LeagueYear leagueYear);
    Task<IReadOnlyList<DropRequest>> GetProcessedDropRequests(int year, IReadOnlyList<LeagueYear> allLeagueYears);
    Task<DropRequest?> GetDropRequest(Guid dropRequestID);

    Task<BidsAndDropsSet> GetPickupBidsAndDropsForProcessingSets(IEnumerable<ActionProcessingSetMetadata> processingSetsToInclude, IDictionary<int, IReadOnlyList<LeagueYear>>? leagueYearCache = null);
    Task InsertTopBidsAndDrops(IReadOnlyList<TopBidsAndDropsGame> topBidsAndDrops);
    Task ReplaceTopBidsAndDropsForProcessDate(LocalDate processDate, IReadOnlyList<TopBidsAndDropsGame> topBidsAndDrops);

    Task<IReadOnlyList<QueuedGame>> GetQueuedGames(Publisher publisher);
    Task QueueGame(QueuedGame queuedGame);
    Task RemoveQueuedGame(QueuedGame queuedGame);
    Task SetQueueRankings(IReadOnlyList<KeyValuePair<QueuedGame, int>> queueRanks);
    Task SetQueuedGameNotes(QueuedGame queuedGame, string? notes);

    Task<IReadOnlyList<LeagueAction>> GetLeagueActions(LeagueYear leagueYear);
    Task<IReadOnlyList<LeagueManagerAction>> GetLeagueManagerActions(LeagueYear leagueYear);
    Task<IReadOnlyList<LeagueAction>> GetLeagueActions(int year);
    Task ChangePublisherName(Publisher publisher, string publisherName);
    Task ChangePublisherIcon(Publisher publisher, string? publisherIcon);
    Task ChangePublisherSlogan(Publisher publisher, string? publisherSlogan);
    Task ChangeLeagueOptions(League league, string leagueName, bool publicLeague, bool testLeague, bool customRulesLeague);

    Task StartDraft(LeagueYear leagueYear, LeagueDraft draftToStart);
    Task CompleteDraft(LeagueYear leagueYear, LeagueDraft draftToComplete);
    Task ResetDraft(LeagueYear leagueYear, LeagueDraft draftToReset, LeagueManagerAction resetDraftAction);
    Task SetDraftPause(LeagueYear leagueYear, LeagueDraft draftToPause, bool pause);
    Task SetDraftOrder(IReadOnlyList<KeyValuePair<Publisher, int>> draftPositions, LeagueDraft pendingDraft, LeagueManagerAction draftSetAction);
    Task AddDraftPickSkip(LeagueDraft draft, Publisher publisher, bool counterPick, int pickNumber, bool isManualSkip, LeagueAction action);
    Task RemoveDraftPickSkip(LeagueDraft draft, Publisher publisher, bool counterPick, int pickNumber, LeagueAction action);

    Task DeleteEligibilityOverride(LeagueYear leagueYear, MasterGame masterGame, LeagueManagerAction action);
    Task SetEligibilityOverride(LeagueYear leagueYear, MasterGame masterGame, bool eligible, LeagueManagerAction action);
    Task SetTagOverride(LeagueYear leagueYear, MasterGame masterGame, IEnumerable<MasterGameTag> requestedTags, LeagueManagerAction action);

    Task<SystemWideValues> GetSystemWideValues();
    Task<SystemWideSettings> GetSystemWideSettings();
    Task<SiteCounts> GetSiteCounts();
    Task<IReadOnlyList<SiteAnnouncement>> GetSiteAnnouncements();
    Task<SiteAnnouncement?> GetSiteAnnouncement(Guid announcementID);
    Task CreateSiteAnnouncement(SiteAnnouncement announcement);
    Task EditSiteAnnouncement(SiteAnnouncement announcement);
    Task DeleteSiteAnnouncement(Guid announcementID);

    Task SetActionProcessingMode(bool modeOn);
    Task SetWorkerShouldPullNewJobs(bool shouldPull);
    Task SetEnableAutomatedActionProcessing(bool enable);

    Task EditPublisher(EditPublisherRequest editValues, LeagueAction leagueAction);
    Task DeleteLeague(League league);

    Task<IReadOnlyList<ActionProcessingSetMetadata>> GetActionProcessingSets();
    Task SaveProcessedActionResults(FinalizedActionProcessingResults actionProcessingResults);
    Task ManualMakePublisherGameSlotsConsistent(int year);
    Task UpdateSystemWideValues(SystemWideValues systemWideValues);
    Task UpdateSystemWideValuesForYear(int year, SystemWideValues values, int standardDataPoints, int pickupOnlyDataPoints, int counterPickDataPoints);
    Task<IReadOnlyList<int>> GetCachedSystemWideValueYears();
    Task<SystemWideValues> BuildSystemWideValuesFromYearCache();
    Task PostNewManagerMessage(LeagueYear leagueYear, ManagerMessage domainMessage);
    Task<IReadOnlyList<ManagerMessage>> GetManagerMessages(LeagueYear leagueYear);
    Task<Result> DeleteManagerMessage(LeagueYear leagueYear, Guid messageID);
    Task<Result> DismissManagerMessage(Guid messageId, Guid userId);
    Task FinishYear(SupportedYear supportedYear);
    Task OpenYearForPlay(SupportedYear supportedYear);
    Task EditPickupBid(PickupBid bid, PublisherGame? conditionalDropPublisherGame, uint bidAmount, bool allowIneligibleSlot);
    Task<FantasyCriticUser?> GetLeagueYearWinner(Guid leagueID, int year);
    Task CreateTrade(Trade trade);
    Task<IReadOnlyList<Trade>> GetTradesForLeague(LeagueYear leagueYear);
    Task<IReadOnlyList<Trade>> GetTradesForYear(int year);
    Task<Trade?> GetTrade(Guid tradeID);
    Task<Trade> EditTradeStatus(Trade trade, TradeStatus status, Instant? acceptedTimestamp, Instant? completedTimestamp);
    Task AddTradeVote(TradeVote tradeVote);
    Task DeleteTradeVote(Trade trade, FantasyCriticUser user);
    Task<Trade> ExecuteTrade(ExecutedTrade executedTrade);
    Task ExpireTrades(List<Trade> tradesToExpire, Instant expireTimestamp);
    Task<IReadOnlyList<SpecialAuction>> GetActiveSpecialAuctionsForAllYears();
    Task<IReadOnlyList<SpecialAuction>> GetActiveSpecialAuctionsForYear(int year);
    Task<IReadOnlyList<SpecialAuction>> GetSpecialAuctions(LeagueYear leagueYear);
    Task CreateSpecialAuction(SpecialAuction specialAuction, LeagueManagerAction action);
    Task CancelSpecialAuction(SpecialAuction specialAuction, LeagueManagerAction action);
    Task GrantSuperDrops(IEnumerable<Publisher> publishersToGrantSuperDrop, IEnumerable<LeagueAction> superDropActions);
    Task<IReadOnlyList<MinimalPublisher>> GetMinimalPublishersForUser(Guid userID, int year);
    Task<IReadOnlyList<SingleGameNews>> GetMyGameNews(FantasyCriticUser user);
    Task<bool> HasUnfinishedDraft(Guid leagueID, int year);
    Task SetUnderReview(LeagueYear leagueYear, bool underReview, LeagueManagerAction action);
}
