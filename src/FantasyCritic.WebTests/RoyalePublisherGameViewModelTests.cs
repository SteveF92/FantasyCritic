using System;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Identity;
using FantasyCritic.Lib.Royale;
using FantasyCritic.Web.Models.Responses.Royale;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.WebTests;

/// <summary>
/// A game locks a week before it releases, while it's still hidden from other players.
/// </summary>
[TestFixture]
public class RoyalePublisherGameViewModelTests
{
    private static readonly LocalDate ReleaseDate = new LocalDate(2026, 8, 20);
    private static readonly Instant Purchased = Instant.FromUtc(2026, 7, 10, 12, 0);

    [Test]
    public void AHiddenGameDoesNotTellOtherPlayersThatItIsLocked()
    {
        var viewModel = BuildViewModel(ReleaseDate.PlusDays(-3), thisPlayerIsViewing: false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(viewModel.GameHidden, Is.True);
            Assert.That(viewModel.MasterGame, Is.Null);
            Assert.That(viewModel.Locked, Is.False);
        }
    }

    [Test]
    public void TheOwnerSeesThatAHiddenGameIsLocked()
    {
        var viewModel = BuildViewModel(ReleaseDate.PlusDays(-3), thisPlayerIsViewing: true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(viewModel.GameHidden, Is.True);
            Assert.That(viewModel.Locked, Is.True);
        }
    }

    [Test]
    public void EveryoneSeesThatAReleasedGameIsLocked()
    {
        var viewModel = BuildViewModel(ReleaseDate, thisPlayerIsViewing: false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(viewModel.GameHidden, Is.False);
            Assert.That(viewModel.Locked, Is.True);
        }
    }

    private static RoyalePublisherGameViewModel BuildViewModel(LocalDate currentDate, bool thisPlayerIsViewing)
    {
        var masterGame = new MasterGame(Guid.NewGuid(), "Test Game", "2026-08-20", ReleaseDate, ReleaseDate,
            null, null, null, ReleaseDate, null, null, null, null, false, null, "", null, null, null,
            false, false, false, false, Purchased, new VeryMinimalFantasyCriticUser(Guid.Empty, "Test User"), [], []);
        var yearQuarter = new RoyaleYearQuarter(new YearQuarter(2026, 3), true, false, null);
        var publisherGame = new RoyalePublisherGame(Guid.NewGuid(), yearQuarter, new MasterGameYear(masterGame, 2026), Purchased, 10m, 0m, null);
        return new RoyalePublisherGameViewModel(publisherGame, currentDate, [], thisPlayerIsViewing, SystemClock.Instance);
    }
}
