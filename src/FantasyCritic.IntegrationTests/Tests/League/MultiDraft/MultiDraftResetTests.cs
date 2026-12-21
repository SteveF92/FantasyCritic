using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.MultiDraft;

/// <summary>
/// Resetting a later draft, in a league without special slots, after a game was picked up between the drafts. Draft
/// picks and pickups both take the lowest open slot, and nothing is picked up while a draft is active, so the reset
/// draft's games sit after every other game and the reset leaves no gap.
/// </summary>
[TestFixture]
public class MultiDraftResetTests : IntegrationTestBase
{
    private static readonly LeagueScenario OneGameInTheFirstDraft = new()
    {
        Name = "MultiDraftReset",
        PlayerCount = 2,
        StandardGames = 1,
        GamesToDraft = 1,
        CounterPicks = 0,
        CounterPicksToDraft = 0,
        PickupSystem = MultiDraftTestScenario.TwoPlayer.PickupSystem,
        ScoringSystem = MultiDraftTestScenario.TwoPlayer.ScoringSystem,
        TradingSystem = MultiDraftTestScenario.TwoPlayer.TradingSystem,
        TiebreakSystem = MultiDraftTestScenario.TwoPlayer.TiebreakSystem,
        ReleaseSystem = MultiDraftTestScenario.TwoPlayer.ReleaseSystem,
        IneligibleGameSystem = MultiDraftTestScenario.TwoPlayer.IneligibleGameSystem,
    };

    [Test]
    public async Task ResettingALaterDraft_LeavesNoGapBehindAPickup()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, OneGameInTheFirstDraft, NewUser);
        await league.DraftToCompletionAsync();
        await MultiDraftTestScenario.CreateSecondDraftAsync(league, gamesToDraft: 1, counterPicksToDraft: 0, additionalStandardGames: 2,
            additionalCounterPicks: 0);
        var pickupPublisher = league.Publishers[0];
        await MultiDraftTestScenario.ManagerFillOneStandardSlotAsync(league, pickupPublisher.PublisherID);
        var beforeDraft = await league.GetLeagueYearAsync();
        var gamesBeforeDraft = SlotTestHelpers.GetPlacements(beforeDraft);
        var secondDraftID = beforeDraft.Drafts.Single(d => d.DraftNumber == 2).DraftID;

        await MultiDraftTestScenario.SetDraft2OrderAsync(league);
        await MultiDraftTestScenario.StartDraft2Async(league);
        await league.DraftStandardPicksAsync(1);
        var duringDraft = await league.GetLeagueYearAsync();
        Assert.That(duringDraft.Publishers.Sum(p => p.Games.Count), Is.EqualTo(gamesBeforeDraft.Count + 1), "Setup: one game picked in the second draft.");

        await league.Manager.LeagueManager.ResetDraftAsync(new ResetDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            DraftID = secondDraftID,
        });

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SlotTestHelpers.GetPlacements(after), Is.EquivalentTo(gamesBeforeDraft),
                "The reset removes only the second draft's pick, and every other game keeps its slot.");
            foreach (var publisher in after.Publishers)
            {
                var filledSlots = publisher.GameSlots.Where(s => s.PublisherGame is not null).Select(s => s.LeagueSlot.SlotNumber);
                Assert.That(filledSlots, Is.EqualTo(Enumerable.Range(0, publisher.Games.Count)),
                    $"{publisher.PublisherName}'s games should fill the first slots, with no gap.");
            }
        }

        SlotTestHelpers.AssertSlotsAreConsistent(after);
    }
}
