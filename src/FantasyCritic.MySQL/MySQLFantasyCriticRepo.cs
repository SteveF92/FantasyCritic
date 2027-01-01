using System.Data;
using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.DependencyInjection;
using FantasyCritic.Lib.Domain.Calculations;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.Trades;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Interfaces;
using FantasyCritic.Lib.SharedSerialization.Database;
using FantasyCritic.Lib.Utilities;
using FantasyCritic.MySQL.Entities;
using FantasyCritic.MySQL.Entities.Trades;
using Serilog;

namespace FantasyCritic.MySQL;

public class MySQLFantasyCriticRepo : IFantasyCriticRepo
{
    private static readonly ILogger _logger = Log.ForContext<MySQLFantasyCriticRepo>();

    private readonly string _connectionString;
    private readonly IClock _clock;
    private readonly IReadOnlyFantasyCriticUserStore _userStore;
    private readonly IMasterGameRepo _masterGameRepo;
    private readonly ICombinedDataRepo _combinedDataRepo;

    private IReadOnlyList<SupportedYear>? _supportedYearCache;

    public MySQLFantasyCriticRepo(RepositoryConfiguration configuration, IReadOnlyFantasyCriticUserStore userStore, IMasterGameRepo masterGameRepo, ICombinedDataRepo combinedDataRepo)
    {
        _connectionString = configuration.ConnectionString;
        _clock = configuration.Clock;
        _userStore = userStore;
        _masterGameRepo = masterGameRepo;
        _combinedDataRepo = combinedDataRepo;
    }

    public async Task<League?> GetLeague(Guid id)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var queryObject = new
        {
            P_LeagueID = id
        };

        var resultSets = await connection.QueryMultipleAsync("sp_getleague", queryObject, commandType: CommandType.StoredProcedure);
        var leagueEntity = await resultSets.ReadSingleOrDefaultAsync<LeagueEntity?>();
        if (leagueEntity is null)
        {
            return null;
        }

        var years = await resultSets.ReadAsync<LeagueYearKeyWithDetailsEntity>();
        League league = leagueEntity.ToDomain(years.Select(x => new MinimalLeagueYearInfo(x.Year, x.SupportedYearIsFinished, x.AnyDraftStarted)));
        return league;
    }

    public async Task<string?> GetLeagueYearDisplayName(LeagueYearKey key)
    {
        const string sql =
            """
            SELECT tbl_league.LeagueName, tbl_league_year.LeagueYearName
            FROM tbl_league_year
            JOIN tbl_league ON tbl_league.LeagueID = tbl_league_year.LeagueID
            WHERE tbl_league_year.LeagueID = @leagueID AND tbl_league_year.Year = @year AND tbl_league.IsDeleted = 0;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        var entity = await connection.QuerySingleOrDefaultAsync<LeagueYearNameEntity>(sql, new { leagueID = key.LeagueID, year = key.Year });
        return entity is null ? null : LeagueYear.GetDisplayName(entity.LeagueName, entity.LeagueYearName);
    }

    private async Task<IReadOnlyList<League>> GetAllLeagues(bool includeDeleted = false)
    {
        await using var connection = new MySqlConnection(_connectionString);
        string sql = "select * from vw_league where IsDeleted = 0;";
        if (includeDeleted)
        {
            sql = "select * from vw_league;";
        }

        var leagueEntities = await connection.QueryAsync<LeagueEntity>(sql);

        var supportedYears = await GetSupportedYears();
        var supportedYearDictionary = supportedYears.ToDictionary(x => x.Year);

        IEnumerable<LeagueYearEntity> yearEntities = await connection.QueryAsync<LeagueYearEntity>("select * from tbl_league_year");
        var startedDraftYears = await connection.QueryAsync<(Guid LeagueID, int Year)>(
            "SELECT DISTINCT LeagueID, Year FROM tbl_league_draft WHERE PlayStatus <> 'NotStartedDraft'");
        var anyDraftStartedByLeagueYear = startedDraftYears.Select(x => (x.LeagueID, x.Year)).ToHashSet();
        var leagueYearLookup = yearEntities.ToLookup(x => x.LeagueID);
        List<League> leagues = [];
        var allUsers = await _userStore.GetAllUsers();
        var userDictionary = allUsers.ToDictionary(x => x.Id);
        foreach (var leagueEntity in leagueEntities)
        {
            FantasyCriticUser manager = userDictionary[leagueEntity.LeagueManager];
            leagueEntity.ManagerDisplayName = manager.UserName;
            leagueEntity.ManagerEmailAddress = manager.UserName;

            var leagueYears = leagueYearLookup[leagueEntity.LeagueID];
            League league = leagueEntity.ToDomain(leagueYears.Select(x => new MinimalLeagueYearInfo(x.Year, supportedYearDictionary[x.Year].Finished,
                anyDraftStartedByLeagueYear.Contains((leagueEntity.LeagueID, x.Year)))));
            leagues.Add(league);
        }

        return leagues;
    }

    public async Task<LeagueYearKey?> GetLeagueYearKeyForPublisherID(Guid publisherID)
    {
        const string sql = "select LeagueID, Year from tbl_league_publisher where PublisherID = @publisherID";
        await using var connection = new MySqlConnection(_connectionString);
        var queryObject = new
        {
            publisherID
        };

        LeagueYearKeyEntity? entity = await connection.QuerySingleOrDefaultAsync<LeagueYearKeyEntity?>(sql, queryObject);
        if (entity is null)
        {
            return null;
        }

        return new LeagueYearKey(entity.LeagueID, entity.Year);
    }

    public async Task<IReadOnlyList<LeagueYear>> GetLeagueYears(int year, bool includeDeleted = false)
    {
        _logger.Information("Getting all league years for year {Year}", year);
        var allLeagueTags = await GetLeagueYearTagEntities(year);
        var allLeagueSlotEntities = await GetLeagueSlotEntities(year);
        var leagueSlotTagRequirementEntities = await GetLeagueSlotTagRequirements(year);
        var leagueTagsByLeague = allLeagueTags.ToLookup(x => x.LeagueID);
        var tagDictionary = await _masterGameRepo.GetMasterGameTagDictionary();
        var slotLookup = LeagueSlotEntity.ConvertLeagueSlotEntities(allLeagueSlotEntities, leagueSlotTagRequirementEntities, tagDictionary);
        var supportedYear = await GetSupportedYear(year);
        var allEligibilityOverrides = await GetAllEligibilityOverrides(year);
        var allTagOverrides = await GetAllTagOverrides(year);
        var leagues = await GetAllLeagues(includeDeleted);
        var leaguesDictionary = leagues.ToDictionary(x => x.LeagueID);
        var allPublishersForYear = await GetAllPublishersForYear(year, includeDeleted);
        var publisherLookup = allPublishersForYear.ToLookup(x => x.LeagueYearKey);

        await using var connection = new MySqlConnection(_connectionString);
        var queryObject = new
        {
            year
        };

        IEnumerable<LeagueYearEntity> yearEntities = await connection.QueryAsync<LeagueYearEntity>("SELECT * FROM tbl_league_year WHERE Year = @year", queryObject);
        var draftEntities = await connection.QueryAsync<LeagueDraftEntity>("SELECT * FROM tbl_league_draft WHERE Year = @year", queryObject);
        var draftPublisherEntities = await connection.QueryAsync<LeagueDraftPublisherEntity>(
            "SELECT dp.* FROM tbl_league_draftpublisher dp JOIN tbl_league_draft d ON dp.DraftID = d.DraftID WHERE d.Year = @year", queryObject);
        var draftPickSkipEntities = await connection.QueryAsync<DraftPickSkipEntity>(
            "SELECT ps.* FROM tbl_league_draftpickskip ps JOIN tbl_league_draft d ON ps.DraftID = d.DraftID WHERE d.Year = @year", queryObject);

        var draftsByLeagueID = draftEntities.ToLookup(x => x.LeagueID);
        var draftPublisherLookupByDraftID = draftPublisherEntities.ToLookup(x => x.DraftID);
        var pickSkipLookup = draftPickSkipEntities.ToLookup(x => (x.DraftID, x.PublisherID));


        List<LeagueYear> leagueYears = [];

        foreach (var entity in yearEntities)
        {
            if (!leaguesDictionary.TryGetValue(entity.LeagueID, out var league))
            {
                _logger.Debug($"Cannot find league (probably deleted) LeagueID: {entity.LeagueID}");
                continue;
            }

            if (!allEligibilityOverrides.TryGetValue(entity.LeagueID, out var eligibilityOverrides))
            {
                eligibilityOverrides = new List<EligibilityOverride>();
            }

            if (!allTagOverrides.TryGetValue(entity.LeagueID, out var tagOverrides))
            {
                tagOverrides = new List<TagOverride>();
            }

            var leagueYearKey = new LeagueYearKey(entity.LeagueID, entity.Year);
            var domainLeagueTags = leagueTagsByLeague[entity.LeagueID].Select(x => x.ToDomain(tagDictionary[x.Tag])).ToList();
            var leagueSlotsForLeagueYear = slotLookup[leagueYearKey];

            var leagueDrafts = draftsByLeagueID[entity.LeagueID]
                .Select(d => d.ToDomain(draftPublisherLookupByDraftID[d.DraftID]
                    .Select(dp => new PublisherDraftInfo(dp.DraftID, d.DraftNumber, dp.PublisherID, dp.DraftPosition,
                        pickSkipLookup[(dp.DraftID, dp.PublisherID)].Select(s => s.ToDomain()).ToList()))))
                .ToList();

            var winningUser = await _userStore.GetUserThatMightExist(entity.WinningUserID);
            var publishers = publisherLookup[leagueYearKey].ToList();

            LeagueYear leagueYear = entity.ToDomain(league, supportedYear, eligibilityOverrides, tagOverrides, domainLeagueTags, leagueSlotsForLeagueYear, winningUser, publishers, leagueDrafts);
            leagueYears.Add(leagueYear);
        }

        return leagueYears;
    }

    public async Task<IReadOnlyList<LeagueYear>> GetActiveLeagueYears(IEnumerable<Guid> leagueIDs)
    {
        var supportedYears = await GetSupportedYears();
        var activeYears = supportedYears.Where(x => !x.Finished).ToList();
        List<LeagueYear> requestedLeagueYears = [];

        var leagueIDSet = leagueIDs.ToHashSet();
        foreach (var activeYear in activeYears)
        {
            var allLeagueYears = await GetLeagueYears(activeYear.Year);
            var requestedLeagueYearsForYear = allLeagueYears.Where(x => leagueIDSet.Contains(x.League.LeagueID));
            requestedLeagueYears.AddRange(requestedLeagueYearsForYear);
        }

        return requestedLeagueYears;
    }

    public async Task<IReadOnlyList<PublicLeagueYearStats>> GetPublicLeagueYears(int year, int? count)
    {
        string sql = """
                     SELECT vw_league.LeagueID, vw_league.LeagueName, vw_league.NumberOfFollowers,
                            EXISTS (SELECT 1 FROM tbl_league_draft ld
                                    WHERE ld.LeagueID = tbl_league_year.LeagueID
                                      AND ld.Year = tbl_league_year.Year
                                      AND ld.PlayStatus <> 'NotStartedDraft') AS AnyDraftStarted
                     FROM vw_league
                     JOIN tbl_league_year ON vw_league.LeagueID = tbl_league_year.LeagueID
                     WHERE vw_league.PublicLeague = 1
                     AND tbl_league_year.`Year` = @year
                     ORDER BY NumberOfFollowers DESC
                     """;
        if (count.HasValue)
        {
            sql += " LIMIT @count";
        }

        var queryObject = new
        {
            year,
            count
        };

        await using var connection = new MySqlConnection(_connectionString);
        var stats = await connection.QueryAsync<PublicLeagueYearStatsEntity>(sql, queryObject);
        return stats.Select(x => x.ToDomain()).ToList();
    }

    private async Task<IReadOnlyList<LeagueYear>> GetLeagueYearsForPublishers(IReadOnlySet<Guid> publisherIDs, bool includeDeleted, IDictionary<int, IReadOnlyList<LeagueYear>>? leagueYearCache = null)
    {
        const string sql = "select distinct Year from tbl_league_publisher where PublisherID in @publisherIDs";
        var queryObject = new
        {
            publisherIDs
        };

        await using var connection = new MySqlConnection(_connectionString);
        var yearsForPublishers = await connection.QueryAsync<int>(sql, queryObject);

        List<LeagueYear> requestedLeagueYears = [];
        foreach (var year in yearsForPublishers)
        {
            IReadOnlyList<LeagueYear>? allLeagueYears = null;
            if (leagueYearCache is not null)
            {
                leagueYearCache.TryGetValue(year, out allLeagueYears);
            }

            if (allLeagueYears is null)
            {
                allLeagueYears = await GetLeagueYears(year, includeDeleted);
                if (leagueYearCache is not null)
                {
                    leagueYearCache[year] = allLeagueYears;
                }
            }

            var leagueYearsWithOneOfThesePublishers = allLeagueYears.Where(x => x.Publishers.Select(y => y.PublisherID).Intersect(publisherIDs).Any());
            requestedLeagueYears.AddRange(leagueYearsWithOneOfThesePublishers);
        }

        return requestedLeagueYears;
    }

    public async Task UpdatePublisherGameCalculatedStats(IReadOnlyDictionary<Guid, PublisherGameCalculatedStats> calculatedStats)
    {
        if (calculatedStats.Count == 0)
        {
            return;
        }

        const string tempTableName = "tmp_publisher_game_calculated_stats";
        const string createTempTableSql =
            $"CREATE TEMPORARY TABLE {tempTableName} (" +
            "PublisherGameID CHAR(36) NOT NULL, " +
            "FantasyPoints DECIMAL(12,4) NULL, " +
            "PRIMARY KEY (PublisherGameID)" +
            ");";
        const string bulkUpdateSql =
            $"UPDATE tbl_league_publishergame pg " +
            $"INNER JOIN {tempTableName} t ON pg.PublisherGameID = t.PublisherGameID " +
            "SET pg.FantasyPoints = t.FantasyPoints;";

        List<PublisherGameUpdateEntity> updateEntities = calculatedStats.Select(x => new PublisherGameUpdateEntity(x)).ToList();
        var longTimeoutConnectionString = ConnectionStringUtilities.GetLongTimeoutConnectionString(_connectionString, Duration.FromSeconds(60));
        await using var connection = new MySqlConnection(longTimeoutConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(createTempTableSql, transaction: transaction);
        _logger.Information("Bulk inserting {Count} publisher game calculated stats into temp table", updateEntities.Count);
        await connection.BulkInsertAsync(updateEntities, tempTableName, 500, transaction);
        _logger.Information("Applying publisher game calculated stats bulk update");
        await connection.ExecuteAsync(bulkUpdateSql, transaction: transaction);

        await transaction.CommitAsync();
    }

    public async Task UpdateLeagueWinners(IReadOnlyDictionary<LeagueYearKey, FantasyCriticUser> winningUsers, bool recalculate)
    {
        if (winningUsers.Count == 0)
        {
            return;
        }

        const string tempTableName = "tmp_league_year_winners";
        const string createTempTableSql =
            $"CREATE TEMPORARY TABLE {tempTableName} (" +
            "LeagueID CHAR(36) NOT NULL, " +
            "Year YEAR NOT NULL, " +
            "WinningUserID CHAR(36) NOT NULL, " +
            "PRIMARY KEY (LeagueID, Year)" +
            ");";
        string bulkUpdateSql =
            $"UPDATE tbl_league_year ly " +
            $"INNER JOIN {tempTableName} t ON ly.LeagueID = t.LeagueID AND ly.Year = t.Year " +
            "SET ly.WinningUserID = t.WinningUserID";
        if (!recalculate)
        {
            bulkUpdateSql += " WHERE ly.WinningUserID IS NULL";
        }
        bulkUpdateSql += ";";

        List<LeagueYearWinnerUpdateEntity> updateEntities = winningUsers.Select(x => new LeagueYearWinnerUpdateEntity(x)).ToList();
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(createTempTableSql, transaction: transaction);
        _logger.Information("Bulk inserting {Count} league year winners into temp table", updateEntities.Count);
        await connection.BulkInsertAsync(updateEntities, tempTableName, 500, transaction);
        _logger.Information("Applying league year winners bulk update");
        await connection.ExecuteAsync(bulkUpdateSql, transaction: transaction);

        await transaction.CommitAsync();
    }

    public async Task FullyRemovePublisherGame(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame)
    {
        const string sql = "delete from tbl_league_publishergame where PublisherGameID = @publisherGameID;";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var removed = await connection.ExecuteAsync(sql, new { publisherGameID = publisherGame.PublisherGameID }, transaction);
        if (removed != 1)
        {
            await transaction.RollbackAsync();
        }

        await MakePublisherGameSlotsConsistent(leagueYear, publisher, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task ManagerRemovePublisherGame(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame, FormerPublisherGame formerPublisherGame, LeagueAction leagueAction)
    {
        const string sql = "delete from tbl_league_publishergame where PublisherGameID = @publisherGameID;";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var removed = await connection.ExecuteAsync(sql, new { publisherGameID = publisherGame.PublisherGameID }, transaction);
        if (removed != 1)
        {
            await transaction.RollbackAsync();
            throw new Exception($"Removing game failed: {publisher.PublisherID} | {publisherGame.GameName}");
        }

        await MakePublisherGameSlotsConsistent(leagueYear, publisher, connection, transaction);
        await AddFormerPublisherGames(new List<FormerPublisherGame>() { formerPublisherGame }, connection, transaction);
        await AddLeagueAction(leagueAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task SuperDropGame(LeagueYear leagueYear, Publisher publisher, PublisherGame publisherGame, FormerPublisherGame formerPublisherGame, LeagueAction leagueAction)
    {
        const string sql = "delete from tbl_league_publishergame where PublisherGameID = @publisherGameID;";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var removed = await connection.ExecuteAsync(sql, new { publisherGameID = publisherGame.PublisherGameID }, transaction);
        if (removed != 1)
        {
            await transaction.RollbackAsync();
            throw new Exception($"Removing game failed: {publisher.PublisherID} | {publisherGame.GameName}");
        }

        await MakePublisherGameSlotsConsistent(leagueYear, publisher, connection, transaction);
        await AddFormerPublisherGames(new List<FormerPublisherGame>() { formerPublisherGame }, connection, transaction);
        await AddLeagueAction(leagueAction, connection, transaction);
        await DecrementSuperDropsAvailable(publisher, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task ManuallyScoreGame(PublisherGame publisherGame, decimal? manualCriticScore, decimal? manualBonusFantasyPoints, IReadOnlyList<LeagueAction> actions)
    {
        const string sql = "update tbl_league_publishergame SET ManualCriticScore = @manualCriticScore, ManualBonusFantasyPoints = @manualBonusFantasyPoints where PublisherGameID = @publisherGameID;";
        var updateObject = new { publisherGameID = publisherGame.PublisherGameID, manualCriticScore, manualBonusFantasyPoints };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        var transaction = await connection.BeginTransactionAsync();

        await AddLeagueActions(actions, connection, transaction);
        await connection.ExecuteAsync(sql, updateObject, transaction);
        await transaction.CommitAsync();
    }

    public async Task BulkManuallyScoreGames(IReadOnlyDictionary<Guid, decimal?> manualCriticScoresByPublisherGameID, LeagueManagerAction action)
    {
        const string sql = "update tbl_league_publishergame SET ManualCriticScore = @manualCriticScore where PublisherGameID = @publisherGameID;";
        var updateObjects = manualCriticScoresByPublisherGameID.Select(x => new { publisherGameID = x.Key, manualCriticScore = x.Value }).ToList();

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(sql, updateObjects, transaction);
        await AddLeagueManagerAction(action, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task ManuallySetWillNotRelease(PublisherGame publisherGame, bool willNotRelease, LeagueManagerAction action)
    {
        const string sql = "update tbl_league_publishergame SET ManualWillNotRelease = @willNotRelease where PublisherGameID = @publisherGameID;";
        var updateObject = new { publisherGameID = publisherGame.PublisherGameID, willNotRelease };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(sql, updateObject, transaction);
        await AddLeagueManagerAction(action, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task CreatePickupBid(PickupBid currentBid)
    {
        var entity = new PickupBidEntity(currentBid);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "insert into tbl_league_pickupbid(BidID,PublisherID,MasterGameID,ConditionalDropMasterGameID,CounterPick,Timestamp,Priority,BidAmount,AllowIneligibleSlot,Successful) VALUES " +
            "(@BidID,@PublisherID,@MasterGameID,@ConditionalDropMasterGameID,@CounterPick,@Timestamp,@Priority,@BidAmount,@AllowIneligibleSlot,@Successful);",
            entity);
    }

    public async Task EditPickupBid(PickupBid bid, PublisherGame? conditionalDropPublisherGame, uint bidAmount, bool allowIneligibleSlot)
    {
        string sql =
            """
            UPDATE tbl_league_pickupbid SET
            ConditionalDropMasterGameID = @ConditionalDropMasterGameID,
            BidAmount = @BidAmount,
            AllowIneligibleSlot = @AllowIneligibleSlot
            WHERE BidID = @BidID;
            """;

        var entity = new PickupBidEntity(bid, conditionalDropPublisherGame, bidAmount, allowIneligibleSlot);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task<FantasyCriticUser?> GetLeagueYearWinner(Guid leagueID, int year)
    {
        const string sql = "select * from tbl_league_year where LeagueID = @leagueID and Year = @year";
        await using var connection = new MySqlConnection(_connectionString);
        var queryObject = new
        {
            leagueID,
            year
        };

        LeagueYearEntity? yearEntity = await connection.QuerySingleOrDefaultAsync<LeagueYearEntity?>(sql, queryObject);
        if (yearEntity == null)
        {
            return null;
        }

        var winningUser = await _userStore.GetUserThatMightExist(yearEntity.WinningUserID);
        return winningUser;
    }

    public async Task RemovePickupBid(PickupBid pickupBid)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync("delete from tbl_league_pickupbid where BidID = @BidID",
            new { pickupBid.BidID }, transaction);
        await connection.ExecuteAsync(
            "update tbl_league_pickupbid SET Priority = Priority - 1 where PublisherID = @publisherID and Successful is NULL and Priority > @oldPriority",
            new { publisherID = pickupBid.Publisher.PublisherID, oldPriority = pickupBid.Priority }, transaction);
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<PickupBid>> GetActivePickupBids(LeagueYear leagueYear, Publisher publisher)
    {
        var publisherGameDictionary = publisher.PublisherGames
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        var formerPublisherGameDictionary = publisher.FormerPublisherGames
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        const string sql = "select * from vw_league_pickupbid where PublisherID = @publisherID and Successful is NULL";
        var queryObject = new
        {
            publisherID = publisher.PublisherID
        };
        await using var connection = new MySqlConnection(_connectionString);
        var bidEntities = await connection.QueryAsync<PickupBidEntity>(sql, queryObject);
        List<PickupBid> domainBids = [];
        foreach (var bidEntity in bidEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(bidEntity.MasterGameID);
            IPublisherGame? conditionalDropPublisherGame = await GetConditionalDropPublisherGame(bidEntity, leagueYear.Year, publisherGameDictionary, formerPublisherGameDictionary);
            PickupBid domain = bidEntity.ToDomain(publisher, masterGame, conditionalDropPublisherGame, leagueYear);
            domainBids.Add(domain);
        }

        return domainBids;
    }

    public async Task<IReadOnlyList<PickupBid>> GetActivePickupBids(LeagueYear leagueYear)
    {
        var publisherDictionary = leagueYear.Publishers.ToDictionary(x => x.PublisherID);

        var publisherGameDictionary = leagueYear.Publishers
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        var formerPublisherGameDictionary = leagueYear.Publishers
            .SelectMany(x => x.FormerPublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        const string sql = "select * from vw_league_pickupbid where LeagueID = @leagueID and Year = @year and Successful is NULL";
        var queryObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year,
        };
        await using var connection = new MySqlConnection(_connectionString);
        var bidEntities = await connection.QueryAsync<PickupBidEntity>(sql, queryObject);
        List<PickupBid> domainBids = [];
        foreach (var bidEntity in bidEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(bidEntity.MasterGameID);
            IPublisherGame? conditionalDropPublisherGame = await GetConditionalDropPublisherGame(bidEntity, leagueYear.Year, publisherGameDictionary, formerPublisherGameDictionary);
            var publisher = publisherDictionary[bidEntity.PublisherID];
            PickupBid domain = bidEntity.ToDomain(publisher, masterGame, conditionalDropPublisherGame, leagueYear);
            domainBids.Add(domain);
        }

        return domainBids;
    }

    public async Task<IReadOnlyDictionary<LeagueYear, IReadOnlyList<PickupBid>>> GetActivePickupBids(int year, IReadOnlyList<LeagueYear> leagueYears)
    {
        var leagueYearDictionary = leagueYears.ToDictionary(x => x.Key);
        var allPublishersForYear = leagueYears.SelectMany(x => x.Publishers).ToList();
        var publisherDictionary = allPublishersForYear.ToDictionary(x => x.PublisherID);

        var publisherGameDictionary = allPublishersForYear
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        var formerPublisherGameDictionary = allPublishersForYear
            .SelectMany(x => x.FormerPublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        const string sql = "select * from vw_league_pickupbid where Year = @year AND Successful is NULL";
        var queryObject = new
        {
            year
        };
        await using var connection = new MySqlConnection(_connectionString);
        var bidEntities = await connection.QueryAsync<PickupBidEntity>(sql, queryObject);
        List<PickupBid> domainBids = [];
        foreach (var bidEntity in bidEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(bidEntity.MasterGameID);
            var publisher = publisherDictionary[bidEntity.PublisherID];
            var leagueYear = leagueYearDictionary[publisher.LeagueYearKey];
            IPublisherGame? conditionalDropPublisherGame = await GetConditionalDropPublisherGame(bidEntity, leagueYear.Year, publisherGameDictionary, formerPublisherGameDictionary);
            PickupBid domain = bidEntity.ToDomain(publisher, masterGame, conditionalDropPublisherGame, leagueYear);
            domainBids.Add(domain);
        }

        var lookup = domainBids.ToLookup(x => x.LeagueYear);
        Dictionary<LeagueYear, List<PickupBid>> finalDictionary = [];
        foreach (var leagueYear in leagueYears)
        {
            finalDictionary[leagueYear] = lookup[leagueYear].ToList();
        }

        return finalDictionary.SealDictionary();
    }

    public async Task<IReadOnlyList<PickupBid>> GetProcessedPickupBids(int year, IReadOnlyList<LeagueYear> allLeagueYears)
    {
        var processedBids = await GetPickupBids(year, allLeagueYears, true);
        var list = processedBids.SelectMany(x => x.Value).ToList();
        return list;
    }

    public async Task<IReadOnlyList<PickupBid>> GetProcessedPickupBids(LeagueYear leagueYear)
    {
        var publisherGameDictionary = leagueYear.Publishers
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        var formerPublisherGameDictionary = leagueYear.Publishers
            .SelectMany(x => x.FormerPublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        const string sql = "select * from vw_league_pickupbid where LeagueID = @leagueID and Year = @year and Successful IS NOT NULL";
        var queryObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year
        };

        var publisherDictionary = leagueYear.Publishers.ToDictionary(x => x.PublisherID);

        await using var connection = new MySqlConnection(_connectionString);
        var bidEntities = await connection.QueryAsync<PickupBidEntity>(sql, queryObject);
        List<PickupBid> domainBids = [];
        foreach (var bidEntity in bidEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(bidEntity.MasterGameID);
            IPublisherGame? conditionalDropPublisherGame = await GetConditionalDropPublisherGame(bidEntity, leagueYear.Year, publisherGameDictionary, formerPublisherGameDictionary);
            PickupBid domain = bidEntity.ToDomain(publisherDictionary[bidEntity.PublisherID], masterGame, conditionalDropPublisherGame, leagueYear);
            domainBids.Add(domain);
        }

        return domainBids;
    }

    private async Task<IReadOnlyDictionary<LeagueYear, IReadOnlyList<PickupBid>>> GetPickupBids(int year, IReadOnlyList<LeagueYear> allLeagueYears, bool processed)
    {
        var leagueYearDictionary = allLeagueYears.ToDictionary(x => x.Key);
        var allPublishersForYear = allLeagueYears.SelectMany(x => x.Publishers).ToList();
        var publisherDictionary = allPublishersForYear.ToDictionary(x => x.PublisherID, y => y);

        string sql = "select * from vw_league_pickupbid where Year = @year and Successful is NULL and IsDeleted = 0";
        if (processed)
        {
            sql = "select * from vw_league_pickupbid where Year = @year and Successful is NOT NULL and IsDeleted = 0";
        }

        var publisherGameDictionary = allPublishersForYear
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        var formerPublisherGameDictionary = allPublishersForYear
            .SelectMany(x => x.FormerPublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        await using var connection = new MySqlConnection(_connectionString);
        var bidEntities = await connection.QueryAsync<PickupBidEntity>(sql, new { year });

        Dictionary<LeagueYear, List<PickupBid>> pickupBidsByLeagueYear = allLeagueYears.ToDictionary(x => x, _ => new List<PickupBid>());

        foreach (var bidEntity in bidEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(bidEntity.MasterGameID);
            var publisher = publisherDictionary[bidEntity.PublisherID];
            var leagueYear = leagueYearDictionary[publisher.LeagueYearKey];
            IPublisherGame? conditionalDropPublisherGame = await GetConditionalDropPublisherGame(bidEntity, leagueYear.Year, publisherGameDictionary, formerPublisherGameDictionary);
            PickupBid domainPickup = bidEntity.ToDomain(publisher, masterGame, conditionalDropPublisherGame, leagueYear);
            pickupBidsByLeagueYear[leagueYear].Add(domainPickup);
        }

        IReadOnlyDictionary<LeagueYear, IReadOnlyList<PickupBid>> finalDictionary = pickupBidsByLeagueYear.SealDictionary();
        return finalDictionary;
    }

    public async Task<IReadOnlyList<DropRequest>> GetProcessedDropRequests(LeagueYear leagueYear)
    {
        const string sql = "select * from vw_league_droprequest where LeagueID = @leagueID and Year = @year and Successful IS NOT NULL";
        var queryObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year
        };

        var publisherDictionary = leagueYear.Publishers.ToDictionary(x => x.PublisherID);

        await using var connection = new MySqlConnection(_connectionString);
        var dropEntities = await connection.QueryAsync<DropRequestEntity>(sql, queryObject);
        List<DropRequest> domainDrops = [];
        foreach (var dropEntity in dropEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(dropEntity.MasterGameID);
            DropRequest domain = dropEntity.ToDomain(publisherDictionary[dropEntity.PublisherID], masterGame, leagueYear);
            domainDrops.Add(domain);
        }

        return domainDrops;
    }

    public async Task<IReadOnlyList<DropRequest>> GetProcessedDropRequests(int year, IReadOnlyList<LeagueYear> allLeagueYears)
    {
        const string sql = "select * from vw_league_droprequest where Year = @year and Successful IS NOT NULL and IsDeleted = 0";
        var queryObject = new
        {
            year
        };

        var leagueYearDictionary = allLeagueYears.ToDictionary(x => x.Key);
        var publisherDictionary = allLeagueYears.SelectMany(x => x.Publishers).ToDictionary(x => x.PublisherID);

        await using var connection = new MySqlConnection(_connectionString);
        var dropEntities = await connection.QueryAsync<DropRequestEntity>(sql, queryObject);
        List<DropRequest> domainDrops = [];
        foreach (var dropEntity in dropEntities)
        {
            var publisher = publisherDictionary[dropEntity.PublisherID];
            var leagueYear = leagueYearDictionary[publisher.LeagueYearKey];
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(dropEntity.MasterGameID);
            DropRequest domain = dropEntity.ToDomain(publisher, masterGame, leagueYear);
            domainDrops.Add(domain);
        }

        return domainDrops;
    }

    public async Task<DropRequest?> GetDropRequest(Guid dropRequestID)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var dropRequestEntity = await connection.QuerySingleOrDefaultAsync<DropRequestEntity>("select * from tbl_league_droprequest where DropRequestID = @dropRequestID", new { dropRequestID });
        if (dropRequestEntity == null)
        {
            return null;
        }

        var publisher = await GetPublisherOrThrow(dropRequestEntity.PublisherID);
        var masterGame = await _masterGameRepo.GetMasterGameOrThrow(dropRequestEntity.MasterGameID);
        var leagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(publisher.LeagueYearKey.LeagueID, publisher.LeagueYearKey.Year);

        DropRequest domain = dropRequestEntity.ToDomain(publisher, masterGame, leagueYear);
        return domain;
    }

    public async Task<BidsAndDropsSet> GetPickupBidsAndDropsForProcessingSets(IEnumerable<ActionProcessingSetMetadata> processingSetsToInclude, IDictionary<int, IReadOnlyList<LeagueYear>>? leagueYearCache = null)
    {
        var processSetIDs = processingSetsToInclude.Select(x => x.ProcessSetID).ToList();

        const string bidSQL = "select * from vw_league_pickupbid where ProcessSetID in @processSetIDs";
        const string dropRequestSQL = "select * from vw_league_droprequest where ProcessSetID in @processSetIDs";
        var queryObject = new
        {
            processSetIDs
        };

        await using var connection = new MySqlConnection(_connectionString);
        var bidEntities = (await connection.QueryAsync<PickupBidEntity>(bidSQL, queryObject)).ToList();
        var dropEntities = (await connection.QueryAsync<DropRequestEntity>(dropRequestSQL, queryObject)).ToList();

        var allBidPublisherIDs = bidEntities.Select(x => x.PublisherID).Distinct().ToHashSet();
        var allDropRequestPublisherIDs = dropEntities.Select(x => x.PublisherID).Distinct().ToHashSet();
        var allPublisherIDs = allBidPublisherIDs.Concat(allDropRequestPublisherIDs).ToHashSet();

        _userStore.ClearUserCache();
        var allLeagueYearsForPublishers = await GetLeagueYearsForPublishers(allPublisherIDs, true, leagueYearCache);

        var leagueYearDictionary = allLeagueYearsForPublishers.ToDictionary(x => x.Key);
        var publisherDictionary = allLeagueYearsForPublishers.SelectMany(x => x.Publishers).ToDictionary(x => x.PublisherID);
        var allPublishersWithBids = allLeagueYearsForPublishers.SelectMany(x => x.Publishers).Where(x => allBidPublisherIDs.Contains(x.PublisherID)).ToList();

        var publisherGameDictionary = allPublishersWithBids
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        var formerPublisherGameDictionary = allPublishersWithBids
            .SelectMany(x => x.FormerPublisherGames)
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        List<PickupBid> domainBids = [];
        foreach (var bidEntity in bidEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(bidEntity.MasterGameID);
            var publisher = publisherDictionary[bidEntity.PublisherID];
            var leagueYear = leagueYearDictionary[publisher.LeagueYearKey];
            IPublisherGame? conditionalDropPublisherGame = await GetConditionalDropPublisherGame(bidEntity, leagueYear.Year, publisherGameDictionary, formerPublisherGameDictionary);
            PickupBid domain = bidEntity.ToDomain(publisher, masterGame, conditionalDropPublisherGame, leagueYear);
            domainBids.Add(domain);
        }

        List<DropRequest> domainDrops = [];
        foreach (var dropEntity in dropEntities)
        {
            var publisher = publisherDictionary[dropEntity.PublisherID];
            var leagueYear = leagueYearDictionary[publisher.LeagueYearKey];
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(dropEntity.MasterGameID);
            DropRequest domain = dropEntity.ToDomain(publisher, masterGame, leagueYear);
            domainDrops.Add(domain);
        }

        return new BidsAndDropsSet(domainBids, domainDrops);
    }

    public async Task InsertTopBidsAndDrops(IReadOnlyList<TopBidsAndDropsGame> topBidsAndDrops)
    {
        var entities = topBidsAndDrops.Select(x => new TopBidsAndDropsEntity(x)).ToList();
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.BulkInsertAsync(entities, "tbl_caching_topbidsanddrops", 500, transaction);

        await transaction.CommitAsync();
    }

    public async Task ReplaceTopBidsAndDropsForProcessDate(LocalDate processDate, IReadOnlyList<TopBidsAndDropsGame> topBidsAndDrops)
    {
        var entities = topBidsAndDrops.Select(x => new TopBidsAndDropsEntity(x)).ToList();
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync("DELETE FROM tbl_caching_topbidsanddrops WHERE ProcessDate = @processDate;", new { processDate }, transaction);
        await connection.BulkInsertAsync(entities, "tbl_caching_topbidsanddrops", 500, transaction);

        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<QueuedGame>> GetQueuedGames(Publisher publisher)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var queuedEntities = await connection.QueryAsync<QueuedGameEntity>("select * from tbl_league_publisherqueue where PublisherID = @publisherID",
            new { publisherID = publisher.PublisherID });

        List<QueuedGame> domainQueue = [];
        foreach (var queuedEntity in queuedEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(queuedEntity.MasterGameID);

            QueuedGame domain = queuedEntity.ToDomain(publisher, masterGame);
            domainQueue.Add(domain);
        }

        return domainQueue;
    }

    public async Task QueueGame(QueuedGame queuedGame)
    {
        var entity = new QueuedGameEntity(queuedGame);
        const string sql = "insert into tbl_league_publisherqueue(PublisherID,MasterGameID,`Ranking`,Notes) VALUES (@PublisherID,@MasterGameID,@Ranking,@Notes);";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task SetQueuedGameNotes(QueuedGame queuedGame, string? notes)
    {
        const string sql = "update tbl_league_publisherqueue set Notes = @notes where PublisherID = @publisherID AND MasterGameID = @masterGameID;";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, new
        {
            notes,
            publisherID = queuedGame.Publisher.PublisherID,
            masterGameID = queuedGame.MasterGame.MasterGameID
        });
    }

    public async Task RemoveQueuedGame(QueuedGame queuedGame)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        const string deleteSQL = "delete from tbl_league_publisherqueue where PublisherID = @PublisherID AND MasterGameID = @MasterGameID";
        const string alterRankSQL = "update tbl_league_pickupbid SET Priority = Priority - 1 where PublisherID = @publisherID and Successful is NULL and Priority > @oldPriority";
        await connection.ExecuteAsync(deleteSQL, new { queuedGame.Publisher.PublisherID, queuedGame.MasterGame.MasterGameID }, transaction);
        await connection.ExecuteAsync(alterRankSQL, new { publisherID = queuedGame.Publisher.PublisherID, oldPriority = queuedGame.Rank }, transaction);
        await transaction.CommitAsync();
    }

    public async Task SetQueueRankings(IReadOnlyList<KeyValuePair<QueuedGame, int>> queueRanks)
    {
        int tempPosition = queueRanks.Select(x => x.Value).Max() + 1;
        const string updateSQL = "update tbl_league_publisherqueue set `Ranking` = @ranking where `PublisherID` = @PublisherID AND `MasterGameID` = @MasterGameID;";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        foreach (var queuedGame in queueRanks)
        {
            var tempParams = new
            {
                queuedGame.Key.MasterGame.MasterGameID,
                queuedGame.Key.Publisher.PublisherID,
                ranking = tempPosition
            };
            await connection.ExecuteAsync(updateSQL, tempParams, transaction);
            tempPosition++;
        }


        foreach (var queuedGame in queueRanks)
        {
            var realParams = new
            {
                queuedGame.Key.MasterGame.MasterGameID,
                queuedGame.Key.Publisher.PublisherID,
                ranking = queuedGame.Value
            };
            await connection.ExecuteAsync(updateSQL, realParams, transaction);
        }

        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<LeagueAction>> GetLeagueActions(LeagueYear leagueYear)
    {
        string sql =
            """
            select tbl_league_action.PublisherID,
                   tbl_league_action.Timestamp,
                   tbl_league_action.ActionType,
                   tbl_league_action.Description,
                   tbl_league_action.ManagerAction
            from   tbl_league_action
                   join tbl_league_publisher
                     on ( tbl_league_action.PublisherID = tbl_league_publisher.PublisherID )
            where  tbl_league_publisher.LeagueID = @leagueID
                   and tbl_league_publisher.Year = @leagueYear; 
            """;

        var param = new
        {
            leagueID = leagueYear.League.LeagueID,
            leagueYear = leagueYear.Year
        };

        await using var connection = new MySqlConnection(_connectionString);
        var entities = await connection.QueryAsync<LeagueActionEntity>(sql, param);

        List<LeagueAction> leagueActions = entities.Select(x => x.ToDomain(leagueYear.GetPublisherByIDOrFakePublisher(x.PublisherID))).ToList();
        return leagueActions;
    }

    public async Task<IReadOnlyList<LeagueManagerAction>> GetLeagueManagerActions(LeagueYear leagueYear)
    {
        string sql =
            """
            select LeagueID,Year,Timestamp,ActionType,Description
            from tbl_league_manageraction
            where  LeagueID = @leagueID AND Year = @leagueYear;
            """;

        var param = new
        {
            leagueID = leagueYear.League.LeagueID,
            leagueYear = leagueYear.Year
        };

        await using var connection = new MySqlConnection(_connectionString);
        var entities = await connection.QueryAsync<LeagueManagerActionEntity>(sql, param);

        List<LeagueManagerAction> leagueActions = entities.Select(x => x.ToDomain()).ToList();
        return leagueActions;
    }

    public async Task<IReadOnlyList<LeagueAction>> GetLeagueActions(int year)
    {
        var leagueYears = await GetLeagueYears(year);
        var publisherDictionary = leagueYears.SelectMany(x => x.Publishers).ToDictionary(x => x.PublisherID, x => x);
        await using var connection = new MySqlConnection(_connectionString);
        var entities = await connection.QueryAsync<LeagueActionEntity>(
            "select tbl_league_action.PublisherID, tbl_league_action.Timestamp, tbl_league_action.ActionType, tbl_league_action.Description, tbl_league_action.ManagerAction from tbl_league_action " +
            "join tbl_league_publisher on (tbl_league_action.PublisherID = tbl_league_publisher.PublisherID) " +
            "where tbl_league_publisher.Year = @leagueYear;",
            new
            {
                leagueYear = year
            });

        var leagueActions = new List<LeagueAction>();
        foreach (var entity in entities)
        {
            if (publisherDictionary.TryGetValue(entity.PublisherID, out var publisher))
            {
                leagueActions.Add(entity.ToDomain(publisher));
            }
        }

        return leagueActions;
    }

    public async Task ChangePublisherName(Publisher publisher, string publisherName)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_league_publisher SET PublisherName = @publisherName where PublisherID = @publisherID;",
            new { publisherID = publisher.PublisherID, publisherName });
    }

    public async Task ChangePublisherIcon(Publisher publisher, string? publisherIcon)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_league_publisher SET PublisherIcon = @publisherIcon where PublisherID = @publisherID;",
            new
            {
                publisherID = publisher.PublisherID,
                publisherIcon
            });
    }

    public async Task ChangePublisherSlogan(Publisher publisher, string? publisherSlogan)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_league_publisher SET PublisherSlogan = @publisherSlogan where PublisherID = @publisherID;",
            new
            {
                publisherID = publisher.PublisherID,
                publisherSlogan
            });
    }

    public async Task SetAutoDraft(Publisher publisher, AutoDraftSettings settings)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_league_publisher SET AutoDraftMode = @autoDraftMode, OnlyAutoDraftFromWatchlist = @onlyAutoDraftFromWatchlist where PublisherID = @publisherID;",
            new { publisherID = publisher.PublisherID, autoDraftMode = settings.Mode.Value, onlyAutoDraftFromWatchlist = settings.OnlyDraftFromWatchlist });
    }

    public async Task ChangeLeagueOptions(League league, string leagueName, bool publicLeague, bool testLeague, bool customRulesLeague)
    {
        string sql = "update tbl_league SET LeagueName = @leagueName, PublicLeague = @publicLeague, TestLeague = @testLeague, CustomRulesLeague = @customRulesLeague where LeagueID = @leagueID;";
        var param = new { leagueID = league.LeagueID, leagueName, publicLeague, testLeague, customRulesLeague };
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, param);
    }

    public async Task StartDraft(LeagueYear leagueYear, LeagueDraft draftToStart)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            $"UPDATE tbl_league_draft SET PlayStatus = '{PlayStatus.Drafting.Value}', DraftStartedTimestamp = CURRENT_TIMESTAMP WHERE DraftID = @draftID",
            new { draftID = draftToStart.DraftID });
    }

    public async Task CompleteDraft(LeagueYear leagueYear, LeagueDraft draftToComplete)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            $"UPDATE tbl_league_draft SET PlayStatus = '{PlayStatus.DraftFinal.Value}' WHERE DraftID = @draftID",
            new { draftID = draftToComplete.DraftID });
    }

    public async Task ResetDraft(LeagueYear leagueYear, LeagueDraft draftToReset, Instant timestamp)
    {
        const string gameDeleteSQL = "DELETE FROM tbl_league_publishergame WHERE PublisherID IN @publisherIDs AND DraftID = @draftID";
        const string skipDeleteSQL = "DELETE FROM tbl_league_draftpickskip WHERE DraftID = @draftID";
        string draftResetSQL = $"UPDATE tbl_league_draft SET PlayStatus = '{PlayStatus.NotStartedDraft.Value}', DraftStartedTimestamp = NULL WHERE DraftID = @draftID";

        LeagueManagerAction resetDraftAction = new LeagueManagerAction(leagueYear.Key, timestamp, "Draft Reset", $"Draft '{draftToReset.Name}' was reset.");

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(gameDeleteSQL, new { publisherIDs = leagueYear.Publishers.Select(x => x.PublisherID), draftID = draftToReset.DraftID }, transaction);
        await connection.ExecuteAsync(skipDeleteSQL, new { draftID = draftToReset.DraftID }, transaction);
        await connection.ExecuteAsync(draftResetSQL, new { draftID = draftToReset.DraftID }, transaction);
        await AddLeagueManagerAction(resetDraftAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task SetDraftPause(LeagueYear leagueYear, LeagueDraft draftToPause, bool pause)
    {
        var newStatus = pause ? PlayStatus.DraftPaused.Value : PlayStatus.Drafting.Value;
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            $"UPDATE tbl_league_draft SET PlayStatus = '{newStatus}' WHERE DraftID = @draftID",
            new { draftID = draftToPause.DraftID });
    }

    public async Task AddDraftPickSkip(LeagueDraft draft, Publisher publisher, bool counterPick, int pickNumber, bool isManualSkip, LeagueAction action)
    {
        const string sql = "INSERT INTO tbl_league_draftpickskip (DraftID, PublisherID, CounterPick, PickNumber, IsManualSkip) " +
                           "VALUES (@draftID, @publisherID, @counterPick, @pickNumber, @isManualSkip);";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(sql,
            new { draftID = draft.DraftID, publisherID = publisher.PublisherID, counterPick, pickNumber, isManualSkip },
            transaction);
        await AddLeagueAction(action, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task RemoveDraftPickSkip(LeagueDraft draft, Publisher publisher, bool counterPick, int pickNumber, LeagueAction action)
    {
        const string sql = "DELETE FROM tbl_league_draftpickskip " +
                           "WHERE DraftID = @draftID AND PublisherID = @publisherID AND CounterPick = @counterPick AND PickNumber = @pickNumber;";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var deleted = await connection.ExecuteAsync(sql,
            new { draftID = draft.DraftID, publisherID = publisher.PublisherID, counterPick, pickNumber },
            transaction);
        if (deleted != 1)
        {
            await transaction.RollbackAsync();
            throw new Exception($"RemoveDraftPickSkip failed: row not found for DraftID={draft.DraftID}, PublisherID={publisher.PublisherID}");
        }
        await AddLeagueAction(action, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task<PickupBid?> GetPickupBid(Guid bidID)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var bidEntity = await connection.QuerySingleOrDefaultAsync<PickupBidEntity>("select * from tbl_league_pickupbid where BidID = @bidID", new { bidID });
        if (bidEntity == null)
        {
            return null;
        }

        var publisher = await GetPublisherOrThrow(bidEntity.PublisherID);
        var masterGame = await _masterGameRepo.GetMasterGameOrThrow(bidEntity.MasterGameID);
        var leagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(publisher.LeagueYearKey.LeagueID, publisher.LeagueYearKey.Year);

        var publisherGameDictionary = publisher.PublisherGames
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        var formerPublisherGameDictionary = publisher.FormerPublisherGames
            .Where(x => x.MasterGame is not null)
            .ToLookup(x => (x.PublisherID, x.MasterGame!.MasterGame.MasterGameID));

        IPublisherGame? conditionalDropPublisherGame = await GetConditionalDropPublisherGame(bidEntity, leagueYear.Year, publisherGameDictionary, formerPublisherGameDictionary);

        PickupBid domain = bidEntity.ToDomain(publisher, masterGame, conditionalDropPublisherGame, leagueYear);
        return domain;
    }

    public async Task CreateLeague(League league, int initialYear, LeagueOptions options, IReadOnlyList<LeagueDraft> drafts)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await CreateLeagueInTransaction(league, initialYear, options, drafts, false, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task CreateLeagueInTransaction(League league, int initialYear, LeagueOptions options, IReadOnlyList<LeagueDraft> drafts, bool partOfConference, MySqlConnection connection, MySqlTransaction transaction)
    {
        bool? conferenceLocked = null;
        if (partOfConference)
        {
            conferenceLocked = false;
        }

        LeagueEntity entity = new LeagueEntity(league);
        LeagueYearEntity leagueYearEntity = new LeagueYearEntity(league, initialYear, options, conferenceLocked, false, null);
        var tagEntities = options.LeagueTags.Select(x => new LeagueYearTagEntity(league, initialYear, x));

        var leagueYearKey = new LeagueYearKey(league.LeagueID, initialYear);
        var slotEntities = options.LeagueSlots.Select(x => new LeagueSlotEntity(leagueYearKey, x)).ToList();
        var slotRequiresTagEntities = options.LeagueSlots
            .SelectMany(slot => slot.RequiredTags.Select(tag => new LeagueSlotEnforcesTagEntity(slot, tag, TagStatus.Required)))
            .ToList();
        var slotBansTagEntities = options.LeagueSlots
            .SelectMany(slot => slot.BannedTags.Select(tag => new LeagueSlotEnforcesTagEntity(slot, tag, TagStatus.Banned)))
            .ToList();
        List<LeagueSlotEnforcesTagEntity> slotEnforcesTagEntities = [.. slotRequiresTagEntities, .. slotBansTagEntities];

        const string createLeagueSQL =
            """
            INSERT INTO tbl_league(LeagueID,LeagueName,LeagueManager,ConferenceID,PublicLeague,TestLeague,CustomRulesLeague) VALUES
            (@LeagueID,@LeagueName,@LeagueManager,@ConferenceID,@PublicLeague,@TestLeague,@CustomRulesLeague);
            """;

        const string createLeagueYearSQL =
            """
            INSERT INTO tbl_league_year
            (LeagueID,Year,UnrestrictedReleaseStatusDroppableGames,WillNotReleaseDroppableGames,WillReleaseDroppableGames,DropOnlyDraftGames,
            GrantSuperDrops,CounterPicksBlockDrops,AllowMoveIntoIneligible,MinimumBidAmount,EnableBids,BidsOnlyBeforeNextScheduledDraft,PickupSystem,TiebreakSystem,ScoringSystem,TradingSystem,ReleaseSystem,IneligibleGameSystem,
            CounterPickDeadlineMonth,CounterPickDeadlineDay,MightReleaseDroppableMonth,MightReleaseDroppableDay,ConferenceLocked,UnderReview,LeagueYearName) VALUES
            (@LeagueID,@Year,@UnrestrictedReleaseStatusDroppableGames,@WillNotReleaseDroppableGames,@WillReleaseDroppableGames,
            @DropOnlyDraftGames,@GrantSuperDrops,@CounterPicksBlockDrops,@AllowMoveIntoIneligible,@MinimumBidAmount,@EnableBids,@BidsOnlyBeforeNextScheduledDraft,@PickupSystem,@TiebreakSystem,@ScoringSystem,@TradingSystem,
            @ReleaseSystem,@IneligibleGameSystem,@CounterPickDeadlineMonth,@CounterPickDeadlineDay,@MightReleaseDroppableMonth,@MightReleaseDroppableDay,@ConferenceLocked,0,@LeagueYearName);
            """;

        const string createInitialDraftSQL =
            """
            INSERT INTO tbl_league_draft (DraftID,LeagueID,Year,DraftNumber,Name,ScheduledDate,GamesToDraft,CounterPicksToDraft,CounterPicksMustBeFromThisDraft,StandardGameDraftOrderMode,CounterPickDraftOrderMode,DraftOrderSet,PlayStatus,DraftStartedTimestamp)
            VALUES (@DraftID,@LeagueID,@Year,@DraftNumber,@Name,@ScheduledDate,@GamesToDraft,@CounterPicksToDraft,@CounterPicksMustBeFromThisDraft,@StandardGameDraftOrderMode,@CounterPickDraftOrderMode,@DraftOrderSet,@PlayStatus,@DraftStartedTimestamp);
            """;

        await connection.ExecuteAsync(createLeagueSQL, entity, transaction);
        await connection.ExecuteAsync(createLeagueYearSQL, leagueYearEntity, transaction);
        foreach (var draft in drafts)
        {
            await connection.ExecuteAsync(createInitialDraftSQL, new LeagueDraftEntity(draft), transaction);
        }
        await connection.BulkInsertAsync<LeagueYearTagEntity>(tagEntities, "tbl_league_yearusestag", 500, transaction);
        await connection.BulkInsertAsync<LeagueSlotEntity>(slotEntities, "tbl_league_slot", 500, transaction);
        await connection.BulkInsertAsync<LeagueSlotEnforcesTagEntity>(slotEnforcesTagEntities, "tbl_league_slotenforcestag", 500, transaction);
        await AddPlayerToLeagueInternal(league, league.LeagueManager.UserID, initialYear, true, connection, transaction);
    }

    public async Task EditLeagueYear(LeagueYear leagueYear, IReadOnlyDictionary<PublisherGame, LeagueSlot> slotAssignments, LeagueManagerAction settingsChangeAction)
    {
        LeagueYearEntity leagueYearEntity = new LeagueYearEntity(leagueYear.League, leagueYear.Year, leagueYear.Options, leagueYear.ConferenceLocked, leagueYear.UnderReview, leagueYear.LeagueYearName);
        var tagEntities = leagueYear.Options.LeagueTags.Select(x => new LeagueYearTagEntity(leagueYear.League, leagueYear.Year, x));

        const string editLeagueYearSQL =
            """
            UPDATE tbl_league_year SET
            LeagueYearName = @LeagueYearName,
            UnrestrictedReleaseStatusDroppableGames = @UnrestrictedReleaseStatusDroppableGames, WillNotReleaseDroppableGames = @WillNotReleaseDroppableGames, WillReleaseDroppableGames = @WillReleaseDroppableGames,
            DropOnlyDraftGames = @DropOnlyDraftGames, GrantSuperDrops = @GrantSuperDrops, CounterPicksBlockDrops = @CounterPicksBlockDrops,
            AllowMoveIntoIneligible = @AllowMoveIntoIneligible, MinimumBidAmount = @MinimumBidAmount, EnableBids = @EnableBids, BidsOnlyBeforeNextScheduledDraft = @BidsOnlyBeforeNextScheduledDraft,
            PickupSystem = @PickupSystem, TiebreakSystem = @TiebreakSystem, ScoringSystem = @ScoringSystem, TradingSystem = @TradingSystem, ReleaseSystem = @ReleaseSystem,
            IneligibleGameSystem = @IneligibleGameSystem,
            CounterPickDeadlineMonth = @CounterPickDeadlineMonth, CounterPickDeadlineDay = @CounterPickDeadlineDay, MightReleaseDroppableMonth = @MightReleaseDroppableMonth, MightReleaseDroppableDay = @MightReleaseDroppableDay
            WHERE LeagueID = @LeagueID and Year = @Year;
            """;

        const string editFirstDraftSQL =
            """
            UPDATE tbl_league_draft SET ScheduledDate = @scheduledDate, GamesToDraft = @gamesToDraft, CounterPicksToDraft = @counterPicksToDraft, CounterPicksMustBeFromThisDraft = @counterPicksMustBeFromThisDraft,
            StandardGameDraftOrderMode = @standardGameDraftOrderMode, CounterPickDraftOrderMode = @counterPickDraftOrderMode
            WHERE DraftID = @draftID;
            """;

        const string deleteTagsSQL = "delete from tbl_league_yearusestag where LeagueID = @leagueID AND Year = @year;";

        var yearQuery = new { leagueID = leagueYear.League.LeagueID, year = leagueYear.Year };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(editLeagueYearSQL, leagueYearEntity, transaction);
        if (leagueYear.Drafts.Count == 1)
        {
            await connection.ExecuteAsync(editFirstDraftSQL,
                new
                {
                    draftID = leagueYear.FirstDraft.DraftID,
                    scheduledDate = leagueYear.FirstDraft.ScheduledDate,
                    gamesToDraft = leagueYear.FirstDraft.GamesToDraft,
                    counterPicksToDraft = leagueYear.FirstDraft.CounterPicksToDraft,
                    counterPicksMustBeFromThisDraft = leagueYear.FirstDraft.CounterPicksMustBeFromThisDraft,
                    standardGameDraftOrderMode = leagueYear.FirstDraft.StandardGameDraftOrderMode.Value,
                    counterPickDraftOrderMode = leagueYear.FirstDraft.CounterPickDraftOrderMode.Value
                }, transaction);
        }
        await connection.ExecuteAsync(deleteTagsSQL, yearQuery, transaction);
        await SaveLeagueSlots(leagueYear.Key, leagueYear.Options.LeagueSlots, slotAssignments, connection, transaction);
        await connection.BulkInsertAsync<LeagueYearTagEntity>(tagEntities, "tbl_league_yearusestag", 500, transaction);
        await MakePublisherGameSlotsConsistent(leagueYear, leagueYear.Publishers, connection, transaction);
        await AddLeagueManagerAction(settingsChangeAction, connection, transaction);
        await transaction.CommitAsync();
    }

    private static async Task SaveLeagueSlots(LeagueYearKey leagueYearKey, IReadOnlyList<LeagueSlot> leagueSlots, IReadOnlyDictionary<PublisherGame, LeagueSlot> slotAssignments,
        MySqlConnection connection, MySqlTransaction transaction)
    {
        var slotEntities = leagueSlots.Select(x => new LeagueSlotEntity(leagueYearKey, x)).ToList();
        var slotRequiresTagEntities = leagueSlots
            .SelectMany(slot => slot.RequiredTags.Select(tag => new LeagueSlotEnforcesTagEntity(slot, tag, TagStatus.Required)))
            .ToList();
        var slotBansTagEntities = leagueSlots
            .SelectMany(slot => slot.BannedTags.Select(tag => new LeagueSlotEnforcesTagEntity(slot, tag, TagStatus.Banned)))
            .ToList();
        List<LeagueSlotEnforcesTagEntity> slotEnforcesTagEntities = [.. slotRequiresTagEntities, .. slotBansTagEntities];

        const string getExistingSlotIDsSQL = "select LeagueSlotID from tbl_league_slot where LeagueID = @leagueID AND Year = @year;";
        // Renumbering would otherwise trip the unique key on (LeagueID, Year, CounterPick, SlotNumber) mid-update.
        const string parkSlotNumbersSQL = "update tbl_league_slot set SlotNumber = SlotNumber + @offset where LeagueID = @leagueID AND Year = @year;";
        const string updateSlotSQL =
            """
            update tbl_league_slot set
            SlotNumber = @SlotNumber,
            SlotName = @SlotName,
            SlotShortName = @SlotShortName,
            SlotDescription = @SlotDescription,
            SlotColor = @SlotColor,
            UsesCustomScores = @UsesCustomScores,
            OpensStartingWithDraftID = @OpensStartingWithDraftID,
            CanBeFilledStartingOnDate = @CanBeFilledStartingOnDate,
            CannotBeFilledStartingOnDate = @CannotBeFilledStartingOnDate,
            MustBeReleasedBeforeOrOnDate = @MustBeReleasedBeforeOrOnDate,
            MustBeReleasedAfterOrOnDate = @MustBeReleasedAfterOrOnDate
            where LeagueSlotID = @LeagueSlotID;
            """;
        const string moveGameSQL = "update tbl_league_publishergame set LeagueSlotID = @leagueSlotID where PublisherGameID = @publisherGameID;";
        const string deleteSlotTagsSQL =
            """
            delete tbl_league_slotenforcestag from tbl_league_slotenforcestag
            join tbl_league_slot on tbl_league_slot.LeagueSlotID = tbl_league_slotenforcestag.LeagueSlotID
            where tbl_league_slot.LeagueID = @leagueID AND tbl_league_slot.Year = @year;
            """;
        const string deleteRemovedSlotsSQL = "delete from tbl_league_slot where LeagueID = @leagueID AND Year = @year AND LeagueSlotID not in @keptSlotIDs;";
        const int parkedSlotNumberOffset = 1_000_000;

        var yearQuery = new { leagueID = leagueYearKey.LeagueID, year = leagueYearKey.Year };

        // Slots that survive keep their IDs, so games stay attached. Games in slots that go away move before those slots are deleted.
        var existingSlotIDs = (await connection.QueryAsync<Guid>(getExistingSlotIDsSQL, yearQuery, transaction)).ToHashSet();
        var newSlotEntities = slotEntities.Where(x => !existingSlotIDs.Contains(x.LeagueSlotID)).ToList();
        var keptSlotEntities = slotEntities.Where(x => existingSlotIDs.Contains(x.LeagueSlotID)).ToList();

        await connection.ExecuteAsync(parkSlotNumbersSQL, new { offset = parkedSlotNumberOffset, yearQuery.leagueID, yearQuery.year }, transaction);
        await connection.BulkInsertAsync<LeagueSlotEntity>(newSlotEntities, "tbl_league_slot", 500, transaction);
        await connection.ExecuteAsync(updateSlotSQL, keptSlotEntities, transaction);

        var gameMoves = slotAssignments.Select(x => new { publisherGameID = x.Key.PublisherGameID, leagueSlotID = x.Value.LeagueSlotID }).ToList();
        await connection.ExecuteAsync(moveGameSQL, gameMoves, transaction);

        await connection.ExecuteAsync(deleteSlotTagsSQL, yearQuery, transaction);
        await connection.ExecuteAsync(deleteRemovedSlotsSQL, new { yearQuery.leagueID, yearQuery.year, keptSlotIDs = slotEntities.Select(x => x.LeagueSlotID).ToList() }, transaction);
        await connection.BulkInsertAsync<LeagueSlotEnforcesTagEntity>(slotEnforcesTagEntities, "tbl_league_slotenforcestag", 500, transaction);
    }

    public async Task CreateLeagueDraft(LeagueDraft draft, LeagueManagerAction newDraftAction)
    {
        const string insertDraftSQL =
            """
            INSERT INTO tbl_league_draft (DraftID,LeagueID,Year,DraftNumber,Name,ScheduledDate,GamesToDraft,CounterPicksToDraft,CounterPicksMustBeFromThisDraft,StandardGameDraftOrderMode,CounterPickDraftOrderMode,DraftOrderSet,PlayStatus,DraftStartedTimestamp)
            VALUES (@DraftID,@LeagueID,@Year,@DraftNumber,@Name,@ScheduledDate,@GamesToDraft,@CounterPicksToDraft,@CounterPicksMustBeFromThisDraft,@StandardGameDraftOrderMode,@CounterPickDraftOrderMode,@DraftOrderSet,@PlayStatus,@DraftStartedTimestamp);
            """;
        const string insertDraftPublisherSQL =
            "INSERT INTO tbl_league_draftpublisher (LeagueID, Year, DraftID, PublisherID, DraftPosition) VALUES (@LeagueID, @Year, @DraftID, @PublisherID, @DraftPosition);";

        var draftRow = new LeagueDraftEntity(draft);

        var publisherRows = draft.PublisherDraftInfo.Select(x => new LeagueDraftPublisherEntity(draft, x.PublisherID, x.DraftPosition));

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(insertDraftSQL, draftRow, transaction);
        await connection.ExecuteAsync(insertDraftPublisherSQL, publisherRows, transaction);

        await AddLeagueManagerAction(newDraftAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task EditLeagueDraft(LeagueDraft updatedDraft, LeagueManagerAction managerAction)
    {
        const string updateDraftSQL =
            """
            UPDATE tbl_league_draft
            SET Name = @name, ScheduledDate = @scheduledDate, GamesToDraft = @gamesToDraft, CounterPicksToDraft = @counterPicksToDraft, CounterPicksMustBeFromThisDraft = @counterPicksMustBeFromThisDraft,
            StandardGameDraftOrderMode = @standardGameDraftOrderMode, CounterPickDraftOrderMode = @counterPickDraftOrderMode
            WHERE DraftID = @draftID;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(updateDraftSQL, new
        {
            name = updatedDraft.Name,
            scheduledDate = updatedDraft.ScheduledDate,
            gamesToDraft = updatedDraft.GamesToDraft,
            counterPicksToDraft = updatedDraft.CounterPicksToDraft,
            counterPicksMustBeFromThisDraft = updatedDraft.CounterPicksMustBeFromThisDraft,
            standardGameDraftOrderMode = updatedDraft.StandardGameDraftOrderMode.Value,
            counterPickDraftOrderMode = updatedDraft.CounterPickDraftOrderMode.Value,
            draftID = updatedDraft.DraftID,
        }, transaction);

        await AddLeagueManagerAction(managerAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task DeleteLeagueDraft(LeagueDraft draft, LeagueManagerAction managerAction)
    {
        const string deleteDraftPickSkipsSQL = "DELETE FROM tbl_league_draftpickskip WHERE DraftID = @draftID;";
        const string deleteDraftPublishersSQL = "DELETE FROM tbl_league_draftpublisher WHERE DraftID = @draftID;";
        const string unlinkDraftSlotSQL = "UPDATE tbl_league_slot SET OpensStartingWithDraftID = NULL WHERE OpensStartingWithDraftID = @draftID;";
        const string deleteDraftSQL = "DELETE FROM tbl_league_draft WHERE DraftID = @draftID;";

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(deleteDraftPickSkipsSQL, new { draftID = draft.DraftID }, transaction);
        await connection.ExecuteAsync(deleteDraftPublishersSQL, new { draftID = draft.DraftID }, transaction);
        await connection.ExecuteAsync(unlinkDraftSlotSQL, new { draftID = draft.DraftID }, transaction);
        await connection.ExecuteAsync(deleteDraftSQL, new { draftID = draft.DraftID }, transaction);
        await AddLeagueManagerAction(managerAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task AddNewLeagueYear(League league, int year, LeagueOptions options, IReadOnlyList<FantasyCriticUser> mostRecentActivePlayers, IReadOnlyList<LeagueDraft> drafts, string? leagueYearName)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await AddNewLeagueYearInTransaction(league, year, options, mostRecentActivePlayers, drafts, leagueYearName, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task AddNewLeagueYearInTransaction(League league, int year, LeagueOptions options, IReadOnlyList<FantasyCriticUser> mostRecentActivePlayers, IReadOnlyList<LeagueDraft> drafts, string? leagueYearName, MySqlConnection connection, MySqlTransaction transaction)
    {
        bool? conferenceLocked = null;
        if (league.ConferenceID.HasValue)
        {
            conferenceLocked = false;
        }
        LeagueYearEntity leagueYearEntity = new LeagueYearEntity(league, year, options, conferenceLocked, false, leagueYearName);
        var tagEntities = options.LeagueTags.Select(x => new LeagueYearTagEntity(league, year, x));

        var leagueYearKey = new LeagueYearKey(league.LeagueID, year);
        var slotEntities = options.LeagueSlots.Select(x => new LeagueSlotEntity(leagueYearKey, x)).ToList();
        var slotRequiresTagEntities = options.LeagueSlots
            .SelectMany(slot => slot.RequiredTags.Select(tag => new LeagueSlotEnforcesTagEntity(slot, tag, TagStatus.Required)))
            .ToList();
        var slotBansTagEntities = options.LeagueSlots
            .SelectMany(slot => slot.BannedTags.Select(tag => new LeagueSlotEnforcesTagEntity(slot, tag, TagStatus.Banned)))
            .ToList();
        List<LeagueSlotEnforcesTagEntity> slotEnforcesTagEntities = [.. slotRequiresTagEntities, .. slotBansTagEntities];

        const string newLeagueYearSQL =
            """
            INSERT INTO tbl_league_year
            (LeagueID,Year,UnrestrictedReleaseStatusDroppableGames,WillNotReleaseDroppableGames,WillReleaseDroppableGames,DropOnlyDraftGames,
            GrantSuperDrops,CounterPicksBlockDrops,AllowMoveIntoIneligible,MinimumBidAmount,EnableBids,BidsOnlyBeforeNextScheduledDraft,PickupSystem,TiebreakSystem,ScoringSystem,TradingSystem,ReleaseSystem,IneligibleGameSystem,
            CounterPickDeadlineMonth,CounterPickDeadlineDay,MightReleaseDroppableMonth,MightReleaseDroppableDay,ConferenceLocked,UnderReview,LeagueYearName) VALUES
            (@LeagueID,@Year,@UnrestrictedReleaseStatusDroppableGames,@WillNotReleaseDroppableGames,@WillReleaseDroppableGames,
            @DropOnlyDraftGames,@GrantSuperDrops,@CounterPicksBlockDrops,@AllowMoveIntoIneligible,@MinimumBidAmount,@EnableBids,@BidsOnlyBeforeNextScheduledDraft,@PickupSystem,@TiebreakSystem,@ScoringSystem,@TradingSystem,
            @ReleaseSystem,@IneligibleGameSystem,@CounterPickDeadlineMonth,@CounterPickDeadlineDay,@MightReleaseDroppableMonth,@MightReleaseDroppableDay,@ConferenceLocked,0,@LeagueYearName);
            """;

        const string createDraftSQL =
            """
            INSERT INTO tbl_league_draft (DraftID,LeagueID,Year,DraftNumber,Name,ScheduledDate,GamesToDraft,CounterPicksToDraft,CounterPicksMustBeFromThisDraft,StandardGameDraftOrderMode,CounterPickDraftOrderMode,DraftOrderSet,PlayStatus,DraftStartedTimestamp)
            VALUES (@DraftID,@LeagueID,@Year,@DraftNumber,@Name,@ScheduledDate,@GamesToDraft,@CounterPicksToDraft,@CounterPicksMustBeFromThisDraft,@StandardGameDraftOrderMode,@CounterPickDraftOrderMode,@DraftOrderSet,@PlayStatus,@DraftStartedTimestamp);
            """;

        const string activePlayersSQL = "INSERT INTO tbl_league_activeplayer(LeagueID,Year,UserID) VALUES (@leagueID,@year,@userID);";
        var activePlayersObjects = mostRecentActivePlayers.Select(x => new
        {
            leagueID = league.LeagueID,
            userID = x.Id,
            year
        });

        var draftRows = drafts.Select(d => new LeagueDraftEntity(d)).ToList();

        await connection.ExecuteAsync(newLeagueYearSQL, leagueYearEntity, transaction);
        await connection.ExecuteAsync(createDraftSQL, draftRows, transaction);
        await connection.BulkInsertAsync<LeagueYearTagEntity>(tagEntities, "tbl_league_yearusestag", 500, transaction);
        await connection.BulkInsertAsync<LeagueSlotEntity>(slotEntities, "tbl_league_slot", 500, transaction);
        await connection.BulkInsertAsync<LeagueSlotEnforcesTagEntity>(slotEnforcesTagEntities, "tbl_league_slotenforcestag", 500, transaction);
        await connection.ExecuteAsync(activePlayersSQL, activePlayersObjects, transaction: transaction);
    }

    public async Task<IReadOnlyList<FantasyCriticUser>> GetUsersInLeague(Guid leagueID)
    {
        var query = new
        {
            leagueID
        };

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<FantasyCriticUserEntity>(
            "select tbl_user.* from tbl_user join tbl_league_hasuser on (tbl_user.UserID = tbl_league_hasuser.UserID) where tbl_league_hasuser.LeagueID = @leagueID;",
            query);

        var users = results.Select(x => x.ToDomain()).ToList();
        return users;
    }

    public async Task<IReadOnlyList<FantasyCriticUser>> GetActivePlayersForLeagueYear(Guid leagueID, int year)
    {
        var query = new
        {
            leagueID,
            year
        };

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<FantasyCriticUserEntity>(
            "select tbl_user.* from tbl_user join tbl_league_activeplayer on (tbl_user.UserID = tbl_league_activeplayer.UserID) " +
            "where tbl_league_activeplayer.LeagueID = @leagueID AND year = @year;",
            query);

        var users = results.Select(x => x.ToDomain()).ToList();
        return users;
    }

    public async Task SetPlayerActiveStatus(LeagueYear leagueYear, IReadOnlyDictionary<FantasyCriticUser, bool> usersToChange)
    {
        const string deleteActiveUserSQL = "delete from tbl_league_activeplayer where LeagueID = @leagueID and Year = @year and UserID = @userID;";
        const string insertSQL = "insert into tbl_league_activeplayer(LeagueID,Year,UserID) VALUES (@leagueID,@year,@userID);";

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        foreach (var userToChange in usersToChange)
        {
            var paramsObject = new
            {
                leagueID = leagueYear.League.LeagueID,
                userID = userToChange.Key.Id,
                leagueYear.Year
            };

            if (userToChange.Value)
            {
                await connection.ExecuteAsync(insertSQL, paramsObject, transaction);
            }
            else
            {
                await connection.ExecuteAsync(deleteActiveUserSQL, paramsObject, transaction);
            }
        }

        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<FantasyCriticUser>> GetLeagueFollowers(League league)
    {
        var query = new
        {
            leagueID = league.LeagueID
        };

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<FantasyCriticUserEntity>(
            "select tbl_user.* from tbl_user join tbl_user_followingleague on (tbl_user.UserID = tbl_user_followingleague.UserID) where tbl_user_followingleague.LeagueID = @leagueID;",
            query);

        var users = results.Select(x => x.ToDomain()).ToList();
        return users;
    }

    public async Task<bool> UserIsFollowingLeague(FantasyCriticUser currentUser, League league)
    {
        var query = new
        {
            userID = currentUser.Id,
            leagueID = league.LeagueID
        };

        await using var connection = new MySqlConnection(_connectionString);
        var result = await connection.QuerySingleAsync<int>(
            @"
            select Count(*) from tbl_user
                join tbl_user_followingleague on (tbl_user.UserID = tbl_user_followingleague.UserID)
                where tbl_user_followingleague.LeagueID = @leagueID AND tbl_user.UserID = @userID;
            ", query);

        return result > 0;
    }

    public async Task<IReadOnlyList<LeagueWithMostRecentYearStatus>> GetLeaguesForUser(FantasyCriticUser user)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var queryObject = new
        {
            P_UserID = user.Id,
        };

        var resultSets = await connection.QueryMultipleAsync("sp_getleaguesforuser", queryObject, commandType: CommandType.StoredProcedure);
        var leagueEntities = await resultSets.ReadAsync<LeagueEntity>();
        var leagueYearEntities = await resultSets.ReadAsync<LeagueYearKeyWithDetailsEntity>();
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

        return leaguesWithStatus;
    }

    public async Task<IReadOnlyList<LeaguePublisherRowForUser>> GetLeaguePublisherRowsForUsers(IEnumerable<Guid> userIDs)
    {
        List<Guid> idList = userIDs.Distinct().ToList();
        if (idList.Count == 0)
        {
            return new List<LeaguePublisherRowForUser>();
        }

        const string sql = """
            SELECT p.UserID, p.LeagueID, l.LeagueName, p.`Year`, p.PublisherName
            FROM tbl_league_publisher p
            INNER JOIN tbl_league l ON l.LeagueID = p.LeagueID
            WHERE p.UserID IN @userIDs
            ORDER BY l.LeagueName, p.`Year`;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        var rows = await connection.QueryAsync<LeaguePublisherRowForUserEntity>(sql, new { userIDs = idList });
        return rows.Select(x => new LeaguePublisherRowForUser(x.UserID, x.LeagueID, x.LeagueName, x.Year, x.PublisherName)).ToList();
    }

    public async Task<IReadOnlyDictionary<FantasyCriticUser, IReadOnlyList<LeagueYearKey>>> GetUsersWithLeagueYearsWithPublisher()
    {
        const string sql = "SELECT UserID, LeagueID, YEAR FROM tbl_league_publisher WHERE UserID IS NOT NULL;";

        IEnumerable<UserActiveLeaguesEntity> entities;
        await using (var connection = new MySqlConnection(_connectionString))
        {
            entities = await connection.QueryAsync<UserActiveLeaguesEntity>(sql);
        }

        var allUsers = await _userStore.GetAllUsers();
        Dictionary<FantasyCriticUser, List<LeagueYearKey>> userDictionary = allUsers.ToDictionary(x => x, _ => new List<LeagueYearKey>());
        var entitiesByUserID = entities.ToLookup(x => x.UserID);
        foreach (var user in allUsers)
        {
            var entitiesForUserID = entitiesByUserID[user.Id];
            userDictionary[user] = entitiesForUserID.Select(x => new LeagueYearKey(x.LeagueID, x.Year)).ToList();
        }

        return userDictionary.SealDictionary();
    }

    public async Task FollowLeague(League league, FantasyCriticUser user)
    {
        var userAddObject = new
        {
            leagueID = league.LeagueID,
            userID = user.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "insert into tbl_user_followingleague(LeagueID,UserID) VALUES (@leagueID,@userID);", userAddObject);
    }

    public async Task UnfollowLeague(League league, FantasyCriticUser user)
    {
        var deleteObject = new
        {
            leagueID = league.LeagueID,
            userID = user.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "delete from tbl_user_followingleague where LeagueID = @leagueID and UserID = @userID;",
            deleteObject);
    }

    public async Task<LeagueInvite?> GetInvite(Guid inviteID)
    {
        var query = new
        {
            inviteID
        };

        const string sql = """
                           select tbl_league_invite.*, 
                           tbl_user.DisplayName AS InviteUserName, 
                           tbl_user.EmailAddress AS InviteUserEmailAddress 
                           from tbl_league_invite
                           LEFT JOIN tbl_user ON tbl_league_invite.UserID = tbl_user.UserID
                           where tbl_league_invite.InviteID = @inviteID;
                           """;

        await using var connection = new MySqlConnection(_connectionString);
        var entity = await connection.QuerySingleOrDefaultAsync<LeagueInviteEntity>(sql, query);
        return entity?.ToDomain();
    }

    public async Task<IReadOnlyList<CompleteLeagueInvite>> GetCompleteLeagueInvites(FantasyCriticUser currentUser)
    {
        var query = new
        {
            email = currentUser.Email,
            userID = currentUser.Id
        };

        const string sql = """
                           SELECT tbl_league_invite.*, 
                                  tbl_league.LeagueName,
                                  inviteUser.DisplayName AS InviteUserName, 
                                  inviteUser.EmailAddress AS InviteUserEmailAddress,
                                  leagueManager.DisplayName AS ManagerUserName,
                                  leagueYear.ActiveYear
                           FROM tbl_league_invite
                           JOIN tbl_league ON tbl_league.LeagueID = tbl_league_invite.LeagueID
                           JOIN tbl_user leagueManager ON tbl_league.LeagueManager = leagueManager.UserID
                           LEFT JOIN tbl_user inviteUser ON tbl_league_invite.UserID = inviteUser.UserID
                           LEFT JOIN (
                               SELECT LeagueID, MAX(Year) AS ActiveYear
                               FROM tbl_league_year
                               GROUP BY LeagueID
                           ) leagueYear ON tbl_league.LeagueID = leagueYear.LeagueID
                           where tbl_league_invite.EmailAddress = @email OR tbl_league_invite.UserID = @userID;
                           """;

        await using var connection = new MySqlConnection(_connectionString);
        IEnumerable<CompleteLeagueInviteEntity> inviteEntities = await connection.QueryAsync<CompleteLeagueInviteEntity>(sql, query);
        var leagueInvites = inviteEntities.Select(x => x.ToDomain()).ToList();
        return leagueInvites;
    }

    public async Task SaveInvite(LeagueInvite leagueInvite)
    {
        var entity = new LeagueInviteEntity(leagueInvite);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "insert into tbl_league_invite(InviteID,LeagueID,EmailAddress,UserID) VALUES (@InviteID, @LeagueID, @EmailAddress, @UserID);",
            entity);
    }

    public async Task<IReadOnlyList<LeagueInvite>> GetOutstandingInvitees(League league)
    {
        var query = new
        {
            leagueID = league.LeagueID
        };

        const string sql = """
                           select tbl_league_invite.*, 
                           tbl_user.DisplayName AS InviteUserName, 
                           tbl_user.EmailAddress AS InviteUserEmailAddress 
                           from tbl_league_invite
                           LEFT JOIN tbl_user ON tbl_league_invite.UserID = tbl_user.UserID
                           where tbl_league_invite.LeagueID = @leagueID;
                           """;

        await using var connection = new MySqlConnection(_connectionString);
        IEnumerable<LeagueInviteEntity> invites = await connection.QueryAsync<LeagueInviteEntity>(sql, query);
        var leagueInvites = invites.Select(x => x.ToDomain()).ToList();
        return leagueInvites;
    }

    public async Task AcceptInvite(LeagueInvite leagueInvite, FantasyCriticUser user)
    {
        var league = await this.GetLeagueOrThrow(leagueInvite.LeagueID);
        await AddPlayerToLeague(league, user);
        await DeleteInvite(leagueInvite);
    }

    public async Task DeleteInvite(LeagueInvite invite)
    {
        var deleteObject = new
        {
            inviteID = invite.InviteID
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "delete from tbl_league_invite where InviteID = @inviteID;",
            deleteObject);
    }

    public async Task SaveInviteLink(LeagueInviteLink inviteLink)
    {
        LeagueInviteLinkEntity entity = new LeagueInviteLinkEntity(inviteLink);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "insert into tbl_league_invitelink(InviteID,LeagueID,InviteCode,Active) VALUES " +
            "(@InviteID,@LeagueID,@InviteCode,@Active);",
            entity);
    }

    public async Task DeactivateInviteLink(LeagueInviteLink inviteLink)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_league_invitelink SET Active = 0 where InviteID = @inviteID;", new { inviteID = inviteLink.InviteID });
    }

    public async Task<IReadOnlyList<LeagueInviteLink>> GetInviteLinks(League league)
    {
        var query = new
        {
            leagueID = league.LeagueID
        };

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<LeagueInviteLinkEntity>("select * from tbl_league_invitelink where LeagueID = @leagueID;", query);

        var inviteLinks = results.Select(x => x.ToDomain(league)).ToList();
        return inviteLinks;
    }

    public async Task<LeagueInviteLink?> GetInviteLinkByInviteCode(Guid inviteCode)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var result = await connection.QuerySingleOrDefaultAsync<LeagueInviteLinkEntity>("select * from tbl_league_invitelink where InviteCode = @inviteCode and Active = 1;", new { inviteCode });

        if (result is null)
        {
            return null;
        }

        var league = await this.GetLeagueOrThrow(result.LeagueID);
        return result.ToDomain(league);
    }

    public async Task ReassignPublisher(LeagueYear leagueYear, Publisher publisherToReassign, FantasyCriticUser newUser)
    {
        string setUserActiveSQL = "insert into tbl_league_activeplayer (LeagueID,Year,UserID) VALUES (@LeagueID,@Year,@NewUserID);";
        string reassignPublisherSQL = "update tbl_league_publisher SET UserID = @NewUserID WHERE LeagueID = @LeagueID AND PublisherID = @PublisherID";
        string setUserInactiveSQL = "delete from tbl_league_activeplayer WHERE LeagueID = @LeagueID AND Year = @Year AND UserID = @OldUserID;";

        var param = new
        {
            LeagueID = leagueYear.League.LeagueID,
            Year = leagueYear.Year,
            PublisherID = publisherToReassign.PublisherID,
            OldUserID = publisherToReassign.User?.Id,
            NewUserID = newUser.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(setUserActiveSQL, param, transaction);
        await connection.ExecuteAsync(reassignPublisherSQL, param, transaction);
        if (publisherToReassign.User is not null)
        {
            await connection.ExecuteAsync(setUserInactiveSQL, param, transaction);
        }

        await transaction.CommitAsync();
    }

    public async Task DisconnectPlayer(LeagueYear leagueYear, Publisher publisher, IReadOnlyList<Trade> tradesToReject, LeagueAction leagueAction)
    {
        if (publisher.User is null)
        {
            throw new Exception($"Publisher {publisher.PublisherID} has no player to disconnect.");
        }

        const string disconnectPublisherSQL = "update tbl_league_publisher SET UserID = NULL WHERE PublisherID = @PublisherID;";
        const string setUserInactiveSQL = "delete from tbl_league_activeplayer WHERE LeagueID = @LeagueID AND Year = @Year AND UserID = @UserID;";
        const string deletePendingBidsSQL = "delete from tbl_league_pickupbid WHERE PublisherID = @PublisherID AND Successful IS NULL;";
        const string deletePendingDropsSQL = "delete from tbl_league_droprequest WHERE PublisherID = @PublisherID AND Successful IS NULL;";
        const string deleteQueueSQL = "delete from tbl_league_publisherqueue WHERE PublisherID = @PublisherID;";

        var param = new
        {
            LeagueID = leagueYear.League.LeagueID,
            Year = leagueYear.Year,
            PublisherID = publisher.PublisherID,
            UserID = publisher.User.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(disconnectPublisherSQL, param, transaction);
        await connection.ExecuteAsync(setUserInactiveSQL, param, transaction);
        await connection.ExecuteAsync(deletePendingBidsSQL, param, transaction);
        await connection.ExecuteAsync(deletePendingDropsSQL, param, transaction);
        await connection.ExecuteAsync(deleteQueueSQL, param, transaction);
        foreach (var trade in tradesToReject)
        {
            await EditTradeStatus(trade, TradeStatus.RejectedByManager, null, leagueAction.Timestamp, connection, transaction);
        }

        await AddLeagueAction(leagueAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task RemovePublisher(Publisher publisher, LeagueManagerAction managerAction)
    {
        if (publisher.User is not null)
        {
            throw new Exception($"Publisher {publisher.PublisherID} still has a player, so it cannot be removed.");
        }

        const string deleteQueueSQL = "delete from tbl_league_publisherqueue WHERE PublisherID = @PublisherID;";
        const string deleteBidsSQL = "delete from tbl_league_pickupbid WHERE PublisherID = @PublisherID;";
        const string deleteDropsSQL = "delete from tbl_league_droprequest WHERE PublisherID = @PublisherID;";
        const string deleteActionsSQL = "delete from tbl_league_action WHERE PublisherID = @PublisherID;";
        const string deleteStatisticsSQL = "delete from tbl_league_publisherstatistics WHERE PublisherID = @PublisherID;";
        const string deletePublisherGamesSQL = "delete from tbl_league_publishergame WHERE PublisherID = @PublisherID;";
        const string deleteFormerPublisherGamesSQL = "delete from tbl_league_formerpublishergame WHERE PublisherID = @PublisherID;";
        const string clearTradeProposerSQL = "update tbl_league_trade SET ProposerPublisherID = NULL WHERE ProposerPublisherID = @PublisherID;";
        const string clearTradeCounterPartySQL = "update tbl_league_trade SET CounterPartyPublisherID = NULL WHERE CounterPartyPublisherID = @PublisherID;";
        const string deletePickSkipsSQL = "delete from tbl_league_draftpickskip WHERE PublisherID = @PublisherID;";
        const string deleteDraftPublisherSQL = "delete from tbl_league_draftpublisher WHERE PublisherID = @PublisherID;";
        const string deletePublisherSQL = "delete from tbl_league_publisher WHERE PublisherID = @PublisherID;";
        const string closeDraftPositionGapSQL = "update tbl_league_draftpublisher SET DraftPosition = DraftPosition - 1 WHERE DraftID = @DraftID AND DraftPosition > @DraftPosition ORDER BY DraftPosition;";

        var param = new { publisher.PublisherID };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(deleteQueueSQL, param, transaction);
        await connection.ExecuteAsync(deleteBidsSQL, param, transaction);
        await connection.ExecuteAsync(deleteDropsSQL, param, transaction);
        await connection.ExecuteAsync(deleteActionsSQL, param, transaction);
        await connection.ExecuteAsync(deleteStatisticsSQL, param, transaction);
        await connection.ExecuteAsync(deletePublisherGamesSQL, param, transaction);
        await connection.ExecuteAsync(deleteFormerPublisherGamesSQL, param, transaction);
        await connection.ExecuteAsync(clearTradeProposerSQL, param, transaction);
        await connection.ExecuteAsync(clearTradeCounterPartySQL, param, transaction);
        await connection.ExecuteAsync(deletePickSkipsSQL, param, transaction);
        await connection.ExecuteAsync(deleteDraftPublisherSQL, param, transaction);
        await connection.ExecuteAsync(deletePublisherSQL, param, transaction);
        foreach (var draftInfo in publisher.DraftInfos)
        {
            await connection.ExecuteAsync(closeDraftPositionGapSQL, new { draftInfo.DraftID, draftInfo.DraftPosition }, transaction);
        }

        await AddLeagueManagerAction(managerAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task SetArchiveStatusForUser(League league, bool archive, FantasyCriticUser user)
    {
        const string updateSQL = "update tbl_league_hasuser SET Archived = @archive WHERE LeagueID = @leagueID AND UserID = @userID;";
        var parameters = new { leagueID = league.LeagueID, userID = user.Id, archive };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(updateSQL, parameters);
    }

    public async Task RemovePlayerFromLeague(League league, FantasyCriticUser removeUser)
    {
        const string deleteUserSQL = "delete from tbl_league_hasuser where LeagueID = @leagueID and UserID = @userID;";
        const string deleteActiveUserSQL = "delete from tbl_league_activeplayer where LeagueID = @leagueID and UserID = @userID;";

        var userDeleteObject = new
        {
            leagueID = league.LeagueID,
            userID = removeUser.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(deleteActiveUserSQL, userDeleteObject, transaction);
        await connection.ExecuteAsync(deleteUserSQL, userDeleteObject, transaction);
        await transaction.CommitAsync();
    }

    public async Task<bool> UserHasPublisherInLeague(League league, FantasyCriticUser user)
    {
        const string sql = "select exists (select 1 from tbl_league_publisher where LeagueID = @leagueID and UserID = @userID);";
        var param = new
        {
            leagueID = league.LeagueID,
            userID = user.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        return await connection.ExecuteScalarAsync<bool>(sql, param);
    }

    public async Task TransferLeagueManager(League league, FantasyCriticUser newManager)
    {
        const string sql = "UPDATE tbl_league SET LeagueManager = @newManagerUserID WHERE LeagueID = @leagueID;";

        var transferObject = new
        {
            leagueID = league.LeagueID,
            newManagerUserID = newManager.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(sql, transferObject);
    }

    public async Task CreatePublisher(Publisher publisher)
    {
        const string publisherCreateSQL =
            "INSERT INTO tbl_league_publisher(PublisherID,PublisherName,PublisherIcon,PublisherSlogan,LeagueID,Year,UserID,Budget,UnrestrictedReleaseStatusGamesDropped,WillNotReleaseGamesDropped,WillReleaseGamesDropped,SuperDropsAvailable,AutoDraftMode,OnlyAutoDraftFromWatchlist) VALUES " +
            "(@PublisherID,@PublisherName,@PublisherIcon,@PublisherSlogan,@LeagueID,@Year,@UserID,@Budget,@UnrestrictedReleaseStatusGamesDropped,@WillNotReleaseGamesDropped,@WillReleaseGamesDropped,@SuperDropsAvailable,@AutoDraftMode,@OnlyAutoDraftFromWatchlist);";
        const string insertDraftPublisherSQL = "INSERT INTO tbl_league_draftpublisher (LeagueID, Year, DraftID, PublisherID, DraftPosition) VALUES (@LeagueID, @Year, @DraftID, @PublisherID, @DraftPosition);";
        const string clearDraftOrderFlagSQL = "UPDATE tbl_league_draft SET DraftOrderSet = 0 WHERE DraftID = @draftID;";

        var entity = new PublisherEntity(publisher);
        var draftInfoRows = publisher.DraftInfos.Select(di => new LeagueDraftPublisherEntity(publisher.LeagueYearKey, di.DraftID, publisher.PublisherID, di.DraftPosition));
        var draftIDsToReset = publisher.DraftInfos.Select(di => new { draftID = di.DraftID });

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(publisherCreateSQL, entity, transaction);
        await connection.ExecuteAsync(insertDraftPublisherSQL, draftInfoRows, transaction);
        await connection.ExecuteAsync(clearDraftOrderFlagSQL, draftIDsToReset, transaction);

        await transaction.CommitAsync();
    }


    private async Task<IReadOnlyList<Publisher>> GetAllPublishersForYear(int year, bool includeDeleted = false)
    {
        var query = new
        {
            year
        };

        string sql =
            """
            select tbl_league_publisher.* from tbl_league_publisher
            join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID)
            where tbl_league_publisher.Year = @year and tbl_league.IsDeleted = 0;
            """;


        string draftPublisherSql =
            """
            SELECT dp.* FROM tbl_league_draftpublisher dp
            JOIN tbl_league_draft d ON dp.DraftID = d.DraftID
            JOIN tbl_league_publisher p ON p.PublisherID = dp.PublisherID
            JOIN tbl_league ON tbl_league.LeagueID = p.LeagueID
            WHERE p.Year = @year AND tbl_league.IsDeleted = 0;
            """;

        string draftSql =
            """
            SELECT d.* FROM tbl_league_draft d
            JOIN tbl_league ON tbl_league.LeagueID = d.LeagueID
            WHERE d.Year = @year AND tbl_league.IsDeleted = 0;
            """;

        string draftPickSkipSql =
            """
            SELECT ps.* FROM tbl_league_draftpickskip ps
            JOIN tbl_league_draft d ON ps.DraftID = d.DraftID
            JOIN tbl_league_publisher p ON p.PublisherID = ps.PublisherID
            JOIN tbl_league ON tbl_league.LeagueID = p.LeagueID
            WHERE p.Year = @year AND tbl_league.IsDeleted = 0;
            """;

        if (includeDeleted)
        {
            sql =
                """
                select tbl_league_publisher.* from tbl_league_publisher
                join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID)
                where tbl_league_publisher.Year = @year;
                """;

            draftPublisherSql =
                """
                SELECT dp.* FROM tbl_league_draftpublisher dp
                JOIN tbl_league_draft d ON dp.DraftID = d.DraftID
                JOIN tbl_league_publisher p ON p.PublisherID = dp.PublisherID
                JOIN tbl_league ON tbl_league.LeagueID = p.LeagueID
                WHERE p.Year = @year;
                """;

            draftSql =
                """
                SELECT d.* FROM tbl_league_draft d
                JOIN tbl_league ON tbl_league.LeagueID = d.LeagueID
                WHERE d.Year = @year;
                """;

            draftPickSkipSql =
                """
                SELECT ps.* FROM tbl_league_draftpickskip ps
                JOIN tbl_league_draft d ON ps.DraftID = d.DraftID
                JOIN tbl_league_publisher p ON p.PublisherID = ps.PublisherID
                JOIN tbl_league ON tbl_league.LeagueID = p.LeagueID
                WHERE p.Year = @year;
                """;
        }

        await using var connection = new MySqlConnection(_connectionString);
        var publisherEntities = await connection.QueryAsync<PublisherEntity>(sql, query);
        IReadOnlyList<PublisherGame> allDomainGames = await GetAllPublisherGamesForYear(year, includeDeleted);
        IReadOnlyList<FormerPublisherGame> allDomainFormerGames = await GetAllFormerPublisherGamesForYear(year, includeDeleted);
        var domainGameLookup = allDomainGames.ToLookup(x => x.PublisherID);
        var domainFormerGameLookup = allDomainFormerGames.ToLookup(x => x.PublisherID);

        var draftEntities = await connection.QueryAsync<LeagueDraftEntity>(draftSql, query);
        var draftPublisherEntities = await connection.QueryAsync<LeagueDraftPublisherEntity>(draftPublisherSql, query);

        var draftPickSkipEntities = await connection.QueryAsync<DraftPickSkipEntity>(draftPickSkipSql, query);
        var draftNumberByDraftID = draftEntities.ToDictionary(x => x.DraftID, x => x.DraftNumber);
        var pickSkipLookup = draftPickSkipEntities.ToLookup(x => (x.DraftID, x.PublisherID));
        var draftInfosByPublisherID = draftPublisherEntities
            .ToLookup(x => x.PublisherID, x => new PublisherDraftInfo(x.DraftID, draftNumberByDraftID[x.DraftID], x.PublisherID, x.DraftPosition,
                pickSkipLookup[(x.DraftID, x.PublisherID)].Select(s => s.ToDomain()).ToList()));

        var allUsers = await _userStore.GetAllUsers();
        var usersDictionary = allUsers.ToDictionary(x => x.Id, y => y);

        List<Publisher> publishers = [];
        foreach (var entity in publisherEntities)
        {
            var user = entity.UserID.HasValue ? usersDictionary[entity.UserID.Value] : null;
            var domainGames = domainGameLookup[entity.PublisherID];
            var domainFormerGames = domainFormerGameLookup[entity.PublisherID];
            var draftInfos = draftInfosByPublisherID[entity.PublisherID];
            var domainPublisher = entity.ToDomain(user, draftInfos, domainGames, domainFormerGames);
            publishers.Add(domainPublisher);
        }

        return publishers;
    }

    private async Task<IReadOnlyList<PublisherGame>> GetAllPublisherGamesForYear(int year, bool includeDeleted = false, MySqlConnection? connection = null, MySqlTransaction? transaction = null)
    {
        var query = new
        {
            year
        };

        string sql = "select tbl_league_publishergame.* from tbl_league_publishergame " +
                     "join tbl_league_publisher on (tbl_league_publishergame.PublisherID = tbl_league_publisher.PublisherID) " +
                     "join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID) " +
                     "where tbl_league_publisher.Year = @year and IsDeleted = 0;";

        if (includeDeleted)
        {
            sql = "select tbl_league_publishergame.* from tbl_league_publishergame " +
                  "join tbl_league_publisher on (tbl_league_publishergame.PublisherID = tbl_league_publisher.PublisherID) " +
                  "join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID) " +
                  "where tbl_league_publisher.Year = @year;";
        }

        bool shouldDispose = false;
        if (connection is null)
        {
            connection = new MySqlConnection(_connectionString);
            shouldDispose = true;
        }

        IEnumerable<PublisherGameEntity> gameEntities = await connection.QueryAsync<PublisherGameEntity>(sql, query, transaction);

        List<PublisherGame> domainGames = [];
        foreach (var entity in gameEntities)
        {
            MasterGameYear? masterGame = null;
            if (entity.MasterGameID.HasValue)
            {
                masterGame = await _masterGameRepo.GetMasterGameYear(entity.MasterGameID.Value, year);
            }

            domainGames.Add(entity.ToDomain(masterGame));
        }

        if (shouldDispose)
        {
            connection.Dispose();
        }

        return domainGames;
    }

    private async Task<IReadOnlyList<FormerPublisherGame>> GetAllFormerPublisherGamesForYear(int year, bool includeDeleted = false, MySqlConnection? connection = null, MySqlTransaction? transaction = null)
    {
        var query = new
        {
            year
        };

        string sql = "select tbl_league_formerpublishergame.* from tbl_league_formerpublishergame " +
                     "join tbl_league_publisher on (tbl_league_formerpublishergame.PublisherID = tbl_league_publisher.PublisherID) " +
                     "join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID) " +
                     "where tbl_league_publisher.Year = @year and IsDeleted = 0;";

        if (includeDeleted)
        {
            sql = "select tbl_league_formerpublishergame.* from tbl_league_formerpublishergame " +
                  "join tbl_league_publisher on (tbl_league_formerpublishergame.PublisherID = tbl_league_publisher.PublisherID) " +
                  "join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID) " +
                  "where tbl_league_publisher.Year = @year;";
        }

        bool shouldDispose = false;
        if (connection is null)
        {
            connection = new MySqlConnection(_connectionString);
            shouldDispose = true;
        }

        IEnumerable<FormerPublisherGameEntity> gameEntities = await connection.QueryAsync<FormerPublisherGameEntity>(sql, query, transaction);

        List<FormerPublisherGame> domainGames = [];
        foreach (var entity in gameEntities)
        {
            MasterGameYear? masterGame = null;
            if (entity.MasterGameID.HasValue)
            {
                masterGame = await _masterGameRepo.GetMasterGameYear(entity.MasterGameID.Value, year);
            }

            domainGames.Add(entity.ToDomain(masterGame));
        }

        if (shouldDispose)
        {
            connection.Dispose();
        }

        return domainGames;
    }

    private async Task<Publisher?> GetPublisher(Guid publisherID)
    {
        var query = new
        {
            publisherID
        };

        await using var connection = new MySqlConnection(_connectionString);
        PublisherEntity? publisherEntity = await connection.QuerySingleOrDefaultAsync<PublisherEntity?>(
            "select tbl_league_publisher.* from tbl_league_publisher " +
            "join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID) " +
            "where tbl_league_publisher.PublisherID = @publisherID and IsDeleted = 0;",
            query);

        if (publisherEntity == null)
        {
            return null;
        }

        IReadOnlyList<PublisherGame> domainGames = await GetPublisherGames(publisherEntity.PublisherID, publisherEntity.Year);
        IReadOnlyList<FormerPublisherGame> domainFormerGames = await GetFormerPublisherGames(publisherEntity.PublisherID, publisherEntity.Year);
        const string draftPublisherSql =
            """
            SELECT dp.DraftID, d.DraftNumber, dp.PublisherID, dp.DraftPosition
            FROM tbl_league_draftpublisher dp
            JOIN tbl_league_draft d ON dp.DraftID = d.DraftID
            WHERE dp.PublisherID = @publisherID
            """;
        const string draftPickSkipSql =
            """
            SELECT DraftID, PublisherID, CounterPick, PickNumber, IsManualSkip
            FROM tbl_league_draftpickskip
            WHERE PublisherID = @publisherID
            """;
        var draftPublisherRows = await connection.QueryAsync<(Guid DraftID, int DraftNumber, Guid PublisherID, int DraftPosition)>(draftPublisherSql, query);
        var draftPickSkipRows = await connection.QueryAsync<DraftPickSkipEntity>(draftPickSkipSql, query);
        var pickSkipLookup = draftPickSkipRows.ToLookup(x => (x.DraftID, x.PublisherID));
        var draftInfos = draftPublisherRows.Select(x => new PublisherDraftInfo(x.DraftID, x.DraftNumber, x.PublisherID, x.DraftPosition,
            pickSkipLookup[(x.DraftID, x.PublisherID)].Select(s => s.ToDomain()).ToList())).ToList();
        FantasyCriticUser? user = null;
        if (publisherEntity.UserID.HasValue)
        {
            user = await _userStore.FindByIdOrThrowAsync(publisherEntity.UserID.Value, CancellationToken.None);
        }

        var domainPublisher = publisherEntity.ToDomain(user, draftInfos, domainGames, domainFormerGames);
        return domainPublisher;
    }

    private async Task<Publisher> GetPublisherOrThrow(Guid publisherID)
    {
        var publisher = await GetPublisher(publisherID);
        if (publisher is null)
        {
            throw new Exception($"Publisher not found: {publisherID}");
        }

        return publisher;
    }

    public async Task<IReadOnlyList<MinimalPublisher>> GetMinimalPublishersForUser(Guid userID, int year)
    {
        await using var connection = new MySqlConnection(_connectionString);
        const string minimalPublisherSQL = "SELECT PublisherID, PublisherName, l.LeagueID, LeagueName, `Year` FROM tbl_league_publisher p JOIN tbl_league l ON p.LeagueID = l.LeagueID WHERE UserID = @userID AND `Year`=@year";

        var queryObject = new
        {
            userID,
            year
        };

        var minimalPublisherEntities = await connection.QueryAsync<MinimalPublisherEntity>(minimalPublisherSQL, queryObject);

        return minimalPublisherEntities.Select(p => p.ToDomain()).ToList();
    }

    public async Task AddPublisherGame(PublisherGame publisherGame, LeagueAction leagueAction)
    {
        PublisherGameEntity entity = new PublisherGameEntity(publisherGame);

        const string sql =
            """
            INSERT INTO tbl_league_publishergame (PublisherGameID,PublisherID,GameName,Timestamp,CounterPick,ManualCriticScore,ManualBonusFantasyPoints,
            ManualWillNotRelease,FantasyPoints,MasterGameID,LeagueSlotID,PickNumber,OverallPickNumber,DraftID,BidAmount) VALUES
            (@PublisherGameID,@PublisherID,@GameName,@Timestamp,@CounterPick,@ManualCriticScore,@ManualBonusFantasyPoints,
            @ManualWillNotRelease,@FantasyPoints,@MasterGameID,@LeagueSlotID,@PickNumber,@OverallPickNumber,@DraftID,@BidAmount);
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(sql, entity, transaction);
        await AddLeagueAction(leagueAction, connection, transaction);

        await transaction.CommitAsync();
    }

    public async Task CreateTrade(Trade trade)
    {
        var tradeEntity = new TradeEntity(trade);
        var proposerComponents = trade.ProposerMasterGames.Select(x => new TradeComponentEntity(trade.TradeID, TradingParty.Proposer, x)).ToList();
        var counterPartyComponents = trade.CounterPartyMasterGames.Select(x => new TradeComponentEntity(trade.TradeID, TradingParty.CounterParty, x)).ToList();
        var allTradeComponents = proposerComponents.Concat(counterPartyComponents).ToList();

        const string baseTableSQL = "INSERT INTO tbl_league_trade(TradeID,LeagueID,Year,ProposerPublisherID,CounterPartyPublisherID,ProposerBudgetSendAmount,CounterPartyBudgetSendAmount," +
                              "Message,ProposedTimestamp,AcceptedTimestamp,CompletedTimestamp,Status) VALUES" +
                              "(@TradeID, @LeagueID, @Year, @ProposerPublisherID, @CounterPartyPublisherID, @ProposerBudgetSendAmount," +
                              "@CounterPartyBudgetSendAmount, @Message, @ProposedTimestamp, @AcceptedTimestamp, @CompletedTimestamp, @Status);";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(baseTableSQL, tradeEntity, transaction);
        await connection.BulkInsertAsync<TradeComponentEntity>(allTradeComponents, "tbl_league_tradecomponent", 500, transaction);
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<Trade>> GetTradesForLeague(LeagueYear leagueYear)
    {
        const string baseTableSQL = "select * from tbl_league_trade WHERE LeagueID = @leagueID AND Year = @year;";
        const string componentTableSQL = "select tbl_league_tradecomponent.* from tbl_league_tradecomponent " +
                                         "join tbl_league_trade ON tbl_league_tradecomponent.TradeID = tbl_league_trade.TradeID " +
                                         "WHERE LeagueID = @leagueID AND Year = @year;";
        const string voteTableSQL = "select tbl_league_tradevote.* from tbl_league_tradevote " +
                                    "join tbl_league_trade ON tbl_league_tradevote.TradeID = tbl_league_trade.TradeID " +
                                    "WHERE LeagueID = @leagueID AND Year = @year;";

        var queryObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year
        };

        await using var connection = new MySqlConnection(_connectionString);
        var tradeEntities = await connection.QueryAsync<TradeEntity>(baseTableSQL, queryObject);
        var componentEntities = await connection.QueryAsync<TradeComponentEntity>(componentTableSQL, queryObject);
        var voteEntities = await connection.QueryAsync<TradeVoteEntity>(voteTableSQL, queryObject);

        var componentLookup = componentEntities.ToLookup(x => x.TradeID);
        var voteLookup = voteEntities.ToLookup(x => x.TradeID);
        var voteUserLookup = (await _userStore.GetUsers(voteEntities.Select(x => x.UserID).Distinct())).ToDictionary(x => x.Id);

        List<Trade> domainTrades = [];
        foreach (var tradeEntity in tradeEntities)
        {
            Publisher proposer = leagueYear.GetPublisherByIDOrFakePublisher(tradeEntity.ProposerPublisherID);
            Publisher counterParty = leagueYear.GetPublisherByIDOrFakePublisher(tradeEntity.CounterPartyPublisherID);

            var components = componentLookup[tradeEntity.TradeID];
            List<MasterGameYearWithCounterPick> proposerMasterGameYearWithCounterPicks = [];
            List<MasterGameYearWithCounterPick> counterPartyMasterGameYearWithCounterPicks = [];
            foreach (var component in components)
            {
                var masterGameYear = await _masterGameRepo.GetMasterGameYear(component.MasterGameID, leagueYear.Year);
                if (masterGameYear is null)
                {
                    throw new Exception($"Invalid master game when getting trade: {tradeEntity.TradeID}");
                }

                var domainComponent = new MasterGameYearWithCounterPick(masterGameYear, component.CounterPick);
                if (component.CurrentParty == TradingParty.Proposer.Value)
                {
                    proposerMasterGameYearWithCounterPicks.Add(domainComponent);
                }
                else if (component.CurrentParty == TradingParty.CounterParty.Value)
                {
                    counterPartyMasterGameYearWithCounterPicks.Add(domainComponent);
                }
                else
                {
                    throw new Exception($"Invalid party when getting trade: {tradeEntity.TradeID}");
                }
            }

            var votes = voteLookup[tradeEntity.TradeID];
            List<TradeVote> tradeVotes = [];
            foreach (var vote in votes)
            {
                var user = DomainConversionUtilities.ResolveTradeVoteUser(vote.UserID, leagueYear, voteUserLookup);
                var domainVote = new TradeVote(tradeEntity.TradeID, user, vote.Approved, vote.Comment, vote.Timestamp);
                tradeVotes.Add(domainVote);
            }

            domainTrades.Add(tradeEntity.ToDomain(leagueYear, proposer, counterParty, proposerMasterGameYearWithCounterPicks, counterPartyMasterGameYearWithCounterPicks, tradeVotes));
        }

        return domainTrades;
    }

    public async Task<IReadOnlyList<Trade>> GetTradesForYear(int year)
    {
        var leagueYears = await GetLeagueYears(year);
        var leagueYearDictionary = leagueYears.ToDictionary(x => x.League.LeagueID);

        const string baseTableSQL = "select * from tbl_league_trade WHERE Year = @year;";
        const string componentTableSQL = "select tbl_league_tradecomponent.* from tbl_league_tradecomponent " +
                                         "join tbl_league_trade ON tbl_league_tradecomponent.TradeID = tbl_league_trade.TradeID " +
                                         "WHERE Year = @year;";
        const string voteTableSQL = "select tbl_league_tradevote.* from tbl_league_tradevote " +
                                    "join tbl_league_trade ON tbl_league_tradevote.TradeID = tbl_league_trade.TradeID " +
                                    "WHERE Year = @year;";

        var queryObject = new
        {
            year
        };

        await using var connection = new MySqlConnection(_connectionString);
        var tradeEntities = await connection.QueryAsync<TradeEntity>(baseTableSQL, queryObject);
        var componentEntities = await connection.QueryAsync<TradeComponentEntity>(componentTableSQL, queryObject);
        var voteEntities = await connection.QueryAsync<TradeVoteEntity>(voteTableSQL, queryObject);

        var componentLookup = componentEntities.ToLookup(x => x.TradeID);
        var voteLookup = voteEntities.ToLookup(x => x.TradeID);
        var voteUserLookup = (await _userStore.GetUsers(voteEntities.Select(x => x.UserID).Distinct())).ToDictionary(x => x.Id);

        List<Trade> domainTrades = [];
        foreach (var tradeEntity in tradeEntities)
        {
            var leagueYear = leagueYearDictionary.GetValueOrDefault(tradeEntity.LeagueID);
            if (leagueYear is null)
            {
                //Deleted league
                continue;
            }
            Publisher proposer = leagueYear.GetPublisherByIDOrFakePublisher(tradeEntity.ProposerPublisherID);
            Publisher counterParty = leagueYear.GetPublisherByIDOrFakePublisher(tradeEntity.CounterPartyPublisherID);

            var components = componentLookup[tradeEntity.TradeID];
            List<MasterGameYearWithCounterPick> proposerMasterGameYearWithCounterPicks = [];
            List<MasterGameYearWithCounterPick> counterPartyMasterGameYearWithCounterPicks = [];
            foreach (var component in components)
            {
                var masterGameYear = await _masterGameRepo.GetMasterGameYear(component.MasterGameID, leagueYear.Year);
                if (masterGameYear is null)
                {
                    throw new Exception($"Invalid master game when getting trade: {tradeEntity.TradeID}");
                }

                var domainComponent = new MasterGameYearWithCounterPick(masterGameYear, component.CounterPick);
                if (component.CurrentParty == TradingParty.Proposer.Value)
                {
                    proposerMasterGameYearWithCounterPicks.Add(domainComponent);
                }
                else if (component.CurrentParty == TradingParty.CounterParty.Value)
                {
                    counterPartyMasterGameYearWithCounterPicks.Add(domainComponent);
                }
                else
                {
                    throw new Exception($"Invalid party when getting trade: {tradeEntity.TradeID}");
                }
            }

            var votes = voteLookup[tradeEntity.TradeID];
            List<TradeVote> tradeVotes = [];
            foreach (var vote in votes)
            {
                var user = DomainConversionUtilities.ResolveTradeVoteUser(vote.UserID, leagueYear, voteUserLookup);
                var domainVote = new TradeVote(tradeEntity.TradeID, user, vote.Approved, vote.Comment, vote.Timestamp);
                tradeVotes.Add(domainVote);
            }

            domainTrades.Add(tradeEntity.ToDomain(leagueYear, proposer, counterParty, proposerMasterGameYearWithCounterPicks, counterPartyMasterGameYearWithCounterPicks, tradeVotes));
        }

        return domainTrades;
    }

    public async Task<Trade?> GetTrade(Guid tradeID)
    {
        const string baseTableSQL = "select * from tbl_league_trade WHERE TradeID = @tradeID;";
        const string componentTableSQL = "select tbl_league_tradecomponent.* from tbl_league_tradecomponent " +
                                         "join tbl_league_trade ON tbl_league_tradecomponent.TradeID = tbl_league_trade.TradeID " +
                                         "WHERE tbl_league_trade.TradeID = @tradeID;";
        const string voteTableSQL = "select tbl_league_tradevote.* from tbl_league_tradevote " +
                                    "join tbl_league_trade ON tbl_league_tradevote.TradeID = tbl_league_trade.TradeID " +
                                    "WHERE tbl_league_trade.TradeID = @tradeID;";

        var queryObject = new
        {
            tradeID
        };

        await using var connection = new MySqlConnection(_connectionString);
        var tradeEntity = await connection.QuerySingleOrDefaultAsync<TradeEntity>(baseTableSQL, queryObject);
        if (tradeEntity is null)
        {
            return null;
        }

        var componentEntities = await connection.QueryAsync<TradeComponentEntity>(componentTableSQL, queryObject);
        var voteEntities = await connection.QueryAsync<TradeVoteEntity>(voteTableSQL, queryObject);

        var componentLookup = componentEntities.ToLookup(x => x.TradeID);
        var voteLookup = voteEntities.ToLookup(x => x.TradeID);
        var voteUserLookup = (await _userStore.GetUsers(voteEntities.Select(x => x.UserID).Distinct())).ToDictionary(x => x.Id);

        var leagueYear = await _combinedDataRepo.GetLeagueYearOrThrow(tradeEntity.LeagueID, tradeEntity.Year);
        Publisher proposer = leagueYear.GetPublisherByIDOrFakePublisher(tradeEntity.ProposerPublisherID);
        Publisher counterParty = leagueYear.GetPublisherByIDOrFakePublisher(tradeEntity.CounterPartyPublisherID);

        var components = componentLookup[tradeEntity.TradeID];
        List<MasterGameYearWithCounterPick> proposerMasterGameYearWithCounterPicks = [];
        List<MasterGameYearWithCounterPick> counterPartyMasterGameYearWithCounterPicks = [];
        foreach (var component in components)
        {
            var masterGameYear = await _masterGameRepo.GetMasterGameYear(component.MasterGameID, leagueYear.Key.Year);
            if (masterGameYear is null)
            {
                throw new Exception($"Invalid master game when getting trade: {tradeEntity.TradeID}");
            }

            var domainComponent = new MasterGameYearWithCounterPick(masterGameYear, component.CounterPick);
            if (component.CurrentParty == TradingParty.Proposer.Value)
            {
                proposerMasterGameYearWithCounterPicks.Add(domainComponent);
            }
            else if (component.CurrentParty == TradingParty.CounterParty.Value)
            {
                counterPartyMasterGameYearWithCounterPicks.Add(domainComponent);
            }
            else
            {
                throw new Exception($"Invalid party when getting trade: {tradeEntity.TradeID}");
            }
        }

        var votes = voteLookup[tradeEntity.TradeID];
        List<TradeVote> tradeVotes = [];
        foreach (var vote in votes)
        {
            var user = DomainConversionUtilities.ResolveTradeVoteUser(vote.UserID, leagueYear, voteUserLookup);
            var domainVote = new TradeVote(tradeEntity.TradeID, user, vote.Approved, vote.Comment, vote.Timestamp);
            tradeVotes.Add(domainVote);
        }

        var domain = tradeEntity.ToDomain(leagueYear, proposer, counterParty, proposerMasterGameYearWithCounterPicks, counterPartyMasterGameYearWithCounterPicks, tradeVotes);

        return domain;
    }

    public async Task<Trade> EditTradeStatus(Trade trade, TradeStatus status, Instant? acceptedTimestamp, Instant? completedTimestamp)
    {
        await using var connection = new MySqlConnection(_connectionString);
        return await EditTradeStatus(trade, status, acceptedTimestamp, completedTimestamp, connection);
    }

    public async Task ExpireTrades(List<Trade> tradesToExpire, Instant expireTimestamp)
    {
        await using var connection = new MySqlConnection(_connectionString);
        string sql = $"update tbl_league_trade set Status = 'Expired', CompletedTimestamp = @expireTimestamp where TradeID IN @tradeIDs";
        var param = new { tradeIDs = tradesToExpire.Select(x => x.TradeID), expireTimestamp };
        await connection.ExecuteAsync(sql, param);
    }

    private static async Task<Trade> EditTradeStatus(Trade trade, TradeStatus status, Instant? acceptedTimestamp, Instant? completedTimestamp, MySqlConnection connection, MySqlTransaction? transaction = null)
    {
        string updateSection = "";
        if (acceptedTimestamp.HasValue)
        {
            updateSection = ", AcceptedTimestamp = @acceptedTimestamp";
        }
        if (completedTimestamp.HasValue)
        {
            updateSection = ", CompletedTimestamp = @completedTimestamp";
        }

        string sql = $"update tbl_league_trade set Status = @status {updateSection} where TradeID = @tradeID";
        var paramsObject = new
        {
            tradeID = trade.TradeID,
            status = status.Value,
            acceptedTimestamp,
            completedTimestamp
        };
        await connection.ExecuteAsync(sql, paramsObject, transaction);

        var updatedTrade = trade.UpdateTrade(status, acceptedTimestamp, completedTimestamp);
        return updatedTrade;
    }

    public async Task AddTradeVote(TradeVote vote)
    {
        TradeVoteEntity entity = new TradeVoteEntity(vote);

        const string sql =
            "insert into tbl_league_tradevote (TradeID,UserID,Approved,Comment,Timestamp) VALUES " +
            "(@TradeID,@UserID,@Approved,@Comment,@Timestamp);";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task DeleteTradeVote(Trade trade, FantasyCriticUser user)
    {
        const string sql = "delete from tbl_league_tradevote where TradeID = @tradeID AND UserID = @userID;";
        var paramsObject = new
        {
            tradeID = trade.TradeID,
            userID = user.Id
        };
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, paramsObject);
    }

    public async Task<Trade> ExecuteTrade(ExecutedTrade executedTrade)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var updatedTrade = await EditTradeStatus(executedTrade.Trade, TradeStatus.Executed, null, executedTrade.CompletionTime, connection, transaction);
        await AddLeagueActions(executedTrade.LeagueActions, connection, transaction);

        await UpdatePublisherBudgetsAndDroppedGames(executedTrade.UpdatedPublishers, connection, transaction);

        var removedPublisherGameIDs = executedTrade.RemovedPublisherGames.Select(x => x.PublisherGameID).ToList();
        await DeletePublisherGames(removedPublisherGameIDs, connection, transaction);
        await AddFormerPublisherGames(executedTrade.RemovedPublisherGames, connection, transaction);
        await AddPublisherGames(executedTrade.AddedPublisherGames, connection, transaction);
        await MakePublisherGameSlotsConsistent(executedTrade.Trade.LeagueYear, executedTrade.UpdatedPublishers, connection, transaction);

        await transaction.CommitAsync();
        return updatedTrade;
    }

    public async Task<IReadOnlyList<SpecialAuction>> GetActiveSpecialAuctionsForAllYears()
    {
        const string sql =
            """
            select * from tbl_league_specialauction sa
            join tbl_meta_supportedyear sy on sa.`Year` = sy.`Year`
            where Processed = 0 and sy.Finished = 0;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<SpecialAuctionEntity>(sql);

        List<SpecialAuction> domains = [];
        foreach (var result in results)
        {
            var masterGame = await _masterGameRepo.GetMasterGameYearOrThrow(result.MasterGameID, result.Year);
            domains.Add(result.ToDomain(masterGame));
        }

        return domains;
    }

    public async Task<IReadOnlyList<SpecialAuction>> GetActiveSpecialAuctionsForYear(int year)
    {
        const string sql =
            """
            select * from tbl_league_specialauction sa
            join tbl_meta_supportedyear sy on sa.`Year` = sy.`Year`
            where sy.`Year` = @year and Processed = 0 and sy.Finished = 0;
            """;

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<SpecialAuctionEntity>(sql, new { year });

        List<SpecialAuction> domains = [];
        foreach (var result in results)
        {
            var masterGame = await _masterGameRepo.GetMasterGameYearOrThrow(result.MasterGameID, result.Year);
            domains.Add(result.ToDomain(masterGame));
        }

        return domains;
    }

    public async Task<IReadOnlyList<SpecialAuction>> GetSpecialAuctions(LeagueYear leagueYear)
    {
        const string sql = "select * from tbl_league_specialauction where LeagueID = @LeagueID AND Year = @Year;";
        var key = new LeagueYearKeyEntity(leagueYear.Key);

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<SpecialAuctionEntity>(sql, key);

        List<SpecialAuction> domains = [];
        foreach (var result in results)
        {
            var masterGame = await _masterGameRepo.GetMasterGameYearOrThrow(result.MasterGameID, leagueYear.Year);
            domains.Add(result.ToDomain(masterGame));
        }

        return domains;
    }

    public async Task CreateSpecialAuction(SpecialAuction specialAuction, LeagueManagerAction action)
    {
        const string sql =
            "INSERT INTO tbl_league_specialauction(SpecialAuctionID,LeagueID,Year,MasterGameID,CreationTime,ScheduledEndTime,Processed) " +
            "VALUES (@SpecialAuctionID,@LeagueID,@Year,@MasterGameID,@CreationTime,@ScheduledEndTime,@Processed)";

        var entity = new SpecialAuctionEntity(specialAuction);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(sql, entity, transaction);
        await AddLeagueManagerAction(action, connection, transaction);

        await transaction.CommitAsync();
    }

    public async Task CancelSpecialAuction(SpecialAuction specialAuction, LeagueManagerAction action)
    {
        const string sql = "DELETE FROM tbl_league_specialauction WHERE LeagueID = @LeagueID AND Year = @Year AND MasterGameID = @MasterGameID;";
        var entity = new SpecialAuctionEntity(specialAuction);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(sql, entity, transaction);
        await AddLeagueManagerAction(action, connection, transaction);

        await transaction.CommitAsync();
    }

    public async Task GrantSuperDrops(IEnumerable<Publisher> publishersToGrantSuperDrop, IEnumerable<LeagueAction> superDropActions)
    {
        const string sql = "UPDATE tbl_league_publisher SET SuperDropsAvailable = SuperDropsAvailable + 1 WHERE PublisherID in @publisherIDs";
        var updateObject = new
        {
            publisherIDs = publishersToGrantSuperDrop.Select(x => x.PublisherID).ToList()
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(sql, updateObject, transaction);
        await AddLeagueActions(superDropActions, connection, transaction);

        await transaction.CommitAsync();
    }

    public async Task ManualMakePublisherGameSlotsConsistent(int year)
    {
        var leagueYears = await GetLeagueYears(year);
        var publisherPairs = leagueYears.SelectMany(leagueYear => leagueYear.Publishers, (leagueYear, publisher) => new LeagueYearPublisherPair(leagueYear, publisher)).ToList();
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await MakePublisherGameSlotsConsistent(publisherPairs, connection, transaction);
        await transaction.CommitAsync();
    }

    private async Task MakePublisherGameSlotsConsistent(LeagueYear leagueYear, IEnumerable<Publisher> publishersToUpdate, MySqlConnection connection, MySqlTransaction transaction)
    {
        var combinedDataRepo = new MySQLCombinedDataRepo(new RepositoryConfiguration(_connectionString, _clock), _userStore);
        var updatedLeagueYear = await combinedDataRepo.GetLeagueYear(leagueYear.League.LeagueID, leagueYear.Year, connection, transaction);
        var updatedPublishers = updatedLeagueYear!.Publishers.Where(x => publishersToUpdate.Select(x => x.PublisherID).Contains(x.PublisherID)).ToList();
        var pairs = updatedPublishers.Select(x => new LeagueYearPublisherPair(updatedLeagueYear, x));
        await MakePublisherGameSlotsConsistent(pairs, connection, transaction);
    }

    private async Task MakePublisherGameSlotsConsistent(LeagueYear leagueYear, Publisher publisher, MySqlConnection connection, MySqlTransaction transaction)
    {
        var combinedDataRepo = new MySQLCombinedDataRepo(new RepositoryConfiguration(_connectionString, _clock), _userStore);
        var updatedLeagueYear = await combinedDataRepo.GetLeagueYear(leagueYear.League.LeagueID, leagueYear.Year, connection, transaction);
        var updatedPublisher = updatedLeagueYear!.Publishers.Single(x => x.PublisherID == publisher.PublisherID);
        await MakePublisherGameSlotsConsistent(new List<LeagueYearPublisherPair>() { new LeagueYearPublisherPair(updatedLeagueYear, updatedPublisher) }, connection, transaction);
    }

    private static async Task MakePublisherGameSlotsConsistent(IEnumerable<LeagueYearPublisherPair> publisherPairs, MySqlConnection connection, MySqlTransaction transaction)
    {
        var pairs = publisherPairs.ToList();
        var slotAssignments = SlotCompactionFunctions.GetCompactedSlotAssignments(pairs);
        var leagueYearKeyByPublisherID = pairs.ToDictionary(x => x.Publisher.PublisherID, x => x.Publisher.LeagueYearKey);
        var moves = slotAssignments
            .Select(x => new GameSlotMove(leagueYearKeyByPublisherID[x.Key.PublisherID], x.Key.PublisherGameID, x.Key.CounterPick, x.Value.LeagueSlotID))
            .ToList();
        await MoveGamesToSlots(moves, connection, transaction);
    }

    private sealed record GameSlotMove(LeagueYearKey LeagueYearKey, Guid PublisherGameID, bool CounterPick, Guid TargetLeagueSlotID);

    private static async Task MoveGamesToSlots(IReadOnlyList<GameSlotMove> moves, MySqlConnection connection, MySqlTransaction transaction)
    {
        if (!moves.Any())
        {
            return;
        }

        const string insertScratchSlotSQL =
            """
            INSERT INTO tbl_league_slot (LeagueSlotID, LeagueID, Year, CounterPick, SlotNumber,
            SlotName, SlotShortName, SlotDescription, SlotColor, UsesCustomScores, OpensStartingWithDraftID,
            CanBeFilledStartingOnDate, CannotBeFilledStartingOnDate,
            MustBeReleasedBeforeOrOnDate, MustBeReleasedAfterOrOnDate)
            VALUES (@LeagueSlotID, @LeagueID, @Year, @CounterPick, @SlotNumber,
            NULL, NULL, NULL, NULL, 0, NULL,
            NULL, NULL,
            NULL, NULL);
            """;
        const string moveGameSQL = "UPDATE tbl_league_publishergame SET LeagueSlotID = @leagueSlotID WHERE PublisherGameID = @publisherGameID;";
        const string deleteScratchSlotSQL = "DELETE FROM tbl_league_slot WHERE LeagueSlotID = @leagueSlotID;";
        const int scratchSlotNumberOffset = 1_000_000;

        // The unique key on (PublisherID, LeagueSlotID) forbids two of a publisher's games sharing a slot, even briefly,
        // so each moving game waits on a scratch slot of its own kind, which only exists inside this transaction.
        var scratchSlots = moves
            .Select((x, index) => new LeagueSlotEntity
            {
                LeagueSlotID = Guid.NewGuid(),
                LeagueID = x.LeagueYearKey.LeagueID,
                Year = x.LeagueYearKey.Year,
                CounterPick = x.CounterPick,
                SlotNumber = scratchSlotNumberOffset + index,
                SlotName = null,
            })
            .ToList();

        var moveToScratch = moves.Select((x, index) => new { publisherGameID = x.PublisherGameID, leagueSlotID = scratchSlots[index].LeagueSlotID });
        var moveToTarget = moves.Select(x => new { publisherGameID = x.PublisherGameID, leagueSlotID = x.TargetLeagueSlotID });
        var scratchSlotIDs = scratchSlots.Select(x => new { leagueSlotID = x.LeagueSlotID });

        await connection.ExecuteAsync(insertScratchSlotSQL, scratchSlots, transaction);
        await connection.ExecuteAsync(moveGameSQL, moveToScratch, transaction);
        await connection.ExecuteAsync(moveGameSQL, moveToTarget, transaction);
        await connection.ExecuteAsync(deleteScratchSlotSQL, scratchSlotIDs, transaction);
    }

    public async Task ReorderPublisherGames(Publisher publisher, IReadOnlyDictionary<LeagueSlot, PublisherGame?> slotsToUpdate)
    {
        var moves = slotsToUpdate
            .Where(x => x.Value is not null && x.Value.LeagueSlotID != x.Key.LeagueSlotID)
            .Select(x => new GameSlotMove(publisher.LeagueYearKey, x.Value!.PublisherGameID, x.Value.CounterPick, x.Key.LeagueSlotID))
            .ToList();

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await MoveGamesToSlots(moves, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task AssociatePublisherGame(Publisher publisher, PublisherGame publisherGame, MasterGame masterGame, LeagueAction leagueAction)
    {
        const string sql = "update tbl_league_publishergame set MasterGameID = @masterGameID where PublisherGameID = @publisherGameID;";
        var param = new
        {
            masterGameID = masterGame.MasterGameID,
            publisherGameID = publisherGame.PublisherGameID
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(sql, param, transaction);
        await AddLeagueAction(leagueAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task MergeMasterGame(MasterGame removeMasterGame, MasterGame mergeIntoMasterGame)
    {
        const string mergeSQL =
            "UPDATE tbl_league_droprequest SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_eligibilityoverride SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_pickupbid SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_pickupbid SET ConditionalDropMasterGameID = @mergeIntoMasterGameID WHERE ConditionalDropMasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_publishergame SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_formerpublishergame SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_publisherqueue SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_tradecomponent SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_league_specialauction SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_mastergame_changerequest SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_mastergame_request SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_mastergame_changelog SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_mastergame_subgame SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;" +
            "UPDATE tbl_royale_publishergame SET MasterGameID = @mergeIntoMasterGameID WHERE MasterGameID = @removeMasterGameID;";

        const string getTopBidsAndDrops = "select * from tbl_caching_topbidsanddrops WHERE MasterGameID = @mergeIntoMasterGameID OR MasterGameID = @removeMasterGameID;";
        const string removeTopBidsAndDropsSQL = "DELETE FROM tbl_caching_topbidsanddrops WHERE MasterGameID = @mergeIntoMasterGameID OR MasterGameID = @removeMasterGameID;";
        const string removeGameSQL = "DELETE FROM tbl_mastergame WHERE MasterGameID = @removeMasterGameID;";
        const string removeGameYearSQL = "DELETE FROM tbl_caching_mastergameyear WHERE MasterGameID = @removeMasterGameID;";
        const string removeTagsSQL = "DELETE FROM tbl_mastergame_hastag WHERE MasterGameID = @removeMasterGameID;";

        var requestObject = new
        {
            removeMasterGameID = removeMasterGame.MasterGameID,
            mergeIntoMasterGameID = mergeIntoMasterGame.MasterGameID,
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();

        const string queueSQL = "select * from tbl_league_publisherqueue where MasterGameID in @masterGameIDs;";
        var queueQueryParam = new
        {
            masterGameIDs = new List<Guid>()
            {
                removeMasterGame.MasterGameID,
                mergeIntoMasterGame.MasterGameID
            }
        };

        var queueEntities = await connection.QueryAsync<QueuedGameEntity>(queueSQL, queueQueryParam);
        var groupedByPublisher = queueEntities.GroupBy(x => x.PublisherID);
        var publishersIDsWithBothGames = groupedByPublisher.Where(x => x.Count() == 2).Select(x => x.Key);
        const string fixQueueSQL = "DELETE FROM tbl_league_publisherqueue where MasterGameID = @removeMasterGameID AND PublisherID IN @publishersIDsWithBothGames";
        var fixQueueObject = new
        {
            removeMasterGameID = removeMasterGame.MasterGameID,
            publishersIDsWithBothGames
        };

        var topBidsAndDropsEntities = await connection.QueryAsync<TopBidsAndDropsEntity>(getTopBidsAndDrops, requestObject);
        var fixedTopBidsAndDropsEntities = new List<TopBidsAndDropsEntity>();
        var groupedEntities = topBidsAndDropsEntities.GroupBy(x => $"{x.Year}|{x.ProcessDate.ToISOString()}");
        foreach (var group in groupedEntities)
        {
            var removeGameData = group.SingleOrDefault(x => x.MasterGameID == removeMasterGame.MasterGameID);
            var mergeIntoGameData = group.SingleOrDefault(x => x.MasterGameID == mergeIntoMasterGame.MasterGameID);
            if (removeGameData is null && mergeIntoGameData is null)
            {
                throw new Exception("Both cannot be null.");
            }

            if (removeGameData is null && mergeIntoGameData is not null)
            {
                fixedTopBidsAndDropsEntities.Add(mergeIntoGameData);
                continue;
            }

            if (removeGameData is not null && mergeIntoGameData is null)
            {
                fixedTopBidsAndDropsEntities.Add(removeGameData.WithNewMasterGameID(mergeIntoMasterGame.MasterGameID));
                continue;
            }

            if (removeGameData is null || mergeIntoGameData is null)
            {
                throw new Exception("Neither should be null at this point.");
            }

            //Both exist
            var mergedData = mergeIntoGameData.MergeWith(removeGameData);
            fixedTopBidsAndDropsEntities.Add(mergedData);
        }

        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(fixQueueSQL, fixQueueObject, transaction);

        await connection.ExecuteAsync(removeTopBidsAndDropsSQL, requestObject, transaction);
        await connection.BulkInsertAsync(fixedTopBidsAndDropsEntities, "tbl_caching_topbidsanddrops", 500, transaction);

        await connection.ExecuteAsync(mergeSQL, requestObject, transaction);
        await connection.ExecuteAsync(removeTagsSQL, requestObject, transaction);
        await connection.ExecuteAsync(removeGameYearSQL, requestObject, transaction);
        await connection.ExecuteAsync(removeGameSQL, requestObject, transaction);
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<SupportedYear>> GetSupportedYears()
    {
        if (_supportedYearCache is not null)
        {
            return _supportedYearCache;
        }
        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<SupportedYearEntity>("select * from tbl_meta_supportedyear;");
        var supportedYears = results.Select(x => x.ToDomain()).ToList();
        _supportedYearCache = supportedYears;
        return supportedYears;
    }

    public async Task<SupportedYear> GetSupportedYear(int year)
    {
        var supportedYears = await GetSupportedYears();
        var supportedYear = supportedYears.Single(x => x.Year == year);
        return supportedYear;
    }

    public async Task<IReadOnlyList<PublisherGame>> GetPublisherGames(Guid publisherID, int leagueYear)
    {
        var query = new
        {
            publisherID
        };

        await using var connection = new MySqlConnection(_connectionString);
        IEnumerable<PublisherGameEntity> gameEntities = await connection.QueryAsync<PublisherGameEntity>(
            "select tbl_league_publishergame.* from tbl_league_publishergame " +
            "join tbl_league_publisher on (tbl_league_publishergame.PublisherID = tbl_league_publisher.PublisherID) " +
            "join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID) " +
            "where tbl_league_publishergame.PublisherID = @publisherID and IsDeleted = 0;",
            query);

        List<PublisherGame> domainGames = [];
        foreach (var entity in gameEntities)
        {
            MasterGameYear? masterGame = null;
            if (entity.MasterGameID.HasValue)
            {
                masterGame = await _masterGameRepo.GetMasterGameYear(entity.MasterGameID.Value, leagueYear);
            }

            domainGames.Add(entity.ToDomain(masterGame));
        }

        return domainGames;
    }

    private async Task<IReadOnlyList<FormerPublisherGame>> GetFormerPublisherGames(Guid publisherID, int leagueYear)
    {
        var query = new
        {
            publisherID
        };

        await using var connection = new MySqlConnection(_connectionString);
        IEnumerable<FormerPublisherGameEntity> gameEntities = await connection.QueryAsync<FormerPublisherGameEntity>(
            "select tbl_league_formerpublishergame.* from tbl_league_formerpublishergame " +
            "join tbl_league_publisher on (tbl_league_formerpublishergame.PublisherID = tbl_league_publisher.PublisherID) " +
            "join tbl_league on (tbl_league.LeagueID = tbl_league_publisher.LeagueID) " +
            "where tbl_league_formerpublishergame.PublisherID = @publisherID and IsDeleted = 0;",
            query);

        List<FormerPublisherGame> domainGames = [];
        foreach (var entity in gameEntities)
        {
            MasterGameYear? masterGame = null;
            if (entity.MasterGameID.HasValue)
            {
                masterGame = await _masterGameRepo.GetMasterGameYear(entity.MasterGameID.Value, leagueYear);
            }

            domainGames.Add(entity.ToDomain(masterGame));
        }

        return domainGames;
    }

    public async Task SetDraftOrder(IReadOnlyList<KeyValuePair<Publisher, int>> draftPositions, LeagueDraft pendingDraft, LeagueManagerAction leagueAction)
    {
        const string deleteDraftPublishersSQL = "DELETE FROM tbl_league_draftpublisher WHERE DraftID = @draftID;";
        const string insertDraftPublisherSQL = "INSERT INTO tbl_league_draftpublisher (LeagueID, Year, DraftID, PublisherID, DraftPosition) VALUES (@LeagueID, @Year, @DraftID, @PublisherID, @DraftPosition);";
        const string setFlagSQL = "UPDATE tbl_league_draft SET DraftOrderSet = 1 WHERE DraftID = @draftID;";

        var insertRows = draftPositions
        .Select(x => new LeagueDraftPublisherEntity(pendingDraft, x.Key.PublisherID, x.Value));

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await connection.ExecuteAsync(deleteDraftPublishersSQL, new { draftID = pendingDraft.DraftID }, transaction);
        await connection.ExecuteAsync(insertDraftPublisherSQL, insertRows, transaction);
        await AddLeagueManagerAction(leagueAction, connection, transaction);
        await connection.ExecuteAsync(setFlagSQL, new { draftID = pendingDraft.DraftID }, transaction);

        await transaction.CommitAsync();
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyList<EligibilityOverride>>> GetAllEligibilityOverrides(int year)
    {
        const string sql = "select tbl_league_eligibilityoverride.* from tbl_league_eligibilityoverride " +
                     "join tbl_league on (tbl_league.LeagueID = tbl_league_eligibilityoverride.LeagueID) " +
                     "where Year = @year and IsDeleted = 0;";
        var queryObject = new
        {
            year
        };

        IEnumerable<EligibilityOverrideEntity> results;
        await using (var connection = new MySqlConnection(_connectionString))
        {
            results = await connection.QueryAsync<EligibilityOverrideEntity>(sql, queryObject);
        }

        List<Tuple<Guid, EligibilityOverride>> domainObjects = [];
        foreach (var result in results)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(result.MasterGameID);
            EligibilityOverride domain = result.ToDomain(masterGame);
            domainObjects.Add(new Tuple<Guid, EligibilityOverride>(result.LeagueID, domain));
        }

        var dictionary = domainObjects
            .GroupBy(x => x.Item1)
            .ToDictionary(x => x.Key, y => (IReadOnlyList<EligibilityOverride>)y.Select(z => z.Item2).ToList());
        return dictionary;
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyList<TagOverride>>> GetAllTagOverrides(int year)
    {
        const string sql = "select tbl_league_tagoverride.* from tbl_league_tagoverride " +
                     "join tbl_league on (tbl_league.LeagueID = tbl_league_tagoverride.LeagueID) " +
                     "where Year = @year and IsDeleted = 0;";
        var queryObject = new
        {
            year
        };

        IEnumerable<TagOverrideEntity> results;
        await using (var connection = new MySqlConnection(_connectionString))
        {
            results = await connection.QueryAsync<TagOverrideEntity>(sql, queryObject);
        }

        var allTags = await _masterGameRepo.GetMasterGameTags();
        var tagDictionary = allTags.ToDictionary(x => x.Name);

        List<Tuple<Guid, TagOverride>> domainObjects = [];

        var groupedResults = results.GroupBy(x => (x.LeagueID, x.Year, x.MasterGameID));
        foreach (var resultGroup in groupedResults)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(resultGroup.Key.MasterGameID);
            List<MasterGameTag> tagsForGroup = [];
            foreach (var result in resultGroup)
            {
                var fullTag = tagDictionary[result.TagName];
                tagsForGroup.Add(fullTag);
            }

            TagOverride domain = new TagOverride(masterGame, tagsForGroup);
            domainObjects.Add(new Tuple<Guid, TagOverride>(resultGroup.Key.LeagueID, domain));
        }

        var dictionary = domainObjects.GroupBy(x => x.Item1).ToDictionary(x => x.Key, y => (IReadOnlyList<TagOverride>)y.Select(z => z.Item2).ToList());
        return dictionary;
    }

    public async Task DeleteEligibilityOverride(LeagueYear leagueYear, MasterGame masterGame, LeagueManagerAction action)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await DeleteEligibilityOverride(leagueYear, masterGame, connection, transaction);
        await AddLeagueManagerAction(action, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task SetEligibilityOverride(LeagueYear leagueYear, MasterGame masterGame, bool eligible, LeagueManagerAction action)
    {
        const string sql = "insert into tbl_league_eligibilityoverride(LeagueID,Year,MasterGameID,Eligible) VALUES " +
                     "(@leagueID,@year,@masterGameID,@eligible)";

        var insertObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year,
            masterGameID = masterGame.MasterGameID,
            eligible
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await DeleteEligibilityOverride(leagueYear, masterGame, connection, transaction);
        await connection.ExecuteAsync(sql, insertObject, transaction);
        await AddLeagueManagerAction(action, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task SetTagOverride(LeagueYear leagueYear, MasterGame masterGame, IEnumerable<MasterGameTag> requestedTags, LeagueManagerAction action)
    {
        const string deleteSQL = "DELETE from tbl_league_tagoverride where LeagueID = @leagueID AND Year = @year AND MasterGameID = @masterGameID;";

        var deleteObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year,
            masterGameID = masterGame.MasterGameID
        };

        var insertEntities = requestedTags.Select(x => new TagOverrideEntity()
        {
            LeagueID = leagueYear.League.LeagueID,
            Year = leagueYear.Year,
            MasterGameID = masterGame.MasterGameID,
            TagName = x.Name
        });

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(deleteSQL, deleteObject, transaction);
        if (insertEntities.Any())
        {
            await connection.BulkInsertAsync(insertEntities, "tbl_league_tagoverride", 500, transaction);
        }
        await AddLeagueManagerAction(action, connection, transaction);
        await transaction.CommitAsync();
    }

    private static async Task DeleteEligibilityOverride(LeagueYear leagueYear, MasterGame masterGame, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql = "delete from tbl_league_eligibilityoverride where LeagueID = @leagueID and Year = @year and MasterGameID = @masterGameID;";
        var queryObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year,
            masterGameID = masterGame.MasterGameID
        };

        await connection.ExecuteAsync(sql, queryObject, transaction);
    }

    public async Task<SystemWideValues> GetSystemWideValues()
    {
        const string sql = """
                            select * from tbl_caching_averagepositionpoints;
                            select * from tbl_caching_averagebidamountpoints;
                            select * from tbl_caching_systemwidevalues;
                           """;

        await using var connection = new MySqlConnection(_connectionString);
        await using var resultSets = await connection.QueryMultipleAsync(sql);

        var positionPoints = resultSets.Read<AveragePositionPointsEntity>();
        var bidAmountPoints = resultSets.Read<AverageBidAmountPointsEntity>();
        var systemWideValues = resultSets.ReadSingle<SystemWideValuesEntity>();
        var positionPointsList = positionPoints.Select(x => x.ToDomain()).ToList();
        var bidAmountsList = bidAmountPoints.Select(x => x.ToDomain()).ToList();
        return systemWideValues.ToDomain(positionPointsList, bidAmountsList);
    }

    public async Task<SystemWideSettings> GetSystemWideSettings()
    {
        await using var connection = new MySqlConnection(_connectionString);
        var result = await connection.QuerySingleAsync<SystemWideSettingsEntity>("select * from tbl_meta_systemwidesettings;");
        return result.ToDomain();
    }

    public async Task<SiteCounts> GetSiteCounts()
    {
        await using var connection = new MySqlConnection(_connectionString);
        var result = await connection.QuerySingleAsync<SiteCountsEntity>("select * from vw_meta_sitecounts;");
        return result.ToDomain();
    }

    public async Task<IReadOnlyList<SiteAnnouncement>> GetSiteAnnouncements()
    {
        await using var connection = new MySqlConnection(_connectionString);
        var result = await connection.QueryAsync<SiteAnnouncementEntity>("select * from tbl_meta_siteannouncements where IsDeleted = 0 order by PostedAt desc;");
        return result.Select(x => x.ToDomain()).ToList();
    }

    public async Task<SiteAnnouncement?> GetSiteAnnouncement(Guid announcementID)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var result = await connection.QuerySingleOrDefaultAsync<SiteAnnouncementEntity>(
            "select * from tbl_meta_siteannouncements where ID = @announcementID and IsDeleted = 0;", new { announcementID });
        return result?.ToDomain();
    }

    public async Task CreateSiteAnnouncement(SiteAnnouncement announcement)
    {
        const string sql =
            "INSERT INTO tbl_meta_siteannouncements(ID,Title,TitleTag,Body,PostedAt,LinkAddress,LinkLabel) " +
            "VALUES (@ID,@Title,@TitleTag,@Body,@PostedAt,@LinkAddress,@LinkLabel);";

        var entity = new SiteAnnouncementEntity(announcement);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task EditSiteAnnouncement(SiteAnnouncement announcement)
    {
        const string sql =
            "UPDATE tbl_meta_siteannouncements SET Title = @Title, TitleTag = @TitleTag, Body = @Body, PostedAt = @PostedAt, " +
            "LinkAddress = @LinkAddress, LinkLabel = @LinkLabel WHERE ID = @ID;";

        var entity = new SiteAnnouncementEntity(announcement);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task DeleteSiteAnnouncement(Guid announcementID)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_meta_siteannouncements set IsDeleted = 1 where ID = @announcementID;", new { announcementID });
    }

    public async Task SetActionProcessingMode(bool modeOn)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_meta_systemwidesettings set ActionProcessingMode = @modeOn;", new { modeOn });
    }

    public async Task SetWorkerShouldPullNewJobs(bool shouldPull)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_meta_systemwidesettings set WorkerShouldPullNewJobs = @shouldPull;", new { shouldPull });
    }

    public async Task SetEnableAutomatedActionProcessing(bool enable)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_meta_systemwidesettings set EnableAutomatedActionProcessing = @enable;", new { enable });
    }

    public async Task EditPublisher(EditPublisherRequest editValues, LeagueAction leagueAction)
    {
        string sql = "update tbl_league_publisher SET ";
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("publisherID", editValues.Publisher.PublisherID);

        if (editValues.NewPublisherName is not null)
        {
            sql += "PublisherName = @publisherName,";
            parameters.Add("publisherName", editValues.NewPublisherName);
        }
        if (editValues.Budget.HasValue)
        {
            sql += "Budget = @budget,";
            parameters.Add("budget", editValues.Budget.Value);
        }
        if (editValues.WillNotReleaseGamesDropped.HasValue)
        {
            sql += "WillNotReleaseGamesDropped = @willNotReleaseGamesDropped,";
            parameters.Add("willNotReleaseGamesDropped", editValues.WillNotReleaseGamesDropped.Value);
        }
        if (editValues.WillReleaseGamesDropped.HasValue)
        {
            sql += "WillReleaseGamesDropped = @willReleaseGamesDropped,";
            parameters.Add("willReleaseGamesDropped", editValues.WillReleaseGamesDropped.Value);
        }
        if (editValues.UnrestrictedReleaseStatusGamesDropped.HasValue)
        {
            sql += "UnrestrictedReleaseStatusGamesDropped = @unrestrictedReleaseStatusGamesDropped,";
            parameters.Add("unrestrictedReleaseStatusGamesDropped", editValues.UnrestrictedReleaseStatusGamesDropped.Value);
        }
        if (editValues.SuperDropsAvailable.HasValue)
        {
            sql += "SuperDropsAvailable = @superDropsAvailable,";
            parameters.Add("superDropsAvailable", editValues.SuperDropsAvailable.Value);
        }

        sql = sql.TrimEnd(',');
        sql += " WHERE PublisherID = @publisherID";

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(sql, parameters, transaction);
        await AddLeagueAction(leagueAction, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task DeleteLeague(League league)
    {
        string[] deleteStatements =
        [
            "DELETE s FROM tbl_league_draftpickskip s JOIN tbl_league_draft d ON d.DraftID = s.DraftID WHERE d.LeagueID = @leagueID;",
            "DELETE FROM tbl_league_draftpublisher WHERE LeagueID = @leagueID;",
            "DELETE a FROM tbl_league_action a JOIN tbl_league_publisher p ON p.PublisherID = a.PublisherID WHERE p.LeagueID = @leagueID;",
            "DELETE b FROM tbl_league_pickupbid b JOIN tbl_league_publisher p ON p.PublisherID = b.PublisherID WHERE p.LeagueID = @leagueID;",
            "DELETE r FROM tbl_league_droprequest r JOIN tbl_league_publisher p ON p.PublisherID = r.PublisherID WHERE p.LeagueID = @leagueID;",
            "DELETE q FROM tbl_league_publisherqueue q JOIN tbl_league_publisher p ON p.PublisherID = q.PublisherID WHERE p.LeagueID = @leagueID;",
            "DELETE st FROM tbl_league_publisherstatistics st JOIN tbl_league_publisher p ON p.PublisherID = st.PublisherID WHERE p.LeagueID = @leagueID;",
            "DELETE g FROM tbl_league_publishergame g JOIN tbl_league_publisher p ON p.PublisherID = g.PublisherID WHERE p.LeagueID = @leagueID;",
            "DELETE g FROM tbl_league_formerpublishergame g JOIN tbl_league_publisher p ON p.PublisherID = g.PublisherID WHERE p.LeagueID = @leagueID;",
            "DELETE v FROM tbl_league_tradevote v JOIN tbl_league_trade t ON t.TradeID = v.TradeID WHERE t.LeagueID = @leagueID;",
            "DELETE c FROM tbl_league_tradecomponent c JOIN tbl_league_trade t ON t.TradeID = c.TradeID WHERE t.LeagueID = @leagueID;",
            "DELETE FROM tbl_league_trade WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_publisher WHERE LeagueID = @leagueID;",
            "DELETE d FROM tbl_league_managermessagedismissal d JOIN tbl_league_managermessage m ON m.MessageID = d.MessageID WHERE m.LeagueID = @leagueID;",
            "DELETE FROM tbl_league_managermessage WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_manageraction WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_specialauction WHERE LeagueID = @leagueID;",
            "DELETE t FROM tbl_league_slotenforcestag t JOIN tbl_league_slot s ON s.LeagueSlotID = t.LeagueSlotID WHERE s.LeagueID = @leagueID;",
            "DELETE FROM tbl_league_slot WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_draft WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_eligibilityoverride WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_tagoverride WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_yearusestag WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_activeplayer WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_discord_leaguechannel WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_year WHERE LeagueID = @leagueID;",
            "DELETE m FROM tbl_royale_group_member m JOIN tbl_royale_group g ON g.GroupID = m.GroupID WHERE g.LeagueID = @leagueID;",
            "DELETE i FROM tbl_royale_group_invitelink i JOIN tbl_royale_group g ON g.GroupID = i.GroupID WHERE g.LeagueID = @leagueID;",
            "DELETE FROM tbl_royale_group WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_invite WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_invitelink WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_user_followingleague WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league_hasuser WHERE LeagueID = @leagueID;",
            "DELETE FROM tbl_league WHERE LeagueID = @leagueID;"
        ];

        var param = new
        {
            leagueID = league.LeagueID
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        foreach (var statement in deleteStatements)
        {
            await connection.ExecuteAsync(statement, param, transaction);
        }

        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<ActionProcessingSetMetadata>> GetActionProcessingSets()
    {
        const string sql = "select * from tbl_meta_actionprocessingset;";
        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<ActionProcessingSetEntity>(sql);

        var domains = results.Select(x => x.ToDomain()).ToList();
        return domains;
    }

    public async Task SaveProcessedActionResults(FinalizedActionProcessingResults actionProcessingResults)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await CreateProcessSet(actionProcessingResults, connection, transaction);
        await MarkBidStatus(actionProcessingResults.Results.SuccessBids, true, actionProcessingResults.ProcessSetID, connection, transaction);
        await MarkBidStatus(actionProcessingResults.Results.FailedBids, false, actionProcessingResults.ProcessSetID, connection, transaction);

        await MarkDropStatus(actionProcessingResults.Results.SuccessDrops, true, actionProcessingResults.ProcessSetID, connection, transaction);
        await MarkDropStatus(actionProcessingResults.Results.FailedDrops, false, actionProcessingResults.ProcessSetID, connection, transaction);

        await AddLeagueActions(actionProcessingResults.Results.LeagueActions, connection, transaction);
        await UpdatePublisherBudgetsAndDroppedGames(actionProcessingResults.Results.PublisherStateSet.Publishers, connection, transaction);

        var removedPublisherGameIDs = actionProcessingResults.Results.RemovedPublisherGames.Select(x => x.PublisherGameID).ToList();
        await DeletePublisherGames(removedPublisherGameIDs, connection, transaction);
        await AddFormerPublisherGames(actionProcessingResults.Results.RemovedPublisherGames, connection, transaction);
        await AddPublisherGames(actionProcessingResults.Results.AddedPublisherGames, connection, transaction);

        var publisherPairsToAdjust = actionProcessingResults.Results.GetAllAffectedPublisherPairs();
        await MakePublisherGameSlotsConsistent(publisherPairsToAdjust, connection, transaction);
        await MarkSpecialAuctionsFinalized(actionProcessingResults.SpecialAuctionsProcessed, connection, transaction);

        await transaction.CommitAsync();
    }

    private static Task MarkSpecialAuctionsFinalized(IEnumerable<SpecialAuction> specialAuctionsProcessed, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql = "UPDATE tbl_league_specialauction SET Processed = 1 WHERE SpecialAuctionID IN @specialAuctionIDs";
        var paramsObject = new
        {
            specialAuctionIDs = specialAuctionsProcessed.Select(x => x.SpecialAuctionID).ToList()
        };

        return connection.ExecuteAsync(sql, paramsObject, transaction);
    }

    public async Task UpdateSystemWideValues(SystemWideValues systemWideValues)
    {
        const string deleteSQL = "delete from tbl_caching_systemwidevalues;";
        const string deletePositionsSQL = "delete from tbl_caching_averagepositionpoints;";
        const string deleteBidAmountsSQL = "delete from tbl_caching_averagebidamountpoints;";
        const string insertSQL = "INSERT into tbl_caching_systemwidevalues VALUES (@AverageStandardGamePoints,@AveragePickupOnlyStandardGamePoints,@AverageCounterPickPoints);";

        SystemWideValuesEntity entity = new SystemWideValuesEntity(systemWideValues);
        var positionEntities = systemWideValues.AverageStandardGamePointsByPickPosition.Select(x => new AveragePositionPointsEntity(x)).ToList();
        var bidAmountsEntities = systemWideValues.AverageStandardGamePointsByBidAmount.Select(x => new AverageBidAmountPointsEntity(x)).ToList();
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(deleteSQL, transaction: transaction);
        await connection.ExecuteAsync(deletePositionsSQL, transaction: transaction);
        await connection.ExecuteAsync(deleteBidAmountsSQL, transaction: transaction);
        await connection.ExecuteAsync(insertSQL, entity, transaction);
        await connection.BulkInsertAsync(positionEntities, "tbl_caching_averagepositionpoints", 500, transaction);
        await connection.BulkInsertAsync(bidAmountsEntities, "tbl_caching_averagebidamountpoints", 500, transaction);
        await transaction.CommitAsync();
    }

    public async Task UpdateSystemWideValuesForYear(int year, SystemWideValues values, int standardDataPoints, int pickupOnlyDataPoints, int counterPickDataPoints)
    {
        const string deleteSystemWideYearSql = "delete from tbl_caching_systemwidevaluesyear where Year = @year;";
        const string deletePositionsYearSql = "delete from tbl_caching_averagepositionpointsyear where Year = @year;";
        const string deleteBidAmountsYearSql = "delete from tbl_caching_averagebidamountpointsyear where Year = @year;";
        const string insertSystemWideYearSql =
            """
            INSERT into tbl_caching_systemwidevaluesyear
            (Year, AverageStandardGamePoints, StandardGameDataPoints, AveragePickupOnlyStandardGamePoints, PickupOnlyDataPoints, AverageCounterPickPoints, CounterPickDataPoints)
            VALUES (@Year, @AverageStandardGamePoints, @StandardGameDataPoints, @AveragePickupOnlyStandardGamePoints, @PickupOnlyDataPoints, @AverageCounterPickPoints, @CounterPickDataPoints);
            """;

        var yearEntity = new SystemWideValuesYearEntity(year, values.AverageStandardGamePoints, standardDataPoints,
            values.AveragePickupOnlyStandardGamePoints, pickupOnlyDataPoints, values.AverageCounterPickPoints, counterPickDataPoints);
        var positionEntities = values.AverageStandardGamePointsByPickPosition.Select(x => new AveragePositionPointsYearEntity(year, x)).ToList();
        var bidAmountEntities = values.AverageStandardGamePointsByBidAmount.Select(x => new AverageBidAmountPointsYearEntity(year, x)).ToList();

        var queryObject = new { year };
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(deleteSystemWideYearSql, queryObject, transaction);
        await connection.ExecuteAsync(deletePositionsYearSql, queryObject, transaction);
        await connection.ExecuteAsync(deleteBidAmountsYearSql, queryObject, transaction);
        await connection.ExecuteAsync(insertSystemWideYearSql, yearEntity, transaction);
        await connection.BulkInsertAsync(positionEntities, "tbl_caching_averagepositionpointsyear", 500, transaction);
        await connection.BulkInsertAsync(bidAmountEntities, "tbl_caching_averagebidamountpointsyear", 500, transaction);
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<int>> GetCachedSystemWideValueYears()
    {
        const string sql = "select Year from tbl_caching_systemwidevaluesyear;";
        await using var connection = new MySqlConnection(_connectionString);
        var years = await connection.QueryAsync<int>(sql);
        return years.ToList();
    }

    public async Task<SystemWideValues> BuildSystemWideValuesFromYearCache()
    {
        const string sql = """
                           select * from tbl_caching_systemwidevaluesyear;
                           select * from tbl_caching_averagepositionpointsyear;
                           select * from tbl_caching_averagebidamountpointsyear;
                           """;

        await using var connection = new MySqlConnection(_connectionString);
        await using var resultSets = await connection.QueryMultipleAsync(sql);
        var systemWideValuesByYear = (await resultSets.ReadAsync<SystemWideValuesYearEntity>()).ToList();
        var positionPointsByYear = (await resultSets.ReadAsync<AveragePositionPointsYearEntity>()).ToList();
        var bidAmountPointsByYear = (await resultSets.ReadAsync<AverageBidAmountPointsYearEntity>()).ToList();

        var averageStandardPoints = WeightedAverage(systemWideValuesByYear.Select(y => (y.AverageStandardGamePoints, y.StandardGameDataPoints)));
        var averagePickupOnlyStandardPoints = WeightedAverage(systemWideValuesByYear.Select(y => (y.AveragePickupOnlyStandardGamePoints, y.PickupOnlyDataPoints)));
        var averageCounterPickPoints = WeightedAverage(systemWideValuesByYear.Select(y => (y.AverageCounterPickPoints, y.CounterPickDataPoints)));

        var averageStandardGamePointsByPickPosition = positionPointsByYear
            .GroupBy(x => x.PickPosition)
            .Select(g => new AveragePickPositionPoints(g.Key, g.Sum(x => x.DataPoints), WeightedAverage(g.Select(x => (x.AveragePoints, x.DataPoints)))))
            .ToList();
        var averageStandardGamePointsByBidAmount = bidAmountPointsByYear
            .GroupBy(x => x.BidAmount)
            .Select(g => new AverageBidAmountPoints(g.Key, g.Sum(x => x.DataPoints), WeightedAverage(g.Select(x => (x.AveragePoints, x.DataPoints)))))
            .ToList();

        return new SystemWideValues(averageStandardPoints, averagePickupOnlyStandardPoints, averageCounterPickPoints,
            averageStandardGamePointsByPickPosition, averageStandardGamePointsByBidAmount);
    }

    private static decimal WeightedAverage(IEnumerable<(decimal average, int dataPoints)> values)
    {
        var valueList = values.ToList();
        int totalDataPoints = valueList.Sum(x => x.dataPoints);
        if (totalDataPoints == 0)
        {
            return 0m;
        }

        return valueList.Sum(x => x.average * x.dataPoints) / totalDataPoints;
    }

    public async Task SetBidPriorityOrder(IReadOnlyList<KeyValuePair<PickupBid, int>> bidPriorities)
    {
        if (!bidPriorities.Any())
        {
            return;
        }
        int tempPosition = bidPriorities.Max(x => x.Value) + 1;
        var tempEntities = bidPriorities.Select(x => new PickupBidPriorityUpdateEntity(x.Key.BidID, tempPosition++)).ToList();
        var finalEntities = bidPriorities.Select(x => new PickupBidPriorityUpdateEntity(x.Key.BidID, x.Value)).ToList();
        const string sql = "update tbl_league_pickupbid set Priority = @Priority where BidID = @BidID";
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(sql, tempEntities, transaction);
        await connection.ExecuteAsync(sql, finalEntities, transaction);
        await transaction.CommitAsync();
    }

    public async Task CreateDropRequest(DropRequest currentDropRequest)
    {
        var entity = new DropRequestEntity(currentDropRequest);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(
            "insert into tbl_league_droprequest(DropRequestID,PublisherID,MasterGameID,Timestamp,Successful) VALUES " +
            "(@DropRequestID,@PublisherID,@MasterGameID,@Timestamp,@Successful);",
            entity);
    }

    public async Task RemoveDropRequest(DropRequest dropRequest)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("delete from tbl_league_droprequest where DropRequestID = @DropRequestID", new { dropRequest.DropRequestID });
    }

    public async Task<IReadOnlyList<DropRequest>> GetActiveDropRequests(LeagueYear leagueYear, Publisher publisher)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var dropEntities = await connection.QueryAsync<DropRequestEntity>("select * from tbl_league_droprequest where PublisherID = @publisherID and Successful is NULL",
            new { publisherID = publisher.PublisherID });

        List<DropRequest> domainDrops = [];
        foreach (var dropEntity in dropEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(dropEntity.MasterGameID);
            DropRequest domain = dropEntity.ToDomain(publisher, masterGame, leagueYear);
            domainDrops.Add(domain);
        }

        return domainDrops;
    }

    public async Task<IReadOnlyDictionary<LeagueYear, IReadOnlyList<DropRequest>>> GetActiveDropRequests(int year, IReadOnlyList<LeagueYear> allLeagueYears)
    {
        var leagueDictionary = allLeagueYears.ToDictionary(x => x.Key);
        var publisherDictionary = allLeagueYears.SelectMany(x => x.Publishers).ToDictionary(x => x.PublisherID, y => y);

        await using var connection = new MySqlConnection(_connectionString);
        var dropEntities = await connection.QueryAsync<DropRequestEntity>("select * from vw_league_droprequest where Year = @year and Successful is NULL and IsDeleted = 0", new { year });

        Dictionary<LeagueYear, List<DropRequest>> dropRequestsByLeagueYear = allLeagueYears.ToDictionary(x => x, _ => new List<DropRequest>());

        foreach (var dropEntity in dropEntities)
        {
            var masterGame = await _masterGameRepo.GetMasterGameOrThrow(dropEntity.MasterGameID);
            var publisher = publisherDictionary[dropEntity.PublisherID];
            var leagueYear = leagueDictionary[publisher.LeagueYearKey];
            DropRequest domainDrop = dropEntity.ToDomain(publisher, masterGame, leagueYear);
            dropRequestsByLeagueYear[leagueYear].Add(domainDrop);
        }

        return dropRequestsByLeagueYear.SealDictionary();
    }

    private static Task CreateProcessSet(FinalizedActionProcessingResults actionProcessingResults, MySqlConnection connection, MySqlTransaction transaction)
    {
        var entity = new ActionProcessingSetEntity(actionProcessingResults);
        return connection.ExecuteAsync(
            "insert into tbl_meta_actionprocessingset(ProcessSetID,ProcessTime,ProcessName) VALUES " +
            "(@ProcessSetID,@ProcessTime,@ProcessName);", entity, transaction);
    }

    private static Task MarkBidStatus(IEnumerable<IProcessedBid> bids, bool success, Guid processSetID, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql = "update tbl_league_pickupbid SET Successful = @Successful, ProcessSetID = @ProcessSetID, Outcome = @Outcome, ProjectedPointsAtTimeOfBid = @ProjectedPointsAtTimeOfBid where BidID = @BidID;";
        var entities = bids.Select(x => new PickupBidEntity(x, success, processSetID));
        return connection.ExecuteAsync(sql, entities, transaction);
    }

    private static Task MarkDropStatus(IEnumerable<DropRequest> drops, bool success, Guid processSetID, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql = "update tbl_league_droprequest SET Successful = @Successful, ProcessSetID = @ProcessSetID where DropRequestID = @DropRequestID;";
        var entities = drops.Select(x => new DropRequestEntity(x, success, processSetID));
        return connection.ExecuteAsync(sql, entities, transaction);
    }

    private static Task UpdatePublisherBudgetsAndDroppedGames(IEnumerable<Publisher> updatedPublishers, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql = "update tbl_league_publisher SET Budget = @Budget, UnrestrictedReleaseStatusGamesDropped = @UnrestrictedReleaseStatusGamesDropped, " +
                     "WillNotReleaseGamesDropped = @WillNotReleaseGamesDropped, WillReleaseGamesDropped = @WillReleaseGamesDropped where PublisherID = @PublisherID;";
        var entities = updatedPublishers.Select(x => new PublisherEntity(x));
        return connection.ExecuteAsync(sql, entities, transaction);
    }

    private static Task DecrementSuperDropsAvailable(Publisher publisher, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql = "update tbl_league_publisher SET SuperDropsAvailable = SuperDropsAvailable - 1 where PublisherID = @PublisherID;";
        var paramsObject = new
        {
            publisherID = publisher.PublisherID
        };
        return connection.ExecuteAsync(sql, paramsObject, transaction);
    }

    private static Task AddLeagueAction(LeagueAction action, MySqlConnection connection, MySqlTransaction transaction) => AddLeagueActions(new List<LeagueAction>() { action }, connection, transaction);

    private static async Task AddLeagueManagerAction(LeagueManagerAction action, MySqlConnection connection, MySqlTransaction transaction)
    {
        LeagueManagerActionEntity entity = new LeagueManagerActionEntity(action);

        await connection.ExecuteAsync(
            "insert into tbl_league_manageraction(LeagueID,Year,Timestamp,ActionType,Description) VALUES " +
            "(@LeagueID,@Year,@Timestamp,@ActionType,@Description);", entity, transaction);
    }

    private static Task AddLeagueActions(IEnumerable<LeagueAction> actions, MySqlConnection connection, MySqlTransaction transaction)
    {
        var entities = actions.Select(x => new LeagueActionEntity(x));
        return connection.ExecuteAsync(
            "insert into tbl_league_action(PublisherID,Timestamp,ActionType,Description,ManagerAction) VALUES " +
            "(@PublisherID,@Timestamp,@ActionType,@Description,@ManagerAction);", entities, transaction);
    }

    private static Task AddPublisherGames(IEnumerable<PublisherGame> publisherGames, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql =
            "INSERT INTO tbl_league_publishergame (PublisherGameID,PublisherID,GameName,Timestamp,CounterPick,ManualCriticScore,ManualBonusFantasyPoints," +
            "ManualWillNotRelease,FantasyPoints,MasterGameID,LeagueSlotID,PickNumber,OverallPickNumber,DraftID,BidAmount,AcquiredInTradeID) VALUES " +
            "(@PublisherGameID,@PublisherID,@GameName,@Timestamp,@CounterPick,@ManualCriticScore,@ManualBonusFantasyPoints," +
            "@ManualWillNotRelease,@FantasyPoints,@MasterGameID,@LeagueSlotID,@PickNumber,@OverallPickNumber,@DraftID,@BidAmount,@AcquiredInTradeID);";
        var entities = publisherGames.Select(x => new PublisherGameEntity(x));
        return connection.ExecuteAsync(sql, entities, transaction);
    }

    private static Task AddFormerPublisherGames(IEnumerable<FormerPublisherGame> publisherGames, MySqlConnection connection, MySqlTransaction transaction)
    {
        const string sql =
            "insert into tbl_league_formerpublishergame (PublisherGameID,PublisherID,GameName,Timestamp,CounterPick,ManualCriticScore,ManualBonusFantasyPoints," +
            "ManualWillNotRelease,FantasyPoints,MasterGameID,PickNumber,OverallPickNumber,DraftID,BidAmount,AcquiredInTradeID,RemovedTimestamp,RemovedNote) VALUES " +
            "(@PublisherGameID,@PublisherID,@GameName,@Timestamp,@CounterPick,@ManualCriticScore,@ManualBonusFantasyPoints," +
            "@ManualWillNotRelease,@FantasyPoints,@MasterGameID,@PickNumber,@OverallPickNumber,@DraftID,@BidAmount,@AcquiredInTradeID,@RemovedTimestamp,@RemovedNote);";
        var entities = publisherGames.Select(x => new FormerPublisherGameEntity(x));
        return connection.ExecuteAsync(sql, entities, transaction);
    }

    private static Task DeletePublisherGames(IEnumerable<Guid> publisherGameIDs, MySqlConnection connection, MySqlTransaction transaction)
    {
        return connection.ExecuteAsync(
            "delete from tbl_league_publishergame where PublisherGameID in @publisherGameIDs;", new { publisherGameIDs }, transaction);
    }

    public async Task AddPlayerToLeague(League league, FantasyCriticUser user)
    {
        var mostRecentYear = await _combinedDataRepo.GetLeagueYearOrThrow(league.LeagueID, league.Years.Max(x => x.Year));
        bool mostRecentYearNotStarted = !mostRecentYear.IsAnyDraftStarted;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        if (league.ConferenceID.HasValue)
        {
            var conferenceAddObject = new
            {
                conferenceID = league.ConferenceID.Value,
                userID = user.UserID,
                mostRecentYear = mostRecentYear.Year
            };
            await connection.ExecuteAsync("insert ignore into tbl_conference_hasuser(ConferenceID,UserID) VALUES (@conferenceID,@userID);", conferenceAddObject, transaction);
            await connection.ExecuteAsync("insert ignore into tbl_conference_activeplayer(ConferenceID,Year,UserID) VALUES (@conferenceID,@mostRecentYear,@userID);", conferenceAddObject, transaction);
        }

        await AddPlayerToLeagueInternal(league, user.Id, mostRecentYear.Year, mostRecentYearNotStarted, connection, transaction);
        await transaction.CommitAsync();
    }

    private static async Task AddPlayerToLeagueInternal(League league, Guid userIDToAdd, int leagueYear, bool addToActivePlayers, MySqlConnection connection, MySqlTransaction transaction)
    {
        var userAddObject = new
        {
            leagueID = league.LeagueID,
            userID = userIDToAdd,
        };

        await connection.ExecuteAsync("insert into tbl_league_hasuser(LeagueID,UserID) VALUES (@leagueID,@userID);", userAddObject, transaction);
        if (!addToActivePlayers)
        {
            return;
        }
        var userActiveObject = new
        {
            leagueID = league.LeagueID,
            userID = userIDToAdd,
            activeYear = leagueYear
        };
        await connection.ExecuteAsync("insert into tbl_league_activeplayer(LeagueID,Year,UserID) VALUES (@leagueID,@activeYear,@userID);", userActiveObject, transaction);

        if (league.ConferenceID.HasValue)
        {
            var conferenceUserAddObject = new
            {
                conferenceID = league.ConferenceID.Value,
                userID = userIDToAdd,
                activeYear = leagueYear
            };

            await connection.ExecuteAsync("insert ignore into tbl_conference_hasuser(ConferenceID,UserID) VALUES (@conferenceID,@userID);", conferenceUserAddObject, transaction);
            await connection.ExecuteAsync("insert ignore into tbl_conference_activeplayer(ConferenceID,Year,UserID) VALUES (@conferenceID,@activeYear,@userID);", conferenceUserAddObject, transaction);
        }
    }

    private async Task<IReadOnlyList<LeagueYearTagEntity>> GetLeagueYearTagEntities(int year)
    {
        const string sql = "select * from tbl_league_yearusestag where Year = @year;";

        await using var connection = new MySqlConnection(_connectionString);
        IEnumerable<LeagueYearTagEntity> entities = await connection.QueryAsync<LeagueYearTagEntity>(sql, new { year });
        return entities.ToList();
    }

    private async Task<IReadOnlyList<LeagueSlotEntity>> GetLeagueSlotEntities(int year)
    {
        const string sql = "select * from tbl_league_slot where Year = @year;";

        await using var connection = new MySqlConnection(_connectionString);
        IEnumerable<LeagueSlotEntity> entities = await connection.QueryAsync<LeagueSlotEntity>(sql, new { year });
        return entities.ToList();
    }

    private async Task<IReadOnlyList<LeagueSlotEnforcesTagEntity>> GetLeagueSlotTagRequirements(int year)
    {
        const string sql = """
                           select lset.* 
                           from tbl_league_slotenforcestag lset
                           join tbl_league_slot ls on ls.LeagueSlotID = lset.LeagueSlotID
                           where ls.`Year` = @year;
                           """;

        await using var connection = new MySqlConnection(_connectionString);
        IEnumerable<LeagueSlotEnforcesTagEntity> entities = await connection.QueryAsync<LeagueSlotEnforcesTagEntity>(sql, new { year });
        return entities.ToList();
    }


    public async Task PostNewManagerMessage(LeagueYear leagueYear, ManagerMessage message)
    {
        var entity = new ManagerMessageEntity(leagueYear, message);
        const string sql = "INSERT INTO tbl_league_managermessage(MessageID,LeagueID,Year,MessageText,IsPublic,Timestamp,Deleted) VALUES " +
                     "(@MessageID,@LeagueID,@Year,@MessageText,@IsPublic,@Timestamp,0);";

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task<IReadOnlyList<ManagerMessage>> GetManagerMessages(LeagueYear leagueYear)
    {
        const string messageSQL = "select * from tbl_league_managermessage where LeagueID = @leagueID AND Year = @year AND Deleted = 0;";
        var queryObject = new
        {
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year
        };

        const string dismissSQL = "select * from tbl_league_managermessagedismissal where MessageID in @messageIDs;";

        IEnumerable<ManagerMessageEntity> messageEntities;
        IEnumerable<ManagerMessageDismissalEntity> dismissalEntities;
        await using (var connection = new MySqlConnection(_connectionString))
        {
            messageEntities = await connection.QueryAsync<ManagerMessageEntity>(messageSQL, queryObject);

            var messageIDs = messageEntities.Select(x => x.MessageID);
            var dismissQueryObject = new
            {
                messageIDs
            };
            dismissalEntities = await connection.QueryAsync<ManagerMessageDismissalEntity>(dismissSQL, dismissQueryObject);
        }

        List<ManagerMessage> domainMessages = [];
        var dismissalLookup = dismissalEntities.ToLookup(x => x.MessageID);
        foreach (var messageEntity in messageEntities)
        {
            var dismissedUserIDs = dismissalLookup[messageEntity.MessageID].Select(x => x.UserID);
            domainMessages.Add(messageEntity.ToDomain(dismissedUserIDs));
        }

        return domainMessages;
    }

    public async Task<Result> DeleteManagerMessage(LeagueYear leagueYear, Guid messageId)
    {
        const string sql = "UPDATE tbl_league_managermessage SET Deleted = 1 WHERE MessageID = @messageId AND LeagueID = @leagueID AND Year = @year;";
        var paramsObject = new
        {
            messageId,
            leagueID = leagueYear.League.LeagueID,
            year = leagueYear.Year
        };

        await using (var connection = new MySqlConnection(_connectionString))
        {
            var rowsDeleted = await connection.ExecuteAsync(sql, paramsObject);
            if (rowsDeleted != 1)
            {
                return Result.Failure("Invalid request");
            }
        }

        return Result.Success();
    }

    public async Task<Result> DismissManagerMessage(Guid messageId, Guid userId)
    {
        const string sql = "INSERT IGNORE INTO `tbl_league_managermessagedismissal` " +
                     "(`MessageID`, `UserID`) VALUES(@messageId, @userID);";
        await using (var connection = new MySqlConnection(_connectionString))
        {
            var rowsAdded = await connection.ExecuteAsync(sql, new { messageId, userId });
            if (rowsAdded != 1)
            {
                return Result.Failure("Invalid request");
            }
        }

        return Result.Success();
    }

    public async Task FinishYear(SupportedYear supportedYear)
    {
        const string sql = "UPDATE tbl_meta_supportedyear SET Finished = 1 WHERE Year = @year;";

        var finishObject = new
        {
            year = supportedYear.Year
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(sql, finishObject);
        _supportedYearCache = null;
    }

    public async Task OpenYearForPlay(SupportedYear supportedYear)
    {
        const string sql = "UPDATE tbl_meta_supportedyear SET OpenForPlay = 1 WHERE Year = @year;";

        var openObject = new
        {
            year = supportedYear.Year
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(sql, openObject);
        _supportedYearCache = null;
    }

    private async Task<IPublisherGame?> GetConditionalDropPublisherGame(PickupBidEntity bidEntity, int year,
        ILookup<(Guid PublisherID, Guid MasterGameID), PublisherGame> publisherGameLookup,
        ILookup<(Guid PublisherID, Guid MasterGameID), FormerPublisherGame> formerPublisherGameLookup)
    {
        if (!bidEntity.ConditionalDropMasterGameID.HasValue)
        {
            return null;
        }

        var currentPublisherGames = publisherGameLookup[(bidEntity.PublisherID, bidEntity.ConditionalDropMasterGameID.Value)].Where(x => x.CounterPick == bidEntity.CounterPick).ToList();
        if (currentPublisherGames.Any())
        {
            return currentPublisherGames.WhereMax(x => x.Timestamp).First();
        }

        var formerPublisherGames = formerPublisherGameLookup[(bidEntity.PublisherID, bidEntity.ConditionalDropMasterGameID.Value)].Where(x => x.CounterPick == bidEntity.CounterPick).ToList();
        if (formerPublisherGames.Any())
        {
            return formerPublisherGames.WhereMax(x => x.Timestamp).First();
        }

        var conditionalDropGame = await _masterGameRepo.GetMasterGameYearOrThrow(bidEntity.ConditionalDropMasterGameID.Value, year);
        return DomainConversionUtilities.GetMissingConditionalDropGame(bidEntity, conditionalDropGame);
    }

    public async Task<IReadOnlyList<SingleGameNews>> GetMyGameNews(FantasyCriticUser user)
    {
        const string sql =
            """
            SELECT tbl_league_publishergame.MasterGameId, tbl_league_publishergame.CounterPick, tbl_league.LeagueID, 
            tbl_league.LeagueName, tbl_league_year.LeagueYearName, tbl_league_publisher.Year, tbl_league_publisher.PublisherID, tbl_league_publisher.PublisherName
            FROM tbl_league_publishergame
            JOIN tbl_league_publisher ON tbl_league_publisher.PublisherID = tbl_league_publishergame.PublisherID
            JOIN tbl_league ON tbl_league.LeagueID = tbl_league_publisher.LeagueID
            JOIN tbl_league_year ON tbl_league_year.LeagueID = tbl_league_publisher.LeagueID AND tbl_league_year.Year = tbl_league_publisher.Year
            WHERE tbl_league_publishergame.MasterGameID is not null 
                AND tbl_league.TestLeague = 0
                AND tbl_league_publisher.UserID = @userID AND tbl_league_publisher.Year IN (SELECT YEAR FROM tbl_meta_supportedyear WHERE OpenForPlay = 1 AND Finished = 0);
            """;

        await using var connection = new MySqlConnection(_connectionString);
        var entities = await connection.QueryAsync<MyGameNewsEntity>(sql, new
        {
            userID = user.UserID
        });

        var supportedYears = await GetSupportedYears();
        var activeAndNotFinishedYears = supportedYears.Where(x => x.OpenForPlay && !x.Finished).ToList();

        var masterGameYears = new Dictionary<MasterGameYearKey, MasterGameYear>();
        foreach (var year in activeAndNotFinishedYears)
        {
            var masterGameYearsForSingleYear = await _masterGameRepo.GetMasterGameYears(year.Year);
            foreach (var masterGameYear in masterGameYearsForSingleYear)
            {
                masterGameYears.Add(masterGameYear.Key, masterGameYear);
            }
        }

        var domains = MyGameNewsEntity.BuildMyGameNewsFromEntities(entities, masterGameYears);
        return domains;
    }

    public async Task<bool> HasUnfinishedDraft(Guid leagueID, int year)
    {
        const string sql = "SELECT COUNT(*) FROM tbl_league_draft WHERE LeagueID = @leagueID AND Year = @year AND PlayStatus <> 'DraftFinal';";

        await using var connection = new MySqlConnection(_connectionString);
        var count = await connection.ExecuteScalarAsync<int>(sql, new { leagueID, year });
        return count > 0;
    }

    public async Task SetUnderReview(LeagueYear leagueYear, bool underReview, LeagueManagerAction action)
    {
        const string sql = "UPDATE tbl_league_year SET UnderReview = @UnderReview WHERE LeagueID = @LeagueID AND Year = @Year;";
        var param = new
        {
            LeagueID = leagueYear.Key.LeagueID,
            Year = leagueYear.Key.Year,
            UnderReview = underReview
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await AddLeagueManagerAction(action, connection, transaction);
        await connection.ExecuteAsync(sql, param, transaction);
        await transaction.CommitAsync();
    }
}
