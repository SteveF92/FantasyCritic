import type { CSSProperties } from 'vue';

import type { LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueSlotViewModel, PublisherSlotViewModel } from '@/api/clients';
import type { DisplayedLeagueSlot, SlotDraft } from '@/types/vueTypes';
import { getMatchingTag, getMultiBadgeColor, getStripedBackground } from '@/utilities/masterGameTags';

export function slotHasRequirements(requirements: LeagueSlotRequirementsViewModel): boolean {
  return requirements.requiredTags.length > 0 || requirements.bannedTags.length > 0;
}

// The draft that has to start before the slot opens, if it hasn't yet. A slot that already has a game is never locked.
export function getLockingDraft(gameSlot: Pick<PublisherSlotViewModel, 'leagueSlot' | 'publisherGame'>, drafts: SlotDraft[]): SlotDraft | undefined {
  return gameSlot.publisherGame ? undefined : drafts.find((draft) => draft.draftID === gameSlot.leagueSlot.opensStartingWithDraftID && !draft.playStarted);
}

const counterPickColor = '#aa1e1e';

// The first color stands for a slot with stripes.
export function getSlotColor(slot: DisplayedLeagueSlot): string {
  if (slot.slotColor) {
    return `#${slot.slotColor}`;
  }
  if (slot.counterPick) {
    return counterPickColor;
  }
  const requiredTags = slot.requirements.requiredTags;
  return requiredTags.length > 0 ? `#${getMatchingTag(requiredTags[0]).badgeColor}` : '#cccccc';
}

export function getSlotBackground(slot: DisplayedLeagueSlot): CSSProperties {
  const requiredTags = slot.requirements.requiredTags;
  if (!slot.slotColor && slot.counterPick && requiredTags.length > 0) {
    // As many red stripes as tags, side by side, make the first half red.
    const redHalf = requiredTags.map(() => counterPickColor);
    return getStripedBackground([...redHalf, ...requiredTags.map((tagName) => `#${getMatchingTag(tagName).badgeColor}`)]);
  }
  if (!slot.slotColor && requiredTags.length > 1) {
    return getMultiBadgeColor(requiredTags);
  }
  return { backgroundColor: getSlotColor(slot) };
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

function isEdited(slot: LeagueSlotRequest): boolean {
  return slotHasRequirements(slot.requirements) || slot.usesCustomScores || !!(slot.slotName || slot.slotShortName || slot.slotDescription || slot.slotColor || slot.opensStartingWithDraftID);
}

// The slots nobody has edited go first, then the ones without requirements, then the ones with them.
function removeLastSlot(slots: LeagueSlotRequest[]): LeagueSlotRequest[] {
  const lastUnedited = slots.findLastIndex((slot) => !isEdited(slot));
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
