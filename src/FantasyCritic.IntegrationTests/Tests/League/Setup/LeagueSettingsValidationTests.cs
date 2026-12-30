using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Setup;

/// <summary>
/// The server's limits on a league year's settings: no more counter picks than standard games, however the league gets
/// them, and a minimum bid from 0 to 100.
/// </summary>
[TestFixture]
public class LeagueSettingsValidationTests : IntegrationTestBase
{
    private const string TooManyCounterPicks = "You cannot have more counter pick slots than standard game slots.";

    private static CreateLeagueRequest CreateRequest(LeagueYearSettingsRequest settings) => new()
    {
        LeagueName = $"TestLeague-{Guid.NewGuid():N}"[..30],
        PublicLeague = false,
        TestLeague = true,
        CustomRulesLeague = false,
        LeagueYearSettings = settings,
        Drafts = LeagueScenarios.Standard.BuildDraftSettings().ToList(),
    };

    private async Task<ApiSession> NewManagerAsync()
    {
        var (email, password, displayName) = NewUser();
        var session = new ApiSession(Factory);
        await session.RegisterAsync(email, password, displayName);
        return session;
    }

    [Test]
    public async Task CreateLeague_WithAsManyCounterPicksAsStandardGames_IsAccepted()
    {
        using var session = await NewManagerAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(session);
        var settings = LeagueScenarios.Standard.BuildSettings(year);
        settings.Slots = LeagueSlotLists.New(LeagueScenarios.Standard.StandardGames, LeagueScenarios.Standard.StandardGames);

        var leagueID = await session.LeagueManager.CreateLeagueAsync(CreateRequest(settings));

        var created = await session.League.GetLeagueYearOptionsAsync(leagueID, year);
        Assert.That(created.Slots.CounterPickSlots, Has.Count.EqualTo(LeagueScenarios.Standard.StandardGames));
    }

    [Test]
    public async Task CreateLeague_WithMoreCounterPicksThanStandardGames_IsRefused()
    {
        using var session = await NewManagerAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(session);
        var settings = LeagueScenarios.Standard.BuildSettings(year);
        settings.Slots = LeagueSlotLists.New(LeagueScenarios.Standard.StandardGames, LeagueScenarios.Standard.StandardGames + 1);

        var exception = Assert.ThrowsAsync<ApiException>(() => session.LeagueManager.CreateLeagueAsync(CreateRequest(settings)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain(TooManyCounterPicks));
        }
    }

    [Test]
    public async Task CreateLeague_WithMinimumBidOver100_IsRefused()
    {
        using var session = await NewManagerAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(session);
        var settings = LeagueScenarios.Standard.BuildSettings(year);
        settings.MinimumBidAmount = 101;

        var exception = Assert.ThrowsAsync<ApiException>(() => session.LeagueManager.CreateLeagueAsync(CreateRequest(settings)));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain("MinimumBidAmount"));
        }
    }

    [Test]
    public async Task EditLeagueYear_WithMoreCounterPicksThanStandardGames_IsRefused()
    {
        using var session = await NewManagerAsync();
        var year = await LeagueTestHelpers.GetOpenYearAsync(session);
        var leagueID = await LeagueTestHelpers.CreateLeagueAsync(session, LeagueScenarios.Standard, year);
        var settings = (await session.League.GetLeagueYearOptionsAsync(leagueID, year)).ToRequest();
        var counterPicksToAdd = settings.Slots.StandardGameSlots.Count + 1 - settings.Slots.CounterPickSlots.Count;
        for (var i = 0; i < counterPicksToAdd; i++)
        {
            settings.Slots.CounterPickSlots.Add(LeagueSlotLists.NewSlot());
        }

        var exception = Assert.ThrowsAsync<ApiException>(() => session.LeagueManager.EditLeagueYearSettingsAsync(new EditLeagueYearRequest
        {
            LeagueID = leagueID,
            Year = year,
            LeagueYearName = null,
            LeagueYearSettings = settings,
            FirstDraft = null,
        }));

        var after = await session.League.GetLeagueYearOptionsAsync(leagueID, year);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain(TooManyCounterPicks));
            Assert.That(after.Slots.CounterPickSlots, Has.Count.EqualTo(LeagueScenarios.Standard.CounterPicks));
        }
    }
}
