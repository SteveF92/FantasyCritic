import type { LeagueSlotListsRequest, LeagueSlotRequest, LeagueSlotRequirementsViewModel } from '@/api/clients';
import type { SlotOptionGroupName } from '@/types/vueTypes';
import { isSame } from '@/utilities/editLeagueForm';
import type { ExperienceLevel } from '@/utilities/leagueCreationPresets';
import { copyAllButDraft, copySlotOptions, newSlotRequest, resizeSlots } from '@/utilities/leagueSlots';
import { canWaitForDraft, divideAcrossDrafts, getDraftNumber, pickupDraftNumber, setDraftNumber } from '@/utilities/slotDrafts';
import { compareSpecialness } from '@/utilities/slotOrder';

// Each is named after the kind of slot option it sets.
export type SlotPreset = Extract<SlotOptionGroupName, 'Tags' | 'ReleaseDates' | 'FillDates'>;

const presetGroups: SlotPreset[] = ['Tags', 'ReleaseDates', 'FillDates'];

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

// The number of slots for each quarter. When they don't divide evenly, the later quarters get one more.
export function splitAcrossQuarters(total: number): number[] {
  return [0, 1, 2, 3].map((quarter) => Math.floor((total + quarter) / 4));
}

function getQuarters(year: number): { firstDay: string; lastDay: string }[] {
  return [
    { firstDay: `${year}-01-01`, lastDay: `${year}-03-31` },
    { firstDay: `${year}-04-01`, lastDay: `${year}-06-30` },
    { firstDay: `${year}-07-01`, lastDay: `${year}-09-30` },
    { firstDay: `${year}-10-01`, lastDay: `${year}-12-31` }
  ];
}

// For each slot, the index of the part it's in: [2, 1] gives [0, 0, 1].
function getPartOfEachSlot(sizes: number[]): number[] {
  return sizes.flatMap((size, part) => Array.from({ length: size }, () => part));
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
// changed. Slots of the kinds that a preset gives a draft go there first. Any others go wherever there is the most room.
// Without any required tags, the slots go to the drafts in order.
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
  for (const slot of undated) {
    const index = openPlaces.findIndex((place) => place.tags === describeTags(slot.requirements.requiredTags));
    if (index >= 0) {
      draftNumbers.set(slot, takePlace(index));
    }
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

// What a standard league requires, with its new gaming franchises spread over the parts.
function getTagsByPart(count: number, getPartSizes: (total: number) => number[]): string[][] {
  const { franchises, otherTags } = getStandardTags(count);
  const franchisesPerPart = getPartSizes(franchises);
  return [...getPartSizes(count - otherTags.length).flatMap((size, part) => addFranchises(size, franchisesPerPart[part])), ...otherTags];
}

function getStandardTags(count: number): { franchises: number; otherTags: string[][] } {
  const specialTags = computeSpecialSlots(count, 'Standard').map((requirements) => requirements.requiredTags);
  const otherTags = specialTags.filter((tags) => !tags.includes('NewGamingFranchise'));
  return { franchises: specialTags.length - otherTags.length, otherTags };
}

// Any slots left for pickups go last.
function sortByDraft(slots: LeagueSlotRequest[]): LeagueSlotRequest[] {
  const position = (slot: LeagueSlotRequest) => (getDraftNumber(slot) === pickupDraftNumber ? Number.MAX_SAFE_INTEGER : getDraftNumber(slot));
  return slots.toSorted((first, second) => position(first) - position(second));
}

// The order a league with one draft has: special slots last, and with release dates, quarter by quarter.
function sortInUsualOrder(slots: LeagueSlotRequest[]): LeagueSlotRequest[] {
  const firstReleaseDate = (slot: LeagueSlotRequest) => slot.requirements.mustBeReleasedAfterOrOnDate ?? '9999';
  return slots.toSorted((first, second) => firstReleaseDate(first).localeCompare(firstReleaseDate(second)) || compareSpecialness(first, second));
}

// Sets up the game slots for all of the chosen presets together. The options of a preset that isn't chosen are cleared,
// and those that no preset sets stay as they are. With several drafts, each has its own mix of tags, and the slots end up in
// the usual order rather than draft by draft.
export function applySlotPresets(slots: LeagueSlotListsRequest, presets: SlotPreset[], year: number, severalDrafts: boolean): LeagueSlotListsRequest {
  const gameSlots = severalDrafts ? sortByDraft(slots.standardGameSlots) : slots.standardGameSlots;
  const count = gameSlots.length;
  const usesQuarters = presets.includes('ReleaseDates') || presets.includes('FillDates');
  const standardTags = severalDrafts ? getTagsByDraft(gameSlots) : getTagsByPart(count, usesQuarters ? splitAcrossQuarters : (total) => [total]);
  const tagsOfEachSlot = presets.includes('Tags') ? standardTags : standardTags.map((): string[] => []);
  // The expansion pack and the remake never get dates.
  const isDated = (tags: string[]) => tags.length === 0 || tags === franchiseTags;
  const quartersToGive = getPartOfEachSlot(splitAcrossQuarters(tagsOfEachSlot.filter(isDated).length));
  const quarterOfEachSlot = tagsOfEachSlot.map((tags) => (isDated(tags) ? quartersToGive.shift() : undefined));
  const quarters = getQuarters(year);

  const standardGameSlots = gameSlots.map((slot, index) => {
    const options: LeagueSlotRequest = {
      ...newSlotRequest(),
      requirements: { requiredTags: tagsOfEachSlot[index], bannedTags: [] }
    };
    const quarter = quarterOfEachSlot[index];
    if (quarter !== undefined && presets.includes('ReleaseDates')) {
      options.requirements.mustBeReleasedAfterOrOnDate = quarters[quarter].firstDay;
      options.requirements.mustBeReleasedBeforeOrOnDate = quarters[quarter].lastDay;
    }
    if (quarter !== undefined && presets.includes('FillDates')) {
      // A slot closes on the first day of the next quarter. The first is open before the year starts, for the draft.
      options.canBeFilledStartingOnDate = quarter > 0 ? quarters[quarter].firstDay : undefined;
      options.cannotBeFilledStartingOnDate = quarters[quarter + 1]?.firstDay;
    }
    return presetGroups.reduce((applied, group) => copySlotOptions(applied, options, group), slot);
  });
  return { ...slots, standardGameSlots: severalDrafts ? sortInUsualOrder(standardGameSlots) : standardGameSlots };
}

// What each slot has of one kind of option, in any order. Undefined when no slot has any.
function describeOptions(slots: LeagueSlotRequest[], group: SlotPreset): string | undefined {
  const values = slots.map(({ requirements, ...slot }) => {
    switch (group) {
      case 'Tags':
        return [requirements.requiredTags.toSorted().join(), requirements.bannedTags.toSorted().join()];
      case 'ReleaseDates':
        return [requirements.mustBeReleasedAfterOrOnDate, requirements.mustBeReleasedBeforeOrOnDate];
      case 'FillDates':
        return [slot.canBeFilledStartingOnDate, slot.cannotBeFilledStartingOnDate];
    }
  });
  const descriptions = values.map((slotValues) => slotValues.map((value) => value ?? '').join('|'));
  return values.some((slotValues) => slotValues.some(Boolean)) ? descriptions.toSorted().join(';') : undefined;
}

// The presets that the slots are already set up for.
export function getMatchingPresets(slots: LeagueSlotListsRequest, year: number, severalDrafts: boolean): SlotPreset[] {
  const matches = (preset: SlotPreset, presets: SlotPreset[]) => {
    const current = describeOptions(slots.standardGameSlots, preset);
    return !!current && current === describeOptions(applySlotPresets(slots, presets, year, severalDrafts).standardGameSlots, preset);
  };
  // The tags decide which slots have dates.
  const tags: SlotPreset[] = matches('Tags', ['Tags']) ? ['Tags'] : [];
  return [...tags, ...presetGroups.filter((preset) => preset !== 'Tags' && matches(preset, [...tags, preset]))];
}

const multiDraftPresets: SlotPreset[][] = [[], ['Tags'], ['ReleaseDates'], ['Tags', 'ReleaseDates']];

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
