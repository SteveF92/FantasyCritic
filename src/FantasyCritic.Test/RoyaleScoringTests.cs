using System;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Royale;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

/// <summary>
/// Royale has no scoring setting of its own. It uses the default scoring system for the quarter's year,
/// which stopped giving double points over 90 in 2027.
/// </summary>
[TestFixture]
public class RoyaleScoringTests
{
    private static readonly YearQuarter _lastQuarterOf2026 = new YearQuarter(2026, 4);
    private static readonly YearQuarter _firstQuarterOf2027 = new YearQuarter(2027, 1);

    [Test]
    public void AGameOver90GetsDoublePointsOver90InTheLastQuarterOf2026()
    {
        var game = BuildGame(_lastQuarterOf2026, new LocalDate(2026, 11, 20), 94m, 0m);
        Assert.That(game.CalculateFantasyPoints(new LocalDate(2026, 12, 1), []), Is.EqualTo(28m));
    }

    [Test]
    public void AGameOver90GetsSinglePointsOver90InTheFirstQuarterOf2027()
    {
        var game = BuildGame(_firstQuarterOf2027, new LocalDate(2027, 2, 20), 94m, 0m);
        Assert.That(game.CalculateFantasyPoints(new LocalDate(2027, 3, 1), []), Is.EqualTo(24m));
    }

    [Test]
    public void A2026GameKeepsIts2026PointsWhenRecalculatedIn2027()
    {
        var game = BuildGame(_lastQuarterOf2026, new LocalDate(2026, 12, 30), 94m, 0m);
        Assert.That(game.CalculateFantasyPoints(new LocalDate(2027, 1, 5), []), Is.EqualTo(28m));
    }

    [Test]
    public void AdvertisingMoneyMultipliesTheNewPointsIn2027()
    {
        var game = BuildGame(_firstQuarterOf2027, new LocalDate(2027, 2, 20), 94m, 5m);
        Assert.That(game.CalculateFantasyPoints(new LocalDate(2027, 3, 1), []), Is.EqualTo(36m));
    }

    [TestCase(2025, 4, 12.5)]
    [TestCase(2026, 1, 15)]
    [TestCase(2026, 2, 15)]
    [TestCase(2026, 3, 12.5)]
    [TestCase(2026, 4, 12.5)]
    [TestCase(2027, 1, 15)]
    [TestCase(2027, 4, 15)]
    [TestCase(2028, 1, 15)]
    public void FiveDollarsOfAdvertisingBoostsPointsByTheQuartersRate(int year, int quarter, decimal expectedPoints)
    {
        var yearQuarter = new YearQuarter(year, quarter);
        var game = BuildGame(yearQuarter, yearQuarter.FirstDateOfQuarter.PlusDays(45), 80m, 5m);
        Assert.That(game.CalculateFantasyPoints(yearQuarter.LastDateOfQuarter, []), Is.EqualTo(expectedPoints));
    }

    [TestCase(60, 3, 3)]
    [TestCase(80, 10, 10)]
    [TestCase(90, 20, 20)]
    [TestCase(92, 24, 22)]
    public void OnlyGamesProjectedOver90CostLessIn2027(double projectedScore, decimal expected2026Cost, decimal expected2027Cost)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(MasterGameYear.GetRoyaleGameCostFromValues(_lastQuarterOf2026, projectedScore), Is.EqualTo(expected2026Cost));
            Assert.That(MasterGameYear.GetRoyaleGameCostFromValues(_firstQuarterOf2027, projectedScore), Is.EqualTo(expected2027Cost));
        }
    }

    private static RoyalePublisherGame BuildGame(YearQuarter yearQuarter, LocalDate releaseDate, decimal criticScore, decimal advertisingMoney)
    {
        var purchased = releaseDate.PlusDays(-30).AtMidnight().InUtc().ToInstant();
        var masterGame = new MasterGame(Guid.NewGuid(), "Test Game", "", releaseDate, releaseDate,
            null, null, null, releaseDate, null, null, null, criticScore, true, null, "", null, null, null,
            false, false, false, false, purchased, new VeryMinimalFantasyCriticUser(Guid.Empty, "Test User"), [], []);
        var royaleYearQuarter = new RoyaleYearQuarter(yearQuarter, true, false, null);
        return new RoyalePublisherGame(Guid.NewGuid(), royaleYearQuarter, new MasterGameYear(masterGame, yearQuarter.Year), purchased, 10m, advertisingMoney, null);
    }
}
