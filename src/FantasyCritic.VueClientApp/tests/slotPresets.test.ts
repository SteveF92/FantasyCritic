import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

import type { BasicDataViewModel, LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { computePreset, computeSlots } from '@/utilities/leagueCreationPresets';
import { allSlotsAreValid, resizeSlots } from '@/utilities/leagueSlots';
import { applySlotPresets, clearSlotOptions, divideAsRecommended, getMatchingPresets, isDividedAsRecommended, keepPresets, splitAcrossQuarters, splitGamesAcrossDrafts, type SlotPreset } from '@/utilities/slotPresets';
import { divideAcrossDrafts, setDraftNumber } from '@/utilities/slotDrafts';
import { slotRequest } from './slotRequest';

const year = 2027;

function plainSlots(standardGames: number, counterPicks = 0): LeagueSlotListsRequest {
  return {
    standardGameSlots: Array.from({ length: standardGames }, (_slot, index) => slotRequest({ leagueSlotID: `game-${index}` })),
    counterPickSlots: Array.from({ length: counterPicks }, (_slot, index) => slotRequest({ leagueSlotID: `counter-pick-${index}` }))
  };
}

function dividedSlots(slotsPerDraft: number[], count = slotsPerDraft.reduce((sum, slots) => sum + slots, 0)): LeagueSlotListsRequest {
  return { standardGameSlots: divideAcrossDrafts(plainSlots(count).standardGameSlots, slotsPerDraft), counterPickSlots: [] };
}

function presetSlots(count: number, presets: SlotPreset[]): LeagueSlotRequest[] {
  return applySlotPresets(plainSlots(count), presets, year, false).standardGameSlots;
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

function kindsByDraft(slots: LeagueSlotRequest[]): Record<number, string> {
  const inDraft = (draftNumber: number) => slots.filter((_slot, index) => drafts(slots)[index] === draftNumber).map(tagKind);
  return Object.fromEntries([...new Set(drafts(slots))].map((draftNumber) => [draftNumber, inDraft(draftNumber).join(' ')]));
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

describe('divideAsRecommended', () => {
  const sendAllTo = (slots: LeagueSlotListsRequest, draftNumber: number): LeagueSlotListsRequest => ({
    standardGameSlots: slots.standardGameSlots.map((slot) => setDraftNumber(slot, draftNumber)),
    counterPickSlots: slots.counterPickSlots.map((slot) => setDraftNumber(slot, draftNumber))
  });

  it.each([2, 3, 4, 6, 10])('gives the slots of a new league with %i drafts back to the drafts they had', (numberOfDrafts) => {
    for (const experienceLevel of ['Beginner', 'Standard', 'Advanced'] as const) {
      const { settings, drafts: newDrafts } = computePreset('Multi Draft', experienceLevel, 4, year, numberOfDrafts);
      const counterPickSlots = divideAcrossDrafts(
        settings.slots.counterPickSlots,
        newDrafts.map((draft) => draft.counterPicksToDraft)
      );
      const slots = { ...settings.slots, counterPickSlots };
      for (const presets of [['Tags'], ['ReleaseDates'], ['Tags', 'ReleaseDates']] as SlotPreset[][]) {
        const newSlots = applySlotPresets(slots, presets, year, true);
        expect(divideAsRecommended(sendAllTo(newSlots, 2), numberOfDrafts)).toEqual(newSlots);
        expect(divideAsRecommended(sendAllTo(newSlots, 0), numberOfDrafts)).toEqual(newSlots);
      }
    }
  });

  it('recognizes its own split, whichever of several like slots a draft has', () => {
    const slots = applySlotPresets(dividedSlots([4, 4]), ['Tags'], year, true);
    expect(kindsByDraft(slots.standardGameSlots)).toEqual({ 1: 'REG REG NGF EXP', 2: 'REG REG NGF FLEX' });
    const swapDrafts = (first: number, second: number) => {
      const { standardGameSlots } = slots;
      const [firstDraft, secondDraft] = [first, second].map((index) => drafts(standardGameSlots)[index]);
      return { ...slots, standardGameSlots: standardGameSlots.with(first, setDraftNumber(standardGameSlots[first], secondDraft)).with(second, setDraftNumber(standardGameSlots[second], firstDraft)) };
    };
    const [firstRegular, lastRegular, expansion] = [0, 3, 6];
    expect(isDividedAsRecommended(slots, 2)).toBe(true);
    expect(isDividedAsRecommended(swapDrafts(firstRegular, lastRegular), 2)).toBe(true);
    expect(isDividedAsRecommended(swapDrafts(expansion, lastRegular), 2)).toBe(false);
  });

  it('spreads slots that no preset has, and changes only their drafts', () => {
    const slots = plainSlots(12);
    slots.standardGameSlots = slots.standardGameSlots.map((slot, index) => (index < 8 ? { ...slot, requirements: { requiredTags: ['VirtualReality'], bannedTags: [] } } : slot));
    const divided = divideAsRecommended(slots, 3);
    expect([1, 2, 3].map((draftNumber) => drafts(divided.standardGameSlots).filter((draft) => draft === draftNumber).length)).toEqual([4, 4, 4]);
    expect(new Set(drafts(divided.standardGameSlots.slice(0, 8)))).toEqual(new Set([1, 2, 3]));
    expect(sendAllTo(divided, 1)).toEqual(slots);
  });

  it('keeps slots with opening or closing dates in the first draft', () => {
    const { standardGameSlots } = divideAsRecommended({ standardGameSlots: [slotRequest(), slotRequest(), slotRequest({ canBeFilledStartingOnDate: '2027-04-01' })], counterPickSlots: [] }, 2);
    expect(drafts(standardGameSlots)).toEqual([1, 2, 1]);
  });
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
    const slots = applySlotPresets(dividedSlots([6, 4, 4]), ['Tags'], year, true).standardGameSlots;
    expect(kindsByDraft(slots)).toEqual({ 1: 'REG REG REG REG NGF EXP', 2: 'REG REG NGF FLEX', 3: 'REG REG REG NGF' });
  });

  it('lists the slots of several drafts by kind, in the order of the drafts', () => {
    const slots = applySlotPresets(dividedSlots([6, 4, 4]), ['Tags'], year, true).standardGameSlots;
    expect(slots.map(tagKind).join(' ')).toBe('REG REG REG REG REG REG REG REG REG NGF NGF NGF EXP FLEX');
    expect(drafts(slots)).toEqual([1, 1, 1, 1, 2, 2, 3, 3, 3, 1, 2, 3, 1, 2]);
  });

  it('has as many new gaming franchises in each draft as leave twice as many regular slots, whatever the numbers', () => {
    for (let count = 1; count <= 50; count++) {
      for (let numberOfDrafts = 2; numberOfDrafts <= 12; numberOfDrafts++) {
        const divided = dividedSlots(splitGamesAcrossDrafts(count, numberOfDrafts));
        const slots = applySlotPresets(divided, ['Tags'], year, true).standardGameSlots;
        expect(drafts(slots).toSorted((first, second) => first - second)).toEqual(drafts(divided.standardGameSlots));
        expect(applySlotPresets(divided, [], year, true).standardGameSlots.every((slot) => tagKind(slot) === 'REG')).toBe(true);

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
    const slots = applySlotPresets(dividedSlots([6, 4, 4]), ['Tags', 'ReleaseDates'], year, true).standardGameSlots;
    expect(kindsByDraft(slots)).toEqual({ 1: 'REG REG REG REG NGF EXP', 2: 'REG REG NGF FLEX', 3: 'REG REG REG NGF' });
    const describeSlot = (slot: LeagueSlotRequest, index: number) => `${tagKind(slot)} ${drafts(slots)[index]} ${slot.requirements.mustBeReleasedAfterOrOnDate?.slice(5, 7) ?? 'any'}`;
    // Quarter by quarter, the earlier drafts having the earlier ones.
    expect(slots.map(describeSlot)).toEqual([
      ...['REG 1 01', 'REG 1 01', 'REG 1 01'],
      ...['REG 1 04', 'REG 2 04', 'NGF 1 04'],
      ...['REG 2 07', 'REG 3 07', 'NGF 2 07'],
      ...['REG 3 10', 'REG 3 10', 'NGF 3 10'],
      ...['EXP 1 any', 'FLEX 2 any']
    ]);
  });

  it('gives each draft its mix wherever its slots are, and those left for pickups their own', () => {
    const divided = dividedSlots([4, 4], 11);
    const mixed = { ...divided, standardGameSlots: divided.standardGameSlots.toReversed() };
    const slots = applySlotPresets(mixed, ['Tags'], year, true).standardGameSlots;
    expect(kindsByDraft(slots)).toEqual({ 0: 'REG REG NGF', 1: 'REG REG NGF EXP', 2: 'REG REG NGF FLEX' });
    expect(drafts(slots)).toEqual([1, 1, 2, 2, 0, 0, 1, 2, 0, 1, 2]);
  });

  it('always has the expansion pack and the remake, even when a draft has no slots', () => {
    for (const slotsPerDraft of [[8, 0], [0, 8], [7, 1], [1, 0, 7], [0, 0]]) {
      const kinds = applySlotPresets(dividedSlots(slotsPerDraft, 8), ['Tags'], year, true).standardGameSlots.map(tagKind);
      expect(kinds.filter((kind) => kind === 'EXP' || kind === 'FLEX').toSorted()).toEqual(['EXP', 'FLEX']);
    }
  });

  it('clears what the presets that are not chosen would set, and keeps the rest', () => {
    const slots = plainSlots(4, 1);
    slots.standardGameSlots[0] = slotRequest(
      { leagueSlotID: 'game-0', slotName: 'Early Bird', opensStartingWithDraftNumber: 2 },
      { requiredTags: ['Remaster'], bannedTags: ['NewGame'], mustBeReleasedBeforeOrOnDate: '2027-02-01' }
    );
    slots.counterPickSlots[0] = slotRequest({ leagueSlotID: 'counter-pick-0' }, { bannedTags: ['NewGame'] });
    const applied = applySlotPresets(slots, ['FillDates'], year, false);
    expect(applied.standardGameSlots.map((slot) => slot.leagueSlotID)).toEqual(['game-0', 'game-1', 'game-2', 'game-3']);
    expect(applied.standardGameSlots[0]).toEqual(slotRequest({ leagueSlotID: 'game-0', slotName: 'Early Bird', opensStartingWithDraftNumber: 2, cannotBeFilledStartingOnDate: '2027-04-01' }));
    expect(applied.counterPickSlots).toEqual(slots.counterPickSlots);
  });

  it('makes slots that can be saved, whichever presets are chosen', () => {
    const choices: SlotPreset[][] = [['Tags'], ['ReleaseDates'], ['FillDates'], ['Tags', 'ReleaseDates'], ['Tags', 'ReleaseDates', 'FillDates']];
    for (const presets of choices) {
      for (const count of [1, 2, 3, 4, 5, 6, 13]) {
        expect(allSlotsAreValid(applySlotPresets(plainSlots(count), presets, year, false), year)).toBe(true);
      }
    }
  });
});

describe('keepPresets', () => {
  const preset = (slotsPerDraft: number[], presets: SlotPreset[]) => applySlotPresets(dividedSlots(slotsPerDraft), presets, year, true);
  const resize = (slots: LeagueSlotListsRequest, count: number) => ({ ...slots, standardGameSlots: resizeSlots(slots.standardGameSlots, count, true) });
  const withoutIDs = (slots: LeagueSlotListsRequest) => slots.standardGameSlots.map((slot) => ({ ...slot, leagueSlotID: undefined }));

  it('applies the same presets to the new size, new slots going with the first draft', () => {
    for (const presets of [[], ['Tags'], ['ReleaseDates'], ['Tags', 'ReleaseDates']] as SlotPreset[][]) {
      const slots = preset([6, 4, 4], presets);
      expect(withoutIDs(keepPresets(slots, resize(slots, 16), year))).toEqual(withoutIDs(preset([8, 4, 4], presets)));
    }
  });

  it('takes slots from the last draft first', () => {
    const slots = preset([6, 4, 4], ['Tags']);
    expect(withoutIDs(keepPresets(slots, resize(slots, 12), year))).toEqual(withoutIDs(preset([6, 4, 2], ['Tags'])));
  });

  it('still applies after a slot was sent to another draft that keeps its mix, but not after the slots were reordered', () => {
    const slots = preset([6, 4, 4], ['Tags']);
    const sent = { ...slots, standardGameSlots: slots.standardGameSlots.with(1, { ...slots.standardGameSlots[1], opensStartingWithDraftNumber: 2 }) };
    expect(withoutIDs(keepPresets(sent, resize(sent, 16), year))).toEqual(withoutIDs(preset([7, 5, 4], ['Tags'])));

    const reordered = { ...slots, standardGameSlots: slots.standardGameSlots.toReversed() };
    const resized = resize(reordered, 16);
    expect(keepPresets(reordered, resized, year)).toBe(resized);
  });

  it('leaves slots alone once anything about them has been customized', () => {
    const slots = preset([6, 4, 4], ['Tags']);
    for (const change of [{ slotName: 'Early Bird' }, { usesCustomScores: true }] as Partial<LeagueSlotRequest>[]) {
      const customized = { ...slots, standardGameSlots: slots.standardGameSlots.with(0, { ...slots.standardGameSlots[0], ...change }) };
      const resized = resize(customized, 16);
      expect(keepPresets(customized, resized, year)).toBe(resized);
    }
  });
});

describe('getMatchingPresets', () => {
  it('finds the tags of a new standard league, and none in a beginner one', () => {
    expect(getMatchingPresets(computeSlots(12, 2, 'Standard'), year, false)).toEqual(['Tags']);
    expect(getMatchingPresets(computeSlots(12, 2, 'Beginner'), year, false)).toEqual([]);
  });

  it('finds every preset that was applied, wherever the slots and tags have moved to', () => {
    const choices: SlotPreset[][] = [['ReleaseDates'], ['Tags'], ['Tags', 'ReleaseDates'], ['Tags', 'ReleaseDates', 'FillDates'], ['Tags', 'FillDates']];
    for (const presets of choices) {
      const applied = applySlotPresets(plainSlots(13), presets, year, false);
      const moved = applied.standardGameSlots.toReversed().map((slot) => ({ ...slot, requirements: { ...slot.requirements, requiredTags: slot.requirements.requiredTags.toReversed() } }));
      expect(getMatchingPresets({ ...applied, standardGameSlots: moved }, year, false)).toEqual(presets);
    }
  });

  it('does not find a preset that was changed since', () => {
    const applied = applySlotPresets(plainSlots(12), ['Tags', 'ReleaseDates'], year, false);
    applied.standardGameSlots[0].requirements.mustBeReleasedBeforeOrOnDate = '2027-02-28';
    expect(getMatchingPresets(applied, year, false)).toEqual(['Tags']);
  });
});

it("makes every slot plain, counter picks included, without replacing the slots or changing their drafts", () => {
  const slots = {
    standardGameSlots: [slotRequest({ leagueSlotID: 'a', slotName: 'Name', usesCustomScores: true, opensStartingWithDraftNumber: 2 }, { requiredTags: ['Remake'] })],
    counterPickSlots: [slotRequest({ leagueSlotID: 'b', canBeFilledStartingOnDate: '2027-04-01' }, { bannedTags: ['NewGame'] })]
  };
  const cleared = clearSlotOptions(slots);
  expect(cleared).toEqual({ standardGameSlots: [slotRequest({ leagueSlotID: 'a', opensStartingWithDraftNumber: 2 })], counterPickSlots: [slotRequest({ leagueSlotID: 'b' })] });
});
