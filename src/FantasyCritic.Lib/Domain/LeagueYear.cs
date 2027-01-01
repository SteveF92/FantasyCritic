using FantasyCritic.Lib.BusinessLogicFunctions;
using FantasyCritic.Lib.Domain.Calculations;
using FantasyCritic.Lib.Domain.LeagueActions;
using FantasyCritic.Lib.Extensions;
using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Lib.Domain;

public class LeagueYear : IEquatable<LeagueYear>
{
    private readonly IReadOnlyDictionary<MasterGame, EligibilityOverride> _eligibilityOverridesDictionary;
    private readonly IReadOnlyDictionary<MasterGame, TagOverride> _tagOverridesDictionary;
    private readonly IReadOnlyDictionary<Guid, Publisher> _publisherDictionary;

    public LeagueYear(League league, SupportedYear year, LeagueOptions options,
        IEnumerable<LeagueDraft> drafts, IEnumerable<EligibilityOverride> eligibilityOverrides, IEnumerable<TagOverride> tagOverrides,
        FantasyCriticUser? winningUser, IEnumerable<Publisher> publishers,
        bool? conferenceLocked, bool underReview, string? leagueYearName)
    {
        if (!drafts.Any())
        {
            throw new Exception("All leagues must have at least one draft.");
        }

        League = league;
        SupportedYear = year;
        Options = options;
        Drafts = drafts.OrderBy(x => x.DraftNumber).ToList();
        EligibilityOverrides = eligibilityOverrides.ToList();
        _eligibilityOverridesDictionary = EligibilityOverrides.ToDictionary(x => x.MasterGame);
        TagOverrides = tagOverrides.ToList();
        _tagOverridesDictionary = TagOverrides.ToDictionary(x => x.MasterGame);
        WinningUser = winningUser;
        ConferenceLocked = conferenceLocked;
        UnderReview = underReview;
        LeagueYearName = leagueYearName;

        _publisherDictionary = publishers.ToDictionary(x => x.PublisherID);
        ValidatePublisherGameSlots(Key, Options, _publisherDictionary.Values);

        StandardGamesTaken = _publisherDictionary.Values.SelectMany(x => x.PublisherGames).Count(x => !x.CounterPick);
    }

    public League League { get; }
    public SupportedYear SupportedYear { get; }
    public int Year => SupportedYear.Year;
    public LeagueOptions Options { get; }
    public IReadOnlyList<LeagueDraft> Drafts { get; }

    public LeagueDraft FirstDraft => Drafts.First();
    public int NextDraftNumber => Drafts.Max(x => x.DraftNumber) + 1;

    public LeagueDraft? ActiveDraft => Drafts.FirstOrDefault(x => x.PlayStatus.DraftIsActiveOrPaused);
    public LeagueDraft? PendingDraft => Drafts.FirstOrDefault(d => d.PlayStatus.Equals(PlayStatus.NotStartedDraft));
    public bool IsAnyDraftStarted => Drafts.Any(d => d.PlayStatus.PlayStarted);
    public bool IsFirstDraftFinished => FirstDraft.PlayStatus.DraftFinished;
    public bool IsAnyDraftInProgress => Drafts.Any(d => d.PlayStatus.DraftIsActiveOrPaused);

    public LeagueDraft DraftForPublisherDisplayOrder
    {
        get
        {
            var lastCompletedDraft = Drafts.LastOrDefault(x => x.PlayStatus.DraftFinished);
            if (lastCompletedDraft is null)
            {
                //If you haven't completed a single draft, just use first draft for order
                return Drafts.First();
            }

            var nextUncompletedDraftWithOrderSet = Drafts.FirstOrDefault(x => x.DraftOrderSet && !x.PlayStatus.DraftFinished);
            if (nextUncompletedDraftWithOrderSet is not null)
            {
                //Use the next draft if we have one
                return nextUncompletedDraftWithOrderSet;
            }

            //Otherwise use the most recent complete draft
            return lastCompletedDraft;
        }
    }

    public bool OneShotMode => Drafts.Count <= 1
                               && !Options.EnableBids
                               && Options.StandardGames == Drafts.Sum(d => d.GamesToDraft)
                               && Options.CounterPicks == Drafts.Sum(d => d.CounterPicksToDraft)
                               && Options.UnrestrictedReleaseStatusDroppableGames == 0
                               && Options.WillNotReleaseDroppableGames == 0
                               && Options.WillReleaseDroppableGames == 0
                               && !Options.GrantSuperDrops
                               && Options.TradingSystem.Equals(TradingSystem.NoTrades);
    public IReadOnlyList<EligibilityOverride> EligibilityOverrides { get; }
    public IReadOnlyList<TagOverride> TagOverrides { get; }
    public FantasyCriticUser? WinningUser { get; }
    public bool? ConferenceLocked { get; }
    public bool UnderReview { get; }
    public string? LeagueYearName { get; }

    /// <summary>
    /// The name to show for this year of the league: the year's own name if it has one, otherwise the league's name.
    /// </summary>
    public string DisplayName => GetDisplayName(League.LeagueName, LeagueYearName);

    public static string GetDisplayName(string leagueName, string? leagueYearName) =>
        string.IsNullOrWhiteSpace(leagueYearName) ? leagueName : leagueYearName;

    public LeagueOptionsDifferences GetNameDifferences(LeagueYear existingLeagueYear)
    {
        var existingName = GetReadableLeagueYearName(existingLeagueYear.LeagueYearName);
        var newName = GetReadableLeagueYearName(LeagueYearName);
        return existingName == newName
            ? new LeagueOptionsDifferences([])
            : new LeagueOptionsDifferences([$"League Year Name changed from {existingName} to {newName}."]);
    }

    private static string GetReadableLeagueYearName(string? leagueYearName) =>
        string.IsNullOrWhiteSpace(leagueYearName) ? "No Value" : $"'{leagueYearName}'";

    public IReadOnlyList<Publisher> Publishers => _publisherDictionary.Values.ToList();
    public int StandardGamesTaken { get; }
    public int TotalNumberOfStandardGames => Options.StandardGames * Publishers.Count;

    public LocalDate CounterPickDeadline => Options.CounterPickDeadline.InYear(Year);
    public LocalDate? MightReleaseDroppableDate => Options.MightReleaseDroppableDate?.InYear(Year);

    public bool IsPublicBiddingValid
    {
        get
        {
            if (!FirstDraft.PlayStatus.DraftFinished)
            {
                return false;
            }

            if (IsAnyDraftInProgress)
            {
                return false;
            }

            if (!Options.EnableBids)
            {
                return false;
            }

            if (!Options.PickupSystem.HasPublicBiddingWindow)
            {
                return false;
            }

            return true;
        }
    }

    public LeagueYearKey Key => new LeagueYearKey(League.LeagueID, Year);

    public string GetGroupName => $"{League.LeagueID}|{Year}";

    private static void ValidatePublisherGameSlots(LeagueYearKey key, LeagueOptions options, IEnumerable<Publisher> publishers)
    {
        foreach (var publisher in publishers)
        {
            HashSet<Guid> filledSlotIDs = [];
            foreach (var publisherGame in publisher.PublisherGames)
            {
                var slot = options.LeagueSlotDictionary.GetValueOrDefault(publisherGame.LeagueSlotID);
                if (slot is null || slot.CounterPick != publisherGame.CounterPick)
                {
                    throw new Exception($"Publisher game {publisherGame.PublisherGameID} is in slot {publisherGame.LeagueSlotID}, which is not one of league year {key}'s " +
                                        $"{(publisherGame.CounterPick ? "counter pick" : "standard")} slots.");
                }

                if (!filledSlotIDs.Add(publisherGame.LeagueSlotID))
                {
                    throw new Exception($"Publisher {publisher.PublisherID} has more than one game in slot {publisherGame.LeagueSlotID}.");
                }
            }
        }
    }

    public MasterGameWithEligibilityFactors GetEligibilityFactorsForMasterGame(MasterGame masterGame, LocalDate dateOfPotentialAcquisition)
    {
        bool? eligibilityOverride = GetOverriddenEligibility(masterGame);
        IReadOnlyList<MasterGameTag> tagOverrides = GetOverriddenTags(masterGame);
        return new MasterGameWithEligibilityFactors(masterGame, Options, eligibilityOverride, tagOverrides, dateOfPotentialAcquisition, SupportedYear);
    }

    public MasterGameWithEligibilityFactors? GetEligibilityFactorsForSlot(PublisherSlot publisherSlot) => GetEligibilityFactorsForSlot(publisherSlot, Options);

    //For options other than this year's own, such as a settings edit not yet saved. The overrides are still this year's.
    public MasterGameWithEligibilityFactors? GetEligibilityFactorsForSlot(PublisherSlot publisherSlot, LeagueOptions options)
    {
        if (publisherSlot.PublisherGame?.MasterGame is null)
        {
            return null;
        }

        var masterGame = publisherSlot.PublisherGame.MasterGame.MasterGame;
        bool? eligibilityOverride = GetOverriddenEligibility(masterGame);
        IReadOnlyList<MasterGameTag> tagOverrides = GetOverriddenTags(masterGame);
        var acquisitionDate = publisherSlot.PublisherGame.Timestamp.ToEasternDate();
        return new MasterGameWithEligibilityFactors(publisherSlot.PublisherGame.MasterGame.MasterGame, options, eligibilityOverride, tagOverrides, acquisitionDate, SupportedYear);
    }

    public bool GameIsEligibleInAnySlot(MasterGame masterGame, LocalDate dateOfPotentialAcquisition, bool counterPick)
    {
        var eligibilityFactors = GetEligibilityFactorsForMasterGame(masterGame, dateOfPotentialAcquisition);
        return SlotEligibilityFunctions.GameIsEligibleInLeagueYear(eligibilityFactors, counterPick);
    }

    public bool SlotCanBeFilled(LeagueSlot slot, LocalDate acquisitionDate)
    {
        var slotDraft = Drafts.SingleOrDefault(x => x.DraftID == slot.OpensStartingWithDraftID);
        if (slotDraft is not null && !slotDraft.PlayStatus.PlayStarted)
        {
            return false;
        }

        if (acquisitionDate < slot.CanBeFilledStartingOnDate)
        {
            return false;
        }

        if (acquisitionDate >= slot.CannotBeFilledStartingOnDate)
        {
            return false;
        }

        return true;
    }

    private bool? GetOverriddenEligibility(MasterGame masterGame)
    {
        var eligibilityOverride = _eligibilityOverridesDictionary.GetValueOrDefault(masterGame);
        return eligibilityOverride?.Eligible;
    }

    private IReadOnlyList<MasterGameTag> GetOverriddenTags(MasterGame masterGame)
    {
        var tagOverride = _tagOverridesDictionary.GetValueOrDefault(masterGame);
        if (tagOverride is null)
        {
            return new List<MasterGameTag>();
        }

        return tagOverride.Tags;
    }

    public Publisher? GetUserPublisher(IMinimalFantasyCriticUser? user)
    {
        if (user is null)
        {
            return null;
        }

        return Publishers.SingleOrDefault(x => x.User?.Id == user.UserID);
    }

    public Publisher? GetWinningPublisher()
    {
        //Publishers with no user stay in the standings, but can't win. A tie goes to the later draft position.
        return Publishers
            .Where(x => x.User is not null)
            .OrderByDescending(x => x.GetTotalFantasyPoints(SupportedYear, Options))
            .ThenByDescending(x => x.FirstDraftInfo.DraftPosition)
            .FirstOrDefault();
    }

    public IReadOnlyList<Publisher> GetAllPublishersExcept(Publisher publisher)
    {
        return Publishers.Where(x => x.PublisherID != publisher.PublisherID).ToList();
    }

    public Publisher? GetPublisherByID(Guid publisherID) => _publisherDictionary.GetValueOrDefault(publisherID);

    public Publisher GetPublisherByIDOrThrow(Guid publisherID)
    {
        var publisher = GetPublisherByID(publisherID);
        if (publisher is null)
        {
            throw new Exception($"League: {League.LeagueID} has no publisher with ID: {publisherID}");
        }

        return publisher;
    }

    public Publisher GetPublisherByIDOrFakePublisher(Guid? publisherID)
    {
        if (publisherID is null)
        {
            return Publisher.GetFakePublisher(this);
        }

        var publisher = _publisherDictionary.GetValueOrDefault(publisherID.Value);
        return publisher ?? Publisher.GetFakePublisher(this);
    }

    public Publisher? FindPublisherWithGame(MasterGameYear game, bool lookingForCounterPick)
    {
        return Publishers.FirstOrDefault(p =>
            p.PublisherGames.Any(publisherGame =>
                publisherGame.MasterGame?.MasterGame.MasterGameID == game.MasterGame.MasterGameID
                && publisherGame.CounterPick == lookingForCounterPick));
    }

    public LeagueYear GetUpdatedLeagueYearWithNewScores(IReadOnlyDictionary<Guid, PublisherGameCalculatedStats> calculatedStats)
    {
        var newPublishers = Publishers.Select(x => x.GetUpdatedPublisherWithNewScores(calculatedStats)).ToList();
        return new LeagueYear(League, SupportedYear, Options, Drafts, EligibilityOverrides, TagOverrides, WinningUser, newPublishers, ConferenceLocked, UnderReview, LeagueYearName);
    }

    public override string ToString() => $"{League}|{Year}";

    public bool Equals(LeagueYear? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return League.Equals(other.League) && Year == other.Year;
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

        return Equals((LeagueYear)obj);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(League, Year);
    }

    public IReadOnlySet<MasterGameYear> GetGamesInLeague()
    {
        var publisherGames = Publishers.SelectMany(x => x.PublisherGames).Where(x => x.MasterGame is not null);
        return publisherGames.Select(x => x.MasterGame!).ToHashSet();
    }

    public decimal? GetSuperDropPointCuttoff(SystemWideValues systemWideValues)
    {
        if (!FirstDraft.PlayStatus.DraftFinished)
        {
            return null;
        }

        var publishersWithProjectedPoints = Publishers.ToDictionary(x => x, y => y.GetProjectedFantasyPoints(this, systemWideValues));
        var highestScoringPublisher = publishersWithProjectedPoints.MaxBy(x => x.Value);
        return highestScoringPublisher.Value * 0.65m;
    }
}
