using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Lib.Domain;

public class League : IEquatable<League>
{
    public League(Guid leagueID, string leagueName, MinimalFantasyCriticUser leagueManager, Guid? conferenceID, string? conferenceName, IEnumerable<MinimalLeagueYearInfo> years,
        bool publicLeague, bool testLeague, bool customRulesLeague, bool archived, int numberOfFollowers)
    {
        LeagueID = leagueID;
        LeagueName = leagueName;
        LeagueManager = leagueManager;
        ConferenceID = conferenceID;
        ConferenceName = conferenceName;
        Years = years.ToList();
        PublicLeague = publicLeague;
        TestLeague = testLeague;
        CustomRulesLeague = customRulesLeague;
        Archived = archived;
        NumberOfFollowers = numberOfFollowers;
    }

    public Guid LeagueID { get; }
    public string LeagueName { get; }
    public MinimalFantasyCriticUser LeagueManager { get; }
    public Guid? ConferenceID { get; }
    public string? ConferenceName { get; }
    public IReadOnlyList<MinimalLeagueYearInfo> Years { get; }
    public bool PublicLeague { get; }
    public bool TestLeague { get; }
    public bool CustomRulesLeague { get; }
    public bool Archived { get; }
    public int NumberOfFollowers { get; }

    public bool AffectsStats => !(TestLeague || CustomRulesLeague);

    /// <summary>
    /// The year to open the league on. A new year takes over once its draft starts, or once the old year is finished, whichever comes first.
    /// </summary>
    public int ActiveYear
    {
        get
        {
            var unfinishedYears = Years.Where(x => !x.Finished).ToList();
            var activeYear = unfinishedYears.Where(x => x.AnyDraftStarted).MaxBy(x => x.Year)
                             ?? unfinishedYears.MaxBy(x => x.Year)
                             ?? Years.Where(x => x.AnyDraftStarted).MaxBy(x => x.Year);
            return activeYear?.Year ?? Years.Max(x => x.Year);
        }
    }

    public bool Equals(League? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return LeagueID.Equals(other.LeagueID);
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

        return Equals((League)obj);
    }

    public override int GetHashCode()
    {
        return LeagueID.GetHashCode();
    }

    public override string ToString() => $"{LeagueID}|{LeagueName}";
}
