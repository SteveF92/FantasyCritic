using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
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

    [Test]
    public async Task EditLeagueLoadsAndSavesSettings()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var editPath = $"/edit-league/{league.LeagueID}/{league.Year}";
        var page = await NewSignedInPageAsync(managerUserID, editPath);

        await Expect(Ui.Heading(page, "Edit League Year Settings")).ToBeVisibleAsync();
        await Expect(page.Locator("#standardGames")).ToHaveValueAsync(LeagueScenarios.TwoPlayerSmall.StandardGames.ToString());
        await Expect(page.Locator("#counterPicks")).ToHaveValueAsync(LeagueScenarios.TwoPlayerSmall.CounterPicks.ToString());
        await Expect(page.Locator("#gamesToDraft-0")).ToHaveValueAsync(LeagueScenarios.TwoPlayerSmall.GamesToDraft.ToString());
        await Expect(page.Locator("#willReleaseDroppableGames")).ToBeVisibleAsync();

        await page.Locator("#standardGames").FillAsync("4");
        await UnlimitedSwitch(page, "Will Release").CheckAsync(new() { Force = true });
        await Expect(page.Locator("#willReleaseDroppableGames")).ToHaveCountAsync(0);
        await page.Locator("#willNotReleaseDroppableGames").FillAsync("2");
        await page.Locator("#leagueYearName").FillAsync("UI Year Name");

        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Settings" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/league/{league.LeagueID}/{league.Year}$"));
        await Expect(Ui.Heading(page, "UI Year Name", 1)).ToBeVisibleAsync();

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
        await Expect(UnlimitedSwitch(page, "Will Release")).ToBeCheckedAsync();
        await Expect(page.Locator("#willReleaseDroppableGames")).ToHaveCountAsync(0);
        await Expect(page.Locator("#willNotReleaseDroppableGames")).ToHaveValueAsync("2");
    }

    [Test]
    public async Task ALeagueWithoutBidsKeepsThemOffUntilTheManagerTurnsThemOn()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.Standard);
        var editPath = $"/edit-league/{league.LeagueID}/{league.Year}";
        var page = await NewSignedInPageAsync(managerUserID, editPath);
        var enableBids = page.GetByRole(AriaRole.Checkbox, new() { Name = "Enable Bids" });
        await Expect(enableBids).Not.ToBeCheckedAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Settings" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/league/{league.LeagueID}/{league.Year}$"));
        Assert.That((await league.GetLeagueYearAsync()).Settings.EnableBids, Is.False);

        await page.GotoAsync(editPath);
        await enableBids.CheckAsync();
        await Expect(page.Locator("#minimumBidAmount")).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Settings" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/league/{league.LeagueID}/{league.Year}$"));
        Assert.That((await league.GetLeagueYearAsync()).Settings.EnableBids, Is.True);

        await page.GotoAsync(editPath);
        await Expect(page.Locator("#minimumBidAmount")).ToBeVisibleAsync();
        await Expect(enableBids).ToHaveCountAsync(0);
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

        await page.Locator("#standardGames").FillAsync("10");
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Settings" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex($"/league/{league.LeagueID}/{league.Year}$"));

        var settings = (await league.GetLeagueYearAsync()).Settings;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.Slots.StandardGameSlots, Has.Count.EqualTo(10));
            Assert.That(settings.Slots.SpecialSlots().Select(slot => string.Join(",", slot.Requirements.RequiredTags)), Is.EqualTo(new[] { "Remake" }));
        }
    }

    [Test]
    public async Task InvalidSettingsBlockConfirmingThem()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/edit-league/{league.LeagueID}/{league.Year}");
        var confirm = page.GetByRole(AriaRole.Button, new() { Name = "Confirm Settings" });
        await Expect(confirm).ToBeEnabledAsync();
        var standardGames = LeagueScenarios.TwoPlayerSmall.StandardGames;

        await page.Locator("#counterPicks").FillAsync((standardGames + 1).ToString());

        await page.Locator("#counterPicks").PressAsync("Tab");
        await Expect(confirm).ToBeDisabledAsync();
        await page.Locator("#counterPicks").FillAsync(LeagueScenarios.TwoPlayerSmall.CounterPicks.ToString());
        await page.Locator("#counterPicks").PressAsync("Tab");
        await Expect(confirm).ToBeEnabledAsync();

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

        await page.GetByPlaceholder("e.g. Summer Draft").FillAsync("UI Second Draft");
        await Ui.InputAfterLabel(page.Locator("body"), "Games to Draft").FillAsync("1");
        await Ui.InputAfterLabel(page.Locator("body"), "Additional Standard Games").FillAsync("1");
        await page.GetByRole(AriaRole.Button, new() { Name = "Add Draft" }).ClickAsync();
        await Expect(page.GetByText("Draft 2: UI Second Draft")).ToBeVisibleAsync();
        await Expect(page.Locator("#newDraftName")).ToHaveValueAsync("");
        await Expect(page.Locator("#newDraftName-error")).ToHaveTextAsync("");

        await page.GetByRole(AriaRole.Button, new() { Name = "Edit", Exact = true }).Nth(1).ClickAsync();
        var nameInput = Ui.InputAfterLabel(page.Locator("body"), "Draft Name").First;
        await Expect(nameInput).ToHaveValueAsync("UI Second Draft");
        await nameInput.FillAsync("UI Renamed Draft");
        await page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Expect(page.GetByText("Draft 2: UI Renamed Draft")).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Delete" }).ClickAsync();
        await Expect(page.GetByText("Draft 2:")).ToHaveCountAsync(0);

        var drafts = (await league.GetLeagueYearAsync()).Drafts;
        Assert.That(drafts.Select(draft => draft.Name), Has.None.EqualTo("UI Renamed Draft"));
    }

    [Test]
    public async Task ManageDraftsBlocksAnInvalidNewDraft()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var page = await NewSignedInPageAsync(managerUserID, $"/manage-drafts/{league.LeagueID}/{league.Year}");
        var add = page.GetByRole(AriaRole.Button, new() { Name = "Add Draft" });
        await page.Locator("#newDraftName").FillAsync("UI Second Draft");
        await Expect(add).ToBeEnabledAsync();

        await page.Locator("#newDraftGamesToDraft").FillAsync("0");
        await Expect(add).ToBeDisabledAsync();
        await Expect(page.GetByText("Draft 'UI Second Draft': must draft at least one game.")).ToBeVisibleAsync();
        await page.Locator("#newDraftGamesToDraft").FillAsync("1");
        await Expect(add).ToBeEnabledAsync();

        var roomForCounterPicks = LeagueScenarios.TwoPlayerSmall.StandardGames - LeagueScenarios.TwoPlayerSmall.CounterPicks;
        await page.Locator("#newDraftAdditionalCounterPicks").FillAsync((roomForCounterPicks + 1).ToString());
        await Expect(add).ToBeDisabledAsync();
        await Expect(page.Locator("#newDraftAdditionalCounterPicks-error")).ToHaveTextAsync($"The Additional Counter Picks field must be {roomForCounterPicks} or less");
        await page.Locator("#newDraftAdditionalStandardGames").FillAsync("1");
        await Expect(add).ToBeEnabledAsync();
    }
}
