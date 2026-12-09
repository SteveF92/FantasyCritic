using FantasyCritic.Lib.Royale;

namespace FantasyCritic.Web.Models.Responses.Royale;

/// <summary>
/// The part of a Royale game that only its owner sees while the game is hidden.
/// </summary>
public class RoyalePublisherGameDetailsViewModel
{
    public RoyalePublisherGameDetailsViewModel(RoyalePublisherGame domain, LocalDate currentDate, IEnumerable<MasterGameTag> allMasterGameTags, IClock clock)
    {
        MasterGame = new MasterGameYearViewModel(domain.MasterGame, currentDate);
        AmountSpent = domain.AmountSpent;
        RefundAmount = domain.CalculateRefundAmount(allMasterGameTags, clock);
        Locked = domain.IsLocked(currentDate, allMasterGameTags);
        LockDateTime = domain.GetLockDateTime();
    }

    public MasterGameYearViewModel MasterGame { get; }
    public decimal AmountSpent { get; }
    public decimal RefundAmount { get; }
    public bool Locked { get; }
    public Instant? LockDateTime { get; }
}
