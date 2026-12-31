import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

import type { BasicDataViewModel, LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { computeSlots } from '@/utilities/leagueCreationPresets';
import { allSlotsAreValid, hasOwnRules } from '@/utilities/leagueSlots';
import { applySlotPresets, clearSlotOptions, getMatchingPresets, splitAcrossQuarters, type SlotPreset } from '@/utilities/slotPresets';
import { slotRequest } from './slotRequest';

const year = 2027;

function plainSlots(standardGames: number, counterPicks = 0): LeagueSlotListsRequest {
  return {
    standardGameSlots: Array.from({ length: standardGames }, (_slot, index) => slotRequest({ leagueSlotID: `game-${index}` })),
    counterPickSlots: Array.from({ length: counterPicks }, (_slot, index) => slotRequest({ leagueSlotID: `counter-pick-${index}` }))
  };
}

function presetSlots(count: number, presets: SlotPreset[], numberOfDrafts = 1): LeagueSlotRequest[] {
  return applySlotPresets(plainSlots(count), presets, year, numberOfDrafts).standardGameSlots;
}

const fillDates = (slot: LeagueSlotRequest) => [slot.canBeFilledStartingOnDate, slot.cannotBeFilledStartingOnDate];
const releaseDates = ({ requirements }: LeagueSlotRequest) => [requirements.mustBeReleasedAfterOrOnDate, requirements.mustBeReleasedBeforeOrOnDate];
const drafts = (slots: LeagueSlotRequest[]) => slots.map((slot) => slot.opensStartingWithDraftNumber ?? 1);

function tagKind({ requirements }: LeagueSlotRequest): string {
  const [firstTag, ...others] = requirements.requiredTags;
  if (!firstTag) {
    return 'REG';
  }
  return others.length > 0 ? 'FLEX' : { NewGamingFranchise: 'NGF', ExpansionPack: 'EXP' }[firstTag]!;
}

beforeEach(() => {
  setActivePinia(createPinia());
  useInterLeagueStore().basicData = { supportedYears: [{ year, startDate: '2026-12-04T00:00:00' }] } as unknown as BasicDataViewModel;
});

it('splits slots evenly across the quarters, the later ones getting any left over', () => {
  expect(splitAcrossQuarters(12)).toEqual([3, 3, 3, 3]);
  expect(splitAcrossQuarters(13)).toEqual([3, 3, 3, 4]);
  expect(splitAcrossQuarters(14)).toEqual([3, 3, 4, 4]);
  expect(splitAcrossQuarters(3)).toEqual([0, 1, 1, 1]);
});

describe('applySlotPresets', () => {
  it('sets up the tags that a standard league has', () => {
    expect(presetSlots(6, ['Tags']).map(tagKind)).toEqual(['REG', 'REG', 'REG', 'NGF', 'EXP', 'FLEX']);
  });

  it('requires releases in each quarter', () => {
    expect(presetSlots(5, ['ReleaseDates']).map(releaseDates)).toEqual([
      ['2027-01-01', '2027-03-31'],
      ['2027-04-01', '2027-06-30'],
      ['2027-07-01', '2027-09-30'],
      ['2027-10-01', '2027-12-31'],
      ['2027-10-01', '2027-12-31']
    ]);
  });

  it('opens and closes slots by quarter, the first being open before the year and the last staying open', () => {
    expect(presetSlots(4, ['FillDates']).map(fillDates)).toEqual([
      [undefined, '2027-04-01'],
      ['2027-04-01', '2027-07-01'],
      ['2027-07-01', '2027-10-01'],
      ['2027-10-01', undefined]
    ]);
  });

  it("divides the slots like a new league's drafts, the first draft's staying open", () => {
    const slots = presetSlots(14, ['Draft'], 3);
    expect(slots[0].opensStartingWithDraftNumber).toBeUndefined();
    expect(drafts(slots)).toEqual([1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3]);
  });

  it('spreads the new gaming franchises over the quarters, and leaves the expansion pack and the remake without dates', () => {
    const byRelease = presetSlots(12, ['Tags', 'ReleaseDates']);
    expect(byRelease.map(tagKind)).toEqual(['REG', 'NGF', 'REG', 'NGF', 'REG', 'REG', 'NGF', 'REG', 'REG', 'NGF', 'EXP', 'FLEX']);
    const quarterStarts = byRelease.map((slot) => slot.requirements.mustBeReleasedAfterOrOnDate?.slice(5, 7));
    expect(quarterStarts).toEqual(['01', '01', '04', '04', '07', '07', '07', '10', '10', '10', undefined, undefined]);

    const byFillDates = presetSlots(12, ['Tags', 'FillDates']);
    expect(byFillDates.map(tagKind)).toEqual(byRelease.map(tagKind));
    expect(byFillDates.slice(10).flatMap(fillDates).filter(Boolean)).toEqual([]);
    expect(fillDates(byFillDates[9])).toEqual(['2027-10-01', undefined]);
  });

  it('gives every draft its new gaming franchises, the first the expansion pack and the second the remake', () => {
    const slots = presetSlots(14, ['Tags', 'Draft'], 3);
    expect(slots.map(tagKind)).toEqual(['REG', 'REG', 'REG', 'REG', 'NGF', 'EXP', 'REG', 'REG', 'NGF', 'FLEX', 'REG', 'REG', 'REG', 'NGF']);
    expect(drafts(slots)).toEqual([1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3]);
  });

  it('has as many new gaming franchises in each draft as leave twice as many regular slots, whatever the numbers', () => {
    for (let count = 1; count <= 50; count++) {
      for (let numberOfDrafts = 2; numberOfDrafts <= 12; numberOfDrafts++) {
        const slots = presetSlots(count, ['Tags', 'Draft'], numberOfDrafts);
        expect(slots).toHaveLength(count);
        const untagged = presetSlots(count, ['Draft'], numberOfDrafts);
        expect(drafts(slots)).toEqual(drafts(untagged));
        expect(untagged.every((slot) => tagKind(slot) === 'REG')).toBe(true);

        for (let draft = 1; draft <= numberOfDrafts; draft++) {
          const kinds = slots.filter((_slot, index) => drafts(slots)[index] === draft).map(tagKind);
          const countKind = (kind: string) => kinds.filter((x) => x === kind).length;
          expect(countKind('REG')).toBeGreaterThanOrEqual(2 * countKind('NGF'));
          expect(countKind('REG') - 1).toBeLessThan(2 * (countKind('NGF') + 1));
          expect([countKind('EXP'), countKind('FLEX')]).toEqual([draft === 1 && count >= 4 ? 1 : 0, draft === 2 && count >= 4 ? 1 : 0]);
        }
      }
    }
  });

  it('has them without dates when the quarters are spread over the drafts', () => {
    const slots = presetSlots(14, ['Tags', 'ReleaseDates', 'Draft'], 3);
    expect(slots.map(tagKind)).toEqual(['REG', 'REG', 'REG', 'REG', 'NGF', 'EXP', 'REG', 'REG', 'NGF', 'FLEX', 'REG', 'REG', 'REG', 'NGF']);
    const quarterStarts = slots.map((slot) => slot.requirements.mustBeReleasedAfterOrOnDate?.slice(5, 7));
    expect(quarterStarts).toEqual(['01', '01', '01', '04', '04', undefined, '04', '07', '07', undefined, '07', '10', '10', '10']);
  });

  it('has later drafts pick the later releases', () => {
    const slots = presetSlots(8, ['ReleaseDates', 'Draft'], 2);
    expect(drafts(slots)).toEqual([1, 1, 1, 1, 2, 2, 2, 2]);
    expect(slots[4].requirements.mustBeReleasedAfterOrOnDate).toBe('2027-07-01');
  });

  it('clears what the presets that are not chosen would set, and keeps the rest', () => {
    const slots = plainSlots(4, 1);
    slots.standardGameSlots[0] = slotRequest(
      { leagueSlotID: 'game-0', slotName: 'Early Bird', opensStartingWithDraftNumber: 2 },
      { requiredTags: ['Remaster'], bannedTags: ['NewGame'], mustBeReleasedBeforeOrOnDate: '2027-02-01' }
    );
    slots.counterPickSlots[0] = slotRequest({ leagueSlotID: 'counter-pick-0' }, { bannedTags: ['NewGame'] });
    const applied = applySlotPresets(slots, ['FillDates'], year, 2);
    expect(applied.standardGameSlots.map((slot) => slot.leagueSlotID)).toEqual(['game-0', 'game-1', 'game-2', 'game-3']);
    expect(applied.standardGameSlots[0]).toEqual(slotRequest({ leagueSlotID: 'game-0', slotName: 'Early Bird', cannotBeFilledStartingOnDate: '2027-04-01' }));
    expect(applied.counterPickSlots).toEqual(slots.counterPickSlots);
  });

  it('makes slots that can be saved, whichever presets are chosen', () => {
    const choices: SlotPreset[][] = [['Tags'], ['ReleaseDates'], ['FillDates'], ['Draft'], ['Tags', 'ReleaseDates', 'FillDates'], ['Tags', 'ReleaseDates', 'Draft']];
    for (const presets of choices) {
      for (const count of [1, 2, 3, 4, 5, 6, 13]) {
        expect(allSlotsAreValid(applySlotPresets(plainSlots(count), presets, year, 2), year)).toBe(true);
      }
    }
  });
});

describe('getMatchingPresets', () => {
  it('finds the tags of a new standard league, and none in a beginner one', () => {
    expect(getMatchingPresets(computeSlots(12, 2, 'Standard'), year, 1)).toEqual(['Tags']);
    expect(getMatchingPresets(computeSlots(12, 2, 'Beginner'), year, 1)).toEqual([]);
  });

  it('finds every preset that was applied, wherever the slots and tags have moved to', () => {
    const choices: SlotPreset[][] = [['ReleaseDates'], ['Draft', 'Tags', 'ReleaseDates'], ['Draft', 'Tags'], ['Tags', 'ReleaseDates', 'FillDates'], ['Tags', 'FillDates']];
    for (const presets of choices) {
      const applied = applySlotPresets(plainSlots(13), presets, year, 3);
      const moved = applied.standardGameSlots.toReversed().map((slot) => ({ ...slot, requirements: { ...slot.requirements, requiredTags: slot.requirements.requiredTags.toReversed() } }));
      expect(getMatchingPresets({ ...applied, standardGameSlots: moved }, year, 3)).toEqual(presets);
    }
  });

  it('does not find a preset that was changed since', () => {
    const applied = applySlotPresets(plainSlots(12), ['Tags', 'ReleaseDates'], year, 1);
    applied.standardGameSlots[0].requirements.mustBeReleasedBeforeOrOnDate = '2027-02-28';
    expect(getMatchingPresets(applied, year, 1)).toEqual(['Tags']);
  });
});

it('makes every slot plain, counter picks included, without replacing the slots', () => {
  const slots = {
    standardGameSlots: [slotRequest({ leagueSlotID: 'a', slotName: 'Name', usesCustomScores: true, opensStartingWithDraftNumber: 2 }, { requiredTags: ['Remake'] })],
    counterPickSlots: [slotRequest({ leagueSlotID: 'b', canBeFilledStartingOnDate: '2027-04-01' }, { bannedTags: ['NewGame'] })]
  };
  const cleared = clearSlotOptions(slots);
  expect([...cleared.standardGameSlots, ...cleared.counterPickSlots].some(hasOwnRules)).toBe(false);
  expect(cleared).toEqual({ standardGameSlots: [slotRequest({ leagueSlotID: 'a' })], counterPickSlots: [slotRequest({ leagueSlotID: 'b' })] });
});
