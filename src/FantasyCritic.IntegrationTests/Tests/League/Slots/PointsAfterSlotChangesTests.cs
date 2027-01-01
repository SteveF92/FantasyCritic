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
/// A game's points depend on its slot, so they have to be right as soon as the slot's rules or the game's slot changes,
/// without waiting for the scheduled update. Bonus points stand in for a real score: a game that isn't eligible in its
/// slot loses them.
/// </summary>
[TestFixture]
public class PointsAfterSlotChangesTests : IntegrationTestBase
{
    // Three regular slots; one counter-pick slot.
    private static readonly LeagueScenario RegularSlots = Scenario("PointsAfterSlotChanges", 3, 1, []);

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
    public async Task EditingASlotAndThenMovingItsGame_UpdatesThePointsEachTime()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, RegularSlots, NewUser);
        var publisher = league.Publishers[0];
        var remake = await ClaimAsync(league, publisher, (await GetTaggedGamesAsync(league, Remake))[0]);
        await GiveBonusPointsAsync(league, publisher, remake, 5);
        Assert.That(await GetPointsAsync(league, publisher), Is.EqualTo((5m, 5m)), "Setup");

        await RequireNewGameInTheFirstSlotAsync(league);
        Assert.That(await GetPointsAsync(league, publisher), Is.EqualTo((0m, 0m)), "The Remake no longer fits its slot.");

        await ReorderAsync(league, publisher, new Dictionary<string, Guid?> { ["0 (NewGame)"] = null, ["1"] = remake.PublisherGameID });
        Assert.That(await GetPointsAsync(league, publisher), Is.EqualTo((5m, 5m)), "The Remake fits a regular slot.");
    }

    [Test]
    public async Task TradingAGameIntoASlotItFits_UpdatesThePoints()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, RegularSlots, NewUser);
        var proposer = league.Publishers[0];
        var counterParty = league.Publishers[1];
        var games = await GetTaggedGamesAsync(league, Remake, Remake);
        var proposerSends = await ClaimAsync(league, proposer, games[0]);
        var counterPartySends = await ClaimAsync(league, counterParty, games[1]);
        await GiveBonusPointsAsync(league, proposer, proposerSends, 5);
        await RequireNewGameInTheFirstSlotAsync(league);
        Assert.That(await GetPointsAsync(league, proposer), Is.EqualTo((0m, 0m)), "Setup");

        await ExecuteTradeAsync(league, proposer, counterParty, proposerSends, counterPartySends);

        Assert.That(await GetPointsAsync(league, counterParty), Is.EqualTo((5m, 5m)), "The Remake takes one of the counter party's regular slots.");
    }

    private static Task GiveBonusPointsAsync(LeagueFixture league, TestPublisher publisher, PublisherGameViewModel game, decimal points) =>
        league.Manager.LeagueManager.ManuallyScorePublisherGameAsync(new ManualPublisherGameScoreRequest
        {
            PublisherID = publisher.PublisherID,
            PublisherGameID = game.PublisherGameID,
            ManualBonusFantasyPoints = points,
        });

    private static Task RequireNewGameInTheFirstSlotAsync(LeagueFixture league) =>
        EditSettingsAsync(league, settings => settings.Slots.StandardGameSlots.First().Requirements.RequiredTags = [NewGame]);

    private static async Task<(decimal? Game, decimal Total)> GetPointsAsync(LeagueFixture league, TestPublisher publisher)
    {
        var viewModel = GetPublisher(await league.GetLeagueYearAsync(), publisher.PublisherID);
        return (viewModel.Games.Single().FantasyPoints, viewModel.TotalFantasyPoints);
    }
}
