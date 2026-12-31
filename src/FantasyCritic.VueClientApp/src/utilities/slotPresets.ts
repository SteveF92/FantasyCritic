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

// Half of the total in the first draft, rounded down, and the rest spread evenly over the others, ties going to earlier
// drafts. The first draft is one of those, so no draft gets more than an earlier one: one counter pick over four drafts
// goes to the first, not the second.
export function splitAcrossDrafts(total: number, numberOfDrafts: number): number[] {
  const laterDrafts = numberOfDrafts - 1;
  if (laterDrafts <= 0) {
    return [total];
  }

  let firstDraft = Math.floor(total / 2);
  while (firstDraft < Math.ceil((total - firstDraft) / laterDrafts)) {
    firstDraft++;
  }
  const remaining = total - firstDraft;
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

// Spreads the special slots over the parts, the later ones getting any left over, and puts them last in each part.
function dealTags(specialTags: string[][], partSizes: number[]): string[][] {
  const partToDealTo = partSizes
    .flatMap((size, part) => Array.from({ length: size }, (_slot, round) => ({ part, round })))
    .toSorted((first, second) => first.round - second.round || second.part - first.part)
    .map(({ part }) => part);
  return partSizes.flatMap((size, part) => {
    const dealt = specialTags.filter((_tags, index) => partToDealTo[index] === part);
    return [...Array.from({ length: size - dealt.length }, (): string[] => []), ...dealt];
  });
}

// Sets up the game slots for all of the chosen presets together. The options of a preset that isn't chosen are cleared,
// and those that no preset sets stay as they are. Draft and FillDates are for different leagues, as no slot can have both.
export function applySlotPresets(slots: LeagueSlotListsRequest, presets: SlotPreset[], year: number, numberOfDrafts: number): LeagueSlotListsRequest {
  const count = slots.standardGameSlots.length;
  const usesDrafts = presets.includes('Draft');
  const usesQuarters = presets.includes('ReleaseDates') || presets.includes('FillDates');

  // New gaming franchises are spread out. The expansion pack and the remake never get dates, and are always picked in the
  // first draft, so they go at the end of its slots.
  const specialTags = presets.includes('Tags') ? computeSpecialSlots(count, 'Standard').map((requirements) => requirements.requiredTags) : [];
  const franchiseTags = specialTags.filter((tags) => tags.includes('NewGamingFranchise'));
  const undatedTags = specialTags.filter((tags) => !franchiseTags.includes(tags));

  const draftSizes = usesDrafts ? splitAcrossDrafts(count, numberOfDrafts) : [count];
  const quarterSizes = splitAcrossQuarters(count - undatedTags.length);
  const undatedIndex = draftSizes[0] - undatedTags.length;
  const tagsOfEachSlot = dealTags(franchiseTags, usesQuarters ? quarterSizes : draftSizes.with(0, undatedIndex)).toSpliced(undatedIndex, 0, ...undatedTags);
  const quarterOfEachSlot: (number | undefined)[] = getPartOfEachSlot(quarterSizes);
  quarterOfEachSlot.splice(undatedIndex, 0, ...undatedTags.map(() => undefined));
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
  // The tags decide which slots have dates.
  const tags: SlotPreset[] = matches('Tags', ['Tags']) ? ['Tags'] : [];
  return [...tags, ...presetGroups.filter((preset) => preset !== 'Tags' && matches(preset, [...tags, preset]))];
}

export function clearSlotOptions(slots: LeagueSlotListsRequest): LeagueSlotListsRequest {
  const clear = (slot: LeagueSlotRequest) => copySlotOptions(slot, newSlotRequest(), 'All');
  return { standardGameSlots: slots.standardGameSlots.map(clear), counterPickSlots: slots.counterPickSlots.map(clear) };
}
