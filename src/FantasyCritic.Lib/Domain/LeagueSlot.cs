using FantasyCritic.Lib.Extensions;

namespace FantasyCritic.Lib.Domain;

public class LeagueSlot : IEquatable<LeagueSlot>
{
    public LeagueSlot(Guid leagueSlotID, bool counterPick, int slotNumber, string? slotName,
        string? slotShortName, string? slotDescription, string? slotColor, bool usesCustomScores, Guid? opensStartingWithDraftID,
        LocalDate? canBeFilledStartingOnDate, LocalDate? cannotBeFilledStartingOnDate,
        LocalDate? mustBeReleasedBeforeOrOnDate, LocalDate? mustBeReleasedAfterOrOnDate,
        IEnumerable<MasterGameTag> requiredTags, IEnumerable<MasterGameTag> bannedTags)
    {
        LeagueSlotID = leagueSlotID;
        CounterPick = counterPick;
        SlotNumber = slotNumber;

        SlotName = slotName;
        SlotShortName = slotShortName;
        SlotDescription = slotDescription;
        SlotColor = slotColor;
        UsesCustomScores = usesCustomScores;
        OpensStartingWithDraftID = opensStartingWithDraftID;
        CanBeFilledStartingOnDate = canBeFilledStartingOnDate;
        CannotBeFilledStartingOnDate = cannotBeFilledStartingOnDate;
        MustBeReleasedBeforeOrOnDate = mustBeReleasedBeforeOrOnDate;
        MustBeReleasedAfterOrOnDate = mustBeReleasedAfterOrOnDate;

        RequiredTags = requiredTags.ToList();
        BannedTags = bannedTags.ToList();
    }

    public Guid LeagueSlotID { get; }
    public bool CounterPick { get; }
    public int SlotNumber { get; }
    public string? SlotName { get; }
    public string? SlotShortName { get; }
    public string? SlotDescription { get; }
    public string? SlotColor { get; }
    public bool UsesCustomScores { get; }
    public Guid? OpensStartingWithDraftID { get; }
    public LocalDate? CanBeFilledStartingOnDate { get; }
    public LocalDate? CannotBeFilledStartingOnDate { get; }
    public LocalDate? MustBeReleasedBeforeOrOnDate { get; }
    public LocalDate? MustBeReleasedAfterOrOnDate { get; }

    public IReadOnlyList<MasterGameTag> RequiredTags { get; }
    public IReadOnlyList<MasterGameTag> BannedTags { get; }

    public bool IsSpecial
    {
        get
        {
            return UsesCustomScores || MustBeReleasedBeforeOrOnDate.HasValue || MustBeReleasedAfterOrOnDate.HasValue ||
                RequiredTags.Any() || BannedTags.Any();
        }
    }

    public int GetNumberOfDaysGameCouldReleaseOnAndBeAcceptedInSlot(MasterGame masterGame, SupportedYear supportedYear)
    {
        var minimumDateForSlot = MustBeReleasedAfterOrOnDate ?? supportedYear.StartDate;
        var maximumDateForSlot = MustBeReleasedBeforeOrOnDate ?? new LocalDate(supportedYear.Year, 12, 31);
        var dateRange = new DateInterval(minimumDateForSlot, maximumDateForSlot);

        var count = dateRange.Count(x => x >= masterGame.MinimumReleaseDate && x <= (masterGame.MaximumReleaseDate ?? LocalDate.MaxIsoValue));
        return count;
    }

    public int GetNumberOfDaysThatSlotAccepts(SupportedYear supportedYear)
    {
        var minimumDateForSlot = MustBeReleasedAfterOrOnDate ?? supportedYear.StartDate;
        var maximumDateForSlot = MustBeReleasedBeforeOrOnDate ?? new LocalDate(supportedYear.Year, 12, 31);
        var dateRange = new DateInterval(minimumDateForSlot, maximumDateForSlot);
        return dateRange.Length;
    }

    public LeagueSlot ForNewYear(Guid leagueSlotID, Guid? opensStartingWithNewDraftID, int oldYear, int newYear) => new LeagueSlot(leagueSlotID, CounterPick, SlotNumber,
        SlotName, SlotShortName, SlotDescription, SlotColor, UsesCustomScores, opensStartingWithNewDraftID,
        CanBeFilledStartingOnDate.InUpdatedYearIfExists(oldYear, newYear),
        CannotBeFilledStartingOnDate.InUpdatedYearIfExists(oldYear, newYear),
        MustBeReleasedBeforeOrOnDate.InUpdatedYearIfExists(oldYear, newYear),
        MustBeReleasedAfterOrOnDate.InUpdatedYearIfExists(oldYear, newYear),
        RequiredTags, BannedTags);

    public LeagueSlot WithSlotNumber(int slotNumber) => new LeagueSlot(LeagueSlotID, CounterPick, slotNumber,
        SlotName, SlotShortName, SlotDescription, SlotColor, UsesCustomScores, OpensStartingWithDraftID,
        CanBeFilledStartingOnDate, CannotBeFilledStartingOnDate, MustBeReleasedBeforeOrOnDate, MustBeReleasedAfterOrOnDate,
        RequiredTags, BannedTags);

    public override string ToString()
    {
        var cpk = "";
        if (CounterPick)
        {
            cpk = "CPK-";
        }
        var slotType = "REG";
        if (!string.IsNullOrWhiteSpace(SlotShortName))
        {
            slotType = SlotShortName;
        }
        else if (RequiredTags.Any())
        {
            if (RequiredTags.Count > 1)
            {
                slotType = "FLEX";
            }
            else
            {
                slotType = RequiredTags[0].ShortName;
            }
        }
        else if (BannedTags.Any())
        {
            slotType = "LTD";
        }

        List<string> stringParts = [$"{cpk}{SlotNumber}", slotType];
        if (SlotName is not null)
        {
            stringParts.Add(SlotName);
        }
        return string.Join('|', stringParts);
    }

    public bool Equals(LeagueSlot? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return LeagueSlotID.Equals(other.LeagueSlotID);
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

        return Equals((LeagueSlot)obj);
    }

    public override int GetHashCode()
    {
        return LeagueSlotID.GetHashCode();
    }
}
