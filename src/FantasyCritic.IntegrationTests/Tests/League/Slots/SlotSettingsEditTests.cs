using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.League.Slots;

/// <summary>
/// League year settings edits on a roster with games in it. The request carries the slot lists with their IDs, so each
/// test edits one thing and checks that games stay with the slots they were in, wherever those slots now sit; only a
/// game whose slot was removed moves.
/// </summary>
[TestFixture]
public class SlotSettingsEditTests : IntegrationTestBase
{
    // Slots 0-2 regular, slot 3 requires New Game; two counter-pick slots.
    private static readonly LeagueScenario OneSpecialSlot = Scenario("SlotSettingsEdit", 4, 2, [[NewGame]]);

    /// <summary>
    /// Early in the year, because after the counter pick deadline (December 1st in test leagues) a counter pick needs a
    /// confirmed release date.
    /// </summary>
    [OneTimeSetUp]
    public async Task PinTheClockBeforeTheCounterPickDeadline()
    {
        using var adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(adminSession);
        await adminSession.Admin.SetInitialTimeAsync(new SetTimeRequest
        {
            NewTime = new DateTimeOffset(2025, 1, 6, 12, 0, 0, TimeSpan.Zero)
        });
    }

    /// <summary>
    /// Publisher 1: Remake in slot 0, Remake in slot 1, New Game in the special slot (3); slot 2 open.
    /// Publisher 2: Remake in slot 0, and a counter pick of publisher 1's first game in counter-pick slot 0.
    /// </summary>
    private sealed record Roster(
        LeagueFixture League,
        PublisherGameViewModel FirstRemake,
        PublisherGameViewModel SecondRemake,
        PublisherGameViewModel SpecialSlotGame,
        PublisherGameViewModel OtherPublisherGame,
        PublisherGameViewModel CounterPick);

    private async Task<Roster> BuildRosterAsync()
    {
        var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSpecialSlot, NewUser);
        var games = await GetTaggedGamesAsync(league, Remake, NewGame, Remake, Remake);
        var publisher = league.Publishers[0];
        var otherPublisher = league.Publishers[1];

        var firstRemake = await ClaimAsync(league, publisher, games[0]);
        var specialSlotGame = await ClaimAsync(league, publisher, games[1]);
        var secondRemake = await ClaimAsync(league, publisher, games[2]);
        var otherPublisherGame = await ClaimAsync(league, otherPublisher, games[3]);
        var counterPick = await ClaimAsync(league, otherPublisher, games[0], counterPick: true);

        var placements = GetPlacements(await league.GetLeagueYearAsync());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(placements[specialSlotGame.PublisherGameID], Is.EqualTo("3 (NewGame)"),
                "Setup: the New Game should start in the special slot.");
            Assert.That(placements[secondRemake.PublisherGameID], Is.EqualTo("1"), "Setup: slot 2 should be the open one.");
        }

        return new Roster(league, firstRemake, secondRemake, specialSlotGame, otherPublisherGame, counterPick);
    }

    [Test]
    public async Task SavingUnchangedSettings_MovesNothing_AndKeepsEverySlotID()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var before = await league.GetLeagueYearAsync();

        await EditSettingsAsync(league, _ => { });

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetPlacements(after), Is.EquivalentTo(GetPlacements(before)));
            Assert.That(SlotIDs(after), Is.EqualTo(SlotIDs(before)));
            Assert.That(after.Settings.Slots.SpecialSlots().Single().Requirements.RequiredTags, Is.EquivalentTo(new[] { NewGame }));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task AddingStandardAndCounterPickSlots_KeepsEveryGameWithItsSlot()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await EditSettingsAsync(league, s =>
        {
            s.Slots.StandardGameSlots.AddRegularSlots(2);
            s.Slots.CounterPickSlots.Add(LeagueSlotLists.NewSlot());
        });

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(6));
            Assert.That(after.Settings.Slots.CounterPickSlots, Has.Count.EqualTo(3));
            Assert.That(placements[roster.FirstRemake.PublisherGameID], Is.EqualTo("0"));
            Assert.That(placements[roster.SecondRemake.PublisherGameID], Is.EqualTo("1"));
            Assert.That(placements[roster.SpecialSlotGame.PublisherGameID], Is.EqualTo("5 (NewGame)"),
                "The new regular slots go before the special slot, and its game goes with it.");
            Assert.That(placements[roster.OtherPublisherGame.PublisherGameID], Is.EqualTo("0"));
            Assert.That(placements[roster.CounterPick.PublisherGameID], Is.EqualTo("CP 0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task RemovingAnOpenStandardSlot_KeepsEveryGameWithItsSlot()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await EditSettingsAsync(league, s => s.Slots.StandardGameSlots.RemoveLastRegularSlot());

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(3));
            Assert.That(placements[roster.FirstRemake.PublisherGameID], Is.EqualTo("0"));
            Assert.That(placements[roster.SecondRemake.PublisherGameID], Is.EqualTo("1"));
            Assert.That(placements[roster.SpecialSlotGame.PublisherGameID], Is.EqualTo("2 (NewGame)"));
            Assert.That(placements[roster.OtherPublisherGame.PublisherGameID], Is.EqualTo("0"));
            Assert.That(placements[roster.CounterPick.PublisherGameID], Is.EqualTo("CP 0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task ShrinkingTheRosterBelowAPublishersGames_IsRefused()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var before = await league.GetLeagueYearAsync();

        var exception = Assert.ThrowsAsync<ApiException>(() => EditSettingsAsync(league, s =>
        {
            s.Slots.StandardGameSlots.RemoveLastRegularSlot();
            s.Slots.StandardGameSlots.RemoveLastRegularSlot();
        }));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(SlotIDs(after), Is.EqualTo(SlotIDs(before)));
            Assert.That(GetPlacements(after), Is.EquivalentTo(GetPlacements(before)));
        }
    }

    [Test]
    public async Task ChangingOnlyASpecialSlotsTags_IsSavedAndKeepsItsGame()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await EditSettingsAsync(league, s => s.Slots.SpecialSlots().Single().Requirements.RequiredTags = [NewGame, Remake]);

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.SpecialSlots().Single().Requirements.RequiredTags, Is.EquivalentTo(new[] { NewGame, Remake }),
                "A change to the tags alone must still be saved.");
            Assert.That(GetPlacements(after)[roster.SpecialSlotGame.PublisherGameID], Is.EqualTo("3 (NewGame,Remake)"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task ChangingASpecialSlotsTagsSoItsGameNoLongerFits_LeavesTheGameAndFlagsTheSlot()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var before = GetPlacements(await league.GetLeagueYearAsync());

        await EditSettingsAsync(league, s => s.Slots.SpecialSlots().Single().Requirements.RequiredTags = [Remaster]);

        var after = await league.GetLeagueYearAsync();
        var slot = GetSlotOf(after, roster.SpecialSlotGame.PublisherGameID);
        var expectedPlacements = new Dictionary<Guid, string>(before)
        {
            [roster.SpecialSlotGame.PublisherGameID] = "3 (Remaster)",
        };
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetPlacements(after), Is.EquivalentTo(expectedPlacements), "A tag change should not move any game.");
            Assert.That(slot.GameMeetsSlotCriteria, Is.False, "The New Game no longer meets a Remaster slot's requirement.");
            Assert.That(slot.EligibilityErrors, Is.Not.Empty);
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task ASpecialSlotAddedMidRoster_StaysThere_AndTheGamesAfterItKeepTheirSlots()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await EditSettingsAsync(league, s => s.Slots.StandardGameSlots.Insert(1, LeagueSlotLists.NewSlot(Remake)));
        await EditSettingsAsync(league, _ => { });

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.StandardGameSlots.Select(DescribeSlot), Is.EqualTo(new[] { "0", "1 (Remake)", "2", "3", "4 (NewGame)" }),
                "The new special slot stays where it was put, through a later save.");
            Assert.That(placements[roster.FirstRemake.PublisherGameID], Is.EqualTo("0"));
            Assert.That(placements[roster.SecondRemake.PublisherGameID], Is.EqualTo("2"), "The game in slot 1 stays in its slot, now slot 2.");
            Assert.That(placements[roster.SpecialSlotGame.PublisherGameID], Is.EqualTo("4 (NewGame)"));
            Assert.That(placements[roster.OtherPublisherGame.PublisherGameID], Is.EqualTo("0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task RemovingAStandardSlotWithAGameInIt_MovesOnlyThatGame_IntoAnOpenRegularSlot()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var otherPublisher = league.Publishers[1];
        var games = await GetTaggedGamesAsync(league, Remake, Remake);
        var secondGame = await ClaimAsync(league, otherPublisher, games[0]);
        var thirdGame = await ClaimAsync(league, otherPublisher, games[1]);
        await league.Manager.LeagueManager.RemovePublisherGameAsync(new GameRemoveRequest
        {
            PublisherID = otherPublisher.PublisherID,
            PublisherGameID = roster.OtherPublisherGame.PublisherGameID,
        });
        var before = GetPlacements(await league.GetLeagueYearAsync());
        Assert.That(new[] { before[secondGame.PublisherGameID], before[thirdGame.PublisherGameID] }, Is.EqualTo(new[] { "1", "2" }),
            "Setup: slot 0 should be open and slot 2, which the edit removes, filled.");

        await EditSettingsAsync(league, s => s.Slots.StandardGameSlots.RemoveLastRegularSlot());

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(placements[secondGame.PublisherGameID], Is.EqualTo("1"), "A game whose slot survives doesn't move.");
            Assert.That(placements[thirdGame.PublisherGameID], Is.EqualTo("0"), "The removed slot's game takes the open regular slot.");
            Assert.That(placements[roster.SpecialSlotGame.PublisherGameID], Is.EqualTo("2 (NewGame)"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task RemovingTheLastSpecialSlot_ClosesTheGapsLeftWhileTheLeagueHadOne()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var otherPublisher = league.Publishers[1];
        var games = await GetTaggedGamesAsync(league, Remake, Remake);
        var secondGame = await ClaimAsync(league, otherPublisher, games[0]);
        var thirdGame = await ClaimAsync(league, otherPublisher, games[1]);
        await league.Manager.LeagueManager.RemovePublisherGameAsync(new GameRemoveRequest
        {
            PublisherID = otherPublisher.PublisherID,
            PublisherGameID = roster.OtherPublisherGame.PublisherGameID,
        });
        var before = GetPlacements(await league.GetLeagueYearAsync());
        Assert.That(new[] { before[secondGame.PublisherGameID], before[thirdGame.PublisherGameID] }, Is.EqualTo(new[] { "1", "2" }),
            "Setup: with a special slot, removing the game in slot 0 leaves a gap.");

        await EditSettingsAsync(league, s => s.Slots.SpecialSlots().Single().Requirements.RequiredTags = []);

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.SpecialSlots(), Is.Empty);
            Assert.That(new[] { placements[secondGame.PublisherGameID], placements[thirdGame.PublisherGameID] }, Is.EqualTo(new[] { "0", "1" }),
                "Without special slots every slot is the same, so the gap closes.");
            Assert.That(new[] { roster.FirstRemake, roster.SecondRemake, roster.SpecialSlotGame }.Select(g => placements[g.PublisherGameID]),
                Is.EquivalentTo(new[] { "0", "1", "2" }), "The first publisher's games close the gap at slot 2.");
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task RemovingACounterPickSlotWithACounterPickInIt_MovesItIntoTheOpenCounterPickSlot()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var secondCounterPick = await ClaimAsync(league, league.Publishers[1], roster.SecondRemake.MasterGame!, counterPick: true);
        await league.Manager.LeagueManager.RemovePublisherGameAsync(new GameRemoveRequest
        {
            PublisherID = league.Publishers[1].PublisherID,
            PublisherGameID = roster.CounterPick.PublisherGameID,
        });

        await EditSettingsAsync(league, s => s.Slots.CounterPickSlots.RemoveLast());

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.CounterPickSlots, Has.Count.EqualTo(1));
            Assert.That(GetPlacements(after)[secondCounterPick.PublisherGameID], Is.EqualTo("CP 0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task RemovingAnOpenCounterPickSlot_KeepsTheCounterPick()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await EditSettingsAsync(league, s => s.Slots.CounterPickSlots.RemoveLast());

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.CounterPickSlots, Has.Count.EqualTo(1));
            Assert.That(GetPlacements(after)[roster.CounterPick.PublisherGameID], Is.EqualTo("CP 0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task ASlotIDFromAnotherLeague_IsRefused()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        await using var otherLeague = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSpecialSlot, NewUser);
        var otherLeagueSlot = (await otherLeague.GetLeagueYearAsync()).Settings.Slots.StandardGameSlots.First().ToRequest();

        await AssertEditIsRefusedAsync(league, s => s.Slots.StandardGameSlots.Add(otherLeagueSlot));
    }

    [Test]
    public async Task TheSameSlotIDTwice_IsRefused()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await AssertEditIsRefusedAsync(league, s =>
        {
            var firstSlot = s.Slots.StandardGameSlots.First();
            s.Slots.StandardGameSlots.Add(new LeagueSlotRequest
            {
                LeagueSlotID = firstSlot.LeagueSlotID,
                SlotName = null,
                Requirements = new LeagueSlotRequirementsViewModel { RequiredTags = [] },
            });
        });
    }

    [Test]
    public async Task ACounterPickSlotIDInTheStandardList_IsRefused()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await AssertEditIsRefusedAsync(league, s =>
        {
            var counterPickSlot = s.Slots.CounterPickSlots.RemoveLast();
            s.Slots.StandardGameSlots.Add(counterPickSlot);
        });
    }

    private static async Task AssertEditIsRefusedAsync(LeagueFixture league, Action<LeagueYearSettingsRequest> change)
    {
        var before = await league.GetLeagueYearAsync();

        var exception = Assert.ThrowsAsync<ApiException>(() => EditSettingsAsync(league, change));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(SlotIDs(after), Is.EqualTo(SlotIDs(before)));
            Assert.That(GetPlacements(after), Is.EquivalentTo(GetPlacements(before)));
        }
    }

    private static IReadOnlyList<Guid> SlotIDs(LeagueYearViewModel leagueYear) =>
        leagueYear.Settings.Slots.StandardGameSlots.Concat(leagueYear.Settings.Slots.CounterPickSlots).Select(s => s.LeagueSlotID).ToList();
}
