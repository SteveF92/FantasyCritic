using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Setup;

/// <summary>
/// Starting a conference's next year, and its primary league's, from settings the conference manager has chosen.
/// As in <see cref="NewLeagueYearTests"/>, the year before the open one is open here too.
/// </summary>
[TestFixture]
public class NewConferenceYearTests : IntegrationTestBase
{
    protected override FantasyCriticWebApplicationFactory CreateFactory() => new() { OpenPreviousYearForCreation = true };

    [Test]
    public async Task StartingPoint_IsTheOpenYear_WithThePrimaryLeaguesSettingsAndEveryDraftUndated()
    {
        using var manager = await NewPlusUserSessionAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var conferenceID = await CreateMultiDraftConferenceAsync(manager, lastYear);

        var startingPoint = await manager.Conference.NewConferenceYearStartingPointAsync(conferenceID);

        var settings = startingPoint.LeagueYearSettings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(startingPoint.Year, Is.EqualTo(newYear));
            Assert.That(startingPoint.OneShotMode, Is.False);
            Assert.That(settings.Year, Is.EqualTo(newYear));
            Assert.That(settings.MinimumBidAmount, Is.EqualTo(3));
            Assert.That(settings.Slots.StandardGameSlots, Has.Count.EqualTo(8));
            Assert.That(settings.Slots.CounterPickSlots, Has.Count.EqualTo(2));
            Assert.That(startingPoint.Drafts.Select(x => (x.Name, x.GamesToDraft, x.CounterPicksToDraft)),
                Is.EqualTo(new[] { ("Initial Draft", 3, 1), ("Draft 2", 2, 0), ("Last Draft", 2, 1) }));
            Assert.That(startingPoint.Drafts.Select(x => x.ScheduledDate), Has.All.Null);
        }
    }

    [Test]
    public async Task StartNewConferenceYear_StartsThePrimaryLeaguesYearFromTheChosenSettings_AndKeepsTheActivePlayers()
    {
        using var manager = await NewPlusUserSessionAsync();
        using var activePlayer = await NewSessionAsync();
        using var inactivePlayer = await NewSessionAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var conferenceID = await CreateMultiDraftConferenceAsync(manager, lastYear);
        await ConferenceFixtureBuilder.InviteAndJoinAsync(manager, activePlayer, conferenceID);
        await ConferenceFixtureBuilder.InviteAndJoinAsync(manager, inactivePlayer, conferenceID);
        var managerID = (await manager.Account.CurrentUserAsync()).UserID;
        var activePlayerID = (await activePlayer.Account.CurrentUserAsync()).UserID;
        var inactivePlayerID = (await inactivePlayer.Account.CurrentUserAsync()).UserID;
        await manager.Conference.SetPlayerActiveStatusAsync(new ConferencePlayerActiveRequest
        {
            ConferenceID = conferenceID,
            Year = lastYear,
            ActiveStatus = new Dictionary<string, bool> { [inactivePlayerID.ToString()] = false },
        });
        var primaryLeagueID = (await manager.Conference.GetConferenceAsync(conferenceID)).PrimaryLeague.LeagueID;
        await LeagueTestHelpers.CreatePublisherAsync(manager, primaryLeagueID, lastYear, "Manager's Publisher");

        await StartWithChangedSettingsAsync(manager, conferenceID, newYear);

        var conference = await manager.Conference.GetConferenceAsync(conferenceID);
        var conferenceYear = await manager.Conference.GetConferenceYearAsync(conferenceID, newYear);
        var newOptions = await manager.League.GetLeagueYearOptionsAsync(primaryLeagueID, newYear);
        var newLeagueYear = await manager.League.GetLeagueYearAsync(primaryLeagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(conference.Years, Is.EquivalentTo(new[] { lastYear, newYear }));
            Assert.That(conferenceYear.PlayersForYear.Select(x => x.UserID), Is.EquivalentTo(new[] { managerID, activePlayerID }));
            Assert.That(newOptions.LeagueYearName, Is.EqualTo("Season Two"));
            Assert.That(newOptions.MinimumBidAmount, Is.EqualTo(5));
            Assert.That(newOptions.Slots.StandardGameSlots, Has.Count.EqualTo(9));
            AssertChangedDrafts(newLeagueYear, newYear);
            Assert.That(newLeagueYear.Players.Select(x => x.User!.UserID), Is.EqualTo(new[] { managerID }));
        }
    }

    [Test]
    public async Task LeagueRenewedAfterwards_GetsTheChosenSettings()
    {
        using var manager = await NewPlusUserSessionAsync();
        using var player = await NewSessionAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var conferenceID = await CreateMultiDraftConferenceAsync(manager, lastYear);
        await ConferenceFixtureBuilder.InviteAndJoinAsync(manager, player, conferenceID);
        var playerID = (await player.Account.CurrentUserAsync()).UserID;
        await ConferenceFixtureBuilder.AddLeagueAsync(manager, conferenceID, lastYear, $"Second-{Guid.NewGuid():N}"[..20], playerID);
        var conference = await manager.Conference.GetConferenceAsync(conferenceID);
        var secondLeagueID = conference.LeaguesInConference.Single(x => x.LeagueID != conference.PrimaryLeague.LeagueID).LeagueID;

        await StartWithChangedSettingsAsync(manager, conferenceID, newYear);
        await manager.Conference.AddNewLeagueYearAsync(new AddNewLeagueYearRequest { ConferenceID = conferenceID, Year = newYear, LeagueID = secondLeagueID });

        var newOptions = await player.League.GetLeagueYearOptionsAsync(secondLeagueID, newYear);
        var newLeagueYear = await player.League.GetLeagueYearAsync(secondLeagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newOptions.MinimumBidAmount, Is.EqualTo(5));
            Assert.That(newOptions.Slots.StandardGameSlots, Has.Count.EqualTo(9));
            AssertChangedDrafts(newLeagueYear, newYear);
        }
    }

    [Test]
    public async Task StartNewConferenceYear_RefusesAYearTheConferenceAlreadyHas()
    {
        using var manager = await NewPlusUserSessionAsync();
        var (lastYear, _) = await NewYearTestHelpers.GetYearsAsync(manager);
        var conferenceID = await CreateMultiDraftConferenceAsync(manager, lastYear);

        var exception = Assert.ThrowsAsync<ApiException>(() => manager.Conference.StartNewConferenceYearAsync(new StartNewConferenceYearRequest
        {
            ConferenceID = conferenceID,
            LeagueYearSettings = LeagueScenarios.Standard.BuildSettings(lastYear),
            Drafts = LeagueScenarios.Standard.BuildDraftSettings().ToList(),
        }));

        Assert.That(exception!.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task StartNewConferenceYear_RefusesDraftsThatOverfillTheRoster_AndStartsNothing()
    {
        using var manager = await NewPlusUserSessionAsync();
        var (lastYear, _) = await NewYearTestHelpers.GetYearsAsync(manager);
        var conferenceID = await CreateMultiDraftConferenceAsync(manager, lastYear);
        var startingPoint = await manager.Conference.NewConferenceYearStartingPointAsync(conferenceID);
        var drafts = startingPoint.Drafts.ToList();
        drafts[0].GamesToDraft = startingPoint.LeagueYearSettings.Slots.StandardGameSlots.Count + 1;

        var exception = Assert.ThrowsAsync<ApiException>(() => manager.Conference.StartNewConferenceYearAsync(new StartNewConferenceYearRequest
        {
            ConferenceID = conferenceID,
            LeagueYearSettings = startingPoint.LeagueYearSettings,
            Drafts = drafts,
        }));

        var conference = await manager.Conference.GetConferenceAsync(conferenceID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain("cannot exceed standard games"));
            Assert.That(conference.Years, Is.EqualTo(new[] { lastYear }));
        }
    }

    [Test]
    public async Task OnlyTheConferenceManagerCanStartTheYear()
    {
        using var manager = await NewPlusUserSessionAsync();
        using var otherPlusUser = await NewPlusUserSessionAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var conferenceID = await CreateMultiDraftConferenceAsync(manager, lastYear);
        await ConferenceFixtureBuilder.InviteAndJoinAsync(manager, otherPlusUser, conferenceID);

        var startingPointException = Assert.ThrowsAsync<ApiException>(() => otherPlusUser.Conference.NewConferenceYearStartingPointAsync(conferenceID));
        var startException = Assert.ThrowsAsync<ApiException>(() => otherPlusUser.Conference.StartNewConferenceYearAsync(new StartNewConferenceYearRequest
        {
            ConferenceID = conferenceID,
            LeagueYearSettings = LeagueScenarios.Standard.BuildSettings(newYear),
            Drafts = LeagueScenarios.Standard.BuildDraftSettings().ToList(),
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(startingPointException!.StatusCode, Is.EqualTo(403));
            Assert.That(startException!.StatusCode, Is.EqualTo(403));
        }
    }

    private async Task<ApiSession> NewSessionAsync()
    {
        var (email, password, displayName) = NewUser();
        var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        return session;
    }

    private async Task<ApiSession> NewPlusUserSessionAsync()
    {
        var session = await NewSessionAsync();
        var me = await session.Account.CurrentUserAsync();
        using var admin = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(admin);
        await admin.Admin.GrantRoleAsync(new UserRoleRequest { UserID = me.UserID, RoleName = "PlusUser" });
        await session.SignInAsAsync(me.UserID);
        return session;
    }

    private static Task<Guid> CreateMultiDraftConferenceAsync(ApiSession manager, int year) =>
        manager.Conference.CreateConferenceAsync(new CreateConferenceRequest
        {
            ConferenceName = $"TestConf-{Guid.NewGuid():N}"[..30],
            PrimaryLeagueName = $"Primary-{Guid.NewGuid():N}"[..20],
            CustomRulesConference = false,
            LeagueYearSettings = NewYearTestHelpers.MultiDraftSettings(year),
            Drafts = NewYearTestHelpers.DatedDrafts(year).ToList(),
        });

    /// <summary>
    /// Starts the year from the starting point with a name, a higher minimum bid, a ninth game, a bigger second draft
    /// and a date for the last one.
    /// </summary>
    private static async Task StartWithChangedSettingsAsync(ApiSession manager, Guid conferenceID, int newYear)
    {
        var startingPoint = await manager.Conference.NewConferenceYearStartingPointAsync(conferenceID);
        var settings = startingPoint.LeagueYearSettings;
        settings.LeagueYearName = "Season Two";
        settings.MinimumBidAmount = 5;
        settings.Slots.StandardGameSlots.Add(LeagueSlotLists.NewSlot());
        var drafts = startingPoint.Drafts.ToList();
        drafts[1].GamesToDraft = 3;
        drafts[2].ScheduledDate = new DateTimeOffset(newYear, 7, 1, 0, 0, 0, TimeSpan.Zero);

        await manager.Conference.StartNewConferenceYearAsync(new StartNewConferenceYearRequest
        {
            ConferenceID = conferenceID,
            LeagueYearSettings = settings,
            Drafts = drafts,
        });
    }

    private static void AssertChangedDrafts(LeagueYearViewModel leagueYear, int year)
    {
        var drafts = leagueYear.Drafts.OrderBy(x => x.DraftNumber).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(drafts.Select(x => (x.Name, x.GamesToDraft, x.CounterPicksToDraft)),
                Is.EqualTo(new[] { ("Initial Draft", 3, 1), ("Draft 2", 3, 0), ("Last Draft", 2, 1) }));
            Assert.That(drafts.Select(x => x.ScheduledDate?.Date), Is.EqualTo(new DateTime?[] { null, null, new DateTime(year, 7, 1) }));
        }
    }
}
