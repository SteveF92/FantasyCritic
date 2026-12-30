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
/// ReorderPublisherGames, which takes every slot and the game it should have, as the publisher page sends it.
/// Swaps go through a transient state where two games want one slot, a game can't be moved into a special slot it
/// doesn't fit unless the league allows it, and a game only moves between slots of its own kind.
/// </summary>
[TestFixture]
public class ReorderPublisherGamesTests : IntegrationTestBase
{
    // Slots 0-2 regular, slot 3 requires New Game; two counter-pick slots.
    private static readonly LeagueScenario OneSpecialSlot = Scenario("ReorderPublisherGames", 4, 2, [[NewGame]]);

    /// <summary>
    /// Remake in slot 0, a New Game in slot 1, slot 2 open, a New Game in the special slot (3).
    /// </summary>
    private sealed record Roster(
        LeagueFixture League,
        TestPublisher Publisher,
        PublisherGameViewModel Remake,
        PublisherGameViewModel RegularSlotNewGame,
        PublisherGameViewModel SpecialSlotNewGame);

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

    private async Task<Roster> BuildRosterAsync()
    {
        var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSpecialSlot, NewUser);
        var games = await GetTaggedGamesAsync(league, Remake, NewGame, NewGame);
        var publisher = league.Publishers[0];
        var remake = await ClaimAsync(league, publisher, games[0]);
        var specialSlotNewGame = await ClaimAsync(league, publisher, games[1]);
        var regularSlotNewGame = await ClaimAsync(league, publisher, games[2]);

        var placements = GetPlacements(await league.GetLeagueYearAsync());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(placements[remake.PublisherGameID], Is.EqualTo("0"), "Setup");
            Assert.That(placements[regularSlotNewGame.PublisherGameID], Is.EqualTo("1"), "Setup");
            Assert.That(placements[specialSlotNewGame.PublisherGameID], Is.EqualTo("3 (NewGame)"), "Setup");
        }

        return new Roster(league, publisher, remake, regularSlotNewGame, specialSlotNewGame);
    }

    [Test]
    public async Task SwappingTwoRegularGames_SwapsTheirSlots()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await ReorderAsync(league, roster.Publisher, new Dictionary<string, Guid?>
        {
            ["0"] = roster.RegularSlotNewGame.PublisherGameID,
            ["1"] = roster.Remake.PublisherGameID,
            ["2"] = null,
            ["3 (NewGame)"] = roster.SpecialSlotNewGame.PublisherGameID,
        });

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(placements[roster.RegularSlotNewGame.PublisherGameID], Is.EqualTo("0"));
            Assert.That(placements[roster.Remake.PublisherGameID], Is.EqualTo("1"));
            Assert.That(placements[roster.SpecialSlotNewGame.PublisherGameID], Is.EqualTo("3 (NewGame)"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task MovingAGameIntoAnOpenSlot_LeavesItsOldSlotOpen()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await ReorderAsync(league, roster.Publisher, new Dictionary<string, Guid?>
        {
            ["0"] = null,
            ["1"] = roster.RegularSlotNewGame.PublisherGameID,
            ["2"] = roster.Remake.PublisherGameID,
            ["3 (NewGame)"] = roster.SpecialSlotNewGame.PublisherGameID,
        });

        var after = await league.GetLeagueYearAsync();
        var publisher = GetPublisher(after, roster.Publisher.PublisherID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetPlacements(after)[roster.Remake.PublisherGameID], Is.EqualTo("2"));
            Assert.That(GetStandardSlot(publisher, 0).PublisherGame, Is.Null);
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task SwappingTheSpecialSlotGameWithAGameThatAlsoFits_SwapsTheirSlots()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await ReorderAsync(league, roster.Publisher, new Dictionary<string, Guid?>
        {
            ["0"] = roster.Remake.PublisherGameID,
            ["1"] = roster.SpecialSlotNewGame.PublisherGameID,
            ["2"] = null,
            ["3 (NewGame)"] = roster.RegularSlotNewGame.PublisherGameID,
        });

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(placements[roster.SpecialSlotNewGame.PublisherGameID], Is.EqualTo("1"));
            Assert.That(placements[roster.RegularSlotNewGame.PublisherGameID], Is.EqualTo("3 (NewGame)"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task MovingAGameIntoASpecialSlotItDoesNotFit_IsRefusedAndMovesNothing()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var before = GetPlacements(await league.GetLeagueYearAsync());

        var exception = Assert.ThrowsAsync<ApiException>(() => ReorderAsync(league, roster.Publisher, SwapRemakeIntoSpecialSlot(roster)));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(GetPlacements(after), Is.EquivalentTo(before));
        }
    }

    [Test]
    public async Task MovingAGameIntoASpecialSlotItDoesNotFit_IsAllowedWhenTheLeagueAllowsIt()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        await EditSettingsAsync(league, s => s.AllowMoveIntoIneligible = true);

        await ReorderAsync(league, roster.Publisher, SwapRemakeIntoSpecialSlot(roster));

        var after = await league.GetLeagueYearAsync();
        var remakeSlot = GetSlotOf(after, roster.Remake.PublisherGameID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(DescribeSlot(remakeSlot), Is.EqualTo("3 (NewGame)"));
            Assert.That(remakeSlot.GameMeetsSlotCriteria, Is.False);
            Assert.That(GetPlacements(after)[roster.SpecialSlotNewGame.PublisherGameID], Is.EqualTo("0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task SwappingTwoCounterPicks_SwapsTheirSlots()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var otherPublisher = league.Publishers[1];
        var firstCounterPick = await ClaimAsync(league, otherPublisher, roster.Remake.MasterGame!, counterPick: true);
        var secondCounterPick = await ClaimAsync(league, otherPublisher, roster.RegularSlotNewGame.MasterGame!, counterPick: true);

        await ReorderAsync(league, otherPublisher, new Dictionary<string, Guid?>
        {
            ["CP 0"] = secondCounterPick.PublisherGameID,
            ["CP 1"] = firstCounterPick.PublisherGameID,
        });

        var after = await league.GetLeagueYearAsync();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(placements[firstCounterPick.PublisherGameID], Is.EqualTo("CP 1"));
            Assert.That(placements[secondCounterPick.PublisherGameID], Is.EqualTo("CP 0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task MovingACounterPickIntoAnOpenCounterPickSlot_LeavesItsOldSlotOpen()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var otherPublisher = league.Publishers[1];
        var counterPick = await ClaimAsync(league, otherPublisher, roster.Remake.MasterGame!, counterPick: true);

        await ReorderAsync(league, otherPublisher, new Dictionary<string, Guid?> { ["CP 0"] = null, ["CP 1"] = counterPick.PublisherGameID });

        var after = await league.GetLeagueYearAsync();
        Assert.That(GetPlacements(after)[counterPick.PublisherGameID], Is.EqualTo("CP 1"));
        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task MovingAGameIntoASlotOfTheOtherKind_IsRefusedAndMovesNothing()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var otherPublisher = league.Publishers[1];
        var counterPick = await ClaimAsync(league, otherPublisher, roster.Remake.MasterGame!, counterPick: true);

        await AssertReorderIsRefusedAsync(league, otherPublisher, new Dictionary<string, Guid?> { ["CP 0"] = null, ["0"] = counterPick.PublisherGameID });
        await AssertReorderIsRefusedAsync(league, roster.Publisher, new Dictionary<string, Guid?> { ["0"] = null, ["CP 0"] = roster.Remake.PublisherGameID });
    }

    [Test]
    public async Task ARequestThatDoesNotPlaceEveryGameOnce_IsRefusedAndMovesNothing()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;

        await AssertReorderIsRefusedAsync(league, roster.Publisher, new Dictionary<string, Guid?> { ["0"] = null });
        await AssertReorderIsRefusedAsync(league, roster.Publisher, new Dictionary<string, Guid?> { ["2"] = roster.Remake.PublisherGameID });
    }

    [Test]
    public async Task ARequestThatLeavesOutASlot_IsRefusedAndMovesNothing()
    {
        var roster = await BuildRosterAsync();
        await using var league = roster.League;
        var before = await league.GetLeagueYearAsync();
        var slots = GetPublisher(before, roster.Publisher.PublisherID).GameSlots;

        var exception = Assert.ThrowsAsync<ApiException>(() => roster.Publisher.Session.League.ReorderPublisherGamesAsync(new ReorderPublisherGamesRequest
        {
            PublisherID = roster.Publisher.PublisherID,
            SlotStates = slots.Where(s => DescribeSlot(s) != "2")
                .Select(s => new PublisherSlotStateRequest { LeagueSlotID = s.LeagueSlot.LeagueSlotID, PublisherGameID = s.PublisherGame?.PublisherGameID })
                .ToList(),
        }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(GetPlacements(await league.GetLeagueYearAsync()), Is.EquivalentTo(GetPlacements(before)));
        }
    }

    private static async Task AssertReorderIsRefusedAsync(LeagueFixture league, TestPublisher publisher, IReadOnlyDictionary<string, Guid?> changedSlots)
    {
        var before = GetPlacements(await league.GetLeagueYearAsync());

        var exception = Assert.ThrowsAsync<ApiException>(() => ReorderAsync(league, publisher, changedSlots));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(GetPlacements(await league.GetLeagueYearAsync()), Is.EquivalentTo(before));
        }
    }

    private static Dictionary<string, Guid?> SwapRemakeIntoSpecialSlot(Roster roster) => new()
    {
        ["0"] = roster.SpecialSlotNewGame.PublisherGameID,
        ["1"] = roster.RegularSlotNewGame.PublisherGameID,
        ["2"] = null,
        ["3 (NewGame)"] = roster.Remake.PublisherGameID,
    };
}
