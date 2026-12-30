using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.FakeRepo.TestUtilities;
using FantasyCritic.Lib.Domain;
using FantasyCritic.Lib.Domain.Draft;
using FantasyCritic.Lib.Domain.ScoringSystems;
using FantasyCritic.Lib.Enums;
using FantasyCritic.Lib.Identity;
using NodaTime;

namespace FantasyCritic.Test.Draft;

internal sealed class GetDraftStatusTestBuilder
{
    public static readonly LocalDate CurrentDate = new LocalDate(2025, 6, 1);

    private readonly Guid _leagueID = Guid.NewGuid();
    private readonly int _year = 2025;
    private IReadOnlyList<LeagueSlot> _leagueSlots = TestSlotCreationUtilities.GetBasicSlots(10, 5);
    private readonly List<PublisherSpec> _publisherSpecs = [];
    private readonly List<DraftSpec> _draftSpecs = [];
    private int _nextDraftNumber = 1;

    public GetDraftStatusTestBuilder WithPublishers(int count)
    {
        if (count < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "At least two publishers are required.");
        }

        _publisherSpecs.Clear();
        for (var index = 0; index < count; index++)
        {
            _publisherSpecs.Add(new PublisherSpec(Guid.NewGuid(), $"Publisher {index + 1}", index + 1));
        }

        return this;
    }

    public GetDraftStatusTestBuilder WithSlots(params IReadOnlyList<LeagueSlot> slots)
    {
        _leagueSlots = slots;
        return this;
    }

    public DraftScenarioBuilder WithDraft(int gamesToDraft, int counterPicksToDraft, PlayStatus playStatus, string? name = null)
    {
        var draftNumber = _nextDraftNumber++;
        var draftSpec = new DraftSpec(draftNumber, gamesToDraft, counterPicksToDraft, playStatus, name ?? $"Draft {draftNumber}");
        _draftSpecs.Add(draftSpec);
        return new DraftScenarioBuilder(this, draftSpec);
    }

    public LeagueYear Build() => BuildLeagueYear(forceActiveDraftNumber: null);

    internal LeagueYear BuildLeagueYear(int? forceActiveDraftNumber)
    {
        if (_publisherSpecs.Count < 2)
        {
            throw new InvalidOperationException("Call WithPublishers before Build.");
        }

        if (_draftSpecs.Count == 0)
        {
            throw new InvalidOperationException("At least one draft is required.");
        }

        var leagueYearKey = new LeagueYearKey(_leagueID, _year);
        var orderedDrafts = _draftSpecs.OrderBy(x => x.DraftNumber).ToList();
        var leagueDrafts = orderedDrafts
            .Select(draftSpec => CreateLeagueDraft(leagueYearKey, draftSpec, forceActiveDraftNumber, _publisherSpecs))
            .ToList();

        var publishers = _publisherSpecs
            .Select(publisherSpec =>
            {
                var draftInfos = orderedDrafts
                    .Select(draftSpec => new PublisherDraftInfo(
                        DraftIDFor(draftSpec.DraftNumber),
                        draftSpec.DraftNumber,
                        publisherSpec.PublisherID,
                        publisherSpec.DraftPosition,
                        publisherSpec.Skips
                            .Where(s => s.DraftNumber == draftSpec.DraftNumber)
                            .Select(s => new PublisherDraftPickSkip(s.CounterPick, s.PickNumber, s.IsManualSkip))
                            .ToList()))
                    .ToList();

                var takenSlotIDs = new HashSet<Guid>();
                var games = new List<PublisherGame>();
                foreach (var slotNumber in publisherSpec.PrefilledStandardSlots)
                {
                    var slot = _leagueSlots.Single(x => !x.CounterPick && x.SlotNumber == slotNumber);
                    takenSlotIDs.Add(slot.LeagueSlotID);
                    games.Add(CreatePrefilledStandardGame(publisherSpec.PublisherID, slot, null));
                }

                foreach (var gameSpec in publisherSpec.Games)
                {
                    var slot = TakeNextOpenSlot(takenSlotIDs, gameSpec.CounterPick);
                    games.Add(CreatePublisherGame(publisherSpec.PublisherID, gameSpec, slot));
                }

                if (publisherSpec.FantasyPoints.HasValue)
                {
                    var slot = TakeNextOpenSlot(takenSlotIDs, counterPick: false);
                    games.Add(CreatePrefilledStandardGame(publisherSpec.PublisherID, slot, publisherSpec.FantasyPoints));
                }

                return new Publisher(
                    publisherSpec.PublisherID,
                    leagueYearKey,
                    publisherSpec.Disconnected ? null : FantasyCriticUser.GetFakeUser(),
                    publisherSpec.Name,
                    null,
                    null,
                    draftInfos,
                    games,
                    [],
                    100,
                    0,
                    0,
                    0,
                    0,
                    new AutoDraftSettings(AutoDraftMode.Off, false));
            })
            .ToList();

        var league = new League(
            _leagueID,
            "Test League",
            new MinimalFantasyCriticUser(Guid.NewGuid(), "Manager", "manager@test.com"),
            null,
            null,
            [new MinimalLeagueYearInfo(_year, false, true)],
            true,
            false,
            false,
            false,
            0);

        var supportedYear = new SupportedYear(_year, true, true, true, new LocalDate(2024, 12, 8), false);
        var leagueOptions = new LeagueOptions(
            orderedDrafts.Max(x => x.GamesToDraft),
            orderedDrafts.Max(x => x.CounterPicksToDraft),
            0,
            false,
            false,
            false,
            false,
            0,
            true,
            [new LeagueTagStatus(MasterGameTagDictionary.TagDictionary["PRT"], TagStatus.Banned)],
            _leagueSlots,
            PickupSystem.SemiPublicBiddingSecretCounterPicks,
            ScoringSystem.GetDefaultScoringSystem(_year),
            TradingSystem.Standard,
            TiebreakSystem.LowestProjectedPoints,
            ReleaseSystem.MustBeReleased,
            IneligibleGameSystem.CaseByCase,
            new AnnualDate(10, 1),
            new AnnualDate(10, 1),
            false);

        return new LeagueYear(
            league,
            supportedYear,
            leagueOptions,
            leagueDrafts,
            [],
            [],
            null,
            publishers,
            null,
            false,
            null);
    }

    internal void AddGame(DraftSpec draft, Publisher publisher, bool counterPick, int pickNumber, int overallPickNumber, Instant timestamp)
    {
        var publisherSpec = _publisherSpecs.Single(x => x.PublisherID == publisher.PublisherID);
        publisherSpec.Games.Add(new GameSpec(
            draft.DraftNumber,
            counterPick,
            pickNumber,
            overallPickNumber,
            timestamp));
    }

    internal void AddSkip(DraftSpec draft, Publisher publisher, bool counterPick, int pickNumber, bool isManualSkip)
    {
        var publisherSpec = _publisherSpecs.Single(x => x.PublisherID == publisher.PublisherID);
        publisherSpec.Skips.Add(new SkipSpec(draft.DraftNumber, counterPick, pickNumber, isManualSkip));
    }

    internal void PrefillStandardSlot(int draftPosition, int slotNumber = 1)
    {
        var publisherSpec = _publisherSpecs.Single(x => x.DraftPosition == draftPosition);
        publisherSpec.PrefilledStandardSlots.Add(slotNumber);
    }

    internal void PrefillAllStandardSlots(int draftPosition, int slotCount = 10)
    {
        for (var slotNumber = 1; slotNumber <= slotCount; slotNumber++)
        {
            PrefillStandardSlot(draftPosition, slotNumber);
        }
    }

    internal void DisconnectPublisher(int draftPosition)
    {
        _publisherSpecs.Single(x => x.DraftPosition == draftPosition).Disconnected = true;
    }

    internal void SetFantasyPoints(int draftPosition, decimal fantasyPoints)
    {
        _publisherSpecs.Single(x => x.DraftPosition == draftPosition).FantasyPoints = fantasyPoints;
    }

    private static LeagueDraft CreateLeagueDraft(
        LeagueYearKey leagueYearKey,
        GetDraftStatusTestBuilder.DraftSpec draftSpec,
        int? forceActiveDraftNumber,
        IReadOnlyList<GetDraftStatusTestBuilder.PublisherSpec> publisherSpecs)
    {
        var draftID = DraftIDFor(draftSpec.DraftNumber);
        var playStatus = draftSpec.PlayStatus;
        if (forceActiveDraftNumber == draftSpec.DraftNumber)
        {
            playStatus = PlayStatus.Drafting;
        }

        var publisherDraftInfo = publisherSpecs
            .Select(publisher => new PublisherDraftInfo(
                draftID,
                draftSpec.DraftNumber,
                publisher.PublisherID,
                publisher.DraftPosition,
                publisher.Skips
                    .Where(s => s.DraftNumber == draftSpec.DraftNumber)
                    .Select(s => new PublisherDraftPickSkip(s.CounterPick, s.PickNumber, s.IsManualSkip))
                    .ToList()))
            .ToList();

        return new LeagueDraft(
            draftID,
            leagueYearKey,
            draftSpec.DraftNumber,
            draftSpec.Name,
            null,
            draftSpec.GamesToDraft,
            draftSpec.CounterPicksToDraft,
            true,
            DraftOrderMode.Snake,
            DraftOrderMode.Snake,
            true,
            playStatus,
            publisherDraftInfo,
            playStatus.PlayStarted ? Instant.FromUtc(2025, 6, 1, 12, 0) : null);
    }

    internal static Guid DraftIDFor(int draftNumber) => Guid.Parse($"{draftNumber:D8}-0000-0000-0000-{draftNumber:D012}");

    private LeagueSlot TakeNextOpenSlot(HashSet<Guid> takenSlotIDs, bool counterPick)
    {
        var slot = _leagueSlots.FirstOrDefault(x => x.CounterPick == counterPick && !takenSlotIDs.Contains(x.LeagueSlotID))
            ?? throw new InvalidOperationException($"No open {(counterPick ? "counter pick" : "standard")} slot left for this publisher.");
        takenSlotIDs.Add(slot.LeagueSlotID);
        return slot;
    }

    private static PublisherGame CreatePrefilledStandardGame(Guid publisherID, LeagueSlot slot, decimal? fantasyPoints)
    {
        return new PublisherGame(
            publisherID,
            Guid.NewGuid(),
            $"Prefilled standard slot {slot.SlotNumber}",
            Instant.FromUtc(2025, 1, 1, 0, 0),
            false,
            null,
            null,
            false,
            fantasyPoints,
            null,
            slot.LeagueSlotID,
            null,
            null,
            null,
            null,
            null);
    }

    private static PublisherGame CreatePublisherGame(Guid publisherID, GameSpec gameSpec, LeagueSlot slot)
    {
        var draftID = DraftIDFor(gameSpec.DraftNumber);
        return new PublisherGame(
            publisherID,
            Guid.NewGuid(),
            $"Game d{gameSpec.DraftNumber}-{(gameSpec.CounterPick ? "cp" : "std")}-{gameSpec.OverallPickNumber}",
            gameSpec.Timestamp,
            gameSpec.CounterPick,
            null,
            null,
            false,
            null,
            null,
            slot.LeagueSlotID,
            gameSpec.PickNumber,
            gameSpec.OverallPickNumber,
            null,
            null,
            draftID);
    }

    internal sealed class PublisherSpec(Guid publisherID, string name, int draftPosition)
    {
        public Guid PublisherID { get; } = publisherID;
        public string Name { get; } = name;
        public int DraftPosition { get; } = draftPosition;
        public List<GameSpec> Games { get; } = [];
        public List<SkipSpec> Skips { get; } = [];
        public HashSet<int> PrefilledStandardSlots { get; } = [];
        public bool Disconnected { get; set; }
        public decimal? FantasyPoints { get; set; }
    }

    internal sealed class DraftSpec(int draftNumber, int gamesToDraft, int counterPicksToDraft, PlayStatus playStatus, string name)
    {
        public int DraftNumber { get; } = draftNumber;
        public int GamesToDraft { get; } = gamesToDraft;
        public int CounterPicksToDraft { get; } = counterPicksToDraft;
        public PlayStatus PlayStatus { get; } = playStatus;
        public string Name { get; } = name;
        public int PickSequence { get; set; }
    }

    internal sealed record GameSpec(int DraftNumber, bool CounterPick, int PickNumber, int OverallPickNumber, Instant Timestamp);
    internal sealed record SkipSpec(int DraftNumber, bool CounterPick, int PickNumber, bool IsManualSkip);
}

internal sealed class DraftScenarioBuilder
{
    private readonly GetDraftStatusTestBuilder _root;
    private readonly GetDraftStatusTestBuilder.DraftSpec _draft;

    internal DraftScenarioBuilder(GetDraftStatusTestBuilder root, GetDraftStatusTestBuilder.DraftSpec draft)
    {
        _root = root;
        _draft = draft;
    }

    public DraftScenarioBuilder PickStandard() => Pick(counterPick: false, DraftPhase.StandardGames);

    public DraftScenarioBuilder PickCounterPick() => Pick(counterPick: true, DraftPhase.CounterPicks);

    public DraftScenarioBuilder SkipPick(bool isManual = false)
    {
        var leagueYear = _root.BuildLeagueYear(forceActiveDraftNumber: _draft.DraftNumber);
        var status = DraftFunctions.GetDraftStatus(leagueYear, GetDraftStatusTestBuilder.CurrentDate)
            ?? throw new InvalidOperationException($"Cannot skip in draft {_draft.DraftNumber}: draft has no active turn.");

        _root.AddSkip(_draft, status.NextDraftPublisher, status.NextPick.CounterPick, status.RoundNumber, isManual);
        return this;
    }

    public DraftScenarioBuilder PrefillStandardSlot(int draftPosition, int slotNumber = 1)
    {
        _root.PrefillStandardSlot(draftPosition, slotNumber);
        return this;
    }

    public DraftScenarioBuilder PrefillAllStandardSlots(int draftPosition, int slotCount = 10)
    {
        _root.PrefillAllStandardSlots(draftPosition, slotCount);
        return this;
    }

    public DraftScenarioBuilder DisconnectPublisher(int draftPosition)
    {
        _root.DisconnectPublisher(draftPosition);
        return this;
    }

    public DraftScenarioBuilder SetFantasyPoints(int draftPosition, decimal fantasyPoints)
    {
        _root.SetFantasyPoints(draftPosition, fantasyPoints);
        return this;
    }

    public DraftScenarioBuilder WithDraft(int gamesToDraft, int counterPicksToDraft, PlayStatus playStatus, string? name = null) =>
        _root.WithDraft(gamesToDraft, counterPicksToDraft, playStatus, name);

    public LeagueYear Build() => _root.Build();

    private DraftScenarioBuilder Pick(bool counterPick, DraftPhase expectedPhase)
    {
        var leagueYear = _root.BuildLeagueYear(forceActiveDraftNumber: _draft.DraftNumber);
        var status = DraftFunctions.GetDraftStatus(leagueYear, GetDraftStatusTestBuilder.CurrentDate)
            ?? throw new InvalidOperationException($"Cannot pick in draft {_draft.DraftNumber}: draft has no active turn.");

        if (!status.DraftPhase.Equals(expectedPhase))
        {
            throw new InvalidOperationException(
                $"Cannot {(counterPick ? "counter-pick" : "pick a standard game")} in draft {_draft.DraftNumber}: current phase is {status.DraftPhase}.");
        }

        _draft.PickSequence++;
        var timestamp = Instant.FromUtc(2025, 6, 1, 12, _draft.PickSequence);
        _root.AddGame(_draft, status.NextDraftPublisher, counterPick, status.RoundNumber, status.OverallPickNumber, timestamp);
        return this;
    }
}
