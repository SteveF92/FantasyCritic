namespace FantasyCritic.Lib.Enums;

public class ClaimType : TypeSafeEnum<ClaimType>
{

    // Define values here.
    public static readonly ClaimType Drafting = new ClaimType("Drafting");
    public static readonly ClaimType ManagerClaim = new ClaimType("ManagerClaim");
    public static readonly ClaimType PlacingBid = new ClaimType("PlacingBid");
    public static readonly ClaimType ProcessingBids = new ClaimType("ProcessingBids");
    public static readonly ClaimType CheckingPublicBids = new ClaimType("CheckingPublicBids");
    public static readonly ClaimType PlacingSpecialAuctionBid = new ClaimType("PlacingSpecialAuctionBid");
    public static readonly ClaimType ProcessingSpecialAuctionBid = new ClaimType("ProcessingSpecialAuctionBid");
    public static readonly ClaimType Watchlisting = new ClaimType("Watchlisting");
    public static readonly ClaimType Associating = new ClaimType("Associating");
    public static readonly ClaimType Dropping = new ClaimType("Dropping");

    // Constructor is private: values are defined within this class only!
    private ClaimType(string value)
        : base(value)
    {

    }

    private static readonly HashSet<ClaimType> _partOfBiddingProcessValues = [PlacingBid, ProcessingBids, CheckingPublicBids, PlacingSpecialAuctionBid, ProcessingSpecialAuctionBid];
    public bool PartOfBiddingProcess => _partOfBiddingProcessValues.Contains(this);

    private static readonly HashSet<ClaimType> _acquiringNowValues = [Drafting, ProcessingBids, ProcessingSpecialAuctionBid, ManagerClaim, Associating];
    public bool AcquiringNow => _acquiringNowValues.Contains(this);

    private static readonly HashSet<ClaimType> _partOfSpecialAuctionValues = [PlacingSpecialAuctionBid, ProcessingSpecialAuctionBid];
    public bool PartOfSpecialAuction => _partOfSpecialAuctionValues.Contains(this);

    public override string ToString() => Value;
}
