using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.Draft;

/// <summary>
/// Auto draft, set by a player and by the manager, and the manager's draft controls: drafting for the next player,
/// pausing, undoing, skipping, resuming and resetting.
/// </summary>
public sealed class DraftControlTests : DraftTestBase
{
    private const string Off = "Off";
    private const string StandardGamesOnly = "Standard Games Only (Don't Auto Draft Counter Picks)";
    private const string All = "On (Including Counter Picks)";

    private static string LeaguePath(LeagueFixture league) => $"/league/{league.LeagueID}/{league.Year}";

    [Test]
    public async Task PlayerSetsAutoDraft()
    {
        var (league, _) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var player = league.Publishers.Single(publisher => publisher.DraftPosition == 2);
        var page = await NewSignedInPageAsync(await UserIDOfAsync(player), LeaguePath(league));

        await Ui.ClickSidebarActionAsync(page, "Set Auto Draft");
        var dialog = Ui.Dialog(page, "Edit Auto Draft");
        var mode = dialog.GetByLabel("Auto Draft", new() { Exact = true });
        var watchlistOnly = dialog.GetByRole(AriaRole.Checkbox, new() { Name = "Only Auto Draft from Watchlist" });
        await Expect(watchlistOnly).ToBeDisabledAsync();

        await mode.SelectOptionAsync(new SelectOptionValue { Label = All });
        await Expect(watchlistOnly).ToBeEnabledAsync();
        await dialog.GetByText("Only Auto Draft from Watchlist", new() { Exact = true }).ClickAsync();
        await Expect(watchlistOnly).ToBeCheckedAsync();

        // Turning auto draft off clears the watchlist option.
        await mode.SelectOptionAsync(new SelectOptionValue { Label = Off });
        await Expect(watchlistOnly).Not.ToBeCheckedAsync();
        await Expect(watchlistOnly).ToBeDisabledAsync();

        await mode.SelectOptionAsync(new SelectOptionValue { Label = StandardGamesOnly });
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Set Auto Draft" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(page.GetByText($"Auto draft set to {StandardGamesOnly}")).ToBeVisibleAsync();

        await Ui.ClickSidebarActionAsync(page, "Set Auto Draft");
        await Expect(mode).ToHaveValueAsync("StandardGamesOnly");
        var publisher = (await league.GetLeagueYearAsync()).Publishers.Single(p => p.PublisherID == player.PublisherID);
        Assert.That(publisher.AutoDraftMode, Is.EqualTo("StandardGamesOnly"));
    }

    [Test]
    public async Task ManagerSetsAPlayersAutoDraft()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall);
        var player = league.Publishers.Single(publisher => publisher.DraftPosition == 2);
        var page = await NewSignedInPageAsync(managerUserID, LeaguePath(league));

        await Ui.ClickSidebarActionAsync(page, "Edit Player Auto Draft");
        var dialog = Ui.Dialog(page, "Edit Auto Draft");
        var playerMode = dialog.GetByLabel(player.PublisherName, new() { Exact = true });
        await Expect(playerMode).ToHaveValueAsync("Off");
        await playerMode.SelectOptionAsync(new SelectOptionValue { Label = All });
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Set Auto Draft" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();

        await Ui.WaitUntilAsync(
            async () => (await league.GetLeagueYearAsync()).Publishers.Single(p => p.PublisherID == player.PublisherID).AutoDraftMode == "All",
            "the player's auto draft to be saved");
    }

    [Test]
    public async Task ManagerDraftControls()
    {
        var (league, managerUserID) = await NewLeagueAsync(LeagueScenarios.TwoPlayerSmall, startDraft: true);
        var page = await NewSignedInPageAsync(managerUserID, LeaguePath(league));

        // Draft for whoever is next.
        var next = await NextUpAsync(league);
        var game = await DraftableGameNameAsync(league, next);
        await Ui.ClickSidebarActionAsync(page, "Draft Game for Next Player");
        var draftDialog = Ui.Dialog(page, "Select Draft Game");
        await Expect(draftDialog.GetByRole(AriaRole.Heading, new() { Name = "Top Available Games" })).ToBeVisibleAsync();
        await SelectGameRowAsync(draftDialog, game);
        await draftDialog.GetByRole(AriaRole.Button, new() { Name = "Add Game to Publisher" }).ClickAsync();
        await Expect(page.GetByText($"{game} drafted by {next.PublisherName}")).ToBeVisibleAsync();
        await Expect(page.GetByText(game).First).ToBeVisibleAsync();

        // Pause, then undo that pick.
        await Ui.ClickSidebarActionAsync(page, "Pause Draft");
        var pauseDialog = Ui.Dialog(page, "Pause Draft");
        await Expect(pauseDialog).ToContainTextAsync("Do you wish to pause the draft?");
        await pauseDialog.GetByRole(AriaRole.Button, new() { Name = "Pause Draft" }).ClickAsync();
        await Expect(page.GetByText("Draft has been paused.", new() { Exact = true })).ToBeVisibleAsync();
        var pausedBanner = page.GetByText("The draft has been paused. You can undo games that have been drafted.");
        await Expect(pausedBanner).ToBeVisibleAsync();

        await Ui.ClickSidebarActionAsync(page, "Undo Last Drafted Game");
        await Ui.Dialog(page, "Undo Last Drafted Game").GetByRole(AriaRole.Button, new() { Name = "Undo Last Drafted Game" }).ClickAsync();
        await Expect(page.GetByText("Last action was undone.")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Table).GetByText(game)).ToHaveCountAsync(0);

        // With the pick undone, it's the same player's turn again.
        await Ui.ClickSidebarActionAsync(page, "Skip Current Pick");
        var skipDialog = Ui.Dialog(page, "Skip Current Pick");
        await Expect(skipDialog).ToContainTextAsync(next.PublisherName);
        await skipDialog.GetByRole(AriaRole.Button, new() { Name = "Skip Current Pick" }).ClickAsync();
        await Expect(page.GetByText("Turn was skipped.")).ToBeVisibleAsync();

        // The paused draft banner's button, rather than the sidebar's.
        await pausedBanner.GetByRole(AriaRole.Button, new() { Name = "Resume Draft", Exact = true }).ClickAsync();
        var resumeDialog = Ui.Dialog(page, "Resume Draft");
        await Expect(resumeDialog).ToContainTextAsync("Do you wish to unpause the draft?");
        await resumeDialog.GetByRole(AriaRole.Button, new() { Name = "Resume Draft" }).ClickAsync();
        await Expect(page.GetByText("Draft has been un-paused.")).ToBeVisibleAsync();

        // Resetting needs its confirmation typed, and puts the league back before the draft.
        await Ui.ClickSidebarActionAsync(page, "Reset Draft");
        var resetDialog = Ui.Dialog(page, "Reset Draft");
        var resetButton = resetDialog.GetByRole(AriaRole.Button, new() { Name = "Reset Draft" });
        await Expect(resetButton).ToBeDisabledAsync();
        await resetDialog.GetByRole(AriaRole.Textbox).FillAsync("RESET DRAFT");
        await resetButton.ClickAsync();
        await Expect(page.GetByText("Draft has been reset.")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Start Drafting!" })).ToBeVisibleAsync();
    }
}
