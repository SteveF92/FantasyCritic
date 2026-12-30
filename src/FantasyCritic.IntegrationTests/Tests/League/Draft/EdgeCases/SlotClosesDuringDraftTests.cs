using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.IntegrationTests.Tests.League.MultiDraft;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Draft.EdgeCases;

/// <summary>
/// The draft is waiting on a player when the only slot they have left closes. Nothing happens at that moment, so the
/// skip is saved by whoever acts next.
/// </summary>
[TestFixture]
public class SlotClosesDuringDraftTests : IntegrationTestBase
{
    private ApiSession _adminSession = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(_adminSession);
    }

    [OneTimeTearDown]
    public void TearDown() => _adminSession.Dispose();

    [Test]
    public async Task TheNextPlayersPick_CountsAsTheirOwnTurn_AndTheFirstPlayerIsSkipped()
    {
        // Snake order: P1, P2, P2, P1. P2 already has a game, so for their second pick only the closing slot is left.
        await using var league = await StartDraftWithAClosingSlotAsync(regularSlots: 2, gamesToDraft: 2);
        var first = league.Publishers[0];
        var second = league.Publishers[1];
        await league.DraftStandardPicksAsync(2);
        await AssertNextToDraftAsync(league, second);

        await CloseTheSlotAsync(league);
        await AssertNextToDraftAsync(league, first);
        await league.DraftStandardPicksAsync(1);

        var after = await league.GetLeagueYearAsync();
        var picks = after.Publishers.SelectMany(p => p.Games.Select(g => (p.PublisherID, g.OverallPickNumber))).Where(x => x.OverallPickNumber.HasValue);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(picks.OrderBy(x => x.OverallPickNumber), Is.EqualTo(new (Guid, int?)[] { (first.PublisherID, 1), (second.PublisherID, 2), (first.PublisherID, 3) }));
            DraftSkipBoundaryScenario.AssertDraftFinal(after);
        }

        await AssertOnlySkipIsAsync(league, second, "auto-skipped for round 2 (standard game)");
    }

    [Test]
    public async Task OnTheLastPick_SkippingIt_SavesTheAutoSkipAndFinishesTheDraft()
    {
        await using var league = await BuildDraftWhoseLastPickHasNoSlotAsync();

        await DraftSkipBoundaryScenario.ManualSkipCurrentPickAsync(league);

        DraftSkipBoundaryScenario.AssertDraftFinal(await league.GetLeagueYearAsync());
        await AssertOnlySkipIsAsync(league, league.Publishers[1], "auto-skipped for round 1 (standard game)");
    }

    [Test]
    public async Task OnTheLastPick_PausingAndResuming_SavesTheAutoSkipAndFinishesTheDraft()
    {
        await using var league = await BuildDraftWhoseLastPickHasNoSlotAsync();

        await SetPauseAsync(league, true);
        Assert.That((await league.GetLeagueYearAsync()).Drafts.Single().PlayStatus, Is.EqualTo("DraftPaused"));
        await SetPauseAsync(league, false);

        DraftSkipBoundaryScenario.AssertDraftFinal(await league.GetLeagueYearAsync());
        await AssertOnlySkipIsAsync(league, league.Publishers[1], "auto-skipped for round 1 (standard game)");
    }

    private async Task<LeagueFixture> BuildDraftWhoseLastPickHasNoSlotAsync()
    {
        var league = await StartDraftWithAClosingSlotAsync(regularSlots: 1, gamesToDraft: 1);
        await league.DraftStandardPicksAsync(1);
        await AssertNextToDraftAsync(league, league.Publishers[1]);
        await CloseTheSlotAsync(league);
        return league;
    }

    /// <summary>
    /// Two players, some regular slots and then one that closes on February 1st, with one of the second player's
    /// regular slots already filled. The draft starts in January.
    /// </summary>
    private async Task<LeagueFixture> StartDraftWithAClosingSlotAsync(int regularSlots, int gamesToDraft)
    {
        var year = await LeagueTestHelpers.GetOpenYearAsync(_adminSession);
        await _adminSession.Admin.SetInitialTimeAsync(new SetTimeRequest { NewTime = new DateTimeOffset(year, 1, 11, 12, 0, 0, TimeSpan.Zero) });

        var scenario = new LeagueScenario
        {
            Name = "SlotClosesDuringDraft",
            PlayerCount = 2,
            StandardGames = regularSlots + 1,
            GamesToDraft = gamesToDraft,
            CounterPicks = 0,
            CounterPicksToDraft = 0,
        };
        var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, scenario, NewUser);
        await SlotTestHelpers.EditSettingsAsync(league, s => s.Slots.StandardGameSlots.Last().CannotBeFilledStartingOnDate = ClosingDate(league));
        await MultiDraftTestScenario.ManagerFillOneStandardSlotAsync(league, league.Publishers[1].PublisherID);
        await league.Manager.LeagueManager.StartDraftAsync(new StartDraftRequest { LeagueID = league.LeagueID, Year = league.Year });
        return league;
    }

    private static DateTimeOffset ClosingDate(LeagueFixture league) => new(league.Year, 2, 1, 0, 0, 0, TimeSpan.Zero);

    private Task CloseTheSlotAsync(LeagueFixture league) =>
        _adminSession.Admin.SetTimeAsync(new SetTimeRequest { NewTime = ClosingDate(league).AddHours(12) });

    private static async Task AssertNextToDraftAsync(LeagueFixture league, TestPublisher publisher)
    {
        var leagueYear = await league.GetLeagueYearAsync();
        Assert.That(leagueYear.Publishers.Where(p => p.NextToDraft).Select(p => p.PublisherID), Is.EqualTo(new[] { publisher.PublisherID }));
    }

    private static Task SetPauseAsync(LeagueFixture league, bool pause) =>
        league.Manager.LeagueManager.SetDraftPauseAsync(new DraftPauseRequest { LeagueID = league.LeagueID, Year = league.Year, Pause = pause });

    private static async Task AssertOnlySkipIsAsync(LeagueFixture league, TestPublisher publisher, string description)
    {
        var actions = await league.Manager.League.GetLeagueActionsAsync(league.LeagueID, league.Year);
        var skips = actions.Where(a => a.ActionType == "Draft Pick Skipped").ToList();
        Assert.That(skips, Has.Count.EqualTo(1));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(skips[0].PublisherName, Is.EqualTo(publisher.PublisherName));
            Assert.That(skips[0].Description, Does.Contain(description));
        }
    }
}
