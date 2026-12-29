using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.ReadOnly;

/// <summary>
/// The Master Games table: sorting, filtering, paging, the year select and the popovers. Sorting runs on planted rows,
/// since every local hype factor is 0.
/// </summary>
public sealed class MasterGamesTests : UiTestBase
{
    // Decimals of different lengths, so that comparing them as strings puts 91.0912 above 91.56. Each unreleased game
    // could release on any day of its window.
    private static readonly (string Name, decimal HypeFactor, string[] Tags, string MinimumReleaseDate, string MaximumReleaseDate)[] PlantedGames =
    [
        ("Delta Game", 91.0912m, ["NewGame", "NewGamingFranchise"], "2027-01-01", "2027-03-31"),
        ("Alpha Game", 100.27m, ["NewGame"], "2027-04-01", "2027-06-30"),
        ("Foxtrot Game", 9.54m, ["NewGame"], "2027-01-01", "2027-12-31"),
        ("Charlie Game", 91.56m, ["NewGamingFranchise"], "2027-02-01", "2027-02-28"),
        ("Echo Game", 0.3333m, ["Remaster"], "2027-07-01", "2027-09-30"),
        ("Bravo Game", 45m, ["NewGame"], "2027-05-15", "2027-05-15"),
    ];

    private const string ReleasedGame = "Bravo Game";

    private static Task PlantGamesAsync(IPage page) =>
        Ui.PlantJsonAsync(page, "**/api/Game/MasterGameYear/*", async route => PlantOver((await Ui.FetchJsonAsync(route)).AsArray()));

    private static JsonArray PlantOver(JsonArray realGames)
    {
        var planted = new JsonArray();
        foreach (var ((name, hypeFactor, tags, minimumReleaseDate, maximumReleaseDate), realGame) in PlantedGames.Zip(realGames))
        {
            var game = realGame!.DeepClone();
            game["gameName"] = name;
            game["dateAdjustedHypeFactor"] = hypeFactor;
            game["tags"] = new JsonArray(tags.Select(tag => (JsonNode)JsonValue.Create(tag)).ToArray());
            game["releaseDate"] = null;
            game["minimumReleaseDate"] = minimumReleaseDate;
            game["maximumReleaseDate"] = maximumReleaseDate;
            game["isReleased"] = name == ReleasedGame;
            planted.Add(game);
        }

        return planted;
    }

    private async Task<IPage> OpenWithPlantedGamesAsync()
    {
        var page = await NewPageAsync();
        await PlantGamesAsync(page);
        await page.GotoAsync("/games");
        await Expect(Ui.BodyRows(page.GetByRole(AriaRole.Table))).ToHaveCountAsync(PlantedGames.Length);
        return page;
    }

    private static Task PlantMyLeagueAsync(IPage page) =>
        Ui.PlantJsonAsync(page, new Regex(@"/api/League/MyLeagues\?"), _ => Task.FromResult<JsonNode>(new JsonArray(new JsonObject
        {
            ["leagueID"] = Guid.NewGuid().ToString(),
            ["leagueName"] = "Planted League",
            ["testLeague"] = false,
            ["userIsFollowingLeague"] = false,
            ["userIsActiveInMostRecentYearForLeague"] = true,
            ["leagueIsActiveInActiveYear"] = true,
        })));

    // The planted games in a league where none is taken and only Alpha Game is ineligible
    private static Task PlantLeagueGamesAsync(IPage page) =>
        Ui.PlantJsonAsync(page, "**/api/Game/MasterGameYearInLeagueContext/**", async route =>
        {
            var gamesUrl = Regex.Replace(route.Request.Url, @"MasterGameYearInLeagueContext/(\d+).*$", "MasterGameYear/$1");
            var games = PlantOver((await Ui.FetchJsonAsync(route, gamesUrl)).AsArray());
            return new JsonArray(games.Select(game => (JsonNode)new JsonObject
            {
                ["masterGame"] = game!.DeepClone(),
                ["taken"] = false,
                ["isEligible"] = game["gameName"]!.GetValue<string>() != "Alpha Game",
                ["isEligibleInOpenSlot"] = false,
            }).ToArray());
        });

    // Below xl the panel starts closed, and its button opens it. From xl the filters sit beside the table, always open.
    private static async Task OpenFiltersAsync(IPage page)
    {
        var toggle = page.Locator("#filter-panel-toggle");
        await Expect(page.Locator("#filter-panel-body")).ToHaveCountAsync(1);
        if (await toggle.CountAsync() == 0)
        {
            await Expect(page.Locator("#name-filter-input")).ToBeVisibleAsync();
            return;
        }

        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
        await toggle.ClickAsync();
        await Expect(page.Locator("#name-filter-input")).ToBeVisibleAsync();
    }

    // The filters are kept in the URL, and that change of query mustn't scroll as going to another page does
    [Test]
    public async Task FilteringKeepsTheScrollPosition()
    {
        var page = await OpenWithPlantedGamesAsync();
        await page.SetViewportSizeAsync(1280, 500);
        var nameFilter = page.Locator("#name-filter-input");
        await nameFilter.FocusAsync();
        await page.EvaluateAsync("window.scrollTo(0, 100)");
        await Expect(nameFilter).ToBeInViewportAsync();
        Assert.That(await page.EvaluateAsync<int>("Math.round(window.scrollY)"), Is.EqualTo(100));

        // Every planted game matches, so the page keeps its height
        await nameFilter.PressSequentiallyAsync("Game");
        await Expect(page).ToHaveURLAsync(new Regex(@"\?.*Game"));
        // The router scrolls just after it changes the URL
        await page.WaitForTimeoutAsync(500);

        Assert.That(await page.EvaluateAsync<int>("Math.round(window.scrollY)"), Is.EqualTo(100));
    }

    [Test]
    public async Task HypeFactorSortsNumerically()
    {
        var page = await OpenWithPlantedGamesAsync();
        var table = page.GetByRole(AriaRole.Table);

        var descending = Ui.Numbers(await Ui.ColumnTextsAsync(table, "Hype Factor"));
        Assert.That(descending, Is.EqualTo(new[] { 100.3m, 91.6m, 91.1m, 45m, 9.5m, 0.3m }));

        await table.GetByRole(AriaRole.Columnheader, new() { Name = "Hype Factor" }).ClickAsync();
        await Expect(table.Locator("tbody tr").First).ToContainTextAsync("Echo Game");
        var ascending = Ui.Numbers(await Ui.ColumnTextsAsync(table, "Hype Factor"));
        Assert.That(ascending, Is.EqualTo(new[] { 0.3m, 9.5m, 45m, 91.1m, 91.6m, 100.3m }));
    }

    [Test]
    public async Task SortSelectsChooseColumnAndDirection()
    {
        var page = await OpenWithPlantedGamesAsync();
        var table = page.GetByRole(AriaRole.Table);
        var direction = page.GetByRole(AriaRole.Combobox).Filter(new() { HasText = "Desc" });

        await page.GetByRole(AriaRole.Combobox, new() { Name = "Sort", Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = "Name" });
        await direction.SelectOptionAsync(new SelectOptionValue { Label = "Asc" });

        await Expect(table.Locator("tbody tr").First).ToContainTextAsync("Alpha Game");
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Is.EqualTo(new[] { "Alpha Game", "Bravo Game", "Charlie Game", "Delta Game", "Echo Game", "Foxtrot Game" }));

        await direction.SelectOptionAsync(new SelectOptionValue { Label = "Desc" });
        await Expect(table.Locator("tbody tr").First).ToContainTextAsync("Foxtrot Game");
    }

    [Test]
    public async Task NameFilterNarrowsTheRows()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var rows = Ui.BodyRows(page.GetByRole(AriaRole.Table));
        var name = page.GetByRole(AriaRole.Searchbox, new() { Name = "Name" });

        await name.FillAsync("charlie");
        await Expect(rows).ToHaveCountAsync(1);
        await Expect(rows).ToContainTextAsync("Charlie Game");

        // The box searches names only, so a tag's name finds nothing.
        await name.FillAsync("Remaster");
        await Expect(rows).ToHaveCountAsync(0);

        await name.FillAsync("");
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length);
    }

    [Test]
    public async Task TagFilterNeedsEveryChosenTag()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var table = page.GetByRole(AriaRole.Table);
        var rows = Ui.BodyRows(table);
        var tags = page.GetByPlaceholder("Add Tags");

        await tags.ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = "New Gaming Franchise", Exact = true }).ClickAsync();
        await Expect(rows).ToHaveCountAsync(2);
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Is.EquivalentTo(new[] { "Delta Game", "Charlie Game" }));

        await page.GetByRole(AriaRole.Option, new() { Name = "New Game", Exact = true }).ClickAsync();
        await Expect(rows).ToHaveCountAsync(1);
        await Expect(rows).ToContainTextAsync("Delta Game");

        // The second choice, any of the tags, keeps every game with either one.
        await page.Keyboard.PressAsync("Escape");
        await page.Locator("#tag-match-input label").Last.ClickAsync();
        await Expect(rows).ToHaveCountAsync(5);
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Does.Not.Contain("Echo Game"));
    }

    [Test]
    public async Task TagMatchChoiceWaitsForTwoTags()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var tagMatch = page.Locator("#tag-match-input input");
        await Expect(tagMatch.First).ToBeDisabledAsync();

        await page.GetByPlaceholder("Add Tags").ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = "New Game", Exact = true }).ClickAsync();
        await Expect(tagMatch.First).ToBeDisabledAsync();

        await page.GetByRole(AriaRole.Option, new() { Name = "Remaster", Exact = true }).ClickAsync();
        await Expect(tagMatch.First).ToBeEnabledAsync();
        await Expect(tagMatch.Last).ToBeEnabledAsync();
    }

    [Test]
    public async Task ReleaseDateRangeKeepsGamesThatCouldReleaseInIt()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var table = page.GetByRole(AriaRole.Table);
        var rows = Ui.BodyRows(table);
        var from = page.Locator("#release-date-from-input");
        var to = page.Locator("#release-date-to-input");

        // Mid-March to mid-April: the end of Delta's window, the start of Alpha's, and Foxtrot's whole year
        await from.FillAsync("2027-03-15");
        await to.FillAsync("2027-04-15");
        await Expect(rows).ToHaveCountAsync(3);
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Is.EquivalentTo(new[] { "Delta Game", "Alpha Game", "Foxtrot Game" }));

        // Either end can be left open
        await from.FillAsync("2027-07-01");
        await to.FillAsync("");
        await Expect(rows).ToHaveCountAsync(2);
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Is.EquivalentTo(new[] { "Foxtrot Game", "Echo Game" }));

        await from.FillAsync("");
        await to.FillAsync("2027-01-31");
        await Expect(rows).ToHaveCountAsync(2);
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Is.EquivalentTo(new[] { "Delta Game", "Foxtrot Game" }));

        await to.FillAsync("");
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length);
    }

    [Test]
    public async Task FiltersGoIntoTheUrlAndComeBackOnReload()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var rows = Ui.BodyRows(page.GetByRole(AriaRole.Table));

        await page.GetByRole(AriaRole.Searchbox, new() { Name = "Name" }).FillAsync("charlie");
        await page.Locator("#release-date-from-input").FillAsync("2027-02-15");
        await Expect(page).ToHaveURLAsync(new Regex(@"/games\?.*name=charlie"));
        await Expect(page).ToHaveURLAsync(new Regex(@"from=2027-02-15"));

        await page.ReloadAsync();
        await Expect(rows).ToHaveCountAsync(1);
        await Expect(rows).ToContainTextAsync("Charlie Game");
        await OpenFiltersAsync(page);
        await Expect(page.GetByRole(AriaRole.Searchbox, new() { Name = "Name" })).ToHaveValueAsync("charlie");
        await Expect(page.Locator("#release-date-from-input")).ToHaveValueAsync("2027-02-15");
    }

    [Test]
    public async Task UrlWithFiltersOpensFiltered()
    {
        var page = await OpenWithPlantedGamesAsync();
        var table = page.GetByRole(AriaRole.Table);

        // Any of the two tags, so every game but the one tagged only Remaster
        await page.GotoAsync("/games?tags=NewGame,NewGamingFranchise&match=any");
        await Expect(Ui.BodyRows(table)).ToHaveCountAsync(5);
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Does.Not.Contain("Echo Game"));
        await OpenFiltersAsync(page);
        await Expect(page.Locator("#tag-match-input input").Last).ToBeCheckedAsync();

        // A plain /games has none
        await page.GotoAsync("/games");
        await Expect(Ui.BodyRows(table)).ToHaveCountAsync(PlantedGames.Length);
    }
    [Test]
    public async Task CountFollowsTheFilters()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var count = page.Locator("#result-count");

        // Shown only while a filter is set
        await Expect(count).ToHaveCountAsync(0);

        // Found by its numbers, the games shown and the games in the list, whatever words are put around them
        await page.GetByRole(AriaRole.Searchbox, new() { Name = "Name" }).FillAsync("charlie");
        await Expect(count).ToHaveTextAsync(new Regex($@"\b1\b.*\b{PlantedGames.Length}\b"));
    }

    [Test]
    public async Task NoMatchShowsAMessageAndClearFiltersBringsBackEveryGame()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var clear = page.Locator("#clear-filters-button");
        await Expect(clear).ToHaveCountAsync(0);

        var name = page.GetByRole(AriaRole.Searchbox, new() { Name = "Name" });
        await name.FillAsync("no game is called this");
        await Expect(page.Locator("#no-matching-games")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Table)).ToHaveCountAsync(0);

        await page.Locator("#release-date-from-input").FillAsync("2027-02-15");
        await clear.ClickAsync();

        await Expect(Ui.BodyRows(page.GetByRole(AriaRole.Table))).ToHaveCountAsync(PlantedGames.Length);
        await Expect(page.Locator("#no-matching-games")).ToHaveCountAsync(0);
        await Expect(name).ToHaveValueAsync("");
        await Expect(page.Locator("#release-date-from-input")).ToHaveValueAsync("");
        await Expect(clear).ToHaveCountAsync(0);
        await Expect(page).ToHaveURLAsync(new Regex(@"/games$"));
    }

    [Test]
    public async Task ClosedPanelShowsTheFiltersAsChipsThatRemoveThem()
    {
        var page = await OpenWithPlantedGamesAsync();
        var rows = Ui.BodyRows(page.GetByRole(AriaRole.Table));

        // Narrower than xl, where the panel opens and closes
        await page.SetViewportSizeAsync(1100, 800);
        await page.GotoAsync("/games?name=game&tags=NewGamingFranchise&from=2027-03-15");
        await Expect(rows).ToHaveCountAsync(1);
        await Expect(page.Locator("#filter-panel-toggle")).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(page.Locator("#name-filter-input")).ToBeHiddenAsync();

        // With a second tag the all-or-any choice joins the chips, and works from there
        await page.GotoAsync("/games?name=game&tags=NewGamingFranchise,Remaster&from=2027-03-15");
        await Expect(rows).ToHaveCountAsync(0);
        await page.Locator("#tag-match-summary-input label").Last.ClickAsync();
        await Expect(rows).ToHaveCountAsync(2);
        await Expect(page).ToHaveURLAsync(new Regex("match=any"));
        await page.Locator("#tag-match-summary-input label").First.ClickAsync();
        await Expect(page).Not.ToHaveURLAsync(new Regex("match="));
        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Remaster" }).ClickAsync();
        await Expect(page.Locator("#tag-match-summary-input")).ToHaveCountAsync(0);
        await Expect(rows).ToHaveCountAsync(1);

        await page.GetByRole(AriaRole.Button, new() { Name = "Remove New Gaming Franchise" }).ClickAsync();
        await Expect(rows).ToHaveCountAsync(5);
        await Expect(page).Not.ToHaveURLAsync(new Regex("tags="));

        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Release Date: 2027-03-15 –" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Name: game" }).ClickAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length);
        await Expect(page).ToHaveURLAsync(new Regex(@"/games$"));
        await Expect(page.Locator(".filter-chips button")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task UnreleasedOnlyIsAFilterLikeTheOthers()
    {
        var page = await OpenWithPlantedGamesAsync();
        await OpenFiltersAsync(page);
        var table = page.GetByRole(AriaRole.Table);
        var rows = Ui.BodyRows(table);
        var unreleasedOnly = page.GetByRole(AriaRole.Checkbox, new() { Name = "Show only unreleased games" });

        // It counts against the whole list, and is in the URL
        await unreleasedOnly.CheckAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length - 1);
        Assert.That(await Ui.ColumnTextsAsync(table, "Name"), Does.Not.Contain(ReleasedGame));
        await Expect(page.Locator("#result-count")).ToHaveTextAsync(new Regex($@"\b{PlantedGames.Length - 1}\b.*\b{PlantedGames.Length}\b"));
        await Expect(page).ToHaveURLAsync(new Regex("unreleased=true"));

        await page.ReloadAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length - 1);
        await Expect(unreleasedOnly).ToBeCheckedAsync();

        // It has a chip while the panel is closed
        await page.SetViewportSizeAsync(1100, 800);
        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Show only unreleased games" }).ClickAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length);
        await Expect(page).ToHaveURLAsync(new Regex(@"/games$"));

        await OpenFiltersAsync(page);
        await unreleasedOnly.CheckAsync();
        await page.Locator("#clear-filters-button").ClickAsync();
        await Expect(unreleasedOnly).Not.ToBeCheckedAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length);
    }

    [Test]
    public async Task LeagueFiltersCountAndResetWithTheOthers()
    {
        var user = await NewPlusUserAsync();
        var page = await NewPageAsync();
        await PlantGamesAsync(page);
        await PlantMyLeagueAsync(page);
        await PlantLeagueGamesAsync(page);
        await page.GotoAsync($"/dev/sign-in-as?userId={user.UserID}&returnUrl={Uri.EscapeDataString("/games")}");
        await OpenFiltersAsync(page);

        var rows = Ui.BodyRows(page.GetByRole(AriaRole.Table));
        var count = page.Locator("#result-count");
        var reset = page.Locator("#clear-filters-button");
        var league = page.GetByRole(AriaRole.Combobox, new() { Name = "View Games for League" });
        var eligibleOnly = page.GetByRole(AriaRole.Radio, new() { Name = "Show only eligible games" });
        var takenOnly = page.GetByRole(AriaRole.Radio, new() { Name = "Show only games currently taken" });
        var unreleasedOnly = page.GetByRole(AriaRole.Checkbox, new() { Name = "Show only unreleased games" });

        // The league is which list to show, not a filter on it
        await league.SelectOptionAsync(new SelectOptionValue { Label = "Planted League" });
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length);
        await Expect(reset).ToHaveCountAsync(0);

        await eligibleOnly.CheckAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length - 1);
        await Expect(count).ToHaveTextAsync(new Regex($@"\b{PlantedGames.Length - 1}\b.*\b{PlantedGames.Length}\b"));

        // The league's own button leaves the filters that aren't the league's
        await unreleasedOnly.CheckAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length - 2);
        await page.GetByRole(AriaRole.Button, new() { Name = "Clear League Filter" }).ClickAsync();
        await Expect(eligibleOnly).Not.ToBeCheckedAsync();
        await Expect(unreleasedOnly).ToBeCheckedAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length - 1);

        // A league filter that leaves nothing gives the message, not an empty table
        await takenOnly.CheckAsync();
        await Expect(page.Locator("#no-matching-games")).ToBeVisibleAsync();

        await reset.ClickAsync();
        await Expect(rows).ToHaveCountAsync(PlantedGames.Length);
        await Expect(takenOnly).Not.ToBeCheckedAsync();
        await Expect(unreleasedOnly).Not.ToBeCheckedAsync();
        await Expect(league.Locator("option:checked")).ToHaveTextAsync("Planted League");
        await Expect(reset).ToHaveCountAsync(0);
    }

    [Test]
    public async Task PagesThroughTheRealList()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/games");
        var rows = Ui.BodyRows(page.GetByRole(AriaRole.Table));
        await Expect(rows).ToHaveCountAsync(50);

        await page.GetByRole(AriaRole.Combobox, new() { Name = "Per page" }).SelectOptionAsync("10");
        await Expect(rows).ToHaveCountAsync(10);
        var firstOnPageOne = await rows.First.TextContentAsync();

        await Ui.PageButton(page, 2).First.ClickAsync();
        await Expect(rows.First).Not.ToHaveTextAsync(firstOnPageOne!);
        await Expect(rows).ToHaveCountAsync(10);
    }

    [Test]
    public async Task YearSelectLoadsThatYear()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/games");
        var year = page.GetByRole(AriaRole.Combobox).Filter(new() { Has = page.GetByRole(AriaRole.Option, new() { Name = "2018", Exact = true }) });
        await Expect(Ui.BodyRows(page.GetByRole(AriaRole.Table)).First).ToBeVisibleAsync();

        var currentYear = await year.InputValueAsync();

        // The local database only has master games for the current year, so another year's table is empty.
        await page.RunAndWaitForRequestAsync(() => year.SelectOptionAsync("2025"), new Regex("/api/Game/MasterGameYear/2025$"));
        await Expect(year).ToHaveValueAsync("2025");
        await Expect(Ui.BodyRows(page.GetByRole(AriaRole.Table))).ToHaveCountAsync(0);

        await page.RunAndWaitForRequestAsync(() => year.SelectOptionAsync(currentYear), new Regex($"/api/Game/MasterGameYear/{currentYear}$"));
        await Expect(Ui.BodyRows(page.GetByRole(AriaRole.Table))).ToHaveCountAsync(50);
    }

    [Test]
    public async Task AnotherYearClearsTheChosenLeague()
    {
        var user = await NewPlusUserAsync();
        var page = await NewPageAsync();
        await PlantMyLeagueAsync(page);
        await Ui.PlantJsonAsync(page, "**/api/Game/MasterGameYearInLeagueContext/**", _ => Task.FromResult<JsonNode>(new JsonArray()));
        await page.GotoAsync($"/dev/sign-in-as?userId={user.UserID}&returnUrl={Uri.EscapeDataString("/games")}");
        await OpenFiltersAsync(page);

        var league = page.GetByRole(AriaRole.Combobox, new() { Name = "View Games for League" });
        await league.SelectOptionAsync(new SelectOptionValue { Label = "Planted League" });
        var eligibleOnly = page.GetByRole(AriaRole.Radio, new() { Name = "Show only eligible games" });
        await eligibleOnly.CheckAsync();

        // The league belongs to the year it was chosen in, so another year starts without it or its filters.
        var year = page.Locator("#master-games-year");
        await page.RunAndWaitForRequestAsync(() => year.SelectOptionAsync("2025"), new Regex("/api/Game/MasterGameYear/2025$"));
        await Expect(league.Locator("option:checked")).ToHaveTextAsync("-- none --");
        await Expect(eligibleOnly).ToBeHiddenAsync();

        await league.SelectOptionAsync(new SelectOptionValue { Label = "Planted League" });
        await Expect(eligibleOnly).Not.ToBeCheckedAsync();
    }

    [Test]
    public async Task GamePopoverOpensAndCloses()
    {
        var page = await OpenWithPlantedGamesAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Charlie Game" }).ClickAsync();
        var popover = Ui.Popover(page);
        await Expect(popover).ToBeVisibleAsync();
        await Expect(popover.GetByRole(AriaRole.Heading, new() { Name = "Charlie Game" })).ToBeVisibleAsync();

        await Ui.Heading(page, "Master Games List").ClickAsync();
        await Expect(popover).ToBeHiddenAsync();
    }

    [Test]
    public async Task GamePopoverWorksFromTheKeyboard()
    {
        var page = await OpenWithPlantedGamesAsync();
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "Charlie Game" });

        await trigger.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        var popover = Ui.Popover(page);
        await Expect(popover).ToBeFocusedAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");

        await page.Keyboard.PressAsync("Tab");
        await Expect(popover.GetByRole(AriaRole.Link).First).ToBeFocusedAsync();

        await page.Keyboard.PressAsync("Escape");
        await Expect(popover).ToBeHiddenAsync();
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Test]
    public async Task TagPopoverOpensOnHover()
    {
        var page = await NewPageAsync();
        await page.GotoAsync("/games");
        await page.GetByRole(AriaRole.Table).GetByText("NGF", new() { Exact = true }).First.HoverAsync();
        var popover = Ui.Popover(page);
        await Expect(popover).ToBeVisibleAsync();
        await Expect(popover).ToContainTextAsync("New Gaming Franchise");

        await Ui.Heading(page, "Master Games List").HoverAsync();
        await Expect(popover).ToBeHiddenAsync();
    }

    [Test]
    public async Task TagPopoverOpensOnFocus()
    {
        var page = await OpenWithPlantedGamesAsync();

        // Charlie Game's only tag badge is the next stop after its name.
        await page.GetByRole(AriaRole.Button, new() { Name = "Charlie Game" }).FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        var popover = Ui.Popover(page);
        await Expect(popover).ToBeVisibleAsync();
        await Expect(popover).ToContainTextAsync("New Gaming Franchise");

        await page.Keyboard.PressAsync("Tab");
        await Expect(popover).ToBeHiddenAsync();
    }
}
