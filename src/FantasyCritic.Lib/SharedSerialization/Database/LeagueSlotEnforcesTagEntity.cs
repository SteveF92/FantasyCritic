namespace FantasyCritic.Lib.SharedSerialization.Database;

public class LeagueSlotEnforcesTagEntity
{
    public LeagueSlotEnforcesTagEntity()
    {

    }

    public LeagueSlotEnforcesTagEntity(LeagueSlot leagueSlot, MasterGameTag tag, TagStatus status)
    {
        LeagueSlotID = leagueSlot.LeagueSlotID;
        Tag = tag.Name;
        Status = status.Value;
    }

    public Guid LeagueSlotID { get; set; }
    public string Tag { get; set; } = null!;
    public string Status { get; set; } = null!;
}
