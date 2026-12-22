using FantasyCritic.Lib;
using FantasyCritic.Lib.DependencyInjection;
using FantasyCritic.Lib.Domain.Conferences;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Interfaces;
using FantasyCritic.Lib.SharedSerialization.Database;
using FantasyCritic.MySQL.Entities;
using FantasyCritic.MySQL.Entities.Conferences;
using Serilog;

namespace FantasyCritic.MySQL;

public class MySQLConferenceRepo : IConferenceRepo
{
    private static readonly ILogger _logger = Log.ForContext<MySQLConferenceRepo>();

    private readonly string _connectionString;
    private readonly MySQLFantasyCriticRepo _fantasyCriticRepo;
    private readonly IReadOnlyFantasyCriticUserStore _userStore;
    private readonly ICombinedDataRepo _combinedDataRepo;

    public MySQLConferenceRepo(RepositoryConfiguration configuration, IReadOnlyFantasyCriticUserStore userStore, IMasterGameRepo masterGameRepo, ICombinedDataRepo combinedDataRepo)
    {
        _connectionString = configuration.ConnectionString;
        _fantasyCriticRepo = new MySQLFantasyCriticRepo(configuration, userStore, masterGameRepo, combinedDataRepo);
        _userStore = userStore;
        _combinedDataRepo = combinedDataRepo;
    }

    public async Task<IReadOnlyList<MinimalConference>> GetConferencesForUser(FantasyCriticUser user)
    {
        const string conferenceSQL =
        """
            SELECT 
            c.ConferenceID, 
            c.ConferenceName, 
            c.CustomRulesConference, 
            u.UserID as ConferenceManagerID, 
            u.DisplayName as ConferenceManagerDisplayName
            FROM 
                tbl_conference c
            JOIN 
                tbl_conference_hasuser chu ON c.ConferenceID = chu.ConferenceID
            JOIN 
                tbl_user u ON c.ConferenceManager = u.UserID
            WHERE 
                chu.UserID = @userID AND c.IsDeleted = 0;
        
            SELECT 
            cy.ConferenceID, 
            cy.Year
            FROM 
            tbl_conference_year cy
            JOIN 
            tbl_conference_hasuser chu ON cy.ConferenceID = chu.ConferenceID
            WHERE 
            chu.UserID = @userID;
        """;

        var queryObject = new
        {
            userID = user.Id
        };

        await using var connection = new MySqlConnection(_connectionString);

        var resultSets = await connection.QueryMultipleAsync(conferenceSQL, queryObject);
        var conferenceEntities = await resultSets.ReadAsync<MyConferenceEntity>();
        var yearEntities = await resultSets.ReadAsync<ConferenceIDYearEntity>();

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

        var domainObjects = conferenceEntities
            .Select(conference => conference.ToDomain(conferenceDictionary.GetValueOrDefault(conference.ConferenceID, [])))
            .ToList();
        return domainObjects;
    }

    public async Task CreateConference(Conference conference, League primaryLeague, int year, LeagueOptions options, IReadOnlyList<LeagueDraft> drafts)
    {
        ConferenceEntity conferenceEntity = new ConferenceEntity(conference);
        ConferenceYearEntity conferenceYearEntity = new ConferenceYearEntity(conference, year);

        const string createConferenceSQL =
            """
            insert into tbl_conference(ConferenceID,ConferenceName,ConferenceManager,PrimaryLeagueID,CustomRulesConference) VALUES
            (@ConferenceID,@ConferenceName,@ConferenceManager,@PrimaryLeagueID,@CustomRulesConference);
            """;
        const string createConferenceYearSQL =
            """
            insert into tbl_conference_year(ConferenceID,Year) VALUES
            (@ConferenceID,@Year)
            """;
        const string setConferenceIDSQL =
            """
            update tbl_league set ConferenceID = @conferenceID where LeagueID = @leagueID;
            """;

        var setConferenceIDParameters = new { conferenceID = conference.ConferenceID, leagueID = primaryLeague.LeagueID };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await _fantasyCriticRepo.CreateLeagueInTransaction(primaryLeague, year, options, drafts, true, connection, transaction);
        await connection.ExecuteAsync(createConferenceSQL, conferenceEntity, transaction);
        await connection.ExecuteAsync(setConferenceIDSQL, setConferenceIDParameters, transaction);
        await connection.ExecuteAsync(createConferenceYearSQL, conferenceYearEntity, transaction);
        await AddPlayerToConferenceInternal(conference, conference.ConferenceManager, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task AddLeagueToConference(Conference conference, int year, LeagueOptions options, League newLeague, IReadOnlyList<LeagueDraft> drafts)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await _fantasyCriticRepo.CreateLeagueInTransaction(newLeague, year, options, drafts, true, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task<Result> AddNewConferenceYear(Conference conference, int year)
    {
        var previousYear = conference.Years.Where(x => x.Year < year).MaxBy(x => x.Year)?.Year;
        if (!previousYear.HasValue)
        {
            return Result.Failure("Conference has no previous years.");
        }

        var previousConferenceYear = await _combinedDataRepo.GetConferenceYearData(conference.ConferenceID, previousYear.Value);
        if (previousConferenceYear is null)
        {
            return Result.Failure("Cannot find previous conference year.");
        }

        var primaryLeaguePreviousLeagueYear = await _combinedDataRepo.GetLeagueYear(conference.PrimaryLeagueID, previousYear.Value);
        if (primaryLeaguePreviousLeagueYear is null)
        {
            return Result.Failure("Cannot find previous league year for primary league.");
        }

        ConferenceYearEntity conferenceYearEntity = new ConferenceYearEntity(conference, year);

        var newActivePlayersToAdd = previousConferenceYear.PlayersInConference
            .Where(x => x.YearsActiveIn.Contains(previousConferenceYear.ConferenceYear.Year)).Select(x => x.User)
            .Select(x => new ConferenceActivePlayerEntity()
            {
                UserID = x.UserID,
                ConferenceID = conference.ConferenceID,
                Year = year
            })
            .ToList();
        var mostRecentActivePrimaryLeaguePlayers = primaryLeaguePreviousLeagueYear.Publishers.Where(x => x.User is not null).Select(x => x.User!).ToList();

        const string createConferenceYearSQL =
            """
            insert into tbl_conference_year(ConferenceID,Year) VALUES
            (@ConferenceID,@Year)
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(createConferenceYearSQL, conferenceYearEntity, transaction);
        await connection.BulkInsertAsync(newActivePlayersToAdd, "tbl_conference_activeplayer", 500, transaction, insertIgnore: true);
        var clonedDrafts = primaryLeaguePreviousLeagueYear.Drafts
            .Select(d => new LeagueDraft(Guid.NewGuid(), new LeagueYearKey(primaryLeaguePreviousLeagueYear.League.LeagueID, year),
                d.DraftNumber, d.Name, null,
                d.GamesToDraft, d.CounterPicksToDraft, d.CounterPicksMustBeFromThisDraft,
                d.StandardGameDraftOrderMode, d.CounterPickDraftOrderMode,
                false, PlayStatus.NotStartedDraft, new List<PublisherDraftInfo>(), null))
            .ToList();
        var newOptions = primaryLeaguePreviousLeagueYear.Options.CopyForNewLeagueYear(year);
        await _fantasyCriticRepo.AddNewLeagueYearInTransaction(primaryLeaguePreviousLeagueYear.League, year, newOptions, mostRecentActivePrimaryLeaguePlayers, clonedDrafts, null, connection, transaction);
        await transaction.CommitAsync();
        return Result.Success();
    }

    public async Task AddNewConferenceYear(Conference conference, int year, IReadOnlyList<MinimalFantasyCriticUser> activeConferencePlayers,
        League primaryLeague, LeagueOptions options, IReadOnlyList<FantasyCriticUser> activePrimaryLeaguePlayers, IReadOnlyList<LeagueDraft> drafts, string? leagueYearName)
    {
        ConferenceYearEntity conferenceYearEntity = new ConferenceYearEntity(conference, year);
        var activePlayerEntities = activeConferencePlayers
            .Select(x => new ConferenceActivePlayerEntity()
            {
                UserID = x.UserID,
                ConferenceID = conference.ConferenceID,
                Year = year
            })
            .ToList();

        const string createConferenceYearSQL =
            """
            insert into tbl_conference_year(ConferenceID,Year) VALUES
            (@ConferenceID,@Year)
            """;

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(createConferenceYearSQL, conferenceYearEntity, transaction);
        await connection.BulkInsertAsync(activePlayerEntities, "tbl_conference_activeplayer", 500, transaction, insertIgnore: true);
        await _fantasyCriticRepo.AddNewLeagueYearInTransaction(primaryLeague, year, options, activePrimaryLeaguePlayers, drafts, leagueYearName, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task SetPlayerActiveStatus(ConferenceYear conferenceYear, IReadOnlyDictionary<MinimalFantasyCriticUser, bool> usersToChange)
    {
        const string deleteActiveUserSQL = "delete from tbl_conference_activeplayer where ConferenceID = @conferenceID and Year = @year and UserID = @userID;";
        const string insertSQL = "insert into tbl_conference_activeplayer(ConferenceID,Year,UserID) VALUES (@conferenceID,@year,@userID);";

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        foreach (var userToChange in usersToChange)
        {
            var paramsObject = new
            {
                conferenceID = conferenceYear.Conference.ConferenceID,
                userID = userToChange.Key.UserID,
                conferenceYear.Year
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


    private static async Task AddPlayerToConferenceInternal(Conference conference, IMinimalFantasyCriticUser user, MySqlConnection connection, MySqlTransaction transaction)
    {
        var mostRecentYear = conference.Years.MaxBy(x => x.Year)!.Year;
        var userAddObject = new
        {
            conferenceID = conference.ConferenceID,
            userID = user.UserID,
            mostRecentYear
        };

        await connection.ExecuteAsync("insert into tbl_conference_hasuser(ConferenceID,UserID) VALUES (@conferenceID,@userID);", userAddObject, transaction);
        await connection.ExecuteAsync("insert into tbl_conference_activeplayer(ConferenceID,Year,UserID) VALUES (@conferenceID,@mostRecentYear,@userID);", userAddObject, transaction);
    }

    public async Task<Conference?> GetConference(Guid conferenceID)
    {
        const string conferenceSQL = """
                                     select tbl_conference.*, 
                                     tbl_user.DisplayName as ConferenceManagerDisplayName,
                                     tbl_user.EmailAddress as ConferenceManagerEmailAddress
                                     from tbl_conference 
                                     join tbl_user on tbl_conference.ConferenceManager = tbl_user.UserID
                                     where ConferenceID = @conferenceID and tbl_conference.IsDeleted = 0;
                                     """;
        var queryObject = new
        {
            conferenceID
        };

        await using var connection = new MySqlConnection(_connectionString);

        ConferenceEntity? conferenceEntity = await connection.QuerySingleOrDefaultAsync<ConferenceEntity?>(conferenceSQL, queryObject);
        if (conferenceEntity is null)
        {
            return null;
        }

        const string conferenceYearSQL = """
                                         SELECT 
                                             cy.Year,
                                             sy.Finished AS SupportedYearIsFinished,
                                             CASE 
                                                 WHEN SUM(CASE WHEN ld.PlayStatus <> 'NotStartedDraft' THEN 1 ELSE 0 END) > 0
                                                     THEN 1
                                                     ELSE 0
                                             END AS AtLeastOneDraftStarted
                                         FROM tbl_conference_year cy
                                         JOIN tbl_meta_supportedyear sy 
                                             ON sy.Year = cy.Year
                                         JOIN tbl_league l
                                             ON l.ConferenceID = cy.ConferenceID
                                         LEFT JOIN tbl_league_draft ld
                                             ON ld.LeagueID = l.LeagueID
                                             AND ld.Year = cy.Year
                                         WHERE cy.ConferenceID = @conferenceID
                                         GROUP BY cy.Year, sy.Finished;
                                         """;
        IEnumerable<ConferenceYearKeyWithDetailsEntity> years = await connection.QueryAsync<ConferenceYearKeyWithDetailsEntity>(conferenceYearSQL, queryObject);

        const string leaguesInConferenceSQL = "select LeagueID from tbl_league where ConferenceID = @conferenceID";
        IEnumerable<Guid> leagueIDs = await connection.QueryAsync<Guid>(leaguesInConferenceSQL, queryObject);

        var conferenceYearInfos = years.Select(x => new MinimalConferenceYearInfo(x.Year, x.SupportedYearIsFinished, x.AtLeastOneDraftIsStarted));
        Conference conference = conferenceEntity.ToDomain(conferenceYearInfos, leagueIDs);
        return conference;
    }

    public async Task<ConferenceYear?> GetConferenceYear(Guid conferenceID, int year)
    {
        var conference = await GetConference(conferenceID);
        if (conference is null)
        {
            return null;
        }

        const string conferenceYearSQL = "select * from tbl_conference_year where ConferenceID = @conferenceID and Year = @year;";
        var queryObject = new
        {
            conferenceID,
            year
        };

        await using var connection = new MySqlConnection(_connectionString);
        ConferenceYearEntity? conferenceYearEntity = await connection.QuerySingleOrDefaultAsync<ConferenceYearEntity?>(conferenceYearSQL, queryObject);
        if (conferenceYearEntity is null)
        {
            return null;
        }

        var supportedYear = await _fantasyCriticRepo.GetSupportedYear(year);
        ConferenceYear conferenceYear = conferenceYearEntity.ToDomain(conference, supportedYear);
        return conferenceYear;
    }

    public async Task<IReadOnlyList<FantasyCriticUser>> GetUsersInConference(Conference conference)
    {
        const string userSQL = "select tbl_user.* from tbl_user join tbl_conference_hasuser on tbl_conference_hasuser.UserID = tbl_user.UserID where ConferenceID = @conferenceID;";
        var queryObject = new
        {
            conferenceID = conference.ConferenceID
        };

        await using var connection = new MySqlConnection(_connectionString);

        var userEntities = (await connection.QueryAsync<FantasyCriticUserEntity>(userSQL, queryObject)).ToList();
        return userEntities.Select(x => x.ToDomain()).ToList();
    }

    public async Task<IReadOnlyList<ConferencePlayer>> GetPlayersInConference(Conference conference)
    {
        const string leagueManagerSQL = "select LeagueID, LeagueManager from tbl_league where ConferenceID = @conferenceID;";
        const string leagueUserSQL = """
                                     select tbl_league_hasuser.LeagueID, tbl_league_hasuser.UserID
                                     from tbl_league_hasuser join tbl_league on tbl_league_hasuser.LeagueID = tbl_league.LeagueID
                                     where tbl_league.ConferenceID = @conferenceID;
                                     """;
        const string activeLeaguePlayerSQL = """
                                       SELECT tbl_league_activeplayer.LeagueID, tbl_league_activeplayer.Year, tbl_league_activeplayer.UserID FROM tbl_league_activeplayer
                                       JOIN tbl_league ON tbl_league_activeplayer.LeagueID = tbl_league.LeagueID
                                       WHERE tbl_league.ConferenceID = @conferenceID;
                                       """;
        const string activeConferencePlayerSQL = """
                                                 SELECT tbl_conference_activeplayer.ConferenceID, tbl_conference_activeplayer.Year, tbl_conference_activeplayer.UserID FROM tbl_conference_activeplayer
                                                 WHERE tbl_conference_activeplayer.ConferenceID = @conferenceID;
                                                 """;

        var queryObject = new
        {
            conferenceID = conference.ConferenceID
        };

        var usersInConference = await GetUsersInConference(conference);

        await using var connection = new MySqlConnection(_connectionString);
        var leagueManagers = await connection.QueryAsync<LeagueManagerEntity>(leagueManagerSQL, queryObject);
        var leagueUsers = await connection.QueryAsync<LeagueUserEntity>(leagueUserSQL, queryObject);
        var leagueActivePlayers = await connection.QueryAsync<LeagueActivePlayerEntity>(activeLeaguePlayerSQL, queryObject);
        var conferenceActivePlayers = await connection.QueryAsync<ConferenceActivePlayerEntity>(activeConferencePlayerSQL, queryObject);

        var leagueManagerLookup = leagueManagers.ToLookup(x => x.LeagueManager);
        var leagueUserLookup = leagueUsers.ToLookup(x => x.UserID);
        var leagueActivePlayerLookup = leagueActivePlayers.ToLookup(x => x.UserID);
        var conferenceActivePlayerLookup = conferenceActivePlayers.ToLookup(x => x.UserID);

        List<ConferencePlayer> conferencePlayers = [];
        foreach (var user in usersInConference)
        {
            var leaguesManaged = leagueManagerLookup[user.Id].Select(x => x.LeagueID).ToHashSet();
            var leaguesIn = leagueUserLookup[user.Id].Select(x => x.LeagueID).ToHashSet();
            var leagueYearsActiveIn = leagueActivePlayerLookup[user.Id].Select(x => new LeagueYearKey(x.LeagueID, x.Year)).ToHashSet();
            var conferenceYearsActiveIn = conferenceActivePlayerLookup[user.Id].Select(x => x.Year).ToHashSet();
            var player = new ConferencePlayer(user.ToMinimal(), leaguesIn, leaguesManaged, conferenceYearsActiveIn, leagueYearsActiveIn);
            conferencePlayers.Add(player);
        }

        return conferencePlayers;
    }

    public async Task RemovePlayerFromConference(Conference conference, FantasyCriticUser removeUser)
    {
        const string removeFromActivePlayerSQL = """
                                               delete from tbl_conference_activeplayer
                                               where ConferenceID = @conferenceID and UserID = @userID;
                                               """;

        const string removeFromConferenceSQL = """
                           delete from tbl_conference_hasuser
                           where ConferenceID = @conferenceID and UserID = @userID;
                           """;

        var deleteParam = new
        {
            conferenceID = conference.ConferenceID,
            userID = removeUser.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(removeFromActivePlayerSQL, deleteParam, transaction: transaction);
        await connection.ExecuteAsync(removeFromConferenceSQL, deleteParam, transaction: transaction);
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<ConferenceLeague>> GetLeaguesInConference(Conference conference)
    {
        const string leagueSQL = "select LeagueID, LeagueName, LeagueManager from tbl_league where ConferenceID = @conferenceID;";
        var queryObject = new
        {
            conferenceID = conference.ConferenceID
        };

        await using var connection = new MySqlConnection(_connectionString);
        var leagueEntities = (await connection.QueryAsync<ConferenceLeagueEntity>(leagueSQL, queryObject)).ToList();

        var leagueManagerIDs = leagueEntities.Select(x => x.LeagueManager).ToList();
        var leagueManagers = await _userStore.GetUsers(leagueManagerIDs);
        var leagueManagerDictionary = leagueManagers.ToDictionary(x => x.Id);

        List<ConferenceLeague> leaguesInConference = [];
        foreach (var leagueEntity in leagueEntities)
        {
            var leagueManager = leagueManagerDictionary[leagueEntity.LeagueManager];
            ConferenceLeague conferenceLeague = leagueEntity.ToDomain(leagueManager);
            leaguesInConference.Add(conferenceLeague);
        }

        return leaguesInConference;
    }

    public async Task<IReadOnlyList<ConferenceLeagueYear>> GetLeagueYearsInConferenceYear(ConferenceYear conferenceYear)
    {
        const string leagueYearSQL = """
                                     SELECT
                                     tbl_league.LeagueID, tbl_league.LeagueName, tbl_league.LeagueManager,
                                     tbl_user.DisplayName AS LeagueManagerDisplayName, tbl_user.EmailAddress AS LeagueManagerEmailAddress,
                                     tbl_league_year.Year,
                                     ld1.PlayStatus <> 'NotStartedDraft' AS DraftStarted,
                                     NOT EXISTS (
                                         SELECT 1 FROM tbl_league_draft ld2
                                         WHERE ld2.LeagueID = tbl_league_year.LeagueID
                                           AND ld2.Year = tbl_league_year.Year
                                           AND ld2.PlayStatus <> 'DraftFinal'
                                     ) AS DraftFinished,
                                     (SELECT ld3.DraftNumber FROM tbl_league_draft ld3
                                      WHERE ld3.LeagueID = tbl_league_year.LeagueID
                                        AND ld3.Year = tbl_league_year.Year
                                        AND ld3.PlayStatus IN ('Drafting', 'DraftPaused')
                                      ORDER BY ld3.DraftNumber
                                      LIMIT 1) AS ActiveDraftNumber,
                                     ConferenceLocked
                                     FROM tbl_league_year
                                     JOIN tbl_league ON tbl_league.LeagueID = tbl_league_year.LeagueID
                                     JOIN tbl_user ON tbl_league.LeagueManager = tbl_user.UserID
                                     JOIN tbl_league_draft ld1 ON ld1.LeagueID = tbl_league_year.LeagueID
                                         AND ld1.Year = tbl_league_year.Year AND ld1.DraftNumber = 1
                                     WHERE tbl_league.ConferenceID = @conferenceID AND tbl_league_year.Year = @year;
                                     """;
        var queryObject = new
        {
            conferenceID = conferenceYear.Conference.ConferenceID,
            year = conferenceYear.Year
        };

        await using var connection = new MySqlConnection(_connectionString);
        var leagueYearEntities = (await connection.QueryAsync<ConferenceLeagueYearEntity>(leagueYearSQL, queryObject)).ToList();
        return leagueYearEntities.Select(leagueYearEntity => leagueYearEntity.ToDomain()).ToList();
    }

    public async Task EditConference(Conference conference, string newConferenceName, bool newCustomRulesConference)
    {
        const string conferenceSQL = "update tbl_conference set ConferenceName = @conferenceName, CustomRulesConference = @customRulesConference where ConferenceID = @conferenceID;";
        const string leagueSQL = "update tbl_league set CustomRulesLeague = @customRulesConference where ConferenceID = @conferenceID;";
        var queryObject = new
        {
            conferenceID = conference.ConferenceID,
            conferenceName = newConferenceName,
            customRulesConference = newCustomRulesConference
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(conferenceSQL, queryObject, transaction);
        await connection.ExecuteAsync(leagueSQL, queryObject, transaction);
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<ConferenceInviteLink>> GetInviteLinks(Conference conference)
    {
        var query = new
        {
            conferenceID = conference.ConferenceID
        };

        await using var connection = new MySqlConnection(_connectionString);
        var results = await connection.QueryAsync<ConferenceInviteLinkEntity>("select * from tbl_conference_invitelink where ConferenceID = @conferenceID;", query);

        var inviteLinks = results.Select(x => x.ToDomain(conference)).ToList();
        return inviteLinks;
    }

    public async Task SaveInviteLink(ConferenceInviteLink inviteLink)
    {
        const string sql = """
                           insert into tbl_conference_invitelink(InviteID,ConferenceID,InviteCode,Active) VALUES 
                           (@InviteID,@ConferenceID,@InviteCode,@Active);
                           """;
        ConferenceInviteLinkEntity entity = new ConferenceInviteLinkEntity(inviteLink);

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task DeactivateInviteLink(ConferenceInviteLink inviteLink)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync("update tbl_conference_invitelink SET Active = 0 where InviteID = @inviteID;", new { inviteID = inviteLink.InviteID });
    }

    public async Task<ConferenceInviteLink?> GetInviteLinkByInviteCode(Guid inviteCode)
    {
        await using var connection = new MySqlConnection(_connectionString);
        var result = await connection.QuerySingleOrDefaultAsync<ConferenceInviteLinkEntity>("select * from tbl_conference_invitelink where InviteCode = @inviteCode and Active = 1;", new { inviteCode });

        if (result is null)
        {
            return null;
        }

        var conference = await this.GetConferenceOrThrow(result.ConferenceID);
        return result.ToDomain(conference);
    }

    public async Task AddPlayerToConference(Conference conference, FantasyCriticUser inviteUser)
    {
        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await AddPlayerToConferenceInternal(conference, inviteUser, connection, transaction);
        await transaction.CommitAsync();
    }

    public async Task TransferConferenceManager(Conference conference, FantasyCriticUser newManager)
    {
        const string sql = "UPDATE tbl_conference SET ConferenceManager = @newManagerUserID WHERE ConferenceID = @conferenceID;";

        var transferObject = new
        {
            conferenceID = conference.ConferenceID,
            newManagerUserID = newManager.Id
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(sql, transferObject);
    }

    public async Task SetConferenceLeagueLockStatus(LeagueYear leagueYear, bool locked)
    {
        const string sql = "UPDATE tbl_league_year SET ConferenceLocked = @locked WHERE LeagueID = @leagueID AND Year = @year;";

        var param = new
        {
            leagueID = leagueYear.Key.LeagueID,
            year = leagueYear.Year,
            locked
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await connection.ExecuteAsync(sql, param);
    }

    public async Task<Result> AssignLeaguePlayers(ConferenceYear conferenceYear, IReadOnlyList<ConferenceLeague> conferenceLeagues, IReadOnlyDictionary<ConferenceLeague, IReadOnlyList<FantasyCriticUser>> userAssignments)
    {
        const string currentLeagueUserSQL = """
                                            select tbl_league_hasuser.LeagueID, tbl_league_hasuser.UserID
                                            from tbl_league_hasuser 
                                            join tbl_league on tbl_league_hasuser.LeagueID = tbl_league.LeagueID
                                            where tbl_league.ConferenceID = @conferenceID;
                                            """;

        const string publisherEntitiesSQL = """
                                            SELECT p.PublisherID, p.LeagueID, p.Year, p.UserID
                                            FROM tbl_league_publisher p
                                            JOIN tbl_league l ON p.LeagueID = l.LeagueID
                                            WHERE l.ConferenceID = @conferenceID AND p.Year = @year;
                                            """;

        const string conferenceDraftsSQL = """
                                           SELECT ld.DraftID, ld.LeagueID, ld.Year, ld.DraftNumber
                                           FROM tbl_league_draft ld
                                           JOIN tbl_league l ON ld.LeagueID = l.LeagueID
                                           WHERE l.ConferenceID = @conferenceID AND ld.Year = @year;
                                           """;

        const string conferenceDraftPositionsSQL = """
                                                   SELECT dp.DraftID, dp.PublisherID, dp.DraftPosition
                                                   FROM tbl_league_draftpublisher dp
                                                   JOIN tbl_league_draft ld ON dp.DraftID = ld.DraftID
                                                   JOIN tbl_league l ON ld.LeagueID = l.LeagueID
                                                   WHERE l.ConferenceID = @conferenceID AND ld.Year = @year;
                                                   """;

        const string activePlayersSQL = """
                                            select tbl_league_activeplayer.LeagueID, tbl_league_activeplayer.UserID, tbl_league_activeplayer.Year
                                            from tbl_league_activeplayer
                                            join tbl_league on tbl_league_activeplayer.LeagueID = tbl_league.LeagueID
                                            where tbl_league.ConferenceID = @conferenceID AND tbl_league_activeplayer.Year = @year;
                                            """;

        const string publisherUpdateSQL = "UPDATE tbl_league_publisher SET LeagueID = @LeagueID WHERE PublisherID = @PublisherID;";
        const string deleteExistingLeagueUserSQL = "delete from tbl_league_hasuser where LeagueID = @LeagueID AND UserID = @UserID;";
        const string deleteExistingLeagueYearActivePlayerSQL = "delete from tbl_league_activeplayer where LeagueID = @LeagueID AND Year = @Year AND UserID = @UserID;";
        // Clears and re-inserts positions for all affected drafts in a league year.
        const string clearDraftPositionsSQL = "DELETE FROM tbl_league_draftpublisher WHERE DraftID = @draftID;";
        const string insertDraftPositionSQL = "INSERT INTO tbl_league_draftpublisher (LeagueID, Year, DraftID, PublisherID, DraftPosition) VALUES (@LeagueID, @Year, @DraftID, @PublisherID, @DraftPosition);";

        var conferenceParam = new
        {
            conferenceID = conferenceYear.Conference.ConferenceID,
            year = conferenceYear.Year
        };

        await using var connection = new MySqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var leagueHasPlayerInPreviousYear = new Dictionary<ConferenceLeague, HashSet<FantasyCriticUser>>();
        var previousYears = conferenceYear.Conference.Years.Where(x => x.Year < conferenceYear.Year).ToList();
        foreach (var previousYear in previousYears)
        {
            var previousConferenceYear = await GetConferenceYear(conferenceYear.Conference.ConferenceID, previousYear.Year);
            var leaguesInConferenceYear = await GetLeagueYearsInConferenceYear(previousConferenceYear!);
            foreach (var conferenceLeagueYear in leaguesInConferenceYear)
            {
                if (!leagueHasPlayerInPreviousYear.ContainsKey(conferenceLeagueYear.League))
                {
                    leagueHasPlayerInPreviousYear.Add(conferenceLeagueYear.League, []);
                }

                var fullLeagueYear = await _combinedDataRepo.GetLeagueYear(conferenceLeagueYear.League.LeagueID, conferenceLeagueYear.Year);
                foreach (var publisher in fullLeagueYear!.Publishers)
                {
                    if (publisher.User is null)
                    {
                        continue;
                    }

                    leagueHasPlayerInPreviousYear[conferenceLeagueYear.League].Add(publisher.User);
                }
            }
        }

        var leagueYearsInConferenceYear = await GetLeagueYearsInConferenceYear(conferenceYear);
        var lockedLeagueYears = leagueYearsInConferenceYear.Where(x => x.ConferenceLocked).Select(x => x.LeagueYearKey).ToHashSet();

        var leagueHasPlayerInPreviousYearLookup = leagueHasPlayerInPreviousYear
            .SelectMany(kv => kv.Value.Select(v => new { Key = kv.Key, Value = v }))
            .ToLookup(item => item.Key, item => item.Value);

        try
        {
            var currentLeagueUsers = (await connection.QueryAsync<LeagueHasUserEntity>(currentLeagueUserSQL, conferenceParam, transaction)).ToList();
            var currentPublisherEntities = (await connection.QueryAsync<ConferencePublisherInfoEntity>(publisherEntitiesSQL, conferenceParam, transaction)).ToList();
            var currentActivePlayerEntities = (await connection.QueryAsync<LeagueActivePlayerEntity>(activePlayersSQL, conferenceParam, transaction)).ToList();
            var conferenceDrafts = (await connection.QueryAsync<ConferenceDraftInfoEntity>(conferenceDraftsSQL, conferenceParam, transaction)).ToList();
            var conferenceDraftPositions = (await connection.QueryAsync<ConferenceDraftPositionEntity>(conferenceDraftPositionsSQL, conferenceParam, transaction)).ToList();

            var leagueUserLookup = currentLeagueUsers.ToLookup(x => x.LeagueID);

            List<LeagueHasUserEntity> usersThatCanBeSafelyRemovedFromLeague = [];
            List<LeagueYearActivePlayer> activePlayersToRemove = [];
            foreach (var leagueUser in currentLeagueUsers)
            {
                var conferenceLeague = conferenceLeagues.Single(x => x.LeagueID == leagueUser.LeagueID);
                bool wantToDelete = !userAssignments.ContainsKey(conferenceLeague) || userAssignments[conferenceLeague].All(x => x.Id != leagueUser.UserID);
                if (!wantToDelete)
                {
                    continue;
                }

                // Someone in the league who isn't playing this year isn't a change to it.
                if (currentActivePlayerEntities.Any(x => x.LeagueID == leagueUser.LeagueID && x.UserID == leagueUser.UserID))
                {
                    activePlayersToRemove.Add(new LeagueYearActivePlayer()
                    {
                        LeagueID = leagueUser.LeagueID,
                        Year = conferenceYear.Year,
                        UserID = leagueUser.UserID
                    });
                }

                if (leagueHasPlayerInPreviousYearLookup[conferenceLeague].Any(x => x.Id == leagueUser.UserID))
                {
                    continue;
                }

                usersThatCanBeSafelyRemovedFromLeague.Add(new LeagueHasUserEntity() { LeagueID = leagueUser.LeagueID, UserID = leagueUser.UserID });
            }

            List<LeagueHasUserEntity> newUsersToAdd = [];
            List<LeagueYearActivePlayer> newActivePlayersToAdd = [];

            foreach (var leagueUsers in userAssignments)
            {
                var usersCurrentlyInLeague = leagueUserLookup[leagueUsers.Key.LeagueID];
                var userIDsCurrentlyInLeague = usersCurrentlyInLeague.Select(x => x.UserID).ToList();
                var activePlayerUsersIDsCurrentlyInLeague = currentActivePlayerEntities
                    .Where(x => x.LeagueID == leagueUsers.Key.LeagueID && x.Year == conferenceYear.Year)
                    .Select(x => x.UserID).ToList();
                var userIDsRequestedToBeInLeague = leagueUsers.Value.Select(x => x.Id).ToList();
                var usersThatShouldBeAdded = userIDsRequestedToBeInLeague.Except(userIDsCurrentlyInLeague).ToList();
                var activePlayersThatShouldBeAdded = userIDsRequestedToBeInLeague.Except(activePlayerUsersIDsCurrentlyInLeague).ToList();

                newUsersToAdd.AddRange(usersThatShouldBeAdded.Select(x => new LeagueHasUserEntity() { LeagueID = leagueUsers.Key.LeagueID, UserID = x }));
                newActivePlayersToAdd.AddRange(usersThatShouldBeAdded.Concat(activePlayersThatShouldBeAdded).Distinct().Select(x => new LeagueYearActivePlayer()
                {
                    LeagueID = leagueUsers.Key.LeagueID,
                    Year = conferenceYear.Year,
                    UserID = x
                }));
            }

            List<LeagueYearKey> leagueYearsToFixDraftOrders = [];
            List<ConferencePublisherInfoEntity> publishersToUpdate = [];
            foreach (var publisher in currentPublisherEntities)
            {
                var userNewLeague = newActivePlayersToAdd.FirstOrDefault(x => x.UserID == publisher.UserID);
                if (userNewLeague is null)
                {
                    continue;
                }

                leagueYearsToFixDraftOrders.Add(new LeagueYearKey(publisher.LeagueID, publisher.Year));
                leagueYearsToFixDraftOrders.Add(new LeagueYearKey(userNewLeague.LeagueID, publisher.Year));

                publishersToUpdate.Add(publisher with { LeagueID = userNewLeague.LeagueID });
            }
            leagueYearsToFixDraftOrders = leagueYearsToFixDraftOrders.Distinct().ToList();

            var publishersByID = currentPublisherEntities.ToDictionary(x => x.PublisherID);
            var publisherLookup = currentPublisherEntities.ToLookup(x => new LeagueYearKey(x.LeagueID, x.Year));

            var draftsByLeagueYear = conferenceDrafts.ToLookup(d => new LeagueYearKey(d.LeagueID, d.Year));
            var positionByDraftAndPublisher = conferenceDraftPositions
                .ToDictionary(p => (p.DraftID, p.PublisherID), p => p.DraftPosition);

            var draftClearsNeeded = new List<object>();
            var draftPositionInserts = new List<object>();
            foreach (var leagueYearKey in leagueYearsToFixDraftOrders)
            {
                var existingPublishersInLeagueYear = publisherLookup[leagueYearKey].ToList();
                var existingPublisherIDsInLeagueYear = existingPublishersInLeagueYear.Select(x => x.PublisherID).ToHashSet();

                var publishersMovedOutIDs = publishersToUpdate
                    .Where(x => existingPublisherIDsInLeagueYear.Contains(x.PublisherID) && x.LeagueID != leagueYearKey.LeagueID)
                    .Select(x => x.PublisherID)
                    .ToHashSet();
                var publishersMovedIn = publishersToUpdate
                    .Where(x => !existingPublisherIDsInLeagueYear.Contains(x.PublisherID) && x.LeagueID == leagueYearKey.LeagueID)
                    .Select(x => publishersByID[x.PublisherID])
                    .ToList();

                foreach (var draft in draftsByLeagueYear[leagueYearKey])
                {
                    draftClearsNeeded.Add(new { draftID = draft.DraftID });

                    var finalPublishers = existingPublishersInLeagueYear
                        .Concat(publishersMovedIn)
                        .Where(x => !publishersMovedOutIDs.Contains(x.PublisherID))
                        .OrderBy(x => positionByDraftAndPublisher.TryGetValue((draft.DraftID, x.PublisherID), out var pos) ? pos : int.MaxValue)
                        .Select((pub, index) => new LeagueDraftPublisherEntity(leagueYearKey, draft.DraftID, pub.PublisherID, index + 1));
                    draftPositionInserts.AddRange(finalPublishers);
                }
            }

            var leagueYearsBeingChanged = new HashSet<LeagueYearKey>();
            leagueYearsBeingChanged.UnionWith(newActivePlayersToAdd.Select(x => new LeagueYearKey(x.LeagueID, x.Year)));
            leagueYearsBeingChanged.UnionWith(activePlayersToRemove.Select(x => new LeagueYearKey(x.LeagueID, x.Year)));

            var lockedLeagueYearsBeingChanged = leagueYearsBeingChanged.Intersect(lockedLeagueYears).ToList();
            if (lockedLeagueYearsBeingChanged.Any())
            {
                var leagueIDs = lockedLeagueYearsBeingChanged.Select(x => x.LeagueID).ToHashSet();
                var leagueNames = conferenceLeagues.Where(x => leagueIDs.Contains(x.LeagueID)).Select(x => x.LeagueName).ToList();
                return Result.Failure($"Cannot edit the following leagues because they have been locked: {string.Join(", ", leagueNames)}");
            }

            var publisherIDsBeingMoved = publishersToUpdate.Select(x => x.PublisherID).ToHashSet();
            var usersLeavingTheirPublisher = currentPublisherEntities
                .Where(x => !publisherIDsBeingMoved.Contains(x.PublisherID) && activePlayersToRemove.Any(y => y.LeagueID == x.LeagueID && y.UserID == x.UserID))
                .Select(x => x.UserID)
                .ToHashSet();
            if (usersLeavingTheirPublisher.Any())
            {
                var usersInConference = await GetUsersInConference(conferenceYear.Conference);
                var playerNames = usersInConference.Where(x => usersLeavingTheirPublisher.Contains(x.Id)).Select(x => x.DisplayName);
                return Result.Failure($"You must disconnect a player from their publisher before you can set them as inactive. Player(s): {string.Join(", ", playerNames)}");
            }

            //Add users to new leagues
            await connection.BulkInsertAsync(newUsersToAdd, "tbl_league_hasuser", 500, transaction);
            await connection.BulkInsertAsync(newActivePlayersToAdd, "tbl_league_activeplayer", 500, transaction, insertIgnore: true);

            // Clear draft positions for all affected drafts before moving publishers
            await connection.ExecuteAsync(clearDraftPositionsSQL, draftClearsNeeded, transaction);

            //Update any existing publishers to the new league
            foreach (var publisher in publishersToUpdate)
            {
                await connection.ExecuteAsync(publisherUpdateSQL, publisher, transaction);
            }

            // Re-insert renumbered draft positions for affected drafts
            await connection.ExecuteAsync(insertDraftPositionSQL, draftPositionInserts, transaction);

            //Delete users from old leagues
            foreach (var activePlayerToRemove in activePlayersToRemove)
            {
                await connection.ExecuteAsync(deleteExistingLeagueYearActivePlayerSQL, activePlayerToRemove, transaction);
            }
            foreach (var userToRemove in usersThatCanBeSafelyRemovedFromLeague)
            {
                await connection.ExecuteAsync(deleteExistingLeagueUserSQL, userToRemove, transaction);
            }

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error assigning league players.");
            await transaction.RollbackAsync();
            return Result.Failure("Something went wrong when re-assigning users.");
        }

        return Result.Success();
    }

    public async Task PostNewManagerMessage(ConferenceYear conferenceYear, ManagerMessage message)
    {
        var entity = new ConferenceManagerMessageEntity(conferenceYear, message);
        const string sql = "INSERT INTO tbl_conference_managermessage(MessageID,ConferenceID,Year,MessageText,IsPublic,Timestamp,Deleted) VALUES " +
                           "(@MessageID,@ConferenceID,@Year,@MessageText,@IsPublic,@Timestamp,0);";

        await using var connection = new MySqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, entity);
    }

    public async Task<Result> DeleteManagerMessage(ConferenceYear conferenceYear, Guid messageID)
    {
        const string sql = "UPDATE tbl_conference_managermessage SET Deleted = 1 WHERE MessageID = @messageId AND ConferenceID = @conferenceID AND Year = @year;";
        var paramsObject = new
        {
            messageID,
            conferenceID = conferenceYear.Conference.ConferenceID,
            year = conferenceYear.Year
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

    public async Task<Result> DismissManagerMessage(Guid messageID, Guid userId)
    {
        const string sql = "INSERT IGNORE INTO `tbl_conference_managermessagedismissal` " +
                           "(`MessageID`, `UserID`) VALUES(@messageId, @userID);";
        await using (var connection = new MySqlConnection(_connectionString))
        {
            var rowsAdded = await connection.ExecuteAsync(sql, new { messageID, userId });
            if (rowsAdded != 1)
            {
                return Result.Failure("Invalid request");
            }
        }

        return Result.Success();
    }
}
