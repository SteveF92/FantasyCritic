using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.FakeRepo.TestUtilities;
using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Lib.Identity;
using NodaTime;
using NodaTime.Text;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class SlotEligibilityFunctionsTests
{
    private static readonly MasterGameTag _remake = MasterGameTagDictionary.TagDictionary["RMKE"];
    private static readonly MasterGameTag _port = MasterGameTagDictionary.TagDictionary["PRT"];
    private static readonly MasterGameTag _cancelled = MasterGameTagDictionary.TagDictionary["CNCL"];

    //A game fits unless none of the days it could release on are days the slot accepts.
    [TestCase("2027-10-01", "2027-12-31", "2027-01-01", "2027-12-31", true)]
    [TestCase("2027-10-01", "2027-12-31", "2027-10-01", "2027-12-31", true)]
    [TestCase("2027-10-01", "2027-12-31", "2027-03-12", "2027-03-12", false)]
    [TestCase("2027-10-01", "2027-12-31", "2027-09-30", "2027-09-30", false)]
    [TestCase("2027-10-01", "2027-12-31", "2027-10-01", "2027-10-01", true)]
    [TestCase("2027-04-01", "2027-06-30", "2027-06-30", "2027-06-30", true)]
    [TestCase("2027-04-01", "2027-06-30", "2027-07-01", "2027-07-01", false)]
    [TestCase("2027-04-01", "2027-06-30", "2027-06-30", null, true)]
    [TestCase("2027-04-01", "2027-06-30", "2027-07-01", null, false)]
    [TestCase("2027-10-01", null, "2027-01-01", null, true)]
    [TestCase("2027-10-01", null, "2027-01-01", "2027-09-30", false)]
    [TestCase("2027-10-01", null, "2028-02-01", "2028-02-01", true)]
    [TestCase(null, "2027-06-30", "2026-11-01", "2026-11-01", true)]
    [TestCase(null, "2027-06-30", "2027-07-01", null, false)]
    [TestCase(null, null, "2027-03-12", "2027-03-12", true)]
    //An undated game's minimum date moves up every day, so it passes its maximum when the estimate isn't updated.
    [TestCase("2027-04-01", "2027-06-30", "2027-07-06", "2027-06-30", false)]
    public void AGameFitsASlotItCouldReleaseIn(string? slotMinimum, string? slotMaximum, string gameMinimum, string? gameMaximum, bool fits)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0,
            mustBeReleasedAfterOrOnDate: ParseDate(slotMinimum), mustBeReleasedBeforeOrOnDate: ParseDate(slotMaximum));
        var game = BuildGame(ParseDate(gameMinimum)!.Value, ParseDate(gameMaximum), []);

        var errors = game([slot]).CheckGameAgainstSlotReleaseDateRequirements(slot.Requirements);

        Assert.That(errors, fits ? Is.Empty : Has.Count.EqualTo(1));
    }

    [TestCase("2027-11-05", false, false, true)]
    [TestCase("2027-03-12", false, false, false)]
    [TestCase("2027-11-05", true, false, false)]
    [TestCase("2027-11-05", false, true, false)]
    public void ASlotLetsABannedTagIntoTheLeagueOnlyForGamesItWouldTake(string releaseDate, bool gameIsAlsoAPort, bool isCounterPickSlot, bool eligible)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), isCounterPickSlot, 0, requiredTags: [_remake], bannedTags: [_port],
            mustBeReleasedAfterOrOnDate: new LocalDate(2027, 10, 1));
        var date = ParseDate(releaseDate)!.Value;
        var game = BuildGame(date, date, gameIsAlsoAPort ? [_remake, _port] : [_remake]);

        var errors = SlotEligibilityFunctions.GetClaimErrorsForLeagueYear(game([slot]), false);

        Assert.That(errors, eligible ? Is.Empty : Is.Not.Empty);
    }

    //The league bans remakes, but another player can have one because a standard slot requires them.
    [TestCase(false)]
    [TestCase(true)]
    public void ACounterPickSlotWithNoTagsOfItsOwnTakesAGameWithABannedTag(bool usesCustomScores)
    {
        var standardSlot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, requiredTags: [_remake]);
        var counterPickSlot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 0, usesCustomScores: usesCustomScores);
        var releaseDate = new LocalDate(2027, 3, 12);
        var remake = BuildGame(releaseDate, releaseDate, [_remake])([standardSlot, counterPickSlot]);

        var errors = SlotEligibilityFunctions.GetClaimErrorsForSlot(new PublisherSlot(counterPickSlot, null, null), remake);

        Assert.That(errors.Select(x => x.Error), Is.Empty);
    }

    //The slots use custom scores because a plain counter pick slot checks nothing at all.
    [TestCase(true, true)]
    [TestCase(false, false)]
    public void ACancelledGameIsStillFineInACounterPickSlot(bool isCounterPickSlot, bool eligible)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), isCounterPickSlot, 0, usesCustomScores: true);
        var cancelledGame = BuildGame(new LocalDate(2027, 3, 12), null, [_cancelled])([slot]);

        var errors = SlotEligibilityFunctions.GetClaimErrorsForSlot(new PublisherSlot(slot, null, null), cancelledGame);

        Assert.That(errors, eligible ? Is.Empty : Has.Count.EqualTo(1));
    }

    //Slots are 'plain', 'custom', or the release dates they accept as 'minimum/maximum', either of which can be left out.
    [TestCase("2027-10-12", "2027-10-12", "plain,2027-10-01/2027-12-31", "2027-10-01/2027-12-31")]
    [TestCase("2027-05-20", "2027-05-20", "plain,/2027-06-30", "/2027-06-30")]
    [TestCase("2027-10-12", "2027-10-12", "2027-07-01/2027-12-31,2027-10-01/2027-12-31", "2027-10-01/2027-12-31")]
    [TestCase("2027-01-01", "2027-12-31", "2027-03-01/2027-03-31,plain", "plain")]
    [TestCase("2027-03-01", "2027-06-30", "2027-06-01/", "2027-06-01/")]
    [TestCase("2027-01-01", "2027-12-31", "2027-03-01/2027-03-31", "2027-03-01/2027-03-31")]
    [TestCase("2027-03-01", "2027-06-30", "2027-06-01/,plain,2027-02-01/2027-07-01", "2027-02-01/2027-07-01")]
    [TestCase("2027-03-01", "2027-06-30", "2027-06-01/,plain", "plain")]
    [TestCase("2027-05-20", "2027-05-20", "custom,plain", "plain")]
    [TestCase("2027-05-20", "2027-05-20", "custom", "custom")]
    public void AGameGoesInTheOpenSlotThatSuitsItBest(string gameMinimum, string gameMaximum, string openSlots, string expectedSlot)
    {
        var slots = openSlots.Split(',').Select((description, index) => BuildSlot(description, index)).ToList();
        var game = BuildGame(ParseDate(gameMinimum)!.Value, ParseDate(gameMaximum), [])(slots);
        var publisherSlots = slots.Select(x => new PublisherSlot(x, null, null)).ToList();
        var gameToPlace = new MasterGameYearWithCounterPick(new MasterGameYear(game.MasterGame, 2027), false);

        var bestSlot = SlotEligibilityFunctions.GetTradeSlotResult(gameToPlace, game, publisherSlots, MasterGameTagDictionary.TagDictionary.Values.ToList());

        Assert.That(bestSlot?.LeagueSlot.SlotName, Is.EqualTo(expectedSlot));
    }

    private static LeagueSlot BuildSlot(string description, int slotNumber)
    {
        var dates = description.Contains('/') ? description.Split('/') : ["", ""];
        return TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, slotNumber, description, usesCustomScores: description == "custom",
            mustBeReleasedAfterOrOnDate: ParseDate(dates[0]), mustBeReleasedBeforeOrOnDate: ParseDate(dates[1]));
    }

    private static LocalDate? ParseDate(string? date) => string.IsNullOrEmpty(date) ? null : LocalDatePattern.Iso.Parse(date).Value;

    private static Func<IReadOnlyList<LeagueSlot>, MasterGameWithEligibilityFactors> BuildGame(LocalDate minimumReleaseDate, LocalDate? maximumReleaseDate,
        IReadOnlyList<MasterGameTag> tags)
    {
        var masterGame = new MasterGame(Guid.NewGuid(), "Test Game", "", minimumReleaseDate, maximumReleaseDate, null, null, null, null,
            null, null, null, null, false, null, null, null, null, null, false, false, false, false, Instant.MinValue,
            FantasyCriticUser.GetFakeUser().ToVeryMinimal(), [], tags);
        return slots => BuildFactors(masterGame, slots);
    }

    private static MasterGameWithEligibilityFactors BuildFactors(MasterGame masterGame, IReadOnlyList<LeagueSlot> slots)
    {
        var options = new LeagueOptions(1, 1, 0, false, false, false, false, 0, false,
            [new LeagueTagStatus(_remake, TagStatus.Banned)], slots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks, ScoringSystem.GetDefaultScoringSystem(2027), TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints, ReleaseSystem.MustBeReleased, IneligibleGameSystem.CaseByCase, new AnnualDate(12, 1), null, false);
        return new MasterGameWithEligibilityFactors(masterGame, options, null, [], new LocalDate(2027, 1, 15),
            new SupportedYear(2027, true, true, true, new LocalDate(2026, 12, 4), false));
    }
}
