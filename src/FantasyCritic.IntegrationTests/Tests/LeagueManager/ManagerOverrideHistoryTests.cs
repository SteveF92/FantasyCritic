using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.LeagueManager;

/// <summary>
/// A manager's override of a game's eligibility, tags or release status, and clearing it again, each take effect and
/// add one entry to the league's history.
/// </summary>
[TestFixture]
public class ManagerOverrideHistoryTests : IntegrationTestBase
{
    private static readonly LeagueScenario OverrideScenario = Scenario("ManagerOverrides", 4, 1, []);

    [Test]
    public async Task EligibilityOverride_IsSetAndCleared_WithHistory()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OverrideScenario, NewUser);
        var game = (await GetAvailableGamesAsync(league, 1)).Single();

        await SetEligibilityAsync(false);
        var afterSet = await league.GetLeagueYearAsync();
        await SetEligibilityAsync(null);
        var afterClear = await league.GetLeagueYearAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(afterSet.EligibilityOverrides.Single().MasterGame.MasterGameID, Is.EqualTo(game.MasterGameID));
            Assert.That(afterSet.EligibilityOverrides.Single().Eligible, Is.False);
            Assert.That(afterClear.EligibilityOverrides, Is.Empty);
            Assert.That(await CountActionsAsync(league, "Eligibility Setting Changed"), Is.EqualTo(2));
        }

        Task SetEligibilityAsync(bool? eligible) =>
            league.Manager.LeagueManager.SetGameEligibilityOverrideAsync(new EligibilityOverrideRequest
            {
                LeagueID = league.LeagueID,
                Year = league.Year,
                MasterGameID = game.MasterGameID,
                Eligible = eligible,
            });
    }

    [Test]
    public async Task TagOverride_IsSetAndCleared_WithHistory()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OverrideScenario, NewUser);
        var game = (await GetAvailableGamesAsync(league, 1)).Single();
        var tag = game.Tags.SequenceEqual([Remake]) ? NewGame : Remake;

        await SetTagsAsync(league, game, tag);
        var afterSet = await league.GetLeagueYearAsync();
        await SetTagsAsync(league, game);
        var afterClear = await league.GetLeagueYearAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(afterSet.TagOverrides.Single().Tags, Is.EqualTo(new[] { tag }));
            Assert.That(afterClear.TagOverrides, Is.Empty);
            Assert.That(await CountActionsAsync(league, "Tags Overriden"), Is.EqualTo(1));
            Assert.That(await CountActionsAsync(league, "Tags Override Cleared"), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task WillNotRelease_IsSetAndCleared_WithHistory()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OverrideScenario, NewUser);
        var game = (await GetTaggedGamesAsync(league, NewGame)).Single();
        var publisher = league.Publishers[0];
        var publisherGame = await ClaimAsync(league, publisher, game);

        await SetWillNotReleaseAsync(true);
        var afterSet = await league.GetLeagueYearAsync();
        await SetWillNotReleaseAsync(false);
        var afterClear = await league.GetLeagueYearAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetPublisher(afterSet, publisher.PublisherID).Games.Single().ManualWillNotRelease, Is.True);
            Assert.That(GetPublisher(afterClear, publisher.PublisherID).Games.Single().ManualWillNotRelease, Is.False);
            Assert.That(await CountActionsAsync(league, "'Will not release' Overridden"), Is.EqualTo(2));
        }

        Task SetWillNotReleaseAsync(bool willNotRelease) =>
            league.Manager.LeagueManager.ManuallySetWillNotReleaseAsync(new ManualPublisherGameWillNotReleaseRequest
            {
                PublisherID = publisher.PublisherID,
                PublisherGameID = publisherGame.PublisherGameID,
                WillNotRelease = willNotRelease,
            });
    }

    private static async Task<int> CountActionsAsync(LeagueFixture league, string actionType)
    {
        var actions = await league.Manager.League.GetLeagueActionsAsync(league.LeagueID, league.Year);
        return actions.Count(a => a.ActionType == actionType);
    }
}
