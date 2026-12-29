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

        var bonusPoints = GetBonusPointsThatCount(gameIsValidInSlot);
        var manualCriticPoints = GetPointsFromManualCriticScore(scoringSystem);
        if (manualCriticPoints.HasValue)
        {
            return manualCriticPoints.Value + (bonusPoints ?? 0m);
        }

        if (LeagueSlot.UsesCustomScores || PublisherGame.MasterGame is null)
        {
            return bonusPoints;
        }

        var calculatedPoints = PublisherGame.MasterGame.GetFantasyPoints(releaseSystem, scoringSystem, CounterPick, currentDate);
        var pointsThatCount = GetPointsThatCount(calculatedPoints, gameIsValidInSlot);
        if (!pointsThatCount.HasValue)
        {
            return bonusPoints;
        }

        return pointsThatCount.Value + (bonusPoints ?? 0m);
    }

    public decimal? GetRealOrUpcomingFantasyPoints(bool gameIsValidInSlot, ReleaseSystem releaseSystem, ScoringSystem scoringSystem)
    {
        if (PublisherGame is null)
        {
            return null;
        }

        var bonusPoints = GetBonusPointsThatCount(gameIsValidInSlot);
        var manualCriticPoints = GetPointsFromManualCriticScore(scoringSystem);
        if (manualCriticPoints.HasValue)
        {
            return manualCriticPoints.Value + (bonusPoints ?? 0m);
        }

        if (LeagueSlot.UsesCustomScores)
        {
            return bonusPoints;
        }

        if (PublisherGame.MasterGame is null)
        {
            return null;
        }

        //A game with only bonus points stays null here, so that the bonus is added to its projection instead of replacing it.
        var calculatedPoints = PublisherGame.MasterGame.GetRealOrUpcomingFantasyPoints(releaseSystem, scoringSystem, CounterPick);
        return GetPointsThatCount(calculatedPoints, gameIsValidInSlot) + (bonusPoints ?? 0m);
    }

    public decimal GetProjectedFantasyPoints(SupportedYear supportedYear, ScoringSystem scoringSystem, SystemWideValues systemWideValues,
        int standardGamesTaken, int numberOfStandardGames, bool zeroIfYearFinished)
    {
        var bonusPoints = PublisherGame?.ManualBonusFantasyPoints ?? 0m;
        if (supportedYear.Finished && zeroIfYearFinished)
        {
            return bonusPoints;
        }

        if (LeagueSlot.UsesCustomScores)
        {
            return (GetPointsFromManualCriticScore(scoringSystem) ?? 0m) + bonusPoints;
        }

        if (PublisherGame?.MasterGame is not null)
        {
            return PublisherGame.MasterGame.GetProjectedFantasyPoints(scoringSystem, CounterPick) + bonusPoints;
        }

        var projectedPoints = GetPointsFromManualCriticScore(scoringSystem) ??
                              systemWideValues.GetEmptySlotAveragePoints(CounterPick, standardGamesTaken + 1, numberOfStandardGames);
        return projectedPoints + bonusPoints;
    }

    private decimal? GetPointsFromManualCriticScore(ScoringSystem scoringSystem)
    {
        if (PublisherGame?.ManualCriticScore is null)
        {
            return null;
        }

        return scoringSystem.GetPointsForScore(PublisherGame.ManualCriticScore.Value, CounterPick);
    }

    private decimal? GetBonusPointsThatCount(bool gameIsValidInSlot)
    {
        if (PublisherGame?.ManualBonusFantasyPoints is null)
        {
            return null;
        }

        return GetPointsThatCount(PublisherGame.ManualBonusFantasyPoints, gameIsValidInSlot);
    }

    private static decimal? GetPointsThatCount(decimal? calculatedPoints, bool gameIsValidInSlot)
    {
        if (gameIsValidInSlot || calculatedPoints <= 0m)
        {
            return calculatedPoints;
        }

        return 0m;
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

        return allTags
            .Except(options.LeagueTags.Where(x => x.Status.Equals(TagStatus.Banned)).Select(x => x.Tag))
            .Except(LeagueSlot.BannedTags)
            .ToList();
    }

    public string GetAllowedTagsKey(LeagueOptions options, IReadOnlyList<MasterGameTag> allTags)
    {
        return string.Join('|', GetAllowedTags(options, allTags));
    }
}
