using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.IntegrationTests.ProductionStats;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.Royale;

[TestFixture]
public class RoyaleTests : IntegrationTestBase
{
    [Test]
    public async Task CreateRoyalePublisher_InActiveQuarter_Succeeds()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(activeQuarter.OpenForPlay, Is.True, "Active quarter must be open for play.");
            Assert.That(activeQuarter.Finished, Is.False, "Active quarter must not be finished.");
        }

        var publisherName = $"Pub-{Guid.NewGuid():N}"[..20];
        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter.Year,
                Quarter = activeQuarter.Quarter,
                PublisherName = publisherName,
            });

        Assert.That(publisherID, Is.Not.EqualTo(Guid.Empty));

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(publisher.PublisherName, Is.EqualTo(publisherName));
            Assert.That(publisher.YearQuarter.Year, Is.EqualTo(activeQuarter.Year));
            Assert.That(publisher.YearQuarter.Quarter, Is.EqualTo(activeQuarter.Quarter));
        }
    }

    [Test]
    public async Task PurchaseGame_WhenGameIsAvailable_Succeeds()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var publisherName = $"Pub-{Guid.NewGuid():N}"[..20];
        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter!.Year,
                Quarter = activeQuarter!.Quarter,
                PublisherName = publisherName,
            });

        var gameToBuy = await FindPurchasableGameViaApiAsync(session, publisherID, activeQuarter!.Year);
        Assert.That(
            gameToBuy,
            Is.Not.Null,
            "PossibleMasterGames did not return any purchasable game for the active quarter "
            + "(tried each release filter, same as the purchase-game UI).");

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = gameToBuy!.MasterGame!.MasterGameID,
                ExpectedCost = gameToBuy.Cost,
            });
        Assert.That(purchaseResult, Is.Not.Null);
        Assert.That(purchaseResult!.Success, Is.True, string.Join("; ", purchaseResult!.Errors ?? []));

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);
        var purchasedMasterGameID = gameToBuy.MasterGame!.MasterGameID;
        Assert.That(
            publisher!.PublisherGames!.Any(g => g.Details?.MasterGame.MasterGameID == purchasedMasterGameID),
            Is.True,
            "Purchased game should appear on the publisher roster.");
    }

    [Test]
    public async Task ChangePublisherProfile_NameIconAndSlogan_Succeeds()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var initialName = $"Pub-{Guid.NewGuid():N}"[..20];
        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter.Year,
                Quarter = activeQuarter.Quarter,
                PublisherName = initialName,
            });

        var newName = $"Pub-{Guid.NewGuid():N}"[..20];

        await session.Royale.ChangePublisherNameAsync(new ChangeRoyalePublisherNameRequest
        {
            PublisherID = publisherID,
            PublisherName = newName,
        });

        await session.Royale.ChangePublisherIconAsync(new ChangeRoyalePublisherIconRequest
        {
            PublisherID = publisherID,
            PublisherIcon = "🎮",
        });

        await session.Royale.ChangePublisherSloganAsync(new ChangeRoyalePublisherSloganRequest
        {
            PublisherID = publisherID,
            PublisherSlogan = "Test Slogan",
        });

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(publisher.PublisherName, Is.EqualTo(newName));
            Assert.That(publisher.PublisherIcon, Is.EqualTo("🎮"));
            Assert.That(publisher.PublisherSlogan, Is.EqualTo("Test Slogan"));
        }
    }

    [Test]
    public async Task RoyaleLifecycle_MultiPurchaseAdvertiseSellRebuy_Succeeds()
    {
        // ── Setup ──────────────────────────────────────────────────────────────
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var publisherName = $"Pub-{Guid.NewGuid():N}"[..20];
        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter!.Year,
                Quarter = activeQuarter!.Quarter,
                PublisherName = publisherName,
            });

        // ── Step A: Build up to a 10-game roster ───────────────────────────────
        // Keep $9 in reserve ($1 + $3 + $5 advertising allocated below).
        const decimal adReserve = 9m;
        const decimal budgetCap = 100m - adReserve;

        var gameSet = await FindAffordableSetViaApiAsync(
            session, publisherID, activeQuarter!.Year, maxCount: 10, budgetCap);

        Assert.That(gameSet.Count, Is.GreaterThan(0),
            "Expected at least one purchasable game for the active quarter. "
            + "Verify the local DB is synced from production (run LocalDatabaseTool).");

        var purchasedIDs = new List<Guid>();
        foreach (var game in gameSet)
        {
            var result = await session.Royale.PurchaseGameAsync(
                new PurchaseRoyaleGameRequest
                {
                    PublisherID = publisherID,
                    MasterGameID = game.MasterGame!.MasterGameID,
                    ExpectedCost = game.Cost,
                });
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Success, Is.True,
                $"PurchaseGame failed for {game.MasterGame!.MasterGameID}: {string.Join("; ", result!.Errors ?? [])}");
            purchasedIDs.Add(game.MasterGame!.MasterGameID);
        }

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(publisher!.PublisherGames!.Count, Is.EqualTo(gameSet.Count),
                    "Roster count should match the number of successful purchases.");
            Assert.That(publisher!.Budget, Is.GreaterThanOrEqualTo(adReserve),
                "Budget should have at least $9 remaining for advertising.");

            // ── Step B: Advertising budgets ────────────────────────────────────────
            Assert.That(purchasedIDs.Count, Is.GreaterThanOrEqualTo(3),
                "Need at least 3 games to set advertising money on games 0, 1, 2.");
        }

        var game0ID = purchasedIDs[0];
        var game1ID = purchasedIDs[1];
        var game2ID = purchasedIDs[2];

        await session.Royale.SetAdvertisingMoneyAsync(
            new SetAdvertisingMoneyRequest { PublisherID = publisherID, MasterGameID = game0ID, AdvertisingMoney = 1.0m });

        await session.Royale.SetAdvertisingMoneyAsync(
            new SetAdvertisingMoneyRequest { PublisherID = publisherID, MasterGameID = game1ID, AdvertisingMoney = 3.0m });

        await session.Royale.SetAdvertisingMoneyAsync(
            new SetAdvertisingMoneyRequest { PublisherID = publisherID, MasterGameID = game2ID, AdvertisingMoney = 5.0m });

        // Owner reloads — hidden games still have MasterGame populated for the owner.
        publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                    publisher!.PublisherGames!.Single(g => g.Details?.MasterGame.MasterGameID == game0ID).AdvertisingMoney,
                    Is.EqualTo(1.0), "game0 should have $1 advertising money.");
            Assert.That(
                publisher!.PublisherGames!.Single(g => g.Details?.MasterGame.MasterGameID == game1ID).AdvertisingMoney,
                Is.EqualTo(3.0), "game1 should have $3 advertising money.");
            Assert.That(
                publisher!.PublisherGames!.Single(g => g.Details?.MasterGame.MasterGameID == game2ID).AdvertisingMoney,
                Is.EqualTo(5.0), "game2 should have $5 advertising money.");
        }

        // ── Step C: Sell game0 and buy a replacement ───────────────────────────
        var budgetBeforeSell = publisher.Budget;
        var game0BeforeSell = publisher.PublisherGames.Single(g => g.Details?.MasterGame.MasterGameID == game0ID);

        await session.Royale.SellGameAsync(
            new SellRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game0ID,
                ExpectedRefundAmount = game0BeforeSell.Details!.RefundAmount,
                ExpectedAdvertisingMoney = game0BeforeSell.AdvertisingMoney,
            });

        publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                    publisher.PublisherGames!.All(g => g.Details?.MasterGame.MasterGameID != game0ID),
                    Is.True,
                    "Sold game (game0) should not appear on the roster after selling.");
            Assert.That(publisher.Budget, Is.GreaterThan(budgetBeforeSell),
                "Budget should increase after selling (refund applied).");
        }

        var replacement = await FindPurchasableGameViaApiAsync(session, publisherID, activeQuarter!.Year);
        Assert.That(replacement, Is.Not.Null,
            "A purchasable replacement game should exist after selling game0.");

        var replaceResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = replacement!.MasterGame!.MasterGameID,
                ExpectedCost = replacement.Cost,
            });
        Assert.That(replaceResult, Is.Not.Null);
        Assert.That(replaceResult!.Success, Is.True,
            $"Replacement purchase failed: {string.Join("; ", replaceResult!.Errors ?? [])}");

        publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);
        Assert.That(
            publisher.PublisherGames.Any(g => g.Details?.MasterGame.MasterGameID == replacement.MasterGame.MasterGameID),
            Is.True,
            "Replacement game should appear on the roster.");

        // ── Step D: Public visibility check ────────────────────────────────────
        // A different authenticated user viewing this publisher sees hidden-game entries
        // with GameHidden=true but MasterGame=null (game identity concealed).
        // The owner, by contrast, sees MasterGame populated even for hidden games.
        var (email2, password2, displayName2) = NewUser();
        using var publicSession = new ApiSession(Factory);
        await publicSession.RegisterAsync(email2, password2, displayName2);

        var publicView = await publicSession.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publicView, Is.Not.Null);

        Assert.That(publicView!.PublisherGames!.Count, Is.GreaterThan(0),
            "Public viewer should be able to see how many games the publisher has.");

        var hiddenFromPublic = publicView.PublisherGames.Where(g => g.GameHidden).ToList();
        Assert.That(hiddenFromPublic.Count, Is.GreaterThan(0),
            "At least one game should be hidden from a public viewer. "
            + "All purchased games are unreleased and unscored, so all should be hidden.");

        foreach (var hidden in hiddenFromPublic)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(hidden.Details?.MasterGame, Is.Null,
                            "Public viewers must not see the MasterGame identity of hidden games.");
                Assert.That(hidden.Details?.AmountSpent, Is.Null,
                    "Public viewers must not see the AmountSpent of hidden games.");
            }
        }

        // Owner still sees MasterGame for their own hidden games.
        var ownerView = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(ownerView, Is.Not.Null);

        foreach (var ownerHidden in ownerView.PublisherGames.Where(g => g.GameHidden))
        {
            Assert.That(ownerHidden.Details?.MasterGame, Is.Not.Null,
                "Owner must see MasterGame even for games flagged as hidden.");
        }
    }

    [Test]
    public async Task SetAdvertisingMoney_OverTheCap_ReturnsBadRequest()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var publisherName = $"Pub-{Guid.NewGuid():N}"[..20];
        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter!.Year,
                Quarter = activeQuarter!.Quarter,
                PublisherName = publisherName,
            });

        var game = await FindPurchasableGameViaApiAsync(session, publisherID, activeQuarter!.Year);
        Assert.That(game, Is.Not.Null,
            "Need a purchasable game to set advertising money on. "
            + "Verify the local DB is synced from production.");

        var purchaseResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = game!.MasterGame!.MasterGameID,
                ExpectedCost = game.Cost,
            });
        Assert.That(purchaseResult, Is.Not.Null);
        Assert.That(purchaseResult!.Success, Is.True,
            $"Setup purchase failed: {string.Join("; ", purchaseResult!.Errors ?? [])}");

        // The cap was $10 per game until 2027 lowered it to $5.
        var cap = activeQuarter!.Year >= 2027 ? 5m : 10m;

        var ex = Assert.ThrowsAsync<ApiException>(() =>
            session.Royale.SetAdvertisingMoneyAsync(
                new SetAdvertisingMoneyRequest
                {
                    PublisherID = publisherID,
                    MasterGameID = game!.MasterGame!.MasterGameID,
                    AdvertisingMoney = cap + 0.01m,
                }));
        Assert.That(ex!.StatusCode, Is.EqualTo(400),
            $"Setting advertising money above ${cap} must return HTTP 400 Bad Request.");
    }

    [Test]
    public async Task PurchaseGame_WhenBudgetInsufficient_ReturnsFailure()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var publisherName = $"Pub-{Guid.NewGuid():N}"[..20];
        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter.Year,
                Quarter = activeQuarter.Quarter,
                PublisherName = publisherName,
            });

        // Buy the most expensive available game repeatedly to deplete budget quickly.
        var boughtIDs = new List<Guid>();
        while (true)
        {
            var all = await session.Royale.PossibleMasterGamesAsync(
                gameName: null,
                publisherID: publisherID,
                releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All);

            var next = (all ?? []).Where(g => g.IsAvailable == true).MaxBy(g => g.Cost);
            if (next is null)
            {
                break;
            }

            var result = await session.Royale.PurchaseGameAsync(
                new PurchaseRoyaleGameRequest
                {
                    PublisherID = publisherID,
                    MasterGameID = next.MasterGame.MasterGameID,
                    ExpectedCost = next.Cost,
                });
            if (result?.Success != true)
            {
                break;
            }

            boughtIDs.Add(next.MasterGame.MasterGameID);
        }

        if (boughtIDs.Count == 0)
        {
            Assert.Inconclusive("No games were purchasable; cannot verify purchase failure path.");
            return;
        }

        // Best target: a game blocked by "Not enough budget." if one exists;
        // otherwise fall back to re-purchasing an already-owned game.
        var allGames = await session.Royale.PossibleMasterGamesAsync(
            gameName: null,
            publisherID: publisherID,
            releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All);

        var budgetBlocked = (allGames ?? []).FirstOrDefault(g => g.IsAvailable != true && g.Status == "Not enough budget.");
        var targetID = budgetBlocked?.MasterGame?.MasterGameID ?? boughtIDs[0];

        // Either failure path (over-budget or already-owned) is rejected before the cost
        // check runs, so the exact expected cost here doesn't affect the outcome.
        var failureResult = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = targetID,
                ExpectedCost = budgetBlocked?.Cost ?? 0m,
            });

        Assert.That(failureResult, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(failureResult.Success, Is.False,
                    "Purchasing a game the publisher cannot afford (or already owns) must return Success=false.");
            Assert.That(failureResult.Errors, Is.Not.Null.And.Not.Empty,
                "A failed purchase must include at least one error message.");
        }
    }

    [Test]
    public async Task RoyaleData_ForActiveQuarter_ReturnsLeaderboard()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var data = await session.Royale.RoyaleDataAsync(activeQuarter.Year, activeQuarter.Quarter);

        Assert.That(data, Is.Not.Null);
        Assert.That(data.RoyaleYearQuarter, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(data.RoyaleYearQuarter.Year, Is.EqualTo(activeQuarter.Year));
            Assert.That(data.RoyaleYearQuarter.Quarter, Is.EqualTo(activeQuarter.Quarter));
            Assert.That(data.RoyaleYearQuarters, Is.Not.Null.And.Not.Empty,
                "All year quarters should be populated.");
        }
    }

    [Test]
    public async Task UserRoyaleHistory_ForKnownUser_ReturnsUserInfo()
    {
        // History entries only appear when a publisher has scored fantasy points (released games),
        // so we can't assert specific publishers for a brand-new test user. Instead we verify
        // the endpoint is reachable, returns the correct user, and the response is well-formed.
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter.Year,
                Quarter = activeQuarter.Quarter,
                PublisherName = $"Pub-{Guid.NewGuid():N}"[..20],
            });

        var publisher = await session.Royale.GetRoyalePublisherAsync(publisherID);
        Assert.That(publisher, Is.Not.Null);

        var history = await session.Royale.UserRoyaleHistoryAsync(publisher.UserID);
        Assert.That(history, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.UserID, Is.EqualTo(publisher.UserID));
            Assert.That(history.PlayerName, Is.Not.Null.And.Not.Empty);
            Assert.That(history.Publishers, Is.Not.Null,
                "Publishers collection must not be null (may be empty for a brand-new user).");
            Assert.That(history.QuartersWon, Is.Not.Null,
                "QuartersWon collection must not be null.");
        }
    }

    [Test]
    public async Task PurchaseGame_InLockoutWindow_ReturnsFailure()
    {
        var (email, password, displayName) = NewUser();
        using var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);

        var activeQuarter = await session.Royale.ActiveRoyaleQuarterAsync();
        Assert.That(activeQuarter, Is.Not.Null);

        var publisherName = $"Pub-{Guid.NewGuid():N}"[..20];
        var publisherID = await session.Royale.CreateRoyalePublisherAsync(
            new CreateRoyalePublisherRequest
            {
                Year = activeQuarter.Year,
                Quarter = activeQuarter.Quarter,
                PublisherName = publisherName,
            });

        var allGames = await session.Royale.PossibleMasterGamesAsync(
            gameName: null,
            publisherID: publisherID,
            releaseFilter: RoyalePossibleMasterGamesReleaseFilter.All);

        const int lockoutDays = 7;
        var lockoutStatus = $"Game will release within {lockoutDays} days.";
        var lockoutGame = (allGames ?? []).FirstOrDefault(g => g.IsAvailable != true && g.Status == lockoutStatus);

        if (lockoutGame is null)
        {
            Assert.Inconclusive(
                $"No game currently has Status == \"{lockoutStatus}\". "
                + $"This test only runs when a game is releasing within {lockoutDays} days. Skipping.");
            return;
        }

        var result = await session.Royale.PurchaseGameAsync(
            new PurchaseRoyaleGameRequest
            {
                PublisherID = publisherID,
                MasterGameID = lockoutGame.MasterGame.MasterGameID,
                ExpectedCost = lockoutGame.Cost,
            });

        Assert.That(result, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result!.Success, Is.False,
                    $"Purchasing a game in the {lockoutDays}-day lockout window must return Success=false.");
            Assert.That(result.Errors, Is.Not.Null.And.Not.Empty,
                "A failed purchase must include at least one error message.");
        }
        Assert.That(
            result.Errors!.Any(e => e.Contains(lockoutDays.ToString())),
            Is.True,
            $"The failure message must reference the {lockoutDays}-day lockout window.");
    }

    /// <summary>
    /// Mirrors the purchase-game modal: list top games under each release filter until one is available.
    /// Picks the highest-hype candidate using production stats when reachable.
    /// </summary>
    private static async Task<PossibleRoyaleMasterGameViewModel?> FindPurchasableGameViaApiAsync(
        ApiSession session,
        Guid publisherID,
        int year)
    {
        // 0 = All, 1 = ExpectedToReleaseInQuarter, 2 = ConfirmedReleaseInQuarter
        foreach (var releaseFilter in new[] { RoyalePossibleMasterGamesReleaseFilter.All, RoyalePossibleMasterGamesReleaseFilter.ExpectedToReleaseInQuarter, RoyalePossibleMasterGamesReleaseFilter.ConfirmedReleaseInQuarter })
        {
            var possibleGames = await session.Royale.PossibleMasterGamesAsync(
                gameName: null,
                publisherID: publisherID,
                releaseFilter: releaseFilter);

            var available = (possibleGames ?? []).Where(g => g.IsAvailable == true).ToList();
            if (available.Count > 0)
            {
                return await ProductionGameStatsCache.FindHighestHypeAvailableAsync(
                    available,
                    g => g.MasterGame.MasterGameID,
                    year);
            }
        }

        return null;
    }

    /// <summary>
    /// Tries ExpectedToReleaseInQuarter first; falls back to All if no candidates found.
    /// Returns up to <paramref name="maxCount"/> games whose combined cost stays within
    /// <paramref name="budgetCap"/>, ordered by production HypeFactor descending.
    /// </summary>
    private static async Task<IReadOnlyList<PossibleRoyaleMasterGameViewModel>> FindAffordableSetViaApiAsync(
        ApiSession session,
        Guid publisherID,
        int year,
        int maxCount,
        decimal budgetCap)
    {
        // ExpectedToReleaseInQuarter first, then All
        foreach (var releaseFilter in new[] { RoyalePossibleMasterGamesReleaseFilter.ExpectedToReleaseInQuarter, RoyalePossibleMasterGamesReleaseFilter.All })
        {
            var possibleGames = await session.Royale.PossibleMasterGamesAsync(
                gameName: null,
                publisherID: publisherID,
                releaseFilter: releaseFilter);

            var available = (possibleGames ?? []).Where(g => g.IsAvailable == true).ToList();
            if (available.Count == 0)
            {
                continue;
            }

            var set = await ProductionGameStatsCache.FindAffordableSetAsync(
                available,
                g => g.MasterGame.MasterGameID,
                g => g.Cost,
                maxCount,
                budgetCap,
                year);

            if (set.Count > 0)
            {
                return set;
            }
        }

        return [];
    }
}
