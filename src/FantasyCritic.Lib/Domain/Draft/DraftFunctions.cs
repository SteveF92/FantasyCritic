using FantasyCritic.Lib.Identity;

namespace FantasyCritic.Lib.Domain.Draft;

public static class DraftFunctions
{
    public static bool LeagueIsReadyToSetDraftOrder(IEnumerable<Publisher> publishersInLeague, IEnumerable<IMinimalFantasyCriticUser> activeUsers)
    {
        if (publishersInLeague.Count(x => x.User is not null) != activeUsers.Count())
        {
            return false;
        }

        if (publishersInLeague.Count(x => x.User is not null) < 2 || publishersInLeague.Count() > 20)
        {
            return false;
        }

        return true;
    }

    public static IReadOnlyList<string> GetStartDraftResult(LeagueYear leagueYear, LeagueDraft leagueDraft, IEnumerable<IMinimalFantasyCriticUser> activeUsers, bool isManager, bool conferenceDraftsNotEnabled)
    {
        if (leagueDraft.PlayStatus.PlayStarted)
        {
            return ["Draft is already started."];
        }

        var supportedYear = leagueYear.SupportedYear;
        List<string> errors = [];

        if (activeUsers.Count() < 2)
        {
            errors.Add("You need to have at least two players in the league.");
        }

        if (activeUsers.Count() > 20)
        {
            errors.Add("You cannot have more than 20 players in the league. You should consider a conference.");
        }

        if (leagueYear.Publishers.Count(x => x.User is not null) != activeUsers.Count())
        {
            errors.Add("Not every player has created a publisher.");
        }

        if (!supportedYear.OpenForPlay)
        {
            errors.Add($"This year is not yet open for play. It will become available on {supportedYear.StartDate}.");
        }

        if (!leagueDraft.DraftOrderSet)
        {
            errors.Add(isManager ? "You must set the draft order." : "Your league manager must set the draft order.");
        }

        if (leagueDraft.GamesToDraft == 0 && leagueDraft.CounterPicksToDraft == 0)
        {
            errors.Add("This draft has no games or counter picks configured. Please edit the draft settings to add games to draft.");
        }

        if (leagueDraft.GamesToDraft > 0)
        {
            bool anyPublisherHasOpenStandardSlot = leagueYear.Publishers.Any(p =>
                p.PublisherGames.Count(g => !g.CounterPick) < leagueYear.Options.StandardGames);
            if (!anyPublisherHasOpenStandardSlot)
            {
                errors.Add("No player has any open standard game slots. All slots are already filled. More standard slots will need to be added in order to start this draft.");
            }
        }

        if (leagueDraft.CounterPicksToDraft > 0)
        {
            bool anyPublisherHasOpenCounterPickSlot = leagueYear.Publishers.Any(p =>
                p.PublisherGames.Count(g => g.CounterPick) < leagueYear.Options.CounterPicks);
            if (!anyPublisherHasOpenCounterPickSlot)
            {
                errors.Add("No player has any open counter pick slots. All slots are already filled. More counter pick slots will need to be added in order to start this draft.");
            }
        }

        if (conferenceDraftsNotEnabled)
        {
            errors.Add("The conference manager has not enabled drafting yet.");
        }

        errors.AddRange(ValidateDrafts(leagueYear.Drafts));
        errors.AddRange(GetNotEnoughSlotsErrors(leagueYear, leagueDraft));

        return errors;
    }

    /// <summary>
    /// A draft fits if the earlier drafts left room for it, or if some player has enough open slots to use every round.
    /// The second lets a manager raise a later draft to replace dropped games. Players whose rosters fill up are skipped.
    /// </summary>
    private static IReadOnlyList<string> GetNotEnoughSlotsErrors(LeagueYear leagueYear, LeagueDraft draftStartingNow)
    {
        List<string> errors = [];
        var options = leagueYear.Options;
        var earlierDrafts = leagueYear.Drafts.Where(x => x.DraftNumber < draftStartingNow.DraftNumber).ToList();

        var mostOpenStandardSlots = GetMostOpenSlots(leagueYear, false);
        var remainingSlots = Math.Max(options.StandardGames - earlierDrafts.Sum(x => x.GamesToDraft), mostOpenStandardSlots);
        if (draftStartingNow.GamesToDraft > remainingSlots)
        {
            errors.Add($"This draft is configured to draft {draftStartingNow.GamesToDraft} standard games, but the league only has {remainingSlots} standard game slots remaining. Add more slots or reduce the number of games to draft.");
        }

        var mostOpenCounterPickSlots = GetMostOpenSlots(leagueYear, true);
        var remainingCounterPickSlots = Math.Max(options.CounterPicks - earlierDrafts.Sum(x => x.CounterPicksToDraft), mostOpenCounterPickSlots);
        if (draftStartingNow.CounterPicksToDraft > remainingCounterPickSlots)
        {
            errors.Add($"This draft is configured to draft {draftStartingNow.CounterPicksToDraft} counter picks, but the league only has {remainingCounterPickSlots} counter pick slots remaining. Add more slots or reduce the number of counter picks to draft.");
        }

        return errors;
    }

    private static int GetMostOpenSlots(LeagueYear leagueYear, bool counterPick)
    {
        var totalSlots = counterPick ? leagueYear.Options.CounterPicks : leagueYear.Options.StandardGames;
        return leagueYear.Publishers
            .Select(x => totalSlots - x.PublisherGames.Count(g => g.CounterPick == counterPick))
            .DefaultIfEmpty(0)
            .Max();
    }

    public static IReadOnlyList<string> ValidateDrafts(IReadOnlyList<LeagueDraft> leagueDrafts)
    {
        List<string> errors = [];

        foreach (var draft in leagueDrafts)
        {
            if (draft.GamesToDraft < 0)
            {
                errors.Add($"Draft '{draft.Name}': games to draft cannot be negative.");
            }

            if (draft.CounterPicksToDraft < 0)
            {
                errors.Add($"Draft '{draft.Name}': counter picks to draft cannot be negative.");
            }

            if (draft.GamesToDraft == 0 && draft.CounterPicksToDraft == 0)
            {
                errors.Add($"Draft '{draft.Name}': must draft at least one game.");
            }

            if (draft.CounterPicksMustBeFromThisDraft && draft.CounterPicksToDraft > draft.GamesToDraft)
            {
                errors.Add($"Draft '{draft.Name}': can't have more drafted counter picks than drafted games if they must come from this draft.");
            }
        }

        return errors;
    }

    public static DraftStatus? GetDraftStatus(LeagueYear leagueYear, LocalDate currentDate)
    {
        if (leagueYear.ActiveDraft is null)
        {
            return null;
        }

        var previousDraftPicks = GetPastDraftPicks(leagueYear, leagueYear.ActiveDraft);
        var processedPicks = GetFutureDraftPicks(leagueYear, leagueYear.ActiveDraft, previousDraftPicks, currentDate);
        if (processedPicks.NextPick is null)
        {
            return null;
        }

        var previousDraftPick = previousDraftPicks.LastOrDefault();
        var previousNonSkippedPick = previousDraftPicks.LastOrDefault(x => !x.Skipped);
        var skippedPicksSinceLastRealPick = previousDraftPicks
            .Reverse()
            .TakeWhile(x => x.Skipped)
            .Reverse()
            .ToList();

        var draftStatus = new DraftStatus(leagueYear.ActiveDraft, processedPicks.NextPick, previousDraftPick, previousNonSkippedPick,
            processedPicks.PicksToSkip, skippedPicksSinceLastRealPick);
        return draftStatus;
    }

    /// <summary>
    /// Returns auto-skips that remain when the draft has no next real pick (including the case where
    /// <see cref="GetDraftStatus"/> returns null because every remaining turn would be skipped).
    /// </summary>
    public static IReadOnlyList<FutureDraftPick> GetTrailingPicksToSkip(LeagueYear leagueYear, LocalDate currentDate)
    {
        if (leagueYear.ActiveDraft is null)
        {
            return [];
        }

        var previousDraftPicks = GetPastDraftPicks(leagueYear, leagueYear.ActiveDraft);
        var processedPicks = GetFutureDraftPicks(leagueYear, leagueYear.ActiveDraft, previousDraftPicks, currentDate);
        if (processedPicks.NextPick is not null)
        {
            return [];
        }

        return processedPicks.PicksToSkip;
    }

    public static Result<IReadOnlyList<KeyValuePair<Publisher, int>>> GetDraftPositions(LeagueYear leagueYear, DraftOrderType draftOrderType,
        IReadOnlyList<Guid>? manualPublisherDraftPositions, LeagueYear? previousLeagueYear, SystemWideValues? systemWideValues, int targetDraftNumber)
    {
        if (draftOrderType.Equals(DraftOrderType.Manual))
        {
            if (manualPublisherDraftPositions is null)
            {
                return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("Draft Order Setting failed.");
            }
            return GetDraftPositionsInternal(leagueYear, manualPublisherDraftPositions);
        }

        Random rng = new Random();
        if (draftOrderType.Equals(DraftOrderType.Random))
        {
            return GetDraftPositionsInternal(leagueYear, leagueYear.Publishers.Select(x => x.PublisherID).OrderBy(_ => rng.Next()).ToList());
        }

        if (draftOrderType.Equals(DraftOrderType.InverseStandings))
        {
            if (previousLeagueYear is null)
            {
                return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("There is no previous year to use for standings.");
            }

            if (!previousLeagueYear.IsFirstDraftFinished)
            {
                return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("The previous league year was not completed.");
            }

            var previousYearPublishers = previousLeagueYear.Publishers
                .OrderBy(x => x.GetTotalFantasyPoints(previousLeagueYear.SupportedYear, previousLeagueYear.Options));

            List<Publisher> currentYearPublishersInOrder = [];
            foreach (var previousYearPublisher in previousYearPublishers)
            {
                var currentYearPublisher = leagueYear.GetUserPublisher(previousYearPublisher.User);
                if (currentYearPublisher is null)
                {
                    continue;
                }

                currentYearPublishersInOrder.Add(currentYearPublisher);
            }

            var notInLastYearPublishers = leagueYear.Publishers.Except(currentYearPublishersInOrder).OrderBy(_ => rng.Next()).ToList();
            var midpoint = currentYearPublishersInOrder.Count / 2;
            currentYearPublishersInOrder.InsertRange(midpoint, notInLastYearPublishers);

            return GetDraftPositionsInternal(leagueYear, currentYearPublishersInOrder.Select(x => x.PublisherID).ToList());
        }

        if (draftOrderType.Equals(DraftOrderType.InverseProjectedPoints))
        {
            if (targetDraftNumber <= 1)
            {
                return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("Inverse projected points is only available for drafts after the first.");
            }

            if (systemWideValues is null)
            {
                return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("Draft Order Setting failed.");
            }

            var previousDraft = leagueYear.Drafts.SingleOrDefault(x => x.DraftNumber == targetDraftNumber - 1);
            if (previousDraft is null)
            {
                return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("Draft Order Setting failed.");
            }

            var previousDraftID = previousDraft.DraftID;
            var orderedPublishers = leagueYear.Publishers
                .OrderBy(x => x.GetProjectedFantasyPoints(leagueYear, systemWideValues))
                .ThenBy(x => x.GetTotalFantasyPoints(leagueYear.SupportedYear, leagueYear.Options))
                .ThenByDescending(x => x.GetDraftPosition(previousDraftID))
                .ThenBy(x => x.PublisherID)
                .ToList();

            return GetDraftPositionsInternal(leagueYear, orderedPublishers.Select(x => x.PublisherID).ToList());
        }

        return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("Draft Order Setting failed.");
    }

    private static Result<IReadOnlyList<KeyValuePair<Publisher, int>>> GetDraftPositionsInternal(LeagueYear leagueYear, IReadOnlyList<Guid> publisherIDsInRequestedDraftOrder)
    {
        List<KeyValuePair<Publisher, int>> draftPositions = [];
        for (var index = 0; index < publisherIDsInRequestedDraftOrder.Count; index++)
        {
            var requestPublisher = publisherIDsInRequestedDraftOrder[index];
            var publisher = leagueYear.GetPublisherByID(requestPublisher);
            if (publisher is null)
            {
                return Result.Failure<IReadOnlyList<KeyValuePair<Publisher, int>>>("Draft Order Setting failed.");
            }

            draftPositions.Add(new KeyValuePair<Publisher, int>(publisher, index + 1));
        }
        return draftPositions;
    }

    private static IReadOnlyList<PastDraftPick> GetPastDraftPicks(LeagueYear leagueYear, LeagueDraft draft)
    {
        if (draft.GamesToDraft == 0 && draft.CounterPicksToDraft == 0)
        {
            return [];
        }

        var draftedGames = leagueYear.Publishers
            .SelectMany(x => x.PublisherGames)
            .Where(x => x.DraftID == draft.DraftID)
            .ToList();

        var invalidGames = draftedGames.Where(g => !g.PickNumber.HasValue || !g.OverallPickNumber.HasValue).ToList();
        if (invalidGames.Count > 0)
        {
            throw new InvalidOperationException(
                $"Draft {draft.DraftID} has {invalidGames.Count} game(s) with missing draft position data. " +
                $"First bad game belongs to publisher {invalidGames[0].PublisherID}.");
        }

        var gameDictionary = draftedGames.ToDictionary(x => (x.CounterPick, x.OverallPickNumber!.Value));

        var skipLookup = draft.PublisherDraftInfo
            .SelectMany(info => info.PickSkips, (info, skip) => (Key: (info.PublisherID, skip.CounterPick, skip.PickNumber), Skip: skip))
            .ToDictionary(x => x.Key, x => x.Skip);

        var draftPicks = new List<PastDraftPick>();

        int overallPickNumber = 1;
        for (int roundNumber = 1; roundNumber <= draft.GamesToDraft; roundNumber++)
        {
            //Standard picks always start forwards from draft order, linear makes them restart from start of draft order each round.
            bool roundIsForwardBasedOnDraftOrder = draft.StandardGameDraftOrderMode.Equals(DraftOrderMode.Linear) || roundNumber % 2 != 0;
            var publishers = roundIsForwardBasedOnDraftOrder
                ? leagueYear.Publishers.OrderBy(x => x.GetDraftPosition(draft.DraftID)).ToList()
                : leagueYear.Publishers.OrderByDescending(x => x.GetDraftPosition(draft.DraftID)).ToList();

            foreach (var publisher in publishers)
            {
                var standardPickSkip = skipLookup.GetValueOrDefault((publisher.PublisherID, false, roundNumber));
                if (standardPickSkip is not null)
                {
                    draftPicks.Add(new PastDraftPick(publisher, false, roundNumber, null, standardPickSkip.IsManualSkip));
                    // overallPickNumber does NOT advance — skip holds the position without consuming it
                    continue;
                }

                var pickedGame = gameDictionary.GetValueOrDefault((false, overallPickNumber));
                if (pickedGame is null)
                {
                    return draftPicks;  // frontier reached, remaining turns are future
                }

                draftPicks.Add(new PastDraftPick(publisher, false, roundNumber, pickedGame, null));
                overallPickNumber++;
            }
        }

        overallPickNumber = 1;
        for (int roundNumber = 1; roundNumber <= draft.CounterPicksToDraft; roundNumber++)
        {
            //Counter picks always start backwards from draft order, linear makes them restart from end of draft order each round.
            bool roundIsBackwardBasedOnDraftOrder = draft.CounterPickDraftOrderMode.Equals(DraftOrderMode.Linear) || roundNumber % 2 != 0;
            var publishers = roundIsBackwardBasedOnDraftOrder
                ? leagueYear.Publishers.OrderByDescending(x => x.GetDraftPosition(draft.DraftID)).ToList()
                : leagueYear.Publishers.OrderBy(x => x.GetDraftPosition(draft.DraftID)).ToList();

            foreach (var publisher in publishers)
            {
                var counterPickSkip = skipLookup.GetValueOrDefault((publisher.PublisherID, true, roundNumber));
                if (counterPickSkip is not null)
                {
                    draftPicks.Add(new PastDraftPick(publisher, true, roundNumber, null, counterPickSkip.IsManualSkip));
                    continue;
                }

                var pickedGame = gameDictionary.GetValueOrDefault((true, overallPickNumber));
                if (pickedGame is null)
                {
                    return draftPicks;  // frontier reached, remaining turns are future
                }

                draftPicks.Add(new PastDraftPick(publisher, true, roundNumber, pickedGame, null));
                overallPickNumber++;
            }
        }

        return draftPicks;
    }

    private static PickProcessingResult GetFutureDraftPicks(LeagueYear leagueYear, LeagueDraft activeDraft, IReadOnlyList<PastDraftPick> pastDraftPicks, LocalDate currentDate)
    {
        var resolvedTurns = pastDraftPicks
            .Select(p => (p.CounterPick, p.RoundNumber, p.Publisher.PublisherID))
            .ToHashSet();

        var nextStandardPickNumber = pastDraftPicks.Count(p => !p.CounterPick && !p.Skipped) + 1;
        var nextCounterPickNumber = pastDraftPicks.Count(p => p.CounterPick && !p.Skipped) + 1;

        var picksToSkip = new List<FutureDraftPick>();

        for (int roundNumber = 1; roundNumber <= activeDraft.GamesToDraft; roundNumber++)
        {
            //Standard picks always start forwards from draft order, linear makes them restart from start of draft order each round.
            bool roundIsForwardBasedOnDraftOrder = activeDraft.StandardGameDraftOrderMode.Equals(DraftOrderMode.Linear) || roundNumber % 2 != 0;
            var publishers = roundIsForwardBasedOnDraftOrder
                ? leagueYear.Publishers.OrderBy(x => x.GetDraftPosition(activeDraft.DraftID)).ToList()
                : leagueYear.Publishers.OrderByDescending(x => x.GetDraftPosition(activeDraft.DraftID)).ToList();

            foreach (var publisher in publishers)
            {
                if (resolvedTurns.Contains((false, roundNumber, publisher.PublisherID)))
                {
                    continue;
                }

                if (ShouldSkipPublisher(publisher, false, leagueYear, currentDate))
                {
                    picksToSkip.Add(new FutureDraftPick(publisher, false, roundNumber, null));
                }
                else
                {
                    var nextPick = new FutureDraftPick(publisher, false, roundNumber, nextStandardPickNumber);
                    return new PickProcessingResult(nextPick, picksToSkip);
                }
            }
        }

        for (int roundNumber = 1; roundNumber <= activeDraft.CounterPicksToDraft; roundNumber++)
        {
            //Counter picks always start backwards from draft order, linear makes them restart from end of draft order each round.
            bool roundIsBackwardBasedOnDraftOrder = activeDraft.CounterPickDraftOrderMode.Equals(DraftOrderMode.Linear) || roundNumber % 2 != 0;
            var publishers = roundIsBackwardBasedOnDraftOrder
                ? leagueYear.Publishers.OrderByDescending(x => x.GetDraftPosition(activeDraft.DraftID)).ToList()
                : leagueYear.Publishers.OrderBy(x => x.GetDraftPosition(activeDraft.DraftID)).ToList();

            foreach (var publisher in publishers)
            {
                if (resolvedTurns.Contains((true, roundNumber, publisher.PublisherID)))
                {
                    continue;
                }

                if (ShouldSkipPublisher(publisher, true, leagueYear, currentDate))
                {
                    picksToSkip.Add(new FutureDraftPick(publisher, true, roundNumber, null));
                }
                else
                {
                    var nextPick = new FutureDraftPick(publisher, true, roundNumber, nextCounterPickNumber);
                    return new PickProcessingResult(nextPick, picksToSkip);
                }
            }
        }

        return new PickProcessingResult(null, picksToSkip);
    }

    private static bool ShouldSkipPublisher(Publisher publisher, bool counterPick, LeagueYear leagueYear, LocalDate currentDate)
    {
        if (publisher.User is null)
        {
            return true;
        }

        var publisherSlots = publisher.GetPublisherSlots(leagueYear);
        bool hasOpenSlotThatCanBeFilled = publisherSlots.Any(x => x.CounterPick == counterPick && x.PublisherGame is null &&
            leagueYear.SlotCanBeFilled(x.LeagueSlot, currentDate));
        return !hasOpenSlotThatCanBeFilled;
    }
}
