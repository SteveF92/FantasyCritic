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
        await Ui.NextStepAsync(page, Roster);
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

    private static ILocator StepButton(IPage page, string title) =>
        page.GetByRole(AriaRole.List).GetByRole(AriaRole.Button).Filter(new() { HasText = title });

    private static ILocator CreateLeague(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Create League", Exact = true });

    private static async Task CreateAsTestLeagueAsync(IPage page, string leagueName, int year)
    {
        await Ui.GoToStepAsync(page, Review);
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
        await Ui.NextStepAsync(page, Draft);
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
        await Ui.NextStepAsync(page, Draft);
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

    /// <summary>
    /// A slot names its draft by number, which changes when an earlier draft is removed.
    /// </summary>
    [Test]
    public async Task SlotsSentToAnotherDraftStayWithItWhenADraftIsRemoved()
    {
        var (page, user, leagueName, year) = await StartAsync("Multi Draft");
        await Ui.NextStepAsync(page, Draft);
        await page.GetByRole(AriaRole.Button, new() { Name = "+ Add Another Draft" }).ClickAsync();
        await page.Locator("#draftName-1").FillAsync("Doomed Draft");
        await page.Locator("#draftName-2").FillAsync("Fall Draft");

        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 1: Fall Draft", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 2: Fall Draft", Exact = true }).ClickAsync();
        var fallDraftSection = page.GetByRole(AriaRole.Group, new() { Name = "Draft 3", Exact = true });
        await Expect(fallDraftSection.GetByRole(AriaRole.Row).Filter(new() { HasText = "Game" })).ToHaveCountAsync(2);

        await page.GetByRole(AriaRole.Button, new() { Name = "Remove Draft 2" }).ClickAsync();
        await Expect(page.Locator("#draftName-1")).ToHaveValueAsync("Fall Draft");
        await page.GetByRole(AriaRole.Button, new() { Name = "Counter Pick 1: Fall Draft", Exact = true }).ClickAsync();
        await CreateAsTestLeagueAsync(page, leagueName, year);

        var leagueYear = await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null);
        var fallDraft = leagueYear.Drafts.Single(draft => draft.Name == "Fall Draft");
        var tiedDrafts = leagueYear.Settings.Slots.StandardGameSlots.Select(slot => slot.OpensStartingWithDraftID).ToList();
        var counterPicksTiedToFallDraft = leagueYear.Settings.Slots.CounterPickSlots.Count(slot => slot.OpensStartingWithDraftID == fallDraft.DraftID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Drafts, Has.Count.EqualTo(2));
            Assert.That(fallDraft.GamesToDraft, Is.EqualTo(2));
            Assert.That(tiedDrafts.Where(draftID => draftID is not null), Is.EqualTo(new Guid?[] { fallDraft.DraftID, fallDraft.DraftID }));
            Assert.That(tiedDrafts.First(), Is.Null, "The slots are created in the order of their drafts.");
            Assert.That(fallDraft.CounterPicksToDraft, Is.EqualTo(1));
            Assert.That(counterPicksTiedToFallDraft, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task ResettingTheDraftSlotsSendsThemBackToTheirDrafts()
    {
        var (page, _, _, _) = await StartAsync("Multi Draft");
        await Ui.NextStepAsync(page, Draft);
        var firstDraft = page.GetByRole(AriaRole.Group, new() { Name = "Draft 1", Exact = true });
        var gameRows = firstDraft.GetByRole(AriaRole.Row).Filter(new() { HasText = "Regular Game 1" });
        var reset = page.GetByRole(AriaRole.Button, new() { Name = "Reset Draft Slots to Recommended" });
        await Expect(gameRows).ToHaveCountAsync(1);
        await Expect(reset).ToHaveCountAsync(0);

        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 1: Draft 2", Exact = true }).ClickAsync();
        await Expect(gameRows).ToHaveCountAsync(0);

        await reset.ClickAsync();
        await Expect(gameRows).ToHaveCountAsync(1);
        await Expect(reset).ToHaveCountAsync(0);
    }

    [Test]
    public async Task OneShotLeagueSkipsTheInSeasonStep()
    {
        var (page, user, leagueName, year) = await StartAsync("One Shot");
        await Expect(StepButton(page, InSeason)).ToBeDisabledAsync();

        await Ui.NextStepAsync(page, Draft);
        await Ui.NextStepAsync(page, Advanced);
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
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);
    }

    [Test]
    public async Task AnInvalidFieldKeepsNextStepOnItsStep()
    {
        var (page, _, _, _) = await StartAsync("Classic");

        await FillCountAsync(page.Locator("#standardGames"), "60");
        await Ui.NextStep(page).ClickAsync();
        await Expect(page.Locator("#standardGames-error")).Not.ToBeEmptyAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);

        await FillCountAsync(page.Locator("#standardGames"), "12");
        await Ui.NextStepAsync(page, Draft);
    }

    [Test]
    public async Task MoreCounterPicksThanStandardGamesKeepsNextStepOnRoster()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        var standardGames = int.Parse(await page.Locator("#standardGames").InputValueAsync());

        await FillCountAsync(page.Locator("#counterPicks"), (standardGames + 1).ToString());
        await Ui.NextStep(page).ClickAsync();
        await Expect(page.Locator("#counterPicks-error")).ToHaveTextAsync($"The Number of Counter picks field must be {standardGames} or less");
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);

        await FillCountAsync(page.Locator("#counterPicks"), standardGames.ToString());
        await Ui.NextStepAsync(page, Draft);
    }

    [Test]
    public async Task DraftingMoreCounterPicksThanTheLeagueHasKeepsNextStepOnDraft()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await FillCountAsync(page.Locator("#counterPicks"), "2");
        await Ui.NextStepAsync(page, Draft);
        var problem = page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Total counter picks to draft across all drafts (3) cannot exceed counter picks (2)." });

        await page.Locator("#counterPicksToDraft-0").FillAsync("3");
        await Expect(problem).ToBeVisibleAsync();
        await Ui.NextStep(page).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Draft);

        await page.Locator("#counterPicksToDraft-0").FillAsync("2");
        await Expect(problem).ToHaveCountAsync(0);
        await Ui.NextStepAsync(page, InSeason);
    }

    [Test]
    public async Task MinimumBidOver100KeepsNextStepOnInSeason()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await Ui.GoToStepAsync(page, InSeason);

        await page.Locator("#minimumBidAmount").FillAsync("200");
        await Ui.NextStep(page).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(InSeason);

        await page.Locator("#minimumBidAmount").FillAsync("100");
        await Ui.NextStepAsync(page, Advanced);
    }

    [Test]
    public async Task ASlotGivenARequiredTagIsCreatedWithIt()
    {
        var (page, user, leagueName, year) = await StartAsync("Classic");

        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 1", Exact = true }).ClickAsync();
        await page.Locator("#slotAppearanceOptions").GetByRole(AriaRole.Button, new() { Expanded = false }).ClickAsync();
        await page.Locator("#slotName").FillAsync("Remake Slot");
        await page.Locator("#slotTagOptions").GetByRole(AriaRole.Button, new() { Expanded = false }).ClickAsync();
        // Playwright can't scroll to the options, which move with the field.
        await page.Locator("#slotRequiredTags").EvaluateAsync("field => field.scrollIntoView({ block: 'center', behavior: 'instant' })");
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
    public async Task PresetsSetUpTheSlots()
    {
        var (page, user, leagueName, year) = await StartAsync("Classic");
        var franchiseBadges = page.GetByRole(AriaRole.Row).GetByText("New Gaming Franchise", new() { Exact = true });

        await page.Locator("#clearSlots").ClickAsync();
        await Expect(franchiseBadges).ToHaveCountAsync(0);
        await page.Locator("#varietyPreset").CheckAsync();
        await page.Locator("#applyPresets").ClickAsync();
        await Expect(franchiseBadges).Not.ToHaveCountAsync(0);
        var franchises = await franchiseBadges.CountAsync();

        await CreateAsTestLeagueAsync(page, leagueName, year);

        var tags = (await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null)).Settings.Slots.StandardGameSlots.Select(slot => slot.Requirements.RequiredTags).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(tags.Count(x => x.SequenceEqual(["NewGamingFranchise"])), Is.EqualTo(franchises));
            Assert.That(tags.Count(x => x.SequenceEqual(["ExpansionPack"])), Is.EqualTo(1));
            Assert.That(tags.Count(x => x.Contains("Remake")), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task ASlotsOptionsAreCopiedToTheSlotsClicked()
    {
        var (page, user, leagueName, year) = await StartAsync("Classic");
        await page.Locator("#clearSlots").ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 1", Exact = true }).ClickAsync();
        await page.Locator("#slotAppearanceOptions").GetByRole(AriaRole.Button, new() { Expanded = false }).ClickAsync();
        await page.Locator("#slotName").FillAsync("Copied Slot");

        await page.GetByRole(AriaRole.Button, new() { Name = "Copy to... Customize Slot Name and Appearance" }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 2", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 4", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Stop Copying Customize Slot Name and Appearance" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Copied Slot", Exact = true })).ToHaveCountAsync(3);

        await CreateAsTestLeagueAsync(page, leagueName, year);

        var names = (await user.Session.League.GetLeagueYearAsync(LeagueIDFrom(page), year, null)).Settings.Slots.StandardGameSlots.Select(slot => slot.SlotName).Take(4);
        Assert.That(names, Is.EqualTo(new[] { "Copied Slot", "Copied Slot", null, "Copied Slot" }));
    }

    /// <summary>
    /// The first draft has no date, so it is held to today, before the slot opens.
    /// </summary>
    [Test]
    public async Task ADraftThatCouldNotStartKeepsNextStepOnDraft()
    {
        var (page, _, _, year) = await StartAsync("Classic");
        var standardGames = int.Parse(await page.Locator("#standardGames").InputValueAsync());
        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 1", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Require this slot to be filled at specific times in the year", Expanded = false }).ClickAsync();
        await page.Locator("#slotOpeningDate").FillAsync($"{year}-12-20");
        await Ui.NextStepAsync(page, Draft);
        var warning = page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "There are issues that will prevent the draft from being started" });
        await Expect(warning).ToHaveCountAsync(0);

        await page.Locator("#gamesToDraft-0").FillAsync(standardGames.ToString());
        await Expect(warning).ToContainTextAsync($"You've chosen to draft {standardGames} games, but only {standardGames - 1} of your slots will be usable at draft time");
        await Ui.NextStep(page).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Draft);

        await page.Locator("#gamesToDraft-0").FillAsync((standardGames - 1).ToString());
        await Expect(warning).ToHaveCountAsync(0);
        await Ui.NextStepAsync(page, InSeason);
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

        await Ui.GoToStepAsync(page, Advanced);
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
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Basics);

        await page.Locator("#intendedNumberOfPlayers").FillAsync("8");
        await Ui.NextStep(page).ClickAsync();
        var dialog = page.GetByRole(AriaRole.Dialog);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Basics);

        await Ui.NextStep(page).ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Change Preset" }).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);
        await Expect(page.Locator("#standardGames")).Not.ToHaveValueAsync("13");
    }

    [Test]
    public async Task ChangingOnlyTheLeagueNameDoesNotAsk()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await FillCountAsync(page.Locator("#standardGames"), "13");
        await page.GetByRole(AriaRole.Button, new() { Name = "Previous Step" }).ClickAsync();

        await page.Locator("#leagueName").FillAsync(NewLeagueName());
        await Ui.NextStepAsync(page, Roster);

        await Expect(page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync("13");
    }

    [Test]
    public async Task TheHeaderWontJumpPastAStepThatBecameInvalid()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await Ui.GoToStepAsync(page, Review);
        await Expect(StepButton(page, Draft)).ToBeEnabledAsync();
        await Expect(StepButton(page, Review)).ToBeEnabledAsync();

        await StepButton(page, Roster).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);
        await FillCountAsync(page.Locator("#standardGames"), "1");
        await FillCountAsync(page.Locator("#counterPicks"), "0");

        // Games to draft now exceed the roster, so the Draft step is invalid and nothing after it can be reached.
        await StepButton(page, Draft).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Draft);
        await Expect(StepButton(page, Advanced)).ToBeDisabledAsync();
        await Expect(StepButton(page, Review)).ToBeDisabledAsync();
        await Ui.NextStep(page).ClickAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Draft);
    }

    [Test]
    public async Task BackAndForwardWalkTheSteps()
    {
        var (page, _, _, _) = await StartAsync("Classic");
        await Ui.NextStepAsync(page, Draft);
        await Expect(page).ToHaveURLAsync(new Regex(@"/create-league\?step=draft$"));

        await page.GoBackAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);
        await Expect(page).ToHaveURLAsync(new Regex(@"/create-league\?step=roster$"));

        await page.GoBackAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Basics);

        await page.GoForwardAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Roster);
        await page.GoForwardAsync();
        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Draft);
    }

    [Test]
    public async Task ARefreshKeepsTheStepAndTheForm()
    {
        var (page, _, leagueName, _) = await StartAsync("Classic");
        await FillCountAsync(page.Locator("#standardGames"), "13");
        await Ui.NextStepAsync(page, Draft);
        await page.Locator("#gamesToDraft-0").FillAsync("9");
        await page.Locator("#gamesToDraft-0").BlurAsync();

        await page.ReloadAsync();

        await Expect(Ui.CurrentStep(page)).ToContainTextAsync(Draft);
        await Expect(page.Locator("#gamesToDraft-0")).ToHaveValueAsync("9");
        await StepButton(page, Roster).ClickAsync();
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync("13");
        await StepButton(page, Basics).ClickAsync();
        await Expect(page.Locator("#leagueName")).ToHaveValueAsync(leagueName);
    }
}
