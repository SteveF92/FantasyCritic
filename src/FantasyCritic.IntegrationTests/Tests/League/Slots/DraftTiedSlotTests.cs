using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.IntegrationTests.Tests.League.MultiDraft;
using FantasyCritic.Lib.BusinessLogicFunctions;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.League.Slots;

/// <summary>
/// Slots tied to a later draft. The manager adds the draft first and then its slots on Edit League, and nothing can go
/// into them until that draft starts.
/// </summary>
[TestFixture]
public class DraftTiedSlotTests : IntegrationTestBase
{
    // One regular slot and one counter-pick slot, both filled by the first draft.
    private static readonly LeagueScenario OneSlotOfEachKind = new()
    {
        Name = "DraftTiedSlots",
        PlayerCount = 2,
        StandardGames = 1,
        GamesToDraft = 1,
        CounterPicks = 1,
        CounterPicksToDraft = 1,
        CounterPicksBlockDrops = false,
        EnableBids = true,
    };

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
    public async Task ATieIsSavedAndKeptByALaterEdit_AndGoesWithItsDraft()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSlotOfEachKind, NewUser);
        await AddSecondDraftWithTiedSlotsAsync(league);
        var secondDraftID = (await league.GetLeagueYearAsync()).Drafts.Single(d => d.DraftNumber == 2).DraftID;

        await EditSettingsAsync(league, s => s.MinimumBidAmount = 7);

        var edited = await league.GetLeagueYearAsync();
        Assert.That(DraftTies(edited), Is.EqualTo(new Guid?[] { null, secondDraftID, null, secondDraftID }));

        await league.Manager.LeagueManager.DeleteLeagueDraftAsync(new DeleteLeagueDraftRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            DraftID = secondDraftID,
        });

        var withoutTheDraft = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(DraftTies(withoutTheDraft), Is.EqualTo(new Guid?[] { null, null, null, null }), "The slots stay, open to any game.");
            Assert.That(withoutTheDraft.Drafts, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task ATieToADraftTheLeagueDoesNotHave_IsRefused()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSlotOfEachKind, NewUser);

        var exception = Assert.ThrowsAsync<ApiException>(() => EditSettingsAsync(league, s => s.Slots.StandardGameSlots.Add(NewTiedSlot())));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(exception.Response, Does.Contain("Draft not found."));
            Assert.That((await league.GetLeagueYearAsync()).Settings.Slots.StandardGameSlots, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task UntilItsDraftStarts_NothingCanGoIntoATiedSlot()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, OneSlotOfEachKind, NewUser);
        await league.DraftToCompletionAsync();
        await AddSecondDraftWithTiedSlotsAsync(league);
        var publisher = league.Publishers[0];
        var draftedGame = GetPublisher(await league.GetLeagueYearAsync(), publisher.PublisherID).Games.Single(g => !g.CounterPick);

        var available = await publisher.Session.League.TopAvailableGamesAsync(league.Year, league.LeagueID, publisher.PublisherID, null);
        var game = available.First(g => !g.Taken && !g.IsReleased).MasterGame;
        var claim = await TryClaimAsync(league, publisher, game);
        var bid = await LeaguePickupActions.TryPlaceBidAsync(publisher, game.MasterGameID, 1, false);
        var moveException = Assert.ThrowsAsync<ApiException>(() => ReorderAsync(league, publisher,
            new Dictionary<string, Guid?> { ["0"] = null, ["1"] = draftedGame.PublisherGameID }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(available.Select(g => g.IsEligibleInOpenSlot), Has.All.False);
            Assert.That(claim.Success, Is.False);
            Assert.That(claim.Errors, Has.Some.Contains("open game spaces are filled"));
            Assert.That(bid.Success, Is.False);
            Assert.That(bid.Errors, Does.Contain(BidSlotPathFunctions.NoSlotPathError));
            Assert.That(moveException!.StatusCode, Is.EqualTo(400));
            Assert.That(moveException.Response, Does.Contain("hasn't opened yet"));
        }
    }

    [Test]
    public async Task RemovingAFilledSlot_IsRefusedWhenOnlyTiedSlotsAreLeftForItsGame()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, OneSlotOfEachKind, NewUser);
        await league.DraftToCompletionAsync();
        await AddSecondDraftWithTiedSlotsAsync(league);
        var before = await league.GetLeagueYearAsync();

        var exception = Assert.ThrowsAsync<ApiException>(() => EditSettingsAsync(league, s =>
        {
            s.Slots.StandardGameSlots.Remove(s.Slots.StandardGameSlots.First());
            s.Slots.StandardGameSlots.Add(NewTiedSlot());
        }));

        var after = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That(before.Publishers.SelectMany(p => p.Games.Where(g => !g.CounterPick)).Select(g => g.GameName), Has.Some.Matches<string>(name => exception!.Response!.Contains(name)));
            Assert.That(DraftTies(after), Is.EqualTo(DraftTies(before)));
            Assert.That(FilledSlots(after), Is.EqualTo(FilledSlots(before)));
        }
    }

    /// <summary>
    /// The tied slots come first, so a pick that ignored the tie would take them. Everyone auto-drafts.
    /// </summary>
    [Test]
    public async Task AutoDraft_PicksAroundTiedSlots_UntilTheirDraftStarts()
    {
        await using var league = await LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, OneSlotOfEachKind, NewUser);
        await MultiDraftTestScenario.CreateSecondDraftAsync(league, gamesToDraft: 1, counterPicksToDraft: 1, additionalStandardGames: 0, additionalCounterPicks: 0);
        await EditSettingsAsync(league, s =>
        {
            s.Slots.StandardGameSlots.Insert(0, NewTiedSlot());
            s.Slots.CounterPickSlots.Insert(0, NewTiedSlot());
        });
        foreach (var publisher in league.Publishers)
        {
            await publisher.Session.League.SetAutoDraftAsync(new SetAutoDraftRequest { PublisherID = publisher.PublisherID, Mode = "All", OnlyDraftFromWatchlist = false });
        }

        await league.Manager.LeagueManager.StartDraftAsync(new StartDraftRequest { LeagueID = league.LeagueID, Year = league.Year });

        var afterFirstDraft = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(afterFirstDraft.Drafts.OrderBy(d => d.DraftNumber).Select(d => d.PlayStatus), Is.EqualTo(new[] { "DraftFinal", "NotStartedDraft" }));
            Assert.That(FilledSlots(afterFirstDraft), Is.All.EqualTo(new[] { "1", "CP 1" }));
        }

        await MultiDraftTestScenario.SetDraft2OrderAsync(league);
        await MultiDraftTestScenario.StartDraft2Async(league);

        var afterSecondDraft = await league.GetLeagueYearAsync();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(afterSecondDraft.Drafts.Select(d => d.PlayStatus), Has.All.EqualTo("DraftFinal"));
            Assert.That(FilledSlots(afterSecondDraft), Is.All.EqualTo(new[] { "0", "1", "CP 0", "CP 1" }));
        }

        AssertSlotsAreConsistent(afterSecondDraft);
    }

    private static LeagueSlotRequest NewTiedSlot()
    {
        var slot = LeagueSlotLists.NewSlot();
        slot.OpensStartingWithDraftNumber = 2;
        return slot;
    }

    private static async Task AddSecondDraftWithTiedSlotsAsync(LeagueFixture league)
    {
        await MultiDraftTestScenario.CreateSecondDraftAsync(league, gamesToDraft: 1, counterPicksToDraft: 1, additionalStandardGames: 0, additionalCounterPicks: 0);
        await EditSettingsAsync(league, s =>
        {
            s.Slots.StandardGameSlots.Add(NewTiedSlot());
            s.Slots.CounterPickSlots.Add(NewTiedSlot());
        });
    }

    private static Guid?[] DraftTies(LeagueYearViewModel leagueYear) =>
        leagueYear.Settings.Slots.StandardGameSlots.Concat(leagueYear.Settings.Slots.CounterPickSlots).Select(s => s.OpensStartingWithDraftID).ToArray();

    private static string[][] FilledSlots(LeagueYearViewModel leagueYear) =>
        leagueYear.Publishers.Select(p => p.GameSlots.Where(s => s.PublisherGame is not null).Select(DescribeSlot).ToArray()).ToArray();
}
