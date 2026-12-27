import type { CSSProperties } from 'vue';
import { DateTime } from 'luxon';

import type { LeagueSlotListsRequest, LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueSlotViewModel, PublisherSlotViewModel } from '@/api/clients';
import type { DisplayedLeagueSlot, SlotDraft } from '@/types/vueTypes';
import { getEasternToday } from '@/utilities/easternToday';
import { getMatchingTag, getMultiBadgeColor, getStripedBackground } from '@/utilities/masterGameTags';

export function slotHasRequirements(requirements: LeagueSlotRequirementsViewModel): boolean {
  return requirements.requiredTags.length > 0 || requirements.bannedTags.length > 0;
}

export interface EmptySlotStatus {
  // Locked can't be filled yet, Closed no longer can, and Closing still can for now.
  state: 'Locked' | 'Closed' | 'Closing';
  // A locked slot waits for either a draft or an opening date, never both.
  draft?: SlotDraft;
  // Also set for a closed slot, as when it opened.
  openingDate?: string;
  closingDate?: string;
}

// Undefined when there is nothing to say: the slot has a game, or can be filled from now on.
export function getEmptySlotStatus(gameSlot: Pick<PublisherSlotViewModel, 'leagueSlot' | 'publisherGame'>, drafts: SlotDraft[]): EmptySlotStatus | undefined {
  if (gameSlot.publisherGame) {
    return undefined;
  }

  const { opensStartingWithDraftID, canBeFilledStartingOnDate: openingDate, cannotBeFilledStartingOnDate: closingDate } = gameSlot.leagueSlot;
  const draft = drafts.find((x) => x.draftID === opensStartingWithDraftID && !x.playStarted);
  if (draft) {
    return { state: 'Locked', draft };
  }

  const today = getEasternToday();
  if (closingDate && closingDate <= today) {
    return { state: 'Closed', openingDate, closingDate };
  }
  if (openingDate && openingDate > today) {
    return { state: 'Locked', openingDate, closingDate };
  }
  return closingDate ? { state: 'Closing', closingDate } : undefined;
}

export function isUnfillable(status: EmptySlotStatus | undefined): boolean {
  return status?.state === 'Locked' || status?.state === 'Closed';
}

const minimumDaysOpen = 7;

export function getEarliestClosingDate(openingDate: string): string {
  return DateTime.fromISO(openingDate).plus({ days: minimumDaysOpen }).toFormat('yyyy-MM-dd');
}

type SlotFillDates = Pick<LeagueSlotRequest, 'canBeFilledStartingOnDate' | 'cannotBeFilledStartingOnDate'>;
type SlotFillSettings = SlotFillDates & Pick<LeagueSlotRequest, 'opensStartingWithDraftID'>;

// Bids are processed once a week, so a slot that is open for less than that could miss them all.
export function isOpenLongEnough(slot: SlotFillDates): boolean {
  const { canBeFilledStartingOnDate: openingDate, cannotBeFilledStartingOnDate: closingDate } = slot;
  return !openingDate || !closingDate || closingDate >= getEarliestClosingDate(openingDate);
}

export function getLastDayOfYear(year: number): string {
  return `${year}-12-31`;
}

export function hasNoDateAfterYear(slot: SlotFillDates, year: number): boolean {
  return [slot.canBeFilledStartingOnDate, slot.cannotBeFilledStartingOnDate].every((date) => !date || date <= getLastDayOfYear(year));
}

export function combinesDraftWithDates(slot: SlotFillSettings): boolean {
  return !!slot.opensStartingWithDraftID && !!(slot.canBeFilledStartingOnDate || slot.cannotBeFilledStartingOnDate);
}

export function slotDatesAreValid(slot: SlotFillSettings, year: number): boolean {
  return !combinesDraftWithDates(slot) && isOpenLongEnough(slot) && hasNoDateAfterYear(slot, year);
}

export function allSlotDatesAreValid(slots: LeagueSlotListsRequest, year: number): boolean {
  return [...slots.standardGameSlots, ...slots.counterPickSlots].every((slot) => slotDatesAreValid(slot, year));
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
  const { slotName, slotShortName, slotDescription, slotColor, opensStartingWithDraftID, canBeFilledStartingOnDate, cannotBeFilledStartingOnDate } = slot;
  const hasOwnValue = [slotName, slotShortName, slotDescription, slotColor, opensStartingWithDraftID, canBeFilledStartingOnDate, cannotBeFilledStartingOnDate].some((value) => !!value);
  return slotHasRequirements(slot.requirements) || slot.usesCustomScores || hasOwnValue;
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
