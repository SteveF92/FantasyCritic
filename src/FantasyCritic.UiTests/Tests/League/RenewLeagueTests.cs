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

namespace FantasyCritic.UiTests.Tests.League;

/// <summary>
/// /renew-league, the create steps starting from last year's settings and drafts. The local database has one
/// open year, so this fixture's app also opens the year before it, and each league here is made in that year.
/// </summary>
public sealed class RenewLeagueTests : UiTestBase
{
    private const string Basics = "Basics";
    private const string Roster = "Roster";
    private const string Draft = "Draft";
    private const string InSeason = "In-Season";
    private const string Advanced = "Advanced Settings";
    private const string Review = "Review + Create";

    protected override UiWebApplicationFactory CreateFactory() => new(UiRun.Dist) { OpenPreviousYearForCreation = true };

    [Test]
    public async Task StartNewYearOpensThePageForTheYearTheLeagueCanStart()
    {
        var (manager, leagueID, lastYear, newYear) = await NewLastYearLeagueAsync(StandardSettings, StandardDrafts);
        var page = await NewSignedInPageAsync(manager, $"/league/{leagueID}/{lastYear}");

        await Ui.ClickSidebarActionAsync(page, "Start New Year");

        await Expect(page).ToHaveURLAsync(new Regex($"/renew-league/{leagueID}$"));
        await Expect(page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToContainTextAsync(newYear.ToString());
        var leagueName = (await manager.Session.League.GetLeagueYearAsync(leagueID, lastYear, null)).League.LeagueName;
        await Expect(page.GetByRole(AriaRole.Main).GetByText(leagueName)).ToBeVisibleAsync();
    }

    [Test]
    public async Task CreateLeagueOffersToRenewLastYearsLeague()
    {
        var (manager, leagueID, _, _) = await NewLastYearLeagueAsync(StandardSettings, StandardDrafts, testLeague: false);
        var page = await NewSignedInPageAsync(manager, "/create-league");
        var leaguesToRenew = page.Locator("#leaguesToRenew");

        await Expect(leaguesToRenew.GetByRole(AriaRole.Link)).ToHaveCountAsync(1);

        // Not beside the question about resuming a form.
        await page.Locator("#leagueName").FillAsync("Second League");
        await page.ReloadAsync();
        await Expect(page.Locator("#leagueName")).ToBeVisibleAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Expect(leaguesToRenew).ToHaveCountAsync(0);
        await page.GetByRole(AriaRole.Button, new() { Name = "No, I want to start over." }).ClickAsync();

        // Dismissed, it stays away until the page is opened again.
        await leaguesToRenew.GetByRole(AriaRole.Button, new() { Name = "Close" }).ClickAsync();
        await Expect(leaguesToRenew).ToHaveCountAsync(0);
        await page.ReloadAsync();

        await leaguesToRenew.GetByRole(AriaRole.Link).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/renew-league/{leagueID}$"));
        await Expect(page.GetByRole(AriaRole.Radio, new() { Name = Ui.SameRules, Exact = true })).ToBeVisibleAsync();
    }

    [Test]
    public async Task SameRulesStartAMultiDraftYearWithEveryDraft()
    {
        var (manager, leagueID, _, newYear) = await NewLastYearLeagueAsync(MultiDraftSettings, MultiDraftDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");

        await Ui.NextStep(page).ClickAsync();
        await Expect(page.Locator("#sameRulesAsLastYear-error")).Not.ToBeEmptyAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Basics);

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Expect(page.Locator("#intendedNumberOfPlayers")).ToHaveCountAsync(0);
        await page.Locator("#leagueYearName").FillAsync("Season Two");
        await Ui.NextStepAsync(page, Roster);
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync("8");

        await Ui.NextStepAsync(page, Draft);
        await Expect(page.Locator("#draftName-2")).ToHaveValueAsync("Last Draft");
        await Expect(page.Locator("#scheduledDate-1")).ToHaveValueAsync("");
        await FillCountAsync(page.Locator("#gamesToDraft-1"), "3");

        await StartAsync(page, leagueID, newYear);

        var leagueYear = await manager.Session.League.GetLeagueYearAsync(leagueID, newYear, null);
        var drafts = leagueYear.Drafts.OrderBy(x => x.DraftNumber).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.LeagueYearName, Is.EqualTo("Season Two"));
            Assert.That(leagueYear.Settings.EnableBids, Is.True);
            Assert.That(leagueYear.Settings.MinimumBidAmount, Is.EqualTo(3));
            Assert.That(drafts.Select(x => (x.Name, x.GamesToDraft)), Is.EqualTo(new[] { ("Initial Draft", 3), ("Draft 2", 3), ("Last Draft", 2) }));
            Assert.That(drafts.Select(x => x.ScheduledDate), Has.All.Null);
        }
    }

    [Test]
    public async Task SameRulesStartAOneShotYear()
    {
        var (manager, leagueID, _, newYear) = await NewLastYearLeagueAsync(OneShotSettings, OneShotDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Ui.NextStepAsync(page, Roster);
        await Expect(StepButton(page, InSeason)).ToBeDisabledAsync();

        await StartAsync(page, leagueID, newYear);

        var leagueYear = await manager.Session.League.GetLeagueYearAsync(leagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.OneShotMode, Is.True);
            Assert.That(leagueYear.Settings.LeagueYearName, Is.Null);
        }
    }

    /// <summary>
    /// One draft and no bids, but with trades, so not a one shot.
    /// </summary>
    [Test]
    public async Task SameRulesKeepBidsOffAndOfferThem()
    {
        var (manager, leagueID, _, newYear) = await NewLastYearLeagueAsync(StandardSettings, StandardDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Ui.NextStepAsync(page, Roster);
        await Ui.NextStepAsync(page, Draft);
        var enableBids = page.GetByRole(AriaRole.Checkbox, new() { Name = "Enable Bids" });
        await Expect(enableBids).Not.ToBeCheckedAsync();

        // A reload restores the form, and doesn't turn them on either.
        await page.ReloadAsync();
        await Expect(enableBids).Not.ToBeCheckedAsync();
        await StartAsync(page, leagueID, newYear);

        var leagueYear = await manager.Session.League.GetLeagueYearAsync(leagueID, newYear, null);
        Assert.That(leagueYear.Settings.EnableBids, Is.False);
    }

    [Test]
    public async Task NewRulesStartFromThePresetOnLastYearsGameMode()
    {
        var (manager, leagueID, _, newYear) = await NewLastYearLeagueAsync(MultiDraftSettings, MultiDraftDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");

        await Ui.ChooseRulesAsync(page, Ui.FreshStart);
        await Expect(page.Locator("#intendedNumberOfPlayers")).ToHaveValueAsync("");
        await Expect(page.Locator("#numberOfDrafts")).ToHaveValueAsync("3");
        await page.Locator("#intendedNumberOfPlayers").FillAsync("4");
        await Ui.NextStepAsync(page, Roster);
        var standardGames = await page.Locator("#standardGames").InputValueAsync();
        Assert.That(standardGames, Is.Not.EqualTo("8"), "The preset should replace last year's roster.");

        await Ui.NextStepAsync(page, Draft);
        await Expect(page.Locator("#draftName-2")).ToBeVisibleAsync();

        await StartAsync(page, leagueID, newYear);

        var leagueYear = await manager.Session.League.GetLeagueYearAsync(leagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(int.Parse(standardGames)));
            Assert.That(leagueYear.Drafts, Has.Count.EqualTo(3));
        }
    }

    [Test]
    public async Task KeepingLastYearsLegacySettingsLetsNextOn()
    {
        var (manager, leagueID, _, newYear) = await NewLastYearLeagueAsync(LegacySettings, StandardDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Ui.GoToStepAsync(page, Advanced);
        await Expect(Ui.NextStep(page)).ToBeDisabledAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "90+ Points Rule" })).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Handling of Ineligible Games on Roster" })).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Tiebreak System" })).ToHaveAttributeAsync("aria-expanded", "false");

        await page.Locator("#keepLegacySettings").ClickAsync();
        await Expect(page.Locator("#keepLegacySettings")).ToHaveCountAsync(0);
        await Ui.NextStepAsync(page, Review);

        await StartAsync(page, leagueID, newYear);

        var leagueYear = await manager.Session.League.GetLeagueYearAsync(leagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.ScoringSystem, Is.EqualTo("HalfBonus"));
            Assert.That(leagueYear.Settings.IneligibleGameSystem, Is.EqualTo("CaseByCase"));
        }
    }

    [Test]
    public async Task LastYearsLegacySettingsCanGoBackToTheDefaults()
    {
        var (manager, leagueID, _, newYear) = await NewLastYearLeagueAsync(LegacySettings, StandardDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Ui.GoToStepAsync(page, Advanced);
        await Expect(Ui.NextStep(page)).ToBeDisabledAsync();

        await page.Locator("#useDefaultsForLegacySettings").ClickAsync();
        await Expect(page.Locator("#useDefaultsForLegacySettings")).ToHaveCountAsync(0);
        await Ui.NextStepAsync(page, Review);

        await StartAsync(page, leagueID, newYear);

        var leagueYear = await manager.Session.League.GetLeagueYearAsync(leagueID, newYear, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.ScoringSystem, Is.EqualTo("LinearPositive"));
            Assert.That(leagueYear.Settings.IneligibleGameSystem, Is.Not.EqualTo("CaseByCase"));
        }
    }

    [Test]
    public async Task ChoosingALegacyOptionAsksEachTime()
    {
        var (manager, leagueID, _, _) = await NewLastYearLeagueAsync(StandardSettings, StandardDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");
        var keep = page.Locator("#keepLegacySettings");

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Ui.GoToStepAsync(page, Advanced);
        await Expect(keep).ToHaveCountAsync(0);

        await page.GetByRole(AriaRole.Button, new() { Name = "90+ Points Rule" }).ClickAsync();
        await page.Locator("#scoringSystem").SelectOptionAsync("Standard");
        await Expect(keep).ToBeVisibleAsync();
        await Expect(Ui.NextStep(page)).ToBeDisabledAsync();

        await page.Locator("#useDefaultsForLegacySettings").ClickAsync();
        await Expect(keep).ToHaveCountAsync(0);
        await Expect(page.Locator("#scoringSystem")).ToHaveValueAsync("LinearPositive");

        await page.Locator("#scoringSystem").SelectOptionAsync("Standard");
        await Expect(keep).ToBeVisibleAsync();
        await keep.ClickAsync();
        await Ui.NextStepAsync(page, Review);
    }

    [Test]
    public async Task ARefreshKeepsTheForm()
    {
        var (manager, leagueID, _, _) = await NewLastYearLeagueAsync(StandardSettings, StandardDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await page.Locator("#leagueYearName").FillAsync("Kept Name");
        await Ui.NextStepAsync(page, Roster);

        await page.ReloadAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);

        await StepButton(page, Basics).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Radio, new() { Name = Ui.SameRules, Exact = true })).ToBeCheckedAsync();
        await Expect(page.Locator("#leagueYearName")).ToHaveValueAsync("Kept Name");
    }

    [Test]
    public async Task ChangingTheAnswerRefillsTheLaterStepsWithoutAsking()
    {
        var (manager, leagueID, _, _) = await NewLastYearLeagueAsync(StandardSettings, StandardDrafts);
        var page = await NewSignedInPageAsync(manager, $"/renew-league/{leagueID}");
        var lastYearsGames = LeagueScenarios.Standard.StandardGames.ToString();

        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Ui.NextStepAsync(page, Roster);
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync(lastYearsGames);

        await StepButton(page, Basics).ClickAsync();
        await Ui.ChooseRulesAsync(page, Ui.FreshStart);
        await page.Locator("#intendedNumberOfPlayers").FillAsync("4");
        await Ui.NextStepAsync(page, Roster);
        await Expect(page.Locator("#standardGames")).Not.ToHaveValueAsync(lastYearsGames);

        await StepButton(page, Basics).ClickAsync();
        await Ui.ChooseRulesAsync(page, Ui.SameRules);
        await Ui.NextStepAsync(page, Roster);
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync(lastYearsGames);
        await Expect(page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
    }

    private static ILocator StepButton(IPage page, string title) =>
        page.GetByRole(AriaRole.List).GetByRole(AriaRole.Button).Filter(new() { HasText = title });

    /// <summary>
    /// The count inputs apply on change, which a fill alone doesn't fire, so this leaves the field as a person would.
    /// </summary>
    private static async Task FillCountAsync(ILocator input, string value)
    {
        await input.FillAsync(value);
        await input.PressAsync("Tab");
    }

    private static async Task StartAsync(IPage page, Guid leagueID, int newYear)
    {
        await Ui.GoToStepAsync(page, Review);
        await page.GetByRole(AriaRole.Button, new() { Name = "Renew League", Exact = true }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/league/{leagueID}/{newYear}$"));
    }

    /// <summary>
    /// A league in the year before the open one, made by a new user, who manages it.
    /// </summary>
    private async Task<(TestUser Manager, Guid LeagueID, int LastYear, int NewYear)> NewLastYearLeagueAsync(
        Func<int, LeagueYearSettingsRequest> settings, Func<int, IReadOnlyList<DraftSettingsRequest>> drafts, bool testLeague = true)
    {
        var manager = await NewUserAsync();
        var openYears = (await manager.Session.League.LeagueOptionsAsync()).OpenYears;
        Assert.That(openYears, Has.Count.EqualTo(2), "This fixture opens the year before the open year, so two should be open.");
        var (lastYear, newYear) = (openYears.Min(), openYears.Max());

        var leagueID = await manager.Session.LeagueManager.CreateLeagueAsync(new CreateLeagueRequest
        {
            LeagueName = $"UI League {Guid.NewGuid():N}"[..20],
            PublicLeague = false,
            TestLeague = testLeague,
            CustomRulesLeague = false,
            LeagueYearSettings = settings(lastYear),
            Drafts = drafts(lastYear).ToList(),
        });
        return (manager, leagueID, lastYear, newYear);
    }

    private static LeagueYearSettingsRequest StandardSettings(int year) => LeagueScenarios.Standard.BuildSettings(year);

    private static IReadOnlyList<DraftSettingsRequest> StandardDrafts(int year) => [NewDraft(null, year, 1, LeagueScenarios.Standard.GamesToDraft, LeagueScenarios.Standard.CounterPicksToDraft)];

    private static LeagueYearSettingsRequest LegacySettings(int year)
    {
        var settings = LeagueScenarios.Standard.BuildSettings(year);
        settings.ScoringSystem = "HalfBonus";
        settings.IneligibleGameSystem = "CaseByCase";
        return settings;
    }

    private static LeagueYearSettingsRequest MultiDraftSettings(int year)
    {
        var settings = LeagueScenarios.Standard.BuildSettings(year);
        settings.Slots = LeagueSlotLists.New(8, 2);
        settings.EnableBids = true;
        settings.MinimumBidAmount = 3;
        return settings;
    }

    private static IReadOnlyList<DraftSettingsRequest> MultiDraftDrafts(int year) =>
    [
        NewDraft(null, year, 1, 3, 1),
        NewDraft(null, year, 5, 2, 0),
        NewDraft("Last Draft", year, 9, 2, 1),
    ];

    private static LeagueYearSettingsRequest OneShotSettings(int year)
    {
        var settings = LeagueScenarios.Standard.BuildSettings(year);
        settings.Slots = LeagueSlotLists.New(4, 1);
        settings.EnableBids = false;
        settings.UnrestrictedReleaseStatusDroppableGames = 0;
        settings.WillNotReleaseDroppableGames = 0;
        settings.WillReleaseDroppableGames = 0;
        settings.GrantSuperDrops = false;
        settings.TradingSystem = "NoTrades";
        return settings;
    }

    private static IReadOnlyList<DraftSettingsRequest> OneShotDrafts(int year) => [NewDraft(null, year, 1, 4, 1)];

    private static DraftSettingsRequest NewDraft(string? name, int year, int month, int gamesToDraft, int counterPicksToDraft) => new()
    {
        Name = name,
        ScheduledDate = new DateTimeOffset(year, month, 15, 0, 0, 0, TimeSpan.Zero),
        GamesToDraft = gamesToDraft,
        CounterPicksToDraft = counterPicksToDraft,
        CounterPicksMustBeFromThisDraft = true,
        StandardGameDraftOrderMode = "Snake",
        CounterPickDraftOrderMode = "Snake",
    };
}
