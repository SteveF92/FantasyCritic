using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Draft.EdgeCases;

/// <summary>
/// Adding a counter pick to a league's only draft while it is under way, from Edit League. That is allowed, but changing the
/// counter pick draft style is not, and Edit League changes it along with the number.
/// </summary>
[TestFixture]
public class AddCounterPickDuringDraftTests : IntegrationTestBase
{
    private static readonly LeagueScenario OneOfTwoCounterPicksDrafted = new()
    {
        Name = "AddCounterPickDuringDraft",
        PlayerCount = 2,
        StandardGames = 2,
        GamesToDraft = 2,
        CounterPicks = 2,
        CounterPicksToDraft = 1,
    };

    [Test]
    public async Task WithTheSameStyle_IsSaved()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, OneOfTwoCounterPicksDrafted, NewUser);

        await DraftTwoCounterPicksAsync(league, "Snake");

        var draft = (await league.GetLeagueYearAsync()).Drafts.Single();
        Assert.That((draft.CounterPicksToDraft, draft.CounterPickDraftOrderMode), Is.EqualTo((2, "Snake")));
    }

    [Test]
    public async Task WithTheStyleThatSuitsTheNewNumber_IsRefusedWithItsOwnError()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, OneOfTwoCounterPicksDrafted, NewUser);

        var exception = Assert.ThrowsAsync<ApiException>(() => DraftTwoCounterPicksAsync(league, "Linear"));

        var draft = (await league.GetLeagueYearAsync()).Drafts.Single();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Not.Contain("Cannot edit draft settings once a draft has started."));
            Assert.That((draft.CounterPicksToDraft, draft.CounterPickDraftOrderMode), Is.EqualTo((1, "Snake")));
        }
    }

    private static async Task DraftTwoCounterPicksAsync(LeagueFixture league, string counterPickDraftOrderMode)
    {
        var leagueYear = await league.GetLeagueYearAsync();
        var draft = leagueYear.Drafts.Single();
        await league.Manager.LeagueManager.EditLeagueYearSettingsAsync(new EditLeagueYearRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            LeagueYearSettings = leagueYear.Settings.ToRequest(),
            FirstDraft = new DraftSettingsRequest
            {
                Name = draft.Name,
                ScheduledDate = draft.ScheduledDate,
                GamesToDraft = draft.GamesToDraft,
                CounterPicksToDraft = 2,
                CounterPicksMustBeFromThisDraft = draft.CounterPicksMustBeFromThisDraft,
                StandardGameDraftOrderMode = draft.StandardGameDraftOrderMode,
                CounterPickDraftOrderMode = counterPickDraftOrderMode,
            },
        });
    }
}
