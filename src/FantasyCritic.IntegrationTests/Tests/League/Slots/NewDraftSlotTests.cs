using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.League.Slots;

/// <summary>
/// Creating an additional draft that adds slots, special slots among them. The new slots go after the existing ones, in
/// the order sent, and games already in a slot stay in it.
/// </summary>
[TestFixture]
public class NewDraftSlotTests : IntegrationTestBase
{
    // Slots 0-1 regular, slot 2 requires New Game; one counter-pick slot.
    private static readonly LeagueScenario OneSpecialSlot = Scenario("NewDraftSlots", 3, 1, [[NewGame]]);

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

    [Test]
    public async Task NewDraftSlots_GoAfterTheExistingSlots_AndKeepGamesInPlace()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSpecialSlot, NewUser);
        var games = await GetTaggedGamesAsync(league, Remake, NewGame, Remake);
        var publisher = league.Publishers[0];
        var remake = await ClaimAsync(league, publisher, games[0]);
        var specialSlotGame = await ClaimAsync(league, publisher, games[1]);
        var counterPick = await ClaimAsync(league, league.Publishers[1], games[0], counterPick: true);
        await ClaimAsync(league, league.Publishers[1], games[2]);
        var before = await league.GetLeagueYearAsync();

        await league.Manager.LeagueManager.CreateLeagueDraftAsync(new CreateLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Name = "Second Draft",
            ScheduledDate = null,
            GamesToDraft = 2,
            CounterPicksToDraft = 1,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake",
            AdditionalSlots = new LeagueSlotListsRequest
            {
                StandardGameSlots = [LeagueSlotLists.NewSlot(), LeagueSlotLists.NewSlot(Remake)],
                CounterPickSlots = [LeagueSlotLists.NewSlot()],
            },
        });

        var after = await league.GetLeagueYearAsync();
        var standardSlots = after.Settings.Slots.StandardGameSlots.ToList();
        var placements = GetPlacements(after);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(standardSlots.Select(DescribeSlot), Is.EqualTo(new[] { "0", "1", "2 (NewGame)", "3", "4 (Remake)" }),
                "The new slots go after the existing ones, in the order sent.");
            Assert.That(standardSlots.Take(3).Select(s => s.LeagueSlotID),
                Is.EqualTo(before.Settings.Slots.StandardGameSlots.Select(s => s.LeagueSlotID)), "The existing slots keep their IDs.");
            Assert.That(after.Settings.Slots.CounterPickSlots, Has.Count.EqualTo(2));
            Assert.That(placements[remake.PublisherGameID], Is.EqualTo("0"));
            Assert.That(placements[specialSlotGame.PublisherGameID], Is.EqualTo("2 (NewGame)"));
            Assert.That(placements[counterPick.PublisherGameID], Is.EqualTo("CP 0"));
        }

        AssertSlotsAreConsistent(after);
    }

    [Test]
    public async Task NewDraftWithAnExistingSlotID_IsRefused()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSpecialSlot, NewUser);
        var before = await league.GetLeagueYearAsync();
        var existingSlot = before.Settings.Slots.StandardGameSlots.First().ToRequest();

        var exception = Assert.ThrowsAsync<ApiException>(() => league.Manager.LeagueManager.CreateLeagueDraftAsync(new CreateLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Name = "Second Draft",
            ScheduledDate = null,
            GamesToDraft = 0,
            CounterPicksToDraft = 0,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake",
            AdditionalSlots = new LeagueSlotListsRequest { StandardGameSlots = [existingSlot], CounterPickSlots = [] },
        }));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(after.Drafts, Has.Count.EqualTo(1));
            Assert.That(after.Settings.Slots.StandardGameSlots.Select(DescribeSlot), Is.EqualTo(before.Settings.Slots.StandardGameSlots.Select(DescribeSlot)));
        }
    }
}
