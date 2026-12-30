using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.FakeRepo.TestUtilities;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Combinations;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Domain.Trades;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Lib.Identity;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

/// <summary>
/// Which slots an executed trade may put its games in, when some of them can't be filled right now. The proposer and the
/// counter party trade one game each, both from slot 0, which is the one that may not be open. Slot 1 always is.
/// </summary>
[TestFixture]
public class TradeSlotTests
{
    public enum SlotState
    {
        Open,
        NotOpenYet,
        Closed,
        LockedUntilALaterDraft,
    }

    private const int Year = 2026;
    private static readonly Instant _completionTime = Instant.FromUtc(Year, 6, 6, 12, 0);
    private static readonly LocalDate _today = new LocalDate(Year, 6, 6);
    private static readonly Guid _firstDraftID = Guid.NewGuid();
    private static readonly Guid _secondDraftID = Guid.NewGuid();

    [Test]
    public void ATradedGameTakesTheSlotTheOutgoingGameLeft()
    {
        var trade = BuildTrade(SlotState.Open, slotOneIsFilled: true);

        AssertBothGamesGoToSlot(trade, 0);
    }

    [TestCase(SlotState.NotOpenYet)]
    [TestCase(SlotState.Closed)]
    [TestCase(SlotState.LockedUntilALaterDraft)]
    public void ATradedGameDoesNotTakeASlotThatCannotBeFilled(SlotState slotState)
    {
        var trade = BuildTrade(slotState, slotOneIsFilled: false);

        AssertBothGamesGoToSlot(trade, 1);
    }

    [TestCase(SlotState.NotOpenYet)]
    [TestCase(SlotState.Closed)]
    [TestCase(SlotState.LockedUntilALaterDraft)]
    public void ATradeFailsWhenTheOnlyOpenSlotCannotBeFilled(SlotState slotState)
    {
        var trade = BuildTrade(slotState, slotOneIsFilled: true);

        var result = trade.GetNewPublisherGamesFromTrade(_completionTime, MasterGameTagDictionary.TagDictionary.Values.ToList());

        Assert.That(result.IsFailure ? result.Error : null, Is.EqualTo("Cannot find an appropriate slot for: Proposer's Game"));
    }

    private static void AssertBothGamesGoToSlot(Trade trade, int slotNumber)
    {
        var result = trade.GetNewPublisherGamesFromTrade(_completionTime, MasterGameTagDictionary.TagDictionary.Values.ToList());

        Assert.That(result.IsSuccess, Is.True, result.IsFailure ? result.Error : null);
        var slots = trade.LeagueYear.Options.LeagueSlotDictionary;
        Assert.That(result.Value.Select(x => (x.PublisherID, x.GameName, slots[x.LeagueSlotID].SlotNumber)), Is.EqualTo(new[]
        {
            (trade.CounterParty.PublisherID, "Proposer's Game", slotNumber),
            (trade.Proposer.PublisherID, "Counter Party's Game", slotNumber),
        }));
    }

    private static Trade BuildTrade(SlotState slotZeroState, bool slotOneIsFilled)
    {
        LeagueSlot[] slots = [BuildSlotZero(slotZeroState), TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 1)];
        var leagueYearKey = new LeagueYearKey(Guid.NewGuid(), Year);
        var proposer = BuildPublisher(leagueYearKey, 1, slots, "Proposer's Game", slotOneIsFilled);
        var counterParty = BuildPublisher(leagueYearKey, 2, slots, "Counter Party's Game", slotOneIsFilled);
        var leagueYear = BuildLeagueYear(leagueYearKey, slots, [proposer, counterParty]);

        return new Trade(Guid.NewGuid(), leagueYear, proposer, counterParty, [GameInSlot(proposer, slots[0])], [GameInSlot(counterParty, slots[0])],
            0, 0, "", _completionTime, _completionTime, null, [], TradeStatus.Accepted);
    }

    private static LeagueSlot BuildSlotZero(SlotState state)
    {
        return TestSlotCreationUtilities.BuildSlot(Guid.NewGuid(), false, 0,
            opensStartingWithDraftID: state == SlotState.LockedUntilALaterDraft ? _secondDraftID : null,
            canBeFilledStartingOnDate: state == SlotState.NotOpenYet ? _today.PlusDays(1) : null,
            cannotBeFilledStartingOnDate: state == SlotState.Closed ? _today : null);
    }

    private static MasterGameYearWithCounterPick GameInSlot(Publisher publisher, LeagueSlot slot) =>
        publisher.PublisherGames.Single(x => x.LeagueSlotID == slot.LeagueSlotID).GetMasterGameYearWithCounterPick()!;

    private static Publisher BuildPublisher(LeagueYearKey leagueYearKey, int draftPosition, IReadOnlyList<LeagueSlot> slots, string tradedGame, bool slotOneIsFilled)
    {
        var publisherID = Guid.NewGuid();
        List<PublisherGame> games = [BuildPublisherGame(publisherID, slots[0], tradedGame)];
        if (slotOneIsFilled)
        {
            games.Add(BuildPublisherGame(publisherID, slots[1], $"Kept Game {draftPosition}"));
        }

        return new Publisher(publisherID, leagueYearKey, FantasyCriticUser.GetFakeUser(), $"Publisher {draftPosition}", null, null,
            [new PublisherDraftInfo(_firstDraftID, 1, publisherID, draftPosition, [])], games, [],
            100, 0, 0, 0, 0, new AutoDraftSettings(AutoDraftMode.Off, false));
    }

    private static PublisherGame BuildPublisherGame(Guid publisherID, LeagueSlot slot, string gameName)
    {
        var releaseDate = new LocalDate(Year, 11, 1);
        var masterGame = new MasterGame(Guid.NewGuid(), gameName, "2026-11-01",
            releaseDate, releaseDate, null, null, null, releaseDate, null, null, null, null,
            false, null, "", null, null, null, false, false, false, false,
            Instant.MinValue, new FantasyCriticUser { Id = Guid.Empty }.ToVeryMinimal(),
            [], [MasterGameTagDictionary.TagDictionary["NG"]]);
        return new PublisherGame(publisherID, Guid.NewGuid(), gameName, Instant.FromUtc(Year, 1, 1, 0, 0), false, null, null, false, null,
            new MasterGameYear(masterGame, Year), slot.LeagueSlotID, null, null, null, null, null);
    }

    private static LeagueYear BuildLeagueYear(LeagueYearKey leagueYearKey, IReadOnlyList<LeagueSlot> slots, IReadOnlyList<Publisher> publishers)
    {
        var league = new League(leagueYearKey.LeagueID, "Test League", new MinimalFantasyCriticUser(Guid.NewGuid(), "Manager", "manager@test.com"), null, null,
            [new MinimalLeagueYearInfo(Year, false, true)], true, false, false, false, 0);
        var supportedYear = new SupportedYear(Year, true, true, true, new LocalDate(Year - 1, 12, 8), false);
        var options = new LeagueOptions(0, 0, 0, false, false, false, false, 0, true, [], slots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks, ScoringSystem.GetDefaultScoringSystem(Year), TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints, ReleaseSystem.MustBeReleased, IneligibleGameSystem.CaseByCase, new AnnualDate(12, 1), null, false);
        LeagueDraft[] drafts =
        [
            new(_firstDraftID, leagueYearKey, 1, "Initial Draft", null, 1, 0, false, DraftOrderMode.Snake, DraftOrderMode.Snake, true, PlayStatus.DraftFinal, [], null),
            new(_secondDraftID, leagueYearKey, 2, "Summer Draft", null, 1, 0, false, DraftOrderMode.Snake, DraftOrderMode.Snake, false, PlayStatus.NotStartedDraft, [], null),
        ];
        return new LeagueYear(league, supportedYear, options, drafts, [], [], null, publishers, null, false, null);
    }
}
