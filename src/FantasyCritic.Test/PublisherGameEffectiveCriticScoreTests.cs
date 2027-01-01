using System;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Identity;
using NodaTime;
using NUnit.Framework;

namespace FantasyCritic.Test;

[TestFixture]
public class PublisherGameEffectiveCriticScoreTests
{
    [Test]
    public void ManualScore_WinsOverTheMasterGamesScore()
    {
        var publisherGame = CreatePublisherGame(manualCriticScore: 90m, CreateMasterGame(criticScore: 75m));

        Assert.That(publisherGame.GetEffectiveCriticScore(), Is.EqualTo(90m));
    }

    [Test]
    public void WithoutAManualScore_TheMasterGamesScoreIsUsed()
    {
        var publisherGame = CreatePublisherGame(manualCriticScore: null, CreateMasterGame(criticScore: 75m));

        Assert.That(publisherGame.GetEffectiveCriticScore(), Is.EqualTo(75m));
    }

    [Test]
    public void WithNeitherScore_ThereIsNoScore()
    {
        var publisherGame = CreatePublisherGame(manualCriticScore: null, CreateMasterGame(criticScore: null));

        Assert.That(publisherGame.GetEffectiveCriticScore(), Is.Null);
    }

    [Test]
    public void UnlinkedGame_HasOnlyItsManualScore()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(CreatePublisherGame(manualCriticScore: 90m, masterGame: null).GetEffectiveCriticScore(), Is.EqualTo(90m));
            Assert.That(CreatePublisherGame(manualCriticScore: null, masterGame: null).GetEffectiveCriticScore(), Is.Null);
        }
    }

    private static PublisherGame CreatePublisherGame(decimal? manualCriticScore, MasterGame? masterGame)
    {
        var masterGameYear = masterGame is null ? null : new MasterGameYear(masterGame, 2026);
        return new PublisherGame(Guid.NewGuid(), Guid.NewGuid(), "Test Game", Instant.MinValue, false, manualCriticScore, null, false, null,
            masterGameYear, Guid.NewGuid(), null, null, null, null, null);
    }

    private static MasterGame CreateMasterGame(decimal? criticScore)
    {
        var releaseDate = new LocalDate(2026, 6, 1);
        return new MasterGame(Guid.NewGuid(), "Test Game", "2026-06-01", releaseDate, releaseDate, null, null, null,
            releaseDate, null, null, null, criticScore, false, null, "", null, null, null, false, false, false, false, Instant.MinValue,
            new FantasyCriticUser { Id = Guid.Empty }.ToVeryMinimal(), [], []);
    }
}
