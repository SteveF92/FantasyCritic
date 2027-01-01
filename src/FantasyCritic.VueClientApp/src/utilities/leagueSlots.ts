import type { CSSProperties } from 'vue';
import { DateTime } from 'luxon';

import type { LeagueSlotListsRequest, LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueSlotViewModel, PublisherGameViewModel, PublisherSlotViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import type { CopiedOptions, DisplayedLeagueSlot, SlotDraft } from '@/types/vueTypes';
import { getEasternToday } from '@/utilities/easternToday';
import { getMatchingTag, getMultiBadgeColor, getStripedBackground } from '@/utilities/masterGameTags';

type ReleaseDates = Pick<LeagueSlotRequirementsViewModel, 'mustBeReleasedAfterOrOnDate' | 'mustBeReleasedBeforeOrOnDate'>;

export function slotHasRequirements(requirements: LeagueSlotRequirementsViewModel): boolean {
  return requirements.requiredTags.length > 0 || requirements.bannedTags.length > 0 || hasReleaseDates(requirements);
}

// Whether it matters which slot this is, beyond its appearance.
export function hasOwnRules(slot: LeagueSlotRequest): boolean {
  const limitsWhenFilled = !!(slot.opensStartingWithDraftNumber || slot.canBeFilledStartingOnDate || slot.cannotBeFilledStartingOnDate);
  return slotHasRequirements(slot.requirements) || slot.usesCustomScores || limitsWhenFilled;
}

// A slot with custom scores ignores the game's real score, but not one that the manager gave it.
export function criticScoreIsIgnored(leagueSlot: Pick<LeagueSlotViewModel, 'usesCustomScores'> | undefined, game: Pick<PublisherGameViewModel, 'manualCriticScore'>): boolean {
  return !!leagueSlot?.usesCustomScores && !game.manualCriticScore;
}

export function isSaved(slot: LeagueSlotRequest): boolean {
  return !!slot.leagueSlotID;
}

export function hasReleaseDates(requirements: ReleaseDates): boolean {
  return !!(requirements.mustBeReleasedAfterOrOnDate || requirements.mustBeReleasedBeforeOrOnDate);
}

export interface EmptySlotStatus {
  // Locked can't be filled yet, Closed no longer can, and Closing still can for now. Missed takes only games that are
  // already released, so it can be filled with one that a player has, but not with a new pick.
  state: 'Locked' | 'Closed' | 'Closing' | 'Missed';
  // A locked slot waits for either a draft or an opening date, never both.
  draft?: SlotDraft;
  // Also set for a closed slot, as when it opened.
  openingDate?: string;
  closingDate?: string;
  lastReleaseDate?: string;
}

// Undefined when there is nothing to say: the slot has a game, or can be filled from now on.
export function getEmptySlotStatus(gameSlot: Pick<PublisherSlotViewModel, 'leagueSlot' | 'publisherGame'>, drafts: SlotDraft[]): EmptySlotStatus | undefined {
  if (gameSlot.publisherGame) {
    return undefined;
  }

  const { opensStartingWithDraftID, canBeFilledStartingOnDate: openingDate, cannotBeFilledStartingOnDate: closingDate, requirements } = gameSlot.leagueSlot;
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
  // A game counts as released on its release date. After the date's year, there is nothing left to do about the slot.
  const lastReleaseDate = requirements.mustBeReleasedBeforeOrOnDate;
  if (lastReleaseDate && lastReleaseDate <= today && today <= getLastDayOfYear(DateTime.fromISO(lastReleaseDate).year)) {
    return { state: 'Missed', lastReleaseDate };
  }
  return closingDate ? { state: 'Closing', closingDate } : undefined;
}

export function isUnfillable(status: EmptySlotStatus | undefined): boolean {
  return status?.state === 'Locked' || status?.state === 'Closed';
}

// Whether the slot is open today, whatever is in it.
export function isOpen(leagueSlot: LeagueSlotViewModel, drafts: SlotDraft[]): boolean {
  return !isUnfillable(getEmptySlotStatus({ leagueSlot }, drafts));
}

function addDays(date: string, days: number): string {
  return DateTime.fromISO(date).plus({ days }).toFormat('yyyy-MM-dd');
}

const minimumDaysOpen = 7;

type SlotFillDates = Pick<LeagueSlotRequest, 'canBeFilledStartingOnDate' | 'cannotBeFilledStartingOnDate'>;
type SlotFillSettings = SlotFillDates & Pick<LeagueSlotRequest, 'opensStartingWithDraftNumber'>;
type SlotDateSettings = SlotFillSettings & { requirements: ReleaseDates };

// Bids are processed once a week, so a slot that is open for less than that could miss them all.
export function isOpenLongEnough(slot: SlotFillDates): boolean {
  const { canBeFilledStartingOnDate: openingDate, cannotBeFilledStartingOnDate: closingDate } = slot;
  return !openingDate || !closingDate || closingDate >= addDays(openingDate, minimumDaysOpen);
}

function getFirstDayOfYear(year: number): string {
  return `${year}-01-01`;
}

function getLastDayOfYear(year: number): string {
  return `${year}-12-31`;
}

export function hasNoDateAfterYear(slot: SlotFillDates, year: number): boolean {
  return [slot.canBeFilledStartingOnDate, slot.cannotBeFilledStartingOnDate].every((date) => !date || date <= getLastDayOfYear(year));
}

// A season starts in the December before its year.
export function opensBeforeSeason(slot: SlotFillDates, year: number): boolean {
  const openingDate = slot.canBeFilledStartingOnDate;
  if (!openingDate) {
    return false;
  }

  const season = useInterLeagueStore().supportedYears.find((x) => x.year === year);
  // The start date comes with a time.
  return !!season && openingDate < season.startDate.slice(0, 10);
}

// Such a slot would be closed all year.
export function closesBeforeYear(slot: SlotFillDates, year: number): boolean {
  return !!slot.cannotBeFilledStartingOnDate && slot.cannotBeFilledStartingOnDate < getFirstDayOfYear(year);
}

export function combinesDraftWithDates(slot: SlotFillSettings): boolean {
  return !!slot.opensStartingWithDraftNumber && !!(slot.canBeFilledStartingOnDate || slot.cannotBeFilledStartingOnDate);
}

// Both the first and the last day count, so that all of February is long enough.
const minimumReleaseDays = 28;

function isLongEnoughToRelease(firstDate: string, lastDate: string): boolean {
  return lastDate >= addDays(firstDate, minimumReleaseDays - 1);
}

export type ReleaseDateProblem = 'OutsideYear' | 'RangeTooShort' | 'OpensTooLate' | 'OpensAfterMinimum' | 'ClosesAfterMaximum' | 'MinimumAfterMaximum';

export function getReleaseDateProblems(slot: SlotDateSettings, year: number): ReleaseDateProblem[] {
  const { canBeFilledStartingOnDate: openingDate, cannotBeFilledStartingOnDate: closingDate } = slot;
  const { mustBeReleasedAfterOrOnDate: minimumDate, mustBeReleasedBeforeOrOnDate: maximumDate } = slot.requirements;
  const problems: ReleaseDateProblem[] = [];

  if ([minimumDate, maximumDate].some((date) => date && (date < getFirstDayOfYear(year) || date > getLastDayOfYear(year)))) {
    problems.push('OutsideYear');
  } else if (minimumDate && maximumDate && minimumDate > maximumDate) {
    problems.push('MinimumAfterMaximum');
  } else if (!isLongEnoughToRelease(minimumDate ?? getFirstDayOfYear(year), maximumDate ?? getLastDayOfYear(year))) {
    problems.push('RangeTooShort');
  } else if (openingDate && !minimumDate && maximumDate && !isLongEnoughToRelease(openingDate, maximumDate)) {
    // Players can't pick up a released game, so the opening date acts as the minimum.
    problems.push('OpensTooLate');
  }

  if (openingDate && minimumDate && openingDate > minimumDate) {
    problems.push('OpensAfterMinimum');
  }
  // The closing date is the first day that the slot can't be filled.
  if (closingDate && maximumDate && closingDate > addDays(maximumDate, 1)) {
    problems.push('ClosesAfterMaximum');
  }

  return problems;
}

// These can be solved by changing either the opening or closing date or a release date.
export function involvesFillDates(problem: ReleaseDateProblem): boolean {
  return problem === 'OpensTooLate' || problem === 'OpensAfterMinimum' || problem === 'ClosesAfterMaximum';
}

export function slotDatesAreValid(slot: SlotDateSettings, year: number): boolean {
  const fillDatesAreValid = !combinesDraftWithDates(slot) && isOpenLongEnough(slot) && hasNoDateAfterYear(slot, year) && !opensBeforeSeason(slot, year) && !closesBeforeYear(slot, year);
  return fillDatesAreValid && getReleaseDateProblems(slot, year).length === 0;
}

// A league can only know its house rules if the slot that uses them explains itself.
export function customScoresAreExplained(slot: Pick<LeagueSlotRequest, 'usesCustomScores' | 'slotName' | 'slotShortName' | 'slotDescription'>): boolean {
  return !slot.usesCustomScores || [slot.slotName, slot.slotShortName, slot.slotDescription].every((text) => !!text?.trim());
}

export function allSlotsAreValid(slots: LeagueSlotListsRequest, year: number): boolean {
  return [...slots.standardGameSlots, ...slots.counterPickSlots].every((slot) => slotDatesAreValid(slot, year) && customScoresAreExplained(slot));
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

// What to call each slot that has no name of its own: the kind of game it needs, numbered among the slots of that kind.
export function getDefaultSlotNames(slots: Pick<LeagueSlotRequest, 'requirements'>[], counterPick: boolean): string[] {
  const kinds = slots.map(({ requirements: { requiredTags } }) => {
    if (counterPick) {
      return 'Counter Pick';
    }
    if (requiredTags.length === 0) {
      return 'Regular Game';
    }
    return requiredTags.length === 1 ? getMatchingTag(requiredTags[0]).readableName : 'Flex Slot';
  });
  return kinds.map((kind, index) => `${kind} ${kinds.slice(0, index + 1).filter((other) => other === kind).length}`);
}

export function slotRequestFromViewModel(slot: LeagueSlotViewModel, drafts: Pick<SlotDraft, 'draftID' | 'draftNumber'>[]): LeagueSlotRequest {
  return {
    leagueSlotID: slot.leagueSlotID,
    slotName: slot.slotName,
    slotShortName: slot.slotShortName,
    slotDescription: slot.slotDescription,
    slotColor: slot.slotColor,
    usesCustomScores: slot.usesCustomScores,
    opensStartingWithDraftNumber: drafts.find((draft) => draft.draftID === slot.opensStartingWithDraftID)?.draftNumber,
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

// The slots of a removed draft no longer wait for one. The drafts after it each move up a number, and take their slots
// with them.
export function followRemovedDraft(slots: LeagueSlotListsRequest, removedDraftNumber: number): LeagueSlotListsRequest {
  const follow = (slot: LeagueSlotRequest): LeagueSlotRequest => {
    const draftNumber = slot.opensStartingWithDraftNumber;
    if (!draftNumber || draftNumber < removedDraftNumber) {
      return slot;
    }
    return { ...slot, opensStartingWithDraftNumber: draftNumber === removedDraftNumber ? undefined : draftNumber - 1 };
  };
  return { standardGameSlots: slots.standardGameSlots.map(follow), counterPickSlots: slots.counterPickSlots.map(follow) };
}

function copySlot(source: LeagueSlotRequest, leagueSlotID: string | undefined): LeagueSlotRequest {
  const { requiredTags, bannedTags } = source.requirements;
  return { ...source, leagueSlotID, requirements: { ...source.requirements, requiredTags: [...requiredTags], bannedTags: [...bannedTags] } };
}

export function duplicateSlot(slots: LeagueSlotRequest[], index: number): LeagueSlotRequest[] {
  return slots.toSpliced(index + 1, 0, copySlot(slots[index], undefined));
}

// The slot with some of the source's options. Any the source doesn't have set are cleared.
export function copySlotOptions(slot: LeagueSlotRequest, source: LeagueSlotRequest, options: CopiedOptions): LeagueSlotRequest {
  const { requirements } = source;
  switch (options) {
    case 'All':
      return copySlot(source, slot.leagueSlotID);
    case 'Appearance':
      return { ...slot, slotName: source.slotName, slotShortName: source.slotShortName, slotDescription: source.slotDescription, slotColor: source.slotColor };
    case 'Tags':
      return { ...slot, requirements: { ...slot.requirements, requiredTags: [...requirements.requiredTags], bannedTags: [...requirements.bannedTags] } };
    case 'Draft':
      return { ...slot, opensStartingWithDraftNumber: source.opensStartingWithDraftNumber };
    case 'FillDates':
      return { ...slot, canBeFilledStartingOnDate: source.canBeFilledStartingOnDate, cannotBeFilledStartingOnDate: source.cannotBeFilledStartingOnDate };
    case 'ReleaseDates': {
      const { mustBeReleasedAfterOrOnDate, mustBeReleasedBeforeOrOnDate } = requirements;
      return { ...slot, requirements: { ...slot.requirements, mustBeReleasedAfterOrOnDate, mustBeReleasedBeforeOrOnDate } };
    }
    case 'CustomScores':
      return { ...slot, usesCustomScores: source.usesCustomScores };
  }
}

// For where the draft a slot goes with isn't shown as one of its options.
export function copyAllButDraft(slot: LeagueSlotRequest, source: LeagueSlotRequest): LeagueSlotRequest {
  return { ...copySlot(source, slot.leagueSlotID), opensStartingWithDraftNumber: slot.opensStartingWithDraftNumber };
}

// A saved slot that the next save will remove, and where it was: after another saved slot, or at the start, and then
// after some of the new ones.
export interface RemovedSlot {
  slot: LeagueSlotRequest;
  afterSlotID: string | undefined;
  newSlotsBetween: number;
}

export function getRemovedSlot(shownSlots: LeagueSlotRequest[], index: number): RemovedSlot {
  const lastSaved = shownSlots.slice(0, index).findLastIndex(isSaved);
  return { slot: shownSlots[index], afterSlotID: shownSlots[lastSaved]?.leagueSlotID, newSlotsBetween: index - lastSaved - 1 };
}

// The removed slots among the ones that are left, in the places they had.
export function placeRemovedSlots(slots: LeagueSlotRequest[], removedSlots: RemovedSlot[]): LeagueSlotRequest[] {
  let placed = slots;
  let waiting = removedSlots;
  while (waiting.length > 0) {
    // A removed slot may have been after another one that isn't placed yet.
    const next = waiting.find(({ afterSlotID }) => !afterSlotID || placed.some((slot) => slot.leagueSlotID === afterSlotID));
    if (!next) {
      return [...placed, ...waiting.map(({ slot }) => slot)];
    }
    let index = next.afterSlotID ? placed.findIndex((slot) => slot.leagueSlotID === next.afterSlotID) + 1 : 0;
    const lastIndex = index + next.newSlotsBetween;
    while (index < lastIndex && index < placed.length && !isSaved(placed[index])) {
      index++;
    }
    placed = placed.toSpliced(index, 0, next.slot);
    waiting = waiting.filter((removed) => removed !== next);
  }
  return placed;
}

export type SlotMoveDirection = 'Up' | 'Down';

export function moveSlot(slots: LeagueSlotRequest[], index: number, direction: SlotMoveDirection): LeagueSlotRequest[] {
  const newIndex = getMovedIndex(index, direction);
  return slots.with(index, slots[newIndex]).with(newIndex, slots[index]);
}

export function getMovedIndex(index: number, direction: SlotMoveDirection): number {
  return direction === 'Up' ? index - 1 : index + 1;
}

// New slots go after the last one without requirements, so special slots that sit at the end stay there.
function addSlots(slots: LeagueSlotRequest[], count: number): LeagueSlotRequest[] {
  const insertAt = slots.findLastIndex((slot) => !slotHasRequirements(slot.requirements)) + 1;
  const added = Array.from({ length: count }, () => newSlotRequest());
  return [...slots.slice(0, insertAt), ...added, ...slots.slice(insertAt)];
}

function isEdited(slot: LeagueSlotRequest): boolean {
  return hasOwnRules(slot) || [slot.slotName, slot.slotShortName, slot.slotDescription, slot.slotColor].some((value) => !!value);
}

// Whether the slot differs from others in anything but the draft it goes with.
export function isCustomized(slot: LeagueSlotRequest): boolean {
  return isEdited({ ...slot, opensStartingWithDraftNumber: undefined });
}

// The slots that aren't saved yet go before the ones that are. Of those, the slots nobody has edited go first, then the
// ones without requirements, then the ones with them.
function removeLastSlot(slots: LeagueSlotRequest[], ignoresDrafts: boolean): LeagueSlotRequest[] {
  const allSaved = slots.every(isSaved);
  const findLast = (matches: (slot: LeagueSlotRequest) => boolean) => slots.findLastIndex((slot) => (allSaved || !isSaved(slot)) && matches(slot));
  const lastUnedited = findLast((slot) => !(ignoresDrafts ? isCustomized(slot) : isEdited(slot)));
  const lastRegular = findLast((slot) => !slotHasRequirements(slot.requirements));
  const removeAt = [lastUnedited, lastRegular, findLast(() => true)].find((index) => index >= 0);
  return slots.filter((_slot, index) => index !== removeAt);
}

// Ignores drafts where nobody has tied the slots to them by hand.
export function resizeSlots(slots: LeagueSlotRequest[], count: number, ignoresDrafts = false): LeagueSlotRequest[] {
  if (count >= slots.length) {
    return addSlots(slots, count - slots.length);
  }

  let remaining = slots;
  while (remaining.length > count) {
    remaining = removeLastSlot(remaining, ignoresDrafts);
  }
  return remaining;
}
