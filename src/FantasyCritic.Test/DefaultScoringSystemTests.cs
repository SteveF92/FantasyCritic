using System.Linq;
using FantasyCritic.Lib.Domain.ScoringSystems;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class DefaultScoringSystemTests
{
    [TestCase(2018, "Legacy")]
    [TestCase(2020, "Legacy")]
    [TestCase(2021, "Standard")]
    [TestCase(2026, "Standard")]
    [TestCase(2027, "LinearPositive")]
    [TestCase(2028, "LinearPositive")]
    public void EachYearHasItsOwnDefault(int year, string expectedScoringSystem)
    {
        Assert.That(ScoringSystem.GetDefaultScoringSystem(year).Name, Is.EqualTo(expectedScoringSystem));
    }

    [Test]
    public void TheDefaultIsAlwaysSupportedInItsYear()
    {
        var unsupportedYears = Enumerable.Range(2018, 13).Where(x => !ScoringSystem.GetDefaultScoringSystem(x).SupportedInYear(x));
        Assert.That(unsupportedYears, Is.Empty);
    }

    [TestCase(45, -16.25)]
    [TestCase(55, -12.5)]
    [TestCase(70, 0)]
    [TestCase(89.5, 19.5)]
    [TestCase(90, 20)]
    public void The2027ChangeDoesNotAffectScoresUpTo90(decimal criticScore, decimal expectedPoints)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ScoringSystem.GetDefaultScoringSystem(2026).GetPointsForScore(criticScore, false), Is.EqualTo(expectedPoints));
            Assert.That(ScoringSystem.GetDefaultScoringSystem(2027).GetPointsForScore(criticScore, false), Is.EqualTo(expectedPoints));
        }
    }

    [TestCase(90.5, 21, 20.5)]
    [TestCase(94, 28, 24)]
    [TestCase(100, 40, 30)]
    public void PointsOver90AreWorthOneInsteadOfTwoFrom2027(decimal criticScore, decimal expected2026Points, decimal expected2027Points)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ScoringSystem.GetDefaultScoringSystem(2026).GetPointsForScore(criticScore, false), Is.EqualTo(expected2026Points));
            Assert.That(ScoringSystem.GetDefaultScoringSystem(2027).GetPointsForScore(criticScore, false), Is.EqualTo(expected2027Points));
        }
    }
}
