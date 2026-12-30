namespace FantasyCritic.Lib.SharedSerialization.Database;

public class LeagueSlotEntity
{
    public LeagueSlotEntity()
    {

    }

    public LeagueSlotEntity(LeagueYearKey leagueYearKey, LeagueSlot domain)
    {
        LeagueSlotID = domain.LeagueSlotID;
        LeagueID = leagueYearKey.LeagueID;
        Year = leagueYearKey.Year;
        CounterPick = domain.CounterPick;
        SlotNumber = domain.SlotNumber;

        SlotName = domain.SlotName;
        SlotShortName = domain.SlotShortName;
        SlotDescription = domain.SlotDescription;
        SlotColor = domain.SlotColor;
        UsesCustomScores = domain.UsesCustomScores;
        OpensStartingWithDraftID = domain.OpensStartingWithDraftID;
        CanBeFilledStartingOnDate = domain.CanBeFilledStartingOnDate;
        CannotBeFilledStartingOnDate = domain.CannotBeFilledStartingOnDate;
        MustBeReleasedBeforeOrOnDate = domain.MustBeReleasedBeforeOrOnDate;
        MustBeReleasedAfterOrOnDate = domain.MustBeReleasedAfterOrOnDate;
    }

    public Guid LeagueSlotID { get; set; }
    public Guid LeagueID { get; set; }
    public int Year { get; set; }
    public bool CounterPick { get; set; }
    public int SlotNumber { get; set; }
    public string? SlotName { get; set; }
    public string? SlotShortName { get; set; }
    public string? SlotDescription { get; set; }
    public string? SlotColor { get; set; }
    public bool UsesCustomScores { get; set; }
    public Guid? OpensStartingWithDraftID { get; set; }
    public LocalDate? CanBeFilledStartingOnDate { get; set; }
    public LocalDate? CannotBeFilledStartingOnDate { get; set; }
    public LocalDate? MustBeReleasedBeforeOrOnDate { get; set; }
    public LocalDate? MustBeReleasedAfterOrOnDate { get; set; }

    public LeagueSlot ToDomain(IEnumerable<MasterGameTag> requiredTags, IEnumerable<MasterGameTag> bannedTags)
    {
        return new LeagueSlot(LeagueSlotID, CounterPick, SlotNumber,
            SlotName, SlotShortName, SlotDescription, SlotColor, UsesCustomScores, OpensStartingWithDraftID,
            CanBeFilledStartingOnDate, CannotBeFilledStartingOnDate, MustBeReleasedAfterOrOnDate, MustBeReleasedBeforeOrOnDate,
            requiredTags, bannedTags);
    }

    public static ILookup<LeagueYearKey, LeagueSlot> ConvertLeagueSlotEntities(IEnumerable<LeagueSlotEntity> leagueSlotEntities, IEnumerable<LeagueSlotEnforcesTagEntity> leagueSlotEnforcesTagEntities,
        IReadOnlyDictionary<string, MasterGameTag> tagOptions)
    {
        Dictionary<LeagueYearKey, List<LeagueSlot>> fullDomains = [];
        var groupByLeagueYearKey = leagueSlotEntities.GroupBy(x => new LeagueYearKey(x.LeagueID, x.Year));
        var tagRequirementsLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Required.Value).ToLookup(x => x.LeagueSlotID);
        var tagBansLookup = leagueSlotEnforcesTagEntities.Where(x => x.Status == TagStatus.Banned.Value).ToLookup(x => x.LeagueSlotID);
        foreach (var leagueYearGroup in groupByLeagueYearKey)
        {
            var domainsForLeagueYear = leagueYearGroup.Select(x =>
            {
                var requiredTags = tagRequirementsLookup[x.LeagueSlotID].Select(y => tagOptions[y.Tag]);
                var bannedTags = tagBansLookup[x.LeagueSlotID].Select(y => tagOptions[y.Tag]);
                return x.ToDomain(requiredTags, bannedTags);
            }).ToList();
            fullDomains[leagueYearGroup.Key] = domainsForLeagueYear;
        }

        return fullDomains.SelectMany(p => p.Value.Select(x => new { p.Key, Value = x })).ToLookup(pair => pair.Key, pair => pair.Value);
    }
}
