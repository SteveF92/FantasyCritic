using System;
using System.Linq;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Enums;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test.Draft;

[TestFixture]
public class GetDraftStatusTests
{
    private static readonly LocalDate _currentDate = GetDraftStatusTestBuilder.CurrentDate;

    private static void AssertDraftStatus(
        DraftStatus? actual,
        LeagueDraft expectedDraft,
        DraftPhase expectedPhase,
        int expectedNextDraftPosition,
        int? expectedPreviousDraftPosition,
        int expectedDraftPosition,
        int expectedOverallPickNumber)
    {
        Assert.That(actual, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(actual!.Draft.DraftID, Is.EqualTo(expectedDraft.DraftID));
            Assert.That(actual.DraftPhase, Is.EqualTo(expectedPhase));
            Assert.That(
                actual.NextDraftPublisher.GetDraftPosition(expectedDraft.DraftID),
                Is.EqualTo(expectedNextDraftPosition));
        }

        if (expectedPreviousDraftPosition is null)
        {
            Assert.That(actual.PreviousPublisherThatWasNotSkipped, Is.Null);
        }
        else
        {
            Assert.That(actual.PreviousPublisherThatWasNotSkipped, Is.Not.Null);
            Assert.That(
                actual.PreviousPublisherThatWasNotSkipped!.GetDraftPosition(expectedDraft.DraftID),
                Is.EqualTo(expectedPreviousDraftPosition));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(actual.RoundNumber, Is.EqualTo(expectedDraftPosition));
            Assert.That(actual.OverallPickNumber, Is.EqualTo(expectedOverallPickNumber));
        }
    }

    [Test]
    public void GetDraftStatus_NoActiveDraft_ReturnsNull()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.NotStartedDraft)
            .Build();

        Assert.That(DraftFunctions.GetDraftStatus(leagueYear, _currentDate), Is.Null);
    }

    [Test]
    public void GetDraftStatus_DraftComplete_ReturnsNull()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickCounterPick()
            .PickCounterPick()
            .Build();

        Assert.That(DraftFunctions.GetDraftStatus(leagueYear, _currentDate), Is.Null);
    }

    [Test]
    public void GetDraftStatus_StandardGamesAtStart_ReturnsFirstPublisherUp()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.StandardGames,
            expectedNextDraftPosition: 1,
            expectedPreviousDraftPosition: null,
            expectedDraftPosition: 1,
            expectedOverallPickNumber: 1);
    }

    [Test]
    public void GetDraftStatus_StandardGamesAfterFirstPick_ReturnsSecondPublisherUp()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.StandardGames,
            expectedNextDraftPosition: 2,
            expectedPreviousDraftPosition: 1,
            expectedDraftPosition: 1,
            expectedOverallPickNumber: 2);
    }

    [Test]
    public void GetDraftStatus_StandardGamesEndOfFirstRound_SamePublisherIsLastAndNext()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.StandardGames,
            expectedNextDraftPosition: 2,
            expectedPreviousDraftPosition: 2,
            expectedDraftPosition: 2,
            expectedOverallPickNumber: 3);
    }

    [Test]
    public void GetDraftStatus_StandardGamesBeforeCounterPicks_ReturnsFirstCounterPickPublisher()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.CounterPicks,
            expectedNextDraftPosition: 2,
            expectedPreviousDraftPosition: 1,
            expectedDraftPosition: 1,
            expectedOverallPickNumber: 1);
    }

    [Test]
    public void GetDraftStatus_CounterPicksAfterFirstPick_PreviousPublisherIsLastCounterPicker()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickCounterPick()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.CounterPicks,
            expectedNextDraftPosition: 1,
            expectedPreviousDraftPosition: 2,
            expectedDraftPosition: 1,
            expectedOverallPickNumber: 2);
    }

    [Test]
    public void GetDraftStatus_FourPlayerStandardSnake_MidSecondRound()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(4)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.StandardGames,
            expectedNextDraftPosition: 3,
            expectedPreviousDraftPosition: 4,
            expectedDraftPosition: 2,
            expectedOverallPickNumber: 6);
    }

    [Test]
    public void GetDraftStatus_FourPlayerCounterPicksEndOfFirstRound_SamePublisherIsLastAndNext()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(4)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 2, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickCounterPick()
            .PickCounterPick()
            .PickCounterPick()
            .PickCounterPick()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.CounterPicks,
            expectedNextDraftPosition: 1,
            expectedPreviousDraftPosition: 1,
            expectedDraftPosition: 2,
            expectedOverallPickNumber: 5);
    }

    [Test]
    public void GetDraftStatus_MultiDraft_UsesActiveDraftOnly()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.DraftFinal)
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickStandard()
            .PickCounterPick()
            .PickCounterPick()
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        Assert.That(activeDraft.DraftNumber, Is.EqualTo(2));

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.StandardGames,
            expectedNextDraftPosition: 2,
            expectedPreviousDraftPosition: 1,
            expectedDraftPosition: 1,
            expectedOverallPickNumber: 2);
    }

    [Test]
    public void GetDraftStatus_DraftPaused_StillReturnsStatus()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.DraftPaused)
            .PickStandard()
            .Build();

        var activeDraft = leagueYear.ActiveDraft!;

        AssertDraftStatus(
            DraftFunctions.GetDraftStatus(leagueYear, _currentDate),
            activeDraft,
            DraftPhase.StandardGames,
            expectedNextDraftPosition: 2,
            expectedPreviousDraftPosition: 1,
            expectedDraftPosition: 1,
            expectedOverallPickNumber: 2);
    }

    [Test]
    public void GetDraftStatus_NoSkips_SkippedPicksSinceLastRealPickIsEmpty()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(3)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .Build();

        var status = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);
        Assert.That(status, Is.Not.Null);
        Assert.That(status!.SkippedPicksSinceLastRealPick, Is.Empty);
    }

    [Test]
    public void GetDraftStatus_OneAutoSkip_SkippedPicksSinceLastRealPickContainsThatSkip()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(3)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .SkipPick(isManual: false)
            .Build();

        var status = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);
        Assert.That(status, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status!.SkippedPicksSinceLastRealPick, Has.Count.EqualTo(1));
            Assert.That(status.SkippedPicksSinceLastRealPick[0].IsManualSkip, Is.False);
        }
    }

    [Test]
    public void GetDraftStatus_OneManualSkip_SkippedPicksSinceLastRealPickIsManual()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(3)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .SkipPick(isManual: true)
            .Build();

        var status = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);
        Assert.That(status, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status!.SkippedPicksSinceLastRealPick, Has.Count.EqualTo(1));
            Assert.That(status.SkippedPicksSinceLastRealPick[0].IsManualSkip, Is.True);
        }
    }

    [Test]
    public void GetDraftStatus_TwoConsecutiveSkips_BothInSkippedPicksSinceLastRealPick()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(3)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .SkipPick()
            .SkipPick()
            .Build();

        var status = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);
        Assert.That(status, Is.Not.Null);
        Assert.That(status!.SkippedPicksSinceLastRealPick, Has.Count.EqualTo(2));
    }

    [Test]
    public void GetDraftStatus_SkipThenRealPick_OnlySkipsAfterLastRealPickReturned()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 3, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .SkipPick()
            .PickStandard()
            .SkipPick()
            .Build();

        var status = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);
        Assert.That(status, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status!.SkippedPicksSinceLastRealPick, Has.Count.EqualTo(1));
            Assert.That(status.SkippedPicksSinceLastRealPick[0].RoundNumber, Is.EqualTo(2));
        }
    }

    [Test]
    public void GetDraftStatus_SkipAtStart_NoRealPicksYet_SkippedPicksSinceLastRealPickContainsAllSkips()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 1, PlayStatus.Drafting)
            .SkipPick(isManual: true)
            .Build();

        var status = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);
        Assert.That(status, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(status!.SkippedPicksSinceLastRealPick, Has.Count.EqualTo(1));
            Assert.That(status.SkippedPicksSinceLastRealPick[0].IsManualSkip, Is.True);
        }
    }

    [Test]
    public void GetDraftStatus_AllRemainingTurnsAreSkips_ReturnsNull()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .PrefillAllStandardSlots(draftPosition: 1)
            .PrefillAllStandardSlots(draftPosition: 2)
            .Build();

        Assert.That(DraftFunctions.GetDraftStatus(leagueYear, _currentDate), Is.Null);
    }

    [Test]
    public void GetDraftStatus_FirstPublisherHasNoUser_SkipsToTheNextPublisher()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(3)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .DisconnectPublisher(draftPosition: 1)
            .Build();

        var draftStatus = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);

        Assert.That(draftStatus, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(draftStatus!.NextDraftPublisher.GetDraftPosition(GetDraftStatusTestBuilder.DraftIDFor(1)), Is.EqualTo(2));
            Assert.That(draftStatus.PicksToSkip, Has.Count.EqualTo(1));
            Assert.That(draftStatus.PicksToSkip[0].Publisher.User, Is.Null);
        }
    }

    [Test]
    public void GetTrailingPicksToSkip_LastPublisherHasNoUser_ReturnsItsSkip()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .DisconnectPublisher(draftPosition: 2)
            .PickStandard()
            .Build();

        Assert.That(DraftFunctions.GetDraftStatus(leagueYear, _currentDate), Is.Null);

        var trailingSkips = DraftFunctions.GetTrailingPicksToSkip(leagueYear, _currentDate);

        Assert.That(trailingSkips, Has.Count.EqualTo(1));
        Assert.That(trailingSkips[0].Publisher.User, Is.Null);
    }

    [Test]
    public void GetTrailingPicksToSkip_AllRemainingTurnsAreSkips_ReturnsQueuedSkips()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .PrefillAllStandardSlots(draftPosition: 1)
            .PrefillAllStandardSlots(draftPosition: 2)
            .Build();

        var trailingSkips = DraftFunctions.GetTrailingPicksToSkip(leagueYear, _currentDate);

        Assert.That(trailingSkips, Has.Count.EqualTo(2));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(trailingSkips[0].RoundNumber, Is.EqualTo(1));
            Assert.That(trailingSkips[0].Publisher.GetDraftPosition(GetDraftStatusTestBuilder.DraftIDFor(1)), Is.EqualTo(1));
            Assert.That(trailingSkips[1].Publisher.GetDraftPosition(GetDraftStatusTestBuilder.DraftIDFor(1)), Is.EqualTo(2));
        }
    }

    [Test]
    public void GetTrailingPicksToSkip_AfterLastRealPick_ReturnsFinalAutoSkip()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .PrefillAllStandardSlots(draftPosition: 2)
            .PickStandard()
            .Build();

        Assert.That(DraftFunctions.GetDraftStatus(leagueYear, _currentDate), Is.Null);

        var trailingSkips = DraftFunctions.GetTrailingPicksToSkip(leagueYear, _currentDate);

        Assert.That(trailingSkips, Has.Count.EqualTo(1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(trailingSkips[0].RoundNumber, Is.EqualTo(1));
            Assert.That(trailingSkips[0].Publisher.GetDraftPosition(GetDraftStatusTestBuilder.DraftIDFor(1)), Is.EqualTo(2));
        }
    }

    [Test]
    public void GetTrailingPicksToSkip_WhenNextPickExists_ReturnsEmpty()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithDraft(gamesToDraft: 2, counterPicksToDraft: 0, PlayStatus.Drafting)
            .Build();

        Assert.That(DraftFunctions.GetTrailingPicksToSkip(leagueYear, _currentDate), Is.Empty);
    }

    [Test]
    public void GetDraftStatus_OnlyOpenSlotIsLockedUntilALaterDraft_SkipsToTheNextPublisher()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithSlots(
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1),
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, opensStartingWithDraftID: GetDraftStatusTestBuilder.DraftIDFor(2)))
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .PrefillStandardSlot(draftPosition: 1, slotNumber: 1)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.NotStartedDraft)
            .Build();

        AssertNextDraftPositionAndSkips(leagueYear, draftNumber: 1, expectedNextDraftPosition: 2, expectedSkips: 1);
    }

    [Test]
    public void GetDraftStatus_OnlyOpenSlotIsUnlockedByThisDraft_DoesNotSkip()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithSlots(
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1),
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, opensStartingWithDraftID: GetDraftStatusTestBuilder.DraftIDFor(2)))
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.DraftFinal)
            .PrefillStandardSlot(draftPosition: 1, slotNumber: 1)
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .Build();

        AssertNextDraftPositionAndSkips(leagueYear, draftNumber: 2, expectedNextDraftPosition: 1, expectedSkips: 0);
    }

    [TestCase(1, 2, 1)]
    [TestCase(0, 1, 0)]
    public void GetDraftStatus_OnlyOpenSlotHasAnOpeningDate_SkipsUntilThatDay(int daysUntilOpening, int expectedNextDraftPosition, int expectedSkips)
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithSlots(
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1),
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, canBeFilledStartingOnDate: _currentDate.PlusDays(daysUntilOpening)))
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .PrefillStandardSlot(draftPosition: 1, slotNumber: 1)
            .Build();

        AssertNextDraftPositionAndSkips(leagueYear, draftNumber: 1, expectedNextDraftPosition, expectedSkips);
    }

    [TestCase(1, 1, 0)]
    [TestCase(0, 2, 1)]
    public void GetDraftStatus_OnlyOpenSlotHasAClosingDate_SkipsFromThatDay(int daysUntilClosing, int expectedNextDraftPosition, int expectedSkips)
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithSlots(
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1),
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 2, cannotBeFilledStartingOnDate: _currentDate.PlusDays(daysUntilClosing)))
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 0, PlayStatus.Drafting)
            .PrefillStandardSlot(draftPosition: 1, slotNumber: 1)
            .Build();

        AssertNextDraftPositionAndSkips(leagueYear, draftNumber: 1, expectedNextDraftPosition, expectedSkips);
    }

    [Test]
    public void GetTrailingPicksToSkip_CounterPickSlotIsLockedUntilALaterDraft_SkipsEveryCounterPick()
    {
        var leagueYear = new GetDraftStatusTestBuilder()
            .WithPublishers(2)
            .WithSlots(
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1),
                TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), true, 1, opensStartingWithDraftID: GetDraftStatusTestBuilder.DraftIDFor(2)))
            .WithDraft(gamesToDraft: 1, counterPicksToDraft: 1, PlayStatus.Drafting)
            .PickStandard()
            .PickStandard()
            .WithDraft(gamesToDraft: 0, counterPicksToDraft: 1, PlayStatus.NotStartedDraft)
            .Build();

        Assert.That(DraftFunctions.GetDraftStatus(leagueYear, _currentDate), Is.Null);

        var trailingSkips = DraftFunctions.GetTrailingPicksToSkip(leagueYear, _currentDate);

        Assert.That(trailingSkips, Has.Count.EqualTo(2));
        Assert.That(trailingSkips.All(x => x.CounterPick), Is.True);
    }

    private static void AssertNextDraftPositionAndSkips(LeagueYear leagueYear, int draftNumber, int expectedNextDraftPosition, int expectedSkips)
    {
        var draftStatus = DraftFunctions.GetDraftStatus(leagueYear, _currentDate);

        Assert.That(draftStatus, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(draftStatus!.NextDraftPublisher.GetDraftPosition(GetDraftStatusTestBuilder.DraftIDFor(draftNumber)), Is.EqualTo(expectedNextDraftPosition));
            Assert.That(draftStatus.PicksToSkip, Has.Count.EqualTo(expectedSkips));
        }
    }
}
