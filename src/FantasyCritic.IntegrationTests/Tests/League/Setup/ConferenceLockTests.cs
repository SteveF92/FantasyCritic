using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Setup;

/// <summary>
/// Assigning a conference's players to leagues doesn't change a league the conference manager has locked, or leave a publisher behind.
/// </summary>
[TestFixture]
public class ConferenceLockTests : IntegrationTestBase
{
    private ApiSession _manager = null!;
    private ApiSession _secondManager = null!;
    private ApiSession _secondPlayer = null!;
    private ApiSession _unassignedPlayer = null!;

    private Guid _managerID;
    private Guid _secondManagerID;
    private Guid _secondPlayerID;
    private Guid _unassignedPlayerID;

    private int _year;
    private Guid _conferenceID;
    private Guid _primaryLeagueID;
    private Guid _secondLeagueID;
    private string _secondLeagueName = null!;

    /// <summary>
    /// The conference manager is in the primary league, two players are in the second, and one is in neither.
    /// </summary>
    [SetUp]
    public async Task CreateConferenceAsync()
    {
        _manager = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(_manager);
        _managerID = (await _manager.Account.CurrentUserAsync()).UserID;
        _year = await LeagueTestHelpers.GetOpenYearAsync(_manager);
        _conferenceID = await ConferenceFixtureBuilder.CreateAsync(_manager, LeagueScenarios.TwoPlayerSmall, _year,
            $"TestConf-{Guid.NewGuid():N}"[..30], $"Primary-{Guid.NewGuid():N}"[..20]);

        (_secondManager, _secondManagerID) = await JoinConferenceAsync();
        (_secondPlayer, _secondPlayerID) = await JoinConferenceAsync();
        (_unassignedPlayer, _unassignedPlayerID) = await JoinConferenceAsync();

        _secondLeagueName = $"Second-{Guid.NewGuid():N}"[..20];
        await ConferenceFixtureBuilder.AddLeagueAsync(_manager, _conferenceID, _year, _secondLeagueName, _secondManagerID);
        var conference = await _manager.Conference.GetConferenceAsync(_conferenceID);
        _primaryLeagueID = conference.PrimaryLeague.LeagueID;
        _secondLeagueID = conference.LeaguesInConference.Single(x => x.LeagueID != _primaryLeagueID).LeagueID;

        await AssignAsync([_managerID], [_secondManagerID, _secondPlayerID]);
    }

    [TearDown]
    public void DisposeSessions()
    {
        _manager.Dispose();
        _secondManager.Dispose();
        _secondPlayer.Dispose();
        _unassignedPlayer.Dispose();
    }

    [Test]
    public async Task RemovingAPlayerFromALockedLeagueIsRefused()
    {
        await SetSecondLeagueLockedAsync(true);

        AssertRefusedAsLocked([_managerID, _secondPlayerID], [_secondManagerID]);
        await AssertPlayersAsync([_managerID], [_secondManagerID, _secondPlayerID]);

        await SetSecondLeagueLockedAsync(false);
        await AssignAsync([_managerID, _secondPlayerID], [_secondManagerID]);
        await AssertPlayersAsync([_managerID, _secondPlayerID], [_secondManagerID]);
    }

    [Test]
    public async Task AddingAPlayerToALockedLeagueIsRefused()
    {
        await SetSecondLeagueLockedAsync(true);

        AssertRefusedAsLocked([_managerID], [_secondManagerID, _secondPlayerID, _unassignedPlayerID]);
        await AssertPlayersAsync([_managerID], [_secondManagerID, _secondPlayerID]);
    }

    [Test]
    public async Task ALockedLeagueWithAnInactivePlayerDoesNotBlockTheOthers()
    {
        // Still a member of the league, but not playing in it this year, so leaving them out of it changes nothing.
        await _secondManager.LeagueManager.SetPlayerActiveStatusAsync(new LeaguePlayerActiveRequest
        {
            LeagueID = _secondLeagueID,
            Year = _year,
            ActiveStatus = new Dictionary<string, bool> { [_secondManagerID.ToString()] = true, [_secondPlayerID.ToString()] = false },
        });
        await SetSecondLeagueLockedAsync(true);

        await AssignAsync([_managerID, _unassignedPlayerID], [_secondManagerID]);

        await AssertPlayersAsync([_managerID, _unassignedPlayerID], [_secondManagerID]);
    }

    [Test]
    public async Task UnassigningAPlayerWithAPublisherIsRefusedByName()
    {
        var publisherID = await LeagueTestHelpers.CreatePublisherAsync(_secondPlayer, _secondLeagueID, _year, "Second Publisher");
        var displayName = (await _secondPlayer.Account.CurrentUserAsync()).DisplayName;

        var exception = Assert.ThrowsAsync<ApiException>(() => AssignAsync([_managerID, _unassignedPlayerID], [_secondManagerID]));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain($"You must disconnect a player from their publisher before you can set them as inactive. Player(s): {displayName}"));
        }
        await AssertPlayersAsync([_managerID], [_secondManagerID, _secondPlayerID]);

        // To another league, the publisher goes with them.
        await AssignAsync([_managerID, _secondPlayerID], [_secondManagerID]);
        await AssertPlayersAsync([_managerID, _secondPlayerID], [_secondManagerID]);

        // Doing what the message says works.
        await _manager.LeagueManager.DisconnectPlayerAsync(new DisconnectPlayerRequest { PublisherID = publisherID });
        await AssignAsync([_managerID], [_secondManagerID]);
        await AssertPlayersAsync([_managerID], [_secondManagerID]);
    }

    private async Task<(ApiSession Session, Guid UserID)> JoinConferenceAsync()
    {
        var (email, password, displayName) = NewUser();
        var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        // Each joins with a link of their own, and a conference has at most two.
        await ConferenceFixtureBuilder.InviteAndJoinAsync(_manager, session, _conferenceID);
        foreach (var link in await _manager.Conference.InviteLinksAsync(_conferenceID))
        {
            await _manager.Conference.DeleteInviteLinkAsync(new DeleteConferenceInviteLinkRequest { ConferenceID = _conferenceID, InviteID = link.InviteID });
        }

        return (session, (await session.Account.CurrentUserAsync()).UserID);
    }

    private Task SetSecondLeagueLockedAsync(bool locked) =>
        _manager.Conference.SetConferenceLeagueLockStatusAsync(new SetConferenceLeagueLockStatusRequest
        {
            ConferenceID = _conferenceID,
            Year = _year,
            LeagueID = _secondLeagueID,
            Locked = locked,
        });

    private Task AssignAsync(ICollection<Guid> primaryLeague, ICollection<Guid> secondLeague) =>
        _manager.Conference.AssignLeaguePlayersAsync(new AssignLeaguePlayersRequest
        {
            ConferenceID = _conferenceID,
            Year = _year,
            LeagueAssignments = new Dictionary<string, ICollection<Guid>>
            {
                [_primaryLeagueID.ToString()] = primaryLeague,
                [_secondLeagueID.ToString()] = secondLeague,
            },
        });

    private void AssertRefusedAsLocked(ICollection<Guid> primaryLeague, ICollection<Guid> secondLeague)
    {
        var exception = Assert.ThrowsAsync<ApiException>(() => AssignAsync(primaryLeague, secondLeague));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain($"Cannot edit the following leagues because they have been locked: {_secondLeagueName}"));
        }
    }

    private async Task AssertPlayersAsync(IReadOnlyList<Guid> primaryLeague, IReadOnlyList<Guid> secondLeague)
    {
        var conferenceYear = await _manager.Conference.GetConferenceYearAsync(_conferenceID, _year);
        IReadOnlyList<Guid> PlayersIn(Guid leagueID) => conferenceYear.PlayersForYear.Where(x => x.LeaguesActiveIn.Contains(leagueID)).Select(x => x.UserID).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PlayersIn(_primaryLeagueID), Is.EquivalentTo(primaryLeague));
            Assert.That(PlayersIn(_secondLeagueID), Is.EquivalentTo(secondLeague));
        }
    }
}
