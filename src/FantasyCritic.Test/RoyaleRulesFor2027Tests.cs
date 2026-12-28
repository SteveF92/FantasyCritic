using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.FakeRepo;
using FantasyCritic.FakeRepo.TestUtilities;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Royale;
using FantasyCritic.Lib.Services;
using NodaTime;
using NodaTime.Testing;
using NUnit.Framework;

namespace FantasyCritic.Test;

/// <summary>
/// The Royale rules that changed in 2027, each compared with Q4 2026 so that the older quarter's rules stay as they were:
/// Remakes are allowed, Expansion Packs are banned, and advertising budget is capped at $5 per game.
/// The roster size was discussed and deliberately left at 15. Scoring and the advertising bonus are in RoyaleScoringTests.
/// </summary>
[TestFixture]
public class RoyaleRulesFor2027Tests
{
    private static readonly YearQuarter _lastQuarterOf2026 = new YearQuarter(2026, 4);
    private static readonly YearQuarter _firstQuarterOf2027 = new YearQuarter(2027, 1);
    private static readonly VeryMinimalFantasyCriticUser _user = new VeryMinimalFantasyCriticUser(Guid.NewGuid(), "Test User");
    private static readonly IReadOnlyList<MasterGameTag> _allTags = MasterGameTagDictionary.TagDictionary.Values.ToList();

    [TestCase("Remake", false, true)]
    [TestCase("ExpansionPack", true, false)]
    [TestCase("NewGame", true, true)]
    [TestCase("Reimagining", true, true)]
    [TestCase("PartialRemake", false, false)]
    [TestCase("Remaster", false, false)]
    [TestCase("DirectorsCut", false, false)]
    [TestCase("Port", false, false)]
    [TestCase("YearlyInstallment", false, false)]
    [TestCase("PlannedForEarlyAccess", false, false)]
    [TestCase("CurrentlyInEarlyAccess", false, false)]
    [TestCase("ReleasedInternationally", false, false)]
    public void GamesCanBePurchasedUnlessTheirTagIsBanned(string tagName, bool allowedIn2026, bool allowedIn2027)
    {
        var tag = GetTag(tagName);
        var bannedReason = $"That game is not eligible because the {tag.ReadableName} tag has been banned";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ValidatePurchase(_lastQuarterOf2026, 0, tag).BlockingReason, Is.EqualTo(allowedIn2026 ? null : bannedReason));
            Assert.That(ValidatePurchase(_firstQuarterOf2027, 0, tag).BlockingReason, Is.EqualTo(allowedIn2027 ? null : bannedReason));
        }
    }

    [TestCase("Remake", 0, 10)]
    [TestCase("ExpansionPack", 10, 0)]
    public void GamesOnlyGetPointsIfTheirTagIsAllowed(string tagName, decimal expected2026Points, decimal expected2027Points)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CalculatePoints(_lastQuarterOf2026, tagName), Is.EqualTo(expected2026Points));
            Assert.That(CalculatePoints(_firstQuarterOf2027, tagName), Is.EqualTo(expected2027Points));
        }
    }

    [Test]
    public void ARosterHolds15GamesIn2027()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ValidatePurchase(_firstQuarterOf2027, 14, GetTag("NewGame")).CanPurchase, Is.True);
            Assert.That(ValidatePurchase(_firstQuarterOf2027, 15, GetTag("NewGame")).BlockingReason, Is.EqualTo("Roster is full."));
        }
    }

    [TestCase(2026, 4, 10)]
    [TestCase(2027, 1, 5)]
    [TestCase(2027, 4, 5)]
    [TestCase(2028, 1, 5)]
    public async Task AdvertisingMoneyIsCappedPerGame(int year, int quarter, decimal cap)
    {
        var yearQuarter = new YearQuarter(year, quarter);
        var publisherGame = BuildPublisherGame(yearQuarter, GetTag("NewGame"), null);
        var publisher = BuildPublisher(yearQuarter, [publisherGame]);
        var royaleRepo = new FakeRoyaleRepo([publisher.YearQuarter], _user);
        var royaleService = new RoyaleService(royaleRepo, GetClock(yearQuarter), new FakeMasterGameRepo());

        var atCap = await royaleService.SetAdvertisingMoney(publisher, publisherGame, cap);
        var overCap = await royaleService.SetAdvertisingMoney(publisher, publisherGame, cap + 0.01m);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(atCap.IsSuccess, Is.True);
            Assert.That(overCap.IsFailure, Is.True);
            Assert.That(royaleRepo.SavedAdvertisingMoney, Is.EqualTo(new[] { cap }));
        }
    }

    private static RoyalePurchaseGameValidation ValidatePurchase(YearQuarter yearQuarter, int gamesAlreadyOnRoster, MasterGameTag tag)
    {
        var roster = Enumerable.Range(0, gamesAlreadyOnRoster).Select(_ => BuildPublisherGame(yearQuarter, GetTag("NewGame"), null));
        var publisher = BuildPublisher(yearQuarter, roster);
        var clock = GetClock(yearQuarter);
        return RoyaleService.ValidatePurchaseGame(publisher, BuildMasterGameYear(yearQuarter, tag, null), _allTags, GetToday(yearQuarter), clock);
    }

    private static decimal? CalculatePoints(YearQuarter yearQuarter, string tagName)
    {
        var publisherGame = BuildPublisherGame(yearQuarter, GetTag(tagName), 80m);
        return publisherGame.CalculateFantasyPoints(yearQuarter.LastDateOfQuarter, _allTags);
    }

    private static RoyalePublisher BuildPublisher(YearQuarter yearQuarter, IEnumerable<RoyalePublisherGame> games)
    {
        return new RoyalePublisher(Guid.NewGuid(), new RoyaleYearQuarter(yearQuarter, true, false, null), _user, "Test Publisher", null, null, games, 100m, null);
    }

    private static RoyalePublisherGame BuildPublisherGame(YearQuarter yearQuarter, MasterGameTag tag, decimal? criticScore)
    {
        return new RoyalePublisherGame(Guid.NewGuid(), new RoyaleYearQuarter(yearQuarter, true, false, null), BuildMasterGameYear(yearQuarter, tag, criticScore),
            GetClock(yearQuarter).GetCurrentInstant(), 10m, 0m, null);
    }

    private static MasterGameYear BuildMasterGameYear(YearQuarter yearQuarter, MasterGameTag tag, decimal? criticScore)
    {
        var releaseDate = yearQuarter.FirstDateOfQuarter.PlusDays(60);
        var addedTimestamp = yearQuarter.FirstDateOfQuarter.PlusDays(-100).AtMidnight().InUtc().ToInstant();
        var masterGame = new MasterGame(Guid.NewGuid(), "Test Game", "", releaseDate, releaseDate,
            null, null, null, releaseDate, null, null, null, criticScore, criticScore.HasValue, null, "", null, null, null,
            false, false, false, false, addedTimestamp, _user, [], [tag]);
        return new MasterGameYear(masterGame, yearQuarter.Year);
    }

    private static MasterGameTag GetTag(string tagName) => _allTags.Single(x => x.Name == tagName);

    private static LocalDate GetToday(YearQuarter yearQuarter) => yearQuarter.FirstDateOfQuarter.PlusDays(10);

    private static FakeClock GetClock(YearQuarter yearQuarter) => new FakeClock(GetToday(yearQuarter).At(new LocalTime(17, 0)).InUtc().ToInstant());
}
