using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Utilities;
using FantasyCritic.UiTests.Tests.Draft;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using NodaTime;
using NUnit.Framework;
using static Microsoft.Playwright.Assertions;

namespace FantasyCritic.UiTests.Tests.PostDraft;

/// <summary>
/// Leagues whose draft is over, with open roster and counter pick slots, bids, drops and trades all on.
/// </summary>
public abstract class PostDraftTestBase : DraftTestBase
{
    /// <summary>
    /// The time the app and the browser start from: noon Eastern on Monday, January 6, 2025, as in the integration
    /// tests. A Monday, because from Thursday evening until bids process on Saturday the public bidding window allows
    /// bids only on games already bid on. Early in the year, because after the counter pick deadline (December 1st in
    /// test leagues) a counter pick needs a confirmed release date. Both clocks run on from here.
    /// </summary>
    protected static readonly Instant PinnedStart = new LocalDateTime(2025, 1, 6, 12, 0).InZoneStrictly(TimeExtensions.EasternTimeZone).ToInstant();

    [OneTimeSetUp]
    public void PinTheAppClock()
    {
        ((AdjustableClock)Factory.Services.GetRequiredService<NodaTime.IClock>()).SetInitialTime(PinnedStart);
    }

    /// <summary>
    /// The bid countdowns run on the browser's clock, and one that has already ended shows bids as processing.
    /// </summary>
    protected override Task PrepareContextAsync(IBrowserContext context) =>
        context.Clock.InstallAsync(new ClockInstallOptions { TimeDate = PinnedStart.ToDateTimeUtc() });

    protected static LeagueScenario PostDraftScenario(int players) => new()
    {
        Name = $"UiPostDraft{players}",
        PlayerCount = players,
        StandardGames = 4,
        GamesToDraft = 2,
        CounterPicks = 2,
        CounterPicksToDraft = 1,
        EnableBids = true,
        WillReleaseDroppableGames = 2,
        WillNotReleaseDroppableGames = 2,
        DropOnlyDraftGames = true,
        CounterPicksBlockDrops = false,
        TradingSystem = "Standard",
    };

    protected async Task<(LeagueFixture League, Guid ManagerUserID)> NewDraftedLeagueAsync(int players = 2)
    {
        var (league, managerUserID) = await NewLeagueAsync(PostDraftScenario(players), startDraft: true);
        await league.DraftToCompletionAsync();
        return (league, managerUserID);
    }

    protected static string LeaguePath(LeagueFixture league) => $"/league/{league.LeagueID}/{league.Year}";

    /// <summary>
    /// Unreleased games nobody in the league has, which the publisher can bid on or watch.
    /// </summary>
    protected static async Task<IReadOnlyList<MasterGameYearViewModel>> AvailableGamesAsync(LeagueFixture league, TestPublisher publisher, int count)
    {
        var available = await publisher.Session.League.TopAvailableGamesAsync(league.Year, league.LeagueID, publisher.PublisherID, null);
        return available.Where(game => game.IsAvailable && !game.Taken && !game.IsReleased).Select(game => game.MasterGame).Take(count).ToList();
    }

    protected static async Task<PublisherViewModel> PublisherAsync(LeagueFixture league, TestPublisher publisher) =>
        (await league.GetLeagueYearAsync()).Publishers.Single(p => p.PublisherID == publisher.PublisherID);

    /// <summary>
    /// Searches a modal's game search for the name and selects that game's row.
    /// </summary>
    protected static async Task SearchAndPickAsync(ILocator dialog, string gameName)
    {
        await dialog.GetByLabel("Game Name", new() { Exact = true }).FillAsync(gameName);
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Search Game" }).ClickAsync();
        await dialog.GetByRole(AriaRole.Row).Filter(new() { Has = dialog.Page.GetByRole(AriaRole.Cell, new() { Name = gameName, Exact = true }) })
            .First.GetByRole(AriaRole.Button, new() { Name = "Select" }).ClickAsync();
    }

    /// <summary>
    /// The nameless confirm dialog nested in a modal, found by its question. If the library renders it inside the outer
    /// dialog rather than at the end of the body, both match, and the inner one comes last.
    /// </summary>
    protected static ILocator ConfirmDialog(IPage page, string question) => page.GetByRole(AriaRole.Dialog).Filter(new() { HasText = question }).Last;

    protected static async Task ConfirmAsync(IPage page, string question)
    {
        var dialog = ConfirmDialog(page, question);
        await Expect(dialog).ToBeVisibleAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "OK" }).ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
    }
}
