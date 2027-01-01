import type { LeagueSlotListsRequest, LeagueSlotRequest, LeagueSlotRequirementsViewModel } from '@/api/clients';
import { getEasternToday } from '@/utilities/easternToday';
import { isSame } from '@/utilities/editLeagueForm';
import type { ExperienceLevel } from '@/utilities/leagueCreationPresets';
import { copyAllButDraft, newSlotRequest, resizeSlots } from '@/utilities/leagueSlots';
import { canWaitForDraft, divideAcrossDrafts, getDraftNumber, setDraftNumber, sortByDraft } from '@/utilities/slotDrafts';
import { compareSpecialness } from '@/utilities/slotOrder';

// SpreadReleases has slots for games that release in different quarters, SpreadPicks has slots that open in different
// quarters, and CalledShots has slots to fill early with a game that releases at the end of the year.
export type TimedPreset = 'SpreadReleases' | 'SpreadPicks' | 'CalledShots';

export interface ChosenPresets {
  // Requires different kinds of games.
  variety: boolean;
  timed?: TimedPreset;
}

interface SlotDates {
  opens?: string;
  closes?: string;
  releasesFrom?: string;
  releasesUntil?: string;
}

export function computeSpecialSlots(standardGames: number, experienceLevel: ExperienceLevel): LeagueSlotRequirementsViewModel[] {
  if (experienceLevel === 'Beginner') return [];
  const numberOfSpecialSlots = Math.floor(standardGames / 2);
  if (numberOfSpecialSlots < 1) return [];

  const slots: LeagueSlotRequirementsViewModel[] = [];
  const includeExpansion = numberOfSpecialSlots >= 2;
  const includeRemake = numberOfSpecialSlots >= 2;
  const nonNgfCount = (includeExpansion ? 1 : 0) + (includeRemake ? 1 : 0);
  const ngfCount = Math.max(0, numberOfSpecialSlots - nonNgfCount);

  for (let i = 0; i < ngfCount; i++) {
    slots.push(buildNewSlotRequirements({ requiredTags: ['NewGamingFranchise'] }));
  }
  if (includeExpansion) {
    slots.push(buildNewSlotRequirements({ requiredTags: ['ExpansionPack'] }));
  }
  if (includeRemake) {
    slots.push(buildNewSlotRequirements({ requiredTags: ['PartialRemake', 'Remake', 'Reimagining', 'DirectorsCut'] }));
  }
  return slots;
}

function buildNewSlotRequirements(requirements: Partial<LeagueSlotRequirementsViewModel>): LeagueSlotRequirementsViewModel {
  return {
    mustBeReleasedBeforeOrOnDate: requirements.mustBeReleasedBeforeOrOnDate,
    mustBeReleasedAfterOrOnDate: requirements.mustBeReleasedAfterOrOnDate,
    requiredTags: [...(requirements?.requiredTags ?? [])],
    bannedTags: [...(requirements?.bannedTags ?? [])]
  };
}

// A draft with fewer games is hardly worth holding.
export const fewestGamesPerDraft = 4;

// Half of the games in the first draft, rounded down, and the rest spread evenly over the others. Any left over go one
// each to the first drafts, starting with the very first, which never gets fewer than a later one. The first draft gets
// less than half when the later ones wouldn't have enough games otherwise.
export function splitGamesAcrossDrafts(games: number, numberOfDrafts: number): number[] {
  const laterDrafts = numberOfDrafts - 1;
  if (laterDrafts <= 0) {
    return [games];
  }

  const half = Math.floor(games / 2);
  const gamesPerLaterDraft = Math.min(Math.floor((games - half) / laterDrafts), Math.floor(games / numberOfDrafts));
  if (gamesPerLaterDraft < fewestGamesPerDraft && games >= fewestGamesPerDraft * numberOfDrafts) {
    return [games - fewestGamesPerDraft * laterDrafts, ...Array.from({ length: laterDrafts }, () => fewestGamesPerDraft)];
  }

  const leftOver = games - half - gamesPerLaterDraft * laterDrafts;
  return [half, ...Array.from({ length: laterDrafts }, () => gamesPerLaterDraft)].map((count, index) => (index < leftOver ? count + 1 : count));
}

// Like the games, but any left over go to the later drafts, since an even number over 2 in one draft is unbalanced. One
// counter pick over four drafts still goes to the first, not the second.
export function splitCounterPicksAcrossDrafts(counterPicks: number, numberOfDrafts: number): number[] {
  const laterDrafts = numberOfDrafts - 1;
  if (laterDrafts <= 0) {
    return [counterPicks];
  }

  let firstDraft = Math.floor(counterPicks / 2);
  while (firstDraft < Math.ceil((counterPicks - firstDraft) / laterDrafts)) {
    firstDraft++;
  }
  const remaining = counterPicks - firstDraft;
  const later = Array.from({ length: laterDrafts }, (_draft, index) => Math.floor(remaining / laterDrafts) + (index < remaining % laterDrafts ? 1 : 0));
  return [firstDraft, ...later];
}

// Only a few slots get dates, whatever the size of the roster. Only quarters that haven't started count, so that a league has
// months to hold its draft before it's too late to fill a slot, and never the first, since many leagues draft during it.
function getDatesToGive(preset: TimedPreset, year: number): SlotDates[] {
  const today = getEasternToday();
  const second = { releasesFrom: `${year}-04-01`, releasesUntil: `${year}-06-30` };
  const third = { releasesFrom: `${year}-07-01`, releasesUntil: `${year}-09-30` };
  const fourth = { releasesFrom: `${year}-10-01`, releasesUntil: `${year}-12-31` };
  const upcoming = [second, third, fourth].filter((quarter) => quarter.releasesFrom > today);

  switch (preset) {
    case 'SpreadReleases':
      return upcoming;
    case 'SpreadPicks':
      return upcoming.map((quarter) => ({ opens: quarter.releasesFrom }));
    case 'CalledShots':
      return getCalledShots(fourth, year, today);
  }
}

// To be filled by the end of this quarter, or of the next one when this one has less than a month left. By the third quarter,
// that would be too close to the releases.
function getCalledShots(lastQuarter: SlotDates, year: number, today: string): SlotDates[] {
  let closes: string;
  if (today < `${year}-03-01`) {
    closes = `${year}-04-01`;
  } else if (today < `${year}-06-01`) {
    closes = `${year}-07-01`;
  } else {
    return [];
  }
  const calledShot = { closes, ...lastQuarter };
  return [calledShot, calledShot];
}

// Late in the year, there may be nothing left for a preset to do.
export function getOfferedTimedPresets(year: number, offersFillDates: boolean): TimedPreset[] {
  const presets: TimedPreset[] = offersFillDates ? ['SpreadReleases', 'SpreadPicks', 'CalledShots'] : ['SpreadReleases'];
  return presets.filter((preset) => getDatesToGive(preset, year).length > 0);
}

// Later drafts may be held at any time, so only slots for the end of the year are safe with them.
function getDraftForReleases(releasesFrom: string | undefined, releasesUntil: string | undefined, lastDraft: number): number | undefined {
  if (releasesFrom && releasesFrom.slice(5) >= '10-01') {
    return lastDraft;
  }
  return releasesUntil ? 1 : undefined;
}

const franchiseTags = ['NewGamingFranchise'];

function addFranchises(slots: number, franchises: number): string[][] {
  return Array.from({ length: slots }, (_slot, index) => (index < slots - franchises ? [] : franchiseTags));
}

// The expansion pack is in the first draft and the remake in the second, if they have room. A third of a draft's other
// slots, rounded down, are new gaming franchises, which leaves at least two regular slots for each.
function getTagsByDraft(slots: LeagueSlotRequest[]): string[][] {
  const draftNumbers = slots.map(getDraftNumber);
  const drafts = [...new Set(draftNumbers)].map((draftNumber) => ({ draftNumber, slots: draftNumbers.filter((other) => other === draftNumber).length, otherTags: [] as string[][] }));
  getStandardTags(slots.length).otherTags.forEach((tags, index) => {
    const draftsWithRoom = drafts.filter((draft) => draft.otherTags.length < draft.slots);
    (draftsWithRoom.find((draft) => draft.draftNumber === index + 1) ?? draftsWithRoom[0]).otherTags.push(tags);
  });

  const tagsByDraft = new Map(
    drafts.map((draft) => {
      const remaining = draft.slots - draft.otherTags.length;
      return [draft.draftNumber, [...addFranchises(remaining, Math.floor(remaining / 3)), ...draft.otherTags]];
    })
  );
  return draftNumbers.map((draftNumber) => tagsByDraft.get(draftNumber)!.shift()!);
}

// Divides the slots across the drafts as a new league's are, with none left for pickups, and nothing else about them
// changed. Slots with release dates, and then ones of the kinds that a preset gives a draft, go there first. Any others go
// wherever there is the most room. Without any required tags, those go to the drafts in order.
export function divideAsRecommended({ standardGameSlots, counterPickSlots }: LeagueSlotListsRequest, numberOfDrafts: number): LeagueSlotListsRequest {
  const describeTags = (tags: string[]) => tags.toSorted().join();
  const divided = divideAcrossDrafts(standardGameSlots.map(newSlotRequest), splitGamesAcrossDrafts(standardGameSlots.length, numberOfDrafts));
  const anyTags = standardGameSlots.some((slot) => slot.requirements.requiredTags.length > 0);
  const tagsOfEachPlace = anyTags ? getTagsByDraft(divided) : divided.map((): string[] => []);
  const openPlaces = divided.map((slot, index) => ({ draftNumber: getDraftNumber(slot), tags: describeTags(tagsOfEachPlace[index]) }));
  const takePlace = (index: number) => openPlaces.splice(index, 1)[0].draftNumber;
  const draftNumbers = new Map<LeagueSlotRequest, number>();

  // Ones with opening or closing dates can only go with the first draft.
  const [dated, undated] = [false, true].map((canWait) => standardGameSlots.filter((slot) => canWaitForDraft(slot) === canWait));
  for (const slot of dated) {
    takePlace(0);
    draftNumbers.set(slot, 1);
  }
  const giveMatchingPlace = (slot: LeagueSlotRequest, draftNumber?: number) => {
    const index = openPlaces.findIndex((place) => place.tags === describeTags(slot.requirements.requiredTags) && (!draftNumber || place.draftNumber === draftNumber));
    if (index >= 0) {
      draftNumbers.set(slot, takePlace(index));
    }
  };
  for (const slot of undated) {
    const draftNumber = getDraftForReleases(slot.requirements.mustBeReleasedAfterOrOnDate, slot.requirements.mustBeReleasedBeforeOrOnDate, numberOfDrafts);
    if (draftNumber) {
      giveMatchingPlace(slot, draftNumber);
    }
  }
  for (const slot of undated.filter((other) => !draftNumbers.has(other))) {
    giveMatchingPlace(slot);
  }
  for (const slot of undated.filter((other) => !draftNumbers.has(other))) {
    const countRoom = (draftNumber: number) => openPlaces.filter((place) => place.draftNumber === draftNumber).length;
    const mostRoom = Math.max(...openPlaces.map((place) => countRoom(place.draftNumber)));
    draftNumbers.set(slot, takePlace(openPlaces.findIndex((place) => countRoom(place.draftNumber) === mostRoom)));
  }

  return {
    standardGameSlots: standardGameSlots.map((slot) => setDraftNumber(slot, draftNumbers.get(slot)!)),
    counterPickSlots: divideAcrossDrafts(counterPickSlots, splitCounterPicksAcrossDrafts(counterPickSlots.length, numberOfDrafts))
  };
}

// Whether each draft has the recommended slots. It doesn't matter which of several that are alike a draft has.
export function isDividedAsRecommended(slots: LeagueSlotListsRequest, numberOfDrafts: number): boolean {
  const describe = (list: LeagueSlotRequest[]) =>
    list.map((slot) => `${getDraftNumber(slot)} ${JSON.stringify({ ...copyAllButDraft(slot, slot), leagueSlotID: undefined, opensStartingWithDraftNumber: undefined })}`).toSorted();
  const recommended = divideAsRecommended(slots, numberOfDrafts);
  return isSame(describe(slots.standardGameSlots), describe(recommended.standardGameSlots)) && isSame(describe(slots.counterPickSlots), describe(recommended.counterPickSlots));
}

function getTagsOfOneDraft(count: number): string[][] {
  const { franchises, otherTags } = getStandardTags(count);
  return [...addFranchises(count - otherTags.length, franchises), ...otherTags];
}

function getStandardTags(count: number): { franchises: number; otherTags: string[][] } {
  const specialTags = computeSpecialSlots(count, 'Standard').map((requirements) => requirements.requiredTags);
  const otherTags = specialTags.filter((tags) => !tags.includes('NewGamingFranchise'));
  return { franchises: specialTags.length - otherTags.length, otherTags };
}

// The order a league with one draft has: special slots last, and ones with release dates by date.
function sortInUsualOrder(slots: LeagueSlotRequest[]): LeagueSlotRequest[] {
  const firstReleaseDate = (slot: LeagueSlotRequest) => slot.requirements.mustBeReleasedAfterOrOnDate ?? '';
  return slots.toSorted((first, second) => compareSpecialness(first, second) || firstReleaseDate(first).localeCompare(firstReleaseDate(second)));
}

// The dates go to the last slots that don't require any tags, in order.
function getDatesOfEachSlot(draftNumbers: number[], tagsOfEachSlot: string[][], datesToGive: SlotDates[]): (SlotDates | undefined)[] {
  const datesOfEachSlot = draftNumbers.map((): SlotDates | undefined => undefined);
  const lastDraft = Math.max(...draftNumbers);
  for (const dates of datesToGive.toReversed()) {
    const isFree = (index: number) => tagsOfEachSlot[index].length === 0 && !datesOfEachSlot[index];
    const suitedDraft = getDraftForReleases(dates.releasesFrom, dates.releasesUntil, lastDraft);
    const indexInDraft = draftNumbers.findLastIndex((draftNumber, index) => draftNumber === suitedDraft && isFree(index));
    const index = indexInDraft >= 0 ? indexInDraft : draftNumbers.findLastIndex((_draftNumber, other) => isFree(other));
    if (index >= 0) {
      datesOfEachSlot[index] = dates;
    }
  }
  return datesOfEachSlot;
}

// Sets up the game slots for all of the chosen presets together. The options of a preset that isn't chosen are cleared,
// and those that no preset sets stay as they are. With several drafts, each has its own mix of tags, and the slots end up in
// the usual order rather than draft by draft.
export function applySlotPresets(slots: LeagueSlotListsRequest, { variety, timed }: ChosenPresets, year: number, severalDrafts: boolean): LeagueSlotListsRequest {
  const gameSlots = severalDrafts ? sortByDraft(slots.standardGameSlots) : slots.standardGameSlots;
  const standardTags = severalDrafts ? getTagsByDraft(gameSlots) : getTagsOfOneDraft(gameSlots.length);
  const tagsOfEachSlot = variety ? standardTags : standardTags.map((): string[] => []);
  const draftNumbers = gameSlots.map((slot) => (severalDrafts ? getDraftNumber(slot) : 1));
  const datesOfEachSlot = getDatesOfEachSlot(draftNumbers, tagsOfEachSlot, timed ? getDatesToGive(timed, year) : []);

  const standardGameSlots = gameSlots.map((slot, index): LeagueSlotRequest => {
    const dates = datesOfEachSlot[index];
    return {
      ...slot,
      canBeFilledStartingOnDate: dates?.opens,
      cannotBeFilledStartingOnDate: dates?.closes,
      requirements: {
        requiredTags: [...tagsOfEachSlot[index]],
        bannedTags: [],
        mustBeReleasedAfterOrOnDate: dates?.releasesFrom,
        mustBeReleasedBeforeOrOnDate: dates?.releasesUntil
      }
    };
  });
  return { ...slots, standardGameSlots: severalDrafts ? sortInUsualOrder(standardGameSlots) : standardGameSlots };
}

// What each slot has of some options, in any order. Undefined when no slot has any.
function describeOptions(slots: LeagueSlotListsRequest, getOptions: (slot: LeagueSlotRequest) => (string | undefined)[]): string | undefined {
  const values = slots.standardGameSlots.map(getOptions);
  const descriptions = values.map((slotValues) => slotValues.map((value) => value ?? '').join('|'));
  return values.some((slotValues) => slotValues.some(Boolean)) ? descriptions.toSorted().join(';') : undefined;
}

function describeTagsOfSlots(slots: LeagueSlotListsRequest): string | undefined {
  return describeOptions(slots, ({ requirements }) => [requirements.requiredTags.toSorted().join(), requirements.bannedTags.toSorted().join()]);
}

function describeDatesOfSlots(slots: LeagueSlotListsRequest): string | undefined {
  return describeOptions(slots, ({ requirements, ...slot }) => [
    slot.canBeFilledStartingOnDate,
    slot.cannotBeFilledStartingOnDate,
    requirements.mustBeReleasedAfterOrOnDate,
    requirements.mustBeReleasedBeforeOrOnDate
  ]);
}

// The presets that the slots are already set up for.
export function getMatchingPresets(slots: LeagueSlotListsRequest, year: number, severalDrafts: boolean): ChosenPresets {
  const [tags, dates] = [describeTagsOfSlots(slots), describeDatesOfSlots(slots)];
  const variety = !!tags && tags === describeTagsOfSlots(applySlotPresets(slots, { variety: true }, year, severalDrafts));
  const timed = getOfferedTimedPresets(year, true).find((preset) => !!dates && dates === describeDatesOfSlots(applySlotPresets(slots, { variety, timed: preset }, year, severalDrafts)));
  return { variety, timed };
}

const multiDraftPresets: ChosenPresets[] = [{ variety: false }, { variety: true }, { variety: false, timed: 'SpreadReleases' }, { variety: true, timed: 'SpreadReleases' }];

// After the roster of a league with several drafts has changed size, gives each draft its mix of tags again, unless
// someone has customized the slots or their order. Sending slots to other drafts mixes up only the drafts.
export function keepPresets(slots: LeagueSlotListsRequest, resizedSlots: LeagueSlotListsRequest, year: number): LeagueSlotListsRequest {
  const plainSlots = clearSlotOptions(slots);
  const inUsualOrder = isSame(sortInUsualOrder(slots.standardGameSlots), slots.standardGameSlots);
  const slotsByDraft = sortInUsualOrder(sortByDraft(slots.standardGameSlots));
  const applied = multiDraftPresets.find((presets) => isSame(applySlotPresets(plainSlots, presets, year, true).standardGameSlots, slotsByDraft));
  if (!applied || !inUsualOrder) {
    return resizedSlots;
  }
  // Resized while they are all alike, the first draft gets the new slots, and the last one loses its slots first.
  const standardGameSlots = resizeSlots(sortByDraft(plainSlots.standardGameSlots), resizedSlots.standardGameSlots.length, true);
  return applySlotPresets({ ...resizedSlots, standardGameSlots }, applied, year, true);
}

export function clearSlotOptions(slots: LeagueSlotListsRequest): LeagueSlotListsRequest {
  const clear = (slot: LeagueSlotRequest) => copyAllButDraft(slot, newSlotRequest());
  return { standardGameSlots: slots.standardGameSlots.map(clear), counterPickSlots: slots.counterPickSlots.map(clear) };
}
