using System.Data;
using FantasyCritic.Lib;
using FantasyCritic.Lib.DependencyInjection;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.Conferences;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Interfaces;
using FantasyCritic.Lib.SharedSerialization.Database;
using FantasyCritic.MySQL.Entities;
using FantasyCritic.MySQL.Entities.Conferences;
using FantasyCritic.MySQL.Entities.Trades;

namespace FantasyCritic.MySQL;

//This class is part of an effort to optimize API calls that are called very frequently
//Before this class, all of this data was retrieved by separate functions, with separate, wasteful SQL calls.

public class MySQLCombinedDataRepo : ICombinedDataRepo
{
    private readonly string _connectionString;
    private readonly IReadOnlyFantasyCriticUserStore _userStore;

    public MySQLCombinedDataRepo(RepositoryConfiguration configuration, IReadOnlyFantasyCriticUserStore userStore)
    {
        _connectionString = configuration.ConnectionString;
        _userStore = userStore;
    }

    public async Task<BasicData> GetBasicData()
    {
        await using var connection = new MySqlConnection(_connectionString);
        await using var resultSets = await connection.QueryMultipleAsync("sp_getbasicdata", commandType: CommandType.StoredProcedure);

        var systemWideSettingsEntity = resultSets.ReadSingle<SystemWideSettingsEntity>();
        var tagEntities = resultSets.Read<MasterGameTagEntity>();
        var supportedYearEntities = resultSets.Read<SupportedYearEntity>();
        var activeRoyaleYearQuarterEntity = resultSets.ReadSingle<RoyaleYearQuarterEntity>();
        await resultSets.DisposeAsync();
        await connection.DisposeAsync();

        var systemWideSettings = systemWideSettingsEntity.ToDomain();
        var tags = tagEntities.Select(x => x.ToDomain()).ToList();
        var supportedYears = supportedYearEntities.Select(x => x.ToDomain()).ToList();
        var activeRoyaleYearQuarter = activeRoyaleYearQuarterEntity.ToDomain();

        return new BasicData(systemWideSettings, tags, supportedYears, activeRoyaleYearQuarter);
    }

    public async Task<HomePageData> GetHomePageData(FantasyCriticUser currentUser)
    {
        var queryObject = new
        {
            P_UserID = currentUser.Id,
        };

        await using var connection = new MySqlConnection(_connectionString);
        await using var resultSets = await connection.QueryMultipleAsync("sp_gethomepagedata", queryObject, commandType: CommandType.StoredProcedure);

        var leagueEntities = resultSets.Read<LeagueEntity>();
        var leagueYearEntities = resultSets.Read<LeagueYearKeyWithDetailsEntity>();
        var inviteEntities = resultSets.Read<CompleteLeagueInviteEntity>();
        var conferenceEntities = resultSets.Read<MyConferenceEntity>();
        var yearEntities = resultSets.Read<ConferenceIDYearEntity>();
        var topBidsAndDropsEntities = resultSets.Read<TopBidsAndDropsEntity>();
        var masterGameResults = resultSets.Read<MasterGameYearEntity>();
        var tagResults = resultSets.Read<MasterGameTagEntity>();
        var masterSubGameResults = resultSets.Read<MasterSubGameEntity>();
        var masterGameTagResults = resultSets.Read<MasterGameHasTagEntity>();
        var myGameNewsEntities = resultSets.Read<MyGameNewsEntity>();
        var publicLeagueEntities = resultSets.Read<PublicLeagueYearStatsEntity>();
        var activeRoyaleYearQuarterEntity = resultSets.ReadSingle<RoyaleYearQuarterEntity>();
        var activeUserRoyalePublisherID = resultSets.ReadSingleOrDefault<Guid>();
        await resultSets.DisposeAsync();
        await connection.DisposeAsync();

        //MyLeagues
        var leagueYearLookup = leagueYearEntities.ToLookup(x => x.LeagueID);
        var leaguesWithStatus = new List<LeagueWithMostRecentYearStatus>();
        foreach (var leagueEntity in leagueEntities)
        {
            var years = leagueYearLookup[leagueEntity.LeagueID].ToList();
            League league = leagueEntity.ToDomain(years.Select(x => new MinimalLeagueYearInfo(x.Year, x.SupportedYearIsFinished, x.AnyDraftStarted)));
            var activeYearLeagueYearName = years.FirstOrDefault(x => x.Year == league.ActiveYear)?.LeagueYearName;
            leaguesWithStatus.Add(new LeagueWithMostRecentYearStatus(league, leagueEntity.UserIsInLeague, leagueEntity.UserIsActiveInMostRecentYearForLeague,
                leagueEntity.LeagueIsActiveInActiveYear, leagueEntity.UserIsFollowingLeague, leagueEntity.MostRecentYearType, activeYearLeagueYearName, leagueEntity.LeagueRoyaleGroupID));
        }

        //MyInvites
        var myInvites = inviteEntities.Select(x => x.ToDomain()).ToList();

        //MyConferences
        var conferenceDictionary = new Dictionary<Guid, List<int>>();
        foreach (var yearEntity in yearEntities)
        {
            if (!conferenceDictionary.TryGetValue(yearEntity.ConferenceID, out var years))
            {
                years = [];
                conferenceDictionary[yearEntity.ConferenceID] = years;
            }
            years.Add(yearEntity.Year);
        }

        var myConferences = conferenceEntities
            .Select(conference => conference.ToDomain(conferenceDictionary.GetValueOrDefault(conference.ConferenceID, [])))
            .ToList();

        //Top Bids and Drops
        var possibleTags = tagResults.Select(x => x.ToDomain()).ToDictionary(x => x.Name);
        var masterGameTagLookup = masterGameTagResults.ToLookup(x => x.MasterGameID);

        var masterSubGames = masterSubGameResults.Select(x => x.ToDomain()).ToList();
        var masterGameYears = new Dictionary<MasterGameYearKey, MasterGameYear>();
        foreach (var entity in masterGameResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGameYear domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameYears.Add(domain.Key, domain);
        }

        TopBidsAndDropsData? topBidsAndDropsData = null;
        if (topBidsAndDropsEntities.Any())
        {
            var topBidsAndDrops = topBidsAndDropsEntities
                .Select(x => x.ToDomain(masterGameYears[new MasterGameYearKey(x.MasterGameID, x.Year)]))
                .ToList();
            topBidsAndDropsData = new TopBidsAndDropsData(topBidsAndDrops.First().ProcessDate, topBidsAndDrops);
        }

        //My Game News
        var myGameNews = MyGameNewsEntity.BuildMyGameNewsFromEntities(myGameNewsEntities, masterGameYears);

        //Public League Years
        var publicLeagueYears = publicLeagueEntities.Select(x => x.ToDomain()).ToList();

        //Active Royale Quarter
        var activeRoyaleQuarter = activeRoyaleYearQuarterEntity.ToDomain();

        return new HomePageData(leaguesWithStatus, myInvites, myConferences, topBidsAndDropsData, publicLeagueYears, myGameNews, activeRoyaleQuarter, activeUserRoyalePublisherID);
    }

    public async Task<LeagueYear?> GetLeagueYear(Guid leagueID, int year)
    {
        await using var connection = new MySqlConnection(_connectionString);
        return await GetLeagueYear(leagueID, year, connection, null);
    }

    public async Task<LeagueYear?> GetLeagueYear(Guid leagueID, int year, MySqlConnection connection, MySqlTransaction? transaction)
    {
        var param = new
        {
            P_LeagueID = leagueID,
            P_Year = year
        };


        await using var resultSets = await connection.QueryMultipleAsync("sp_getleagueyear", param, commandType: CommandType.StoredProcedure, transaction: transaction);

        var supportedYearEntity = resultSets.ReadSingle<SupportedYearEntity>();

        var leagueEntity = resultSets.ReadSingleOrDefault<LeagueEntity>();
        if (leagueEntity is null)
        {
            return null;
        }

        var years = resultSets.Read<LeagueYearKeyWithDetailsEntity>();
        var leagueYearEntity = resultSets.ReadSingleOrDefault<LeagueYearEntity>();
        if (leagueYearEntity is null)
        {
            return null;
        }

        var leagueDraftEntities = resultSets.Read<LeagueDraftEntity>().ToList();
        var leagueDraftPublisherEntities = resultSets.Read<LeagueDraftPublisherEntity>().ToList();
        var draftPickSkipEntities = resultSets.Read<DraftPickSkipEntity>().ToList();
        var leagueTagEntities = resultSets.Read<LeagueYearTagEntity>();
        var leagueSlotEntities = resultSets.Read<LeagueSlotEntity>();
        var leagueSlotEnforcesTagEntities = resultSets.Read<LeagueSlotEnforcesTagEntity>();
        var eligibilityOverrideEntities = resultSets.Read<EligibilityOverrideEntity>();
        var tagOverrideEntities = resultSets.Read<TagOverrideEntity>();
        var usersInLeagueEntities = resultSets.Read<FantasyCriticUserEntity>();
        var publisherEntities = resultSets.Read<PublisherEntity>();
        var publisherGameEntities = resultSets.Read<PublisherGameEntity>();
        var formerPublisherGameEntities = resultSets.Read<FormerPublisherGameEntity>();

        //MasterGame Results
        var masterGameResults = resultSets.Read<MasterGameEntity>();
        var tagResults = resultSets.Read<MasterGameTagEntity>();
        var masterSubGameResults = resultSets.Read<MasterSubGameEntity>();
        var masterGameTagResults = resultSets.Read<MasterGameHasTagEntity>();
        var masterGameYearResults = resultSets.Read<MasterGameYearEntity>();

        await resultSets.DisposeAsync();

        var possibleTags = tagResults.Select(x => x.ToDomain()).ToDictionary(x => x.Name);
        var masterGameTagLookup = masterGameTagResults.ToLookup(x => x.MasterGameID);

        var masterSubGames = masterSubGameResults.Select(x => x.ToDomain()).ToList();
        var masterGameDictionary = new Dictionary<Guid, MasterGame>();
        foreach (var entity in masterGameResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGame domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameDictionary.Add(domain.MasterGameID, domain);
        }

        var masterGameYearDictionary = new Dictionary<Guid, MasterGameYear>();
        foreach (var entity in masterGameYearResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGameYear domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameYearDictionary.Add(domain.MasterGame.MasterGameID, domain);
        }

        var supportedYear = supportedYearEntity.ToDomain();
        var userDictionary = usersInLeagueEntities.ToDictionary(x => x.UserID, y => y.ToDomain());

        var winningUser = leagueYearEntity.WinningUserID.HasValue ? userDictionary.GetValueOrDefault(leagueYearEntity.WinningUserID.Value) : null;
        var manager = userDictionary[leagueEntity.LeagueManager];
        leagueEntity.ManagerDisplayName = manager.UserName;
        leagueEntity.ManagerEmailAddress = manager.UserName;

        var league = leagueEntity.ToDomain(years.Select(x => new MinimalLeagueYearInfo(x.Year, x.SupportedYearIsFinished, x.AnyDraftStarted)));
        var leagueYearKey = new LeagueYearKey(leagueID, year);
        var domainLeagueTags = leagueTagEntities.Select(x => x.ToDomain(possibleTags[x.Tag])).ToList();

        var leagueSlotRequiresTagLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Required.Value).ToLookup(x => x.LeagueSlotID);
        var leagueSlotBansTagLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Banned.Value).ToLookup(x => x.LeagueSlotID);
        var leagueSlots = ConvertLeagueSlots(leagueSlotEntities, leagueSlotRequiresTagLookup, leagueSlotBansTagLookup, possibleTags);

        var domainEligibilityOverrides = DomainConversionUtilities.ConvertEligibilityOverrideEntities(eligibilityOverrideEntities, masterGameDictionary);
        var domainTagOverrides = DomainConversionUtilities.ConvertTagOverrideEntities(tagOverrideEntities, masterGameDictionary, possibleTags);

        var draftPublisherLookupByDraftID = leagueDraftPublisherEntities.ToLookup(x => x.DraftID);
        var draftNumberByDraftID = leagueDraftEntities.ToDictionary(x => x.DraftID, x => x.DraftNumber);
        var pickSkipLookup = draftPickSkipEntities.ToLookup(x => (x.DraftID, x.PublisherID));
        var draftInfosByPublisherID = leagueDraftPublisherEntities
            .ToLookup(x => x.PublisherID, x => new PublisherDraftInfo(x.DraftID, draftNumberByDraftID[x.DraftID], x.PublisherID, x.DraftPosition,
                pickSkipLookup[(x.DraftID, x.PublisherID)].Select(s => s.ToDomain()).ToList()));
        var leagueDrafts = leagueDraftEntities
            .Select(d => d.ToDomain(draftPublisherLookupByDraftID[d.DraftID]
                .Select(dp => new PublisherDraftInfo(dp.DraftID, d.DraftNumber, dp.PublisherID, dp.DraftPosition,
                    pickSkipLookup[(dp.DraftID, dp.PublisherID)].Select(s => s.ToDomain()).ToList()))))
            .ToList();

        var publishers = DomainConversionUtilities.ConvertPublisherEntities(userDictionary, publisherEntities, publisherGameEntities, formerPublisherGameEntities, masterGameYearDictionary, draftInfosByPublisherID);

        LeagueYear leagueYear = leagueYearEntity.ToDomain(league, supportedYear, domainEligibilityOverrides, domainTagOverrides, domainLeagueTags, leagueSlots,
            winningUser, publishers, leagueDrafts);
        return leagueYear;
    }

    public async Task<LeagueYearWithUserStatus?> GetLeagueYearWithUserStatus(Guid leagueID, int year)
    {
        var param = new
        {
            P_LeagueID = leagueID,
            P_Year = year
        };

        await using var connection = new MySqlConnection(_connectionString);
        await using var resultSets = await connection.QueryMultipleAsync("sp_getleagueyearwithuserstatus", param, commandType: CommandType.StoredProcedure);

        var supportedYearEntity = resultSets.ReadSingle<SupportedYearEntity>();

        var leagueEntity = resultSets.ReadSingleOrDefault<LeagueEntity>();
        if (leagueEntity is null)
        {
            return null;
        }

        var years = resultSets.Read<LeagueYearKeyWithDetailsEntity>();
        var leagueYearEntity = resultSets.ReadSingleOrDefault<LeagueYearEntity>();
        if (leagueYearEntity is null)
        {
            return null;
        }

        //League Year Results
        var leagueDraftEntities = resultSets.Read<LeagueDraftEntity>().ToList();
        var leagueDraftPublisherEntities = resultSets.Read<LeagueDraftPublisherEntity>().ToList();
        var draftPickSkipEntities = resultSets.Read<DraftPickSkipEntity>().ToList();
        var leagueTagEntities = resultSets.Read<LeagueYearTagEntity>();
        var leagueSlotEntities = resultSets.Read<LeagueSlotEntity>();
        var leagueSlotEnforcesTagEntities = resultSets.Read<LeagueSlotEnforcesTagEntity>();
        var eligibilityOverrideEntities = resultSets.Read<EligibilityOverrideEntity>();
        var tagOverrideEntities = resultSets.Read<TagOverrideEntity>();
        var usersInLeagueEntities = resultSets.Read<FantasyCriticUserEntity>();
        var publisherEntities = resultSets.Read<PublisherEntity>();
        var publisherGameEntities = resultSets.Read<PublisherGameEntity>();
        var formerPublisherGameEntities = resultSets.Read<FormerPublisherGameEntity>();

        //MasterGame Results
        var masterGameResults = resultSets.Read<MasterGameEntity>();
        var tagResults = resultSets.Read<MasterGameTagEntity>();
        var masterSubGameResults = resultSets.Read<MasterSubGameEntity>();
        var masterGameTagResults = resultSets.Read<MasterGameHasTagEntity>();
        var masterGameYearResults = resultSets.Read<MasterGameYearEntity>();

        //User Status
        var userEntities = resultSets.Read<FantasyCriticUserEntity>();
        var activeUserEntities = resultSets.Read<FantasyCriticUserEntity>();
        var inviteEntities = resultSets.Read<LeagueInviteEntity>();

        await resultSets.DisposeAsync();
        await connection.DisposeAsync();

        var possibleTags = tagResults.Select(x => x.ToDomain()).ToDictionary(x => x.Name);
        var masterGameTagLookup = masterGameTagResults.ToLookup(x => x.MasterGameID);

        var masterSubGames = masterSubGameResults.Select(x => x.ToDomain()).ToList();
        var masterGameDictionary = new Dictionary<Guid, MasterGame>();
        foreach (var entity in masterGameResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGame domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameDictionary.Add(domain.MasterGameID, domain);
        }

        var masterGameYearDictionary = new Dictionary<Guid, MasterGameYear>();
        foreach (var entity in masterGameYearResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGameYear domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameYearDictionary.Add(domain.MasterGame.MasterGameID, domain);
        }

        var supportedYear = supportedYearEntity.ToDomain();
        var userDictionary = usersInLeagueEntities.ToDictionary(x => x.UserID, y => y.ToDomain());

        var winningUser = leagueYearEntity.WinningUserID.HasValue ? userDictionary.GetValueOrDefault(leagueYearEntity.WinningUserID.Value) : null;
        var manager = userDictionary[leagueEntity.LeagueManager];
        leagueEntity.ManagerDisplayName = manager.UserName;
        leagueEntity.ManagerEmailAddress = manager.UserName;

        var league = leagueEntity.ToDomain(years.Select(x => new MinimalLeagueYearInfo(x.Year, x.SupportedYearIsFinished, x.AnyDraftStarted)));
        var leagueYearKey = new LeagueYearKey(leagueID, year);
        var domainLeagueTags = leagueTagEntities.Select(x => x.ToDomain(possibleTags[x.Tag])).ToList();

        var leagueSlotRequiresTagLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Required.Value).ToLookup(x => x.LeagueSlotID);
        var leagueSlotBansTagLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Banned.Value).ToLookup(x => x.LeagueSlotID);
        var leagueSlots = ConvertLeagueSlots(leagueSlotEntities, leagueSlotRequiresTagLookup, leagueSlotBansTagLookup, possibleTags);

        var domainEligibilityOverrides = DomainConversionUtilities.ConvertEligibilityOverrideEntities(eligibilityOverrideEntities, masterGameDictionary);
        var domainTagOverrides = DomainConversionUtilities.ConvertTagOverrideEntities(tagOverrideEntities, masterGameDictionary, possibleTags);
        var draftPublisherLookupByDraftID = leagueDraftPublisherEntities.ToLookup(x => x.DraftID);
        var draftNumberByDraftID = leagueDraftEntities.ToDictionary(x => x.DraftID, x => x.DraftNumber);
        var pickSkipLookup = draftPickSkipEntities.ToLookup(x => (x.DraftID, x.PublisherID));
        var draftInfosByPublisherID = leagueDraftPublisherEntities
            .ToLookup(x => x.PublisherID, x => new PublisherDraftInfo(x.DraftID, draftNumberByDraftID[x.DraftID], x.PublisherID, x.DraftPosition,
                pickSkipLookup[(x.DraftID, x.PublisherID)].Select(s => s.ToDomain()).ToList()));
        var leagueDrafts = leagueDraftEntities
            .Select(d => d.ToDomain(draftPublisherLookupByDraftID[d.DraftID]
                .Select(dp => new PublisherDraftInfo(dp.DraftID, d.DraftNumber, dp.PublisherID, dp.DraftPosition,
                    pickSkipLookup[(dp.DraftID, dp.PublisherID)].Select(s => s.ToDomain()).ToList()))))
            .ToList();

        var publishers = DomainConversionUtilities.ConvertPublisherEntities(userDictionary, publisherEntities, publisherGameEntities, formerPublisherGameEntities, masterGameYearDictionary, draftInfosByPublisherID);

        LeagueYear leagueYear = leagueYearEntity.ToDomain(league, supportedYear, domainEligibilityOverrides, domainTagOverrides, domainLeagueTags, leagueSlots,
            winningUser, publishers, leagueDrafts);

        var usersInLeague = userEntities.Select(x => x.ToDomain()).ToList();
        var activePlayersForLeagueYear = activeUserEntities.Select(x => x.ToDomain()).ToList();
        var leagueInvites = inviteEntities.Select(x => x.ToDomain()).ToList();

        var userStatus = new CombinedLeagueYearUserStatus(usersInLeague, leagueInvites, activePlayersForLeagueYear);

        return new LeagueYearWithUserStatus(leagueYear, userStatus);
    }

    public async Task<LeagueYearWithSupplementalDataFromRepo?> GetLeagueYearWithSupplementalData(Guid leagueID, int year, FantasyCriticUser? currentUser)
    {
        var param = new
        {
            P_LeagueID = leagueID,
            P_Year = year,
            P_UserID = currentUser?.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await using var resultSets = await connection.QueryMultipleAsync("sp_getleagueyearwithsupplementaldata", param, commandType: CommandType.StoredProcedure);

        var supportedYearEntity = resultSets.ReadSingleOrDefault<SupportedYearEntity>();
        if (supportedYearEntity is null)
        {
            return null;
        }

        var leagueEntity = resultSets.ReadSingleOrDefault<LeagueEntity>();
        if (leagueEntity is null)
        {
            return null;
        }

        var years = resultSets.Read<LeagueYearKeyWithDetailsEntity>();
        var leagueYearEntity = resultSets.ReadSingleOrDefault<LeagueYearEntity>();
        if (leagueYearEntity is null)
        {
            return null;
        }

        //League Year Results
        var leagueDraftEntities = resultSets.Read<LeagueDraftEntity>().ToList();
        var leagueDraftPublisherEntities3 = resultSets.Read<LeagueDraftPublisherEntity>().ToList();
        var draftPickSkipEntities3 = resultSets.Read<DraftPickSkipEntity>().ToList();
        var leagueTagEntities = resultSets.Read<LeagueYearTagEntity>();
        var leagueSlotEntities = resultSets.Read<LeagueSlotEntity>();
        var leagueSlotEnforcesTagEntities = resultSets.Read<LeagueSlotEnforcesTagEntity>();
        var eligibilityOverrideEntities = resultSets.Read<EligibilityOverrideEntity>();
        var tagOverrideEntities = resultSets.Read<TagOverrideEntity>();
        var usersInLeagueEntities = resultSets.Read<FantasyCriticUserEntity>();
        var publisherEntities = resultSets.Read<PublisherEntity>();
        var publisherGameEntities = resultSets.Read<PublisherGameEntity>();
        var formerPublisherGameEntities = resultSets.Read<FormerPublisherGameEntity>();

        //MasterGame Results
        var masterGameResults = resultSets.Read<MasterGameEntity>();
        var tagResults = resultSets.Read<MasterGameTagEntity>();
        var masterSubGameResults = resultSets.Read<MasterSubGameEntity>();
        var masterGameTagResults = resultSets.Read<MasterGameHasTagEntity>();
        var masterGameYearResults = resultSets.Read<MasterGameYearEntity>();

        //SupplementalData Results
        var positionPoints = resultSets.Read<AveragePositionPointsEntity>();
        var bidAmountPoints = resultSets.Read<AverageBidAmountPointsEntity>();
        var systemWideValuesEntity = resultSets.ReadSingle<SystemWideValuesEntity>();
        var messageEntities = resultSets.Read<ManagerMessageEntity>();
        var dismissalEntities = resultSets.Read<ManagerMessageDismissalEntity>();
        var previousYearWinningUserID = resultSets.ReadSingleOrDefault<Guid?>();
        var tradeEntities = resultSets.Read<TradeEntity>();
        var componentEntities = resultSets.Read<TradeComponentEntity>();
        var voteEntities = resultSets.Read<TradeVoteEntity>();
        var specialAuctionEntities = resultSets.Read<SpecialAuctionEntity>();
        var bidEntities = resultSets.Read<PickupBidEntity>();
        var userIsFollowingLeague = resultSets.ReadSingle<UserIsFollowingLeagueEntity>();
        var minimalPublisherEntities = resultSets.Read<MinimalPublisherEntity>();
        var dropEntities = resultSets.Read<DropRequestEntity>();
        var queuedEntities = resultSets.Read<QueuedGameEntity>();

        //User Status
        var userEntities = resultSets.Read<FantasyCriticUserEntity>();
        var activeUserEntities = resultSets.Read<FantasyCriticUserEntity>();
        var inviteEntities = resultSets.Read<LeagueInviteEntity>();

        await resultSets.DisposeAsync();
        await connection.DisposeAsync();

        var possibleTags = tagResults.Select(x => x.ToDomain()).ToDictionary(x => x.Name);
        var masterGameTagLookup = masterGameTagResults.ToLookup(x => x.MasterGameID);

        var masterSubGames = masterSubGameResults.Select(x => x.ToDomain()).ToList();
        var masterGameDictionary = new Dictionary<Guid, MasterGame>();
        foreach (var entity in masterGameResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGame domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameDictionary.Add(domain.MasterGameID, domain);
        }

        var masterGameYearDictionary = new Dictionary<Guid, MasterGameYear>();
        foreach (var entity in masterGameYearResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGameYear domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameYearDictionary.Add(domain.MasterGame.MasterGameID, domain);
        }

        var supportedYear = supportedYearEntity.ToDomain();
        var userDictionary = usersInLeagueEntities.ToDictionary(x => x.UserID, y => y.ToDomain());

        var winningUser = leagueYearEntity.WinningUserID.HasValue ? userDictionary.GetValueOrDefault(leagueYearEntity.WinningUserID.Value) : null;
        var manager = userDictionary[leagueEntity.LeagueManager];
        leagueEntity.ManagerDisplayName = manager.UserName;
        leagueEntity.ManagerEmailAddress = manager.UserName;

        var league = leagueEntity.ToDomain(years.Select(x => new MinimalLeagueYearInfo(x.Year, x.SupportedYearIsFinished, x.AnyDraftStarted)));
        var domainLeagueTags = leagueTagEntities.Select(x => x.ToDomain(possibleTags[x.Tag])).ToList();

        var leagueSlotRequiresTagLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Required.Value).ToLookup(x => x.LeagueSlotID);
        var leagueSlotBansTagLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Banned.Value).ToLookup(x => x.LeagueSlotID);
        var leagueSlots = ConvertLeagueSlots(leagueSlotEntities, leagueSlotRequiresTagLookup, leagueSlotBansTagLookup, possibleTags);

        var domainEligibilityOverrides = DomainConversionUtilities.ConvertEligibilityOverrideEntities(eligibilityOverrideEntities, masterGameDictionary);
        var domainTagOverrides = DomainConversionUtilities.ConvertTagOverrideEntities(tagOverrideEntities, masterGameDictionary, possibleTags);
        var draftPublisherLookupByDraftID = leagueDraftPublisherEntities3.ToLookup(x => x.DraftID);
        var draftNumberByDraftID = leagueDraftEntities.ToDictionary(x => x.DraftID, x => x.DraftNumber);
        var pickSkipLookup = draftPickSkipEntities3.ToLookup(x => (x.DraftID, x.PublisherID));
        var draftInfosByPublisherID = leagueDraftPublisherEntities3
            .ToLookup(x => x.PublisherID, x => new PublisherDraftInfo(x.DraftID, draftNumberByDraftID[x.DraftID], x.PublisherID, x.DraftPosition,
                pickSkipLookup[(x.DraftID, x.PublisherID)].Select(s => s.ToDomain()).ToList()));
        var leagueDrafts = leagueDraftEntities
            .Select(d => d.ToDomain(draftPublisherLookupByDraftID[d.DraftID]
                .Select(dp => new PublisherDraftInfo(dp.DraftID, d.DraftNumber, dp.PublisherID, dp.DraftPosition,
                    pickSkipLookup[(dp.DraftID, dp.PublisherID)].Select(s => s.ToDomain()).ToList()))))
            .ToList();

        var publishers = DomainConversionUtilities.ConvertPublisherEntities(userDictionary, publisherEntities, publisherGameEntities, formerPublisherGameEntities, masterGameYearDictionary, draftInfosByPublisherID);

        LeagueYear leagueYear = leagueYearEntity.ToDomain(league, supportedYear, domainEligibilityOverrides, domainTagOverrides, domainLeagueTags, leagueSlots,
            winningUser, publishers, leagueDrafts);

        var userPublisher = leagueYear.GetUserPublisher(currentUser);
        var positionPointsList = positionPoints.Select(x => x.ToDomain());
        var bidAmountsList = bidAmountPoints.Select(x => x.ToDomain());
        var systemWideValues = systemWideValuesEntity.ToDomain(positionPointsList, bidAmountsList);
        var managersMessages = DomainConversionUtilities.GetManagersMessages(dismissalEntities, messageEntities);
        var tradeVoteUserIds = voteEntities.Select(v => v.UserID).Distinct().ToList();
        var missingTradeVoteUserIds = tradeVoteUserIds.Where(id => !userDictionary.ContainsKey(id)).ToList();
        if (missingTradeVoteUserIds.Count > 0)
        {
            foreach (var user in await _userStore.GetUsers(missingTradeVoteUserIds))
            {
                userDictionary[user.Id] = user;
            }
        }

        var activeTrades = DomainConversionUtilities.GetActiveTrades(leagueYear, componentEntities, voteEntities, tradeEntities, masterGameYearDictionary, userDictionary);
        var activeSpecialAuctions = DomainConversionUtilities.GetActiveSpecialAuctions(specialAuctionEntities, masterGameYearDictionary);
        var activePickupBids = DomainConversionUtilities.GetActivePickupBids(leagueYear, bidEntities, masterGameDictionary, masterGameYearDictionary);
        var allPublishersForUser = minimalPublisherEntities.Select(p => p.ToDomain()).ToList();
        var privatePublisherData = DomainConversionUtilities.GetPrivatePublisherData(leagueYear, userPublisher, activePickupBids, dropEntities, masterGameDictionary, queuedEntities);

        var supplementalData = new LeagueYearSupplementalDataFromRepo(systemWideValues, managersMessages, previousYearWinningUserID, activeTrades, activeSpecialAuctions, activePickupBids,
            userIsFollowingLeague.UserIsFollowingLeague, allPublishersForUser, privatePublisherData, masterGameYearDictionary);

        var usersInLeague = userEntities.Select(x => x.ToDomain()).ToList();
        var activePlayersForLeagueYear = activeUserEntities.Select(x => x.ToDomain()).ToList();
        var leagueInvites = inviteEntities.Select(x => x.ToDomain()).ToList();

        var userStatus = new CombinedLeagueYearUserStatus(usersInLeague, leagueInvites, activePlayersForLeagueYear);

        return new LeagueYearWithSupplementalDataFromRepo(leagueYear, supplementalData, userStatus);
    }


    public async Task<ConferenceYearData?> GetConferenceYearData(Guid conferenceID, int year)
    {
        var param = new
        {
            P_ConferenceID = conferenceID,
            P_Year = year
        };

        //Querying
        await using var connection = new MySqlConnection(_connectionString);
        await using var resultSets = await connection.QueryMultipleAsync("sp_getconferenceyeardata", param, commandType: CommandType.StoredProcedure);

        ConferenceEntity? conferenceEntity = resultSets.ReadSingleOrDefault<ConferenceEntity?>();
        if (conferenceEntity is null)
        {
            return null;
        }

        IEnumerable<ConferenceYearKeyWithDetailsEntity> conferenceYears = resultSets.Read<ConferenceYearKeyWithDetailsEntity>();
        IEnumerable<LeagueWithManagerEntity> leagues = resultSets.Read<LeagueWithManagerEntity>().ToList();
        ConferenceYearEntity? conferenceYearEntity = resultSets.ReadSingleOrDefault<ConferenceYearEntity?>();
        if (conferenceYearEntity is null)
        {
            return null;
        }

        var supportedYearEntity = resultSets.ReadSingle<SupportedYearEntity>();
        var leagueUsers = resultSets.Read<ConferenceUserEntity>().ToList();
        var leagueActivePlayers = resultSets.Read<LeagueActivePlayerEntity>();
        var conferenceActivePlayers = resultSets.Read<ConferenceActivePlayerEntity>();

        IEnumerable<ManagerMessageEntity> messageEntities = resultSets.Read<ManagerMessageEntity>();
        IEnumerable<ManagerMessageDismissalEntity> dismissalEntities = resultSets.Read<ManagerMessageDismissalEntity>().ToList();

        var positionPoints = resultSets.Read<AveragePositionPointsEntity>();
        var bidAmountPoints = resultSets.Read<AverageBidAmountPointsEntity>();
        var systemWideValuesEntity = resultSets.ReadSingle<SystemWideValuesEntity>();
        var positionPointsList = positionPoints.Select(x => x.ToDomain());
        var bidAmountsList = bidAmountPoints.Select(x => x.ToDomain());
        var systemWideValues = systemWideValuesEntity.ToDomain(positionPointsList, bidAmountsList);

        var leagueEntities = resultSets.Read<LeagueEntity>();
        var allYearsForLeagues = resultSets.Read<LeagueYearKeyWithDetailsEntity>();
        var leagueYearEntities = resultSets.Read<LeagueYearEntity>();
        var allLeagueDraftEntities = resultSets.Read<LeagueDraftEntity>().ToList();
        var allLeagueDraftPublisherEntities = resultSets.Read<LeagueDraftPublisherEntity>().ToList();
        var allDraftPickSkipEntities = resultSets.Read<DraftPickSkipEntity>().ToList();
        var allLeagueTagEntities = resultSets.Read<LeagueYearTagEntity>();
        var allLeagueSlotEntities = resultSets.Read<LeagueSlotEntity>();
        var allLeagueSlotEnforcesTagEntities = resultSets.Read<LeagueSlotEnforcesTagEntity>();
        var allEligibilityOverrideEntities = resultSets.Read<EligibilityOverrideEntity>();
        var allTagOverrideEntities = resultSets.Read<TagOverrideEntity>();
        var usersInLeagueEntities = resultSets.Read<FantasyCriticUserEntity>();
        var allPublisherEntities = resultSets.Read<PublisherEntity>();
        var allPublisherGameEntities = resultSets.Read<PublisherGameEntity>();
        var allFormerPublisherGameEntities = resultSets.Read<FormerPublisherGameEntity>();

        //MasterGame Results
        var masterGameResults = resultSets.Read<MasterGameEntity>();
        var tagResults = resultSets.Read<MasterGameTagEntity>();
        var masterSubGameResults = resultSets.Read<MasterSubGameEntity>();
        var masterGameTagResults = resultSets.Read<MasterGameHasTagEntity>();
        var masterGameYearResults = resultSets.Read<MasterGameYearEntity>();

        await resultSets.DisposeAsync();
        await connection.DisposeAsync();

        //Domain Conversion
        var conferenceYearInfos = conferenceYears.Select(x => new MinimalConferenceYearInfo(x.Year, x.SupportedYearIsFinished, x.AtLeastOneDraftIsStarted));
        Conference conference = conferenceEntity.ToDomain(conferenceYearInfos, leagues.Select(x => x.LeagueID));
        var supportedYear = supportedYearEntity.ToDomain();
        ConferenceYear conferenceYear = conferenceYearEntity.ToDomain(conference, supportedYear);

        var distinctUsers = leagueUsers.Select(x => x.ToMinimal()).Distinct().ToList();
        var leagueManagerLookup = leagues.ToLookup(x => x.LeagueManager);
        var leagueUserLookup = leagueUsers.ToLookup(x => x.UserID);
        var leagueActivePlayerLookup = leagueActivePlayers.ToLookup(x => x.UserID);
        var conferenceActivePlayerLookup = conferenceActivePlayers.ToLookup(x => x.UserID);

        List<ConferencePlayer> conferencePlayers = [];
        foreach (var user in distinctUsers)
        {
            var leaguesManaged = leagueManagerLookup[user.UserID].Select(x => x.LeagueID).ToHashSet();
            var leaguesIn = leagueUserLookup[user.UserID].Where(x => x.LeagueID.HasValue).Select(x => x.LeagueID!.Value).ToHashSet();
            var leagueYearsActiveIn = leagueActivePlayerLookup[user.UserID].Select(x => new LeagueYearKey(x.LeagueID, x.Year)).ToHashSet();
            var conferenceYearsActiveIn = conferenceActivePlayerLookup[user.UserID].Select(x => x.Year).ToHashSet();
            var player = new ConferencePlayer(user, leaguesIn, leaguesManaged, conferenceYearsActiveIn, leagueYearsActiveIn);
            conferencePlayers.Add(player);
        }

        var dismissalLookup = dismissalEntities.ToLookup(x => x.MessageID);
        var domainMessages = messageEntities
            .Select(x => x.ToDomain(dismissalLookup[x.MessageID].Select(y => y.UserID)))
            .ToList();

        var possibleTags = tagResults.Select(x => x.ToDomain()).ToDictionary(x => x.Name);
        var masterGameTagLookup = masterGameTagResults.ToLookup(x => x.MasterGameID);

        var masterSubGames = masterSubGameResults.Select(x => x.ToDomain()).ToList();
        var masterGameDictionary = new Dictionary<Guid, MasterGame>();
        foreach (var entity in masterGameResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGame domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameDictionary.Add(domain.MasterGameID, domain);
        }

        var masterGameYearDictionary = new Dictionary<Guid, MasterGameYear>();
        foreach (var entity in masterGameYearResults)
        {
            var tags = masterGameTagLookup[entity.MasterGameID].Select(x => possibleTags[x.TagName]).ToList();
            var addedByUser = new VeryMinimalFantasyCriticUser(entity.AddedByUserID, entity.AddedByUserDisplayName);
            MasterGameYear domain = entity.ToDomain(masterSubGames.Where(sub => sub.MasterGameID == entity.MasterGameID), tags, addedByUser);
            masterGameYearDictionary.Add(domain.MasterGame.MasterGameID, domain);
        }

        var userDictionary = usersInLeagueEntities.ToDictionary(x => x.UserID, y => y.ToDomain());
        var leagueDictionary = leagueEntities.ToDictionary(x => x.LeagueID);
        var yearsLookup = allYearsForLeagues.ToLookup(x => x.LeagueID);
        var leagueTagLookup = allLeagueTagEntities.ToLookup(x => x.LeagueID);
        var leagueSlotLookup = allLeagueSlotEntities.ToLookup(x => x.LeagueID);
        var leagueSlotRequiresTagLookup = allLeagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Required.Value).ToLookup(x => x.LeagueSlotID);
        var leagueSlotBansTagLookup = allLeagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Banned.Value).ToLookup(x => x.LeagueSlotID);
        var eligibilityOverrideLookup = allEligibilityOverrideEntities.ToLookup(x => x.LeagueID);
        var tagOverrideLookup = allTagOverrideEntities.ToLookup(x => x.LeagueID);
        var publisherLookup = allPublisherEntities.ToLookup(x => x.LeagueID);
        var draftLookupByLeagueID = allLeagueDraftEntities.ToLookup(x => x.LeagueID);
        var draftPublisherLookupByDraftIDConf = allLeagueDraftPublisherEntities.ToLookup(x => x.DraftID);
        var draftNumberByDraftIDConf = allLeagueDraftEntities.ToDictionary(x => x.DraftID, x => x.DraftNumber);
        var pickSkipLookupConf = allDraftPickSkipEntities.ToLookup(x => (x.DraftID, x.PublisherID));
        var draftInfosByPublisherIDConf = allLeagueDraftPublisherEntities
            .ToLookup(x => x.PublisherID, x => new PublisherDraftInfo(x.DraftID, draftNumberByDraftIDConf[x.DraftID], x.PublisherID, x.DraftPosition,
                pickSkipLookupConf[(x.DraftID, x.PublisherID)].Select(s => s.ToDomain()).ToList()));

        var leagueYears = new List<LeagueYear>();
        foreach (var leagueYearEntity in leagueYearEntities)
        {
            var leagueEntity = leagueDictionary[leagueYearEntity.LeagueID];

            var winningUser = leagueYearEntity.WinningUserID.HasValue ? userDictionary.GetValueOrDefault(leagueYearEntity.WinningUserID.Value) : null;
            var manager = userDictionary[leagueEntity.LeagueManager];
            leagueEntity.ManagerDisplayName = manager.UserName;
            leagueEntity.ManagerEmailAddress = manager.UserName;

            var years = yearsLookup[leagueYearEntity.LeagueID];
            var leagueTagEntities = leagueTagLookup[leagueYearEntity.LeagueID];
            var leagueSlotEntities = leagueSlotLookup[leagueYearEntity.LeagueID];
            var eligibilityOverrideEntities = eligibilityOverrideLookup[leagueYearEntity.LeagueID];
            var tagOverrideEntities = tagOverrideLookup[leagueYearEntity.LeagueID];
            var publisherEntities = publisherLookup[leagueYearEntity.LeagueID];

            var leagueDraftsForLeague = draftLookupByLeagueID[leagueYearEntity.LeagueID]
                .Select(d => d.ToDomain(draftPublisherLookupByDraftIDConf[d.DraftID]
                    .Select(dp => new PublisherDraftInfo(dp.DraftID, d.DraftNumber, dp.PublisherID, dp.DraftPosition,
                        pickSkipLookupConf[(dp.DraftID, dp.PublisherID)].Select(s => s.ToDomain()).ToList()))))
                .ToList();

            var league = leagueEntity.ToDomain(years.Select(x => new MinimalLeagueYearInfo(x.Year, x.SupportedYearIsFinished, x.AnyDraftStarted)));
            var leagueYearKey = new LeagueYearKey(league.LeagueID, year);
            var domainLeagueTags = leagueTagEntities.Select(x => x.ToDomain(possibleTags[x.Tag])).ToList();
            var leagueSlots = ConvertLeagueSlots(leagueSlotEntities, leagueSlotRequiresTagLookup, leagueSlotBansTagLookup, possibleTags);
            var domainEligibilityOverrides = DomainConversionUtilities.ConvertEligibilityOverrideEntities(eligibilityOverrideEntities, masterGameDictionary);
            var domainTagOverrides = DomainConversionUtilities.ConvertTagOverrideEntities(tagOverrideEntities, masterGameDictionary, possibleTags);
            var publishers = DomainConversionUtilities.ConvertPublisherEntities(userDictionary, publisherEntities, allPublisherGameEntities, allFormerPublisherGameEntities, masterGameYearDictionary, draftInfosByPublisherIDConf);

            LeagueYear leagueYear = leagueYearEntity.ToDomain(league, supportedYear, domainEligibilityOverrides, domainTagOverrides, domainLeagueTags, leagueSlots,
                winningUser, publishers, leagueDraftsForLeague);
            leagueYears.Add(leagueYear);
        }

        return new ConferenceYearData(conferenceYear, conferencePlayers, leagueYears, systemWideValues, domainMessages);
    }

    private static IReadOnlyList<LeagueSlot> ConvertLeagueSlots(IEnumerable<LeagueSlotEntity> slotEntities,
        ILookup<Guid, LeagueSlotEnforcesTagEntity> requiredTagLookup, ILookup<Guid, LeagueSlotEnforcesTagEntity> bannedTagLookup,
        IReadOnlyDictionary<string, MasterGameTag> possibleTags)
    {
        return slotEntities.Select(x =>
        {
            var requiredTags = requiredTagLookup[x.LeagueSlotID].Select(y => possibleTags[y.Tag]);
            var bannedTags = bannedTagLookup[x.LeagueSlotID].Select(y => possibleTags[y.Tag]);
            return x.ToDomain(requiredTags, bannedTags);
        }).ToList();
    }

    private record UserIsFollowingLeagueEntity
    {
        public required bool UserIsFollowingLeague { get; init; }
    }

    private record LeagueWithManagerEntity
    {
        public required Guid LeagueID { get; init; }
        public required Guid LeagueManager { get; init; }
    }

    private record ConferenceUserEntity
    {
        public required Guid? LeagueID { get; init; }
        public required Guid UserID { get; init; }
        public required string DisplayName { get; init; }
        public required string EmailAddress { get; init; }

        public MinimalFantasyCriticUser ToMinimal()
        {
            return new MinimalFantasyCriticUser(UserID, DisplayName, EmailAddress);
        }
    }
}
