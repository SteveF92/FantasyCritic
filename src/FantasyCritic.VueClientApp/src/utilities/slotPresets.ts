import type { LeagueSlotListsRequest, LeagueSlotRequest, LeagueSlotRequirementsViewModel } from '@/api/clients';
import type { SlotOptionGroupName } from '@/types/vueTypes';
import type { ExperienceLevel } from '@/utilities/leagueCreationPresets';
import { copySlotOptions, newSlotRequest } from '@/utilities/leagueSlots';

// Each is named after the kind of slot option it sets.
export type SlotPreset = Extract<SlotOptionGroupName, 'Tags' | 'ReleaseDates' | 'Draft' | 'FillDates'>;

const presetGroups: SlotPreset[] = ['Tags', 'ReleaseDates', 'Draft', 'FillDates'];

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

// The expansion pack is in the first draft and the remake in the second. A third of a draft's other slots, rounded down,
// are new gaming franchises, which leaves at least two regular slots for each.
function getTagsByDraft(count: number, draftSizes: number[]): string[][] {
  const { otherTags } = getStandardTags(count);
  return draftSizes.flatMap((size, draft) => {
    const draftTags = otherTags.slice(draft, draft + 1);
    const remaining = size - draftTags.length;
    return [...addFranchises(remaining, Math.floor(remaining / 3)), ...draftTags];
  });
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

// Sets up the game slots for all of the chosen presets together. The options of a preset that isn't chosen are cleared,
// and those that no preset sets stay as they are. Draft and FillDates are for different leagues, as no slot can have both.
export function applySlotPresets(slots: LeagueSlotListsRequest, presets: SlotPreset[], year: number, numberOfDrafts: number): LeagueSlotListsRequest {
  const count = slots.standardGameSlots.length;
  const usesDrafts = presets.includes('Draft');
  const usesQuarters = presets.includes('ReleaseDates') || presets.includes('FillDates');

  const draftSizes = usesDrafts ? splitGamesAcrossDrafts(count, numberOfDrafts) : [count];
  const standardTags = usesDrafts ? getTagsByDraft(count, draftSizes) : getTagsByPart(count, usesQuarters ? splitAcrossQuarters : (total) => [total]);
  const tagsOfEachSlot = presets.includes('Tags') ? standardTags : standardTags.map((): string[] => []);
  // The expansion pack and the remake never get dates.
  const isDated = (tags: string[]) => tags.length === 0 || tags === franchiseTags;
  const quartersToGive = getPartOfEachSlot(splitAcrossQuarters(tagsOfEachSlot.filter(isDated).length));
  const quarterOfEachSlot = tagsOfEachSlot.map((tags) => (isDated(tags) ? quartersToGive.shift() : undefined));
  const draftOfEachSlot = getPartOfEachSlot(draftSizes);
  const quarters = getQuarters(year);

  const standardGameSlots = slots.standardGameSlots.map((slot, index) => {
    const draft = draftOfEachSlot[index];
    const options: LeagueSlotRequest = {
      ...newSlotRequest(),
      // Nothing waits for the first draft.
      opensStartingWithDraftNumber: draft > 0 ? draft + 1 : undefined,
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
  return { ...slots, standardGameSlots };
}

// What each slot has of one kind of option, in any order. Undefined when no slot has any.
function describeOptions(slots: LeagueSlotRequest[], group: SlotPreset): string | undefined {
  const values = slots.map(({ requirements, ...slot }) => {
    switch (group) {
      case 'Tags':
        return [requirements.requiredTags.toSorted().join(), requirements.bannedTags.toSorted().join()];
      case 'ReleaseDates':
        return [requirements.mustBeReleasedAfterOrOnDate, requirements.mustBeReleasedBeforeOrOnDate];
      case 'Draft':
        return [slot.opensStartingWithDraftNumber];
      case 'FillDates':
        return [slot.canBeFilledStartingOnDate, slot.cannotBeFilledStartingOnDate];
    }
  });
  const descriptions = values.map((slotValues) => slotValues.map((value) => value ?? '').join('|'));
  return values.some((slotValues) => slotValues.some(Boolean)) ? descriptions.toSorted().join(';') : undefined;
}

// The presets that the slots are already set up for.
export function getMatchingPresets(slots: LeagueSlotListsRequest, year: number, numberOfDrafts: number): SlotPreset[] {
  const matches = (preset: SlotPreset, presets: SlotPreset[]) => {
    const current = describeOptions(slots.standardGameSlots, preset);
    return !!current && current === describeOptions(applySlotPresets(slots, presets, year, numberOfDrafts).standardGameSlots, preset);
  };
  // The drafts decide which tags there are, and the tags which slots have dates.
  const drafts: SlotPreset[] = matches('Draft', ['Draft']) ? ['Draft'] : [];
  const tags: SlotPreset[] = matches('Tags', ['Tags', ...drafts]) ? ['Tags'] : [];
  const dates = (['ReleaseDates', 'FillDates'] as const).filter((preset) => matches(preset, [...tags, ...drafts, preset]));
  return [...drafts, ...tags, ...dates];
}

export function clearSlotOptions(slots: LeagueSlotListsRequest): LeagueSlotListsRequest {
  const clear = (slot: LeagueSlotRequest) => copySlotOptions(slot, newSlotRequest(), 'All');
  return { standardGameSlots: slots.standardGameSlots.map(clear), counterPickSlots: slots.counterPickSlots.map(clear) };
}
