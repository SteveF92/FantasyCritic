using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Actions;

/// <summary>
/// A One Shot league that has drafted can change its rules: with bids on and a roster slot added, a bid fills the slot.
/// </summary>
[TestFixture]
public class LeavingOneShotTests : IntegrationTestBase
{
    private ApiSession _adminSession = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _adminSession = new ApiSession(Factory);
        await LoginAsLocalAdminAsync(_adminSession);
        await _adminSession.Admin.SetInitialTimeAsync(new SetTimeRequest
        {
            NewTime = new DateTimeOffset(2025, 1, 6, 12, 0, 0, TimeSpan.Zero)
        });
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        if (_adminSession != null)
        {
            await _adminSession.ActionRunner.TurnOffActionProcessingModeAsync();
            await _adminSession.Admin.ResetTimeAsync();
        }
        _adminSession?.Dispose();
    }

    [Test]
    public async Task AfterTheDraft_BidsCanBeTurnedOn_AndFillANewSlot()
    {
        await using var league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(Factory, LeagueScenarios.TwoPlayerOneShot, NewUser);
        await league.DraftToCompletionAsync();
        var drafted = await league.GetLeagueYearAsync();
        Assert.That(drafted.Settings.OneShotMode, Is.True);

        var draft = drafted.Drafts.Single();
        var settings = drafted.Settings.ToRequest();
        settings.EnableBids = true;
        settings.Slots.StandardGameSlots.AddRegularSlots(1);
        await league.Manager.LeagueManager.EditLeagueYearSettingsAsync(new EditLeagueYearRequest
        {
            LeagueID = league.LeagueID,
            Year = league.Year,
            LeagueYearSettings = settings,
            FirstDraft = new DraftSettingsRequest
            {
                Name = draft.Name,
                ScheduledDate = draft.ScheduledDate,
                GamesToDraft = draft.GamesToDraft,
                CounterPicksToDraft = draft.CounterPicksToDraft,
                CounterPicksMustBeFromThisDraft = draft.CounterPicksMustBeFromThisDraft,
                StandardGameDraftOrderMode = draft.StandardGameDraftOrderMode,
                CounterPickDraftOrderMode = draft.CounterPickDraftOrderMode,
            },
        });
        Assert.That((await league.GetLeagueYearAsync()).Settings.OneShotMode, Is.False);

        var bidder = league.Publishers[0];
        var game = (await SlotTestHelpers.GetAvailableGamesAsync(league, 1)).Single();
        await LeaguePickupActions.PlaceBidAsync(bidder, game.MasterGameID, 10, false);
        await _adminSession.Admin.SetTimeAsync(new SetTimeRequest
        {
            NewTime = new DateTimeOffset(2025, 1, 12, 1, 1, 0, TimeSpan.Zero)
        });
        await _adminSession.ActionRunner.TurnOnActionProcessingModeAsync();
        var processActionsJob = await _adminSession.ActionRunner.ProcessActionsAsync();
        await JobTestHelpers.RunQueuedJobAsync(Factory, processActionsJob.JobID);
        await _adminSession.ActionRunner.TurnOffActionProcessingModeAsync();

        var before = drafted.Publishers.Single(x => x.PublisherID == bidder.PublisherID);
        var after = (await league.GetLeagueYearAsync()).Publishers.Single(x => x.PublisherID == bidder.PublisherID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(after.Games.Select(x => x.MasterGame?.MasterGameID), Does.Contain(game.MasterGameID));
            Assert.That(after.Games, Has.Count.EqualTo(before.Games.Count + 1));
            Assert.That(after.Budget, Is.EqualTo(before.Budget - 10));
        }
    }
}
