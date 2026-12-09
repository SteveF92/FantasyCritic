using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests;

/// <summary>
/// The home page's own actions. Following and unfollowing from it is in LeagueHeaderTests, with following.
/// </summary>
public sealed class HomeTests : UiTestBase
{
    [Test]
    public async Task ArchiveThenUnarchiveFromHome()
    {
        // A test league is under Test Leagues, which has no archive button, and can't become a normal one. This one
        // stays empty, so it adds nothing to the site's stats.
        var manager = await NewUserAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(manager.Session);
        var leagueName = $"UI Archive {Guid.NewGuid():N}"[..20];
        await manager.Session.LeagueManager.CreateLeagueAsync(new CreateLeagueRequest
        {
            LeagueName = leagueName,
            PublicLeague = false,
            TestLeague = false,
            CustomRulesLeague = false,
            LeagueYearSettings = LeagueScenarios.TwoPlayerSmall.BuildSettings(year),
            Drafts = LeagueScenarios.TwoPlayerSmall.BuildDraftSettings().ToList(),
        });

        var page = await NewSignedInPageAsync(manager);
        var myLeagues = page.GetByRole(AriaRole.Tabpanel, new() { Name = "My Leagues" });
        var leagueLink = myLeagues.GetByRole(AriaRole.Link, new() { Name = leagueName });
        await Expect(leagueLink).ToBeVisibleAsync();

        await myLeagues.GetByRole(AriaRole.Button, new() { Name = "Archive league" }).ClickAsync();
        await Expect(leagueLink).ToHaveCountAsync(0);

        await page.GetByRole(AriaRole.Tab, new() { Name = "Archived Leagues" }).ClickAsync();
        var archived = page.GetByRole(AriaRole.Tabpanel, new() { Name = "Archived Leagues" });
        await Expect(archived.GetByRole(AriaRole.Link, new() { Name = leagueName })).ToBeVisibleAsync();
        await page.ReloadAsync();
        await page.GetByRole(AriaRole.Tab, new() { Name = "Archived Leagues" }).ClickAsync();

        await archived.GetByRole(AriaRole.Button, new() { Name = "Un-archive league" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Tab, new() { Name = "Archived Leagues" })).ToHaveCountAsync(0);
        await page.GetByRole(AriaRole.Tab, new() { Name = "My Leagues" }).ClickAsync();
        await Expect(leagueLink).ToBeVisibleAsync();
        await page.ReloadAsync();
        await Expect(leagueLink).ToBeVisibleAsync();
    }
}
