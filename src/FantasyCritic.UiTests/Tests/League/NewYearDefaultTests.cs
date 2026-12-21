using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.League;

/// <summary>
/// Everywhere a year is created starts on the highest one available. The local database has one open year, so the pages
/// are shown two more.
/// </summary>
public sealed class NewYearDefaultTests : UiTestBase
{
    [Test]
    public async Task CreateLeagueCreatesTheHighestOpenYear()
    {
        var user = await NewPlusUserAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(user.Session);

        var page = await OpenWithTwoMoreYearsAsync(user.UserID, year, "/create-league");

        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync((year + 2).ToString());
        await Expect(page.Locator("#initialYear")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task CreateConferenceCreatesTheHighestOpenYear()
    {
        var user = await NewPlusUserAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(user.Session);

        var page = await OpenWithTwoMoreYearsAsync(user.UserID, year, "/create-conference");

        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync((year + 2).ToString());
        await Expect(page.Locator("#initialYear")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task StartNewYearStartsOnTheHighestAvailableYear()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await OpenWithTwoMoreYearsAsync(managerUserID, league.Year, $"/league/{league.LeagueID}/{league.Year}");

        await Ui.ClickSidebarActionAsync(page, "Start New Year");

        await ExpectHighestYearChosenAsync(Ui.Dialog(page, "Start New Year"), league.Year + 2, "Start New Year");
    }

    [Test]
    public async Task AddNewConferenceYearStartsOnTheHighestAvailableYear()
    {
        var manager = await NewPlusUserAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(manager.Session);
        var conferenceID = await ConferenceFixtureBuilder.CreateAsync(manager.Session, LeagueScenarios.TwoPlayerSmall, year,
            $"UI Conference {Guid.NewGuid():N}"[..22], $"UI Primary {Guid.NewGuid():N}"[..19]);
        var page = await OpenWithTwoMoreYearsAsync(manager.UserID, year, $"/conference/{conferenceID}/{year}");

        await page.GetByRole(AriaRole.Button, new() { Name = "Manager Actions" }).ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = "Add New Conference Year" }).ClickAsync();

        await ExpectHighestYearChosenAsync(Ui.Dialog(page, "Add New Conference Year"), year + 2, "Add New Conference Year");
    }

    private static async Task ExpectHighestYearChosenAsync(ILocator dialog, int highestYear, string submitName)
    {
        await Expect(dialog.GetByRole(AriaRole.Combobox, new() { Name = "New Year to Play" })).ToHaveValueAsync(highestYear.ToString());
        await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = submitName, Exact = true })).ToBeEnabledAsync();
    }

    private async Task<IPage> OpenWithTwoMoreYearsAsync(Guid userID, int year, string path)
    {
        var newYears = new[] { year + 1, year + 2 };
        var page = await NewPageAsync();
        await Ui.PlantJsonAsync(page, "**/api/CombinedData/BasicData", async route =>
        {
            var basicData = await Ui.FetchJsonAsync(route);
            var supportedYears = basicData["supportedYears"]!.AsArray();
            var currentYear = supportedYears.Single(x => x!["year"]!.GetValue<int>() == year)!;
            foreach (var newYear in newYears)
            {
                basicData["leagueOptions"]!["openYears"]!.AsArray().Add(newYear);
                var supportedYear = currentYear.DeepClone();
                supportedYear["year"] = newYear;
                supportedYears.Add(supportedYear);
            }
            return basicData;
        });
        await Ui.PlantJsonAsync(page, new Regex("/AvailableYears/"), _ => Task.FromResult<JsonNode>(new JsonArray(newYears.Select(x => (JsonNode)x).ToArray())));
        await page.GotoAsync($"/dev/sign-in-as?userId={userID}&returnUrl={Uri.EscapeDataString(path)}");
        return page;
    }
}
