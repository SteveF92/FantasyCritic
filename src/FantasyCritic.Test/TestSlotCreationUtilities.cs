using System;
using System.Collections.Generic;
using System.Linq;
using FantasyCritic.Lib.Domain;
using NodaTime;

namespace FantasyCritic.Test;

public static class TestSlotCreationUtilities
{
    public static IReadOnlyList<LeagueSlot> GetBasicSlots(int standardGames, int counterPicks)
    {
        var standardGameSlots = Enumerable.Range(1, standardGames).Select(x => BuildSlot(Guid.NewGuid(), false, x)).ToList();
        var counterPickSlots = Enumerable.Range(1, counterPicks).Select(x => BuildSlot(Guid.NewGuid(), true, x)).ToList();
        return [.. standardGameSlots, .. counterPickSlots];
    }

    // A plain slot, so a test only names the settings it is about.
    public static LeagueSlot BuildSlot(Guid leagueSlotID, bool counterPick, int slotNumber, string? slotName = null,
        IReadOnlyList<MasterGameTag>? requiredTags = null, IReadOnlyList<MasterGameTag>? bannedTags = null,
        string? slotShortName = null, string? slotDescription = null, string? slotColor = null, bool usesCustomScores = false, Guid? opensStartingWithDraftID = null,
        LocalDate? canBeFilledStartingOnDate = null, LocalDate? cannotBeFilledStartingOnDate = null,
        LocalDate? mustBeReleasedBeforeOrOnDate = null, LocalDate? mustBeReleasedAfterOrOnDate = null)
    {
        return new LeagueSlot(leagueSlotID, counterPick, slotNumber,
            slotName, slotShortName, slotDescription, slotColor, usesCustomScores, opensStartingWithDraftID,
            canBeFilledStartingOnDate, cannotBeFilledStartingOnDate, mustBeReleasedBeforeOrOnDate, mustBeReleasedAfterOrOnDate,
            requiredTags ?? [], bannedTags ?? []);
    }
}
