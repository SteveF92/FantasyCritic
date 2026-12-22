using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.League;

/// <summary>
/// The create pages create the highest open year. The local database has one open year, so the pages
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
        await page.GotoAsync($"/dev/sign-in-as?userId={userID}&returnUrl={Uri.EscapeDataString(path)}");
        return page;
    }
}
