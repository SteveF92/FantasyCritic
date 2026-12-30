using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Setup;

/// <summary>
/// Starting a league's next year from settings the manager has chosen. The local database has one year open for
/// creation, so this fixture opens the year before it too: leagues are made there, and start the open year.
/// </summary>
[TestFixture]
public class NewLeagueYearTests : IntegrationTestBase
{
    protected override FantasyCriticWebApplicationFactory CreateFactory() => new() { OpenPreviousYearForCreation = true };

    [Test]
    public async Task StartingPoint_IsTheOpenYear_WithLastYearsSettingsAndEveryDraftUndated()
    {
        using var manager = await NewSessionAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var leagueID = await CreateLeagueAsync(manager, lastYear, NewYearTestHelpers.MultiDraftSettings(lastYear), NewYearTestHelpers.DatedDrafts(lastYear));

        var startingPoint = await manager.LeagueManager.NewLeagueYearStartingPointAsync(leagueID);

        var settings = startingPoint.LeagueYearSettings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(startingPoint.Year, Is.EqualTo(newYear));
            Assert.That(startingPoint.OneShotMode, Is.False);
            Assert.That(settings.Year, Is.EqualTo(newYear));
            Assert.That(settings.LeagueYearName, Is.Null);
            Assert.That(settings.MinimumBidAmount, Is.EqualTo(3));
            Assert.That(settings.EnableBids, Is.True);
            Assert.That(settings.UnlimitedWillNotReleaseDroppableGames, Is.True);
            Assert.That(settings.WillNotReleaseDroppableGames, Is.Zero);
            Assert.That(settings.CounterPickDeadline.Year, Is.EqualTo(newYear));
            Assert.That(settings.CounterPickDeadline.Month, Is.EqualTo(12));
            Assert.That(settings.Slots.StandardGameSlots, Has.Count.EqualTo(8));
            Assert.That(settings.Slots.CounterPickSlots, Has.Count.EqualTo(2));
            Assert.That(settings.Slots.StandardGameSlots.Concat(settings.Slots.CounterPickSlots).Select(x => x.LeagueSlotID), Has.All.Null);
            Assert.That(settings.Slots.StandardGameSlots.Last().Requirements.RequiredTags, Is.EqualTo(new[] { SlotTestHelpers.NewGame }));
            Assert.That(startingPoint.Drafts.Select(x => (x.Name, x.GamesToDraft, x.CounterPicksToDraft)),
                Is.EqualTo(new[] { ("Initial Draft", 3, 1), ("Draft 2", 2, 0), ("Last Draft", 2, 1) }));
            Assert.That(startingPoint.Drafts.Select(x => x.ScheduledDate), Has.All.Null);
        }
    }

    [Test]
    public async Task StartingPoint_SaysWhenLastYearWasOneShot()
    {
        using var manager = await NewSessionAsync();
        var (lastYear, _) = await NewYearTestHelpers.GetYearsAsync(manager);
        var settings = LeagueScenarios.Standard.BuildSettings(lastYear);
        settings.Slots = LeagueSlotLists.New(4, 1);
        settings.EnableBids = false;
        settings.UnrestrictedReleaseStatusDroppableGames = 0;
        settings.UnlimitedUnrestrictedReleaseStatusDroppableGames = false;
        settings.WillNotReleaseDroppableGames = 0;
        settings.UnlimitedWillNotReleaseDroppableGames = false;
        settings.WillReleaseDroppableGames = 0;
        settings.UnlimitedWillReleaseDroppableGames = false;
        settings.GrantSuperDrops = false;
        settings.TradingSystem = "NoTrades";
        var leagueID = await CreateLeagueAsync(manager, lastYear, settings, [NewYearTestHelpers.Draft(null, new DateTimeOffset(lastYear, 1, 15, 0, 0, 0, TimeSpan.Zero), 4, 1)]);

        var startingPoint = await manager.LeagueManager.NewLeagueYearStartingPointAsync(leagueID);

        Assert.That(startingPoint.OneShotMode, Is.True);
    }

    [Test]
    public async Task StartNewLeagueYear_CreatesTheYearFromTheChosenSettings_AndKeepsThePlayers()
    {
        using var manager = await NewSessionAsync();
        using var player = await NewSessionAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var leagueID = await CreateLeagueAsync(manager, lastYear, NewYearTestHelpers.MultiDraftSettings(lastYear), NewYearTestHelpers.DatedDrafts(lastYear));
        await LeagueTestHelpers.InviteAndAcceptAsync(manager, player, leagueID);

        var startingPoint = await manager.LeagueManager.NewLeagueYearStartingPointAsync(leagueID);
        var settings = startingPoint.LeagueYearSettings;
        settings.LeagueYearName = "Season Two";
        settings.MinimumBidAmount = 5;
        settings.Slots.StandardGameSlots.Add(LeagueSlotLists.NewSlot());
        var drafts = startingPoint.Drafts.ToList();
        drafts[1].GamesToDraft = 3;
        drafts[2].ScheduledDate = new DateTimeOffset(newYear, 7, 1, 0, 0, 0, TimeSpan.Zero);

        await manager.LeagueManager.StartNewLeagueYearAsync(new StartNewLeagueYearRequest
        {
            LeagueID = leagueID,
            LeagueYearSettings = settings,
            Drafts = drafts,
        });

        var newOptions = await manager.League.GetLeagueYearOptionsAsync(leagueID, newYear);
        var newLeagueYear = await manager.League.GetLeagueYearAsync(leagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newOptions.LeagueYearName, Is.EqualTo("Season Two"));
            Assert.That(newOptions.MinimumBidAmount, Is.EqualTo(5));
            Assert.That(newOptions.Slots.StandardGameSlots, Has.Count.EqualTo(9));
            Assert.That(newOptions.Slots.StandardGameSlots.Count(x => x.IsSpecial()), Is.EqualTo(1));
            Assert.That(newLeagueYear.Drafts.OrderBy(x => x.DraftNumber).Select(x => (x.Name, x.GamesToDraft, x.CounterPicksToDraft)),
                Is.EqualTo(new[] { ("Initial Draft", 3, 1), ("Draft 2", 3, 0), ("Last Draft", 2, 1) }));
            Assert.That(newLeagueYear.Drafts.OrderBy(x => x.DraftNumber).Select(x => x.ScheduledDate?.Date),
                Is.EqualTo(new DateTime?[] { null, null, new DateTime(newYear, 7, 1) }));
            Assert.That(newLeagueYear.Players, Has.Count.EqualTo(2));
        }
    }

    /// <summary>
    /// The league's drafts are numbered 1 and 3 by then, and the new year's 1 and 2.
    /// </summary>
    [Test]
    public async Task StartNewLeagueYear_AfterADraftWasDeleted_KeepsEverySlotOption()
    {
        using var manager = await NewSessionAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var lastYearsSettings = NewYearTestHelpers.MultiDraftSettings(lastYear);
        lastYearsSettings.Slots.StandardGameSlots.Add(LeagueSlotLists.NewSlotWithEveryOption(lastYear, draftNumber: 3));
        lastYearsSettings.Slots.StandardGameSlots.Add(LeagueSlotLists.NewSlotWithEveryOption(lastYear));
        var leagueID = await CreateLeagueAsync(manager, lastYear, lastYearsSettings, NewYearTestHelpers.DatedDrafts(lastYear));
        var secondDraft = (await manager.League.GetLeagueYearAsync(leagueID, lastYear, null)).Drafts.Single(x => x.DraftNumber == 2);
        await manager.LeagueManager.DeleteLeagueDraftAsync(new DeleteLeagueDraftRequest { LeagueID = leagueID, Year = lastYear, DraftID = secondDraft.DraftID });

        var startingPoint = await manager.LeagueManager.NewLeagueYearStartingPointAsync(leagueID);
        await manager.LeagueManager.StartNewLeagueYearAsync(new StartNewLeagueYearRequest
        {
            LeagueID = leagueID,
            LeagueYearSettings = startingPoint.LeagueYearSettings,
            Drafts = startingPoint.Drafts,
        });

        var newLeagueYear = await manager.League.GetLeagueYearAsync(leagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newLeagueYear.Drafts.OrderBy(x => x.DraftNumber).Select(x => (x.DraftNumber, x.Name)), Is.EqualTo(new[] { (1, "Initial Draft"), (2, "Last Draft") }));
            Assert.That(newLeagueYear.DescribeSlotOptions().Skip(8).Take(2), Is.EqualTo(new[]
            {
                LeagueSlotLists.NewSlotWithEveryOption(newYear, draftNumber: 2).DescribeOptions(),
                LeagueSlotLists.NewSlotWithEveryOption(newYear).DescribeOptions(),
            }), "The tie follows its draft, and the dates move to the new year.");
        }
    }

    [Test]
    public async Task StartNewLeagueYear_RefusesAYearTheLeagueAlreadyHas()
    {
        using var manager = await NewSessionAsync();
        var (lastYear, _) = await NewYearTestHelpers.GetYearsAsync(manager);
        var leagueID = await CreateLeagueAsync(manager, lastYear, LeagueScenarios.Standard.BuildSettings(lastYear), LeagueScenarios.Standard.BuildDraftSettings());

        var exception = Assert.ThrowsAsync<ApiException>(() => manager.LeagueManager.StartNewLeagueYearAsync(new StartNewLeagueYearRequest
        {
            LeagueID = leagueID,
            LeagueYearSettings = LeagueScenarios.Standard.BuildSettings(lastYear),
            Drafts = LeagueScenarios.Standard.BuildDraftSettings().ToList(),
        }));

        Assert.That(exception!.StatusCode, Is.EqualTo(400));
    }

    [Test]
    public async Task StartNewLeagueYear_RefusesDraftsThatOverfillTheRoster()
    {
        using var manager = await NewSessionAsync();
        var (lastYear, _) = await NewYearTestHelpers.GetYearsAsync(manager);
        var leagueID = await CreateLeagueAsync(manager, lastYear, LeagueScenarios.Standard.BuildSettings(lastYear), LeagueScenarios.Standard.BuildDraftSettings());
        var startingPoint = await manager.LeagueManager.NewLeagueYearStartingPointAsync(leagueID);
        var drafts = startingPoint.Drafts.ToList();
        drafts[0].GamesToDraft = startingPoint.LeagueYearSettings.Slots.StandardGameSlots.Count + 1;

        var exception = Assert.ThrowsAsync<ApiException>(() => manager.LeagueManager.StartNewLeagueYearAsync(new StartNewLeagueYearRequest
        {
            LeagueID = leagueID,
            LeagueYearSettings = startingPoint.LeagueYearSettings,
            Drafts = drafts,
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain("cannot exceed standard games"));
        }
    }

    [Test]
    public async Task StartNewLeagueYear_RefusesAConferencesLeague()
    {
        using var manager = await NewSessionAsync();
        await GrantPlusUserAsync(manager);
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager);
        var conferenceID = await ConferenceFixtureBuilder.CreateAsync(manager, LeagueScenarios.Standard, lastYear,
            $"Conference-{Guid.NewGuid():N}"[..25], $"Primary-{Guid.NewGuid():N}"[..20]);
        var conference = await manager.Conference.GetConferenceAsync(conferenceID);
        var primaryLeagueID = conference.PrimaryLeague.LeagueID;

        var startingPointException = Assert.ThrowsAsync<ApiException>(() => manager.LeagueManager.NewLeagueYearStartingPointAsync(primaryLeagueID));
        var startException = Assert.ThrowsAsync<ApiException>(() => manager.LeagueManager.StartNewLeagueYearAsync(new StartNewLeagueYearRequest
        {
            LeagueID = primaryLeagueID,
            LeagueYearSettings = LeagueScenarios.Standard.BuildSettings(newYear),
            Drafts = LeagueScenarios.Standard.BuildDraftSettings().ToList(),
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(startingPointException!.StatusCode, Is.EqualTo(400));
            Assert.That(startException!.StatusCode, Is.EqualTo(400));
        }
    }

    private async Task<ApiSession> NewSessionAsync()
    {
        var (email, password, displayName) = NewUser();
        var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        return session;
    }

    private async Task GrantPlusUserAsync(ApiSession session)
    {
        var me = await session.Account.CurrentUserAsync();
        using var admin = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(admin);
        await admin.Admin.GrantRoleAsync(new UserRoleRequest { UserID = me.UserID, RoleName = "PlusUser" });
        await session.SignInAsAsync(me.UserID);
    }

    private static Task<Guid> CreateLeagueAsync(ApiSession manager, int year, LeagueYearSettingsRequest settings, IReadOnlyList<DraftSettingsRequest> drafts) =>
        manager.LeagueManager.CreateLeagueAsync(new CreateLeagueRequest
        {
            LeagueName = $"TestLeague-{Guid.NewGuid():N}"[..30],
            PublicLeague = false,
            TestLeague = true,
            CustomRulesLeague = false,
            LeagueYearSettings = settings,
            Drafts = drafts.ToList(),
        });
}
