import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

import type { BasicDataViewModel, LeagueSlotListsRequest, LeagueSlotRequest } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { computePreset, computeSlots } from '@/utilities/leagueCreationPresets';
import { allSlotsAreValid, resizeSlots } from '@/utilities/leagueSlots';
import { applySlotPresets, clearSlotOptions, divideAsRecommended, getMatchingPresets, getOfferedTimedPresets, isDividedAsRecommended, keepPresets, splitGamesAcrossDrafts, type ChosenPresets } from '@/utilities/slotPresets';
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

function presetSlots(count: number, presets: ChosenPresets): LeagueSlotRequest[] {
  return applySlotPresets(plainSlots(count), presets, year, false).standardGameSlots;
}

const fillDates = (slot: LeagueSlotRequest) => [slot.canBeFilledStartingOnDate, slot.cannotBeFilledStartingOnDate];
const releaseDates = ({ requirements }: LeagueSlotRequest) => [requirements.mustBeReleasedAfterOrOnDate, requirements.mustBeReleasedBeforeOrOnDate];
const drafts = (slots: LeagueSlotRequest[]) => slots.map((slot) => slot.opensStartingWithDraftNumber ?? 1);

// What dates each slot has, such as 'opens 04-01' or 'closes 07-01 releases 10-01 to 12-31'.
function describeDates(slot: LeagueSlotRequest): string {
  const [opens, closes, from, until] = [...fillDates(slot), ...releaseDates(slot)].map((date) => date?.slice(5));
  return [opens && `opens ${opens}`, closes && `closes ${closes}`, from && `releases ${from} to ${until}`].filter(Boolean).join(' ');
}

function setToday(date: string): void {
  vi.setSystemTime(new Date(`${date}T17:00:00Z`));
}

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
  vi.useFakeTimers({ toFake: ['Date'] });
  setToday('2027-01-15');
  setActivePinia(createPinia());
  useInterLeagueStore().basicData = { supportedYears: [{ year, startDate: '2026-12-04T00:00:00' }] } as unknown as BasicDataViewModel;
});

afterEach(() => {
  vi.useRealTimers();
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
      for (const presets of [{ variety: true }, { variety: false, timed: 'SpreadReleases' }, { variety: true, timed: 'SpreadReleases' }] as ChosenPresets[]) {
        const newSlots = applySlotPresets(slots, presets, year, true);
        expect(divideAsRecommended(sendAllTo(newSlots, 2), numberOfDrafts)).toEqual(newSlots);
        expect(divideAsRecommended(sendAllTo(newSlots, 0), numberOfDrafts)).toEqual(newSlots);
      }
    }
  });

  it('recognizes its own split, whichever of several like slots a draft has', () => {
    const slots = applySlotPresets(dividedSlots([4, 4]), { variety: true }, year, true);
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
    expect(presetSlots(6, { variety: true }).map(tagKind)).toEqual(['REG', 'REG', 'REG', 'NGF', 'EXP', 'FLEX']);
  });

  it('has one slot for each quarter to come that needs a release in it, and never the first', () => {
    const datesOn = (date: string) => {
      setToday(date);
      return presetSlots(6, { variety: false, timed: 'SpreadReleases' }).map(describeDates);
    };
    const [second, third, fourth] = ['releases 04-01 to 06-30', 'releases 07-01 to 09-30', 'releases 10-01 to 12-31'];
    expect(datesOn('2026-12-20')).toEqual(['', '', '', second, third, fourth]);
    expect(datesOn('2027-03-31')).toEqual(['', '', '', second, third, fourth]);
    expect(datesOn('2027-04-01')).toEqual(['', '', '', '', third, fourth]);
    expect(datesOn('2027-07-01')).toEqual(['', '', '', '', '', fourth]);
  });

  it('has slots that open with each quarter to come, and never close', () => {
    expect(presetSlots(5, { variety: false, timed: 'SpreadPicks' }).map(describeDates)).toEqual(['', '', 'opens 04-01', 'opens 07-01', 'opens 10-01']);
  });

  it('has slots for the end of the year to fill this quarter, or the next one in the last month of it', () => {
    const datesOn = (date: string) => {
      setToday(date);
      return presetSlots(4, { variety: false, timed: 'CalledShots' }).map(describeDates);
    };
    const [byApril, byJuly] = ['closes 04-01 releases 10-01 to 12-31', 'closes 07-01 releases 10-01 to 12-31'];
    expect(datesOn('2026-12-20')).toEqual(['', '', byApril, byApril]);
    expect(datesOn('2027-02-28')).toEqual(['', '', byApril, byApril]);
    expect(datesOn('2027-03-01')).toEqual(['', '', byJuly, byJuly]);
    expect(datesOn('2027-05-31')).toEqual(['', '', byJuly, byJuly]);
    expect(datesOn('2027-06-01')).toEqual(['', '', '', '']);
  });

  it('gives dates only to regular slots', () => {
    const describeSlot = (slot: LeagueSlotRequest) => `${tagKind(slot)} ${describeDates(slot)}`.trim();
    expect(presetSlots(9, { variety: true, timed: 'SpreadPicks' }).map(describeSlot)).toEqual(['REG', 'REG', 'REG opens 04-01', 'REG opens 07-01', 'REG opens 10-01', 'NGF', 'NGF', 'EXP', 'FLEX']);
    expect(presetSlots(2, { variety: false, timed: 'SpreadPicks' }).map(describeSlot)).toEqual(['REG opens 07-01', 'REG opens 10-01']);
  });

  it('gives every draft its new gaming franchises, the first the expansion pack and the second the remake', () => {
    const slots = applySlotPresets(dividedSlots([6, 4, 4]), { variety: true }, year, true).standardGameSlots;
    expect(kindsByDraft(slots)).toEqual({ 1: 'REG REG REG REG NGF EXP', 2: 'REG REG NGF FLEX', 3: 'REG REG REG NGF' });
  });

  it('lists the slots of several drafts by kind, in the order of the drafts', () => {
    const slots = applySlotPresets(dividedSlots([6, 4, 4]), { variety: true }, year, true).standardGameSlots;
    expect(slots.map(tagKind).join(' ')).toBe('REG REG REG REG REG REG REG REG REG NGF NGF NGF EXP FLEX');
    expect(drafts(slots)).toEqual([1, 1, 1, 1, 2, 2, 3, 3, 3, 1, 2, 3, 1, 2]);
  });

  it('has as many new gaming franchises in each draft as leave twice as many regular slots, whatever the numbers', () => {
    for (let count = 1; count <= 50; count++) {
      for (let numberOfDrafts = 2; numberOfDrafts <= 12; numberOfDrafts++) {
        const divided = dividedSlots(splitGamesAcrossDrafts(count, numberOfDrafts));
        const slots = applySlotPresets(divided, { variety: true }, year, true).standardGameSlots;
        expect(drafts(slots).toSorted((first, second) => first - second)).toEqual(drafts(divided.standardGameSlots));
        expect(applySlotPresets(divided, { variety: false }, year, true).standardGameSlots.every((slot) => tagKind(slot) === 'REG')).toBe(true);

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

  it('has the releases at the end of the year in the last draft, and the others in the first', () => {
    const slots = applySlotPresets(dividedSlots([6, 4, 4]), { variety: true, timed: 'SpreadReleases' }, year, true).standardGameSlots;
    expect(kindsByDraft(slots)).toEqual({ 1: 'REG REG REG REG NGF EXP', 2: 'REG REG NGF FLEX', 3: 'REG REG REG NGF' });
    expect(slots.map((slot, index) => `${tagKind(slot)} ${drafts(slots)[index]} ${describeDates(slot)}`.trim())).toEqual([
      ...['REG 1', 'REG 1', 'REG 2', 'REG 2', 'REG 3', 'REG 3'],
      ...['REG 1 releases 04-01 to 06-30', 'REG 1 releases 07-01 to 09-30', 'REG 3 releases 10-01 to 12-31'],
      ...['NGF 1', 'NGF 2', 'NGF 3', 'EXP 1', 'FLEX 2']
    ]);
  });

  it('gives each draft its mix wherever its slots are, and those left for pickups their own', () => {
    const divided = dividedSlots([4, 4], 11);
    const mixed = { ...divided, standardGameSlots: divided.standardGameSlots.toReversed() };
    const slots = applySlotPresets(mixed, { variety: true }, year, true).standardGameSlots;
    expect(kindsByDraft(slots)).toEqual({ 0: 'REG REG NGF', 1: 'REG REG NGF EXP', 2: 'REG REG NGF FLEX' });
    expect(drafts(slots)).toEqual([1, 1, 2, 2, 0, 0, 1, 2, 0, 1, 2]);
  });

  it('always has the expansion pack and the remake, even when a draft has no slots', () => {
    for (const slotsPerDraft of [[8, 0], [0, 8], [7, 1], [1, 0, 7], [0, 0]]) {
      const kinds = applySlotPresets(dividedSlots(slotsPerDraft, 8), { variety: true }, year, true).standardGameSlots.map(tagKind);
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
    const applied = applySlotPresets(slots, { variety: false, timed: 'SpreadPicks' }, year, false);
    expect(applied.standardGameSlots.map((slot) => slot.leagueSlotID)).toEqual(['game-0', 'game-1', 'game-2', 'game-3']);
    expect(applied.standardGameSlots[0]).toEqual(slotRequest({ leagueSlotID: 'game-0', slotName: 'Early Bird', opensStartingWithDraftNumber: 2 }));
    expect(applied.standardGameSlots.map(describeDates)).toEqual(['', 'opens 04-01', 'opens 07-01', 'opens 10-01']);
    expect(applied.counterPickSlots).toEqual(slots.counterPickSlots);
  });

  it('makes slots that can be saved, whichever presets are chosen', () => {
    for (const date of ['2026-12-10', '2027-02-28', '2027-03-31', '2027-05-31', '2027-08-15', '2027-11-01']) {
      setToday(date);
      for (const timed of getOfferedTimedPresets(year, true)) {
        for (const variety of [false, true]) {
          for (const count of [1, 2, 3, 4, 5, 6, 13]) {
            expect(allSlotsAreValid(applySlotPresets(plainSlots(count), { variety, timed }, year, false), year)).toBe(true);
          }
        }
      }
    }
  });
});

it('offers the timed presets only while they still have slots to give', () => {
  const offeredOn = (date: string, offersFillDates = true) => {
    setToday(date);
    return getOfferedTimedPresets(year, offersFillDates);
  };
  expect(offeredOn('2026-12-20')).toEqual(['SpreadReleases', 'SpreadPicks', 'CalledShots']);
  expect(offeredOn('2026-12-20', false)).toEqual(['SpreadReleases']);
  expect(offeredOn('2027-06-01')).toEqual(['SpreadReleases', 'SpreadPicks']);
  expect(offeredOn('2027-10-01')).toEqual([]);
});

describe('keepPresets', () => {
  const preset = (slotsPerDraft: number[], presets: ChosenPresets) => applySlotPresets(dividedSlots(slotsPerDraft), presets, year, true);
  const resize = (slots: LeagueSlotListsRequest, count: number) => ({ ...slots, standardGameSlots: resizeSlots(slots.standardGameSlots, count, true) });
  const withoutIDs = (slots: LeagueSlotListsRequest) => slots.standardGameSlots.map((slot) => ({ ...slot, leagueSlotID: undefined }));

  it('applies the same presets to the new size, new slots going with the first draft', () => {
    for (const presets of [{ variety: false }, { variety: true }, { variety: false, timed: 'SpreadReleases' }, { variety: true, timed: 'SpreadReleases' }] as ChosenPresets[]) {
      const slots = preset([6, 4, 4], presets);
      expect(withoutIDs(keepPresets(slots, resize(slots, 16), year))).toEqual(withoutIDs(preset([8, 4, 4], presets)));
    }
  });

  it('takes slots from the last draft first', () => {
    const slots = preset([6, 4, 4], { variety: true });
    expect(withoutIDs(keepPresets(slots, resize(slots, 12), year))).toEqual(withoutIDs(preset([6, 4, 2], { variety: true })));
  });

  it('still applies after a slot was sent to another draft that keeps its mix, but not after the slots were reordered', () => {
    const slots = preset([6, 4, 4], { variety: true });
    const sent = { ...slots, standardGameSlots: slots.standardGameSlots.with(1, { ...slots.standardGameSlots[1], opensStartingWithDraftNumber: 2 }) };
    expect(withoutIDs(keepPresets(sent, resize(sent, 16), year))).toEqual(withoutIDs(preset([7, 5, 4], { variety: true })));

    const reordered = { ...slots, standardGameSlots: slots.standardGameSlots.toReversed() };
    const resized = resize(reordered, 16);
    expect(keepPresets(reordered, resized, year)).toBe(resized);
  });

  it('leaves slots alone once anything about them has been customized', () => {
    const slots = preset([6, 4, 4], { variety: true });
    for (const change of [{ slotName: 'Early Bird' }, { usesCustomScores: true }] as Partial<LeagueSlotRequest>[]) {
      const customized = { ...slots, standardGameSlots: slots.standardGameSlots.with(0, { ...slots.standardGameSlots[0], ...change }) };
      const resized = resize(customized, 16);
      expect(keepPresets(customized, resized, year)).toBe(resized);
    }
  });
});

describe('getMatchingPresets', () => {
  it('finds the tags of a new standard league, and none in a beginner one', () => {
    expect(getMatchingPresets(computeSlots(12, 2, 'Standard'), year, false)).toEqual({ variety: true });
    expect(getMatchingPresets(computeSlots(12, 2, 'Beginner'), year, false)).toEqual({ variety: false });
  });

  it('finds every preset that was applied, wherever the slots and tags have moved to', () => {
    for (const timed of getOfferedTimedPresets(year, true)) {
      for (const variety of [false, true]) {
        const applied = applySlotPresets(plainSlots(13), { variety, timed }, year, false);
        const moved = applied.standardGameSlots.toReversed().map((slot) => ({ ...slot, requirements: { ...slot.requirements, requiredTags: slot.requirements.requiredTags.toReversed() } }));
        expect(getMatchingPresets({ ...applied, standardGameSlots: moved }, year, false)).toEqual({ variety, timed });
      }
    }
  });

  it('does not find a preset that was changed since, or whose dates are no longer the ones it gives', () => {
    const applied = applySlotPresets(plainSlots(12), { variety: true, timed: 'SpreadReleases' }, year, false);
    setToday('2027-04-02');
    expect(getMatchingPresets(applied, year, false)).toEqual({ variety: true });

    setToday('2027-01-15');
    applied.standardGameSlots.at(-1)!.requirements.mustBeReleasedBeforeOrOnDate = '2027-11-30';
    expect(getMatchingPresets(applied, year, false)).toEqual({ variety: true });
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
