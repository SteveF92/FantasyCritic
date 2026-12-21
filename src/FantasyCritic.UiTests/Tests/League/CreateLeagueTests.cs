using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.League;

/// <summary>
/// /create-league, a stepper: Basics applies a preset, each step checks its own fields before Next Step moves on, the
/// header only jumps to steps that can be reached, the step is in the URL and the form survives a refresh, and what is
/// created matches what the steps showed, for each game mode.
/// </summary>
public sealed class CreateLeagueTests : UiTestBase
{
    private const string Basics = "Basics";
    private const string Roster = "Roster";
    private const string Draft = "Draft";
    private const string InSeason = "In-Season";
    private const string Advanced = "Advanced Settings";
    private const string Review = "Review + Create";

    private static string NewLeagueName() => $"UI League {Guid.NewGuid():N}"[..20];

    /// <summary>
    /// Fills Basics and moves on to Roster, which applies the preset.
    /// </summary>
    private async Task<(IPage Page, TestUser User, string LeagueName, int Year)> StartAsync(string gameMode, ViewportSize? viewport = null)
    {
        var user = await NewUserAsync();
        var page = await NewSignedInPageAsync(user, "/create-league", viewport);
        var year = await ShownYearAsync(page);
        var leagueName = NewLeagueName();

        await page.Locator("#leagueName").FillAsync(leagueName);
        await page.Locator("#intendedNumberOfPlayers").FillAsync("4");
        await ChooseAsync(page, "Game Mode", gameMode);
        await NextStepAsync(page, Roster);
        return (page, user, leagueName, year);
    }

    private static async Task<int> ShownYearAsync(IPage page)
    {
        var heading = page.GetByRole(AriaRole.Heading, new() { Level = 1 });
        await Expect(heading).ToContainTextAsync(new Regex(@"\d{4}"));
        return int.Parse(Regex.Match(await heading.InnerTextAsync(), @"\d{4}").Value);
    }

    private static Task ChooseAsync(IPage page, string group, string option) =>
        page.GetByRole(AriaRole.Group, new() { Name = group }).GetByText(option, new() { Exact = true }).ClickAsync();

    private static ILocator CurrentStep(IPage page) => page.Locator("[aria-current=step]");

    private static ILocator StepButton(IPage page, string title) =>
        page.GetByRole(AriaRole.List).GetByRole(AriaRole.Button).Filter(new() { HasText = title });

    private static ILocator NextStep(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Next Step", Exact = true });

    private static ILocator CreateLeague(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Create League", Exact = true });

    private static async Task NextStepAsync(IPage page, string expectedStep)
    {
        await NextStep(page).ClickAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(expectedStep);
    }

    /// <summary>
    /// Presses Next Step until <paramref name="step"/> is the current step.
    /// </summary>
    private static async Task GoToStepAsync(IPage page, string step)
    {
        for (var i = 0; i < 6 && !(await CurrentStep(page).InnerTextAsync()).Contains(step); i++)
        {
            var before = await CurrentStep(page).InnerTextAsync();
            await NextStep(page).ClickAsync();
            await Expect(CurrentStep(page)).Not.ToHaveTextAsync(before);
        }

        await Expect(CurrentStep(page)).ToContainTextAsync(step);
    }

    private static async Task CreateAsTestLeagueAsync(IPage page, string leagueName, int year)
    {
        await GoToStepAsync(page, Review);
        await page.GetByText("Is this league just for testing purposes?").ClickAsync();
        await Expect(page.GetByRole(AriaRole.Checkbox, new() { Name = "testing purposes" })).ToBeCheckedAsync();

        await CreateLeague(page).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/league/[0-9a-f-]{{36}}/{year}$"));
        await Expect(Ui.Heading(page, leagueName, 1)).ToBeVisibleAsync();
    }

    /// <summary>
    /// The count inputs apply on change, which a fill alone doesn't fire, so this leaves the field as a person would.
    /// </summary>
    private static async Task FillCountAsync(ILocator input, string value)
    {
        await input.FillAsync(value);
        await input.PressAsync("Tab");
    }

    private static Guid LeagueIDFrom(IPage page) => Guid.Parse(page.Url.Split('/')[^2]);

    [Test]
    public async Task StandardLeagueFromPreset()
    {
        var (page, user, leagueName, year) = await StartAsync("Classic");

        var standardGames = await page.Locator("#standardGames").InputValueAsync();
        var counterPicks = await page.Locator("#counterPicks").InputValueAsync();
        await NextStepAsync(page, Draft);
        var gamesToDraft = await page.Locator("#gamesToDraft-0").InputValueAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(int.Parse(standardGames), Is.GreaterThan(0));
            Assert.That(int.Parse(gamesToDraft), Is.GreaterThan(0));
        }
        await Expect(page.Locator("#draftName-0")).ToHaveCountAsync(0);

        await CreateAsTestLeagueAsync(page, leagueName, year);

        var leagueYear = await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.League.LeagueName, Is.EqualTo(leagueName));
            Assert.That(leagueYear.League.TestLeague, Is.True);
            Assert.That(leagueYear.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(int.Parse(standardGames)));
            Assert.That(leagueYear.Settings.Slots.CounterPickSlots, Has.Count.EqualTo(int.Parse(counterPicks)));
            Assert.That(leagueYear.Drafts.Single().GamesToDraft, Is.EqualTo(int.Parse(gamesToDraft)));
        }
    }

    [Test]
    public async Task MultiDraftLeagueAddsAndRemovesDrafts()
    {
        var (page, user, leagueName, year) = await StartAsync("Multi Draft");
        await NextStepAsync(page, Draft);
        await Expect(page.Locator("#draftName-1")).ToBeVisibleAsync();
        await Expect(page.Locator("#draftName-2")).ToHaveCountAsync(0);

        await page.GetByRole(AriaRole.Button, new() { Name = "+ Add Another Draft" }).ClickAsync();
        await Expect(page.Locator("#draftName-2")).ToBeVisibleAsync();

        var secondDraftDate = $"{year}-06-15";
        await page.Locator("#draftName-1").FillAsync("Summer Draft");
        await page.Locator("#scheduledDate-1").FillAsync(secondDraftDate);
        await page.Locator("#draftName-2").FillAsync("Doomed Draft");
        await page.Locator("#scheduledDate-2").FillAsync($"{year}-09-15");

        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Draft 3" }).ClickAsync();
        await Expect(page.Locator("#draftName-2")).ToHaveCountAsync(0);
        await Expect(page.Locator("#draftName-1")).ToHaveValueAsync("Summer Draft");
        await Expect(page.Locator("#scheduledDate-1")).ToHaveValueAsync(secondDraftDate);

        await CreateAsTestLeagueAsync(page, leagueName, year);

        var drafts = (await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null)).Drafts.OrderBy(draft => draft.DraftNumber).ToList();
        Assert.That(drafts, Has.Count.EqualTo(2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(drafts[1].Name, Is.EqualTo("Summer Draft"));
            Assert.That(drafts[1].ScheduledDate?.ToString("yyyy-MM-dd"), Is.EqualTo(secondDraftDate));
        }
    }

    [Test]
    public async Task OneShotLeagueSkipsTheInSeasonStep()
    {
        var (page, user, leagueName, year) = await StartAsync("One Shot");
        await Expect(StepButton(page, InSeason)).ToBeDisabledAsync();

        await NextStepAsync(page, Draft);
        await NextStepAsync(page, Advanced);
        await Expect(StepButton(page, InSeason)).ToBeDisabledAsync();

        await CreateAsTestLeagueAsync(page, leagueName, year);

        var leagueYear = await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.OneShotMode, Is.True);
            Assert.That(leagueYear.Drafts, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task EnterInAFieldDoesNotSubmit()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await page.EvaluateAsync("() => { window.submits = 0; document.querySelector('main form').addEventListener('submit', () => window.submits++, true); }");

        await FillCountAsync(page.Locator("#standardGames"), "12");
        await page.Locator("#standardGames").PressAsync("Enter");

        Assert.That(await page.EvaluateAsync<int>("() => window.submits"), Is.Zero);
        await Expect(CurrentStep(page)).ToContainTextAsync(Roster);
    }

    [Test]
    public async Task AnInvalidFieldKeepsNextStepOnItsStep()
    {
        var (page, _, _, _) = await StartAsync("Classic");

        await FillCountAsync(page.Locator("#standardGames"), "60");
        await NextStep(page).ClickAsync();
        await Expect(page.Locator("#standardGames-error")).Not.ToBeEmptyAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Roster);

        await FillCountAsync(page.Locator("#standardGames"), "12");
        await NextStepAsync(page, Draft);
    }

    [Test]
    public async Task MoreCounterPicksThanStandardGamesKeepsNextStepOnRoster()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        var standardGames = int.Parse(await page.Locator("#standardGames").InputValueAsync());

        await FillCountAsync(page.Locator("#counterPicks"), (standardGames + 1).ToString());
        await NextStep(page).ClickAsync();
        await Expect(page.Locator("#counterPicks-error")).ToHaveTextAsync($"The Number of Counter picks field must be {standardGames} or less");
        await Expect(CurrentStep(page)).ToContainTextAsync(Roster);

        await FillCountAsync(page.Locator("#counterPicks"), standardGames.ToString());
        await NextStepAsync(page, Draft);
    }

    [Test]
    public async Task MinimumBidOver100KeepsNextStepOnInSeason()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await GoToStepAsync(page, InSeason);

        await page.Locator("#minimumBidAmount").FillAsync("200");
        await NextStep(page).ClickAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(InSeason);

        await page.Locator("#minimumBidAmount").FillAsync("100");
        await NextStepAsync(page, Advanced);
    }

    [Test]
    public async Task ASlotGivenARequiredTagIsCreatedWithIt()
    {
        var (page, user, leagueName, year) = await StartAsync("Classic");

        await page.GetByRole(AriaRole.Button, new() { Name = "Game 1", Exact = true }).ClickAsync();
        await page.Locator("#slotName").FillAsync("Remake Slot");
        await page.Locator("#slotRequiredTags").ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = "Remake", Exact = true }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Remake Slot", Exact = true })).ToBeVisibleAsync();

        await CreateAsTestLeagueAsync(page, leagueName, year);

        var firstSlot = (await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null)).Settings.Slots.StandardGameSlots.First();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstSlot.SlotName, Is.EqualTo("Remake Slot"));
            Assert.That(firstSlot.Requirements.RequiredTags, Is.EqualTo(new[] { "Remake" }));
        }
    }

    [Test]
    public async Task TagCheckboxesAllowAndBanTagsOnAPhone()
    {
        var (page, user, leagueName, year) = await StartAsync("Classic", new ViewportSize { Width = 375, Height = 812 });
        var freeToPlay = page.GetByRole(AriaRole.Checkbox, new() { Name = "Allow Free to Play" });
        var remaster = page.GetByRole(AriaRole.Checkbox, new() { Name = "Allow Remaster" });
        await Expect(freeToPlay).ToBeCheckedAsync();
        await Expect(remaster).Not.ToBeCheckedAsync();
        var scrollsSideways = await page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(scrollsSideways, Is.False);

        await freeToPlay.UncheckAsync();
        await remaster.CheckAsync();

        await CreateAsTestLeagueAsync(page, leagueName, year);

        var banned = (await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null)).Settings.Tags.Banned;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(banned, Does.Contain("FreeToPlay"));
            Assert.That(banned, Does.Not.Contain("Remaster"));
        }
    }

    [Test]
    public async Task AdvancedSettingsAreAStepOfRowsThatOpen()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        var deadlineRow = page.GetByRole(AriaRole.Button).Filter(new() { HasText = "Counter Pick Deadline" });
        await Expect(deadlineRow).ToBeHiddenAsync();

        await GoToStepAsync(page, Advanced);
        await Expect(page.Locator("#counterPickDeadline")).ToBeHiddenAsync();
        await deadlineRow.ClickAsync();
        await Expect(page.Locator("#counterPickDeadline")).ToBeVisibleAsync();

        await deadlineRow.ClickAsync();
        await Expect(page.Locator("#counterPickDeadline")).ToBeHiddenAsync();
    }

    [Test]
    public async Task ChangingThePresetAfterLeavingBasicsAsksFirst()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await FillCountAsync(page.Locator("#standardGames"), "13");
        await page.GetByRole(AriaRole.Button, new() { Name = "Previous Step" }).ClickAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Basics);

        await page.Locator("#intendedNumberOfPlayers").FillAsync("8");
        await NextStep(page).ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Basics);

        await NextStep(page).ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Change Preset" }).ClickAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Roster);
        await Expect(page.Locator("#standardGames")).Not.ToHaveValueAsync("13");
    }

    [Test]
    public async Task ChangingOnlyTheLeagueNameDoesNotAsk()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await FillCountAsync(page.Locator("#standardGames"), "13");
        await page.GetByRole(AriaRole.Button, new() { Name = "Previous Step" }).ClickAsync();

        await page.Locator("#leagueName").FillAsync(NewLeagueName());
        await NextStepAsync(page, Roster);

        await Expect(page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync("13");
    }

    [Test]
    public async Task TheHeaderWontJumpPastAStepThatBecameInvalid()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await GoToStepAsync(page, Review);
        await Expect(StepButton(page, Draft)).ToBeEnabledAsync();
        await Expect(StepButton(page, Review)).ToBeEnabledAsync();

        await StepButton(page, Roster).ClickAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Roster);
        await FillCountAsync(page.Locator("#standardGames"), "1");
        await FillCountAsync(page.Locator("#counterPicks"), "0");

        // Games to draft now exceed the roster, so the Draft step is invalid and nothing after it can be reached.
        await StepButton(page, Draft).ClickAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Draft);
        await Expect(StepButton(page, Advanced)).ToBeDisabledAsync();
        await Expect(StepButton(page, Review)).ToBeDisabledAsync();
        await NextStep(page).ClickAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Draft);
    }

    [Test]
    public async Task BackAndForwardWalkTheSteps()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await NextStepAsync(page, Draft);
        await Expect(page).ToHaveURLAsync(new Regex(@"/create-league\?step=draft$"));

        await page.GoBackAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Roster);
        await Expect(page).ToHaveURLAsync(new Regex(@"/create-league\?step=roster$"));

        await page.GoBackAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Basics);

        await page.GoForwardAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Roster);
        await page.GoForwardAsync();
        await Expect(CurrentStep(page)).ToContainTextAsync(Draft);
    }

    [Test]
    public async Task ARefreshKeepsTheStepAndTheForm()
    {
        var (page, _, leagueName, _) = await StartAsync("Classic");
        await FillCountAsync(page.Locator("#standardGames"), "13");
        await NextStepAsync(page, Draft);
        await page.Locator("#gamesToDraft-0").FillAsync("9");
        await page.Locator("#gamesToDraft-0").BlurAsync();

        await page.ReloadAsync();

        await Expect(CurrentStep(page)).ToContainTextAsync(Draft);
        await Expect(page.Locator("#gamesToDraft-0")).ToHaveValueAsync("9");
        await StepButton(page, Roster).ClickAsync();
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync("13");
        await StepButton(page, Basics).ClickAsync();
        await Expect(page.Locator("#leagueName")).ToHaveValueAsync(leagueName);
    }
}
