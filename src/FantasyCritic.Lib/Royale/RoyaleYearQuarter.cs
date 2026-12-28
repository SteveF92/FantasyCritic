using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Lib.Royale;

public class RoyaleYearQuarter : IEquatable<RoyaleYearQuarter>, IComparable<RoyaleYearQuarter>
{
    private const int POST_QUARTER_GRACE_DAYS = 7;

    public RoyaleYearQuarter(YearQuarter yearQuarter, bool openForPlay, bool finished, VeryMinimalFantasyCriticUser? winningUser)
    {
        YearQuarter = yearQuarter;
        OpenForPlay = openForPlay;
        Finished = finished;
        WinningUser = winningUser;
    }

    public YearQuarter YearQuarter { get; }
    public bool OpenForPlay { get; }
    public bool Finished { get; }
    public VeryMinimalFantasyCriticUser? WinningUser { get; }
    public LocalDate GracePeriodEndDate => YearQuarter.LastDateOfQuarter.PlusDays(POST_QUARTER_GRACE_DAYS);

    public List<string> GetBannedTags()
    {
        if (!SupportedYear.Year2026FeatureSupported(YearQuarter.Year))
        {
            // 2025 and earlier
            return [
                "CurrentlyInEarlyAccess",
                "DirectorsCut",
                "Remaster",
                "Port",
                "ReleasedInternationally",
                "YearlyInstallment"
            ];
        }

        if (SupportedYear.YearIs2026(YearQuarter.Year))
        {
            // 2026 Specifically
            return [
                "CurrentlyInEarlyAccess",
                "DirectorsCut",
                "Remaster",
                "Port",
                "ReleasedInternationally",
                "YearlyInstallment",
                "PlannedForEarlyAccess",
                "Remake",
                "PartialRemake",
            ];
        }

        // 2027 and on
        return [
            "CurrentlyInEarlyAccess",
            "DirectorsCut",
            "Remaster",
            "Port",
            "ReleasedInternationally",
            "YearlyInstallment",
            "PlannedForEarlyAccess",
            "PartialRemake",
            "ExpansionPack",
        ];
    }

    public static bool YearQuarter2026Q3FeatureSupported(YearQuarter yearQuarterToCheck)
    {
        var yearQuarterToCheckAgainst = new YearQuarter(2026, 3);
        return yearQuarterToCheck.CompareTo(yearQuarterToCheckAgainst) >= 0;
    }

    public override string ToString()
    {
        return YearQuarter.ToString();
    }

    public bool Equals(RoyaleYearQuarter? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return Equals(YearQuarter, other.YearQuarter);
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

        return Equals((RoyaleYearQuarter)obj);
    }

    public override int GetHashCode()
    {
        return YearQuarter.GetHashCode();
    }

    public int CompareTo(RoyaleYearQuarter? other)
    {
        if (ReferenceEquals(this, other))
        {
            return 0;
        }

        if (other is null)
        {
            return 1;
        }

        return Comparer<YearQuarter>.Default.Compare(YearQuarter, other.YearQuarter);
    }
}
