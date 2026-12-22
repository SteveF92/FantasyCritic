using System;
using System.Linq;
using System.Threading.Tasks;
using FantasyCritic.ApiClient;
using FantasyCritic.IntegrationTests.Helpers;
using NUnit.Framework;

namespace FantasyCritic.IntegrationTests.Tests.League.Draft.EdgeCases;

/// <summary>
/// Verifies that a manager can associate an unlinked game with a master game while the draft is active.
///
/// OneTimeSetUp has P1 draft an unlinked game, then the manager associates it with an available
/// master game. Tests assert against that state and make only rejected attempts.
/// </summary>
[TestFixture]
public class DraftAssociateGameTests : IntegrationTestBase
{
    private LeagueFixture _league = null!;
    private MasterGameYearViewModel _masterGame = null!;
    private ManagerClaimResultViewModel _associateResult = null!;
    private LeagueYearViewModel _afterAssociateSnapshot = null!;

    [OneTimeSetUp]
    public async Task SetUpAssociatedGameMidDraft()
    {
        _league = await LeagueFixtureBuilder.CreateAndStartDraftAsync(
            Factory, LeagueScenarios.TwoPlayerSmall, NewUser);

        _masterGame = (await SlotTestHelpers.GetAvailableGamesAsync(_league, 1)).Single();

        var p1 = _league.Publishers[0];
        var draftResult = await p1.Session.League.DraftGameAsync(new DraftGameRequest
        {
            PublisherID = p1.PublisherID,
            MasterGameID = null,
            GameName = "unlinked-draft-pick",
            CounterPick = false,
            AllowIneligibleSlot = false,
        });
        Assert.That(draftResult.Success, Is.True, "P1's unlinked draft pick should succeed.");

        var snapshot = await _league.GetLeagueYearAsync();
        var unlinkedGame = snapshot.Publishers.Single(p => p.PublisherID == p1.PublisherID).Games.Single();

        _associateResult = await _league.Manager.LeagueManager.ManagerAssociateGameAsync(new AssociateGameRequest
        {
            PublisherID = p1.PublisherID,
            PublisherGameID = unlinkedGame.PublisherGameID,
            MasterGameID = _masterGame.MasterGameID,
            ManagerOverride = false,
        });
        _afterAssociateSnapshot = await _league.GetLeagueYearAsync();
    }

    [OneTimeTearDown]
    public async Task TearDown() => await _league.DisposeAsync();

    [Test]
    public void Associate_DuringActiveDraft_Succeeds()
    {
        Assert.That(_associateResult.Success, Is.True,
            $"Associating during the draft should succeed: {string.Join(", ", _associateResult.Errors)}");
    }

    [Test]
    public void Associate_DuringActiveDraft_LinksMasterGame()
    {
        var p1 = _afterAssociateSnapshot.Publishers.Single(p => p.PublisherID == _league.Publishers[0].PublisherID);
        Assert.That(p1.Games.Single().MasterGame?.MasterGameID, Is.EqualTo(_masterGame.MasterGameID));
    }

    [Test]
    public void Associate_DuringActiveDraft_LeavesDraftOrderAlone()
    {
        var p2 = _afterAssociateSnapshot.Publishers.Single(p => p.PublisherID == _league.Publishers[1].PublisherID);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_afterAssociateSnapshot.ActiveDraft()?.DraftIsActive ?? false, Is.True);
            Assert.That(p2.NextToDraft, Is.True);
        }
    }

    [Test]
    public async Task DraftGame_AssociatedMasterGame_ReturnsFailureResult()
    {
        var p2 = _league.Publishers[1];
        var result = await p2.Session.League.DraftGameAsync(new DraftGameRequest
        {
            PublisherID = p2.PublisherID,
            MasterGameID = _masterGame.MasterGameID,
            GameName = _masterGame.GameName,
            CounterPick = false,
            AllowIneligibleSlot = false,
        });

        Assert.That(result.Success, Is.False,
            "The associated master game is on P1's roster, so P2 should not be able to draft it.");
    }
}
