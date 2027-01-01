using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Enums;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test.Draft;

/// <summary>
/// How many games a draft may be set to when it starts, and which slots it can count on. The builder's rosters have 10
/// standard slots unless a test gives its own.
/// </summary>
[TestFixture]
public class StartDraftSlotTests
{
    private const string NothingOpen = "No player has any free {0} slots. All slots are already filled.";
    private const string NothingFillable = "No player has any free {0} slots which are open to be filled by a game.";
    private const string MissedSlot = "Slot could never be filled";

    private static readonly LocalDate _today = GetDraftStatusTestBuilder.CurrentDate;
    private static readonly Guid _secondDraftID = GetDraftStatusTestBuilder.DraftIDFor(2);

    private static IReadOnlyList<string> SlotErrors(int gamesInSecondDraft, params int[] filledSlots)
    {
        var builder = new GetDraftStatusTestBuilder().WithPublishers(filledSlots.Length);
        var scenario = builder.WithDraft(5, 0, PlayStatus.DraftFinal);
        for (var index = 0; index < filledSlots.Length; index++)
        {
            scenario.PrefillAllStandardSlots(index + 1, filledSlots[index]);
        }

        var leagueYear = scenario.WithDraft(gamesInSecondDraft, 0, PlayStatus.NotStartedDraft).Build();
        return StartErrors(leagueYear, 2).Where(x => x.Contains("remaining")).ToList();
    }

    private static IReadOnlyList<string> StartErrors(LeagueYear leagueYear, int draftNumber) =>
        DraftFunctions.GetStartDraftResult(leagueYear, leagueYear.Drafts[draftNumber - 1], [], true, false, _today);

    private static LeagueSlot Slot(int slotNumber, bool counterPick = false, Guid? draftID = null, int? opensInDays = null, int? closesInDays = null,
        int? lastReleaseInDays = null)
    {
        return TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), counterPick, slotNumber, opensStartingWithDraftID: draftID,
            canBeFilledStartingOnDate: DaysFromToday(opensInDays), cannotBeFilledStartingOnDate: DaysFromToday(closesInDays),
            mustBeReleasedBeforeOrOnDate: DaysFromToday(lastReleaseInDays));
    }

    private static LocalDate? DaysFromToday(int? days) => days.HasValue ? _today.PlusDays(days.Value) : null;

    [Test]
    public void ADraftThatFillsTheRosterCanStart() => Assert.That(SlotErrors(5, 5, 5), Is.Empty);

    [Test]
    public void ADraftWithMoreGamesThanAnyoneHasOpenCannotStart() =>
        Assert.That(SlotErrors(6, 5, 5), Has.One.Contains("only has 5 standard game slots remaining"));

    [Test]
    public void ADraftRaisedToReplaceADroppedGameCanStart() => Assert.That(SlotErrors(6, 4, 5), Is.Empty);

    [Test]
    public void ADraftRaisedPastTheDroppedGamesCannotStart() =>
        Assert.That(SlotErrors(7, 4, 5), Has.One.Contains("only has 6 standard game slots remaining"));

    [Test]
    public void GamesPickedUpBetweenDraftsDoNotStopThePlannedDraft() => Assert.That(SlotErrors(5, 7, 7), Is.Empty);

    [TestCase(2, false)]
    [TestCase(3, true)]
    public void SlotsTiedToALaterDraftDoNotCount(int gamesInFirstDraft, bool tooManyGames)
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1), Slot(2), Slot(3, draftID: _secondDraftID))
            .WithDraft(gamesInFirstDraft, 0, PlayStatus.NotStartedDraft)
            .WithDraft(1, 0, PlayStatus.NotStartedDraft)
            .Build();

        AssertHasError(StartErrors(leagueYear, 1), "only has 2 standard game slots remaining", tooManyGames);
    }

    [Test]
    public void SlotsTiedToTheStartingDraftCount()
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1), Slot(2, draftID: _secondDraftID))
            .WithDraft(1, 0, PlayStatus.DraftFinal).PrefillStandardSlot(1).PrefillStandardSlot(2)
            .WithDraft(1, 0, PlayStatus.NotStartedDraft)
            .Build();

        var errors = StartErrors(leagueYear, 2);

        using (Assert.EnterMultipleScope())
        {
            AssertHasError(errors, "remaining", false);
            AssertHasError(errors, "No player has any free", false);
        }
    }

    [TestCase(0, null, false)]
    [TestCase(1, null, true)]
    [TestCase(null, 1, false)]
    [TestCase(null, 0, true)]
    public void SlotsThatAreNotOpenTodayDoNotCount(int? opensInDays, int? closesInDays, bool tooManyGames)
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1), Slot(2, opensInDays: opensInDays, closesInDays: closesInDays))
            .WithDraft(2, 0, PlayStatus.NotStartedDraft)
            .Build();

        AssertHasError(StartErrors(leagueYear, 1), "only has 1 standard game slots remaining", tooManyGames);
    }

    [Test]
    public void ADraftWhoseOpenSlotsAreAllLockedCannotStart()
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1, draftID: _secondDraftID), Slot(1, counterPick: true, draftID: _secondDraftID))
            .WithDraft(1, 1, PlayStatus.NotStartedDraft)
            .WithDraft(1, 1, PlayStatus.NotStartedDraft)
            .Build();

        var errors = StartErrors(leagueYear, 1);

        using (Assert.EnterMultipleScope())
        {
            AssertHasError(errors, string.Format(NothingFillable, "standard game"), true);
            AssertHasError(errors, string.Format(NothingFillable, "counter pick"), true);
            AssertHasError(errors, "only has 0 standard game slots remaining", true);
            AssertHasError(errors, "only has 0 counter pick slots remaining", true);
        }
    }

    [Test]
    public void ADraftWithNoOpenSlotsCannotStart()
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1))
            .WithDraft(1, 0, PlayStatus.DraftFinal).PrefillStandardSlot(1).PrefillStandardSlot(2)
            .WithDraft(1, 0, PlayStatus.NotStartedDraft)
            .Build();

        AssertHasError(StartErrors(leagueYear, 2), string.Format(NothingOpen, "standard game"), true);
    }

    [TestCase(3, true)]
    [TestCase(2, false)]
    public void ADraftCannotStartWhenPickupsFilledEverySlotThatIsOpen(int slotsFilledByTheSecondPlayer, bool stopped)
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1), Slot(2), Slot(3), Slot(4, opensInDays: 1))
            .WithDraft(1, 0, PlayStatus.DraftFinal).PrefillAllStandardSlots(1, 3).PrefillAllStandardSlots(2, slotsFilledByTheSecondPlayer)
            .WithDraft(2, 0, PlayStatus.NotStartedDraft)
            .Build();

        AssertHasError(StartErrors(leagueYear, 2), string.Format(NothingFillable, "standard game"), stopped);
    }

    [TestCase(0, null, true)]
    [TestCase(1, null, false)]
    [TestCase(null, 0, true)]
    [TestCase(null, 1, false)]
    public void TheFirstDraftCannotStartOnceItIsTooLateToFillASlot(int? closesInDays, int? lastReleaseInDays, bool tooLate)
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1), Slot(2, closesInDays: closesInDays, lastReleaseInDays: lastReleaseInDays))
            .WithDraft(1, 0, PlayStatus.NotStartedDraft)
            .Build();

        AssertHasError(StartErrors(leagueYear, 1), MissedSlot, tooLate);
    }

    [TestCase(true, true)]
    [TestCase(false, false)]
    public void ALaterDraftIsOnlyStoppedByAMissedSlotThatItOpens(bool tiedToTheDraft, bool stopped)
    {
        var leagueYear = new GetDraftStatusTestBuilder().WithPublishers(2)
            .WithSlots(Slot(1), Slot(2), Slot(3, draftID: tiedToTheDraft ? _secondDraftID : null, lastReleaseInDays: 0))
            .WithDraft(1, 0, PlayStatus.DraftFinal).PrefillStandardSlot(1).PrefillStandardSlot(2)
            .WithDraft(1, 0, PlayStatus.NotStartedDraft)
            .Build();

        AssertHasError(StartErrors(leagueYear, 2), MissedSlot, stopped);
    }

    private static void AssertHasError(IReadOnlyList<string> errors, string text, bool expected)
    {
        Assert.That(errors, expected ? Has.One.Contains(text) : Has.None.Contains(text));
    }
}
