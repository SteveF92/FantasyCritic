using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.LeagueManager;

/// <summary>
/// A manager sets and clears many manual critic scores at once, by master game. Every publisher game in the league year
/// for that master game changes, standard or counter pick, the fantasy points follow, and the league's history gets one
/// entry listing the changes.
/// </summary>
[TestFixture]
public class BulkManualCriticScoreTests : IntegrationTestBase
{
    private static readonly LeagueScenario BulkScoreScenario = Scenario("BulkManualCriticScore", 3, 1, []);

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
    public async Task Scores_AreSetOnStandardGamesAndCounterPicks_AndPointsFollow()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BulkScoreScenario, NewUser);
        var games = await GetAvailableGamesAsync(league, 3);
        var (owner, rival) = (league.Publishers[0], league.Publishers[1]);
        var counterPicked = await ClaimAsync(league, owner, games[0]);
        var counterPick = await ClaimAsync(league, rival, games[0], counterPick: true);
        var rivalGame = await ClaimAsync(league, rival, games[1]);
        var notInRequest = await ClaimAsync(league, owner, games[2]);

        await BulkUpdateAsync(league, league.Manager, Score(games[0], 85.5m), Score(games[1], 72m));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            AssertManualScore(after, counterPicked, 85.5m, 15.5m);
            AssertManualScore(after, counterPick, 85.5m, -15.5m);
            AssertManualScore(after, rivalGame, 72m, 2m);
            AssertNoManualScore(after, notInRequest);
            Assert.That(GetPublisher(after, owner.PublisherID).TotalFantasyPoints, Is.EqualTo(15.5m));
            Assert.That(GetPublisher(after, rival.PublisherID).TotalFantasyPoints, Is.EqualTo(-13.5m));
            await AssertBulkActionAsync(league, $"Manually set critic score for {games[0].GameName} to 85.5 (previously did not have a score).",
                $"Manually set critic score for {games[1].GameName} to 72 (previously did not have a score).");
        }
    }

    [Test]
    public async Task NullScore_ClearsTheManualScore_AndUnchangedGamesAreNotInTheHistory()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BulkScoreScenario, NewUser);
        var games = await GetAvailableGamesAsync(league, 3);
        var publisher = league.Publishers[0];
        var toClear = await ClaimAsync(league, publisher, games[0]);
        var toKeep = await ClaimAsync(league, publisher, games[1]);
        var neverScored = await ClaimAsync(league, publisher, games[2]);

        // Scored through the one-game endpoint, since the two set the same score.
        await ScoreSingleGameAsync(league, publisher, toClear, 90m);
        await ScoreSingleGameAsync(league, publisher, toKeep, 80m);
        var before = await league.GetLeagueYearAsync();

        await BulkUpdateAsync(league, league.Manager, Score(games[0], null), Score(games[1], 80m), Score(games[2], null));
        // The same scores again change nothing, so they add no second entry.
        await BulkUpdateAsync(league, league.Manager, Score(games[0], null), Score(games[1], 80m), Score(games[2], null));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            AssertManualScore(before, toClear, 90m, 20m);
            AssertManualScore(before, toKeep, 80m, 10m);
            AssertNoManualScore(after, toClear);
            AssertManualScore(after, toKeep, 80m, 10m);
            AssertNoManualScore(after, neverScored);
            Assert.That(GetPublisher(after, publisher.PublisherID).TotalFantasyPoints, Is.EqualTo(10m));
            Assert.That((await GetScoreActionsAsync(league)).Where(a => a.PublisherName == publisher.PublisherName).Select(a => a.Description),
                Is.EquivalentTo(new[]
                {
                    $"Manually set critic score for {games[0].GameName} to 90 (previously did not have a score).",
                    $"Manually set critic score for {games[1].GameName} to 80 (previously did not have a score).",
                }), "Each single-game score has its own entry, under the publisher.");
            await AssertBulkActionAsync(league, $"Cleared manual critic score for {games[0].GameName} (was 90).");
        }
    }

    [Test]
    public async Task ChangingAManualScore_ShowsThePreviousScoreInTheHistory()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BulkScoreScenario, NewUser);
        var game = (await GetAvailableGamesAsync(league, 1)).Single();
        var publisher = league.Publishers[0];
        var publisherGame = await ClaimAsync(league, publisher, game);
        await ScoreSingleGameAsync(league, publisher, publisherGame, 85.4567m);

        await BulkUpdateAsync(league, league.Manager, Score(game, 90m));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            AssertManualScore(after, publisherGame, 90m, 20m);
            await AssertBulkActionAsync(league, $"Manually set critic score for {game.GameName} to 90 (was 85.4567).");
        }
    }

    [Test]
    public async Task WhenAGameAndItsCounterPickHadDifferentScores_TheHistorySaysWhichIsWhich()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BulkScoreScenario, NewUser);
        var games = await GetAvailableGamesAsync(league, 2);
        var (owner, firstRival, secondRival) = (league.Publishers[0], league.Publishers[1], league.Publishers[2]);
        var bothChange = await ClaimAsync(league, owner, games[0]);
        var bothChangeCounterPick = await ClaimAsync(league, firstRival, games[0], counterPick: true);
        var onlyThisChanges = await ClaimAsync(league, owner, games[1]);
        var alreadyScoredCounterPick = await ClaimAsync(league, secondRival, games[1], counterPick: true);
        await ScoreSingleGameAsync(league, owner, bothChange, 60m);
        await ScoreSingleGameAsync(league, firstRival, bothChangeCounterPick, 90m);
        await ScoreSingleGameAsync(league, secondRival, alreadyScoredCounterPick, 80m);

        await BulkUpdateAsync(league, league.Manager, Score(games[0], 80m), Score(games[1], 80m));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            AssertManualScore(after, bothChange, 80m, 10m);
            AssertManualScore(after, bothChangeCounterPick, 80m, -10m);
            AssertManualScore(after, onlyThisChanges, 80m, 10m);
            AssertManualScore(after, alreadyScoredCounterPick, 80m, -10m);
            await AssertBulkActionAsync(league,
                $"Manually set critic score for {owner.PublisherName}'s standard pick of {games[0].GameName} to 80 (was 60).",
                $"Manually set critic score for {firstRival.PublisherName}'s counter pick of {games[0].GameName} to 80 (was 90).",
                $"Manually set critic score for {owner.PublisherName}'s standard pick of {games[1].GameName} to 80 (previously did not have a score).");
        }
    }

    [Test]
    public async Task GamesNotInTheLeague_AreSkipped_AndOtherLeaguesAreUntouched()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BulkScoreScenario, NewUser);
        await using var otherLeague = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BulkScoreScenario, NewUser);
        var games = await GetAvailableGamesAsync(league, 2);
        var publisher = league.Publishers[0];
        var scored = await ClaimAsync(league, publisher, games[0]);
        var sameGameInOtherLeague = await ClaimAsync(otherLeague, otherLeague.Publishers[0], games[0]);
        var unlistedClaim = await league.Manager.LeagueManager.ManagerClaimGameAsync(new ClaimGameRequest
        {
            PublisherID = publisher.PublisherID,
            GameName = "Unlisted Game",
            MasterGameID = null,
            CounterPick = false,
            ManagerOverride = true,
            AllowIneligibleSlot = false,
        });
        Assert.That(unlistedClaim.Success, Is.True, string.Join("; ", unlistedClaim.Errors));

        var nonexistentGame = new ManualCriticScoreUpdateRequest { MasterGameID = Guid.NewGuid(), CriticScore = 95m };
        await BulkUpdateAsync(league, league.Manager, nonexistentGame, Score(games[1], 95m), Score(games[0], 75m));

        var after = await league.GetLeagueYearAsync();
        var otherAfter = await otherLeague.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            AssertManualScore(after, scored, 75m, 5m);
            AssertNoManualScore(after, GetPublisher(after, publisher.PublisherID).Games.Single(g => g.MasterGame is null));
            AssertNoManualScore(otherAfter, sameGameInOtherLeague);
            await AssertBulkActionAsync(league, $"Manually set critic score for {games[0].GameName} to 75 (previously did not have a score).");
        }
    }

    [Test]
    public async Task ADuplicateGame_OrANonManager_IsRejected_AndNothingChanges()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BulkScoreScenario, NewUser);
        var games = await GetAvailableGamesAsync(league, 2);
        var publisher = league.Publishers[1];
        var firstGame = await ClaimAsync(league, publisher, games[0]);
        var secondGame = await ClaimAsync(league, publisher, games[1]);
        using var signedOut = new ApiSession(Factory);

        var duplicateStatusCode = await CaptureApiStatusCodeAsync(() =>
            BulkUpdateAsync(league, league.Manager, Score(games[0], 80m), Score(games[1], 80m), Score(games[0], 90m)));
        var nonManagerStatusCode = await CaptureApiStatusCodeAsync(() =>
            BulkUpdateAsync(league, publisher.Session, Score(games[0], 80m)));
        var signedOutStatusCode = await CaptureApiStatusCodeAsync(() =>
            BulkUpdateAsync(league, signedOut, Score(games[0], 80m)));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(duplicateStatusCode, Is.EqualTo(400));
            Assert.That(nonManagerStatusCode, Is.EqualTo(403));
            Assert.That(signedOutStatusCode, Is.EqualTo(401));
            AssertNoManualScore(after, firstGame);
            AssertNoManualScore(after, secondGame);
            Assert.That(await GetScoreActionsAsync(league), Is.Empty);
        }
    }

    private static ManualCriticScoreUpdateRequest Score(MasterGameYearViewModel game, decimal? score) =>
        new() { MasterGameID = game.MasterGameID, CriticScore = score };

    private static Task BulkUpdateAsync(LeagueFixture league, ApiSession session, params ManualCriticScoreUpdateRequest[] scoreUpdates) =>
        session.LeagueManager.BulkManualCriticScoreUpdateAsync(new BulkManualCriticScoreUpdateRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            ScoreUpdates = scoreUpdates.ToList(),
        });

    private static Task ScoreSingleGameAsync(LeagueFixture league, TestPublisher publisher, PublisherGameViewModel game, decimal score) =>
        league.Manager.LeagueManager.ManuallyScorePublisherGameAsync(new ManualPublisherGameScoreRequest
        {
            PublisherID = publisher.PublisherID,
            PublisherGameID = game.PublisherGameID,
            ManualCriticScore = score,
        });

    private static void AssertManualScore(LeagueYearViewModel leagueYear, PublisherGameViewModel game, decimal criticScore, decimal fantasyPoints)
    {
        var current = GetGame(leagueYear, game);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(current.ManualCriticScore, Is.True, $"{game.GameName} should have a manual score.");
            Assert.That(current.CriticScore, Is.EqualTo(criticScore), $"{game.GameName} has the wrong critic score.");
            Assert.That(current.FantasyPoints, Is.EqualTo(fantasyPoints), $"{game.GameName} has the wrong fantasy points.");
        }
    }

    private static void AssertNoManualScore(LeagueYearViewModel leagueYear, PublisherGameViewModel game)
    {
        var current = GetGame(leagueYear, game);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(current.ManualCriticScore, Is.False, $"{game.GameName} should have no manual score.");
            Assert.That(current.FantasyPoints, Is.Null, $"{game.GameName} should have no fantasy points.");
        }
    }

    private static PublisherGameViewModel GetGame(LeagueYearViewModel leagueYear, PublisherGameViewModel game) =>
        leagueYear.Publishers.SelectMany(p => p.Games).Single(g => g.PublisherGameID == game.PublisherGameID);

    /// <summary>
    /// Checks the league has exactly one bulk entry, under the manager, with one bullet for each of <paramref name="changes"/>.
    /// </summary>
    private static async Task AssertBulkActionAsync(LeagueFixture league, params string[] changes)
    {
        var bulkActions = (await GetScoreActionsAsync(league)).Where(a => a.PublisherName == "Manager").ToList();
        Assert.That(bulkActions, Has.Count.EqualTo(1), "A bulk update should add one history entry.");
        Assert.That(bulkActions.SelectMany(a => a.Description.Split('\n')), Is.EquivalentTo(changes.Select(c => $"• {c}")));
    }

    private static async Task<IReadOnlyList<LeagueActionViewModel>> GetScoreActionsAsync(LeagueFixture league)
    {
        var actions = await league.Manager.League.GetLeagueActionsAsync(league.LeagueID, league.Year);
        return actions.Where(a => a.Description.Contains("critic score")).ToList();
    }

    private static async Task<int?> CaptureApiStatusCodeAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (ApiException ex)
        {
            return ex.StatusCode;
        }
    }
}
