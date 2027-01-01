using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using FantasyCritic.Lib.BusinessLogicFunctions;
using NUnit.Framework;
using static FantasyCritic.IntegrationTests.Helpers.SlotTestHelpers;

namespace FantasyCritic.IntegrationTests.Tests.League.Slots;

/// <summary>
/// A league with two drafts and every kind of slot, played from its first draft to its points: each slot fills as its
/// draft, date or tag allows, through drafts and processed bids, and the scores come out right.
/// </summary>
[TestFixture]
public class MultiDraftSeasonTests : IntegrationTestBase
{
    private static readonly LeagueScenario EverySlotKind = new()
    {
        Name = "MultiDraftSeason",
        PlayerCount = 2,
        GamesToDraft = 2,
        CounterPicksToDraft = 1,
        CounterPicksBlockDrops = false,
        EnableBids = true,
        // Standard slots 0-1 regular, 2 requires New Game, 3 custom scores from draft 2, 4 from draft 2, 5 from April 1st.
        // Counter-pick slots 0 regular, 1 from draft 2.
        BuildSlots = year =>
        {
            var slots = LeagueSlotLists.New(3, 2, [[NewGame]]);
            var fromApril = LeagueSlotLists.NewSlot();
            fromApril.CanBeFilledStartingOnDate = new DateTimeOffset(year, 4, 1, 0, 0, 0, TimeSpan.Zero);
            var customScores = LeagueSlotLists.NewCustomScoringSlot();
            var regular = LeagueSlotLists.NewSlot();
            foreach (var slot in new[] { customScores, regular, fromApril })
            {
                slots.StandardGameSlots.Add(slot);
            }

            foreach (var slot in new[] { customScores, regular, slots.CounterPickSlots.Last() })
            {
                slot.OpensStartingWithDraftNumber = 2;
            }

            return slots;
        },
        LaterDrafts =
        [
            new DraftSettingsRequest { GamesToDraft = 1, CounterPicksToDraft = 1, StandardGameDraftOrderMode = "Snake", CounterPickDraftOrderMode = "Snake" }
        ],
    };

    private readonly Dictionary<Guid, string> _gameNames = [];
    private ApiSession _adminSession = null!;
    private LeagueFixture _league = null!;
    private PickupBidResultViewModel _bidWithOnlyLockedSlotsOpen = null!;
    private PickupBidResultViewModel _bidThatFitsNoOpenSlot = null!;
    private LeagueYearViewModel _afterFirstDraft = null!;
    private LeagueYearViewModel _afterWinterBids = null!;
    private LeagueYearViewModel _afterSpringBids = null!;
    private LeagueYearViewModel _afterSecondDraft = null!;
    private LeagueYearViewModel _afterSummerBids = null!;
    private LeagueYearViewModel _afterScoring = null!;

    private TestPublisher First => _league.Publishers[0];
    private TestPublisher Second => _league.Publishers[1];

    [OneTimeSetUp]
    public async Task PlayTheSeason()
    {
        _adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(_adminSession);
        var year = await LeagueTestHelpers.GetOpenYearAsync(_adminSession);
        await _adminSession.Admin.SetInitialTimeAsync(new SetTimeRequest { NewTime = FirstMondayFrom(year, 1, 8) });
        _league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, EverySlotKind, NewUser);

        var winterGames = await GetNamedGamesAsync(("Remake A", Remake), ("Remake B", Remake), ("Remake C", Remake), ("New Game A", NewGame),
            ("Remake D", Remake), ("New Game B", NewGame));
        await DraftAsync(First, winterGames["Remake A"]);
        await DraftAsync(Second, winterGames["Remake B"]);
        await DraftAsync(Second, winterGames["Remake C"]);
        await DraftAsync(First, winterGames["New Game A"]);
        await DraftAsync(Second, winterGames["Remake A"], counterPick: true);
        await DraftAsync(First, winterGames["Remake B"], counterPick: true);
        _afterFirstDraft = await _league.GetLeagueYearAsync();

        _bidThatFitsNoOpenSlot = await LeaguePickupActions.TryPlaceBidAsync(Second, winterGames["Remake D"].MasterGameID, 1, false);
        await LeaguePickupActions.PlaceBidAsync(First, winterGames["Remake D"].MasterGameID, 1, false);
        await LeaguePickupActions.PlaceBidAsync(Second, winterGames["New Game B"].MasterGameID, 1, false);
        await ProcessBidsOnSaturdayAfterAsync(FirstMondayFrom(year, 1, 8));
        _afterWinterBids = await _league.GetLeagueYearAsync();
        var anyGame = (await GetAvailableGamesAsync(_league, 1)).Single();
        _bidWithOnlyLockedSlotsOpen = await LeaguePickupActions.TryPlaceBidAsync(First, anyGame.MasterGameID, 1, false);

        await AdvanceToAsync(FirstMondayFrom(year, 4, 1));
        var springGames = await GetNamedGamesAsync(("Remake E", Remake));
        await LeaguePickupActions.PlaceBidAsync(First, springGames["Remake E"].MasterGameID, 1, false);
        await ProcessBidsOnSaturdayAfterAsync(FirstMondayFrom(year, 4, 1));
        _afterSpringBids = await _league.GetLeagueYearAsync();

        await AdvanceToAsync(FirstMondayFrom(year, 6, 1));
        await LeagueTestHelpers.SetDraftOrderAsync(_league.Manager, _league.LeagueID, year, [Second.PublisherID, First.PublisherID]);
        await _league.Manager.LeagueManager.StartDraftAsync(new StartDraftRequest { LeagueID = _league.LeagueID, Year = year });
        var summerGames = await GetNamedGamesAsync(("Remake F", Remake), ("Remake G", Remake), ("Remake H", Remake), ("Remake I", Remake));
        await DraftAsync(Second, summerGames["Remake F"]);
        await DraftAsync(First, summerGames["Remake G"]);
        await DraftAsync(First, summerGames["Remake F"], counterPick: true);
        await DraftAsync(Second, summerGames["Remake G"], counterPick: true);
        _afterSecondDraft = await _league.GetLeagueYearAsync();

        await LeaguePickupActions.PlaceBidAsync(First, summerGames["Remake H"].MasterGameID, 1, false);
        await LeaguePickupActions.PlaceBidAsync(Second, summerGames["Remake I"].MasterGameID, 1, false);
        await ProcessBidsOnSaturdayAfterAsync(FirstMondayFrom(year, 6, 1));
        _afterSummerBids = await _league.GetLeagueYearAsync();

        await ScoreAsync(First, "Remake A", criticScore: 85);
        await ScoreAsync(First, "Remake H", bonusPoints: 12);
        await ScoreAsync(First, "Remake B", criticScore: 62, counterPick: true);
        await ScoreAsync(Second, "Remake B", criticScore: 62);
        _afterScoring = await _league.GetLeagueYearAsync();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        if (_adminSession is not null)
        {
            await _adminSession.ActionRunner.TurnOffActionProcessingModeAsync();
            _adminSession.Dispose();
        }

        if (_league is not null)
        {
            await _league.DisposeAsync();
        }
    }

    [Test]
    public void TheFirstDraft_LeavesTheSecondDraftsSlotsEmpty() =>
        AssertRosters(_afterFirstDraft,
            ["0: Remake A", "1: -", "2 (NewGame): New Game A", "3: -", "4: -", "5: -", "CP 0: Remake B", "CP 1: -"],
            ["0: Remake B", "1: Remake C", "2 (NewGame): -", "3: -", "4: -", "5: -", "CP 0: Remake A", "CP 1: -"]);

    [Test]
    public void BidsBetweenDrafts_FillTheSlotsTheDraftLeftOpen() =>
        AssertRosters(_afterWinterBids,
            ["0: Remake A", "1: Remake D", "2 (NewGame): New Game A", "3: -", "4: -", "5: -", "CP 0: Remake B", "CP 1: -"],
            ["0: Remake B", "1: Remake C", "2 (NewGame): New Game B", "3: -", "4: -", "5: -", "CP 0: Remake A", "CP 1: -"]);

    [Test]
    public void BidsThatCouldOnlyUseALockedSlot_AreRefused()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_bidThatFitsNoOpenSlot.Success, Is.False, "The only open slot needs a New Game.");
            Assert.That(_bidWithOnlyLockedSlotsOpen.Success, Is.False);
            Assert.That(_bidWithOnlyLockedSlotsOpen.Errors, Does.Contain(BidSlotPathFunctions.NoSlotPathError));
        }
    }

    [Test]
    public void OnceItsDateComes_ASlotTakesABid() =>
        AssertRosters(_afterSpringBids,
            ["0: Remake A", "1: Remake D", "2 (NewGame): New Game A", "3: -", "4: -", "5: Remake E", "CP 0: Remake B", "CP 1: -"],
            ["0: Remake B", "1: Remake C", "2 (NewGame): New Game B", "3: -", "4: -", "5: -", "CP 0: Remake A", "CP 1: -"]);

    [Test]
    public void TheSecondDraft_FillsItsOwnSlots_AndSavesTheCustomScoringSlot() =>
        AssertRosters(_afterSecondDraft,
            ["0: Remake A", "1: Remake D", "2 (NewGame): New Game A", "3: -", "4: Remake G", "5: Remake E", "CP 0: Remake B", "CP 1: Remake F"],
            ["0: Remake B", "1: Remake C", "2 (NewGame): New Game B", "3: -", "4: Remake F", "5: -", "CP 0: Remake A", "CP 1: Remake G"]);

    [Test]
    public void AWonBid_TakesTheCustomScoringSlotOnlyWhenNoOtherIsOpen() =>
        AssertRosters(_afterSummerBids,
            ["0: Remake A", "1: Remake D", "2 (NewGame): New Game A", "3: Remake H", "4: Remake G", "5: Remake E", "CP 0: Remake B", "CP 1: Remake F"],
            ["0: Remake B", "1: Remake C", "2 (NewGame): New Game B", "3: -", "4: Remake F", "5: Remake I", "CP 0: Remake A", "CP 1: Remake G"]);

    [Test]
    public void TheScoresAddUp_IncludingTheCustomScoringSlot()
    {
        var first = GetPublisher(_afterScoring, First.PublisherID);
        var second = GetPublisher(_afterScoring, Second.PublisherID);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(GetStandardSlot(first, 0).PublisherGame!.FantasyPoints, Is.EqualTo(15m));
            Assert.That(GetStandardSlot(first, 3).PublisherGame!.FantasyPoints, Is.EqualTo(12m));
            Assert.That(first.TotalFantasyPoints, Is.EqualTo(15m + 12m + 8m));
            Assert.That(second.TotalFantasyPoints, Is.EqualTo(-8m));
        }
    }

    [Test]
    public void BothDraftsFinish_AndTheSlotsStayConsistent()
    {
        Assert.That(_afterScoring.Drafts.Select(d => d.PlayStatus), Is.EqualTo(new[] { "DraftFinal", "DraftFinal" }));
        AssertSlotsAreConsistent(_afterScoring);
    }

    private void AssertRosters(LeagueYearViewModel leagueYear, string[] first, string[] second)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(DescribeRoster(leagueYear, First), Is.EqualTo(first));
            Assert.That(DescribeRoster(leagueYear, Second), Is.EqualTo(second));
        }
    }

    private string[] DescribeRoster(LeagueYearViewModel leagueYear, TestPublisher publisher) =>
        GetPublisher(leagueYear, publisher.PublisherID).GameSlots
            .Select(s => $"{DescribeSlot(s)}: {(s.PublisherGame is null ? "-" : _gameNames[s.PublisherGame.MasterGame!.MasterGameID])}")
            .ToArray();

    private static DateTimeOffset FirstMondayFrom(int year, int month, int day) =>
        Enumerable.Range(0, 7).Select(x => new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero).AddDays(x)).Single(x => x.DayOfWeek == DayOfWeek.Monday);

    private Task AdvanceToAsync(DateTimeOffset time) => _adminSession.Admin.SetTimeAsync(new SetTimeRequest { NewTime = time });

    private async Task ProcessBidsOnSaturdayAfterAsync(DateTimeOffset monday)
    {
        // Saturday at 8 PM Eastern, in winter.
        await AdvanceToAsync(new DateTimeOffset(monday.Date, TimeSpan.Zero).AddDays(6).AddMinutes(61));
        await _adminSession.ActionRunner.TurnOnActionProcessingModeAsync();
        var job = await _adminSession.ActionRunner.ProcessActionsAsync();
        await JobTestHelpers.RunQueuedJobAsync(Factory, job.JobID);
        await _adminSession.ActionRunner.TurnOffActionProcessingModeAsync();
        // The site is locked for the rest of the evening.
        await AdvanceToAsync(monday.AddDays(6));
    }

    /// <summary>
    /// Games that haven't been released yet, so each part of the season gets its own.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, MasterGameYearViewModel>> GetNamedGamesAsync(params (string Name, string Tag)[] wanted)
    {
        var games = await GetTaggedGamesAsync(_league, wanted.Select(x => x.Tag).ToArray());
        foreach (var (game, (name, _)) in games.Zip(wanted))
        {
            _gameNames.Add(game.MasterGameID, name);
        }

        return wanted.Zip(games).ToDictionary(x => x.First.Name, x => x.Second);
    }

    private static async Task DraftAsync(TestPublisher publisher, MasterGameYearViewModel game, bool counterPick = false)
    {
        var result = await publisher.Session.League.DraftGameAsync(new DraftGameRequest
        {
            PublisherID = publisher.PublisherID,
            MasterGameID = game.MasterGameID,
            GameName = game.GameName,
            CounterPick = counterPick,
            AllowIneligibleSlot = false,
        });
        Assert.That(result.Success, Is.True, $"Drafting '{game.GameName}' failed: {string.Join("; ", result.Errors)}");
    }

    private Task ScoreAsync(TestPublisher publisher, string game, decimal? criticScore = null, decimal? bonusPoints = null, bool counterPick = false) =>
        _league.Manager.LeagueManager.ManuallyScorePublisherGameAsync(new ManualPublisherGameScoreRequest
        {
            PublisherID = publisher.PublisherID,
            PublisherGameID = GetPublisher(_afterSummerBids, publisher.PublisherID).Games
                .Single(x => x.CounterPick == counterPick && _gameNames[x.MasterGame!.MasterGameID] == game).PublisherGameID,
            ManualCriticScore = criticScore,
            ManualBonusFantasyPoints = bonusPoints,
        });
}
