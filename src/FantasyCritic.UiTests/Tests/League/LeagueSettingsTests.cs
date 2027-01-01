using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.League;

/// <summary>
/// A manager editing an existing league year: /edit-league's settings round trip, and /manage-drafts adding, editing
/// and deleting a draft.
/// </summary>
public sealed class LeagueSettingsTests : UiTestBase
{
    private static ILocator UnlimitedSwitch(IPage page, string dropLimit) =>
        page.GetByRole(AriaRole.Group, new() { Name = dropLimit, Exact = true }).GetByRole(AriaRole.Switch, new() { Name = "Unlimited" });

    private const string Roster = "Roster";
    private const string Draft = "Draft";
    private const string InSeason = "In-Season";
    private const string Advanced = "Advanced Settings";

    private static ILocator SectionLink(IPage page, string section) =>
        page.GetByRole(AriaRole.Navigation, new() { NameRegex = new Regex("^Settings for ") }).GetByRole(AriaRole.Link).Filter(new() { HasText = section });

    private static async Task OpenSectionAsync(IPage page, string section)
    {
        await SectionLink(page, section).ClickAsync();
        await Expect(SectionLink(page, section)).ToHaveAttributeAsync("aria-current", "page");
    }

    private static ILocator Confirm(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Confirm Settings" });

    /// <summary>
    /// The page stays open, and has nothing to save once the saved settings are loaded again.
    /// </summary>
    private static async Task SaveAsync(IPage page)
    {
        await Confirm(page).ClickAsync();
        await Expect(Confirm(page)).ToHaveCountAsync(0);
    }

    /// <summary>
    /// The count inputs apply on change, which a fill alone doesn't fire, so this leaves the field as a person would.
    /// </summary>
    private static async Task FillCountAsync(ILocator input, string value)
    {
        await input.FillAsync(value);
        await input.PressAsync("Tab");
    }

    private static Task OpenNewDraftFormAsync(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Add Another Draft" }).ClickAsync();

    [Test]
    public async Task EditLeagueLoadsAndSavesSettings()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var editPath = $"/edit-league/{league.LeagueID}/{league.Year}";
        var page = await NewSignedInPageAsync(managerUserID, editPath);

        await Expect(Ui.Heading(page, "Edit League")).ToBeVisibleAsync();
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync(LeagueScenarios.TwoPlayerSmall.StandardGames.ToString());
        await Expect(page.Locator("#counterPicks")).ToHaveValueAsync(LeagueScenarios.TwoPlayerSmall.CounterPicks.ToString());
        await Expect(Confirm(page)).ToHaveCountAsync(0);

        await page.Locator("#leagueYearName").FillAsync("UI Year Name");
        await FillCountAsync(page.Locator("#standardGames"), "4");
        await OpenSectionAsync(page, Draft);
        await Expect(page.Locator("#gamesToDraft-0")).ToHaveValueAsync(LeagueScenarios.TwoPlayerSmall.GamesToDraft.ToString());
        await OpenSectionAsync(page, InSeason);
        await Expect(page.Locator("#willReleaseDroppableGames")).ToBeVisibleAsync();
        await UnlimitedSwitch(page, "Will Release").CheckAsync(new() { Force = true });
        await Expect(page.Locator("#willReleaseDroppableGames")).ToHaveCountAsync(0);
        await page.Locator("#willNotReleaseDroppableGames").FillAsync("2");
        await SaveAsync(page);
        await Expect(page).ToHaveURLAsync(new Regex($"{editPath}\\?section=in-season$"));

        var settings = (await league.GetLeagueYearAsync()).Settings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.LeagueYearName, Is.EqualTo("UI Year Name"));
            Assert.That(settings.Slots.StandardGameSlots, Has.Count.EqualTo(4));
            Assert.That(settings.UnlimitedWillReleaseDroppableGames, Is.True);
            Assert.That(settings.WillNotReleaseDroppableGames, Is.EqualTo(2));
        }

        await page.GotoAsync(editPath);
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync("4");
        await Expect(page.Locator("#leagueYearName")).ToHaveValueAsync("UI Year Name");
        await OpenSectionAsync(page, InSeason);
        await Expect(UnlimitedSwitch(page, "Will Release")).ToBeCheckedAsync();
        await Expect(page.Locator("#willReleaseDroppableGames")).ToHaveCountAsync(0);
        await Expect(page.Locator("#willNotReleaseDroppableGames")).ToHaveValueAsync("2");
    }

    [Test]
    public async Task ALeagueWithOneDraftOnlyChangesBidsWhenTheManagerDoes()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.Standard);
        var editPath = $"/edit-league/{league.LeagueID}/{league.Year}";
        var page = await NewSignedInPageAsync(managerUserID, editPath);
        var enableBids = page.GetByRole(AriaRole.Checkbox, new() { Name = "Enable Bids" });
        await OpenSectionAsync(page, InSeason);
        await Expect(enableBids).Not.ToBeCheckedAsync();
        await Expect(Confirm(page)).ToHaveCountAsync(0);

        await OpenSectionAsync(page, Roster);
        await page.Locator("#leagueYearName").FillAsync("No Bids");
        await SaveAsync(page);
        Assert.That((await league.GetLeagueYearAsync()).Settings.EnableBids, Is.False);

        await OpenSectionAsync(page, InSeason);
        await enableBids.CheckAsync();
        await Expect(page.Locator("#minimumBidAmount")).ToBeVisibleAsync();
        await SaveAsync(page);
        await Expect(page.Locator("#minimumBidAmount")).ToBeVisibleAsync();
        await Expect(enableBids).ToBeCheckedAsync();
        Assert.That((await league.GetLeagueYearAsync()).Settings.EnableBids, Is.True);

        await page.Locator("#minimumBidAmount").FillAsync("5");
        await SaveAsync(page);

        // Turning bids off hides the minimum bid, so an edit to it that wasn't saved is undone.
        await page.Locator("#minimumBidAmount").FillAsync("");
        await enableBids.UncheckAsync();
        await SaveAsync(page);
        await Expect(enableBids).Not.ToBeCheckedAsync();
        var settings = (await league.GetLeagueYearAsync()).Settings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.EnableBids, Is.False);
            Assert.That(settings.MinimumBidAmount, Is.EqualTo(5));
        }

        await enableBids.CheckAsync();
        await Expect(page.Locator("#minimumBidAmount")).ToHaveValueAsync("5");
    }

    /// <summary>
    /// New slots get their IDs when they're saved, so the page has to load them before it saves again.
    /// </summary>
    [Test]
    public async Task SavingTwiceKeepsTheSlotsAddedByTheFirstSave()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}");

        await FillCountAsync(page.Locator("#standardGames"), "4");
        await SaveAsync(page);
        var slotIDs = (await league.GetLeagueYearAsync()).Settings.Slots.StandardGameSlots.Select(x => x.LeagueSlotID).ToList();
        Assert.That(slotIDs, Has.Count.EqualTo(4));

        await page.Locator("#leagueYearName").FillAsync("Saved Twice");
        await SaveAsync(page);
        var settings = (await league.GetLeagueYearAsync()).Settings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.LeagueYearName, Is.EqualTo("Saved Twice"));
            Assert.That(settings.Slots.StandardGameSlots.Select(x => x.LeagueSlotID), Is.EqualTo(slotIDs));
        }
    }

    /// <summary>
    /// Nothing else on this page saves a draft's date, and a save used to drop it without a word.
    /// </summary>
    [Test]
    public async Task ASingleDraftsScheduledDateIsKept()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}?section=draft");
        var scheduledDate = page.Locator("#scheduledDate-0");
        var date = $"{league.Year}-11-15";
        await Expect(scheduledDate).ToHaveValueAsync("");

        await scheduledDate.FillAsync(date);
        await SaveAsync(page);
        await Expect(scheduledDate).ToHaveValueAsync(date);
        await page.ReloadAsync();
        await Expect(scheduledDate).ToHaveValueAsync(date);

        // A later save of something else keeps it too.
        await OpenSectionAsync(page, Roster);
        await page.Locator("#leagueYearName").FillAsync("Dated");
        await SaveAsync(page);
        var leagueYear = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.LeagueYearName, Is.EqualTo("Dated"));
            Assert.That(leagueYear.Drafts.Single().ScheduledDate?.ToString("yyyy-MM-dd"), Is.EqualTo(date));
        }
    }

    private static readonly Regex LongDate = new(@"^[A-Z][a-z]+ \d{2}, \d{4}$");

    private static ILocator DateHeld(IPage page) =>
        page.Locator("form dl > div").Filter(new() { Has = page.GetByText("Date Held:", new() { Exact = true }) }).Locator("dd");

    /// <summary>
    /// The server refuses a new scheduled date by then, but not more games to draft.
    /// </summary>
    [Test]
    public async Task AStartedDraftShowsTheDateItWasHeld()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall, startDraft: true);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}?section=draft");

        await Expect(DateHeld(page)).ToHaveTextAsync(LongDate);
        await Expect(page.Locator("#scheduledDate-0")).ToHaveCountAsync(0);
        await Expect(page.Locator("#gamesToDraft-0")).ToBeEnabledAsync();

        await OpenSectionAsync(page, Roster);
        await page.Locator("#leagueYearName").FillAsync("Started");
        await SaveAsync(page);
        Assert.That((await league.GetLeagueYearAsync()).Settings.LeagueYearName, Is.EqualTo("Started"));
    }

    [Test]
    public async Task TheDraftScheduleShowsWhenEachDraftWasHeld()
    {
        var laterDraft = new DraftSettingsRequest
        {
            ScheduledDate = new DateTimeOffset(DateTime.UtcNow.Year + 1, 11, 15, 0, 0, 0, TimeSpan.Zero),
            GamesToDraft = 1,
            CounterPicksToDraft = 0,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake"
        };
        var scenario = new LeagueScenario { Name = "UiDraftSchedule", PlayerCount = 2, StandardGames = 2, GamesToDraft = 1, CounterPicks = 0, CounterPicksToDraft = 0, LaterDrafts = [laterDraft] };
        var (league, managerUserID) = await NewLeagueAsync(scenario, startDraft: true);
        var page = await NewSignedInPageAsync(managerUserID, $"/league/{league.LeagueID}/{league.Year}");

        await Ui.ClickSidebarActionAsync(page, "Draft Schedule");
        var rows = page.GetByRole(AriaRole.Dialog, new() { Name = "Draft Schedule" }).GetByRole(AriaRole.Row);
        await Expect(rows.Nth(1).Locator("[data-label='Scheduled Date']")).ToHaveTextAsync("—");
        await Expect(rows.Nth(1).Locator("[data-label='Date Held']")).ToHaveTextAsync(LongDate);
        await Expect(rows.Nth(2).Locator("[data-label='Scheduled Date']")).ToHaveTextAsync(laterDraft.ScheduledDate.Value.ToString("yyyy-MM-dd"));
        await Expect(rows.Nth(2).Locator("[data-label='Date Held']")).ToHaveTextAsync("—");
    }

    [Test]
    public async Task UndoingAChangeByHandLeavesNothingToSave()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}?section=in-season");
        await Expect(SectionLink(page, InSeason)).ToHaveAttributeAsync("aria-current", "page");

        await page.Locator("#minimumBidAmount").FillAsync("5");
        await Expect(Confirm(page)).ToBeEnabledAsync();
        await OpenSectionAsync(page, Advanced);
        await Expect(Confirm(page)).ToBeEnabledAsync();
        await OpenSectionAsync(page, InSeason);
        await page.Locator("#minimumBidAmount").FillAsync(LeagueScenarios.TwoPlayerSmall.MinimumBidAmount.ToString());
        await Expect(Confirm(page)).ToHaveCountAsync(0);
    }

    private static ILocator GeneralLink(IPage page) => page.GetByRole(AriaRole.Navigation, new() { Name = "General League Options" }).GetByRole(AriaRole.Link);

    private static ILocator ChangeSettings(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Change Settings" });

    /// <summary>
    /// The year's settings and the league's own options are saved apart, so each form's edits outlive the other's save.
    /// </summary>
    [Test]
    public async Task EachFormKeepsItsEditsWhenTheOtherSaves()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}");

        await page.Locator("#leagueYearName").FillAsync("Year Edit");
        await GeneralLink(page).ClickAsync();
        await Expect(Confirm(page)).ToHaveCountAsync(0);
        await page.Locator("#leagueName").FillAsync("First Name");
        await ChangeSettings(page).ClickAsync();
        await Expect(ChangeSettings(page)).ToHaveCountAsync(0);
        var leagueYear = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.League.LeagueName, Is.EqualTo("First Name"));
            Assert.That(leagueYear.Settings.LeagueYearName, Is.Null);
        }

        await page.Locator("#leagueName").FillAsync("Second Name");
        await OpenSectionAsync(page, Roster);
        await Expect(page.Locator("#leagueYearName")).ToHaveValueAsync("Year Edit");
        await SaveAsync(page);
        leagueYear = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.League.LeagueName, Is.EqualTo("First Name"));
            Assert.That(leagueYear.Settings.LeagueYearName, Is.EqualTo("Year Edit"));
        }

        await GeneralLink(page).ClickAsync();
        await Expect(page.Locator("#leagueName")).ToHaveValueAsync("Second Name");
        await Expect(ChangeSettings(page)).ToBeEnabledAsync();
    }

    /// <summary>
    /// The league stops being One Shot by what it allows, so the page asks before saving that.
    /// </summary>
    [Test]
    public async Task LeavingOneShotAsksFirst()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerOneShot);
        Assert.That((await league.GetLeagueYearAsync()).Settings.OneShotMode, Is.True);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}");
        var dialog = Ui.Dialog(page, "Are you sure?");
        var enableBids = page.GetByRole(AriaRole.Checkbox, new() { Name = "Enable Bids" });

        await page.Locator("#leagueYearName").FillAsync("Still One Shot");
        await SaveAsync(page);
        Assert.That((await league.GetLeagueYearAsync()).Settings.LeagueYearName, Is.EqualTo("Still One Shot"));

        await OpenSectionAsync(page, InSeason);
        await page.GetByRole(AriaRole.Radio, new() { Name = "Private Until Accepted" }).CheckAsync(new() { Force = true });
        await Expect(enableBids).Not.ToBeCheckedAsync();
        await enableBids.CheckAsync();
        await Confirm(page).ClickAsync();
        await Accessibility.ExpectNoViolationsAsync(page);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(enableBids).ToBeCheckedAsync();
        Assert.That((await league.GetLeagueYearAsync()).Settings.OneShotMode, Is.True);

        await Confirm(page).ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Confirm Settings" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(Confirm(page)).ToHaveCountAsync(0);
        var settings = (await league.GetLeagueYearAsync()).Settings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.OneShotMode, Is.False);
            Assert.That(settings.EnableBids, Is.True);
            Assert.That(settings.TradingSystem, Is.EqualTo("PrivateUntilAccepted"));
        }

        await page.Locator("#minimumBidAmount").FillAsync("1");
        await SaveAsync(page);
    }

    /// <summary>
    /// The roster and the draft are resized apart, and the league is One Shot again once they match.
    /// </summary>
    [Test]
    public async Task AOneShotLeagueCanBeResized()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerOneShot);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}");

        await FillCountAsync(page.Locator("#standardGames"), "3");
        await OpenSectionAsync(page, Draft);
        await Expect(page.Locator("#gamesToDraft-0")).ToHaveValueAsync("2");
        await page.Locator("#gamesToDraft-0").FillAsync("3");
        await SaveAsync(page);

        var leagueYear = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(leagueYear.Settings.OneShotMode, Is.True);
            Assert.That(leagueYear.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(3));
            Assert.That(leagueYear.Drafts.Single().GamesToDraft, Is.EqualTo(3));
        }
    }

    /// <summary>
    /// A phone has no room for the sidebar, so a dropdown named for the current section opens the others.
    /// </summary>
    [Test]
    public async Task OnAPhoneTheSectionsAreInADropdown()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}", new ViewportSize { Width = 375, Height = 812 });
        ILocator Toggle(string section) => page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Button, new() { NameRegex = new Regex($"^{section}( |$)") });
        var menu = page.GetByRole(AriaRole.Menu);

        await page.Locator("#leagueYearName").FillAsync("Phone Year");
        await Expect(page.GetByRole(AriaRole.Navigation, new() { NameRegex = new Regex("^Settings for ") })).ToHaveCountAsync(0);
        await Toggle(Roster).ClickAsync();
        await Expect(menu.GetByRole(AriaRole.Menuitem)).ToHaveCountAsync(5);
        await Expect(menu.Locator("[aria-current]")).ToHaveCountAsync(1);
        await Expect(menu.Locator("[aria-current]")).ToContainTextAsync(Roster);
        var besideRoster = (await menu.Locator("[aria-current]").TextContentAsync())!.Replace(Roster, "").Trim();
        Assert.That(besideRoster, Is.Not.Empty);
        await Accessibility.ExpectNoViolationsAsync(page);
        await menu.GetByRole(AriaRole.Menuitem, new() { Name = InSeason }).ClickAsync();

        await Expect(menu).ToBeHiddenAsync();
        await Expect(Toggle(InSeason)).ToBeVisibleAsync();
        // The change is in Roster, so what's said beside In-Season isn't what's said beside a section with changes of its own.
        await Expect(Toggle(InSeason)).Not.ToHaveTextAsync(InSeason);
        await Expect(Toggle(InSeason)).Not.ToHaveTextAsync(new Regex($"^{InSeason}\\s*{Regex.Escape(besideRoster)}$"));
        await Expect(page).ToHaveURLAsync(new Regex(@"\?section=in-season$"));
        await Expect(page.Locator("#minimumBidAmount")).ToBeVisibleAsync();
        await SaveAsync(page);
        Assert.That((await league.GetLeagueYearAsync()).Settings.LeagueYearName, Is.EqualTo("Phone Year"));
    }

    /// <summary>
    /// No year a new league can be in has finished, so the finished year is planted.
    /// </summary>
    [Test]
    public async Task AFinishedYearHasOnlyTheLeaguesOwnOptions()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewPageAsync();
        await Ui.PlantJsonAsync(page, new Regex("/api/League/GetLeagueYear\\?"), async route =>
        {
            var leagueYear = await Ui.FetchJsonAsync(route);
            leagueYear["supportedYear"]!["finished"] = true;
            return leagueYear;
        });
        await page.GotoAsync($"/dev/sign-in-as?userId={managerUserID}&returnUrl=/edit-league/{league.LeagueID}/{league.Year}?section=roster");

        await Expect(GeneralLink(page)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(page.GetByRole(AriaRole.Navigation, new() { NameRegex = new Regex("^Settings for ") })).ToHaveCountAsync(0);
        await Expect(page.Locator("#leagueYearName")).ToHaveCountAsync(0);

        await page.Locator("#leagueName").FillAsync("");
        await Expect(page.Locator("#leagueName-error")).Not.ToBeEmptyAsync();
        await Expect(ChangeSettings(page)).ToBeDisabledAsync();
        await page.Locator("#leagueName").FillAsync("Old League");
        await ChangeSettings(page).ClickAsync();
        await Expect(ChangeSettings(page)).ToHaveCountAsync(0);
        Assert.That((await league.GetLeagueYearAsync()).League.LeagueName, Is.EqualTo("Old League"));
    }

    [Test]
    public async Task EmptiedFieldsAreCaughtBeforeSaving()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}?section=advanced");

        await page.GetByRole(AriaRole.Button, new() { Name = "Counter Pick Deadline" }).ClickAsync();
        var deadline = page.Locator("#counterPickDeadline");
        var original = await deadline.InputValueAsync();
        await deadline.FillAsync("");
        await Expect(page.Locator("#counterPickDeadline-error")).Not.ToBeEmptyAsync();
        await Expect(Confirm(page)).ToBeDisabledAsync();
        await deadline.FillAsync(original);
        await Expect(Confirm(page)).ToHaveCountAsync(0);

        await OpenSectionAsync(page, InSeason);
        await page.Locator("#willReleaseDroppableGames").FillAsync("");
        await Expect(Confirm(page)).ToBeDisabledAsync();

        // By keyboard: tabbing to the switch keeps it clear of the save bar.
        await page.Locator("#willReleaseDroppableGames").PressAsync("Tab");
        var unlimited = UnlimitedSwitch(page, "Will Release");
        await Expect(unlimited).ToBeFocusedAsync();
        await page.WaitForFunctionAsync("() => document.activeElement.getBoundingClientRect().bottom <= document.querySelector('#saveBar').getBoundingClientRect().top");
        await unlimited.PressAsync("Space");
        await SaveAsync(page);
        Assert.That((await league.GetLeagueYearAsync()).Settings.UnlimitedWillReleaseDroppableGames, Is.True);
    }

    /// <summary>
    /// The save bar appears, and grows for a problem, under the field being typed in, so the page scrolls to keep both the
    /// field and its error in view. By mouse, since a field focused any other way is already scrolled clear of the bar.
    /// </summary>
    [Test]
    public async Task TheSaveBarDoesNotCoverTheFieldBeingEdited()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}?section=in-season", new ViewportSize { Width = 375, Height = 812 });
        var field = page.Locator("#willReleaseDroppableGames");
        await Expect(field).ToBeVisibleAsync();
        await field.EvaluateAsync("field => window.scrollBy(0, field.getBoundingClientRect().bottom - window.innerHeight + 5)");
        var box = (await field.BoundingBoxAsync())!;
        await page.Mouse.ClickAsync(box.X + 15, box.Y + box.Height / 2);
        await Expect(field).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("End");
        await page.Keyboard.PressAsync("Backspace");

        await Expect(page.Locator("#willReleaseDroppableGames-error")).Not.ToBeEmptyAsync();
        await page.WaitForFunctionAsync(
            "() => document.querySelector('#willReleaseDroppableGames-error').getBoundingClientRect().bottom <= document.querySelector('#saveBar').getBoundingClientRect().top",
            null, new() { Timeout = 5000 });
    }

    /// <summary>
    /// The query is the one Start New Year used to open the page with, which had each change to the number of games replace
    /// last year's special slots with a preset's.
    /// </summary>
    [Test]
    public async Task ChangingTheNumberOfGamesKeepsTheSpecialSlots()
    {
        var (league, managerUserID) = await NewLeagueAsync(SlotTestHelpers.Scenario("OneSpecialSlot", 4, 1, [["Remake"]]));
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}?freshSettings=true");

        await FillCountAsync(page.Locator("#standardGames"), "10");
        await SaveAsync(page);

        var settings = (await league.GetLeagueYearAsync()).Settings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.Slots.StandardGameSlots, Has.Count.EqualTo(10));
            Assert.That(settings.Slots.SpecialSlots().Select(slot => string.Join(",", slot.Requirements.RequiredTags)), Is.EqualTo(new[] { "Remake" }));
        }
    }

    [Test]
    public async Task SlotsAreAddedDuplicatedAndRemovedOneByOne()
    {
        var (league, managerUserID) = await NewLeagueAsync(SlotTestHelpers.Scenario("SpecialSlotLast", 4, 1, [["Remake"]]));
        var savedSlots = (await league.GetLeagueYearAsync()).Settings.Slots.StandardGameSlots.Select(slot => slot.LeagueSlotID).ToList();
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}");
        var standardGames = page.Locator("#standardGames");
        var newBadges = page.GetByRole(AriaRole.Row).GetByText("NEW", new() { Exact = true });

        await FillCountAsync(standardGames, "3");
        await Expect(page.Locator("#standardGames-error")).Not.ToBeEmptyAsync();
        await Expect(Confirm(page)).ToBeDisabledAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Regular Game 2", Exact = true }).ClickAsync();
        var remove = page.GetByRole(AriaRole.Button, new() { Name = "Remove Slot" });
        var restore = page.GetByRole(AriaRole.Button, new() { Name = "Restore Slot" });
        await remove.ClickAsync();
        await Expect(standardGames).ToHaveValueAsync("3");
        await restore.ClickAsync();
        await Expect(standardGames).ToHaveValueAsync("4");
        await Expect(Confirm(page)).ToHaveCountAsync(0);
        await remove.ClickAsync();
        await Expect(restore).ToBeVisibleAsync();
        await Expect(page.Locator("#standardGames-error")).ToHaveTextAsync("");

        await page.GetByRole(AriaRole.Button, new() { Name = "Add New Game Slot" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Regular Game 4" })).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Duplicate Slot" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Regular Game 5" })).ToBeVisibleAsync();
        await Expect(standardGames).ToHaveValueAsync("5");
        await Expect(newBadges).ToHaveCountAsync(2);
        await Accessibility.ExpectNoViolationsAsync(page);

        await SaveAsync(page);
        await Expect(newBadges).ToHaveCountAsync(0);
        await Expect(page.GetByRole(AriaRole.Row).GetByText("Removed", new() { Exact = true })).ToHaveCountAsync(0);
        var newSlots = (await league.GetLeagueYearAsync()).Settings.Slots.StandardGameSlots.Select(slot => slot.LeagueSlotID).ToList();
        Assert.That(newSlots, Has.Count.EqualTo(5));
        Assert.That(newSlots.Take(3), Is.EqualTo(new[] { savedSlots[0], savedSlots[2], savedSlots[3] }));
    }

    [Test]
    public async Task InvalidSettingsBlockConfirmingThem()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}");
        var confirm = Confirm(page);
        var standardGames = LeagueScenarios.TwoPlayerSmall.StandardGames;

        await page.Locator("#counterPicks").FillAsync((standardGames + 1).ToString());

        await page.Locator("#counterPicks").PressAsync("Tab");
        await Expect(confirm).ToBeDisabledAsync();
        await page.Locator("#counterPicks").FillAsync(LeagueScenarios.TwoPlayerSmall.CounterPicks.ToString());
        await page.Locator("#counterPicks").PressAsync("Tab");
        await Expect(confirm).ToHaveCountAsync(0);

        await OpenSectionAsync(page, Draft);
        await page.Locator("#gamesToDraft-0").FillAsync((standardGames + 1).ToString());
        await Expect(confirm).ToBeDisabledAsync();
        await Expect(page.GetByRole(AriaRole.Listitem).Filter(new() { HasText = $"cannot exceed standard games ({standardGames})" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task ManageDraftsAddsEditsAndDeletesADraft()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        await Expect(page.GetByText("Draft 1:")).ToBeVisibleAsync();

        await OpenNewDraftFormAsync(page);
        await page.Locator("#newDraftName").FillAsync("Cancelled Draft");
        await page.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true }).ClickAsync();
        await Expect(page.Locator("#newDraftName")).ToHaveCountAsync(0);
        await OpenNewDraftFormAsync(page);
        await Expect(page.Locator("#newDraftName")).ToHaveValueAsync("");

        await page.GetByPlaceholder("e.g. Summer Draft").FillAsync("UI Second Draft");
        await page.Locator("#gamesToDraft-new").FillAsync("2");
        await page.Locator("#counterPicksToDraft-new").FillAsync("2");
        // A warning only, since the slots for the new draft are added on Edit League afterwards.
        await Expect(page.GetByText("Total games to draft across all drafts")).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Add Draft" }).ClickAsync();
        await Expect(page.GetByText("Draft 2: UI Second Draft")).ToBeVisibleAsync();
        await Expect(page.Locator("#newDraftName")).ToHaveCountAsync(0);

        var added = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            // An even number of counter picks defaults to Linear.
            Assert.That(added.Drafts.Last().StandardGameDraftOrderMode, Is.EqualTo("Snake"));
            Assert.That(added.Drafts.Last().CounterPickDraftOrderMode, Is.EqualTo("Linear"));
            Assert.That(added.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(LeagueScenarios.TwoPlayerSmall.StandardGames));
            Assert.That(added.Settings.Slots.CounterPickSlots, Has.Count.EqualTo(LeagueScenarios.TwoPlayerSmall.CounterPicks));
        }

        await page.GetByRole(AriaRole.Button, new() { Name = "Edit", Exact = true }).Nth(1).ClickAsync();
        var nameInput = Ui.InputAfterLabel(page.Locator("body"), "Draft Name").First;
        await Expect(nameInput).ToHaveValueAsync("UI Second Draft");
        await nameInput.FillAsync("UI Renamed Draft");
        await page.GetByRole(AriaRole.Button, new() { Name = "Edit Draft Styles" }).First.ClickAsync();
        await page.GetByRole(AriaRole.Group, new() { Name = "Draft Style for Standard Games" }).First.GetByText("Linear", new() { Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Expect(page.GetByText("Draft 2: UI Renamed Draft")).ToBeVisibleAsync();
        Assert.That((await league.GetLeagueYearAsync()).Drafts.Last().StandardGameDraftOrderMode, Is.EqualTo("Linear"));

        await page.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Delete" }).ClickAsync();
        await Expect(page.GetByText("Draft 2:")).ToHaveCountAsync(0);

        var drafts = (await league.GetLeagueYearAsync()).Drafts;
        Assert.That(drafts.Select(draft => draft.Name), Has.None.EqualTo("UI Renamed Draft"));
    }

    [Test]
    public async Task ManageDraftsKeepsADraftUntilItsSlotsAreUntied()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        await league.Manager.LeagueManager.CreateLeagueDraftAsync(new CreateLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Name = "Later Draft",
            GamesToDraft = 1,
            CounterPicksToDraft = 0,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake",
        });
        await SlotTestHelpers.EditSettingsAsync(league, settings => settings.Slots.StandardGameSlots.Last().OpensStartingWithDraftNumber = 2);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        var delete = page.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true });
        await Expect(delete).ToBeDisabledAsync();
        await Accessibility.ExpectNoViolationsAsync(page);

        await page.Locator("#draftHasSlots-2").GetByRole(AriaRole.Link).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = $"Regular Game {LeagueScenarios.TwoPlayerSmall.StandardGames}", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Tie this Slot to a Draft") }).ClickAsync();
        await page.Locator("#slotDraft").SelectOptionAsync(new SelectOptionValue { Label = "None" });
        await SaveAsync(page);

        await page.GotoAsync($"/manage-drafts/{league.LeagueID}/{league.Year}");
        await delete.ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Delete" }).ClickAsync();
        await Expect(page.GetByText("Draft 2:")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task ManageDraftsBlocksAnInvalidNewDraft()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        var add = page.GetByRole(AriaRole.Button, new() { Name = "Add Draft" });
        await OpenNewDraftFormAsync(page);
        await page.Locator("#newDraftName").FillAsync("UI Second Draft");
        await Expect(add).ToBeEnabledAsync();

        await page.Locator("#gamesToDraft-new").FillAsync("0");
        await Expect(add).ToBeDisabledAsync();
        await Expect(page.GetByText("Draft 'UI Second Draft': must draft at least one game.")).ToBeVisibleAsync();
        await page.Locator("#gamesToDraft-new").FillAsync("1");
        await Expect(add).ToBeEnabledAsync();
    }

    [Test]
    public async Task ManageDraftsLinksToWhereANewDraftsSlotsAreAdded()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        await OpenNewDraftFormAsync(page);

        await page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Link, new() { Name = "Change League Options" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/edit-league/{league.LeagueID}/{league.Year}$"));
        await Expect(page.Locator("#standardGames")).ToBeVisibleAsync();
    }

    /// <summary>
    /// The slots for a new draft are added here, so until they are, the page can't hold up the league's other settings.
    /// </summary>
    [Test]
    public async Task ADraftWithoutEnoughSlotsDoesNotBlockSavingOtherSettings()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        await league.Manager.LeagueManager.CreateLeagueDraftAsync(new CreateLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Name = "Later Draft",
            GamesToDraft = LeagueScenarios.TwoPlayerSmall.StandardGames,
            CounterPicksToDraft = 0,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake",
        });
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}?section=draft");
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Visit the Manage Drafts page" })).ToBeVisibleAsync();
        await Expect(page.GetByText("Total games to draft across all drafts")).ToHaveCountAsync(0);
        await Expect(Confirm(page)).ToHaveCountAsync(0);

        await OpenSectionAsync(page, Roster);
        await page.Locator("#leagueYearName").FillAsync("More Slots Later");
        await SaveAsync(page);

        Assert.That((await league.GetLeagueYearAsync()).Settings.LeagueYearName, Is.EqualTo("More Slots Later"));
    }

    /// <summary>
    /// The server refuses any other change to a draft that has started.
    /// </summary>
    [Test]
    public async Task ManageDraftsChangesOnlyTheNameOfAStartedDraft()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall, startDraft: true);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");

        await page.GetByRole(AriaRole.Button, new() { Name = "Edit", Exact = true }).ClickAsync();
        await Expect(page.Locator("#scheduledDate-edit")).ToHaveCountAsync(0);
        await Expect(DateHeld(page)).ToHaveTextAsync(LongDate);
        await Expect(page.Locator("#gamesToDraft-edit")).ToBeDisabledAsync();
        await Expect(page.Locator("#counterPicksToDraft-edit")).ToBeDisabledAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Edit Draft Styles" })).ToHaveCountAsync(0);

        await page.Locator("#editDraftName").FillAsync("UI Started Draft");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Expect(page.GetByText("Draft 1: UI Started Draft")).ToBeVisibleAsync();
    }

    [Test]
    public async Task ManageDraftsWantsADateWhenBidsStopAtTheNextDraft()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        var add = page.GetByRole(AriaRole.Button, new() { Name = "Add Draft" });
        await OpenNewDraftFormAsync(page);
        await page.Locator("#newDraftName").FillAsync("Dated Draft");
        await page.Locator("#scheduledDate-new").FillAsync($"{league.Year}-11-15");
        await add.ClickAsync();
        await Expect(page.GetByText("Draft 2: Dated Draft")).ToBeVisibleAsync();

        await page.GotoAsync($"/edit-league/{league.LeagueID}/{league.Year}?section=roster");
        await FillCountAsync(page.Locator("#standardGames"), "10");
        await OpenSectionAsync(page, InSeason);
        await page.GetByRole(AriaRole.Checkbox, new() { Name = "Only allow bids for games that release before the next scheduled draft" }).CheckAsync();
        await SaveAsync(page);

        await page.GotoAsync($"/manage-drafts/{league.LeagueID}/{league.Year}");
        await OpenNewDraftFormAsync(page);
        await page.Locator("#newDraftName").FillAsync("Undated Draft");
        await Expect(add).ToBeDisabledAsync();
        await page.Locator("#scheduledDate-new").FillAsync($"{league.Year}-12-01");
        await Expect(add).ToBeEnabledAsync();
    }

    [Test]
    public async Task ManageDraftsOnlyShowsAFinishedYearsDrafts()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, "/about");
        await page.RouteAsync("**/api/League/GetLeagueYear*", async route =>
        {
            var response = await route.FetchAsync();
            var leagueYear = JsonNode.Parse(await response.TextAsync())!;
            leagueYear["supportedYear"]!["finished"] = true;
            await route.FulfillAsync(new() { Response = response, Body = leagueYear.ToJsonString() });
        });

        await page.GotoAsync($"/manage-drafts/{league.LeagueID}/{league.Year}");
        await Expect(page.GetByText("Draft 1:")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Edit", Exact = true })).ToHaveCountAsync(0);
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Add Another Draft" })).ToHaveCountAsync(0);
    }

    /// <summary>
    /// A One Shot league has one draft, which fills the roster, so a smaller draft or a second one ends it.
    /// </summary>
    [Test]
    public async Task ManageDraftsAsksBeforeLeavingOneShot()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerOneShot);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        var dialog = Ui.Dialog(page, "Are you sure?");
        var save = page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true });

        await page.GetByRole(AriaRole.Button, new() { Name = "Edit", Exact = true }).ClickAsync();
        await page.Locator("#editDraftName").FillAsync("Still One Shot");
        await save.ClickAsync();
        await Expect(page.GetByText("Draft 1: Still One Shot")).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Edit", Exact = true }).ClickAsync();
        await page.Locator("#gamesToDraft-edit").FillAsync("1");
        await save.ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(page.Locator("#gamesToDraft-edit")).ToHaveValueAsync("1");

        await OpenNewDraftFormAsync(page);
        await page.Locator("#newDraftName").FillAsync("Second Draft");
        await page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Button, new() { Name = "Add Draft" }).ClickAsync();
        await Expect(dialog).ToBeVisibleAsync();
        Assert.That((await league.GetLeagueYearAsync()).Settings.OneShotMode, Is.True);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Add Draft" }).ClickAsync();
        await Expect(page.GetByText("Draft 2: Second Draft")).ToBeVisibleAsync();
        Assert.That((await league.GetLeagueYearAsync()).Settings.OneShotMode, Is.False);
    }

    /// <summary>
    /// A draft can have more games than a player has open slots, whose later turns are then skipped.
    /// </summary>
    [Test]
    public async Task ManageDraftsNamesThePlayersADraftWillSkip()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerOneShot, startDraft: true);
        await league.DraftToCompletionAsync();
        await league.Manager.LeagueManager.CreateLeagueDraftAsync(new CreateLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Name = "Later Draft",
            GamesToDraft = 2,
            CounterPicksToDraft = 0,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake",
        });
        await SlotTestHelpers.AddSlotsAsync(league, 1, 1);
        var publisherNames = (await league.GetLeagueYearAsync()).Publishers.Select(publisher => publisher.PublisherName);

        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        var rows = page.Locator("#unfilledSlotsReminder").GetByRole(AriaRole.Row);
        var standardGames = rows.Filter(new() { HasText = "Standard Games" });
        await Expect(standardGames.GetByRole(AriaRole.Cell).Last).ToHaveTextAsync("0");
        await Expect(rows.Filter(new() { HasText = "Counter Picks" }).GetByRole(AriaRole.Button)).ToHaveCountAsync(0);

        await standardGames.GetByRole(AriaRole.Button).HoverAsync();
        foreach (var publisherName in publisherNames)
        {
            await Expect(page.Locator(".popover").Filter(new() { HasText = publisherName })).ToBeVisibleAsync();
            await Expect(page.Locator("#skippedPlayers-2")).ToContainTextAsync(publisherName);
        }
        await Expect(page.Locator("#skippedPlayers-1")).ToHaveCountAsync(0);
        await Accessibility.ExpectNoViolationsAsync(page);
    }

    /// <summary>
    /// Without bids, a dropped game is replaced only by raising a later draft, past what the drafts were planned to fill.
    /// </summary>
    [Test]
    public async Task ADraftCanBeRaisedToReplaceARemovedGame()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerOneShot, startDraft: true);
        await league.DraftToCompletionAsync();
        await league.Manager.LeagueManager.CreateLeagueDraftAsync(new CreateLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Name = "Later Draft",
            GamesToDraft = 1,
            CounterPicksToDraft = 0,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake",
        });
        await SlotTestHelpers.AddSlotsAsync(league, 1, 0);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        var reminder = page.Locator("#unfilledSlotsReminder");
        await Expect(page.GetByText("Draft 2: Later Draft")).ToBeVisibleAsync();
        await Expect(reminder).ToHaveCountAsync(0);

        var publishers = (await league.GetLeagueYearAsync()).Publishers;
        var counterPicked = publishers.SelectMany(publisher => publisher.Games).Where(game => game.CounterPick).Select(game => game.MasterGame!.MasterGameID).ToHashSet();
        var (publisherID, removed) = publishers.SelectMany(publisher => publisher.Games.Select(game => (publisher.PublisherID, Game: game)))
            .First(x => !x.Game.CounterPick && !counterPicked.Contains(x.Game.MasterGame!.MasterGameID));
        await league.Manager.LeagueManager.RemovePublisherGameAsync(new GameRemoveRequest { PublisherID = publisherID, PublisherGameID = removed.PublisherGameID });

        await page.ReloadAsync();
        await Expect(reminder.GetByRole(AriaRole.Row).Filter(new() { HasText = "Standard Games" }).GetByRole(AriaRole.Cell)).ToHaveTextAsync(["Standard Games", "3", "2", "1", "0", "1"]);
        await Expect(reminder.GetByRole(AriaRole.Listitem)).ToHaveTextAsync(["1 more Standard Game"]);
        await Accessibility.ExpectNoViolationsAsync(page);

        var tooManyGames = page.GetByText("Total games to draft across all drafts");
        await page.GetByRole(AriaRole.Button, new() { Name = "Edit", Exact = true }).Last.ClickAsync();
        await page.Locator("#gamesToDraft-edit").FillAsync("3");
        await Expect(tooManyGames).ToBeVisibleAsync();
        await page.Locator("#gamesToDraft-edit").FillAsync("2");
        await Expect(tooManyGames).ToHaveCountAsync(0);
        await page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Expect(page.Locator("#gamesToDraft-edit")).ToHaveCountAsync(0);
        await Expect(reminder).ToHaveCountAsync(0);

        // Only the player with the removed game has a slot for the added one.
        await Expect(page.Locator("#skippedPlayers-2")).ToContainTextAsync(publishers.Single(publisher => publisher.PublisherID != publisherID).PublisherName);
        await Expect(page.Locator("#skippedPlayers-2")).Not.ToContainTextAsync(publishers.Single(publisher => publisher.PublisherID == publisherID).PublisherName);

        // The drafts now add up to more games than the roster, which mustn't stop the other settings being saved.
        await page.GotoAsync($"/edit-league/{league.LeagueID}/{league.Year}");
        await page.Locator("#leagueYearName").FillAsync("Raised");
        await SaveAsync(page);
    }
}
