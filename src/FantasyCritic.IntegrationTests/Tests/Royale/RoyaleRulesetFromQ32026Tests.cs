using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.IntegrationTests.ProductionStats;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Royale;

/// <summary>
/// Integration tests for the Royale ruleset that began with Q3 2026, run against the active quarter:
///   - Game prices have no 1.5× multiplier and a $3 minimum (up from $2)
///   - Selling a game refunds half of the purchase price (instead of half market value)
///   - A 10-minute regret window allows a full refund immediately after buying
///   - The buy/sell/advertising lockout window is 7 days (up from 5)
///   - Games added since the last bid cycle cannot be purchased until bids process
/// These need revisiting only when a later quarter changes the rules.
///
/// The clock is pinned via the test-only Admin API to the Monday after the active quarter's first bid
/// processing, so the tests don't depend on how much of the quarter is left when they run.
/// Individual tests advance the clock with SetTimeAsync when time-sensitive
/// behaviour (e.g. regret-window expiry) needs to be verified. SetInitialTime
/// re-pins the scenario start between tests; SetTime moves forward only within a test.
/// </summary>
[TestFixture]
public class RoyaleRulesetFromQ32026Tests : IntegrationTestBase
{
    private const string BiddingCycleStatus = "Game will become eligible after bids process this week.";

    private ApiSession _adminSession = null!;
    private RoyaleYearQuarterViewModel _activeQuarter = null!;
    private DateTimeOffset _testBase;

    [OneTimeSetUp]
    public async Task PinTheClockToTheActiveQuarter()
    {
        _adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(_adminSession);
        _activeQuarter = await _adminSession.Royale.ActiveRoyaleQuarterAsync();
        _testBase = GetMondayAfterFirstBidProcessing(_activeQuarter.Year, _activeQuarter.Quarter);
        await ResetClockAsync();
    }

    [OneTimeTearDown]
    public async Task ResetTheClock()
    {
        if (_adminSession is not null)
        {
            await _adminSession.Admin.ResetTimeAsync();
            _adminSession.Dispose();
        }
    }

    // ── Clock helpers ─────────────────────────────────────────────────────────

    /// <summary>
    /// Bids process on Saturdays at 20:00 ET, so noon UTC on the Monday after the quarter's first Saturday is safely past them.
    /// </summary>
    private static DateTimeOffset GetMondayAfterFirstBidProcessing(int year, int quarter)
    {
        var firstDayOfQuarter = new DateTimeOffset(year, (quarter - 1) * 3 + 1, 1, 12, 0, 0, TimeSpan.Zero);
        var daysUntilSaturday = DayOfWeek.Saturday - firstDayOfQuarter.DayOfWeek;
        return firstDayOfQuarter.AddDays(daysUntilSaturday + 2);
    }

    private Task ResetClockAsync() =>
        _adminSession.Admin.SetInitialTimeAsync(new SetTimeRequest { NewTime = _testBase });

    /// <summary>
    /// Moves the clock forward past the 10-minute regret window, relative to when
    /// the game was purchased. Uses SetTime (forward-only) per AdjustableClock design.
    /// </summary>
    private Task AdvancePastRegretWindowAsync(DateTimeOffset purchaseTimestamp) =>
        _adminSession.Admin.SetTimeAsync(new SetTimeRequest
        {
            NewTime = purchaseTimestamp.AddMinutes(11),
        });

    // ── Test-publisher factory ────────────────────────────────────────────────

    /// <summary>
    /// Creates a new user and a publisher in the active quarter.
    /// The caller is responsible for disposing the returned <see cref="ApiSession"/>.
    /// </summary>
    private async Task<(ApiSession Session, Guid PublisherID)> CreatePublisherAsync()
    {
        var (email, password, displayName) = NewUser();
        var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = _activeQuarter.Year,
                Quarter = _activeQuarter.Quarter,
                PublisherName = $"Pub-{Guid.NewGuid():N}"[..20],
            });
        return (session, publisherID);
    }

    // ── Game-finder helper ────────────────────────────────────────────────────

    /// <summary>
    /// Only games expected to release in the quarter, because the others refund 75% instead of half.
    /// </summary>
    private async Task<PossibleRoyaleMasterGameViewModel> FindPurchasableGameAsync(ApiSession session, Guid publisherID)
    {
        var games = await session.Royale.PossibleMasterGamesAsync(
            gameName: null, publisherID: publisherID,
            releaseFilter: RoyalePossibleMasterGamesReleaseFilter.ExpectedToReleaseInQuarter);

        var available = games.Where(g => g.IsAvailable).ToList();
        Assert.That(available, Is.Not.Empty,
            "No purchasable game is expected to release in the active quarter. Run LocalDatabaseTool to sync.");

        var game = await ProductionGameStatsCache.FindHighestHypeAvailableAsync(
            available,
            g => g.MasterGame.MasterGameID,
            _activeQuarter.Year);
        return game!;
    }

    // ── Tests ─────────────────────────────────────────────────────────────────

    [Test]
    public async Task PossibleGames_AllAvailableGamesCostAtLeastThreeDollars()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var games = await session.Royale.PossibleMasterGamesAsync(
            gameName: null, publisherID: publisherID,
            releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All);

        var available = (games ?? []).Where(g => g.IsAvailable == true).ToList();
        Assert.That(available, Is.Not.Empty,
            "No purchasable games found for the active quarter. Run LocalDatabaseTool to sync.");
        Assert.That(
            available.All(g => g.Cost >= 3m),
            Is.True,
            "Every available game must cost at least $3 (minimum price raised from $2, 1.5× multiplier removed).");
    }

    [Test]
    public async Task PurchaseGame_WithMismatchedExpectedCost_IsRejected()
    {
        // Mirrors the sell-side regret-window bug: a player opens the purchase dialog
        // (which shows a cost snapshot from the possible-games search), and in theory the
        // game's cost can move before they confirm, since it's derived from a hype factor
        // that's recalculated periodically rather than a fixed price. The confirm request
        // must be rejected if the expected cost it carries no longer matches the real one,
        // rather than silently charging a different amount than what was shown.
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var publisherBeforePurchase = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var budgetBeforePurchase = publisherBeforePurchase!.Budget;

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost + 0.01m,
            });

        Assert.That(purchaseResult, Is.Not.Null);
        Assert.That(purchaseResult!.Success, Is.False,
            "A purchase whose expected cost no longer matches the server-computed cost must be rejected.");

        var publisherAfterAttempt = await session.Royale.GetRoyalePublisherAsync(publisherID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                publisherAfterAttempt!.PublisherGames!.Any(g => g.Details?.MasterGame?.MasterGameID == game.MasterGame.MasterGameID),
                Is.False,
                "The game must not be added to the roster after a rejected purchase.");
            Assert.That(publisherAfterAttempt.Budget, Is.EqualTo(budgetBeforePurchase),
                "The budget must be unchanged after a rejected purchase.");
        }
    }

    [Test]
    public async Task SellGame_ImmediatelyAfterPurchase_RefundsFullAmountSpent()
    {
        // Within the 10-minute regret window a full refund of AmountSpent is expected.
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        // Fetch immediately — the clock has not moved; we are still within the 10-minute window.
        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchased = publisher!.PublisherGames!
            .Single(g => g.Details?.MasterGame?.MasterGameID == game.MasterGame.MasterGameID);

        using (Assert.EnterMultipleScope())
        {
            // Ineligible games also give a full refund, so rule that out to isolate the regret window.
            Assert.That(purchased.CurrentlyIneligible, Is.False,
                "Game should not be ineligible — we want to verify the regret-window path, not the ineligibility path.");

            Assert.That(purchased.Details?.RefundAmount, Is.EqualTo(purchased.Details?.AmountSpent),
                "Selling within the 10-minute regret window must refund the full purchase price.");
        }
    }

    [Test]
    public async Task SellGame_AfterRegretWindowExpires_RefundsHalfOfAmountSpent()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        var publisherAfterBuy = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchasedAfterBuy = publisherAfterBuy!.PublisherGames!
            .Single(g => g.Details?.MasterGame?.MasterGameID == game.MasterGame.MasterGameID);

        await AdvancePastRegretWindowAsync(purchasedAfterBuy.Timestamp);

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchased = publisher!.PublisherGames!
            .Single(g => g.Details?.MasterGame?.MasterGameID == game.MasterGame.MasterGameID);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(purchased.CurrentlyIneligible, Is.False,
                    "Game should not be ineligible — we want to verify the normal refund path.");

            Assert.That(purchased.Details?.RefundAmount, Is.EqualTo(purchased.Details?.AmountSpent * 0.5m),
                "After the regret window expires, the refund must be exactly half the original purchase price.");
        }
    }

    [Test]
    public async Task SellGame_WithStaleRegretWindowRefund_IsRejected()
    {
        // Reproduces the modal edge case: a player opens the sell dialog while still
        // inside the 10-minute regret window (so the dialog shows a full refund), waits
        // past the window, then confirms. The confirm request still carries the stale
        // full-refund amount the dialog showed, and the server must reject it rather
        // than silently paying out the (now smaller) real refund under a "full refund"
        // label the player agreed to.
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        // Player opens the sell dialog here — still within the regret window, full refund shown.
        var publisherAfterBuy = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchasedAfterBuy = publisherAfterBuy!.PublisherGames!
            .Single(g => g.Details?.MasterGame?.MasterGameID == game.MasterGame.MasterGameID);
        var staleExpectedRefund = purchasedAfterBuy.Details!.RefundAmount;
        var staleExpectedAdvertising = purchasedAfterBuy.AdvertisingMoney;

        Assert.That(staleExpectedRefund, Is.EqualTo(purchasedAfterBuy.Details?.AmountSpent),
            "Precondition: the dialog must have captured a full-refund amount from the regret window.");

        var budgetBeforeSell = publisherAfterBuy.Budget;

        // Player waits past the regret window, then confirms the dialog with the stale amount.
        await AdvancePastRegretWindowAsync(purchasedAfterBuy.Timestamp);

        var ex = Assert.ThrowsAsync<ApiException>(() =>
            session.Royale.SellGameAsync(
                new SellRoyaleGameRequest
                {
                    PublisherID = publisherID,
                    MasterGameID = game.MasterGame.MasterGameID,
                    ExpectedRefundAmount = staleExpectedRefund,
                    ExpectedAdvertisingMoney = staleExpectedAdvertising,
                }));
        Assert.That(ex!.StatusCode, Is.EqualTo(400),
            "A sell request whose expected refund no longer matches the server-computed refund must be rejected.");

        var publisherAfterAttempt = await session.Royale.GetRoyalePublisherAsync(publisherID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                publisherAfterAttempt!.PublisherGames!.Any(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID),
                Is.True,
                "The game must remain on the roster after a rejected sell.");
            Assert.That(publisherAfterAttempt.Budget, Is.EqualTo(budgetBeforeSell),
                "The budget must be unchanged after a rejected sell.");
        }
    }

    [Test]
    public async Task SellGame_AfterRegretWindow_BudgetIncreasesBy_HalfAmountSpentPlusAdvertising()
    {
        // End-to-end sell test: budget delta matches the refund formula.
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        var publisherAfterBuy = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchased = publisherAfterBuy.PublisherGames
            .Single(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID);

        var amountSpent = purchased.Details!.AmountSpent;
        var advertisingMoney = purchased.AdvertisingMoney;
        var budgetAfterBuy = publisherAfterBuy.Budget;

        // Advance past regret window, then sell.
        await AdvancePastRegretWindowAsync(purchased.Timestamp);

        var publisherBeforeSell = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var gameBeforeSell = publisherBeforeSell.PublisherGames
            .Single(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID);

        await session.Royale.SellGameAsync(
            new SellRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedRefundAmount = gameBeforeSell.Details!.RefundAmount,
                ExpectedAdvertisingMoney = gameBeforeSell.AdvertisingMoney,
            });

        var publisherAfterSell = await session.Royale.GetRoyalePublisherAsync(publisherID);

        var expectedRefund = amountSpent * 0.5m + advertisingMoney;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                    publisherAfterSell!.Budget,
                    Is.EqualTo(budgetAfterBuy + expectedRefund).Within(0.001m),
                    "Budget after sell must equal (budget before sell) + (half amount spent) + (advertising money).");

            Assert.That(
                publisherAfterSell.PublisherGames!.All(g => g.Details?.MasterGame.MasterGameID != game.MasterGame.MasterGameID),
                Is.True,
                "Sold game must no longer appear on the publisher's roster.");
        }
    }

    [Test]
    public async Task SellGame_InRegretWindow_BudgetIncreasesBy_FullAmountSpentPlusAdvertising()
    {
        // Regret-window sell returns the full price paid, not half market value.
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var publisherBeforeBuy = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var budgetBeforeBuy = publisherBeforeBuy!.Budget;

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        var publisherAfterBuy = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchased = publisherAfterBuy!.PublisherGames!
            .Single(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID);
        var amountSpent = purchased.Details!.AmountSpent;
        var budgetAfterBuy = publisherAfterBuy.Budget;

        Assert.That(budgetAfterBuy, Is.EqualTo(budgetBeforeBuy - amountSpent).Within(0.001m),
            "Budget after purchase must be reduced by the game's cost.");

        // Sell immediately — still within the regret window.
        await session.Royale.SellGameAsync(
            new SellRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedRefundAmount = purchased.Details!.RefundAmount,
                ExpectedAdvertisingMoney = purchased.AdvertisingMoney,
            });

        var publisherAfterSell = await session.Royale.GetRoyalePublisherAsync(publisherID);

        Assert.That(
            publisherAfterSell!.Budget,
            Is.EqualTo(budgetBeforeBuy).Within(0.001m),
            "Selling within the regret window must restore the budget to its pre-purchase value.");
    }

    [Test]
    public async Task PurchaseGame_In7DayLockoutWindow_ReturnsFailure()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var allGames = await session.Royale.PossibleMasterGamesAsync(
            gameName: null, publisherID: publisherID,
            releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All);

        const string lockoutStatus = "Game will release within 7 days.";
        var lockoutGame = (allGames ?? [])
            .FirstOrDefault(g => g.IsAvailable != true && g.Status == lockoutStatus);

        if (lockoutGame is null)
        {
            Assert.Inconclusive(
                $"No game has Status == \"{lockoutStatus}\". " +
                $"This test only runs when a game is releasing within 7 days of {_testBase:MMMM d, yyyy}. Skipping.");
            return;
        }

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = lockoutGame.MasterGame.MasterGameID,
                ExpectedCost = lockoutGame.Cost,
            });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(purchaseResult!.Success, Is.False,
                    "Purchasing a game inside the 7-day lockout window must return Success=false.");
            Assert.That(
                purchaseResult.Errors!.Any(e => e.Contains("7")),
                Is.True,
                "The failure message must reference the 7-day lockout window.");
        }
    }

    [Test]
    public async Task InRegretWindow_IsTrueImmediatelyAfterPurchase()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchased = publisher.PublisherGames
            .Single(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID);

        Assert.That(purchased.InRegretWindow, Is.True,
            "InRegretWindow must be true immediately after purchase.");
    }

    [Test]
    public async Task InRegretWindow_IsFalseAfterRegretWindowExpires()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        var publisherAfterBuy = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchasedAfterBuy = publisherAfterBuy.PublisherGames
            .Single(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID);

        await AdvancePastRegretWindowAsync(purchasedAfterBuy.Timestamp);

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchased = publisher.PublisherGames
            .Single(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID);

        Assert.That(purchased.InRegretWindow, Is.False,
            "InRegretWindow must be false once the 10-minute window has expired.");
    }

    [Test]
    public async Task PossibleGames_BiddingCycleBlockedGamesAreNotAvailable()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var allGames = await session.Royale.PossibleMasterGamesAsync(
            gameName: null, publisherID: publisherID,
            releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All);

        var biddingCycleBlocked = (allGames ?? [])
            .Where(g => g.Status == BiddingCycleStatus)
            .ToList();

        if (biddingCycleBlocked.Count == 0)
        {
            Assert.Inconclusive(
                $"No game has Status == \"{BiddingCycleStatus}\". " +
                "This test only runs when a game was added after the most recent bid cycle. Skipping.");
            return;
        }

        Assert.That(
            biddingCycleBlocked.All(g => g.IsAvailable != true),
            Is.True,
            "Games blocked by the bidding-cycle rule must not be marked available.");
    }

    [Test]
    public async Task PurchaseGame_BiddingCycleBlocked_ReturnsFailure()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var allGames = await session.Royale.PossibleMasterGamesAsync(
            gameName: null, publisherID: publisherID,
            releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All);

        var biddingCycleBlocked = (allGames ?? [])
            .FirstOrDefault(g => g.IsAvailable != true && g.Status == BiddingCycleStatus);

        if (biddingCycleBlocked is null)
        {
            Assert.Inconclusive(
                $"No game has Status == \"{BiddingCycleStatus}\". " +
                "This test only runs when a game was added after the most recent bid cycle. Skipping.");
            return;
        }

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = biddingCycleBlocked.MasterGame.MasterGameID,
                ExpectedCost = biddingCycleBlocked.Cost,
            });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(purchaseResult!.Success, Is.False,
                    "Purchasing a game blocked by the bidding-cycle rule must return Success=false.");
            Assert.That(
                purchaseResult.Errors!.Any(e => e.Contains("bids process", StringComparison.OrdinalIgnoreCase)),
                Is.True,
                "The failure message must reference the bidding-cycle restriction.");
        }
    }

    [Test]
    public async Task SetAdvertisingMoney_AfterPurchase_UpdatesAdvertisingBudget()
    {
        await ResetClockAsync();

        var (session, publisherID) = await CreatePublisherAsync();
        using var _ = session;

        var game = await FindPurchasableGameAsync(session, publisherID);

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult.Errors ?? [])}");

        await session.Royale.SetAdvertisingMoneyAsync(
            new SetAdvertisingMoneyRequest
            {
                PublisherID = publisherID,
                MasterGameID = game.MasterGame.MasterGameID,
                AdvertisingMoney = 4.0m,
            });

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        var purchased = publisher.PublisherGames
            .Single(g => g.Details?.MasterGame.MasterGameID == game.MasterGame.MasterGameID);

        Assert.That(purchased.AdvertisingMoney, Is.EqualTo(4.0m),
            "Advertising budget must reflect the assigned amount.");
    }
}
