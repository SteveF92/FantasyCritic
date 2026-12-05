using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.ReadOnly;

/// <summary>
/// Every page that only reads renders its heading without a browser problem, logged out and in, wide and phone-sized.
/// The pages the client refresh's page pass has finished also pass axe's scan.
/// </summary>
public sealed class RouteSmokeTests : UiTestBase
{
    private static readonly ViewportSize Desktop = new() { Width = 1280, Height = 900 };
    private static readonly ViewportSize Phone = new() { Width = 375, Height = 812 };

    /// <summary>
    /// The paths the page pass has finished, without their query. A family adds its pages here when it closes.
    /// </summary>
    private static readonly HashSet<string> Accessible =
    [
        "/", "/about", "/community", "/contact", "/discord-bot", "/faq", "/fantasy-critic-plus", "/how-to-play", "/site-updates", "/no-such-page",
        "/games", "/game-changes", "/most-desired-reviews", "/top-bids-and-drops", "/public-leagues", "/advanced-game-stats",
        "/master-game-request", "/master-game-change-request",
        "/home",
        "/critics-royale",
        "/create-league", "/create-conference",
    ];

    /// <summary>
    /// The finished pages whose path ends in an ID.
    /// </summary>
    private static readonly string[] AccessiblePrefixes = ["/master-game/", "/publisher/", "/royale-publisher/", "/royale-history/", "/royale-group/", "/edit-league/", "/manage-drafts/", "/league-history/", "/league-all-time-stats/"];

    private LeagueFixture _league = null!;
    private Guid _managerUserID;
    private Guid _masterGameID;
    private string _masterGameName = null!;
    private string _publisherName = null!;
    private string _leagueName = null!;
    private Guid _royalePublisherID;
    private string _royalePublisherName = null!;
    private Guid _royaleGroupID;
    private string _royaleGroupName = null!;
    private int _royaleYear;
    private int _royaleQuarter;

    [OneTimeSetUp]
    public async Task CreateLeague()
    {
        _league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, LeagueScenarios.TwoPlayerSmall, NewCredentials);
        await _league.DraftToCompletionAsync();

        var leagueYear = await _league.GetLeagueYearAsync();
        _leagueName = leagueYear.League.LeagueName;
        var publisher = leagueYear.Publishers.Single(p => p.PublisherID == _league.Publishers[0].PublisherID);
        _publisherName = publisher.PublisherName;
        var masterGame = publisher.Games.First(game => game.MasterGame is not null).MasterGame!;
        _masterGameID = masterGame.MasterGameID;
        _masterGameName = masterGame.GameName;
        _managerUserID = (await _league.Manager.Account.CurrentUserAsync()).UserID;

        // Critics Royale: the manager's publisher with one game, and a group.
        var quarter = await _league.Manager.Royale.ActiveRoyaleQuarterAsync();
        _royaleYear = quarter.Year;
        _royaleQuarter = quarter.Quarter;
        _royalePublisherName = "UI Smoke Royale";
        _royalePublisherID = await _league.Manager.Royale.CreateRoyalePublisherAsync(new CreateRoyalePublisherRequest
        {
            Year = quarter.Year,
            Quarter = quarter.Quarter,
            PublisherName = _royalePublisherName,
        });
        var royaleGame = (await _league.Manager.Royale.PossibleMasterGamesAsync(null, _royalePublisherID, RoyalePossibleMasterGamesReleaseFilter.All)).First(game => game.IsAvailable);
        await _league.Manager.Royale.PurchaseGameAsync(new PurchaseRoyaleGameRequest
        {
            PublisherID = _royalePublisherID,
            MasterGameID = royaleGame.MasterGame.MasterGameID,
            ExpectedCost = royaleGame.Cost,
        });
        _royaleGroupName = "UI Smoke Group";
        var group = await _league.Manager.RoyaleGroup.CreateManualRoyaleGroupAsync(new CreateManualRoyaleGroupRequest { GroupName = _royaleGroupName });
        _royaleGroupID = group.GroupID;
    }

    [OneTimeTearDown]
    public async Task DisposeLeague()
    {
        await _league.DisposeAsync();
    }

    public static IEnumerable<TestCaseData> LoggedOutPages()
    {
        var pages = new (string Path, string Heading)[]
        {
            ("/", "Registration is free!"),
            ("/no-such-page", "Woops!"),
        };

        foreach (var (path, heading) in pages)
        {
            foreach (var phone in new[] { false, true })
            {
                yield return new TestCaseData(path, heading, phone).SetArgDisplayNames(path, phone ? "phone" : "desktop");
            }
        }
    }

    [TestCaseSource(nameof(LoggedOutPages))]
    public async Task LoggedOutPageRenders(string path, string heading, bool phone)
    {
        var page = await NewPageAsync(phone ? Phone : Desktop);
        await page.GotoAsync(path);

        await Expect(Ui.Heading(page, heading)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await ExpectAccessibleIfFinishedAsync(page, path);
    }

    public static IEnumerable<TestCaseData> PublicPages()
    {
        var pages = new (string Path, string Heading)[]
        {
            ("/about", "About"),
            ("/discord-bot", "Discord Bot"),
            ("/how-to-play", "How to Play"),
            ("/faq", "Frequently Asked Questions"),
            ("/site-updates", "Site updates"),
            ("/contact", "Contact"),
            ("/community", "Community"),
            ("/fantasy-critic-plus", "What is Fantasy Critic Plus?"),
            ("/games", "Master Games List"),
            ("/game-changes", "Recent Master Game Changes"),
            ("/most-desired-reviews", "Most Desired Reviews"),
            ("/advanced-game-stats", "Advanced Game Stats"),
            ("/public-leagues", "Public Leagues"),
            ("/critics-royale", "Critics Royale"),
        };

        foreach (var (path, heading) in pages)
        {
            foreach (var signedIn in new[] { false, true })
            {
                foreach (var phone in new[] { false, true })
                {
                    yield return new TestCaseData(path, heading, signedIn, phone)
                        .SetArgDisplayNames(path, signedIn ? "signed in" : "logged out", phone ? "phone" : "desktop");
                }
            }
        }
    }

    [TestCaseSource(nameof(PublicPages))]
    public async Task PublicPageRenders(string path, string heading, bool signedIn, bool phone)
    {
        var viewport = phone ? Phone : Desktop;
        var page = signedIn ? await NewSignedInPageAsync(_managerUserID, path, viewport) : await NewPageAsync(viewport);
        if (!signedIn)
        {
            await page.GotoAsync(path);
        }

        await Expect(Ui.Heading(page, heading)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await ExpectAccessibleIfFinishedAsync(page, path);
    }

    public static IEnumerable<TestCaseData> LeaguePages()
    {
        var pages = new[]
        {
            "home", "topBidsAndDrops", "league", "leagueHistory", "leagueAllTimeStats", "publisher", "mastergame", "masterGameRequest",
            "masterGameChangeRequest", "royalePublisher", "royaleHistory", "royaleGroup", "royaleGroupQuarter", "createLeague", "createConference",
            "editLeague", "manageDrafts",
        };
        foreach (var name in pages)
        {
            foreach (var phone in new[] { false, true })
            {
                yield return new TestCaseData(name, phone).SetArgDisplayNames(name, phone ? "phone" : "desktop");
            }
        }
    }

    [TestCaseSource(nameof(LeaguePages))]
    public async Task SignedInPageRenders(string name, bool phone)
    {
        var (path, heading) = name switch
        {
            "home" => ("/home", $"Welcome {(await _league.Manager.Account.CurrentUserAsync()).DisplayName}!"),
            "topBidsAndDrops" => ("/top-bids-and-drops", "Top Bids and Drops"),
            "league" => ($"/league/{_league.LeagueID}/{_league.Year}", _leagueName),
            "leagueHistory" => ($"/league-history/{_league.LeagueID}/{_league.Year}", $"{_leagueName} History ({_league.Year})"),
            "leagueAllTimeStats" => ($"/league-all-time-stats/{_league.LeagueID}", $"{_leagueName} All Time Stats"),
            "publisher" => ($"/publisher/{_league.Publishers[0].PublisherID}", _publisherName),
            "mastergame" => ($"/master-game/{_masterGameID}", _masterGameName),
            "masterGameRequest" => ("/master-game-request", "Master Game Request"),
            "masterGameChangeRequest" => ($"/master-game-change-request?mastergameid={_masterGameID}", _masterGameName),
            "royalePublisher" => ($"/royale-publisher/{_royalePublisherID}", _royalePublisherName),
            "royaleHistory" => ($"/royale-history/{_managerUserID}", "Royale History"),
            "royaleGroup" => ($"/royale-group/{_royaleGroupID}", _royaleGroupName),
            "royaleGroupQuarter" => ($"/royale-group/{_royaleGroupID}/{_royaleYear}/{_royaleQuarter}", _royaleGroupName),
            "createLeague" => ("/create-league", "Create a League"),
            "createConference" => ("/create-conference", "Create a Conference"),
            "editLeague" => ($"/edit-league/{_league.LeagueID}/{_league.Year}", "Edit League Year Settings"),
            "manageDrafts" => ($"/manage-drafts/{_league.LeagueID}/{_league.Year}", $"Manage Drafts — {_leagueName} {_league.Year}"),
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
        };

        var page = await NewSignedInPageAsync(_managerUserID, path, phone ? Phone : Desktop);

        await Expect(Ui.Heading(page, heading)).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await ExpectAccessibleIfFinishedAsync(page, path);
    }

    private static async Task ExpectAccessibleIfFinishedAsync(IPage page, string path)
    {
        var pathWithoutQuery = path.Split('?')[0];
        if (Accessible.Contains(pathWithoutQuery) || AccessiblePrefixes.Any(prefix => pathWithoutQuery.StartsWith(prefix, StringComparison.Ordinal)))
        {
            await Accessibility.ExpectNoViolationsAsync(page);
        }
    }
}
