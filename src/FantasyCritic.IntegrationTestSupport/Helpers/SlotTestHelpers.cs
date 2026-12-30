using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Helpers;

/// <summary>
/// Helpers for tests that care which slot a game is in. Games get their tags from a league tag override, so a test
/// decides which games fit a special slot instead of depending on the seed data's tags.
/// </summary>
public static class SlotTestHelpers
{
    public const string NewGame = "NewGame";
    public const string Remake = "Remake";
    public const string Remaster = "Remaster";

    /// <summary>
    /// A three-player league with the given roster. Each entry of <paramref name="specialSlotTags"/> is one special
    /// slot's required tags; they are the last standard slots, in order. Bids, trades and drops are on, so one shape serves
    /// every slot test. The draft takes every standard slot unless <paramref name="gamesToDraft"/> says otherwise.
    /// </summary>
    public static LeagueScenario Scenario(string name, int standardGames, int counterPicks, IReadOnlyList<string[]> specialSlotTags,
        int? gamesToDraft = null) =>
        new()
        {
            Name = name,
            PlayerCount = 3,
            StandardGames = standardGames,
            GamesToDraft = gamesToDraft ?? standardGames,
            CounterPicks = counterPicks,
            CounterPicksToDraft = 0,
            UnrestrictedReleaseStatusDroppableGames = 0,
            WillNotReleaseDroppableGames = 0,
            WillReleaseDroppableGames = 3,
            DropOnlyDraftGames = false,
            GrantSuperDrops = false,
            CounterPicksBlockDrops = false,
            AllowMoveIntoIneligible = false,
            MinimumBidAmount = 0,
            EnableBids = true,
            PickupSystem = "SemiPublicBiddingSecretCounterPicks",
            ScoringSystem = "LinearPositive",
            TradingSystem = "Standard",
            TiebreakSystem = "LowestProjectedPoints",
            ReleaseSystem = "MustBeReleased",
            IneligibleGameSystem = "DroppableAsWillNotRelease",
            SpecialSlotTags = specialSlotTags,
        };

    /// <summary>
    /// Returns <paramref name="count"/> distinct unreleased games that nobody in the league has yet.
    /// </summary>
    public static async Task<IReadOnlyList<MasterGameYearViewModel>> GetAvailableGamesAsync(LeagueFixture league, int count)
    {
        var available = await league.Manager.League.TopAvailableGamesAsync(
            league.Year, league.LeagueID, league.Publishers[0].PublisherID, null);
        var games = available
            .Where(g => g.IsAvailable && !g.Taken && !g.IsReleased)
            .Select(g => g.MasterGame)
            .Take(count)
            .ToList();
        if (games.Count < count)
        {
            throw new InvalidOperationException($"Only {games.Count} available games found, {count} needed.");
        }

        return games;
    }

    public static Task SetTagsAsync(LeagueFixture league, MasterGameYearViewModel game, params string[] tags) =>
        league.Manager.LeagueManager.SetGameTagOverrideAsync(new TagOverrideRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            MasterGameID = game.MasterGameID,
            Tags = tags.ToList(),
        });

    /// <summary>
    /// Gets unreleased games and gives each the tags listed for it, in order.
    /// </summary>
    public static async Task<IReadOnlyList<MasterGameYearViewModel>> GetTaggedGamesAsync(LeagueFixture league, params string[] tagPerGame)
    {
        var games = await GetAvailableGamesAsync(league, tagPerGame.Length);
        for (var i = 0; i < games.Count; i++)
        {
            // The server refuses an override that matches the game's own tags.
            if (!games[i].Tags.SequenceEqual([tagPerGame[i]]))
            {
                await SetTagsAsync(league, games[i], tagPerGame[i]);
            }
        }

        return games;
    }

    /// <summary>
    /// Manager claims <paramref name="game"/> for the publisher, fails the test if the claim is refused, and returns the
    /// publisher's new game.
    /// </summary>
    public static async Task<PublisherGameViewModel> ClaimAsync(LeagueFixture league, TestPublisher publisher, MasterGameYearViewModel game,
        bool counterPick = false)
    {
        var result = await TryClaimAsync(league, publisher, game, counterPick);
        Assert.That(result.Success, Is.True, $"Claiming '{game.GameName}' failed: {string.Join("; ", result.Errors)}");

        var leagueYear = await league.GetLeagueYearAsync();
        return GetPublisher(leagueYear, publisher.PublisherID).Games
            .Single(g => g.CounterPick == counterPick && g.MasterGame?.MasterGameID == game.MasterGameID);
    }

    public static Task<ManagerClaimResultViewModel> TryClaimAsync(LeagueFixture league, TestPublisher publisher, MasterGameYearViewModel game,
        bool counterPick = false) =>
        league.Manager.LeagueManager.ManagerClaimGameAsync(new ClaimGameRequest
        {
            PublisherID = publisher.PublisherID,
            GameName = game.GameName,
            MasterGameID = game.MasterGameID,
            CounterPick = counterPick,
            ManagerOverride = false,
            AllowIneligibleSlot = false,
        });

    public static async Task EditSettingsAsync(LeagueFixture league, Action<LeagueYearSettingsRequest> change)
    {
        var drafts = (await league.GetLeagueYearAsync()).Drafts;
        var settings = (await league.Manager.League.GetLeagueYearOptionsAsync(league.LeagueID, league.Year)).ToRequest(drafts);
        change(settings);
        await league.Manager.LeagueManager.EditLeagueYearSettingsAsync(new EditLeagueYearRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            LeagueYearName = null,
            LeagueYearSettings = settings,
            FirstDraft = null,
        });
    }

    /// <summary>
    /// Adds regular slots after the league's existing ones, through Edit League.
    /// </summary>
    public static Task AddSlotsAsync(LeagueFixture league, int standardGames, int counterPicks) =>
        EditSettingsAsync(league, settings =>
        {
            var newSlots = LeagueSlotLists.New(standardGames, counterPicks);
            foreach (var slot in newSlots.StandardGameSlots)
            {
                settings.Slots.StandardGameSlots.Add(slot);
            }

            foreach (var slot in newSlots.CounterPickSlots)
            {
                settings.Slots.CounterPickSlots.Add(slot);
            }
        });

    /// <summary>
    /// The proposer and counter party agree to swap one game each, and the manager executes the trade.
    /// </summary>
    public static async Task ExecuteTradeAsync(LeagueFixture league, TestPublisher proposer, TestPublisher counterParty,
        PublisherGameViewModel proposerSends, PublisherGameViewModel counterPartySends)
    {
        const string message = "slot trade";
        await proposer.Session.League.ProposeTradeAsync(new ProposeTradeRequest
        {
            ProposerPublisherID = proposer.PublisherID,
            CounterPartyPublisherID = counterParty.PublisherID,
            ProposerPublisherGameIDs = [proposerSends.PublisherGameID],
            CounterPartyPublisherGameIDs = [counterPartySends.PublisherGameID],
            ProposerBudgetSendAmount = 0,
            CounterPartyBudgetSendAmount = 0,
            Message = message,
        });

        var leagueYear = await league.GetLeagueYearAsync();
        var tradeRequest = new BasicTradeRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            TradeID = leagueYear.ActiveTrades.Single(t => t.Message == message).TradeID,
        };
        await counterParty.Session.League.AcceptTradeAsync(tradeRequest);
        await league.Manager.LeagueManager.ExecuteTradeAsync(tradeRequest);
    }

    public static PublisherViewModel GetPublisher(LeagueYearViewModel leagueYear, Guid publisherID) =>
        leagueYear.Publishers.Single(p => p.PublisherID == publisherID);

    public static PublisherSlotViewModel GetSlotOf(LeagueYearViewModel leagueYear, Guid publisherGameID) =>
        leagueYear.Publishers.SelectMany(p => p.GameSlots).Single(s => s.PublisherGame?.PublisherGameID == publisherGameID);

    public static PublisherSlotViewModel GetStandardSlot(PublisherViewModel publisher, int slotNumber) =>
        publisher.GameSlots.Single(s => !s.LeagueSlot.CounterPick && s.LeagueSlot.SlotNumber == slotNumber);

    /// <summary>
    /// The publisher rearranges its games. The request has to list every slot, so slots the test doesn't name keep
    /// what they have. Slots are named as <see cref="DescribeSlot(PublisherSlotViewModel)"/> does.
    /// </summary>
    public static async Task ReorderAsync(LeagueFixture league, TestPublisher publisher, IReadOnlyDictionary<string, Guid?> changedSlots)
    {
        var slots = GetPublisher(await league.GetLeagueYearAsync(), publisher.PublisherID).GameSlots;
        var unknownSlots = changedSlots.Keys.Except(slots.Select(DescribeSlot)).ToList();
        if (unknownSlots.Count > 0)
        {
            throw new ArgumentException($"The league has no slot '{unknownSlots[0]}'.");
        }

        await publisher.Session.League.ReorderPublisherGamesAsync(new ReorderPublisherGamesRequest
        {
            PublisherID = publisher.PublisherID,
            SlotStates = slots.Select(s => new PublisherSlotStateRequest
            {
                LeagueSlotID = s.LeagueSlot.LeagueSlotID,
                PublisherGameID = changedSlots.TryGetValue(DescribeSlot(s), out var gameID) ? gameID : s.PublisherGame?.PublisherGameID,
            }).ToList(),
        });
    }

    /// <summary>
    /// Where every game sits, as "slot number, or 'CP n', plus the slot's required tags", keyed by publisher
    /// game ID. Two snapshots compare equal when nothing moved.
    /// </summary>
    public static IReadOnlyDictionary<Guid, string> GetPlacements(LeagueYearViewModel leagueYear) =>
        leagueYear.Publishers
            .SelectMany(p => p.GameSlots)
            .Where(s => s.PublisherGame is not null)
            .ToDictionary(s => s.PublisherGame!.PublisherGameID, DescribeSlot);

    public static string DescribeSlot(PublisherSlotViewModel slot) => DescribeSlot(slot.LeagueSlot);

    public static string DescribeSlot(LeagueSlotViewModel leagueSlot)
    {
        var number = leagueSlot.CounterPick ? $"CP {leagueSlot.SlotNumber}" : leagueSlot.SlotNumber.ToString();
        if (leagueSlot.Requirements.RequiredTags.Count == 0)
        {
            return number;
        }

        return $"{number} ({string.Join(",", leagueSlot.Requirements.RequiredTags.Order())})";
    }

    /// <summary>
    /// Checks the slot fields of the API contract hold together. The settings' standard slots are numbered 0..n-1 in
    /// list order, and their counter-pick slots 0..m-1; every publisher shows those slots, standard first, with the
    /// settings' IDs, numbers and tags; and every game shows in exactly one slot, the one its own slot number names.
    /// </summary>
    public static void AssertSlotsAreConsistent(LeagueYearViewModel leagueYear)
    {
        var settingsSlots = leagueYear.Settings.Slots;
        var standardSlots = settingsSlots.StandardGameSlots.ToList();
        var counterPickSlots = settingsSlots.CounterPickSlots.ToList();
        var allSlots = standardSlots.Concat(counterPickSlots).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(standardSlots.Select(s => s.SlotNumber), Is.EqualTo(Enumerable.Range(0, standardSlots.Count)),
                "The settings' standard slots should be numbered 0..n-1, in order.");
            Assert.That(counterPickSlots.Select(s => s.SlotNumber), Is.EqualTo(Enumerable.Range(0, counterPickSlots.Count)),
                "The settings' counter-pick slots should be numbered 0..m-1, in order.");
            Assert.That(standardSlots.Select(s => s.CounterPick), Has.All.False, "A standard slot is marked as a counter pick.");
            Assert.That(counterPickSlots.Select(s => s.CounterPick), Has.All.True, "A counter-pick slot isn't marked as one.");

            foreach (var publisher in leagueYear.Publishers)
            {
                var name = publisher.PublisherName;
                var slots = publisher.GameSlots.ToList();

                Assert.That(slots.Select(s => s.LeagueSlot.LeagueSlotID), Is.EqualTo(allSlots.Select(s => s.LeagueSlotID)),
                    $"{name}'s slots should be the settings' slots, standard first, in order.");
                foreach (var (slot, settingsSlot) in slots.Zip(allSlots))
                {
                    Assert.That(DescribeSlot(slot), Is.EqualTo(DescribeSlot(settingsSlot)),
                        $"{name}'s slot {settingsSlot.LeagueSlotID} differs from the settings' slot.");
                }

                foreach (var game in publisher.Games)
                {
                    var slotsHoldingGame = slots.Where(s => s.PublisherGame?.PublisherGameID == game.PublisherGameID).ToList();
                    Assert.That(slotsHoldingGame, Has.Count.EqualTo(1), $"{name}'s '{game.GameName}' should be in exactly one slot.");
                    if (slotsHoldingGame.Count == 1)
                    {
                        Assert.That(slotsHoldingGame[0].LeagueSlot.CounterPick, Is.EqualTo(game.CounterPick),
                            $"{name}'s '{game.GameName}' is in a slot of the wrong kind.");
                        Assert.That(slotsHoldingGame[0].LeagueSlot.SlotNumber, Is.EqualTo(game.SlotNumber),
                            $"{name}'s '{game.GameName}' says slot {game.SlotNumber} but shows in slot {slotsHoldingGame[0].LeagueSlot.SlotNumber}.");
                    }
                }

                Assert.That(slots.Count(s => s.PublisherGame is not null), Is.EqualTo(publisher.Games.Count),
                    $"{name} has {publisher.Games.Count} games but a different number of filled slots.");
            }
        }
    }
}
