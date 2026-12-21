using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.LeagueManager;

/// <summary>
/// A manager removing special slots after the draft, with the standard game count unchanged, as the slot editor does:
/// each removed special slot becomes a regular slot after the last regular one, keeping its ID. The games in the
/// special slots that are removed stay in those slots, inside the 8 standard slots.
/// </summary>
[TestFixture]
public class SpecialSlotRemovalTests : IntegrationTestBase
{
    private static readonly LeagueScenario FourSpecialSlots = new()
    {
        Name = "FourSpecialSlots",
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
        SpecialSlotTags = [["NewGame"], ["NewGame"], ["NewGame"], ["NewGame"]],
    };

    [Test]
    public async Task EditLeagueYearSettings_RemovingSpecialSlots_KeepsEveryGameInARealSlot()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, FourSpecialSlots, NewUser);
        await league.DraftToCompletionAsync();
        AssertEveryGameIsInARealSlot(await league.GetLeagueYearAsync());

        await RemoveSpecialSlotsAsync(league, keep: 2);

        var after = await league.GetLeagueYearAsync();
        Assert.That(after.Settings.Slots.SpecialSlots(), Has.Count.EqualTo(2));
        AssertEveryGameIsInARealSlot(after);
    }

    [Test]
    public async Task EditLeagueYearSettings_AfterRemovingSpecialSlots_CanStillChangeStandardGames()
    {
        // Production error: "Cannot figure out slots for LeagueID: ..." once a league has games past its last slot.
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, FourSpecialSlots, NewUser);
        await league.DraftToCompletionAsync();

        await RemoveSpecialSlotsAsync(league, keep: 2);

        var settings = (await league.Manager.League.GetLeagueYearOptionsAsync(league.LeagueID, league.Year)).ToRequest();
        settings.Slots.StandardGameSlots.AddRegularSlots(2);
        await league.Manager.LeagueManager.EditLeagueYearSettingsAsync(new EditLeagueYearRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            LeagueYearName = null,
            LeagueYearSettings = settings,
            FirstDraft = null,
        });

        var after = await league.GetLeagueYearAsync();
        Assert.That(after.Settings.Slots.StandardGameSlots, Has.Count.EqualTo(FourSpecialSlots.StandardGames + 2));
        AssertEveryGameIsInARealSlot(after);
    }

    private static async Task RemoveSpecialSlotsAsync(LeagueFixture league, int keep)
    {
        var settings = (await league.Manager.League.GetLeagueYearOptionsAsync(league.LeagueID, league.Year)).ToRequest();
        foreach (var slot in settings.Slots.SpecialSlots().Skip(keep))
        {
            settings.Slots.StandardGameSlots.Remove(slot);
            slot.Requirements.RequiredTags = [];
            var lastRegularSlotIndex = settings.Slots.StandardGameSlots.ToList().FindLastIndex(x => !x.IsSpecial());
            settings.Slots.StandardGameSlots.Insert(lastRegularSlotIndex + 1, slot);
        }
        await league.Manager.LeagueManager.EditLeagueYearSettingsAsync(new EditLeagueYearRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            LeagueYearName = null,
            LeagueYearSettings = settings,
            FirstDraft = null,
        });
    }

    private static void AssertEveryGameIsInARealSlot(LeagueYearViewModel leagueYear)
    {
        var standardGames = leagueYear.Settings.Slots.StandardGameSlots.Count;
        using (Assert.EnterMultipleScope())
        {
            foreach (var publisher in leagueYear.Publishers)
            {
                IReadOnlyList<PublisherGameViewModel> games = publisher.Games.Where(game => !game.CounterPick).ToList();
                var gamesInSlots = publisher.GameSlots.Count(slot => !slot.LeagueSlot.CounterPick && slot.PublisherGame is not null);

                foreach (var game in games)
                {
                    Assert.That(game.SlotNumber, Is.LessThan(standardGames),
                        $"{publisher.PublisherName}'s '{game.GameName}' is in slot {game.SlotNumber}, past the last of {standardGames} slots.");
                }

                Assert.That(gamesInSlots, Is.EqualTo(games.Count),
                    $"{publisher.PublisherName} has {games.Count} standard games but only {gamesInSlots} show in a slot.");
            }
        }
    }
}
