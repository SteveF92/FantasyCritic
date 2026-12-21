using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.MultiDraft;

/// <summary>
/// Adding a second draft that adds slots to a drafted roster with special slots. The new slots go after the existing
/// ones, so no game moves, including the games in the special slots.
/// </summary>
[TestFixture]
public class SlotReassignmentTests : IntegrationTestBase
{
    private static readonly LeagueScenario SpecialSlotExpansion = new()
    {
        Name = "SpecialSlotExpansion",
        PlayerCount = 2,
        StandardGames = 8,
        GamesToDraft = 8,
        CounterPicks = 0,
        CounterPicksToDraft = 0,
        UnrestrictedReleaseStatusDroppableGames = 0,
        WillNotReleaseDroppableGames = 0,
        WillReleaseDroppableGames = 0,
        DropOnlyDraftGames = true,
        GrantSuperDrops = false,
        CounterPicksBlockDrops = true,
        AllowMoveIntoIneligible = false,
        MinimumBidAmount = 0,
        EnableBids = false,
        PickupSystem = "SemiPublicBiddingSecretCounterPicks",
        ScoringSystem = "LinearPositive",
        TradingSystem = "NoTrades",
        TiebreakSystem = "LowestProjectedPoints",
        ReleaseSystem = "OnlyNeedsScore",
        IneligibleGameSystem = "DroppableAsWillNotRelease",
        SpecialSlotTags = [["NewGame"], ["NewGame"]],
    };

    [Test]
    public async Task CreateLeagueDraft_WithSlotExpansion_KeepsEveryGameInItsSlot()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(
            Factory, SpecialSlotExpansion, NewUser);

        await league.DraftToCompletionAsync();

        var before = await league.GetLeagueYearAsync();
        var publisher = before.Publishers.First();
        Assert.That(publisher.GameSlots.Where(s => s.LeagueSlot.IsSpecial() && s.PublisherGame is not null).Select(SlotTestHelpers.DescribeSlot),
            Is.EqualTo(new[] { "6 (NewGame)", "7 (NewGame)" }), "Setup: both special slots, the last two, should be filled after a full draft.");

        await league.Manager.LeagueManager.CreateLeagueDraftAsync(new CreateLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            Name = "Expansion Draft",
            ScheduledDate = null,
            GamesToDraft = 2,
            CounterPicksToDraft = 0,
            StandardGameDraftOrderMode = "Snake",
            CounterPickDraftOrderMode = "Snake",
            AdditionalSlots = LeagueSlotLists.New(5, 0),
        });

        var after = await league.GetLeagueYearAsync();
        var publisherAfter = after.Publishers.Single(p => p.PublisherID == publisher.PublisherID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(SpecialSlotExpansion.StandardGames + 5));
            Assert.That(SlotTestHelpers.GetPlacements(after), Is.EquivalentTo(SlotTestHelpers.GetPlacements(before)), "No game should move.");
            Assert.That(publisherAfter.GameSlots.Where(s => s.PublisherGame is null).Select(SlotTestHelpers.DescribeSlot),
                Is.EqualTo(new[] { "8", "9", "10", "11", "12" }), "The new slots should be the open ones, after the special slots.");
        }

        SlotTestHelpers.AssertSlotsAreConsistent(after);
    }
}
