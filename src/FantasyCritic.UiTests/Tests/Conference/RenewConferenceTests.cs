using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.Conference;

/// <summary>
/// /renew-conference, the create steps starting from the primary league's settings and drafts last year. As in
/// RenewLeagueTests, this fixture's app also opens the year before the open one, and each conference is made in it.
/// </summary>
public sealed class RenewConferenceTests : UiTestBase
{
    protected override UiWebApplicationFactory CreateFactory() => new(UiRun.Dist) { OpenPreviousYearForCreation = true };

    [Test]
    public async Task AddNewConferenceYearOpensThePageForTheYearTheConferenceCanStart()
    {
        var setup = await NewLastYearConferenceAsync();
        var page = await NewSignedInPageAsync(setup.Manager, $"/conference/{setup.ConferenceID}/{setup.LastYear}");

        await page.GetByRole(AriaRole.Button, new() { Name = "Manager Actions" }).ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = "Add New Conference Year" }).ClickAsync();

        await Expect(page).ToHaveURLAsync(new Regex($"/renew-conference/{setup.ConferenceID}$"));
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync(setup.NewYear.ToString());
        await Expect(page.GetByRole(AriaRole.Definition).Filter(new() { HasText = setup.ConferenceName })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Definition).Filter(new() { HasText = setup.PrimaryLeagueName })).ToBeVisibleAsync();
    }

    [Test]
    public async Task SameRulesStartThePrimaryLeaguesYearWithEveryDraft()
    {
        var setup = await NewLastYearConferenceAsync();
        var page = await NewSignedInPageAsync(setup.Manager, $"/renew-conference/{setup.ConferenceID}");

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await page.Locator("#leagueYearName").FillAsync("Season Two");
        await Ui.NextStepAsync(page, "Roster");
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync("8");
        await Ui.NextStepAsync(page, "Draft");
        await Expect(page.Locator("#draftName-2")).ToHaveValueAsync("Last Draft");
        await Expect(page.Locator("#scheduledDate-1")).ToHaveValueAsync("");
        // Last year's drafts left out the special slot.
        await page.GetByRole(AriaRole.Button, new() { Name = "New Game 1: Draft 2", Exact = true }).ClickAsync();

        await RenewAsync(page, setup);

        var leagueYear = await setup.Manager.Session.League.GetLeagueYearAsync(setup.PrimaryLeagueID, setup.NewYear, null);
        var drafts = leagueYear.Drafts.OrderBy(x => x.DraftNumber).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.LeagueYearName, Is.EqualTo("Season Two"));
            Assert.That(leagueYear.Settings.MinimumBidAmount, Is.EqualTo(3));
            Assert.That(drafts.Select(x => (x.Name, x.GamesToDraft)), Is.EqualTo(new[] { ("Initial Draft", 3), ("Draft 2", 3), ("Last Draft", 2) }));
            Assert.That(drafts.Select(x => x.ScheduledDate), Has.All.Null);
        }
    }

    [Test]
    public async Task NewRulesStartFromThePreset()
    {
        var setup = await NewLastYearConferenceAsync();
        var page = await NewSignedInPageAsync(setup.Manager, $"/renew-conference/{setup.ConferenceID}");

        await Ui.ChooseRulesAsync(page, Ui.FreshStart);
        await page.Locator("#intendedNumberOfPlayers").FillAsync("4");
        await Ui.NextStepAsync(page, "Roster");
        var standardGames = await page.Locator("#standardGames").InputValueAsync();
        Assert.That(standardGames, Is.Not.EqualTo("8"), "The preset should replace last year's roster.");

        await RenewAsync(page, setup);

        var leagueYear = await setup.Manager.Session.League.GetLeagueYearAsync(setup.PrimaryLeagueID, setup.NewYear, null);
        Assert.That(leagueYear.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(int.Parse(standardGames)));
    }

    private static async Task RenewAsync(IPage page, ConferenceSetup setup)
    {
        await Ui.GoToStepAsync(page, "Review + Create");
        await page.GetByRole(AriaRole.Button, new() { Name = "Renew Conference", Exact = true }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/conference/{setup.ConferenceID}/{setup.NewYear}$"));
        await Expect(Ui.Heading(page, setup.ConferenceName, 1)).ToBeVisibleAsync();
    }

    private sealed record ConferenceSetup(TestUser Manager, Guid ConferenceID, string ConferenceName, Guid PrimaryLeagueID, string PrimaryLeagueName, int LastYear, int NewYear);

    /// <summary>
    /// A conference in the year before the open one, made by a new Plus user, whose primary league has three drafts.
    /// </summary>
    private async Task<ConferenceSetup> NewLastYearConferenceAsync()
    {
        var manager = await NewPlusUserAsync();
        var (lastYear, newYear) = await NewYearTestHelpers.GetYearsAsync(manager.Session);
        var conferenceName = $"UI Conference {Guid.NewGuid():N}"[..22];
        var primaryLeagueName = $"UI Primary {Guid.NewGuid():N}"[..19];
        var conferenceID = await manager.Session.Conference.CreateConferenceAsync(new CreateConferenceRequest
        {
            ConferenceName = conferenceName,
            PrimaryLeagueName = primaryLeagueName,
            CustomRulesConference = false,
            LeagueYearSettings = NewYearTestHelpers.MultiDraftSettings(lastYear),
            Drafts = NewYearTestHelpers.DatedDrafts(lastYear).ToList(),
        });
        var conference = await manager.Session.Conference.GetConferenceAsync(conferenceID);
        return new ConferenceSetup(manager, conferenceID, conferenceName, conference.PrimaryLeague.LeagueID, primaryLeagueName, lastYear, newYear);
    }
}
