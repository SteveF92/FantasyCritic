using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Screenshots;

/// <summary>
/// Every route, and every modal those pages can open, from both builds. The data is made once for the fixture: leagues
/// before, during and after their draft, a conference, Critics Royale, game requests, and the local admin.
/// </summary>
// Here and not on the base class, because NUnit doesn't inherit it.
[Explicit("Run through scripts/Compare-Screenshots.ps1.")]
public sealed class ScreenshotTests : ScreenshotTestBase
{
    private sealed record Data(
        Guid ManagerUserID,
        Guid PlayerUserID,
        Guid LeagueID,
        int Year,
        Guid PublisherID,
        Guid MasterGameID,
        Guid PreDraftManagerUserID,
        Guid PreDraftLeagueID,
        Guid DraftingManagerUserID,
        Guid DraftingLeagueID,
        Guid NextToDraftUserID,
        Guid UnconfirmedUserID,
        Guid ConferenceManagerUserID,
        Guid ConferenceID,
        Guid RoyalePublisherID,
        Guid RoyaleGroupID,
        int RoyaleYear,
        int RoyaleQuarter);

    private sealed record Item(
        string Name,
        Func<Data, string> Path,
        Func<Data, Guid?> User,
        Func<IPage, IEnumerable<ILocator>>? Masks = null,
        IReadOnlyList<CodeOpenedDialog>? Dialogs = null,
        IReadOnlyList<PageState>? States = null);

    private static readonly Guid LocalAdminUserID = Guid.Empty;

    private static readonly LeagueScenario PostDraftScenario = new()
    {
        Name = "ScreenshotPostDraft",
        PlayerCount = 3,
        StandardGames = 4,
        GamesToDraft = 2,
        CounterPicks = 2,
        CounterPicksToDraft = 1,
        EnableBids = true,
        WillReleaseDroppableGames = 2,
        WillNotReleaseDroppableGames = 2,
        DropOnlyDraftGames = true,
        CounterPicksBlockDrops = false,
        TradingSystem = "Standard",
    };

    private static readonly LeagueScenario DraftScenario = new()
    {
        Name = "ScreenshotDraft",
        PlayerCount = 3,
        StandardGames = 3,
        GamesToDraft = 3,
        CounterPicks = 1,
        CounterPicksToDraft = 1,
    };

    /// <summary>
    /// The create pages' steps after Basics, which is the page itself, each reached with Next Step on the preset's defaults.
    /// </summary>
    private static readonly string[] CreateStepParams = ["roster", "draft", "in-season", "advanced", "review"];

    private static readonly PageState[] CreateLeagueSteps = CreateSteps("Create League", async page =>
        await page.Locator("#leagueName").FillAsync("Screenshot League"));

    private static readonly PageState[] CreateConferenceSteps = CreateSteps("Create Conference", async page =>
    {
        await page.Locator("#conferenceName").FillAsync("Screenshot Conference");
        await page.Locator("#primaryLeagueName").FillAsync("Screenshot League");
    });

    private static PageState[] CreateSteps(string pageName, Func<IPage, Task> fillNames) =>
        CreateStepParams.Select((_, index) => CreateStep(pageName, fillNames, index + 1)).ToArray();

    private static PageState CreateStep(string pageName, Func<IPage, Task> fillNames, int stepsAfterBasics) => new($"step-{CreateStepParams[stepsAfterBasics - 1]}", async page =>
    {
        var next = page.GetByRole(AriaRole.Button, new() { Name = "Next Step", Exact = true });
        if (await next.CountAsync() == 0)
        {
            throw new InvalidOperationException($"This build's {pageName} has no steps.");
        }

        await fillNames(page);
        await page.Locator("#intendedNumberOfPlayers").FillAsync("4");
        foreach (var step in CreateStepParams.Take(stepsAfterBasics))
        {
            await next.ClickAsync();
            await Expect(page).ToHaveURLAsync(new Regex($"step={step}$"));
        }
    });

    /// <summary>
    /// Edit League's sections after Roster, which is the page itself, and In-Season with an edit and an emptied field.
    /// </summary>
    private static readonly PageState[] EditLeagueStates =
    [
        .. new[] { "draft", "in-season", "advanced", "general" }.Select(section => new PageState($"section-{section}", page => OpenEditLeagueSectionAsync(page, section))),
        new("invalid-change", async page =>
        {
            await OpenEditLeagueSectionAsync(page, "in-season");
            await page.Locator("#minimumBidAmount").FillAsync("5");
            await page.Locator("#willReleaseDroppableGames").FillAsync("");
            await Expect(page.Locator("#saveBar")).ToBeVisibleAsync();
            // The bar sticks to the window's bottom, which would draw it across the middle of a shot of the whole page.
            await page.EvaluateAsync("() => window.scrollTo(0, document.documentElement.scrollHeight)");
        }),
    ];

    private static async Task OpenEditLeagueSectionAsync(IPage page, string section)
    {
        await page.GotoAsync($"{new Uri(page.Url).AbsolutePath}?section={section}");
        var leagueYearName = page.Locator("#leagueYearName");
        await leagueYearName.WaitForAsync(new() { State = WaitForSelectorState.Attached });
        if (await leagueYearName.IsVisibleAsync())
        {
            throw new InvalidOperationException("This build's Edit League has no sections, or didn't open the one asked for.");
        }
    }

    private static readonly Item[] Items =
    [
        // Logged out.
        new("welcome-logged-out", _ => "/", _ => null),
        new("about-logged-out", _ => "/about", _ => null),

        // Signed in as the post-draft league's manager, a Plus user.
        new("home", _ => "/home", d => d.ManagerUserID),
        new("home-unconfirmed-email", _ => "/home", d => d.UnconfirmedUserID),
        new("about", _ => "/about", d => d.ManagerUserID),
        new("discord-bot", _ => "/discord-bot", d => d.ManagerUserID),
        new("how-to-play", _ => "/how-to-play", d => d.ManagerUserID),
        new("faq", _ => "/faq", d => d.ManagerUserID),
        new("site-updates", _ => "/site-updates", d => d.ManagerUserID),
        new("contact", _ => "/contact", d => d.ManagerUserID),
        new("community", _ => "/community", d => d.ManagerUserID),
        new("fantasy-critic-plus", _ => "/fantasy-critic-plus", d => d.ManagerUserID),
        new("not-found", _ => "/no-such-page", d => d.ManagerUserID),
        new("master-games", _ => "/games", d => d.ManagerUserID),
        new("master-game", d => $"/master-game/{d.MasterGameID}", d => d.ManagerUserID),
        new("game-changes", _ => "/game-changes", d => d.ManagerUserID),
        new("most-desired-reviews", _ => "/most-desired-reviews", d => d.ManagerUserID),
        new("advanced-game-stats", _ => "/advanced-game-stats", d => d.ManagerUserID),
        new("top-bids-and-drops", _ => "/top-bids-and-drops", d => d.ManagerUserID),
        new("public-leagues", _ => "/public-leagues", d => d.ManagerUserID),
        new("master-game-request", _ => "/master-game-request", d => d.ManagerUserID),
        new("master-game-change-request", _ => "/master-game-change-request", d => d.ManagerUserID),
        new("create-league", _ => "/create-league", d => d.ManagerUserID, States: CreateLeagueSteps),
        new("create-conference", _ => "/create-conference", d => d.ManagerUserID, States: CreateConferenceSteps),

        // Leagues.
        new("league-pre-draft-manager", d => $"/league/{d.PreDraftLeagueID}/{d.Year}", d => d.PreDraftManagerUserID),
        new("league-drafting-manager", d => $"/league/{d.DraftingLeagueID}/{d.Year}", d => d.DraftingManagerUserID),
        new("league-drafting-next-player", d => $"/league/{d.DraftingLeagueID}/{d.Year}", d => d.NextToDraftUserID),
        new("league-manager", d => $"/league/{d.LeagueID}/{d.Year}", d => d.ManagerUserID),
        new("league-player", d => $"/league/{d.LeagueID}/{d.Year}", d => d.PlayerUserID),
        new("edit-league", d => $"/edit-league/{d.LeagueID}/{d.Year}", d => d.ManagerUserID, States: EditLeagueStates),
        new("manage-drafts", d => $"/manage-drafts/{d.LeagueID}/{d.Year}", d => d.ManagerUserID),
        new("league-history", d => $"/league-history/{d.LeagueID}/{d.Year}", d => d.ManagerUserID),
        new("league-all-time-stats", d => $"/league-all-time-stats/{d.LeagueID}", d => d.ManagerUserID),
        new("publisher", d => $"/publisher/{d.PublisherID}", d => d.ManagerUserID),
        new("publisher-not-found", _ => $"/publisher/{Guid.Empty}", d => d.ManagerUserID),

        // Conference.
        new("conference-manager", d => $"/conference/{d.ConferenceID}/{d.Year}", d => d.ConferenceManagerUserID),
        new("conference-history", d => $"/conference-history/{d.ConferenceID}/{d.Year}", d => d.ConferenceManagerUserID),

        // Critics Royale.
        new("critics-royale", _ => "/critics-royale", d => d.ManagerUserID),
        new("royale-publisher", d => $"/royale-publisher/{d.RoyalePublisherID}", d => d.ManagerUserID),
        new("royale-history", d => $"/royale-history/{d.ManagerUserID}", d => d.ManagerUserID),
        new("royale-group", d => $"/royale-group/{d.RoyaleGroupID}", d => d.ManagerUserID),
        new("royale-group-quarter", d => $"/royale-group/{d.RoyaleGroupID}/{d.RoyaleYear}/{d.RoyaleQuarter}", d => d.ManagerUserID),

        // Admin pages, as the local admin.
        new("admin-console", _ => "/admin-console", _ => LocalAdminUserID, page =>
        [
            // Web's own health (its database round trip, memory) and when each copy of the app started.
            page.GetByRole(AriaRole.Cell).Filter(new LocatorFilterOptions { HasText = "Database round trip" }),
            page.Locator("th:text-is('Running since') + td"),
        ], Dialogs:
        [
            new("modal-confirm", page => OtherJobAsync(page, "Expire Trades")),
            new("modal-grantSuperDrops", page => OtherJobAsync(page, "Grant Super Drops")),
        ]),
        new("admin-support-tickets", _ => "/admin-support-tickets", _ => LocalAdminUserID),
        new("admin-site-announcements", _ => "/admin-site-announcements", _ => LocalAdminUserID),
        new("active-master-game-requests", _ => "/active-master-game-requests", _ => LocalAdminUserID),
        new("active-master-game-change-requests", _ => "/active-master-game-change-requests", _ => LocalAdminUserID),
        new("pending-master-game-updates", _ => "/pending-master-game-updates", _ => LocalAdminUserID),
        new("master-game-creator", _ => "/master-game-creator", _ => LocalAdminUserID),
        new("action-processing-dry-run-results", _ => "/action-processing-dry-run-results", _ => LocalAdminUserID),
        new("master-game-editor", d => $"/master-game-editor/{d.MasterGameID}", _ => LocalAdminUserID),
    ];

    private readonly List<IAsyncDisposable> _fixtures = [];
    private ApiSession? _correctionSession;
    private Data _data = null!;

    public static IEnumerable<TestCaseData> ItemNames() => Items.Select(item => new TestCaseData(item.Name).SetArgDisplayNames(item.Name));

    [OneTimeSetUp]
    public async Task CreateData()
    {
        using var admin = new ApiSession(Factory);
        await LocalAdmin.LoginAsync(admin);

        // After the draft, with a bid, a watchlist game, a pending drop and a manager's message.
        var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, PostDraftScenario, NewCredentials);
        _fixtures.Add(league);
        await league.DraftToCompletionAsync();
        var managerUserID = (await league.Manager.Account.CurrentUserAsync()).UserID;
        await admin.Admin.GrantRoleAsync(new UserRoleRequest { UserID = managerUserID, RoleName = "PlusUser" });
        var playerUserID = (await league.Publishers[1].Session.Account.CurrentUserAsync()).UserID;
        var managerPublisher = league.Publishers[0];
        var leagueYear = await league.GetLeagueYearAsync();
        var managerGames = leagueYear.Publishers.Single(p => p.PublisherID == managerPublisher.PublisherID).Games;
        var masterGameID = managerGames.First(game => game.MasterGame is not null).MasterGame!.MasterGameID;

        var available = (await managerPublisher.Session.League.TopAvailableGamesAsync(league.Year, league.LeagueID, managerPublisher.PublisherID, null))
            .Where(game => game.IsAvailable && !game.Taken && !game.IsReleased)
            .Select(game => game.MasterGame)
            .Take(2)
            .ToList();
        await LeaguePickupActions.PlaceBidAsync(managerPublisher, available[0].MasterGameID, 5, counterPick: false);
        await managerPublisher.Session.League.AddGameToQueueAsync(new AddGameToQueueRequest { PublisherID = managerPublisher.PublisherID, MasterGameID = available[1].MasterGameID });
        await LeaguePickupActions.PlaceDropAsync(managerPublisher, managerGames.First(game => !game.CounterPick).PublisherGameID);
        await league.Manager.LeagueManager.PostNewManagerMessageAsync(new PostNewManagerMessageRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Message = "Welcome to the league. Bids process on Saturday.",
            IsPublic = true,
        });

        // Before the draft, and during it, two picks in.
        var preDraft = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, DraftScenario, NewCredentials);
        _fixtures.Add(preDraft);
        var drafting = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, DraftScenario, NewCredentials);
        _fixtures.Add(drafting);
        await drafting.DraftStandardPicksAsync(2);
        var nextToDraft = (await drafting.GetLeagueYearAsync()).Publishers.Single(publisher => publisher.NextToDraft);
        var nextToDraftSession = drafting.Publishers.Single(publisher => publisher.PublisherID == nextToDraft.PublisherID).Session;

        // A user who hasn't confirmed their email, for Home's alert.
        var unconfirmed = await NewUnconfirmedUserAsync();

        // A conference with one player besides its manager.
        var conferenceManager = await NewPlusUserAsync();
        var conferencePlayer = await NewUserAsync();
        var conferenceID = await ConferenceFixtureBuilder.CreateAsync(conferenceManager.Session, LeagueScenarios.TwoPlayerSmall, league.Year, "Screenshot Conference", "Screenshot Primary League");
        await ConferenceFixtureBuilder.InviteAndJoinAsync(conferenceManager.Session, conferencePlayer.Session, conferenceID);

        // Critics Royale: the manager's publisher with one game, and a group.
        var quarter = await league.Manager.Royale.ActiveRoyaleQuarterAsync();
        var royalePublisherID = await league.Manager.Royale.CreateRoyalePublisherAsync(new CreateRoyalePublisherRequest
        {
            Year = quarter.Year,
            Quarter = quarter.Quarter,
            PublisherName = "Screenshot Royale",
        });
        var royaleGame = (await league.Manager.Royale.PossibleMasterGamesAsync(null, royalePublisherID, RoyalePossibleMasterGamesReleaseFilter.All)).First(game => game.IsAvailable);
        await league.Manager.Royale.PurchaseGameAsync(new PurchaseRoyaleGameRequest
        {
            PublisherID = royalePublisherID,
            MasterGameID = royaleGame.MasterGame.MasterGameID,
            ExpectedCost = royaleGame.Cost,
        });
        var group = await league.Manager.RoyaleGroup.CreateManualRoyaleGroupAsync(new CreateManualRoyaleGroupRequest { GroupName = "Screenshot Group" });

        // A game request and a correction, for the request pages and the admin's lists.
        await league.Manager.Game.CreateMasterGameRequestAsync(new MasterGameRequestRequest
        {
            GameName = "Screenshot Requested Game",
            EstimatedReleaseDate = "Sometime in 2027",
            RequestNote = "Announced at a showcase, with a trailer and a store page.",
        });
        await league.Manager.Game.CreateMasterGameChangeRequestAsync(new MasterGameChangeRequestRequest
        {
            MasterGameID = masterGameID,
            RequestNote = "The release date moved to next spring.",
        });
        _correctionSession = league.Manager;

        _data = new Data(
            managerUserID,
            playerUserID,
            league.LeagueID,
            league.Year,
            managerPublisher.PublisherID,
            masterGameID,
            (await preDraft.Manager.Account.CurrentUserAsync()).UserID,
            preDraft.LeagueID,
            (await drafting.Manager.Account.CurrentUserAsync()).UserID,
            drafting.LeagueID,
            (await nextToDraftSession.Account.CurrentUserAsync()).UserID,
            unconfirmed.UserID,
            conferenceManager.UserID,
            conferenceID,
            royalePublisherID,
            group.GroupID,
            quarter.Year,
            quarter.Quarter);
    }

    [OneTimeTearDown]
    public async Task DisposeData()
    {
        // Left unanswered, the correction would block every later test that processes actions with a bid on that game.
        if (_correctionSession is not null)
        {
            foreach (var correction in await _correctionSession.Game.MyMasterGameChangeRequestsAsync())
            {
                await _correctionSession.Game.DeleteMasterGameChangeRequestAsync(new MasterGameChangeRequestDeletionRequest { RequestID = correction.RequestID });
            }
        }

        foreach (var fixture in _fixtures)
        {
            await fixture.DisposeAsync();
        }
    }

    [TestCaseSource(nameof(ItemNames))]
    public Task Capture(string name)
    {
        var item = Items.Single(i => i.Name == name);
        return CaptureAsync(item.Name, item.Path(_data), item.User(_data), item.Masks, item.Dialogs, item.States);
    }

    private static async Task OtherJobAsync(IPage page, string job)
    {
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Other Jobs" }).ClickAsync();
        // Not by role and name: in a base build from before the page gave its items role="menuitem", each has
        // bootstrap-vue-next 1.2.3's role="menu", and a menu is named only by a label.
        await page.Locator(".dropdown-menu.show button.dropdown-item").GetByText(job, new LocatorGetByTextOptions { Exact = true }).ClickAsync();
    }
}
