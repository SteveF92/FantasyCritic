namespace FantasyCritic.Lib.Domain.ScoringSystems;

public abstract class ScoringSystem : IEquatable<ScoringSystem>
{
    public static ScoringSystem GetScoringSystem(string scoringSystemName)
    {
        return scoringSystemName switch
        {
            "Legacy" => new LegacyScoringSystem(),
            "Standard" => new StandardScoringSystem(),
            "LinearPositive" => new LinearPositiveScoringSystem(),
            "HalfBonus" => new HalfBonusScoringSystem(),
            _ => throw new Exception($"Scoring system not implemented: {scoringSystemName}")
        };
    }

    public static ScoringSystem GetDefaultScoringSystem(int year)
    {
        if (year < 2021)
        {
            return new LegacyScoringSystem();
        }

        if (year < 2027)
        {
            return new StandardScoringSystem();
        }

        return new LinearPositiveScoringSystem();
    }

    public static IReadOnlyList<ScoringSystem> GetAllPossibleValues()
    {
        return new List<ScoringSystem>() { new LegacyScoringSystem(), new StandardScoringSystem(), new HalfBonusScoringSystem(), new LinearPositiveScoringSystem() };
    }

    public abstract string Name { get; }
    public abstract bool SupportedInYear(int year);
    public abstract bool SupportedForNewLeagues();

    public abstract decimal GetPointsForScore(decimal criticScore, bool counterPick);

    public override string ToString() => Name;
    public abstract string GetReadableString();

    public abstract decimal GetMinimumScore();
    public abstract decimal GetMaximumScore();

    public bool Equals(ScoringSystem? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Name == other.Name;
    }

    public override bool Equals(object? obj)
    {
        if (obj is null)
        {
            return false;
        }

        if (ReferenceEquals(this, obj))
        {
            return true;
        }

        if (obj.GetType() != GetType())
        {
            return false;
        }

        return Equals((ScoringSystem)obj);
    }

    public override int GetHashCode()
    {
        return Name.GetHashCode();
    }
}
