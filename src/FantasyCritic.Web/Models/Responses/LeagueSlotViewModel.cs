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
        SlotShortName = domain.SlotShortName;
        SlotDescription = domain.SlotDescription;
        SlotColor = domain.SlotColor;
        UsesCustomScores = domain.UsesCustomScores;
        OpensStartingWithDraftID = domain.OpensStartingWithDraftID;
        CanBeFilledStartingOnDate = domain.CanBeFilledStartingOnDate;
        CannotBeFilledStartingOnDate = domain.CannotBeFilledStartingOnDate;

        Requirements = new LeagueSlotRequirementsViewModel(domain);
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

    public LeagueSlotRequirementsViewModel Requirements { get; }
}

public class LeagueSlotListsViewModel
{
    public LeagueSlotListsViewModel(LeagueOptions options)
    {
        StandardGameSlots = options.StandardGameSlots.Select(x => new LeagueSlotViewModel(x)).ToList();
        CounterPickSlots = options.CounterPickSlots.Select(x => new LeagueSlotViewModel(x)).ToList();
    }

    public IReadOnlyList<LeagueSlotViewModel> StandardGameSlots { get; }
    public IReadOnlyList<LeagueSlotViewModel> CounterPickSlots { get; }
}
