using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using Microsoft.Playwright;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.PostDraft;

/// <summary>
/// Playing in a league whose slots have rules of their own: slots locked until a later draft, slots to search by, a
/// counter pick that fits no slot, and a slot the league scores itself.
/// </summary>
public sealed class SpecialSlotTests : PostDraftTestBase
{
    private const string NewGamingFranchise = "NewGamingFranchise";

    private static LeagueScenario Scenario(LeagueSlotRequest[] games, LeagueSlotRequest[] counterPicks, int gamesToDraft, DraftSettingsRequest? secondDraft = null) =>
        new()
        {
            Name = "UiSpecialSlots",
            PlayerCount = 2,
            GamesToDraft = gamesToDraft,
            CounterPicksToDraft = counterPicks.Length,
            EnableBids = true,
            CounterPicksBlockDrops = false,
            LaterDrafts = secondDraft is null ? [] : [secondDraft],
            BuildSlots = _ => new LeagueSlotListsRequest { StandardGameSlots = games.ToList(), CounterPickSlots = counterPicks.ToList() },
        };

    [Test]
    public async Task AGameCannotBeMovedIntoASlotLockedUntilALaterDraft()
    {
        var locked = LeagueSlotLists.NewSlot(NewGamingFranchise);
        locked.OpensStartingWithDraftNumber = 2;
        var secondDraft = new DraftSettingsRequest { GamesToDraft = 1, CounterPicksToDraft = 0, StandardGameDraftOrderMode = "Snake", CounterPickDraftOrderMode = "Snake" };
        var (league, _) = await NewLeagueAsync(Scenario([LeagueSlotLists.NewSlot(), LeagueSlotLists.NewSlot(), locked], [], 1, secondDraft), startDraft: true);
        await league.DraftToCompletionAsync();
        var player = league.Publishers[1];
        var game = (await PublisherAsync(league, player)).Games.Single();
        var page = await NewSignedInPageAsync(await UserIDOfAsync(player), $"/publisher/{player.PublisherID}");

        await page.GetByRole(AriaRole.Button, new() { Name = "Move Games" }).ClickAsync();
        await page.GetByRole(AriaRole.Row).Filter(new() { HasText = game.GameName }).GetByRole(AriaRole.Button, new() { Name = "Move" }).ClickAsync();
        var here = page.GetByRole(AriaRole.Button, new() { Name = "Here", Exact = true });
        await Expect(here).ToHaveCountAsync(2);
        await Expect(page.GetByRole(AriaRole.Row).Filter(new() { HasText = "New Gaming Franchise" }).GetByRole(AriaRole.Button, new() { Name = "Here", Exact = true })).ToHaveCountAsync(0);

        await here.Nth(1).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirm Positions" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Move Games" })).ToBeVisibleAsync();
        Assert.That(SlotTestHelpers.GetSlotOf(await league.GetLeagueYearAsync(), game.PublisherGameID).LeagueSlot.SlotNumber, Is.EqualTo(1));
    }

    [Test]
    public async Task TheBidListCanBeFilteredToTheGamesThatFitASlot()
    {
        var (league, _) = await NewLeagueAsync(Scenario([LeagueSlotLists.NewSlot(), LeagueSlotLists.NewSlot(), LeagueSlotLists.NewSlot(NewGamingFranchise)], [], 1), startDraft: true);
        await league.DraftToCompletionAsync();
        var player = league.Publishers[1];
        var slotID = (await league.GetLeagueYearAsync()).Settings.Slots.StandardGameSlots.Last().LeagueSlotID;
        var allGames = await player.Session.League.TopAvailableGamesAsync(league.Year, league.LeagueID, player.PublisherID, null);
        var gamesForSlot = (await player.Session.League.TopAvailableGamesAsync(league.Year, league.LeagueID, player.PublisherID, slotID)).Select(game => game.MasterGame.GameName).ToHashSet();
        var topGame = allGames.First().MasterGame.GameName;
        var page = await NewSignedInPageAsync(await UserIDOfAsync(player), LeaguePath(league));

        await Ui.ClickSidebarActionAsync(page, "Place Bid");
        var dialog = Ui.Dialog(page, "Make a Bid");
        var filter = dialog.GetByRole(AriaRole.Group, new() { Name = "Top Available by Slot" });
        var all = filter.GetByRole(AriaRole.Button, new() { Name = "ALL", Exact = true });
        var franchise = filter.GetByRole(AriaRole.Button, new() { Name = "New Gaming Franchise" });
        await Expect(filter.GetByRole(AriaRole.Button)).ToHaveCountAsync(3);
        await Expect(all).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(dialog.GetByRole(AriaRole.Cell, new() { Name = topGame, Exact = true })).ToBeVisibleAsync();

        await franchise.ClickAsync();
        await Expect(franchise).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(all).ToHaveAttributeAsync("aria-pressed", "false");
        await Expect(dialog.GetByRole(AriaRole.Cell, new() { Name = gamesForSlot.First(), Exact = true })).ToBeVisibleAsync();
        var listed = await Ui.ColumnTextsAsync(dialog.GetByRole(AriaRole.Table), "Name");
        Assert.That(listed, Is.Not.Empty.And.All.Matches<string>(gamesForSlot.Contains));
    }

    /// <summary>
    /// Players are refused, since it's the manager who can change the slots.
    /// </summary>
    [Test]
    public async Task TheManagerCanDraftACounterPickThatFitsNoSlot()
    {
        var (league, managerUserID) = await NewLeagueAsync(Scenario([LeagueSlotLists.NewSlot()], [LeagueSlotLists.NewSlot(SlotTestHelpers.NewGame)], 1), startDraft: true);
        await league.DraftUntilCounterPickPhaseAsync();
        foreach (var game in (await league.GetLeagueYearAsync()).Publishers.SelectMany(publisher => publisher.Games).Select(game => game.MasterGame!))
        {
            if (!game.Tags.SequenceEqual([SlotTestHelpers.Remake]))
            {
                await SlotTestHelpers.SetTagsAsync(league, game, SlotTestHelpers.Remake);
            }
        }

        var next = await NextUpAsync(league);
        var page = await NewSignedInPageAsync(managerUserID, LeaguePath(league));
        await Ui.ClickSidebarActionAsync(page, "Draft Game for Next Player");
        var dialog = Ui.Dialog(page, "Select Counter Pick");
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Select" }).First.ClickAsync();
        var submit = dialog.GetByRole(AriaRole.Button, new() { Name = "Select Game as Counter Pick" });
        await submit.ClickAsync();

        var draftAnyway = dialog.GetByRole(AriaRole.Checkbox, new() { Name = "Do you want to draft this game anyway?" });
        await Expect(draftAnyway).Not.ToBeCheckedAsync();
        await Expect(submit).ToBeDisabledAsync();
        await draftAnyway.CheckAsync();
        await submit.ClickAsync();

        await Expect(dialog).ToBeHiddenAsync();
        await Expect(page.GetByText($"selected as a counter pick by {next.PublisherName}")).ToBeVisibleAsync();
        Assert.That((await PublisherAsync(league, next)).Games.Count(game => game.CounterPick), Is.EqualTo(1));
    }

    [Test]
    public async Task AManagerScoresACustomScoringSlot()
    {
        var (league, managerUserID) = await NewLeagueAsync(Scenario([LeagueSlotLists.NewCustomScoringSlot()], [], 1), startDraft: true);
        await league.DraftToCompletionAsync();
        var player = league.Publishers[1];
        var game = (await PublisherAsync(league, player)).Games.Single();
        var page = await NewSignedInPageAsync(managerUserID, LeaguePath(league));

        await Ui.ClickSidebarActionAsync(page, "Score a Game Manually");
        var score = Ui.Dialog(page, "Manually Score Publisher Game");
        await Expect(score.GetByText("Your league uses slots with Custom Scoring Logic.")).ToBeVisibleAsync();
        await score.GetByRole(AriaRole.Combobox).First.SelectOptionAsync(new SelectOptionValue { Label = player.PublisherName });
        await score.GetByRole(AriaRole.Combobox).Nth(1).SelectOptionAsync(new SelectOptionValue { Label = game.GameName });
        await score.Locator("#manualBonus").FillAsync("12");
        await score.GetByRole(AriaRole.Button, new() { Name = "Set Manual Score" }).ClickAsync();
        await Expect(page.GetByText($"{game.GameName} was given 12 bonus points.")).ToBeVisibleAsync();

        await page.GotoAsync($"/publisher/{player.PublisherID}");
        var row = page.GetByRole(AriaRole.Row).Filter(new() { HasText = game.GameName });
        await Expect(row).ToContainTextAsync("N/A");
        await Expect(row.GetByRole(AriaRole.Cell, new() { Name = "12", Exact = true })).ToBeVisibleAsync();
        Assert.That((await PublisherAsync(league, player)).TotalFantasyPoints, Is.EqualTo(12m));
    }

    [Test]
    public async Task TheCoverViewShowsTheLeaguesOwnPoints()
    {
        var (league, _) = await NewLeagueAsync(Scenario([LeagueSlotLists.NewCustomScoringSlot(), LeagueSlotLists.NewSlot()], [], 2), startDraft: true);
        await league.DraftToCompletionAsync();
        var player = league.Publishers[1];
        var playerUserID = await UserIDOfAsync(player);
        using (var admin = new ApiSession(Factory))
        {
            await LocalAdmin.LoginAsync(admin);
            await admin.Admin.GrantRoleAsync(new UserRoleRequest { UserID = playerUserID, RoleName = "PlusUser" });
        }

        var page = await NewSignedInPageAsync(playerUserID, $"/publisher/{player.PublisherID}");
        var coverArtMode = page.GetByRole(AriaRole.Switch, new() { Name = "Cover Art Mode" });
        await coverArtMode.ClickAsync();
        await Expect(coverArtMode).ToBeCheckedAsync();
        await Expect(page.GetByText("Score: N/A")).ToBeVisibleAsync();

        var customSlot = (await PublisherAsync(league, player)).GameSlots.Single(slot => slot.LeagueSlot.UsesCustomScores);
        await league.Manager.LeagueManager.ManuallyScorePublisherGameAsync(new ManualPublisherGameScoreRequest
        {
            PublisherID = player.PublisherID,
            PublisherGameID = customSlot.PublisherGame!.PublisherGameID,
            ManualBonusFantasyPoints = 12,
        });
        await page.ReloadAsync();
        await coverArtMode.ClickAsync();
        await Expect(page.GetByText("Points: 12")).ToBeVisibleAsync();
    }
}
