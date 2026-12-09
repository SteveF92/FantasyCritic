using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.Royale;

/// <summary>
/// Critics Royale in the active quarter: creating a publisher, buying, budgeting, renaming and selling, the
/// leaderboard's year and quarter menus and charts, and royale groups with invite links.
/// </summary>
public sealed class RoyaleTests : UiTestBase
{
    private static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..(prefix.Length + 9)];

    private static async Task<(Guid PublisherID, string PublisherName, PossibleRoyaleMasterGameViewModel Game)> NewRoyalePublisherAsync(TestUser user)
    {
        var quarter = await user.Session.Royale.ActiveRoyaleQuarterAsync();
        var publisherName = UniqueName("UI Royale");
        var publisherID = await user.Session.Royale.CreateRoyalePublisherAsync(new CreateRoyalePublisherRequest
        {
            Year = quarter.Year,
            Quarter = quarter.Quarter,
            PublisherName = publisherName,
        });
        var games = await user.Session.Royale.PossibleMasterGamesAsync(null, publisherID, RoyalePossibleMasterGamesReleaseFilter.All);
        var game = games.First(possible => possible.IsAvailable);
        return (publisherID, publisherName, game);
    }

    [Test]
    public async Task CreateAPublisher()
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/critics-royale");
        var publisherName = UniqueName("UI Royale");

        await page.GetByRole(AriaRole.Button, new() { Name = "Create Publisher" }).ClickAsync();
        var dialog = Ui.Dialog(page, "Create Publisher");
        await dialog.Locator("#publisherName").FillAsync(publisherName);
        await dialog.Locator("#publisherName").PressAsync("Enter");

        await Expect(page).ToHaveURLAsync(new Regex("/royale-publisher/[0-9a-f-]{36}$"));
        await Expect(Ui.Heading(page, publisherName, 1)).ToBeVisibleAsync();
    }

    [Test]
    public async Task BuyBudgetRenameAndSell()
    {
        var user = await NewUserAsync();
        var (publisherID, _, game) = await NewRoyalePublisherAsync(user);
        var page = await NewSignedInPageAsync(user, $"/royale-publisher/{publisherID}");
        var gameName = game.MasterGame.GameName;

        await page.GetByRole(AriaRole.Button, new() { Name = "Purchase a Game" }).ClickAsync();
        var purchase = Ui.Dialog(page, "Purchase Game");
        await purchase.GetByLabel("Game Name", new() { Exact = true }).FillAsync(gameName);
        await purchase.GetByRole(AriaRole.Button, new() { Name = "Search Game" }).ClickAsync();
        await purchase.GetByRole(AriaRole.Button, new() { Name = $"Select {gameName}", Exact = true }).First.ClickAsync();
        var selectedGame = purchase.GetByRole(AriaRole.Region);
        await Expect(selectedGame.GetByRole(AriaRole.Heading, new() { Name = gameName, Exact = true })).ToBeVisibleAsync();
        await selectedGame.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Purchase Game for ") }).ClickAsync();
        await Expect(page.GetByText($"{gameName} was purchased for $")).ToBeVisibleAsync();
        await Expect(selectedGame).ToBeHiddenAsync();
        await purchase.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
        await Expect(purchase).ToBeHiddenAsync();
        // The Action History table names the game too, so the games row is the one with a Sell button.
        var row = page.GetByRole(AriaRole.Row).Filter(new() { HasText = gameName }).Filter(new() { Has = page.GetByRole(AriaRole.Button, new() { Name = "Sell" }) });
        await Expect(row).ToBeVisibleAsync();

        await row.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Set advertising budget: ") }).ClickAsync();
        var budget = Ui.Dialog(page, "Set Advertising Budget");
        await budget.GetByRole(AriaRole.Spinbutton, new() { Name = "Budget" }).FillAsync("2");
        await budget.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Expect(row).ToContainTextAsync("$2.00");

        await page.GetByRole(AriaRole.Button, new() { Name = "Change Publisher Name" }).ClickAsync();
        var rename = Ui.Dialog(page, "Change Publisher Name");
        await rename.Locator("#newPublisherName").FillAsync("UI Renamed Royale");
        await rename.Locator("#newPublisherName").PressAsync("Enter");
        await Expect(page.GetByText("Publisher name changed.")).ToBeVisibleAsync();
        await Expect(Ui.Heading(page, "UI Renamed Royale", 1)).ToBeVisibleAsync();

        await row.GetByRole(AriaRole.Button, new() { Name = "Sell" }).ClickAsync();
        await Ui.Dialog(page, "Sell Game").GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Expect(page.GetByText($"{gameName} was sold for $")).ToBeVisibleAsync();
        await Expect(row).ToHaveCountAsync(0);
    }

    /// <summary>
    /// Below md the modal is full screen: its header stays in view while the list scrolls under it. A purchase made
    /// straight from the list it opens with puts focus back on the game's Select button.
    /// </summary>
    [Test]
    public async Task PurchaseAGameOnAPhone()
    {
        var user = await NewUserAsync();
        var (publisherID, _, game) = await NewRoyalePublisherAsync(user);
        var page = await NewSignedInPageAsync(user, $"/royale-publisher/{publisherID}", new ViewportSize { Width = 375, Height = 812 });
        var gameName = game.MasterGame.GameName;

        await page.GetByRole(AriaRole.Button, new() { Name = "Purchase a Game" }).ClickAsync();
        var purchase = Ui.Dialog(page, "Purchase Game");
        var close = purchase.GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true });
        var selectButtons = purchase.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Select ") });
        await Expect(selectButtons.First).ToBeVisibleAsync();
        await selectButtons.Last.ScrollIntoViewIfNeededAsync();
        await Expect(close).ToBeInViewportAsync();

        var select = purchase.GetByRole(AriaRole.Button, new() { Name = $"Select {gameName}", Exact = true }).First;
        await select.ClickAsync();
        var selectedGame = purchase.GetByRole(AriaRole.Region);
        await selectedGame.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Purchase Game for ") }).ClickAsync();
        await Expect(page.GetByText($"{gameName} was purchased for $")).ToBeVisibleAsync();
        await Expect(selectedGame).ToBeHiddenAsync();
        await Expect(select).ToBeFocusedAsync();
        await Expect(close).ToBeInViewportAsync();
    }

    /// <summary>
    /// Full screen, the header's arrow and the browser's Back both go from the chosen game to the list, then from the list
    /// to the page. Back from a link in the modal comes straight back to the page.
    /// </summary>
    [Test]
    public async Task GoBackThroughPurchaseGameOnAPhone()
    {
        var user = await NewUserAsync();
        var (publisherID, _, _) = await NewRoyalePublisherAsync(user);
        var path = $"/royale-publisher/{publisherID}";
        var page = await NewSignedInPageAsync(user, path, new ViewportSize { Width = 375, Height = 812 });
        var open = page.GetByRole(AriaRole.Button, new() { Name = "Purchase a Game" });
        var purchase = Ui.Dialog(page, "Purchase Game");
        var close = purchase.GetByRole(AriaRole.Button, new() { Name = "Close", Exact = true });
        // Only the arrow: the modal's own Go Back is for when it's a box.
        var goBack = purchase.GetByRole(AriaRole.Button, new() { Name = "Go Back", Exact = true });
        var select = purchase.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Select ") }).Last;
        var selectedGame = purchase.GetByRole(AriaRole.Region);

        await open.ClickAsync();
        await select.ClickAsync();
        await Expect(selectedGame).ToBeInViewportAsync();
        await Expect(goBack).ToHaveCountAsync(1);
        await goBack.ClickAsync();
        await Expect(selectedGame).ToBeHiddenAsync();
        await Expect(select).ToBeFocusedAsync();
        await Expect(select).ToBeInViewportAsync();

        await select.ClickAsync();
        await Expect(selectedGame).ToBeVisibleAsync();
        await page.GoBackAsync();
        await Expect(selectedGame).ToBeHiddenAsync();
        await Expect(close).ToBeVisibleAsync();
        await page.GoBackAsync();
        await Expect(purchase).ToBeHiddenAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"{path}$"));

        await open.ClickAsync();
        await close.ClickAsync();
        await Expect(purchase).ToBeHiddenAsync();

        await open.ClickAsync();
        await select.ClickAsync();
        await selectedGame.GetByRole(AriaRole.Link, new() { Name = "View full details" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/master-game/"));
        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"{path}$"));
        await Expect(open).ToBeVisibleAsync();
        await Expect(purchase).ToBeHiddenAsync();
    }

    /// <summary>
    /// A month of points history, which the charts need and the local database doesn't have.
    /// </summary>
    private static JsonArray Statistics(int year) =>
        new(Enumerable.Range(1, 6).Select(day => (JsonNode)new JsonObject { ["date"] = $"{year}-10-{day:00}", ["fantasyPoints"] = day * 3 }).ToArray());

    [Test]
    public async Task LeaderboardQuarterMenusAndCharts()
    {
        var user = await NewUserAsync();
        var (publisherID, _, _) = await NewRoyalePublisherAsync(user);
        var quarter = await user.Session.Royale.ActiveRoyaleQuarterAsync();
        var page = await NewPageAsync();
        await Ui.PlantJsonAsync(page, $"**/api/Royale/RoyaleData/{quarter.Year}/{quarter.Quarter}", async route =>
        {
            var data = await Ui.FetchJsonAsync(route);
            data["topPublishers"] = new JsonArray(
                new JsonObject { ["publisherID"] = Guid.NewGuid().ToString(), ["publisherName"] = "Chart Publisher A", ["statistics"] = Statistics(quarter.Year), ["publisherGames"] = new JsonArray() },
                new JsonObject { ["publisherID"] = Guid.NewGuid().ToString(), ["publisherName"] = "Chart Publisher B", ["statistics"] = Statistics(quarter.Year), ["publisherGames"] = new JsonArray() });
            return data;
        });
        await Ui.PlantJsonAsync(page, $"**/api/Royale/GetRoyalePublisher/{publisherID}", async route =>
        {
            var publisher = await Ui.FetchJsonAsync(route);
            publisher["statistics"] = Statistics(quarter.Year);
            return publisher;
        });
        await page.GotoAsync($"/dev/sign-in-as?userId={user.UserID}&returnUrl=/critics-royale");
        await Expect(Ui.Heading(page, $"Leaderboards {quarter.Year}-Q{quarter.Quarter}")).ToBeVisibleAsync();
        await Expect(Ui.Heading(page, "Top 10 Publisher Statistics")).ToBeVisibleAsync();
        await Ui.WaitUntilAsync(async () => await Ui.DrawnPixelsAsync(page.Locator("canvas").First) > 1000, "the top 10 chart to draw");

        var previousYear = quarter.Year - 1;
        await page.GetByRole(AriaRole.Button, new() { Name = quarter.Year.ToString(), Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = previousYear.ToString(), Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = $"Q{quarter.Quarter}", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = $"{previousYear}-Q3" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/critics-royale/{previousYear}/3$"));
        await Expect(Ui.Heading(page, $"Leaderboards {previousYear}-Q3")).ToBeVisibleAsync();

        await page.GotoAsync($"/royale-publisher/{publisherID}");
        await Ui.WaitUntilAsync(async () => await Ui.DrawnPixelsAsync(page.Locator("canvas").First) > 1000, "the publisher chart to draw");
    }

    [Test]
    public async Task MissingGroupSaysSo()
    {
        var page = await NewPageAsync();
        await page.GotoAsync($"/royale-group/{Guid.NewGuid()}");
        await Expect(page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Group not found." })).ToBeVisibleAsync();

        await page.GotoAsync($"/royale-group/{Guid.NewGuid()}/2026/1");
        await Expect(page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Group or quarter not found." })).ToBeVisibleAsync();
    }

    [Test]
    public async Task GroupInviteJoinLeaveAndRemove()
    {
        var manager = await NewUserAsync();
        var page = await NewSignedInPageAsync(manager, "/critics-royale");
        var groupName = UniqueName("UI Group");

        await page.GetByRole(AriaRole.Button, new() { Name = "Create Group" }).ClickAsync();
        var create = Ui.Dialog(page, "Create Royale Group");
        await create.Locator("#newGroupName").FillAsync(groupName);
        await create.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/royale-group/[0-9a-f-]{36}$"));
        await Expect(Ui.Heading(page, groupName, 1)).ToBeVisibleAsync();
        var groupPath = new Uri(page.Url).AbsolutePath;

        await page.GetByRole(AriaRole.Button, new() { Name = "Invite Links" }).ClickAsync();
        var invites = Ui.Dialog(page, "Invite Links");
        await invites.GetByRole(AriaRole.Button, new() { Name = "Create Invite Link" }).ClickAsync();
        var link = invites.Locator("input[readonly]");
        await Expect(link).ToHaveCountAsync(1);
        var invitePath = new Uri(await link.InputValueAsync()).PathAndQuery;

        // One player joins and then leaves.
        var leaver = await NewUserAsync();
        var leaverPage = await NewSignedInPageAsync(leaver, invitePath);
        await leaverPage.GetByRole(AriaRole.Button, new() { Name = "Join Group" }).ClickAsync();
        await Expect(leaverPage.GetByText("You have joined the group!")).ToBeVisibleAsync();
        await Expect(leaverPage.GetByRole(AriaRole.Table)).ToContainTextAsync(leaver.DisplayName);
        await leaverPage.GetByRole(AriaRole.Button, new() { Name = "Leave Group" }).ClickAsync();
        var leaveConfirm = leaverPage.GetByRole(AriaRole.Dialog).Filter(new() { HasText = "Are you sure you want to leave this group?" });
        await leaveConfirm.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Expect(leaverPage).ToHaveURLAsync(new Regex("/critics-royale(/[0-9]+/[0-9])?$"));

        // Another joins and the manager removes them.
        var removed = await NewUserAsync();
        var removedPage = await NewSignedInPageAsync(removed, invitePath);
        await removedPage.GetByRole(AriaRole.Button, new() { Name = "Join Group" }).ClickAsync();
        await Expect(removedPage.GetByText("You have joined the group!")).ToBeVisibleAsync();

        await page.GotoAsync(groupPath);
        var members = page.GetByRole(AriaRole.Table);
        await Expect(members).Not.ToContainTextAsync(leaver.DisplayName);
        var removedRow = members.GetByRole(AriaRole.Row).Filter(new() { HasText = removed.DisplayName });
        await removedRow.GetByRole(AriaRole.Button, new() { Name = "Remove" }).ClickAsync();
        var removeConfirm = page.GetByRole(AriaRole.Dialog).Filter(new() { HasText = "Are you sure you want to remove this member?" });
        await removeConfirm.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Expect(removedRow).ToHaveCountAsync(0);
    }
}
