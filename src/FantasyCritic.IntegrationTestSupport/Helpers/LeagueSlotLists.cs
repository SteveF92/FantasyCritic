using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.ApiClient;

namespace FantasyCritic.IntegrationTests.Helpers;

/// <summary>
/// Builds, copies and edits the slot lists that the settings requests carry.
/// </summary>
public static class LeagueSlotLists
{
    /// <summary>
    /// New slots for a create request: <paramref name="standardGames"/> standard slots, the last of which are special
    /// slots requiring <paramref name="specialSlotTags"/>' tags in order, then <paramref name="counterPicks"/>
    /// counter-pick slots.
    /// </summary>
    public static LeagueSlotListsRequest New(int standardGames, int counterPicks, IReadOnlyList<string[]>? specialSlotTags = null)
    {
        specialSlotTags ??= [];
        if (specialSlotTags.Count > standardGames)
        {
            throw new ArgumentException($"{specialSlotTags.Count} special slots don't fit in {standardGames} standard slots.");
        }

        var regularSlots = Enumerable.Range(0, standardGames - specialSlotTags.Count).Select(_ => NewSlot());
        var specialSlots = specialSlotTags.Select(NewSlot);
        return new LeagueSlotListsRequest
        {
            StandardGameSlots = regularSlots.Concat(specialSlots).ToList(),
            CounterPickSlots = Enumerable.Range(0, counterPicks).Select(_ => NewSlot()).ToList(),
        };
    }

    /// <summary>
    /// A slot the server hasn't saved yet. With no tags it's a regular slot.
    /// </summary>
    public static LeagueSlotRequest NewSlot(params string[] requiredTags) =>
        new()
        {
            LeagueSlotID = null,
            SlotName = null,
            Requirements = new LeagueSlotRequirementsViewModel { RequiredTags = requiredTags.ToList() },
        };

    /// <summary>
    /// The request that keeps these slots as they are. The lists are copied, so changing them leaves the response
    /// model alone.
    /// </summary>
    public static LeagueSlotListsRequest ToRequest(this LeagueSlotListsViewModel slots) =>
        new()
        {
            StandardGameSlots = slots.StandardGameSlots.Select(ToRequest).ToList(),
            CounterPickSlots = slots.CounterPickSlots.Select(ToRequest).ToList(),
        };

    public static LeagueSlotRequest ToRequest(this LeagueSlotViewModel slot) =>
        new()
        {
            LeagueSlotID = slot.LeagueSlotID,
            SlotName = slot.SlotName,
            Requirements = new LeagueSlotRequirementsViewModel { RequiredTags = slot.Requirements.RequiredTags.ToList() },
        };

    public static bool IsSpecial(this LeagueSlotViewModel slot) => slot.Requirements.RequiredTags.Count > 0;

    public static bool IsSpecial(this LeagueSlotRequest slot) => slot.Requirements.RequiredTags.Count > 0;

    /// <summary>
    /// The standard slots that require tags, in slot order.
    /// </summary>
    public static IReadOnlyList<LeagueSlotViewModel> SpecialSlots(this LeagueSlotListsViewModel slots) =>
        slots.StandardGameSlots.Where(IsSpecial).ToList();

    public static IReadOnlyList<LeagueSlotRequest> SpecialSlots(this LeagueSlotListsRequest slots) =>
        slots.StandardGameSlots.Where(IsSpecial).ToList();

    /// <summary>
    /// Adds <paramref name="count"/> regular slots after the last regular slot, where the slot editor puts them.
    /// </summary>
    public static void AddRegularSlots(this ICollection<LeagueSlotRequest> slots, int count)
    {
        var lastRegularIndex = slots.Select((slot, index) => (slot, index)).LastOrDefault(x => !x.slot.IsSpecial(), (null!, -1)).index;
        for (var i = 0; i < count; i++)
        {
            slots.Insert(lastRegularIndex + 1, NewSlot());
        }
    }

    /// <summary>
    /// Removes the last regular slot, as the slot editor does when the count goes down.
    /// </summary>
    public static LeagueSlotRequest RemoveLastRegularSlot(this ICollection<LeagueSlotRequest> slots)
    {
        var slot = slots.Last(x => !x.IsSpecial());
        slots.Remove(slot);
        return slot;
    }

    public static LeagueSlotRequest RemoveLast(this ICollection<LeagueSlotRequest> slots)
    {
        var slot = slots.Last();
        slots.Remove(slot);
        return slot;
    }

    /// <summary>
    /// Puts <paramref name="slot"/> at <paramref name="index"/>. The generated client's lists are only collections.
    /// </summary>
    public static void Insert(this ICollection<LeagueSlotRequest> slots, int index, LeagueSlotRequest slot)
    {
        var reordered = slots.ToList();
        reordered.Insert(index, slot);
        slots.Clear();
        foreach (var item in reordered)
        {
            slots.Add(item);
        }
    }
}
