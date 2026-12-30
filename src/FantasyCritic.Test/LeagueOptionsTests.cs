using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using NodaTime;
using NodaTime.Text;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class LeagueOptionsTests
{
    private static readonly MasterGameTag _newGame = BuildTag("NewGame", "New Game");
    private static readonly MasterGameTag _remake = BuildTag("Remake", "Remake");
    private static readonly Instant _timestamp = Instant.FromUtc(2026, 10, 25, 12, 0);

    [Test]
    public void WithNewDraftOptions_AddingRegularSlots_LeavesExistingSlotsWhereTheyAre()
    {
        var regularSlots = BuildRegularSlots(6);
        var firstSpecial = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 6, null, [_newGame]);
        var secondSpecial = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 7, null, [_newGame]);
        List<LeagueSlot> existingSlots = [.. regularSlots, firstSpecial, secondSpecial];
        var options = BuildLeagueOptions(existingSlots);
        var newSlots = BuildRegularSlots(5);

        var changes = options.WithNewDraftOptions(BuildParameters(newSlots, []), [], _timestamp);

        var standardSlots = changes!.NewLeagueOptions.LeagueSlots.Where(x => !x.CounterPick).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(standardSlots.Select(x => x.SlotNumber), Is.EqualTo(Enumerable.Range(0, 13)));
            Assert.That(standardSlots.Take(8).Select(x => x.LeagueSlotID), Is.EqualTo(existingSlots.Select(x => x.LeagueSlotID)),
                "Existing slots, special ones included, keep their IDs and numbers.");
            Assert.That(standardSlots.Skip(8).Select(x => x.LeagueSlotID), Is.EqualTo(newSlots.Select(x => x.LeagueSlotID)),
                "New slots go after the existing ones.");
            Assert.That(standardSlots.Skip(6).Take(2).Select(x => x.RequiredTags.Single()), Is.All.EqualTo(_newGame));
            Assert.That(standardSlots.Skip(8).Select(x => x.IsSpecial), Is.All.False);
        }
    }

    [Test]
    public void WithNewDraftOptions_AddingSlots_AppendsThemInTheOrderGiven()
    {
        var regularSlots = BuildRegularSlots(2);
        var existingSpecial = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, null, [_newGame]);
        var options = BuildLeagueOptions([.. regularSlots, existingSpecial]);
        var parameters = BuildParameters([
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, null, []),
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1, null, [_remake]),
        ], []);

        var changes = options.WithNewDraftOptions(parameters, [], _timestamp);

        var standardSlots = changes!.NewLeagueOptions.LeagueSlots.Where(x => !x.CounterPick).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(standardSlots.Select(x => x.RequiredTags.SingleOrDefault()?.Name), Is.EqualTo(new[] { null, null, "NewGame", null, "Remake" }));
            Assert.That(standardSlots.Select(x => x.SlotNumber), Is.EqualTo(Enumerable.Range(0, 5)));
            Assert.That(standardSlots[2].LeagueSlotID, Is.EqualTo(existingSpecial.LeagueSlotID));
        }
    }

    [Test]
    public void WithNewDraftOptions_AddingCounterPickSlots_AppendsThemAndLeavesStandardSlotsAlone()
    {
        var standardSlots = BuildRegularSlots(3);
        var counterPick = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 0, null, []);
        var options = BuildLeagueOptions([.. standardSlots, counterPick]);

        var changes = options.WithNewDraftOptions(BuildParameters([], [TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 0, null, [])]), [], _timestamp);

        var newSlots = changes!.NewLeagueOptions.LeagueSlots;
        var counterPickSlots = newSlots.Where(x => x.CounterPick).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(newSlots.Where(x => !x.CounterPick).Select(x => (x.LeagueSlotID, x.SlotNumber)),
                Is.EqualTo(standardSlots.Select(x => (x.LeagueSlotID, x.SlotNumber))));
            Assert.That(counterPickSlots.Select(x => x.SlotNumber), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(counterPickSlots[0].LeagueSlotID, Is.EqualTo(counterPick.LeagueSlotID));
        }
    }

    [Test]
    public void WithNewDraftOptions_WithNoNewSlots_ReturnsNoChanges()
    {
        var options = BuildLeagueOptions([.. BuildRegularSlots(2), TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, null, [_newGame])]);

        var changes = options.WithNewDraftOptions(BuildParameters([], []), [], _timestamp);

        Assert.That(changes, Is.Null);
    }

    [Test]
    public void WithNewDraftOptions_AddingASlotTiedToTheNewDraft_KeepsTheTieAndNamesTheDraft()
    {
        var firstDraft = BuildDraft(2026, 1, "Initial Draft");
        var newDraft = BuildDraft(2026, 2, "Summer Draft");
        var options = BuildLeagueOptions(BuildRegularSlots(2));
        var tiedSlot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, opensStartingWithDraftID: newDraft.DraftID);

        var changes = options.WithNewDraftOptions(BuildParameters([tiedSlot], []), [firstDraft, newDraft], _timestamp);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(changes!.NewLeagueOptions.LeagueSlots.Select(x => x.OpensStartingWithDraftID), Is.EqualTo(new Guid?[] { null, null, newDraft.DraftID }));
            Assert.That(changes.LeagueManagerAction.Description, Does.Contain("Slot 3 added (tied to draft #2 (Summer Draft))."));
        }
    }

    [Test]
    public void WithNewDraftOptions_RenumberingANewSlot_KeepsTheRestOfTheSlot()
    {
        var firstDraft = BuildDraft(2026, 1, "Initial Draft");
        var options = BuildLeagueOptions(BuildRegularSlots(2));
        var newSlot = BuildSlotWithEverySetting(0, firstDraft.DraftID);

        var changes = options.WithNewDraftOptions(BuildParameters([newSlot], []), [firstDraft], _timestamp);

        var addedSlot = changes!.NewLeagueOptions.LeagueSlots.Single(x => x.LeagueSlotID == newSlot.LeagueSlotID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(addedSlot.SlotNumber, Is.EqualTo(2));
            Assert.That(addedSlot.OpensStartingWithDraftID, Is.EqualTo(firstDraft.DraftID));
            Assert.That(GetCopiedSettings(addedSlot), Is.EqualTo(GetCopiedSettings(newSlot)));
            Assert.That(GetDates(addedSlot), Is.EqualTo(GetDates(newSlot)));
        }
    }

    [Test]
    public void CopyForNewLeagueYear_GivesEverySlotANewID_MovesItsDates_AndKeepsTheRestOfTheSlot()
    {
        List<LeagueSlot> slots =
        [
            .. BuildRegularSlots(2),
            BuildSlotWithEverySetting(2, null),
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 0),
        ];
        var options = BuildLeagueOptions(slots);

        var copy = options.CopyForNewLeagueYear(2026, 2027, [], []);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(copy.LeagueSlots.Select(x => x.LeagueSlotID).Intersect(slots.Select(x => x.LeagueSlotID)), Is.Empty);
            Assert.That(copy.LeagueSlots.Select(x => x.LeagueSlotID).Distinct().Count(), Is.EqualTo(slots.Count));
            Assert.That(copy.LeagueSlots.Select(x => (x.CounterPick, x.SlotNumber)), Is.EqualTo(options.LeagueSlots.Select(x => (x.CounterPick, x.SlotNumber))));
            Assert.That(copy.LeagueSlots.Select(GetCopiedSettings), Is.EqualTo(options.LeagueSlots.Select(GetCopiedSettings)));
            Assert.That(copy.LeagueSlots.Select(GetDates), Is.EqualTo(new[]
            {
                (null, null, null, null),
                (null, null, null, null),
                (new LocalDate(2027, 1, 1), new LocalDate(2027, 2, 2), new LocalDate(2027, 3, 3), new LocalDate(2027, 4, 4)),
                GetDates(slots[0]),
            }));
        }
    }

    // A conference's other leagues copy its primary league's settings for the same year.
    [TestCase(2026, 2026, "2026-08-01", "2026-08-01")]
    [TestCase(2026, 2028, "2026-08-01", "2028-08-01")]
    [TestCase(2028, 2029, "2028-02-29", "2029-02-28")]
    public void CopyForNewLeagueYear_MovesEveryDateToTheNewYear(int oldYear, int newYear, string date, string expectedDate)
    {
        var oldDate = ParseDate(date);
        var newDate = ParseDate(expectedDate);
        var options = BuildLeagueOptions([TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0,
            canBeFilledStartingOnDate: oldDate, cannotBeFilledStartingOnDate: oldDate, mustBeReleasedBeforeOrOnDate: oldDate, mustBeReleasedAfterOrOnDate: oldDate)]);

        var copy = options.CopyForNewLeagueYear(oldYear, newYear, [], []);

        Assert.That(GetDates(copy.LeagueSlots.Single()), Is.EqualTo((newDate, newDate, newDate, newDate)));
    }

    // Only an opening date can be before its season.
    [TestCase(2027, 2027, "2026-12-15")]
    [TestCase(2027, 2028, "2027-12-15")]
    [TestCase(2027, 2029, "2028-12-15")]
    public void CopyForNewLeagueYear_KeepsAPreseasonOpeningDateBeforeTheNewSeason(int oldYear, int newYear, string expectedDate)
    {
        var options = BuildLeagueOptions([TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, canBeFilledStartingOnDate: new LocalDate(2026, 12, 15))]);

        var copy = options.CopyForNewLeagueYear(oldYear, newYear, [], []);

        Assert.That(copy.LeagueSlots.Single().CanBeFilledStartingOnDate, Is.EqualTo(ParseDate(expectedDate)));
    }

    [Test]
    public void CopyForNewLeagueYear_TiesSlotsToTheNewDraftsWithTheSameNumbers()
    {
        LeagueDraft[] oldDrafts = [BuildDraft(2026, 1, "Initial Draft"), BuildDraft(2026, 2, "Summer Draft")];
        LeagueDraft[] newDrafts = [BuildDraft(2027, 2, "Summer Draft"), BuildDraft(2027, 1, "Initial Draft")];
        var options = BuildLeagueOptions([
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0),
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1, opensStartingWithDraftID: oldDrafts[0].DraftID),
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, opensStartingWithDraftID: oldDrafts[1].DraftID),
        ]);

        var copy = options.CopyForNewLeagueYear(2026, 2027, oldDrafts, newDrafts);

        Assert.That(copy.LeagueSlots.Select(x => x.OpensStartingWithDraftID), Is.EqualTo(new Guid?[] { null, newDrafts[1].DraftID, newDrafts[0].DraftID }));
    }

    [Test]
    public void CopyForNewLeagueYear_WithNoMatchingNewDraft_UntiesTheSlot()
    {
        LeagueDraft[] oldDrafts = [BuildDraft(2026, 1, "Initial Draft"), BuildDraft(2026, 2, "Summer Draft")];
        var newFirstDraft = BuildDraft(2027, 1, "Initial Draft");
        var options = BuildLeagueOptions([
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, opensStartingWithDraftID: oldDrafts[0].DraftID),
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1, opensStartingWithDraftID: oldDrafts[1].DraftID),
        ]);

        var copyWithOneDraft = options.CopyForNewLeagueYear(2026, 2027, oldDrafts, [newFirstDraft]);
        var copyWithNoDrafts = options.CopyForNewLeagueYear(2026, 2027, oldDrafts, []);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(copyWithOneDraft.LeagueSlots.Select(x => x.OpensStartingWithDraftID), Is.EqualTo(new Guid?[] { newFirstDraft.DraftID, null }));
            Assert.That(copyWithNoDrafts.LeagueSlots.Select(x => x.OpensStartingWithDraftID), Is.EqualTo(new Guid?[] { null, null }));
        }
    }

    [TestCase("Standard")]
    [TestCase("HalfBonus")]
    [TestCase("LinearPositive")]
    public void CopyForNewLeagueYear_KeepsTheLeaguesScoringSystem_WhenTheDefaultChangesIn2027(string scoringSystem)
    {
        var options = BuildLeagueOptions(BuildRegularSlots(2), ScoringSystem.GetScoringSystem(scoringSystem));

        var copy = options.CopyForNewLeagueYear(2026, 2027, [], []);

        Assert.That(copy.ScoringSystem.Name, Is.EqualTo(scoringSystem));
    }

    private const string TooShort = "The range of dates you've chosen is too short";
    private const string OpensTooLate = "at least 28 days after its opening date";
    private const string OpensAfterMinimum = "opening date cannot be after";
    private const string ClosesAfterMaximum = "closing date cannot be after";
    private const string OpenUnderAWeek = "open for at least a week";
    private const string AfterYear = "before the end of 2027";
    private const string OutsideYear = "release dates must be within 2027";
    private const string OutsideSeason = "within the 2027 season";
    private const string ClosesBeforeYear = "Closing date must be in 2027";
    private static readonly SupportedYear _supportedYear = new SupportedYear(2027, true, true, true, new LocalDate(2026, 12, 4), false);

    // The same cases as the client's, in leagueSlots.test.ts.
    [TestCase(null, null, null, null, null)]
    [TestCase("2027-03-01", null, null, null, null)]
    [TestCase(null, "2027-03-01", null, null, null)]
    [TestCase("2027-02-26", "2027-03-05", null, null, null)]
    [TestCase("2027-02-26", "2027-03-04", null, null, OpenUnderAWeek)]
    [TestCase("2027-03-01", "2027-02-01", null, null, OpenUnderAWeek)]
    [TestCase(null, "2027-12-31", null, null, null)]
    [TestCase(null, "2028-01-01", null, null, AfterYear)]
    [TestCase("2028-01-01", null, null, null, AfterYear)]
    [TestCase(null, "2027-01-01", null, null, null)]
    [TestCase(null, "2026-12-31", null, null, ClosesBeforeYear)]
    [TestCase("2026-12-04", null, null, null, null)]
    [TestCase("2026-12-03", null, null, null, OutsideSeason)]
    [TestCase("2026-12-04", "2026-12-20", null, null, ClosesBeforeYear)]
    [TestCase("2026-12-04", "2027-01-01", null, null, null)]
    [TestCase("9999-12-31", "9999-12-31", null, null, AfterYear)]
    [TestCase(null, null, "2027-02-01", "2027-02-28", null)]
    [TestCase(null, null, "2027-02-02", "2027-02-28", TooShort)]
    [TestCase(null, null, "2027-06-01", "2027-05-01", "'Minimum Release Date' cannot be after")]
    [TestCase(null, null, "2027-06-01", "2027-06-01", TooShort)]
    [TestCase(null, null, "2027-12-04", null, null)]
    [TestCase(null, null, "2027-12-05", null, TooShort)]
    [TestCase(null, null, null, "2027-01-28", null)]
    [TestCase(null, null, null, "2027-01-27", TooShort)]
    [TestCase(null, null, "2027-01-01", "2027-12-31", null)]
    [TestCase(null, null, "2026-12-31", null, OutsideYear)]
    [TestCase(null, null, "2028-01-01", null, OutsideYear)]
    [TestCase(null, null, null, "2026-12-31", OutsideYear)]
    [TestCase(null, null, null, "2028-01-01", OutsideYear)]
    [TestCase("2027-10-01", null, "2027-10-01", null, null)]
    [TestCase("2027-10-02", null, "2027-10-01", null, OpensAfterMinimum)]
    [TestCase("2027-06-03", null, null, "2027-06-30", null)]
    [TestCase("2027-06-04", null, null, "2027-06-30", OpensTooLate)]
    [TestCase("2027-06-10", null, "2027-06-10", "2027-06-30", TooShort)]
    [TestCase(null, "2027-07-01", null, "2027-06-30", null)]
    [TestCase(null, "2027-07-02", null, "2027-06-30", ClosesAfterMaximum)]
    [TestCase(null, "2027-03-01", "2027-07-01", "2027-09-30", null)]
    public void Validate_ChecksASlotsDates(string? opening, string? closing, string? minimumRelease, string? maximumRelease, string? expectedError)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0,
            canBeFilledStartingOnDate: ParseDate(opening), cannotBeFilledStartingOnDate: ParseDate(closing),
            mustBeReleasedAfterOrOnDate: ParseDate(minimumRelease), mustBeReleasedBeforeOrOnDate: ParseDate(maximumRelease));

        AssertValidation(slot, expectedError);
    }

    [TestCase(null, null, null)]
    [TestCase("2027-03-01", null, "tied to a draft")]
    [TestCase(null, "2027-08-01", "tied to a draft")]
    public void Validate_RefusesASlotWithBothADraftAndDates(string? opening, string? closing, string? expectedError)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, opensStartingWithDraftID: Guid.NewGuid(),
            canBeFilledStartingOnDate: ParseDate(opening), cannotBeFilledStartingOnDate: ParseDate(closing));

        AssertValidation(slot, expectedError);
    }

    [TestCase(true, "Announced", "ANN", "10 points if it is announced", true)]
    [TestCase(true, null, "ANN", "10 points if it is announced", false)]
    [TestCase(true, "Announced", " ", "10 points if it is announced", false)]
    [TestCase(true, "Announced", "ANN", null, false)]
    [TestCase(false, null, null, null, true)]
    public void Validate_RequiresASlotWithCustomScoresToExplainItself(bool usesCustomScores, string? name, string? shortName, string? description, bool valid)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, name,
            slotShortName: shortName, slotDescription: description, usesCustomScores: usesCustomScores);

        AssertValidation(slot, valid ? null : "custom scoring rules");
    }

    [TestCase(null, true)]
    [TestCase("12ab34", true)]
    [TestCase("12AB34", true)]
    [TestCase("", false)]
    [TestCase("#12ab3", false)]
    [TestCase("#12ab34", false)]
    [TestCase("12ab3", false)]
    [TestCase("12ab3g", false)]
    [TestCase("12ab3\n", false)]
    public void Validate_RequiresASlotsColorToBeSixHexDigits(string? color, bool valid)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, slotColor: color);

        AssertValidation(slot, valid ? null : color);
    }

    [Test]
    public void Validate_RefusesATagBothRequiredAndBanned()
    {
        AssertValidation(TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, null, [_newGame], [_remake]), null);
        AssertValidation(TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, null, [_newGame, _remake], [_remake]), "both requires and bans");
    }

    [Test]
    public void GetSearchableSlots_ReturnsOneSlotForEachKind()
    {
        var customScores = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, usesCustomScores: true);
        var regular = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1);
        var secondRegular = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2);
        var newGameOrRemake = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 3, requiredTags: [_newGame, _remake]);
        var remakeOrNewGame = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 4, requiredTags: [_remake, _newGame]);
        var noRemakes = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 5, bannedTags: [_remake]);
        var fourthQuarter = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 6, mustBeReleasedAfterOrOnDate: new LocalDate(2026, 10, 1));
        var customScoresRemake = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 7, requiredTags: [_remake], usesCustomScores: true);
        var counterPick = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 0, requiredTags: [_newGame]);
        var options = BuildLeagueOptions([customScores, regular, secondRegular, newGameOrRemake, remakeOrNewGame, noRemakes, fourthQuarter, customScoresRemake, counterPick]);

        Assert.That(options.GetSearchableSlots(), Is.EqualTo(new[] { regular, newGameOrRemake, noRemakes, fourthQuarter, customScoresRemake }));
    }

    private static void AssertValidation(LeagueSlot slot, string? expectedError)
    {
        var result = BuildLeagueOptions([slot]).Validate(_supportedYear);

        Assert.That(result.IsFailure ? result.Error : null, expectedError is null ? Is.Null : Does.Contain(expectedError));
    }

    private static LocalDate? ParseDate(string? date) => date is null ? null : LocalDatePattern.Iso.Parse(date).Value;

    // Everything a copied or renumbered slot keeps. Its ID, number, draft tie and dates are checked separately.
    private static object GetCopiedSettings(LeagueSlot slot)
    {
        return (slot.SlotName, slot.SlotShortName, slot.SlotDescription, slot.SlotColor, slot.UsesCustomScores,
            RequiredTags: string.Join(",", slot.RequiredTags.Select(x => x.Name)), BannedTags: string.Join(",", slot.BannedTags.Select(x => x.Name)));
    }

    private static (LocalDate?, LocalDate?, LocalDate?, LocalDate?) GetDates(LeagueSlot slot)
    {
        return (slot.CanBeFilledStartingOnDate, slot.CannotBeFilledStartingOnDate, slot.MustBeReleasedBeforeOrOnDate, slot.MustBeReleasedAfterOrOnDate);
    }

    private static LeagueSlot BuildSlotWithEverySetting(int slotNumber, Guid? opensStartingWithDraftID)
    {
        return TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, slotNumber, "Indie Darling", [_newGame], [_remake],
            "IND", "A small game with a big heart", "aabbcc", true, opensStartingWithDraftID,
            new LocalDate(2026, 1, 1), new LocalDate(2026, 2, 2), new LocalDate(2026, 3, 3), new LocalDate(2026, 4, 4));
    }

    private static LeagueDraft BuildDraft(int year, int draftNumber, string name)
    {
        return new LeagueDraft(Guid.NewGuid(), new LeagueYearKey(Guid.NewGuid(), year), draftNumber, name, null, 5, 1, false,
            DraftOrderMode.Snake, DraftOrderMode.Snake, false, PlayStatus.NotStartedDraft, [], null);
    }

    private static List<LeagueSlot> BuildRegularSlots(int count)
    {
        return Enumerable.Range(0, count).Select(x => TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, x, null, [])).ToList();
    }

    private static CreateLeagueDraftParameters BuildParameters(IReadOnlyList<LeagueSlot> additionalStandardGameSlots, IReadOnlyList<LeagueSlot> additionalCounterPickSlots)
    {
        return new CreateLeagueDraftParameters(new LeagueYearKey(Guid.NewGuid(), 2026), "Second Draft", null, 0, 0, false, DraftOrderMode.Snake, DraftOrderMode.Snake, additionalStandardGameSlots, additionalCounterPickSlots);
    }

    private static MasterGameTag BuildTag(string name, string readableName)
    {
        return new MasterGameTag(name, readableName, name, new MasterGameTagType("RemakeLevel"), false, false, "", [], "");
    }

    private static LeagueOptions BuildLeagueOptions(IReadOnlyList<LeagueSlot> slots, ScoringSystem? scoringSystem = null)
    {
        return new LeagueOptions(
            5, 1, 0,
            false, false, false, false,
            0, false,
            [], slots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks,
            scoringSystem ?? ScoringSystem.GetDefaultScoringSystem(2026),
            TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints,
            ReleaseSystem.MustBeReleased,
            IneligibleGameSystem.CaseByCase,
            new AnnualDate(12, 1),
            null,
            false);
    }
}
