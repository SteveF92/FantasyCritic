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
            var highestLeagueYearEverCreated = Years.MaxBy(x => x.Year);
            if (highestLeagueYearEverCreated is null)
            {
                //As of 2026-12-08, there are 0 leagues in the database with no league years. It should not be possible.
                throw new Exception("Something has gone wrong with this league. It has no years, which should not be possible.");
            }

            var highestYearWithADraftStarted = Years.Where(x => x.AnyDraftStarted).MaxBy(x => x.Year);
            if (highestYearWithADraftStarted is null)
            {
                //League has never drafted, return its highest year ever created.
                return highestLeagueYearEverCreated.Year;
            }

            var lowestUnfinishedYear = Years.Where(x => !x.Finished).MinBy(x => x.Year);
            if (lowestUnfinishedYear is null)
            {
                //All years are finished, return the last one that had a draft
                return highestYearWithADraftStarted.Year;
            }

            var unfinishedYearsCreatedButNotStarted = Years.Where(x => !x.Finished && !x.AnyDraftStarted).ToList();
            if (unfinishedYearsCreatedButNotStarted.Count > 1)
            {
                //Special case for when a league has more than one year they haven't started. Give them the most recent one.
                //Perhaps they intended to draft in 2026 but never did, and then created 2027. They have a higher chance of actually wanting to see the newer year.
                return unfinishedYearsCreatedButNotStarted.MaxBy(x => x.Year)!.Year;
            }

            //In all other cases, take the highest year of these two. This will be the current year in most cases, but it will be the new year if a league drafts for it in December.
            return int.Max(highestYearWithADraftStarted.Year, lowestUnfinishedYear.Year);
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
