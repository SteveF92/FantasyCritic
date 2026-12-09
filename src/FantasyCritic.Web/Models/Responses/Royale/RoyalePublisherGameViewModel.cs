using FantasyCritic.Lib.Royale;

namespace FantasyCritic.Web.Models.Responses.Royale;

public class RoyalePublisherGameViewModel
{
    public RoyalePublisherGameViewModel(RoyalePublisherGame domain, LocalDate currentDate, IEnumerable<MasterGameTag> allMasterGameTags, bool thisPlayerIsViewing, IClock clock)
    {
        PublisherID = domain.PublisherID;
        AdvertisingMoney = domain.AdvertisingMoney;
        FantasyPoints = domain.FantasyPoints;
        CurrentlyIneligible = domain.CalculateIsCurrentlyIneligible(allMasterGameTags);
        Timestamp = domain.Timestamp;
        GameHidden = domain.IsHidden(currentDate);
        if (!GameHidden || thisPlayerIsViewing)
        {
            Details = new RoyalePublisherGameDetailsViewModel(domain, currentDate, allMasterGameTags, clock);
        }

        InRegretWindow = domain.IsInRegretWindow(clock);
    }

    public Guid PublisherID { get; }
    public bool GameHidden { get; }
    public RoyalePublisherGameDetailsViewModel? Details { get; }
    public Instant Timestamp { get; }
    public decimal AdvertisingMoney { get; }
    public decimal? FantasyPoints { get; }
    public bool CurrentlyIneligible { get; }
    public bool InRegretWindow { get; }
}
