using FantasyCritic.Lib.Extensions;

namespace FantasyCritic.Lib.BusinessLogicFunctions;

public static class LeagueSlotDifferenceFunctions
{
    // One line per change, for the league manager action log. Slots are matched by ID, so editing a slot's tags or name
    // is reported as a change to that slot, not as one slot removed and another added. Kept and added slots are named
    // by their new number, removed slots by their old one, and a kept slot whose number changed says what it was.
    public static IReadOnlyList<string> GetSlotDifferences(IReadOnlyList<LeagueSlot> existingSlots, IReadOnlyList<LeagueSlot> newSlots, IReadOnlyList<LeagueDraft> drafts)
    {
        var newSlotDictionary = newSlots.ToDictionary(x => x.LeagueSlotID);

        // A slot can't change kind and keep its ID (a game's slot reference includes the counter pick flag),
        // so a slot whose flag changed counts as removed and added.
        var keptSlots = existingSlots
            .Select(x => (Existing: x, New: newSlotDictionary.GetValueOrDefault(x.LeagueSlotID)))
            .Where(x => x.New is not null && x.New.CounterPick == x.Existing.CounterPick)
            .Select(x => new KeptSlot(x.Existing, x.New!))
            .ToList();
        var keptSlotIDs = keptSlots
            .Select(x => x.Existing.LeagueSlotID)
            .ToHashSet();
        var removedSlots = existingSlots
            .Where(x => !keptSlotIDs.Contains(x.LeagueSlotID))
            .OrderBy(x => x.CounterPick)
            .ThenBy(x => x.SlotNumber)
            .ToList();
        var addedSlots = newSlots
            .Where(x => !keptSlotIDs.Contains(x.LeagueSlotID))
            .OrderBy(x => x.CounterPick)
            .ThenBy(x => x.SlotNumber)
            .ToList();

        List<string> differences = [];
        foreach (var removedSlot in removedSlots)
        {
            differences.Add($"{GetSlotLabel(removedSlot)} removed{GetRequirementSuffix(removedSlot, drafts)}.");
        }

        foreach (var keptSlot in keptSlots.OrderBy(x => x.New.CounterPick).ThenBy(x => x.New.SlotNumber))
        {
            var existing = keptSlot.Existing;
            var updated = keptSlot.New;
            var label = GetSlotLabel(updated);
            if (existing.SlotNumber != updated.SlotNumber)
            {
                label += $" (was slot {existing.SlotNumber + 1})";
            }

            if (SlotWasReordered(keptSlot, keptSlots, removedSlots, addedSlots))
            {
                differences.Add($"{GetSlotLabel(existing)} moved to slot {updated.SlotNumber + 1}.");
            }

            if (!existing.RequiredTags.ToHashSet().SetEquals(updated.RequiredTags))
            {
                differences.Add($"{label} required tags changed from {GetTagsString(existing.RequiredTags, "or")} to {GetTagsString(updated.RequiredTags, "or")}.");
            }
            if (!existing.BannedTags.ToHashSet().SetEquals(updated.BannedTags))
            {
                differences.Add($"{label} banned tags changed from {GetTagsString(existing.BannedTags, "and")} to {GetTagsString(updated.BannedTags, "and")}.");
            }

            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "name", x => x.SlotName));
            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "short name", x => x.SlotShortName));
            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "description", x => x.SlotDescription));
            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "color", x => x.SlotColor));

            if (existing.UsesCustomScores != updated.UsesCustomScores)
            {
                if (updated.UsesCustomScores)
                {
                    differences.Add($"{label} set to only use custom scores.");
                }
                else
                {
                    differences.Add($"{label} set to not only use custom scores.");
                }
            }

            if (existing.OpensStartingWithDraftID != updated.OpensStartingWithDraftID)
            {
                if (updated.OpensStartingWithDraftID.HasValue)
                {
                    var matchingDraft = drafts.SingleOrDefault(x => x.DraftID == updated.OpensStartingWithDraftID.Value);
                    if (matchingDraft is null)
                    {
                        throw new Exception($"Draft could not be found matching: {updated.OpensStartingWithDraftID.Value}.");
                    }
                    differences.Add($"{label} tied to draft #{matchingDraft.DraftNumber} ({matchingDraft.Name}).");
                }
                else
                {
                    differences.Add($"{label} unlinked from any draft.");
                }
            }

            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "'Can be Filled Starting on Date'", x => x.CanBeFilledStartingOnDate));
            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "'Cannot be Filled Starting on Date'", x => x.CannotBeFilledStartingOnDate));
            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "'Must be Released Before or on Date'", x => x.MustBeReleasedBeforeOrOnDate));
            differences.AddIfNotNull(GetDifferenceString(existing, updated, label, "'Must be Released After or on Date'", x => x.MustBeReleasedAfterOrOnDate));

        }

        foreach (var addedSlot in addedSlots)
        {
            differences.Add($"{GetSlotLabel(addedSlot)} added{GetRequirementSuffix(addedSlot, drafts)}.");
        }

        return differences;
    }

    // Adding or removing a slot renumbers the slots after it, which isn't worth a line each. A move is a kept slot whose
    // place among the kept slots of its kind changed. With nothing of that kind added or removed, any new number is a move.
    private static bool SlotWasReordered(KeptSlot keptSlot, IReadOnlyList<KeptSlot> keptSlots,
        IReadOnlyList<LeagueSlot> removedSlots, IReadOnlyList<LeagueSlot> addedSlots)
    {
        if (keptSlot.Existing.SlotNumber == keptSlot.New.SlotNumber)
        {
            return false;
        }

        bool counterPick = keptSlot.Existing.CounterPick;
        bool slotsOfKindAddedOrRemoved = removedSlots.Concat(addedSlots).Any(x => x.CounterPick == counterPick);
        if (!slotsOfKindAddedOrRemoved)
        {
            return true;
        }

        var keptSlotsOfKind = keptSlots.Where(x => x.Existing.CounterPick == counterPick).ToList();
        var existingRank = keptSlotsOfKind.OrderBy(x => x.Existing.SlotNumber).ToList().IndexOf(keptSlot);
        var newRank = keptSlotsOfKind.OrderBy(x => x.New.SlotNumber).ToList().IndexOf(keptSlot);
        return existingRank != newRank;
    }

    private static string GetSlotLabel(LeagueSlot slot)
    {
        var kind = slot.CounterPick ? "Counter Pick Slot" : "Slot";
        return $"{kind} {slot.SlotNumber + 1}";
    }

    private static string GetRequirementSuffix(LeagueSlot slot, IReadOnlyList<LeagueDraft> drafts)
    {
        List<string> parts = [];
        if (slot.SlotName is not null)
        {
            parts.Add($"named '{slot.SlotName}'");
        }
        if (slot.SlotShortName is not null)
        {
            parts.Add($"with short name '{slot.SlotShortName}'");
        }
        if (slot.SlotDescription is not null)
        {
            parts.Add($"with description '{slot.SlotDescription}'");
        }
        if (slot.SlotColor is not null)
        {
            parts.Add($"with color '{slot.SlotColor}'");
        }
        if (slot.UsesCustomScores)
        {
            parts.Add($"using only custom scores");
        }
        if (slot.OpensStartingWithDraftID is not null)
        {
            var matchingDraft = drafts.SingleOrDefault(x => x.DraftID == slot.OpensStartingWithDraftID.Value);
            if (matchingDraft is null)
            {
                throw new Exception($"Draft could not be found matching: {slot.OpensStartingWithDraftID.Value}.");
            }
            parts.Add($"tied to draft #{matchingDraft.DraftNumber} ({matchingDraft.Name})");
        }
        if (slot.CanBeFilledStartingOnDate is not null)
        {
            parts.Add($"with 'Can be Filled Starting on Date' of '{slot.CanBeFilledStartingOnDate.Value.ToISOString()}'");
        }
        if (slot.CannotBeFilledStartingOnDate is not null)
        {
            parts.Add($"with 'Cannot be Filled Starting on Date' of '{slot.CannotBeFilledStartingOnDate.Value.ToISOString()}'");
        }
        if (slot.MustBeReleasedBeforeOrOnDate is not null)
        {
            parts.Add($"with 'Must be Released Before or on Date' of '{slot.MustBeReleasedBeforeOrOnDate.Value.ToISOString()}'");
        }
        if (slot.MustBeReleasedAfterOrOnDate is not null)
        {
            parts.Add($"with 'Must be Released After or on Date' of '{slot.MustBeReleasedAfterOrOnDate.Value.ToISOString()}'");
        }

        if (slot.RequiredTags.Any())
        {
            parts.Add($"requiring {GetTagsString(slot.RequiredTags, "or")}");
        }
        if (slot.BannedTags.Any())
        {
            parts.Add($"banning {GetTagsString(slot.BannedTags, "and")}");
        }

        return parts.Any() ? $" ({string.Join(", ", parts)})" : "";
    }

    private static string GetTagsString(IReadOnlyList<MasterGameTag> tags, string joinOperator)
    {
        if (!tags.Any())
        {
            return "none";
        }

        return string.Join($" {joinOperator} ", tags.Select(x => x.ReadableName).Order().Select(x => $"'{x}'"));
    }

    private static string? GetDifferenceString(LeagueSlot existing, LeagueSlot updated, string label, string fieldName, Func<LeagueSlot, string?> selector)
    {
        var existingValue = selector.Invoke(existing);
        var updatedValue = selector.Invoke(updated);
        if (existingValue != updatedValue)
        {
            return $"{label} {fieldName} changed from {GetReadableString(existingValue)} to {GetReadableString(updatedValue)}.";
        }

        return null;
    }

    private static string? GetDifferenceString(LeagueSlot existing, LeagueSlot updated, string label, string fieldName, Func<LeagueSlot, LocalDate?> selector)
    {
        var existingValue = selector.Invoke(existing);
        var updatedValue = selector.Invoke(updated);
        if (existingValue != updatedValue)
        {
            return $"{label} {fieldName} changed from {GetReadableString(existingValue)} to {GetReadableString(updatedValue)}.";
        }

        return null;
    }

    private static string GetReadableString(string? value) => value is null ? "none" : $"'{value}'";
    private static string GetReadableString(LocalDate? value) => value is null ? "none" : $"'{value.Value.ToISOString()}'";

    private sealed record KeptSlot(LeagueSlot Existing, LeagueSlot New);
}
