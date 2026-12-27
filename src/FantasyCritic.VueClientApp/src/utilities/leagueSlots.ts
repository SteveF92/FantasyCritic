import type { LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueSlotViewModel } from '@/api/clients';

export function slotHasRequirements(requirements: LeagueSlotRequirementsViewModel): boolean {
  return requirements.requiredTags.length > 0;
}

export function slotRequestFromViewModel(slot: LeagueSlotViewModel): LeagueSlotRequest {
  return {
    leagueSlotID: slot.leagueSlotID,
    slotName: slot.slotName,
    slotShortName: slot.slotShortName,
    slotDescription: slot.slotDescription,
    slotColor: slot.slotColor,
    usesCustomScores: slot.usesCustomScores,
    opensStartingWithDraftID: slot.opensStartingWithDraftID,
    canBeFilledStartingOnDate: slot.canBeFilledStartingOnDate,
    cannotBeFilledStartingOnDate: slot.cannotBeFilledStartingOnDate,
    requirements: {
      mustBeReleasedBeforeOrOnDate: slot.requirements.mustBeReleasedBeforeOrOnDate,
      mustBeReleasedAfterOrOnDate: slot.requirements.mustBeReleasedAfterOrOnDate,
      requiredTags: [...slot.requirements.requiredTags],
      bannedTags: [...slot.requirements.bannedTags]
    }
  };
}

export function newSlotRequest(): LeagueSlotRequest {
  return {
    leagueSlotID: undefined,
    slotName: undefined,
    usesCustomScores: false,
    requirements: {
      requiredTags: [],
      bannedTags: []
    }
  };
}

// New slots go after the last one without requirements, so special slots that sit at the end stay there.
function addSlots(slots: LeagueSlotRequest[], count: number): LeagueSlotRequest[] {
  const insertAt = slots.findLastIndex((slot) => !slotHasRequirements(slot.requirements)) + 1;
  const added = Array.from({ length: count }, () => newSlotRequest());
  return [...slots.slice(0, insertAt), ...added, ...slots.slice(insertAt)];
}

// The slots nobody has edited go first, then the ones that only have a name, then the ones with requirements.
function removeLastSlot(slots: LeagueSlotRequest[]): LeagueSlotRequest[] {
  const lastUnedited = slots.findLastIndex((slot) => !slotHasRequirements(slot.requirements) && !slot.slotName);
  const lastRegular = slots.findLastIndex((slot) => !slotHasRequirements(slot.requirements));
  const removeAt = [lastUnedited, lastRegular, slots.length - 1].find((index) => index >= 0);
  return slots.filter((_slot, index) => index !== removeAt);
}

export function resizeSlots(slots: LeagueSlotRequest[], count: number): LeagueSlotRequest[] {
  if (count >= slots.length) {
    return addSlots(slots, count - slots.length);
  }

  let remaining = slots;
  while (remaining.length > count) {
    remaining = removeLastSlot(remaining);
  }
  return remaining;
}
