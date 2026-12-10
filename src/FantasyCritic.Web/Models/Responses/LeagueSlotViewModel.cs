using FantasyCritic.Web.Models.RoundTrip;

namespace FantasyCritic.Web.Models.Responses;

public class LeagueSlotViewModel
{
    public LeagueSlotViewModel(LeagueSlot domain)
    {
        LeagueSlotID = domain.LeagueSlotID;
        CounterPick = domain.CounterPick;
        SlotNumber = domain.SlotNumber;
        SlotName = domain.SlotName;
        Requirements = new LeagueSlotRequirementsViewModel(domain);
    }

    public Guid LeagueSlotID { get; }
    public bool CounterPick { get; }
    public int SlotNumber { get; }
    public string? SlotName { get; }
    public LeagueSlotRequirementsViewModel Requirements { get; }
}
