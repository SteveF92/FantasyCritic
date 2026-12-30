using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.FakeRepo.TestUtilities;
using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Lib.Identity;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class BidSlotPathFunctionsTests
{
    private static readonly int _year = 2026;
    private static readonly LocalDate _processingDate = new LocalDate(2026, 6, 6);
    private static readonly Instant _fixtureTimestamp = Instant.FromUtc(2026, 6, 1, 0, 0);

    [Test]
    public void HasBidSlotAcquisitionPath_OpenStandardSlot_ReturnsTrue()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2]);

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: false, _processingDate, conditionalDropOnBid: null, activeDropRequests: Array.Empty<DropRequest>());

        Assert.That(result, Is.True);
    }

    [Test]
    public void HasBidSlotAcquisitionPath_FullRosterWithConditionalDrop_ReturnsTrue()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var conditionalDrop = publisher.PublisherGames.First();

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: false, _processingDate, conditionalDropOnBid: conditionalDrop, activeDropRequests: Array.Empty<DropRequest>());

        Assert.That(result, Is.True);
    }

    [Test]
    public void HasBidSlotAcquisitionPath_FullRosterWithPendingDrop_ReturnsTrue()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var dropRequests = new List<DropRequest> { CreateDropRequest(publisher, leagueYear, publisher.PublisherGames.First()) };

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: false, _processingDate, conditionalDropOnBid: null, activeDropRequests: dropRequests);

        Assert.That(result, Is.True);
    }

    [Test]
    public void HasBidSlotAcquisitionPath_FullRosterNoPath_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: false, _processingDate, conditionalDropOnBid: null, activeDropRequests: Array.Empty<DropRequest>());

        Assert.That(result, Is.False);
    }

    [Test]
    public void HasBidSlotAcquisitionPath_FullCounterPickSlots_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            counterPicks: 1,
            filledStandardSlotNumbers: [0, 1, 2, 3],
            filledCounterPickSlotNumbers: [0]);

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: true, _processingDate, conditionalDropOnBid: null, activeDropRequests: Array.Empty<DropRequest>());

        Assert.That(result, Is.False);
    }

    [TestCase(-1, true)]
    [TestCase(0, false)]
    public void HasBidSlotAcquisitionPath_OnlyOpenSlotIsClosing_DependsOnWhenTheBidProcesses(int daysAfterClosing, bool expected)
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2],
            closedStandardSlotNumbers: [3]);

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: false, _processingDate.PlusDays(daysAfterClosing), conditionalDropOnBid: null, activeDropRequests: []);

        Assert.That(result, Is.EqualTo(expected));
    }

    [TestCase(0, false)]
    [TestCase(1, true)]
    public void HasBidSlotAcquisitionPath_ConditionalDrop_OnlyHelpsIfItsSlotIsNotClosed(int droppedSlotNumber, bool expected)
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3],
            closedStandardSlotNumbers: [0]);

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: false, _processingDate, conditionalDropOnBid: publisher.PublisherGames[droppedSlotNumber], activeDropRequests: []);

        Assert.That(result, Is.EqualTo(expected));
    }

    [TestCase(new[] { 0 }, false)]
    [TestCase(new[] { 0, 1 }, true)]
    public void HasBidSlotAcquisitionPath_PendingDrops_OnlyHelpIfOneOfTheirSlotsIsNotClosed(int[] droppedSlotNumbers, bool expected)
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3],
            closedStandardSlotNumbers: [0]);
        var dropRequests = droppedSlotNumbers.Select(x => CreateDropRequest(publisher, leagueYear, publisher.PublisherGames[x])).ToList();

        var result = BidSlotPathFunctions.HasBidSlotAcquisitionPath(
            publisher, leagueYear, counterPick: false, _processingDate, conditionalDropOnBid: null, activeDropRequests: dropRequests);

        Assert.That(result, Is.EqualTo(expected));
    }

    [Test]
    public void WouldBlockDropRemoval_OrphansNonConditionalBid_ReturnsTrue()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames.First());
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, new List<DropRequest> { dropToRemove }, activeBids);

        Assert.That(result, Is.True);
    }

    [Test]
    public void WouldBlockDropRemoval_AllBidsHaveConditionalDrop_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var conditionalDrop = publisher.PublisherGames.First();
        var dropToRemove = CreateDropRequest(publisher, leagueYear, conditionalDrop);
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: conditionalDrop) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, new List<DropRequest> { dropToRemove }, activeBids);

        Assert.That(result, Is.False);
    }

    [Test]
    public void WouldBlockDropRemoval_OpenSlotExists_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames.First());
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, new List<DropRequest> { dropToRemove }, activeBids);

        Assert.That(result, Is.False);
    }

    [Test]
    public void WouldBlockDropRemoval_OtherPendingDropRemains_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames.First());
        var otherDrop = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames.Skip(1).First());
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, new List<DropRequest> { dropToRemove, otherDrop }, activeBids);

        Assert.That(result, Is.False);
    }

    [Test]
    public void WouldBlockDropRemoval_OnlyCounterPickBidWithoutConditional_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames.First());
        var activeBids = new List<PickupBid>
        {
            CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null, counterPick: true)
        };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, new List<DropRequest> { dropToRemove }, activeBids);

        Assert.That(result, Is.False);
    }

    [Test]
    public void WouldBlockDropRemoval_OtherPendingDropIsFromAClosedSlot_ReturnsTrue()
    {
        //A player can't place bids using a useful drop, then swap it for one that can never make room for them.
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3],
            closedStandardSlotNumbers: [0]);
        var dropFromClosedSlot = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames[0]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames[1]);
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, [dropToRemove, dropFromClosedSlot], activeBids);

        Assert.That(result, Is.True);
    }

    [Test]
    public void WouldBlockDropRemoval_DropIsFromAClosedSlot_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3],
            closedStandardSlotNumbers: [0]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames[0]);
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, [dropToRemove], activeBids);

        Assert.That(result, Is.False);
    }

    [Test]
    public void WouldBlockDropRemoval_AnotherBidHasAConditionalDrop_ReturnsTrue()
    {
        //The bid with the conditional drop fills the space that it frees, so it makes no room for the other bid.
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames[0]);
        var activeBids = new List<PickupBid>
        {
            CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null),
            CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: publisher.PublisherGames[1])
        };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, [dropToRemove], activeBids);

        Assert.That(result, Is.True);
    }

    [Test]
    public void WouldBlockDropRemoval_OnlyOpenSlotIsClosed_ReturnsTrue()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2],
            closedStandardSlotNumbers: [3]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames[0]);
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, [dropToRemove], activeBids);

        Assert.That(result, Is.True);
    }

    [Test]
    public void WouldBlockDropRemoval_OnlyOpenSlotIsACounterPickSlot_ReturnsTrue()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            counterPicks: 1,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var dropToRemove = CreateDropRequest(publisher, leagueYear, publisher.PublisherGames[0]);
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, [dropToRemove], activeBids);

        Assert.That(result, Is.True);
    }

    [Test]
    public void WouldBlockDropRemoval_PublisherNoLongerHasTheGame_ReturnsFalse()
    {
        var (publisher, leagueYear) = BuildPublisherAndLeagueYear(
            standardGames: 4,
            filledStandardSlotNumbers: [0, 1, 2, 3]);
        var tradedAwayGame = CreatePublisherGame(publisher.PublisherID, leagueYear.Options.LeagueSlots[0].LeagueSlotID, counterPick: false, "Traded Away");
        var dropToRemove = CreateDropRequest(publisher, leagueYear, tradedAwayGame);
        var activeBids = new List<PickupBid> { CreatePickupBid(publisher, leagueYear, conditionalDropPublisherGame: null) };

        var result = BidSlotPathFunctions.WouldBlockDropRemoval(
            publisher, leagueYear, dropToRemove, _processingDate, [dropToRemove], activeBids);

        Assert.That(result, Is.False);
    }

    [Test]
    public void NoSlotPathError_HasExpectedMessage()
    {
        Assert.That(
            BidSlotPathFunctions.NoSlotPathError,
            Is.EqualTo("You have no open roster spots. Place a drop request or add a conditional drop to this bid."));
    }

    [Test]
    public void DropRemovalBlockedError_HasExpectedMessage()
    {
        Assert.That(
            BidSlotPathFunctions.DropRemovalBlockedError,
            Is.EqualTo("You can't cancel this drop while you have active bids that depend on it."));
    }

    private static (Publisher Publisher, LeagueYear LeagueYear) BuildPublisherAndLeagueYear(
        int standardGames,
        IReadOnlyList<int> filledStandardSlotNumbers,
        int counterPicks = 0,
        IReadOnlyList<int>? filledCounterPickSlotNumbers = null,
        IReadOnlyList<int>? closedStandardSlotNumbers = null)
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
        var options = BuildLeagueOptions(standardGames, counterPicks, closedStandardSlotNumbers ?? []);

        var publisherDraftInfo = new List<PublisherDraftInfo>
        {
            new(draftID, 1, publisherID, 1, [])
        };

        var draft = new LeagueDraft(draftID, leagueYearKey, 1, "Draft 1",
            null, standardGames, 0, false, DraftOrderMode.Snake, DraftOrderMode.Snake, true, PlayStatus.DraftFinal, publisherDraftInfo, null);

        var publisherGames = filledStandardSlotNumbers
            .Select(slotNumber => CreatePublisherGame(publisherID, options.LeagueSlots[slotNumber].LeagueSlotID, counterPick: false, $"Game-{slotNumber}"))
            .ToList();

        foreach (var slotNumber in filledCounterPickSlotNumbers ?? [])
        {
            publisherGames.Add(CreatePublisherGame(publisherID, options.LeagueSlots[slotNumber + standardGames].LeagueSlotID, counterPick: true, $"CP-{slotNumber}"));
        }

        var publisher = new Publisher(
            publisherID, leagueYearKey,
            FantasyCriticUser.GetFakeUser(),
            "Publisher 1", null, null,
            publisherDraftInfo,
            publisherGames, [],
            100, 0, 0, 0, 0,
            new AutoDraftSettings(AutoDraftMode.Off, false));

        var leagueYear = new LeagueYear(league, supportedYear, options, [draft], [], [], null, [publisher], null, false, null);

        return (publisher, leagueYear);
    }

    private static LeagueOptions BuildLeagueOptions(int standardGames, int counterPicks, IReadOnlyList<int> closedStandardSlotNumbers)
    {
        var slots = TestSlotCreationUtilities.GetBasicSlots(standardGames, counterPicks).ToList();
        foreach (var slotNumber in closedStandardSlotNumbers)
        {
            var slot = slots[slotNumber];
            slots[slotNumber] = TestSlotCreationUtilities.BuildSlot(slot.LeagueSlotID, false, slot.SlotNumber, cannotBeFilledStartingOnDate: _processingDate);
        }

        return new LeagueOptions(
            5, 1, 0,
            false, false, false, false,
            0, false,
            [], slots,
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

    private static PublisherGame CreatePublisherGame(Guid publisherID, Guid leagueSlotId, bool counterPick, string gameName)
    {
        var masterGame = new MasterGame(Guid.NewGuid(), gameName, "2026-06-01",
            new LocalDate(2026, 6, 1), new LocalDate(2026, 6, 1),
            null, null, null, new LocalDate(2026, 6, 1), null, null, null, null,
            false, null, "", null, null, null,
            false, false, false, false,
            _fixtureTimestamp,
            new FantasyCriticUser { Id = Guid.Empty }.ToVeryMinimal(),
            [], [MasterGameTagDictionary.TagDictionary["NG"]]);

        return new PublisherGame(
            publisherID, Guid.NewGuid(), gameName,
            _fixtureTimestamp, counterPick, null, null, false, null,
            new MasterGameYear(masterGame, 2026),
            leagueSlotId, null, null, null, null, null);
    }

    private static DropRequest CreateDropRequest(Publisher publisher, LeagueYear leagueYear, PublisherGame publisherGame)
    {
        return new DropRequest(
            Guid.NewGuid(),
            publisher,
            leagueYear,
            publisherGame.MasterGame!.MasterGame,
            _fixtureTimestamp,
            null,
            null);
    }

    private static PickupBid CreatePickupBid(
        Publisher publisher,
        LeagueYear leagueYear,
        PublisherGame? conditionalDropPublisherGame,
        bool counterPick = false)
    {
        var masterGame = new MasterGame(Guid.NewGuid(), "Bid Target", "2026-06-01",
            new LocalDate(2026, 6, 1), new LocalDate(2026, 6, 1),
            null, null, null, new LocalDate(2026, 6, 1), null, null, null, null,
            false, null, "", null, null, null,
            false, false, false, false,
            Instant.MinValue,
            new FantasyCriticUser { Id = Guid.Empty }.ToVeryMinimal(),
            [], [MasterGameTagDictionary.TagDictionary["NG"]]);

        return new PickupBid(
            Guid.NewGuid(),
            publisher,
            leagueYear,
            masterGame,
            conditionalDropPublisherGame,
            counterPick: counterPick,
            bidAmount: 1,
            allowIneligibleSlot: false,
            priority: 1,
            timestamp: _fixtureTimestamp,
            successful: null,
            processSetID: null,
            outcome: null,
            projectedPointsAtTimeOfBid: null);
    }
}
