namespace FantasyCritic.Lib.Domain;

public class SupportedYear : IComparable<SupportedYear>, IEquatable<SupportedYear>
{
    public SupportedYear(int year, bool openForCreation, bool openForPlay, bool openForBetaUsers, LocalDate startDate, bool finished)
    {
        Year = year;
        OpenForCreation = openForCreation;
        OpenForPlay = openForPlay;
        OpenForBetaUsers = openForBetaUsers;
        StartDate = startDate;
        Finished = finished;
    }

    public int Year { get; }
    public bool OpenForCreation { get; }
    public bool OpenForPlay { get; }
    public bool OpenForBetaUsers { get; }
    public LocalDate StartDate { get; }
    public bool Finished { get; }

    public static bool Year2022FeatureSupported(int year) => year >= 2022;
    public static bool Year2026FeatureSupported(int year) => year >= 2026;
    public static bool Year2027FeatureSupported(int year) => year >= 2027;

    public static bool YearIs2026(int year) => year == 2026;

    public override string ToString()
    {
        return Year.ToString();
    }

    public int CompareTo(SupportedYear? other)
    {
        if (ReferenceEquals(this, other))
        {
            return 0;
        }

        if (other is null)
        {
            return 1;
        }

        return Year.CompareTo(other.Year);
    }

    public bool Equals(SupportedYear? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Year == other.Year;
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

        return Equals((SupportedYear)obj);
    }

    public override int GetHashCode()
    {
        return Year;
    }
}
