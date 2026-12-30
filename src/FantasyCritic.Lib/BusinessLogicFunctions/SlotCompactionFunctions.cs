using FantasyCritic.Lib.Domain.Combinations;

namespace FantasyCritic.Lib.BusinessLogicFunctions;

public static class SlotCompactionFunctions
{
    /// <summary>
    /// Finds the moves that close the gaps in each publisher's roster after games are removed.
    /// A gap only means something when slots differ, so games are compacted only if every slot of their kind is the same,
    /// standard slots and counter pick slots separately. Closing a gap could otherwise move a game into a slot it isn't
    /// eligible for, or into a closed slot, which would free up an open one. Compacted games take the lowest-numbered
    /// slots of their kind, standard games in the order they were acquired, then by current slot.
    /// Returns only the games that have to move.
    /// </summary>
    public static IReadOnlyDictionary<PublisherGame, LeagueSlot> GetCompactedSlotAssignments(IEnumerable<LeagueYearPublisherPair> publisherPairs)
    {
        Dictionary<PublisherGame, LeagueSlot> slotAssignments = [];
        foreach (var (leagueYear, publisher) in publisherPairs)
        {
            var slotDictionary = leagueYear.Options.LeagueSlotDictionary;
            if (AllSlotsAreTheSame(leagueYear.Options.StandardGameSlots))
            {
                var standardGames = publisher.PublisherGames
                    .Where(x => !x.CounterPick)
                    .OrderBy(x => x.Timestamp).ThenBy(x => slotDictionary[x.LeagueSlotID].SlotNumber)
                    .ToList();
                AddMoves(standardGames, leagueYear.Options.StandardGameSlots, publisher, slotAssignments);
            }

            if (AllSlotsAreTheSame(leagueYear.Options.CounterPickSlots))
            {
                var counterPicks = publisher.PublisherGames
                    .Where(x => x.CounterPick)
                    .OrderBy(x => slotDictionary[x.LeagueSlotID].SlotNumber)
                    .ToList();
                AddMoves(counterPicks, leagueYear.Options.CounterPickSlots, publisher, slotAssignments);
            }
        }

        return slotAssignments;
    }

    private static bool AllSlotsAreTheSame(IReadOnlyList<LeagueSlot> slots) => !slots.Any(x => x.IsSpecial || x.LimitsWhenItCanBeFilled);

    private static void AddMoves(IReadOnlyList<PublisherGame> orderedGames, IEnumerable<LeagueSlot> slotsOfKind, Publisher publisher,
        Dictionary<PublisherGame, LeagueSlot> slotAssignments)
    {
        var orderedSlots = slotsOfKind.OrderBy(x => x.SlotNumber).ToList();
        if (orderedGames.Count > orderedSlots.Count)
        {
            throw new Exception($"Publisher {publisher.PublisherID} has more games than slots of that kind.");
        }

        for (int i = 0; i < orderedGames.Count; i++)
        {
            if (orderedGames[i].LeagueSlotID != orderedSlots[i].LeagueSlotID)
            {
                slotAssignments[orderedGames[i]] = orderedSlots[i];
            }
        }
    }
}
