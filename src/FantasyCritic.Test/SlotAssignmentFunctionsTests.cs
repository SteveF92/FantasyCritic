using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.FakeRepo.TestUtilities;
using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Lib.Identity;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class SlotAssignmentFunctionsTests
{
    // ── No-op cases ──────────────────────────────────────────────────────────

    [Test]
    public void GetNewSlotAssignments_WhenStandardGamesUnchanged_ReturnsEmpty()
    {
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 2, filledStandardSlotNumbers: [0, 1, 6, 7]);
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 8, specialSlotCount: 2);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        Assert.That(assignments, Is.Empty);
    }

    [Test]
    public void GetNewSlotAssignments_WhenNewSpecialSlotsEqualNewStandardGames_ReturnsEmpty()
    {
        // Adding 2 std + 2 special: new special slots occupy the same absolute indices as
        // the old ones, so existing games do not need to move (shift = 0).
        // Before: 8 std, 2 special → special at indices 6, 7
        // After:  10 std, 4 special → special at indices 6, 7, 8, 9 (positions 0+1 still land at 6+7)
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 2, filledStandardSlotNumbers: [0, 1, 2, 3, 4, 5, 6, 7]);
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 10, specialSlotCount: 4);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        Assert.That(assignments, Is.Empty);
    }

    // ── Normal-slot compaction ────────────────────────────────────────────────

    [Test]
    public void GetNewSlotAssignments_WhenStandardGamesExpand_KeepsNormalSlotsCompacted()
    {
        // Before: 8 std, 2 special (special at 6, 7). After: 13 std, 2 special (special at 11, 12).
        // Normal games (slots 0-5) should remain at 0-5.
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 2, filledStandardSlotNumbers: [0, 1, 2, 3, 4, 5, 6, 7]);
        var publisher = leagueYear.Publishers.Single();
        var normalGames = publisher.PublisherGames.Where(g => GetSlotNumber(leagueYear.Options, g) is >= 0 and <= 5).ToList();
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 13, specialSlotCount: 2);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        Assert.Multiple(() =>
        {
            foreach (var (expectedSlot, game) in normalGames.Select((g, i) => (i, g)))
            {
                Assert.That(GetResultingSlot(game, assignments, newOptions)?.SlotNumber, Is.EqualTo(expectedSlot),
                    $"Normal game originally in slot {GetSlotNumber(leagueYear.Options, game)} should compact to {expectedSlot}.");
            }
        });
    }

    // ── Special-slot shifting ─────────────────────────────────────────────────

    [Test]
    public void GetNewSlotAssignments_WhenStandardGamesExpandWithNoNewSpecialSlots_ShiftsSpecialSlotGamesByFullDelta()
    {
        // Before: 8 std, 2 special (special at 6, 7). After: 13 std, 2 special (special at 11, 12).
        // shift = (13-8) - (2-2) = 5.  Games at 6→11 and 7→12.
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 2, filledStandardSlotNumbers: [0, 1, 2, 3, 4, 5, 6, 7]);
        var publisher = leagueYear.Publishers.Single();
        var specialGames = publisher.PublisherGames.Where(g => GetSlotNumber(leagueYear.Options, g) is 6 or 7).ToList();
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 13, specialSlotCount: 2);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        Assert.Multiple(() =>
        {
            Assert.That(GetResultingSlot(specialGames.Single(g => GetSlotNumber(leagueYear.Options, g) == 6), assignments, newOptions)?.SlotNumber, Is.EqualTo(11));
            Assert.That(GetResultingSlot(specialGames.Single(g => GetSlotNumber(leagueYear.Options, g) == 7), assignments, newOptions)?.SlotNumber, Is.EqualTo(12));
        });
    }

    [Test]
    public void GetNewSlotAssignments_WhenExpandingWithNewSpecialSlots_ExistingSpecialSlotsShiftByReducedAmount()
    {
        // Before: 8 std, 2 special (special at 6, 7).
        // After:  13 std, 4 special (special at 9, 10, 11, 12).
        // Existing special slots keep positions 0+1 → new absolute indices 9, 10.
        // shift = (13-8) - (4-2) = 3.  Games at 6→9 and 7→10.
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 2, filledStandardSlotNumbers: [0, 1, 2, 3, 4, 5, 6, 7]);
        var publisher = leagueYear.Publishers.Single();
        var specialGames = publisher.PublisherGames.Where(g => GetSlotNumber(leagueYear.Options, g) is 6 or 7).ToList();
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 13, specialSlotCount: 4);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        Assert.Multiple(() =>
        {
            Assert.That(GetResultingSlot(specialGames.Single(g => GetSlotNumber(leagueYear.Options, g) == 6), assignments, newOptions)?.SlotNumber, Is.EqualTo(9));
            Assert.That(GetResultingSlot(specialGames.Single(g => GetSlotNumber(leagueYear.Options, g) == 7), assignments, newOptions)?.SlotNumber, Is.EqualTo(10));
        });
    }

    [Test]
    public void GetNewSlotAssignments_WhenExpandingWithNewSpecialSlots_NormalSlotsRemainsCompacted()
    {
        // Same expansion as above: normal games (slots 0-5) should still compact to 0-5.
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 2, filledStandardSlotNumbers: [0, 1, 2, 3, 4, 5, 6, 7]);
        var publisher = leagueYear.Publishers.Single();
        var normalGames = publisher.PublisherGames.Where(g => GetSlotNumber(leagueYear.Options, g) is >= 0 and <= 5).ToList();
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 13, specialSlotCount: 4);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        Assert.Multiple(() =>
        {
            foreach (var (expectedSlot, game) in normalGames.Select((g, i) => (i, g)))
            {
                Assert.That(GetResultingSlot(game, assignments, newOptions)?.SlotNumber, Is.EqualTo(expectedSlot),
                    $"Normal game in slot {GetSlotNumber(leagueYear.Options, game)} should stay at {expectedSlot} after expansion with new special slots.");
            }
        });
    }

    // ── Shrinking standard games ──────────────────────────────────────────────

    [Test]
    public void GetNewSlotAssignments_WhenShrinkingRemovesFilledSlots_DisplacedGamesFillOpenSlots()
    {
        // 10 std, 2 special (special at 8, 9). Normal slots 0-3 and 6-7 and both special slots filled (8 games).
        // Shrink to 8 std, 2 special (special at 6, 7).
        // Normal slots 6 and 7 are removed: their games move to the open normal slots 4, 5.
        // The special slots survive: their games (slots 8, 9) stay in them, now numbered 6, 7.
        var leagueYear = BuildLeagueYear(standardGames: 10, specialSlotCount: 2, filledStandardSlotNumbers: [0, 1, 2, 3, 6, 7, 8, 9]);
        var gamesBySlot = leagueYear.Publishers.Single().PublisherGames.ToDictionary(g => GetSlotNumber(leagueYear.Options, g));
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 8, specialSlotCount: 2);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        var expectedNewSlotByOldSlot = new Dictionary<int, int> { [0] = 0, [1] = 1, [2] = 2, [3] = 3, [6] = 4, [7] = 5, [8] = 6, [9] = 7 };
        Assert.Multiple(() =>
        {
            foreach (var (oldSlot, newSlot) in expectedNewSlotByOldSlot)
            {
                Assert.That(GetResultingSlot(gamesBySlot[oldSlot], assignments, newOptions)?.SlotNumber, Is.EqualTo(newSlot),
                    $"Game in slot {oldSlot} should move to slot {newSlot}.");
            }
        });
    }

    // ── Removing special slots ────────────────────────────────────────────────

    [Test]
    public void GetNewSlotAssignments_WhenRemovingSpecialSlots_KeepsEveryGameInsideStandardGames()
    {
        // 8 std, 4 special (special at 4, 5, 6, 7). All 8 slots filled.
        // Remove 2 special slots: 8 std, 2 special (special at 6, 7).
        // shift = (8-8)-(2-4) = +2, so the games in special slots 6 and 7 would move to 8 and 9.
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 4, filledStandardSlotNumbers: [0, 1, 2, 3, 4, 5, 6, 7]);
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 8, specialSlotCount: 2);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        AssertEveryGameIsInARealSlot(leagueYear, assignments, newOptions);
    }

    [Test]
    public void GetNewSlotAssignments_WhenRemovingSpecialSlots_KeptSpecialSlotGamesStayAndRemovedOnesJoinNormalSlots()
    {
        // 8 std, 4 special (special at 4, 5, 6, 7). Normal slots 0-1 and all special slots filled.
        // Remove 2 special slots: 8 std, 2 special (special at 6, 7).
        // Special positions 0 and 1 survive: their games (slots 4, 5) move to 6, 7.
        // Special positions 2 and 3 are removed: their games (slots 6, 7) compact after the normal games, to 2, 3.
        var leagueYear = BuildLeagueYear(standardGames: 8, specialSlotCount: 4, filledStandardSlotNumbers: [0, 1, 4, 5, 6, 7]);
        var gamesBySlot = leagueYear.Publishers.Single().PublisherGames.ToDictionary(g => GetSlotNumber(leagueYear.Options, g));
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 8, specialSlotCount: 2);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        var expectedNewSlotByOldSlot = new Dictionary<int, int> { [0] = 0, [1] = 1, [4] = 6, [5] = 7, [6] = 2, [7] = 3 };
        Assert.Multiple(() =>
        {
            foreach (var (oldSlot, newSlot) in expectedNewSlotByOldSlot)
            {
                Assert.That(GetResultingSlot(gamesBySlot[oldSlot], assignments, newOptions)?.SlotNumber, Is.EqualTo(newSlot),
                    $"Game in slot {oldSlot} should move to slot {newSlot}.");
            }
        });
    }

    [Test]
    public void GetNewSlotAssignments_WhenRemovingSpecialSlotsAndStandardGamesEqually_KeepsEveryGameInsideStandardGames()
    {
        // 10 std, 4 special (special at 6, 7, 8, 9). Normal slots 0-3 and all special slots filled (8 games).
        // Remove 2 standard games and 2 special slots: 8 std, 2 special (special at 6, 7).
        // shift = (8-10)-(2-4) = 0, so nothing moves and the games in slots 8 and 9 are past the last slot.
        var leagueYear = BuildLeagueYear(standardGames: 10, specialSlotCount: 4, filledStandardSlotNumbers: [0, 1, 2, 3, 6, 7, 8, 9]);
        var newOptions = BuildEditedLeagueOptions(leagueYear.Options, standardGames: 8, specialSlotCount: 2);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, newOptions, _currentDate).Value;

        AssertEveryGameIsInARealSlot(leagueYear, assignments, newOptions);
    }

    // ── Slots that can't be filled now ────────────────────────────────────────

    private static IEnumerable<TestCaseData> SlotsThatCannotBeFilledNow()
    {
        yield return new TestCaseData(BuildSlot(1, opensStartingWithDraftID: _draftNotStartedID)).SetArgDisplayNames("WaitingForDraft");
        yield return new TestCaseData(BuildSlot(1, canBeFilledStartingOnDate: _currentDate.PlusDays(1))).SetArgDisplayNames("NotOpenYet");
        yield return new TestCaseData(BuildSlot(1, cannotBeFilledStartingOnDate: _currentDate)).SetArgDisplayNames("Closed");
    }

    [TestCaseSource(nameof(SlotsThatCannotBeFilledNow))]
    public void GetNewSlotAssignments_WhenAnotherSlotCanBeFilledNow_LeavesTheOneThatCannot(LeagueSlot unfillableSlot)
    {
        // The slot that can be filled is special and comes last, so only being fillable puts it first.
        var removedSlot = BuildSlot(0);
        var fillableSlot = BuildSlot(2, requiredTag: "NG");
        var leagueYear = BuildLeagueYear([removedSlot, unfillableSlot, fillableSlot], [0]);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, BuildLeagueOptions([unfillableSlot, fillableSlot]), _currentDate);

        Assert.That(assignments.Value.Values.Single().LeagueSlotID, Is.EqualTo(fillableSlot.LeagueSlotID));
    }

    [TestCaseSource(nameof(SlotsThatCannotBeFilledNow))]
    public void GetNewSlotAssignments_WhenNoOpenSlotCanBeFilledNow_Fails(LeagueSlot unfillableSlot)
    {
        var leagueYear = BuildLeagueYear([BuildSlot(0), unfillableSlot], [0]);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, BuildLeagueOptions([unfillableSlot]), _currentDate);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(assignments.IsFailure, Is.True);
            Assert.That(assignments.Error, Does.Contain("Publisher 1").And.Contain("Game-0"));
        }
    }

    [Test]
    public void GetNewSlotAssignments_WhenTheGameIsOnlyEligibleInASlotThatCannotBeFilledNow_Fails()
    {
        var waitingSlot = BuildSlot(1, opensStartingWithDraftID: _draftNotStartedID);
        var ineligibleSlot = BuildSlot(2, requiredTag: "RMKE");
        var leagueYear = BuildLeagueYear([BuildSlot(0), waitingSlot, ineligibleSlot], [0]);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, BuildLeagueOptions([waitingSlot, ineligibleSlot]), _currentDate);

        Assert.That(assignments.IsFailure, Is.True);
    }

    [Test]
    public void GetNewSlotAssignments_WhenTheGameIsEligibleNowhere_TakesTheSlotThatCanBeFilledNow()
    {
        var waitingSlot = BuildSlot(1, requiredTag: "RMKE", opensStartingWithDraftID: _draftNotStartedID);
        var fillableSlot = BuildSlot(2, requiredTag: "RMKE");
        var leagueYear = BuildLeagueYear([BuildSlot(0), waitingSlot, fillableSlot], [0]);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, BuildLeagueOptions([waitingSlot, fillableSlot]), _currentDate);

        Assert.That(assignments.Value.Values.Single().LeagueSlotID, Is.EqualTo(fillableSlot.LeagueSlotID));
    }

    [Test]
    public void GetNewSlotAssignments_WhenTheRemovedSlotIsEmpty_LeavesGamesInClosedSlots()
    {
        var closedSlot = BuildSlot(0, cannotBeFilledStartingOnDate: _currentDate);
        var leagueYear = BuildLeagueYear([closedSlot, BuildSlot(1)], [0]);

        var assignments = SlotAssignmentFunctions.GetNewSlotAssignments(leagueYear, BuildLeagueOptions([closedSlot]), _currentDate);

        Assert.That(assignments.Value, Is.Empty);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void AssertEveryGameIsInARealSlot(LeagueYear leagueYear, IReadOnlyDictionary<PublisherGame, LeagueSlot> assignments, LeagueOptions newOptions)
    {
        var games = leagueYear.Publishers.SelectMany(p => p.PublisherGames).Where(g => !g.CounterPick).ToList();
        var resultingSlots = games.ToDictionary(g => g, g => GetResultingSlot(g, assignments, newOptions));

        Assert.Multiple(() =>
        {
            foreach (var (game, slot) in resultingSlots)
            {
                Assert.That(slot, Is.Not.Null,
                    $"'{game.GameName}' (was slot {GetSlotNumber(leagueYear.Options, game)}) is left in a slot that the new options don't have.");
            }

            Assert.That(resultingSlots.Values, Is.Unique, "Two games ended up in the same slot.");
        });
    }

    /// <summary>
    /// A game that isn't assigned stays in its slot, which is null if the new options don't have it.
    /// </summary>
    private static LeagueSlot? GetResultingSlot(PublisherGame game, IReadOnlyDictionary<PublisherGame, LeagueSlot> assignments, LeagueOptions newOptions)
    {
        return assignments.GetValueOrDefault(game) ?? newOptions.LeagueSlotDictionary.GetValueOrDefault(game.LeagueSlotID);
    }

    private static int GetSlotNumber(LeagueOptions options, PublisherGame game)
    {
        return options.LeagueSlotDictionary[game.LeagueSlotID].SlotNumber;
    }

    private static readonly int _year = 2026;
    private static readonly LocalDate _currentDate = new LocalDate(_year, 3, 1);
    private static readonly Guid _draftNotStartedID = Guid.NewGuid();

    private static LeagueSlot BuildSlot(int slotNumber, string? requiredTag = null, Guid? opensStartingWithDraftID = null,
        LocalDate? canBeFilledStartingOnDate = null, LocalDate? cannotBeFilledStartingOnDate = null)
    {
        return TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, slotNumber,
            requiredTags: requiredTag is null ? [] : [MasterGameTagDictionary.TagDictionary[requiredTag]],
            opensStartingWithDraftID: opensStartingWithDraftID,
            canBeFilledStartingOnDate: canBeFilledStartingOnDate, cannotBeFilledStartingOnDate: cannotBeFilledStartingOnDate);
    }

    private static LeagueOptions BuildLeagueOptions(int standardGames, int specialSlotCount)
    {
        return BuildLeagueOptions(standardGames, specialSlotCount, [], []);
    }

    /// <summary>
    /// The options a settings edit to these counts gives, keeping slot IDs as D1 in docs/publisher-slot-review-notes.md
    /// proposes: regular slots match the current regular slots in order, and special position k matches the k-th
    /// current special slot. Special slots stay last.
    /// </summary>
    private static LeagueOptions BuildEditedLeagueOptions(LeagueOptions currentOptions, int standardGames, int specialSlotCount)
    {
        var regularSlotIDs = currentOptions.LeagueSlots.Where(x => !x.CounterPick && !x.RequiredTags.Any()).Select(x => x.LeagueSlotID).ToList();
        var specialSlotIDs = currentOptions.SpecialGameSlots.Select(x => x.LeagueSlotID).ToList();
        return BuildLeagueOptions(standardGames, specialSlotCount, regularSlotIDs, specialSlotIDs);
    }

    private static LeagueOptions BuildLeagueOptions(int standardGames, int specialSlotCount, IReadOnlyList<Guid> regularSlotIDs, IReadOnlyList<Guid> specialSlotIDs)
    {
        var regularSlotCount = standardGames - specialSlotCount;
        var regularSlots = Enumerable.Range(0, regularSlotCount)
            .Select(position => TestSlotCreationUtilities.BuildSlot(GetSlotID(regularSlotIDs, position), false, position, null, []));
        var specialSlots = Enumerable.Range(0, specialSlotCount)
            .Select(position => TestSlotCreationUtilities.BuildSlot(GetSlotID(specialSlotIDs, position), false, regularSlotCount + position, null,
                [MasterGameTagDictionary.TagDictionary["NG"]]));
        return BuildLeagueOptions(regularSlots.Concat(specialSlots).ToList());
    }

    private static LeagueOptions BuildLeagueOptions(IReadOnlyList<LeagueSlot> leagueSlots)
    {
        return new LeagueOptions(
            5, 1, 0,
            false, false, false, false,
            0, false,
            [], leagueSlots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks,
            ScoringSystem.GetDefaultScoringSystem(_year),
            TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints,
            ReleaseSystem.MustBeReleased,
            IneligibleGameSystem.CaseByCase,
            new AnnualDate(12, 1),
            null,
            false);
    }

    private static Guid GetSlotID(IReadOnlyList<Guid> existingSlotIDs, int position)
    {
        return position < existingSlotIDs.Count ? existingSlotIDs[position] : Guid.NewGuid();
    }

    private static LeagueYear BuildLeagueYear(int standardGames, int specialSlotCount, IReadOnlyList<int> filledStandardSlotNumbers)
    {
        return BuildLeagueYear(BuildLeagueOptions(standardGames, specialSlotCount).LeagueSlots, filledStandardSlotNumbers);
    }

    private static LeagueYear BuildLeagueYear(IReadOnlyList<LeagueSlot> leagueSlots, IReadOnlyList<int> filledStandardSlotNumbers)
    {
        var leagueID = Guid.NewGuid();
        var leagueYearKey = new LeagueYearKey(leagueID, _year);
        var draftID = Guid.NewGuid();
        var publisherID = Guid.NewGuid();

        var league = new League(leagueID, "Test League",
            new MinimalFantasyCriticUser(Guid.NewGuid(), "Manager", "manager@test.com"), null, null,
            [new MinimalLeagueYearInfo(_year, false, true)],
            true, false, false, false, 0);

        var supportedYear = new SupportedYear(_year, true, true, true, new LocalDate(_year - 1, 12, 8), false);

        var options = BuildLeagueOptions(leagueSlots);

        var publisherDraftInfo = new List<PublisherDraftInfo>
        {
            new(draftID, 1, publisherID, 1, [])
        };

        var draft = new LeagueDraft(draftID, leagueYearKey, 1, "Draft 1",
            null, options.StandardGames, 0, false, DraftOrderMode.Snake, DraftOrderMode.Snake, true, PlayStatus.DraftFinal, publisherDraftInfo, null);
        var draftNotStarted = new LeagueDraft(_draftNotStartedID, leagueYearKey, 2, "Draft 2",
            null, 1, 0, false, DraftOrderMode.Snake, DraftOrderMode.Snake, false, PlayStatus.NotStartedDraft, [], null);

        var publisherGames = filledStandardSlotNumbers
            .Select(slotNumber => CreatePublisherGame(publisherID, options.LeagueSlots.Single(x => !x.CounterPick && x.SlotNumber == slotNumber), $"Game-{slotNumber}"))
            .ToList();

        var publisher = new Publisher(
            publisherID, leagueYearKey,
            FantasyCriticUser.GetFakeUser(),
            "Publisher 1", null, null,
            publisherDraftInfo,
            publisherGames, [],
            100, 0, 0, 0, 0,
            new AutoDraftSettings(AutoDraftMode.Off, false));

        return new LeagueYear(league, supportedYear, options, [draft, draftNotStarted], [], [], null, [publisher], null, false, null);
    }

    private static PublisherGame CreatePublisherGame(Guid publisherID, LeagueSlot leagueSlot, string gameName)
    {
        var masterGame = new MasterGame(Guid.NewGuid(), gameName, "2026-06-01",
            new LocalDate(2026, 6, 1), new LocalDate(2026, 6, 1),
            null, null, null, new LocalDate(2026, 6, 1), null, null, null, null,
            false, null, "", null, null, null,
            false, false, false, false,
            Instant.MinValue,
            new FantasyCriticUser { Id = Guid.Empty }.ToVeryMinimal(),
            [], [MasterGameTagDictionary.TagDictionary["NG"]]);

        return new PublisherGame(
            publisherID, Guid.NewGuid(), gameName,
            Instant.FromUtc(_year, 1, 1, 0, 0), false, null, null, false, null,
            new MasterGameYear(masterGame, 2026),
            leagueSlot.LeagueSlotID, null, null, null, null, null);
    }
}
