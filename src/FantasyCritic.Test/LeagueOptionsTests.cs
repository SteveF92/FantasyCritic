using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Requests;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using NodaTime;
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
        }
    }

    [Test]
    public void CopyForNewLeagueYear_GivesEverySlotANewID_AndKeepsTheRestOfTheSlot()
    {
        List<LeagueSlot> slots =
        [
            .. BuildRegularSlots(2),
            BuildSlotWithEverySetting(2, null),
            TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 0),
        ];
        var options = BuildLeagueOptions(slots);

        var copy = options.CopyForNewLeagueYear(2027, [], []);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(copy.LeagueSlots.Select(x => x.LeagueSlotID).Intersect(slots.Select(x => x.LeagueSlotID)), Is.Empty);
            Assert.That(copy.LeagueSlots.Select(x => x.LeagueSlotID).Distinct().Count(), Is.EqualTo(slots.Count));
            Assert.That(copy.LeagueSlots.Select(x => (x.CounterPick, x.SlotNumber)), Is.EqualTo(options.LeagueSlots.Select(x => (x.CounterPick, x.SlotNumber))));
            Assert.That(copy.LeagueSlots.Select(GetCopiedSettings), Is.EqualTo(options.LeagueSlots.Select(GetCopiedSettings)));
        }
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

        var copy = options.CopyForNewLeagueYear(2027, oldDrafts, newDrafts);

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

        var copyWithOneDraft = options.CopyForNewLeagueYear(2027, oldDrafts, [newFirstDraft]);
        var copyWithNoDrafts = options.CopyForNewLeagueYear(2027, oldDrafts, []);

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

        var copy = options.CopyForNewLeagueYear(2027, [], []);

        Assert.That(copy.ScoringSystem.Name, Is.EqualTo(scoringSystem));
    }

    // Everything a copied or renumbered slot keeps. Its ID, number and draft tie are checked separately.
    private static object GetCopiedSettings(LeagueSlot slot)
    {
        return (slot.SlotName, slot.SlotShortName, slot.SlotDescription, slot.SlotColor, slot.UsesCustomScores,
            slot.CanBeFilledStartingOnDate, slot.CannotBeFilledStartingOnDate, slot.MustBeReleasedBeforeOrOnDate, slot.MustBeReleasedAfterOrOnDate,
            RequiredTags: string.Join(",", slot.RequiredTags.Select(x => x.Name)), BannedTags: string.Join(",", slot.BannedTags.Select(x => x.Name)));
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
