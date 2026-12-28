using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Domain.Results;
using FantasyCritic.Lib.Domain.ScoringSystems;

namespace FantasyCritic.Lib.Domain;

public class PublisherSlot
{
    public PublisherSlot(LeagueSlot leagueSlot, PublisherGame? publisherGame, bool? counterPickedGameIsValid)
    {
        LeagueSlot = leagueSlot;
        PublisherGame = publisherGame;

        if (publisherGame is not null && publisherGame.CounterPick != CounterPick)
        {
            throw new Exception($"Something has gone horribly wrong with publisher game: {publisherGame.PublisherGameID}");
        }

        CounterPickedGameIsValid = counterPickedGameIsValid;
    }

    public LeagueSlot LeagueSlot { get; }
    public int SlotNumber => LeagueSlot.SlotNumber;
    public bool CounterPick => LeagueSlot.CounterPick;
    public PublisherGame? PublisherGame { get; }
    public bool? CounterPickedGameIsValid { get; }

    public bool SlotIsValid(LeagueYear leagueYear)
    {
        return !GetClaimErrorsForSlot(leagueYear).Any();
    }

    public IReadOnlyList<ClaimError> GetClaimErrorsForSlot(LeagueYear leagueYear)
    {
        var eligibilityFactors = leagueYear.GetEligibilityFactorsForSlot(this);
        if (eligibilityFactors is null)
        {
            return new List<ClaimError>();
        }

        return SlotEligibilityFunctions.GetClaimErrorsForSlot(this, eligibilityFactors);
    }

    public decimal GetRealUpcomingOrProjectedFantasyPoints(SupportedYear supportedYear, bool gameIsValidInSlot, ReleaseSystem releaseSystem, ScoringSystem scoringSystem,
        SystemWideValues systemWideValues, int standardGamesTaken, int numberOfStandardGames)
    {
        var fantasyPoints = GetRealOrUpcomingFantasyPoints(gameIsValidInSlot, releaseSystem, scoringSystem);
        if (fantasyPoints.HasValue)
        {
            return fantasyPoints.Value;
        }

        return GetProjectedFantasyPoints(supportedYear, scoringSystem, systemWideValues, standardGamesTaken, numberOfStandardGames, true);
    }

    public decimal? GetFantasyPoints(bool gameIsValidInSlot, ReleaseSystem releaseSystem, ScoringSystem scoringSystem, LocalDate currentDate)
    {
        if (PublisherGame is null)
        {
            return null;
        }

        if (CounterPick && CounterPickedGameIsValid.HasValue && !CounterPickedGameIsValid.Value)
        {
            return 0m;
        }

        if (PublisherGame.ManualCriticScore.HasValue)
        {
            var calculatedPointsFromManualScore = scoringSystem.GetPointsForScore(PublisherGame.ManualCriticScore.Value, CounterPick);
            return calculatedPointsFromManualScore + PublisherGame.ManualBonusFantasyPoints;
        }

        if (PublisherGame.MasterGame is null)
        {
            if (PublisherGame.ManualBonusFantasyPoints.HasValue)
            {
                //We can always at least return the manual bonus points.
                return PublisherGame.ManualBonusFantasyPoints.Value;
            }

            return null;
        }

        decimal? calculatedScore = 0m;
        if (!LeagueSlot.UsesCustomScores)
        {
            calculatedScore = PublisherGame.MasterGame.GetFantasyPoints(releaseSystem, scoringSystem, CounterPick, currentDate);
        }

        if (gameIsValidInSlot)
        {
            return calculatedScore + PublisherGame.ManualBonusFantasyPoints;
        }

        if (calculatedScore.HasValue && calculatedScore.Value <= 0m)
        {
            return calculatedScore;
        }

        return 0m;
    }

    public decimal? GetRealOrUpcomingFantasyPoints(bool gameIsValidInSlot, ReleaseSystem releaseSystem, ScoringSystem scoringSystem)
    {
        if (PublisherGame is null)
        {
            return null;
        }
        if (PublisherGame.ManualCriticScore.HasValue)
        {
            return scoringSystem.GetPointsForScore(PublisherGame.ManualCriticScore.Value, CounterPick);
        }
        if (PublisherGame.MasterGame is null)
        {
            return null;
        }

        var calculatedScore = PublisherGame.MasterGame.GetRealOrUpcomingFantasyPoints(releaseSystem, scoringSystem, CounterPick);
        if (gameIsValidInSlot)
        {
            return calculatedScore;
        }

        if (calculatedScore.HasValue && calculatedScore.Value <= 0m)
        {
            return calculatedScore;
        }

        return 0m;
    }

    public decimal GetProjectedFantasyPoints(SupportedYear supportedYear, ScoringSystem scoringSystem, SystemWideValues systemWideValues,
        int standardGamesTaken, int numberOfStandardGames, bool zeroIfYearFinished)
    {
        if (supportedYear.Finished && zeroIfYearFinished)
        {
            return 0;
        }

        if (PublisherGame is null)
        {
            return systemWideValues.GetEmptySlotAveragePoints(CounterPick, standardGamesTaken + 1, numberOfStandardGames);
        }

        if (PublisherGame.MasterGame is null)
        {
            if (PublisherGame.ManualCriticScore.HasValue)
            {
                return PublisherGame.ManualCriticScore.Value;
            }

            return systemWideValues.GetEmptySlotAveragePoints(CounterPick, standardGamesTaken + 1, numberOfStandardGames);
        }

        return PublisherGame.MasterGame.GetProjectedFantasyPoints(scoringSystem, CounterPick);
    }

    public override string ToString()
    {
        var gameName = "Empty";
        if (PublisherGame is not null)
        {
            gameName = PublisherGame.GameName;
            if (PublisherGame.MasterGame is not null)
            {
                gameName = PublisherGame.MasterGame.MasterGame.GameName;
            }
        }

        return $"{LeagueSlot}|{gameName}";
    }

    public PublisherSlot GetWithReplacedGame(PublisherGame newPublisherGame)
    {
        return new PublisherSlot(LeagueSlot, newPublisherGame, CounterPickedGameIsValid);
    }

    public IReadOnlyList<MasterGameTag> GetAllowedTags(LeagueOptions options, IReadOnlyList<MasterGameTag> allTags)
    {
        if (LeagueSlot.RequiredTags.Any())
        {
            return LeagueSlot.RequiredTags;
        }

        return allTags.Except(options.LeagueTags.Where(x => x.Status.Equals(TagStatus.Banned)).Select(x => x.Tag)).ToList();
    }

    public string GetAllowedTagsKey(LeagueOptions options, IReadOnlyList<MasterGameTag> allTags)
    {
        return string.Join('|', GetAllowedTags(options, allTags));
    }
}
