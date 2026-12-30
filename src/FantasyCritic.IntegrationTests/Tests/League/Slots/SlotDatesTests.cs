using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.Lib.BusinessLogicFunctions;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.League.Slots;

/// <summary>
/// Slots with an opening date (the first day a game can go in) or a closing date (the first day one can't). Slot 0 is
/// regular and slot 1 has the date. Every test starts on a Monday, and bids process the Saturday after it.
/// </summary>
[TestFixture]
public class SlotDatesTests : IntegrationTestBase
{
    private static readonly LeagueScenario TwoSlots = Scenario("SlotDates", 2, 0, [], gamesToDraft: 1);

    private ApiSession _adminSession = null!;
    private DateTimeOffset _monday;

    [SetUp]
    public async Task SetUp()
    {
        _adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(_adminSession);
        var year = await LeagueTestHelpers.GetOpenYearAsync(_adminSession);
        _monday = Enumerable.Range(8, 7).Select(day => new DateTimeOffset(year, 1, day, 12, 0, 0, TimeSpan.Zero)).Single(x => x.DayOfWeek == DayOfWeek.Monday);
        await _adminSession.Admin.SetInitialTimeAsync(new SetTimeRequest { NewTime = _monday });
    }

    [TearDown]
    public void TearDown() => _adminSession.Dispose();

    [Test]
    public async Task ASlotTakesAGameFromItsOpeningDate()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, TwoSlots, NewUser);
        await SetDatesOnSlotOneAsync(league, opens: Day(1), closes: null);
        var publisher = league.Publishers[0];
        var games = await GetAvailableGamesAsync(league, 2);
        await ClaimAsync(league, publisher, games[0]);

        var dayBefore = await TryClaimAsync(league, publisher, games[1]);
        await AdvanceToDayAsync(1);
        var game = await ClaimAsync(league, publisher, games[1]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dayBefore.Success, Is.False);
            Assert.That(dayBefore.Errors, Has.Some.Contains("open game spaces are filled"));
            Assert.That(GetPlacements(await league.GetLeagueYearAsync())[game.PublisherGameID], Is.EqualTo("1"));
        }
    }

    [Test]
    public async Task ASlotTakesNoGameFromItsClosingDate()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, TwoSlots, NewUser);
        await SetDatesOnSlotOneAsync(league, opens: null, closes: Day(1));
        var games = await GetAvailableGamesAsync(league, 4);
        await ClaimAsync(league, league.Publishers[0], games[0]);
        await ClaimAsync(league, league.Publishers[1], games[1]);

        await ClaimAsync(league, league.Publishers[0], games[2]);
        await AdvanceToDayAsync(1);
        var onClosingDate = await TryClaimAsync(league, league.Publishers[1], games[3]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(onClosingDate.Success, Is.False);
            Assert.That(onClosingDate.Errors, Has.Some.Contains("open game spaces are filled"));
        }
    }

    // What matters is the day the bid processes, not the day it's placed.
    [TestCase(5, false)]
    [TestCase(6, true)]
    public async Task ABidIsRefusedWhenTheOnlyOpenSlotClosesBeforeItProcesses(int daysUntilClosing, bool accepted)
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, TwoSlots, NewUser);
        await league.DraftToCompletionAsync();
        await SetDatesOnSlotOneAsync(league, opens: null, closes: Day(daysUntilClosing));
        var game = (await GetAvailableGamesAsync(league, 1)).Single();

        var bid = await LeaguePickupActions.TryPlaceBidAsync(league.Publishers[0], game.MasterGameID, 1, false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bid.Success, Is.EqualTo(accepted));
            Assert.That(bid.Errors, accepted ? Is.Empty : Does.Contain(BidSlotPathFunctions.NoSlotPathError));
        }
    }

    [Test]
    public async Task AGameInAClosedSlotCanStayOrLeave_ButNothingCanMoveIn()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, TwoSlots, NewUser);
        await EditSettingsAsync(league, s => s.Slots.StandardGameSlots.Add(LeagueSlotLists.NewSlot()));
        await SetDatesOnSlotOneAsync(league, opens: null, closes: Day(1));
        var publisher = league.Publishers[0];
        var games = await GetAvailableGamesAsync(league, 2);
        var first = await ClaimAsync(league, publisher, games[0]);
        var inClosedSlot = await ClaimAsync(league, publisher, games[1]);
        await AdvanceToDayAsync(1);

        await ReorderAsync(league, publisher, new Dictionary<string, Guid?> { ["0"] = null, ["2"] = first.PublisherGameID });
        var afterMovingTheOther = GetPlacements(await league.GetLeagueYearAsync());
        await ReorderAsync(league, publisher, new Dictionary<string, Guid?> { ["0"] = inClosedSlot.PublisherGameID, ["1"] = null });
        var afterLeaving = GetPlacements(await league.GetLeagueYearAsync());
        var exception = Assert.ThrowsAsync<ApiException>(() => ReorderAsync(league, publisher, new Dictionary<string, Guid?> { ["0"] = null, ["1"] = inClosedSlot.PublisherGameID }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(afterMovingTheOther[first.PublisherGameID], Is.EqualTo("2"));
            Assert.That(afterMovingTheOther[inClosedSlot.PublisherGameID], Is.EqualTo("1"));
            Assert.That(afterLeaving[inClosedSlot.PublisherGameID], Is.EqualTo("0"));
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain("closed or hasn't opened yet"));
        }
    }

    [Test]
    public async Task ATradeIsRefusedWhenItsGameWouldNeedAClosedSlot()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, TwoSlots, NewUser);
        await SetDatesOnSlotOneAsync(league, opens: null, closes: Day(1));
        var games = await GetAvailableGamesAsync(league, 4);
        var proposer = league.Publishers[0];
        var counterParty = league.Publishers[1];
        await ClaimAsync(league, proposer, games[0]);
        var proposerSends = await ClaimAsync(league, proposer, games[1]);
        await ClaimAsync(league, counterParty, games[2]);
        var counterPartySends = await ClaimAsync(league, counterParty, games[3]);
        await AdvanceToDayAsync(1);
        var before = await league.GetLeagueYearAsync();

        var exception = Assert.ThrowsAsync<ApiException>(() => ExecuteTradeAsync(league, proposer, counterParty, proposerSends, counterPartySends));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain("Cannot find an appropriate slot for"));
            Assert.That(GetPlacements(await league.GetLeagueYearAsync()), Is.EquivalentTo(GetPlacements(before)));
        }
    }

    private DateTimeOffset Day(int daysAfterMonday) => new DateTimeOffset(_monday.Date, TimeSpan.Zero).AddDays(daysAfterMonday);

    private Task AdvanceToDayAsync(int daysAfterMonday) =>
        _adminSession.Admin.SetTimeAsync(new SetTimeRequest { NewTime = _monday.AddDays(daysAfterMonday) });

    private static Task SetDatesOnSlotOneAsync(LeagueFixture league, DateTimeOffset? opens, DateTimeOffset? closes) =>
        EditSettingsAsync(league, s =>
        {
            var slot = s.Slots.StandardGameSlots.ElementAt(1);
            slot.CanBeFilledStartingOnDate = opens;
            slot.CannotBeFilledStartingOnDate = closes;
        });
}
