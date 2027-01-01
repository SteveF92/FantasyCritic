using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Slots;

/// <summary>
/// Starting a draft in a league whose slots have dates. The client warns about these drafts before they start
/// (draftStart.ts), so its tests and these should agree.
/// </summary>
[TestFixture]
public class DraftStartDateTests : IntegrationTestBase
{
    private ApiSession _adminSession = null!;
    private int _year;

    [SetUp]
    public async Task SetUp()
    {
        _adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(_adminSession);
        _year = await LeagueTestHelpers.GetOpenYearAsync(_adminSession);
        await _adminSession.Admin.SetInitialTimeAsync(new SetTimeRequest { NewTime = Noon(2, 10) });
    }

    [TearDown]
    public void TearDown() => _adminSession.Dispose();

    [Test]
    public async Task ADraftThatNeedsASlotNotOpenYet_StartsOnceItOpens()
    {
        await using var league = await CreateLeagueAsync(gamesToDraft: 2, slot => slot.CanBeFilledStartingOnDate = Date(2, 11));

        await AssertIsRefusedAsync(league, "only has 1 standard game slots remaining");
        await AdvanceToAsync(2, 11);

        await AssertStartsAsync(league);
    }

    [Test]
    public async Task ADraftThatLeavesASlotForLater_StartsBeforeItOpens()
    {
        await using var league = await CreateLeagueAsync(gamesToDraft: 1, slot => slot.CanBeFilledStartingOnDate = Date(2, 11));

        await AssertStartsAsync(league);
    }

    [Test]
    public async Task ADraftStartsTheDayBeforeASlotCloses_ButNotOnTheDay()
    {
        await using var inTime = await CreateLeagueAsync(gamesToDraft: 1, slot => slot.CannotBeFilledStartingOnDate = Date(2, 11));
        await using var tooLate = await CreateLeagueAsync(gamesToDraft: 1, slot => slot.CannotBeFilledStartingOnDate = Date(2, 11));

        await AssertStartsAsync(inTime);
        await AdvanceToAsync(2, 11);

        await AssertIsRefusedAsync(tooLate, "Slot could never be filled");
    }

    [Test]
    public async Task ADraftStartsTheDayBeforeASlotsLastReleaseDay_ButNotOnTheDay()
    {
        await using var inTime = await CreateLeagueAsync(gamesToDraft: 1, slot => slot.Requirements.MustBeReleasedBeforeOrOnDate = Date(2, 11));
        await using var tooLate = await CreateLeagueAsync(gamesToDraft: 1, slot => slot.Requirements.MustBeReleasedBeforeOrOnDate = Date(2, 11));

        await AssertStartsAsync(inTime);
        await AdvanceToAsync(2, 11);

        await AssertIsRefusedAsync(tooLate, "Slot could never be filled");
    }

    [Test]
    public async Task ASecondDraft_IsOnlyStoppedByAMissedSlotOfItsOwn()
    {
        await using var ownSlot = await CreateLeagueWithTwoDraftsAsync(slot =>
        {
            slot.OpensStartingWithDraftNumber = 2;
            slot.Requirements.MustBeReleasedBeforeOrOnDate = Date(6, 30);
        });
        await using var sharedSlot = await CreateLeagueWithTwoDraftsAsync(slot => slot.Requirements.MustBeReleasedBeforeOrOnDate = Date(6, 30));

        foreach (var league in new[] { ownSlot, sharedSlot })
        {
            await AssertStartsAsync(league);
            await league.DraftToCompletionAsync();
            await LeagueTestHelpers.SetDraftOrderAsync(league.Manager, league.LeagueID, league.Year, league.Publishers.Select(x => x.PublisherID).ToList());
        }

        await AdvanceToAsync(7, 1);

        await AssertIsRefusedAsync(ownSlot, "Slot could never be filled");
        await AssertStartsAsync(sharedSlot);
    }

    private Task<LeagueFixture> CreateLeagueAsync(int gamesToDraft, Action<LeagueSlotRequest> restrictLastSlot) =>
        LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BuildScenario(2, gamesToDraft, restrictLastSlot, []), NewUser);

    /// <summary>
    /// Three slots and one game in each draft, so the second has a slot to fill whether or not the last one is open.
    /// </summary>
    private Task<LeagueFixture> CreateLeagueWithTwoDraftsAsync(Action<LeagueSlotRequest> restrictLastSlot)
    {
        var secondDraft = new DraftSettingsRequest { GamesToDraft = 1, CounterPicksToDraft = 0, StandardGameDraftOrderMode = "Snake", CounterPickDraftOrderMode = "Snake" };
        return LeagueFixtureBuilder.CreateLeagueWithMembersAsync(Factory, BuildScenario(3, 1, restrictLastSlot, [secondDraft]), NewUser);
    }

    private static LeagueScenario BuildScenario(int slots, int gamesToDraft, Action<LeagueSlotRequest> restrictLastSlot, DraftSettingsRequest[] laterDrafts) =>
        new()
        {
            Name = "DraftStartDates",
            PlayerCount = 2,
            GamesToDraft = gamesToDraft,
            CounterPicksToDraft = 0,
            EnableBids = true,
            LaterDrafts = laterDrafts,
            BuildSlots = _ =>
            {
                var slotLists = LeagueSlotLists.New(slots, 0);
                restrictLastSlot(slotLists.StandardGameSlots.Last());
                return slotLists;
            },
        };

    private static async Task AssertIsRefusedAsync(LeagueFixture league, string expectedError)
    {
        var pendingDraft = (await league.GetLeagueYearAsync()).PendingDraft()!;
        var exception = Assert.ThrowsAsync<ApiException>(() => StartDraftAsync(league));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pendingDraft.StartDraftErrors, Has.Some.Contains(expectedError), "The league page says so first.");
            Assert.That(exception!.StatusCode, Is.EqualTo(400));
            Assert.That((await league.GetLeagueYearAsync()).PendingDraft()?.DraftID, Is.EqualTo(pendingDraft.DraftID));
        }
    }

    private static async Task AssertStartsAsync(LeagueFixture league)
    {
        Assert.That((await league.GetLeagueYearAsync()).PendingDraft()!.StartDraftErrors, Is.Empty);
        await StartDraftAsync(league);
        Assert.That((await league.GetLeagueYearAsync()).ActiveDraft()?.PlayStatus, Is.EqualTo("Drafting"));
    }

    private static Task StartDraftAsync(LeagueFixture league) =>
        league.Manager.LeagueManager.StartDraftAsync(new StartDraftRequest { LeagueID = league.LeagueID, Year = league.Year });

    private DateTimeOffset Date(int month, int day) => new(_year, month, day, 0, 0, 0, TimeSpan.Zero);

    private DateTimeOffset Noon(int month, int day) => Date(month, day).AddHours(17);

    private Task AdvanceToAsync(int month, int day) => _adminSession.Admin.SetTimeAsync(new SetTimeRequest { NewTime = Noon(month, day) });
}
