using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Lib.Identity;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

/// <summary>
/// How manual critic scores, bonus points and custom score slots change what a slot is worth.
/// With this scoring system a critic score of 80 is 10 points.
/// </summary>
[TestFixture]
public class PublisherSlotScoringTests
{
    private const int Year = 2026;
    private const int ProjectedCriticScore = 75;
    private const decimal ProjectedPoints = 5m;
    private const decimal AverageEmptyStandardSlotPoints = 8m;
    private const decimal AverageEmptyCounterPickSlotPoints = -4m;

    private static readonly LocalDate _today = new LocalDate(Year, 8, 2);
    private static readonly Instant _now = Instant.FromUtc(Year, 8, 2, 12, 0);
    private static readonly ReleaseSystem _releaseSystem = ReleaseSystem.MustBeReleased;
    private static readonly ScoringSystem _scoringSystem = ScoringSystem.GetScoringSystem("LinearPositive");
    private static readonly SystemWideValues _systemWideValues =
        new SystemWideValues(AverageEmptyStandardSlotPoints, AverageEmptyStandardSlotPoints, AverageEmptyCounterPickSlotPoints, [], []);
    private static readonly VeryMinimalFantasyCriticUser _emptyUser = new FantasyCriticUser() { Id = Guid.Empty }.ToVeryMinimal();

    [TestCase(null, 10)]
    [TestCase(5, 15)]
    [TestCase(-3, 7)]
    [TestCase(0, 10)]
    public void ScoredGame_AddsTheBonusToItsPoints(decimal? bonus, decimal expected)
    {
        var slot = BuildSlot(BuildMasterGame(80), bonus: bonus);

        AssertRealAndProjectedPoints(slot, expected, expected);
    }

    [TestCase(null, 20)]
    [TestCase(5, 25)]
    public void ManualCriticScore_ReplacesTheRealScoreAndKeepsTheBonus(decimal? bonus, decimal expected)
    {
        var slot = BuildSlot(BuildMasterGame(80), manualCriticScore: 90, bonus: bonus);

        AssertRealAndProjectedPoints(slot, expected, expected);
    }

    [Test]
    public void UnscoredGame_WithNoBonus_HasNoPointsYet()
    {
        var slot = BuildSlot(BuildMasterGame(null));

        AssertRealAndProjectedPoints(slot, null, ProjectedPoints);
    }

    [Test]
    public void UnscoredGame_CountsTheBonusNowAndAddsItToTheProjection()
    {
        var slot = BuildSlot(BuildMasterGame(null), bonus: 5);

        AssertRealAndProjectedPoints(slot, 5m, ProjectedPoints + 5m);
    }

    [Test]
    public void UnscoredGame_InAFinishedYear_IsProjectedOnlyItsBonus()
    {
        var slot = BuildSlot(BuildMasterGame(null), bonus: 5);

        Assert.That(GetProjectedPoints(slot, yearFinished: true), Is.EqualTo(5m));
    }

    [TestCase(80, 5, 0, TestName = "IneligibleGame_LosesPositivePointsAndBonus")]
    [TestCase(65, 5, -5, TestName = "IneligibleGame_KeepsNegativePointsButLosesPositiveBonus")]
    [TestCase(80, -3, -3, TestName = "IneligibleGame_KeepsNegativeBonusButLosesPositivePoints")]
    [TestCase(65, -3, -8, TestName = "IneligibleGame_KeepsNegativePointsAndBonus")]
    public void IneligibleGame(int criticScore, decimal bonus, decimal expected)
    {
        var slot = BuildSlot(BuildMasterGame(criticScore), bonus: bonus);

        AssertRealAndProjectedPoints(slot, expected, expected, gameIsValidInSlot: false);
    }

    [Test]
    public void IneligibleGame_KeepsItsManualCriticScoreButLosesTheBonus()
    {
        var slot = BuildSlot(BuildMasterGame(80), manualCriticScore: 90, bonus: 5);

        AssertRealAndProjectedPoints(slot, 20m, 20m, gameIsValidInSlot: false);
    }

    [Test]
    public void CustomScoreSlot_IgnoresTheRealScoreAndHasNoPointsUntilGivenSome()
    {
        var slot = BuildSlot(BuildMasterGame(80), usesCustomScores: true);

        AssertRealAndProjectedPoints(slot, null, 0m);
    }

    [Test]
    public void CustomScoreSlot_IsWorthOnlyItsBonus()
    {
        var slot = BuildSlot(BuildMasterGame(80), bonus: 5, usesCustomScores: true);

        AssertRealAndProjectedPoints(slot, 5m, 5m);
    }

    [Test]
    public void CustomScoreSlot_CountsAManualCriticScore()
    {
        var slot = BuildSlot(BuildMasterGame(80), manualCriticScore: 90, bonus: 5, usesCustomScores: true);

        AssertRealAndProjectedPoints(slot, 25m, 25m);
    }

    [Test]
    public void CustomScoreSlot_WithAnIneligibleGame_LosesTheBonus()
    {
        var slot = BuildSlot(BuildMasterGame(80), bonus: 5, usesCustomScores: true);

        AssertRealAndProjectedPoints(slot, 0m, 0m, gameIsValidInSlot: false);
    }

    [TestCase(false, false, 8)]
    [TestCase(false, true, -4)]
    [TestCase(true, false, 0)]
    [TestCase(true, true, 0)]
    public void EmptySlot_IsProjectedTheAverageUnlessItUsesCustomScores(bool usesCustomScores, bool counterPick, decimal expected)
    {
        var slot = new PublisherSlot(TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), counterPick, 1, usesCustomScores: usesCustomScores), null, null);

        AssertRealAndProjectedPoints(slot, null, expected);
    }

    [TestCase(null, null, null, 8)]
    [TestCase(null, 5, 5, 13)]
    [TestCase(90, null, 20, 20)]
    [TestCase(90, 5, 25, 25)]
    public void GameWithNoMasterGame_UsesOnlyWhatTheManagerSet(decimal? manualCriticScore, decimal? bonus, decimal? expected, decimal expectedProjection)
    {
        var slot = BuildSlot(null, manualCriticScore, bonus);

        AssertRealAndProjectedPoints(slot, expected, expectedProjection);
    }

    [Test]
    public void SlotProjection_ForAManualCriticScoreWithNoMasterGame_IsInPoints()
    {
        var slot = BuildSlot(null, manualCriticScore: 90);

        Assert.That(slot.GetProjectedFantasyPoints(BuildSupportedYear(false), _scoringSystem, _systemWideValues, 0, 10, false), Is.EqualTo(20m));
    }

    [Test]
    public void CounterPick_ReversesTheScoreButNotTheBonus()
    {
        var slot = BuildSlot(BuildMasterGame(80), bonus: 5, counterPick: true, counterPickedGameIsValid: true);

        AssertRealAndProjectedPoints(slot, -5m, -5m);
    }

    [TestCase(null)]
    [TestCase(90)]
    public void CounterPick_OfAnIneligibleGame_IsWorthNothing(decimal? manualCriticScore)
    {
        var slot = BuildSlot(BuildMasterGame(80), manualCriticScore, bonus: 5, counterPick: true, counterPickedGameIsValid: false);

        Assert.That(GetRealPoints(slot), Is.Zero);
    }

    [TestCase(null, null, false)]
    [TestCase(90, null, true)]
    [TestCase(null, 5, true)]
    [TestCase(null, 0, true)]
    [TestCase(90, 5, true)]
    public void HasManualPoints_IsTrueWhenTheManagerSetEither(decimal? manualCriticScore, decimal? bonus, bool expected)
    {
        var slot = BuildSlot(BuildMasterGame(80), manualCriticScore, bonus);

        Assert.That(slot.PublisherGame!.HasManualPoints, Is.EqualTo(expected));
    }

    private static void AssertRealAndProjectedPoints(PublisherSlot slot, decimal? expectedReal, decimal expectedProjected, bool gameIsValidInSlot = true)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetRealPoints(slot, gameIsValidInSlot), Is.EqualTo(expectedReal), "Real points");
            Assert.That(GetProjectedPoints(slot, gameIsValidInSlot), Is.EqualTo(expectedProjected), "Projected points");
        }
    }

    [Test]
    public void AverageCriticScore_LeavesOutCounterPicksAndGamesInCustomScoreSlots()
    {
        var regularSlots = new[] { BuildSlot(BuildMasterGame(80)), BuildSlot(BuildMasterGame(90)), BuildSlot(BuildMasterGame(null)) };
        var customScoreSlot = BuildSlot(BuildMasterGame(40), usesCustomScores: true);
        var counterPickSlot = BuildSlot(BuildMasterGame(50), counterPick: true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetAverageCriticScore([.. regularSlots, customScoreSlot, counterPickSlot]), Is.EqualTo(85m));
            Assert.That(GetAverageCriticScore([customScoreSlot]), Is.Null);
        }
    }

    private static decimal? GetAverageCriticScore(IReadOnlyList<PublisherSlot> slots)
    {
        var options = new LeagueOptions(5, 1, 0, false, false, false, false, 0, false, [], slots.Select(x => x.LeagueSlot).ToList(),
            PickupSystem.SemiPublicBiddingSecretCounterPicks, _scoringSystem, TradingSystem.Standard, TiebreakSystem.LowestProjectedPoints, _releaseSystem,
            IneligibleGameSystem.CaseByCase, new AnnualDate(12, 1), null, false);
        var publisherID = Guid.NewGuid();
        var publisher = new Publisher(publisherID, new LeagueYearKey(Guid.NewGuid(), Year), FantasyCriticUser.GetFakeUser(), "", null, null,
            [new PublisherDraftInfo(Guid.NewGuid(), 1, publisherID, 1, [])],
            slots.Select(x => x.PublisherGame!).ToList(), [], 100, 0, 0, 0, 0, new AutoDraftSettings(AutoDraftMode.Off, false));
        return publisher.GetAverageCriticScore(options);
    }

    private static decimal? GetRealPoints(PublisherSlot slot, bool gameIsValidInSlot = true) =>
        slot.GetFantasyPoints(gameIsValidInSlot, _releaseSystem, _scoringSystem, _today);

    private static decimal GetProjectedPoints(PublisherSlot slot, bool gameIsValidInSlot = true, bool yearFinished = false) =>
        slot.GetRealUpcomingOrProjectedFantasyPoints(BuildSupportedYear(yearFinished), gameIsValidInSlot, _releaseSystem, _scoringSystem, _systemWideValues, 0, 10);

    private static SupportedYear BuildSupportedYear(bool finished) => new SupportedYear(Year, true, true, true, new LocalDate(Year - 1, 12, 8), finished);

    private static PublisherSlot BuildSlot(MasterGameYear? masterGame, decimal? manualCriticScore = null, decimal? bonus = null, bool usesCustomScores = false,
        bool counterPick = false, bool? counterPickedGameIsValid = null)
    {
        var leagueSlot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), counterPick, 1, usesCustomScores: usesCustomScores);
        var publisherGame = new PublisherGame(Guid.NewGuid(), Guid.NewGuid(), "", _now, counterPick, manualCriticScore, bonus, false, null, masterGame,
            leagueSlot.LeagueSlotID, null, null, null, null, null);
        return new PublisherSlot(leagueSlot, publisherGame, counterPickedGameIsValid);
    }

    private static MasterGameYear BuildMasterGame(int? criticScore)
    {
        var releaseDate = new LocalDate(Year, 7, 13);
        var masterGame = new MasterGame(Guid.NewGuid(), "", "", releaseDate, releaseDate, null, null, null, releaseDate,
            null, null, null, criticScore, true, null, "", "", "", _now, false, false, false, false, _now, _emptyUser, [], []);
        return new MasterGameYear(masterGame, Year, 0, 0, 0, null, 0, 0, 0, null, null, 0, 0, 0, ProjectedCriticScore);
    }
}
