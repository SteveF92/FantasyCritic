using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class LeagueSlotDifferenceFunctionsTests
{
    private static readonly MasterGameTag _newGame = BuildTag("NewGame", "New Game");
    private static readonly MasterGameTag _remake = BuildTag("Remake", "Remake");
    private static readonly MasterGameTag _remaster = BuildTag("Remaster", "Remaster");
    private static readonly LeagueYearKey _leagueYearKey = new LeagueYearKey(Guid.NewGuid(), 2026);
    private static readonly LeagueDraft _firstDraft = BuildDraft(1, "Initial Draft");
    private static readonly LeagueDraft _summerDraft = BuildDraft(2, "Summer Draft");
    private static readonly LocalDate _march = new LocalDate(2026, 3, 1);
    private static readonly LocalDate _june = new LocalDate(2026, 6, 15);

    [Test]
    public void GetSlotDifferences_WhenNothingChanged_ReturnsEmpty()
    {
        var slots = BuildRegularSlots(4);
        var copies = slots.Select(x => TestSlotCreationUtilities.BuildSlot(x.LeagueSlotID, x.CounterPick, x.SlotNumber, x.SlotName, x.RequiredTags)).ToList();

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences(slots, copies, []);

        Assert.That(differences, Is.Empty);
    }

    [Test]
    public void GetSlotDifferences_WhenTagsReordered_ReturnsEmpty()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, null, [_remake, _remaster]);
        var reordered = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, null, [_remaster, _remake]);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [reordered], []);

        Assert.That(differences, Is.Empty);
    }

    [Test]
    public void GetSlotDifferences_WhenOnlyTagsChange_ReportsTheSlot()
    {
        var slots = BuildRegularSlots(3);
        slots[2] = TestSlotCreationUtilities.BuildSlot(slots[2].LeagueSlotID, false, 2, null, [_newGame]);
        var edited = slots.ToList();
        edited[2] = TestSlotCreationUtilities.BuildSlot(slots[2].LeagueSlotID, false, 2, null, [_remake, _newGame]);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences(slots, edited, []);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 3 required tags changed from 'New Game' to 'New Game' or 'Remake'." }));
    }

    [Test]
    public void GetSlotDifferences_WhenOnlyNameChanges_ReportsTheSlot()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, null, []);
        var renamed = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, "Indie Darling", []);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [renamed], []);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 1 name changed from none to 'Indie Darling'." }));
    }

    [Test]
    public void GetSlotDifferences_WhenSlotsAddedAndRemoved_NamesThemWithTheirRequirements()
    {
        var slots = BuildRegularSlots(2);
        slots.Add(TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, null, [_remake]));
        var counterPick = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 0, null, []);
        var added = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, null, [_remake, _remaster]);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences(slots, [slots[0], slots[1], added, counterPick], []);

        Assert.That(differences, Is.EqualTo(new[]
        {
            "Slot 3 removed (requiring 'Remake').",
            "Slot 3 added (requiring 'Remake' or 'Remaster').",
            "Counter Pick Slot 1 added.",
        }));
    }

    [Test]
    public void GetSlotDifferences_WhenEarlierSlotRemoved_DoesNotReportTheRenumberingAsMoves()
    {
        // Removing slot 2 of 4 shifts slots 3 and 4 down one. Only the removal and the real tag edit are reported,
        // and the edited slot says what number it had.
        var slots = BuildRegularSlots(3);
        slots.Add(TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 3, null, [_newGame]));
        var edited = new List<LeagueSlot>
        {
            slots[0],
            TestSlotCreationUtilities.BuildSlot(slots[2].LeagueSlotID, false, 1, null, []),
            TestSlotCreationUtilities.BuildSlot(slots[3].LeagueSlotID, false, 2, null, [_remake]),
        };

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences(slots, edited, []);

        Assert.That(differences, Is.EqualTo(new[]
        {
            "Slot 2 removed.",
            "Slot 3 (was slot 4) required tags changed from 'New Game' to 'Remake'.",
        }));
    }

    [Test]
    public void GetSlotDifferences_WhenSlotsSwapped_ReportsBothMoves()
    {
        var slots = BuildRegularSlots(3);
        var edited = new List<LeagueSlot>
        {
            slots[0],
            TestSlotCreationUtilities.BuildSlot(slots[1].LeagueSlotID, false, 2, null, []),
            TestSlotCreationUtilities.BuildSlot(slots[2].LeagueSlotID, false, 1, null, []),
        };

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences(slots, edited, []);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 3 moved to slot 2.", "Slot 2 moved to slot 3." }));
    }

    [Test]
    public void GetSlotDifferences_WhenSlotChangesKind_ReportsRemovedAndAdded()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, null, []);
        var counterPick = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, true, 0, null, []);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [counterPick], []);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 1 removed.", "Counter Pick Slot 1 added." }));
    }

    [Test]
    public void GetDifferences_WhenOnlySlotTagsChange_HasChanges()
    {
        var slots = BuildRegularSlots(3);
        var existingOptions = BuildLeagueOptions(slots);
        var edited = slots.ToList();
        edited[2] = TestSlotCreationUtilities.BuildSlot(slots[2].LeagueSlotID, false, 2, null, [_newGame]);
        var newOptions = BuildLeagueOptions(edited);

        var differences = newOptions.GetDifferences(existingOptions, []);

        Assert.That(differences.Differences, Is.EqualTo(new[] { "Slot 3 required tags changed from none to 'New Game'." }));
    }

    [Test]
    public void GetSlotDifferences_WhenOnlyBannedTagsChange_ReportsTheSlot()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, bannedTags: [_remake]);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, bannedTags: [_remaster, _remake]);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], []);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 1 banned tags changed from 'Remake' to 'Remake' and 'Remaster'." }));
    }

    [Test]
    public void GetSlotDifferences_WhenBannedTagsReordered_ReturnsEmpty()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, bannedTags: [_remake, _remaster]);
        var reordered = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, bannedTags: [_remaster, _remake]);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [reordered], []);

        Assert.That(differences, Is.Empty);
    }

    [Test]
    public void GetSlotDifferences_WhenATagGoesFromRequiredToBanned_ReportsBothChanges()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, requiredTags: [_remake]);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, bannedTags: [_remake]);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], []);

        Assert.That(differences, Is.EqualTo(new[]
        {
            "Slot 1 required tags changed from 'Remake' to none.",
            "Slot 1 banned tags changed from none to 'Remake'.",
        }));
    }

    [TestCase(null, "IND", "Slot 1 short name changed from none to 'IND'.")]
    [TestCase("IND", "INDIE", "Slot 1 short name changed from 'IND' to 'INDIE'.")]
    [TestCase("IND", null, "Slot 1 short name changed from 'IND' to none.")]
    public void GetSlotDifferences_WhenOnlyShortNameChanges_ReportsTheSlot(string? existingShortName, string? newShortName, string expected)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, slotShortName: existingShortName);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, slotShortName: newShortName);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], []);

        Assert.That(differences, Is.EqualTo(new[] { expected }));
    }

    [TestCase(null, "A small game", "Slot 1 description changed from none to 'A small game'.")]
    [TestCase("A small game", "A big game", "Slot 1 description changed from 'A small game' to 'A big game'.")]
    [TestCase("A small game", null, "Slot 1 description changed from 'A small game' to none.")]
    public void GetSlotDifferences_WhenOnlyDescriptionChanges_ReportsTheSlot(string? existingDescription, string? newDescription, string expected)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, slotDescription: existingDescription);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, slotDescription: newDescription);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], []);

        Assert.That(differences, Is.EqualTo(new[] { expected }));
    }

    [TestCase(null, "aabbcc", "Slot 1 color changed from none to 'aabbcc'.")]
    [TestCase("aabbcc", "112233", "Slot 1 color changed from 'aabbcc' to '112233'.")]
    [TestCase("aabbcc", null, "Slot 1 color changed from 'aabbcc' to none.")]
    public void GetSlotDifferences_WhenOnlyColorChanges_ReportsTheSlot(string? existingColor, string? newColor, string expected)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, slotColor: existingColor);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, slotColor: newColor);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], []);

        Assert.That(differences, Is.EqualTo(new[] { expected }));
    }

    [TestCase(true, "Slot 1 set to only use custom scores.")]
    [TestCase(false, "Slot 1 set to not only use custom scores.")]
    public void GetSlotDifferences_WhenOnlyCustomScoresChanges_ReportsTheSlot(bool usesCustomScores, string expected)
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, usesCustomScores: !usesCustomScores);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, usesCustomScores: usesCustomScores);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], []);

        Assert.That(differences, Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void GetSlotDifferences_WhenTiedToADraft_NamesTheDraft()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, opensStartingWithDraftID: _summerDraft.DraftID);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], [_firstDraft, _summerDraft]);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 1 tied to draft #2 (Summer Draft)." }));
    }

    [Test]
    public void GetSlotDifferences_WhenTiedToADifferentDraft_NamesTheNewDraft()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, opensStartingWithDraftID: _summerDraft.DraftID);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0, opensStartingWithDraftID: _firstDraft.DraftID);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], [_firstDraft, _summerDraft]);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 1 tied to draft #1 (Initial Draft)." }));
    }

    [Test]
    public void GetSlotDifferences_WhenUntiedFromItsDraft_ReportsTheSlot()
    {
        var slot = TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0, opensStartingWithDraftID: _summerDraft.DraftID);
        var edited = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, 0);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [edited], [_firstDraft, _summerDraft]);

        Assert.That(differences, Is.EqualTo(new[] { "Slot 1 unlinked from any draft." }));
    }

    private static IEnumerable<TestCaseData> DateSettings()
    {
        yield return new TestCaseData((Func<Guid, LocalDate?, LeagueSlot>)((slotID, date) => TestSlotCreationUtilities.BuildSlot(slotID, false, 0, canBeFilledStartingOnDate: date)),
            "Can be Filled Starting on Date").SetArgDisplayNames("CanBeFilledStartingOnDate");
        yield return new TestCaseData((Func<Guid, LocalDate?, LeagueSlot>)((slotID, date) => TestSlotCreationUtilities.BuildSlot(slotID, false, 0, cannotBeFilledStartingOnDate: date)),
            "Cannot be Filled Starting on Date").SetArgDisplayNames("CannotBeFilledStartingOnDate");
        yield return new TestCaseData((Func<Guid, LocalDate?, LeagueSlot>)((slotID, date) => TestSlotCreationUtilities.BuildSlot(slotID, false, 0, mustBeReleasedBeforeOrOnDate: date)),
            "Must be Released Before or on Date").SetArgDisplayNames("MustBeReleasedBeforeOrOnDate");
        yield return new TestCaseData((Func<Guid, LocalDate?, LeagueSlot>)((slotID, date) => TestSlotCreationUtilities.BuildSlot(slotID, false, 0, mustBeReleasedAfterOrOnDate: date)),
            "Must be Released After or on Date").SetArgDisplayNames("MustBeReleasedAfterOrOnDate");
    }

    [TestCaseSource(nameof(DateSettings))]
    public void GetSlotDifferences_WhenOnlyADateChanges_ReportsTheSlot(Func<Guid, LocalDate?, LeagueSlot> buildSlot, string settingName)
    {
        var slotID = Guid.NewGuid();

        var added = LeagueSlotDifferenceFunctions.GetSlotDifferences([buildSlot(slotID, null)], [buildSlot(slotID, _march)], []);
        var moved = LeagueSlotDifferenceFunctions.GetSlotDifferences([buildSlot(slotID, _march)], [buildSlot(slotID, _june)], []);
        var removed = LeagueSlotDifferenceFunctions.GetSlotDifferences([buildSlot(slotID, _june)], [buildSlot(slotID, null)], []);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(added, Is.EqualTo(new[] { $"Slot 1 '{settingName}' changed from none to '2026-03-01'." }));
            Assert.That(moved, Is.EqualTo(new[] { $"Slot 1 '{settingName}' changed from '2026-03-01' to '2026-06-15'." }));
            Assert.That(removed, Is.EqualTo(new[] { $"Slot 1 '{settingName}' changed from '2026-06-15' to none." }));
        }
    }

    [Test]
    public void GetSlotDifferences_WhenASlotWithEverySettingIsUnchanged_ReturnsEmpty()
    {
        var slot = BuildSlotWithEverySetting(Guid.NewGuid());
        var copy = BuildSlotWithEverySetting(slot.LeagueSlotID);

        var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [copy], [_firstDraft, _summerDraft]);

        Assert.That(differences, Is.Empty);
    }

    [Test]
    public void GetSlotDifferences_WhenASlotWithEverySettingIsAddedOrRemoved_ListsThemAll()
    {
        const string settings = "(named 'Indie Darling', with short name 'IND', with description 'A small game', with color 'aabbcc', using only custom scores, " +
            "tied to draft #2 (Summer Draft), " +
            "with 'Can be Filled Starting on Date' of '2026-03-01', with 'Cannot be Filled Starting on Date' of '2026-06-15', " +
            "with 'Must be Released Before or on Date' of '2026-06-15', with 'Must be Released After or on Date' of '2026-03-01', " +
            "requiring 'New Game', banning 'Remake' and 'Remaster')";
        var slot = BuildSlotWithEverySetting(Guid.NewGuid());

        var added = LeagueSlotDifferenceFunctions.GetSlotDifferences([], [slot], [_firstDraft, _summerDraft]);
        var removed = LeagueSlotDifferenceFunctions.GetSlotDifferences([slot], [], [_firstDraft, _summerDraft]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(added, Is.EqualTo(new[] { $"Slot 1 added {settings}." }));
            Assert.That(removed, Is.EqualTo(new[] { $"Slot 1 removed {settings}." }));
        }
    }

    // Edit League only saves slots when there is a difference, so a setting missing here would be lost without an error.
    [Test]
    public void GetSlotDifferences_ReportsAChangeToEverySetting()
    {
        var slotID = Guid.NewGuid();
        var plainSlot = TestSlotCreationUtilities.BuildSlot(slotID, false, 0);
        var editsBySetting = new Dictionary<string, LeagueSlot>
        {
            [nameof(LeagueSlot.SlotNumber)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 1),
            [nameof(LeagueSlot.SlotName)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, slotName: "Indie Darling"),
            [nameof(LeagueSlot.SlotShortName)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, slotShortName: "IND"),
            [nameof(LeagueSlot.SlotDescription)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, slotDescription: "A small game"),
            [nameof(LeagueSlot.SlotColor)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, slotColor: "aabbcc"),
            [nameof(LeagueSlot.UsesCustomScores)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, usesCustomScores: true),
            [nameof(LeagueSlot.OpensStartingWithDraftID)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, opensStartingWithDraftID: _summerDraft.DraftID),
            [nameof(LeagueSlot.CanBeFilledStartingOnDate)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, canBeFilledStartingOnDate: _march),
            [nameof(LeagueSlot.CannotBeFilledStartingOnDate)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, cannotBeFilledStartingOnDate: _march),
            [nameof(LeagueSlot.MustBeReleasedBeforeOrOnDate)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, mustBeReleasedBeforeOrOnDate: _march),
            [nameof(LeagueSlot.MustBeReleasedAfterOrOnDate)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, mustBeReleasedAfterOrOnDate: _march),
            [nameof(LeagueSlot.RequiredTags)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, requiredTags: [_remake]),
            [nameof(LeagueSlot.BannedTags)] = TestSlotCreationUtilities.BuildSlot(slotID, false, 0, bannedTags: [_remake]),
        };
        //The rest only group settings that are already listed above, or are worked out from them.
        string[] notSettings = [nameof(LeagueSlot.LeagueSlotID), nameof(LeagueSlot.CounterPick), nameof(LeagueSlot.IsSpecial),
            nameof(LeagueSlot.LimitsWhenItCanBeFilled), nameof(LeagueSlot.Requirements), nameof(LeagueSlot.LeagueTags)];
        var settings = typeof(LeagueSlot).GetProperties().Select(x => x.Name).Except(notSettings);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(editsBySetting.Keys, Is.EquivalentTo(settings), "Every LeagueSlot setting needs an edit in this test.");
            foreach (var (setting, edited) in editsBySetting)
            {
                var differences = LeagueSlotDifferenceFunctions.GetSlotDifferences([plainSlot], [edited], [_firstDraft, _summerDraft]);
                Assert.That(differences, Has.Count.EqualTo(1), $"A change to only {setting} should be one difference.");
            }
        }
    }

    [Test]
    public void GetDifferences_WhenOnlyADraftTieChanges_HasChanges()
    {
        var slots = BuildRegularSlots(2);
        var edited = slots.ToList();
        edited[1] = TestSlotCreationUtilities.BuildSlot(slots[1].LeagueSlotID, false, 1, opensStartingWithDraftID: _summerDraft.DraftID);

        var differences = BuildLeagueOptions(edited).GetDifferences(BuildLeagueOptions(slots), [_firstDraft, _summerDraft]);

        Assert.That(differences.Differences, Is.EqualTo(new[] { "Slot 2 tied to draft #2 (Summer Draft)." }));
    }

    private static LeagueSlot BuildSlotWithEverySetting(Guid slotID)
    {
        return TestSlotCreationUtilities.BuildSlot(slotID, false, 0, "Indie Darling", [_newGame], [_remake, _remaster],
            "IND", "A small game", "aabbcc", true, _summerDraft.DraftID, _march, _june, _june, _march);
    }

    private static LeagueDraft BuildDraft(int draftNumber, string name)
    {
        return new LeagueDraft(Guid.NewGuid(), _leagueYearKey, draftNumber, name, null, 5, 1, false,
            DraftOrderMode.Snake, DraftOrderMode.Snake, false, PlayStatus.NotStartedDraft, [], null);
    }

    private static List<LeagueSlot> BuildRegularSlots(int count)
    {
        return Enumerable.Range(0, count).Select(x => TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, x, null, [])).ToList();
    }

    private static MasterGameTag BuildTag(string name, string readableName)
    {
        return new MasterGameTag(name, readableName, name, new MasterGameTagType("RemakeLevel"), false, false, "", [], "");
    }

    private static LeagueOptions BuildLeagueOptions(IReadOnlyList<LeagueSlot> slots)
    {
        return new LeagueOptions(
            5, 1, 0,
            false, false, false, false,
            0, false,
            [], slots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks,
            ScoringSystem.GetDefaultScoringSystem(2026),
            TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints,
            ReleaseSystem.MustBeReleased,
            IneligibleGameSystem.CaseByCase,
            new AnnualDate(12, 1),
            null,
            false);
    }
}
