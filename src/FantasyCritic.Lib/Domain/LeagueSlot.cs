namespace FantasyCritic.Lib.Domain;

public class LeagueSlot : IEquatable<LeagueSlot>
{
    public LeagueSlot(Guid leagueSlotID, bool counterPick, int slotNumber, string? slotName,
        string? slotShortName, string? slotColor, bool usesCustomScores, Guid? opensStartingWithDraftID,
        LocalDate? canBeFilledStartingOnDate, LocalDate? cannotBeFilledStartingOnDate,
        LocalDate? mustBeReleasedBeforeOrOnDate, LocalDate? mustBeReleasedAfterOrOnDate,
        IEnumerable<MasterGameTag> requiredTags, IEnumerable<MasterGameTag> bannedTags)
    {
        LeagueSlotID = leagueSlotID;
        CounterPick = counterPick;
        SlotNumber = slotNumber;

        SlotName = slotName;
        SlotShortName = slotShortName;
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
    public string? SlotShortName { get; set; }
    public string? SlotColor { get; set; }
    public bool UsesCustomScores { get; set; }
    public Guid? OpensStartingWithDraftID { get; set; }
    public LocalDate? CanBeFilledStartingOnDate { get; set; }
    public LocalDate? CannotBeFilledStartingOnDate { get; set; }
    public LocalDate? MustBeReleasedBeforeOrOnDate { get; set; }
    public LocalDate? MustBeReleasedAfterOrOnDate { get; set; }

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

    public LeagueSlot WithSlotID(Guid leagueSlotID) => new LeagueSlot(leagueSlotID, CounterPick, SlotNumber,
        SlotName, SlotShortName, SlotColor, UsesCustomScores, OpensStartingWithDraftID,
        CanBeFilledStartingOnDate, CannotBeFilledStartingOnDate, MustBeReleasedBeforeOrOnDate, MustBeReleasedAfterOrOnDate,
        RequiredTags, BannedTags);

    public LeagueSlot WithSlotNumber(int slotNumber) => new LeagueSlot(LeagueSlotID, CounterPick, slotNumber,
        SlotName, SlotShortName, SlotColor, UsesCustomScores, OpensStartingWithDraftID,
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
                slotType = "FLX";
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
