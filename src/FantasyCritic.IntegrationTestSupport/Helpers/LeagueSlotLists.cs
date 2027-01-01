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
    /// A slot the league scores itself. The server wants everything that explains its rules to be filled in.
    /// </summary>
    public static LeagueSlotRequest NewCustomScoringSlot()
    {
        var slot = NewSlot();
        slot.UsesCustomScores = true;
        slot.SlotName = "House Rules";
        slot.SlotShortName = "HOUSE";
        slot.SlotDescription = "Scored by the league";
        return slot;
    }

    /// <summary>
    /// A new slot with a value for every option that can be set together: a draft tie rules out opening and closing dates.
    /// </summary>
    public static LeagueSlotRequest NewSlotWithEveryOption(int year, int? draftNumber = null)
    {
        static DateTimeOffset Date(int year, int month, int day) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);

        return new LeagueSlotRequest
        {
            LeagueSlotID = null,
            SlotName = "Summer Slot",
            SlotShortName = "SUM",
            SlotDescription = "A summer game, scored by the league",
            SlotColor = "12ab34",
            UsesCustomScores = true,
            OpensStartingWithDraftNumber = draftNumber,
            CanBeFilledStartingOnDate = draftNumber is null ? Date(year, 2, 1) : null,
            CannotBeFilledStartingOnDate = draftNumber is null ? Date(year, 5, 1) : null,
            Requirements = new LeagueSlotRequirementsViewModel
            {
                RequiredTags = [SlotTestHelpers.NewGame],
                BannedTags = [SlotTestHelpers.Remake, SlotTestHelpers.Remaster],
                MustBeReleasedAfterOrOnDate = Date(year, 6, 1),
                MustBeReleasedBeforeOrOnDate = Date(year, 8, 31),
            },
        };
    }

    /// <summary>
    /// Everything about a slot except its ID, for comparing what was asked for with what was saved.
    /// </summary>
    public static string DescribeOptions(this LeagueSlotRequest slot) =>
        string.Join(" | ", slot.SlotName, slot.SlotShortName, slot.SlotDescription, slot.SlotColor, $"custom scores: {slot.UsesCustomScores}",
            $"draft: {slot.OpensStartingWithDraftNumber}",
            $"filled: {slot.CanBeFilledStartingOnDate:yyyy-MM-dd} to {slot.CannotBeFilledStartingOnDate:yyyy-MM-dd}",
            $"released: {slot.Requirements.MustBeReleasedAfterOrOnDate:yyyy-MM-dd} to {slot.Requirements.MustBeReleasedBeforeOrOnDate:yyyy-MM-dd}",
            $"requires: {string.Join(",", slot.Requirements.RequiredTags.Order())}", $"bans: {string.Join(",", slot.Requirements.BannedTags.Order())}");

    /// <summary>
    /// The league's saved slots, standard first, described as <see cref="DescribeOptions(LeagueSlotRequest)"/> does.
    /// </summary>
    public static IReadOnlyList<string> DescribeSlotOptions(this LeagueYearViewModel leagueYear)
    {
        var slots = leagueYear.Settings.Slots.ToRequest(leagueYear.Drafts);
        return slots.StandardGameSlots.Concat(slots.CounterPickSlots).Select(DescribeOptions).ToList();
    }

    /// <summary>
    /// The request that keeps these slots as they are. The lists are copied, so changing them leaves the response
    /// model alone. A slot tied to a draft needs the league's <paramref name="drafts"/>, because responses name a draft
    /// by ID and requests by number.
    /// </summary>
    public static LeagueSlotListsRequest ToRequest(this LeagueSlotListsViewModel slots, IEnumerable<LeagueDraftViewModel>? drafts = null)
    {
        var draftList = drafts?.ToList();
        return new LeagueSlotListsRequest
        {
            StandardGameSlots = slots.StandardGameSlots.Select(x => x.ToRequest(draftList)).ToList(),
            CounterPickSlots = slots.CounterPickSlots.Select(x => x.ToRequest(draftList)).ToList(),
        };
    }

    public static LeagueSlotRequest ToRequest(this LeagueSlotViewModel slot, IReadOnlyList<LeagueDraftViewModel>? drafts = null) =>
        new()
        {
            LeagueSlotID = slot.LeagueSlotID,
            SlotName = slot.SlotName,
            SlotShortName = slot.SlotShortName,
            SlotDescription = slot.SlotDescription,
            SlotColor = slot.SlotColor,
            UsesCustomScores = slot.UsesCustomScores,
            OpensStartingWithDraftNumber = GetDraftNumber(slot, drafts),
            CanBeFilledStartingOnDate = slot.CanBeFilledStartingOnDate,
            CannotBeFilledStartingOnDate = slot.CannotBeFilledStartingOnDate,
            Requirements = new LeagueSlotRequirementsViewModel
            {
                RequiredTags = slot.Requirements.RequiredTags.ToList(),
                BannedTags = slot.Requirements.BannedTags.ToList(),
                MustBeReleasedAfterOrOnDate = slot.Requirements.MustBeReleasedAfterOrOnDate,
                MustBeReleasedBeforeOrOnDate = slot.Requirements.MustBeReleasedBeforeOrOnDate,
            },
        };

    private static int? GetDraftNumber(LeagueSlotViewModel slot, IReadOnlyList<LeagueDraftViewModel>? drafts)
    {
        if (slot.OpensStartingWithDraftID is null)
        {
            return null;
        }

        var draft = drafts?.SingleOrDefault(x => x.DraftID == slot.OpensStartingWithDraftID)
            ?? throw new InvalidOperationException($"Slot {slot.LeagueSlotID} is tied to a draft, so its request needs the league's drafts.");
        return draft.DraftNumber;
    }

    public static bool IsSpecial(this LeagueSlotViewModel slot) => IsSpecial(slot.UsesCustomScores, slot.Requirements);

    public static bool IsSpecial(this LeagueSlotRequest slot) => IsSpecial(slot.UsesCustomScores, slot.Requirements);

    private static bool IsSpecial(bool usesCustomScores, LeagueSlotRequirementsViewModel requirements) =>
        usesCustomScores || requirements.RequiredTags.Count > 0 || requirements.BannedTags.Count > 0 ||
        requirements.MustBeReleasedAfterOrOnDate.HasValue || requirements.MustBeReleasedBeforeOrOnDate.HasValue;

    /// <summary>
    /// The standard slots that don't take every game or don't score normally, in slot order.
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
