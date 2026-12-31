import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

import type { BasicDataViewModel, LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueSlotViewModel, PublisherGameViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import type { SlotDraft, SlotOptionGroupName } from '@/types/vueTypes';
import { customScoresAreExplained, duplicateSlot, getDefaultSlotNames, getEmptySlotStatus, getReleaseDateProblems, getSlotBackground, getSlotColor, resizeSlots, slotDatesAreValid, slotRequestFromViewModel, followRemovedDraft, getRemovedSlot, copySlotOptions, placeRemovedSlots, type RemovedSlot } from '@/utilities/leagueSlots';
import { compareSpecialness } from '@/utilities/slotOrder';
import { slotRequest } from './slotRequest';

function slot(id: string, requiredTags: string[] = [], slotName?: string): LeagueSlotRequest {
  return slotRequest({ leagueSlotID: id, slotName }, { requiredTags });
}

function resizedIDs(slots: LeagueSlotRequest[], count: number): string[] {
  return resizeSlots(slots, count).map((x) => x.leagueSlotID ?? 'new');
}

describe('slotRequestFromViewModel', () => {
  // Edit League sends back every slot it loaded, so a setting missing here would be cleared by the next save.
  it('keeps every setting of the slot, naming its draft by number', () => {
    // Required makes a new setting a type error here until it is added.
    const requirements: Required<LeagueSlotRequirementsViewModel> = {
      mustBeReleasedBeforeOrOnDate: '2027-09-30',
      mustBeReleasedAfterOrOnDate: '2027-04-01',
      requiredTags: ['NewGame'],
      bannedTags: ['Remake']
    };
    const settings: Required<Omit<LeagueSlotViewModel, 'counterPick' | 'slotNumber'>> = {
      leagueSlotID: 'a',
      slotName: 'Summer Game',
      slotShortName: 'SUM',
      slotDescription: 'A game from the summer shows',
      slotColor: 'aabbcc',
      usesCustomScores: true,
      opensStartingWithDraftID: 'draft',
      canBeFilledStartingOnDate: '2027-03-01',
      cannotBeFilledStartingOnDate: '2027-08-01',
      requirements
    };

    const { opensStartingWithDraftID, ...sharedSettings } = settings;
    const drafts = [
      { draftID: 'first', draftNumber: 1 },
      { draftID: opensStartingWithDraftID, draftNumber: 2 }
    ];
    expect(slotRequestFromViewModel({ ...settings, counterPick: false, slotNumber: 1 }, drafts)).toEqual({ ...sharedSettings, opensStartingWithDraftNumber: 2 });
  });
});

describe('getEmptySlotStatus', () => {
  const today = '2027-06-15';
  const past = '2027-03-01';
  const future = '2027-09-01';
  const later = '2027-11-01';
  const pendingDraft: SlotDraft = { draftID: 'fall', draftNumber: 2, name: 'Fall Draft', scheduledDate: undefined, playStarted: false };

  beforeEach(() => {
    vi.useFakeTimers({ now: new Date(`${today}T16:00:00Z`), toFake: ['Date'] });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  function status(settings: Partial<Pick<LeagueSlotViewModel, 'opensStartingWithDraftID' | 'canBeFilledStartingOnDate' | 'cannotBeFilledStartingOnDate'>>, publisherGame?: PublisherGameViewModel) {
    const leagueSlot = { ...slotRequest(), ...settings, leagueSlotID: 'a', counterPick: false, slotNumber: 1 };
    return getEmptySlotStatus({ leagueSlot, publisherGame }, [pendingDraft]);
  }

  it.each([
    { kind: 'no dates', settings: {}, expected: undefined },
    { kind: 'an opening date ahead', settings: { canBeFilledStartingOnDate: future }, expected: { state: 'Locked', openingDate: future } },
    { kind: 'an opening date of today', settings: { canBeFilledStartingOnDate: today }, expected: undefined },
    { kind: 'a closing date ahead', settings: { cannotBeFilledStartingOnDate: future }, expected: { state: 'Closing', closingDate: future } },
    { kind: 'a closing date of today', settings: { cannotBeFilledStartingOnDate: today }, expected: { state: 'Closed', closingDate: today } },
    { kind: 'both dates ahead', settings: { canBeFilledStartingOnDate: future, cannotBeFilledStartingOnDate: later }, expected: { state: 'Locked', openingDate: future, closingDate: later } },
    { kind: 'only its closing date ahead', settings: { canBeFilledStartingOnDate: past, cannotBeFilledStartingOnDate: future }, expected: { state: 'Closing', closingDate: future } },
    { kind: 'a draft to wait for', settings: { opensStartingWithDraftID: 'fall' }, expected: { state: 'Locked', draft: pendingDraft } }
  ])('is $expected.state for a slot with $kind', ({ settings, expected }) => {
    expect(status(settings)).toEqual(expected);
  });

  function releasedBy(maximumDate: string, settings: Partial<Omit<LeagueSlotViewModel, 'requirements'>> = {}) {
    const leagueSlot = { ...slotRequest({}, { mustBeReleasedBeforeOrOnDate: maximumDate }), ...settings, leagueSlotID: 'a', counterPick: false, slotNumber: 1 };
    return getEmptySlotStatus({ leagueSlot, publisherGame: undefined }, [pendingDraft]);
  }

  it('is Missed from the last release date to the end of its year', () => {
    expect(releasedBy('2027-06-16')).toBeUndefined();
    expect(releasedBy(today)).toEqual({ state: 'Missed', lastReleaseDate: today });
    expect(releasedBy(past)?.state).toBe('Missed');
    expect(releasedBy('2026-12-31')).toBeUndefined();
  });

  it('is not Missed while something else keeps the slot from being filled', () => {
    expect(releasedBy(past, { opensStartingWithDraftID: 'fall' })?.state).toBe('Locked');
    expect(releasedBy(past, { cannotBeFilledStartingOnDate: past })?.state).toBe('Closed');
  });

  it('is nothing for a slot that has a game', () => {
    expect(status({ cannotBeFilledStartingOnDate: past }, {} as PublisherGameViewModel)).toBeUndefined();
  });

  it('starts each day at midnight Eastern time', () => {
    vi.setSystemTime(new Date('2027-09-01T03:59:00Z'));
    expect(status({ cannotBeFilledStartingOnDate: future })?.state).toBe('Closing');
    vi.setSystemTime(new Date('2027-09-01T04:00:00Z'));
    expect(status({ cannotBeFilledStartingOnDate: future })?.state).toBe('Closed');
  });
});

describe('slotDatesAreValid', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    useInterLeagueStore().basicData = { supportedYears: [{ year: 2027, startDate: '2026-12-04T00:00:00' }] } as unknown as BasicDataViewModel;
  });

  it.each([
    { opening: undefined, closing: undefined, valid: true },
    { opening: '2027-03-01', closing: undefined, valid: true },
    { opening: undefined, closing: '2027-03-01', valid: true },
    { opening: '2027-02-26', closing: '2027-03-05', valid: true },
    { opening: '2027-02-26', closing: '2027-03-04', valid: false },
    { opening: '2027-03-01', closing: '2027-02-01', valid: false },
    { opening: undefined, closing: '2027-12-31', valid: true },
    { opening: undefined, closing: '2028-01-01', valid: false },
    { opening: '2028-01-01', closing: undefined, valid: false },
    { opening: undefined, closing: '2027-01-01', valid: true },
    { opening: undefined, closing: '2026-12-31', valid: false },
    { opening: '2026-12-04', closing: undefined, valid: true },
    { opening: '2026-12-03', closing: undefined, valid: false },
    { opening: '2026-12-04', closing: '2027-01-01', valid: true },
    { opening: '2026-12-04', closing: '2026-12-20', valid: false }
  ])('is $valid in 2027 from $opening to $closing', ({ opening, closing, valid }) => {
    expect(slotDatesAreValid(slotRequest({ canBeFilledStartingOnDate: opening, cannotBeFilledStartingOnDate: closing }), 2027)).toBe(valid);
  });

  it.each([{ canBeFilledStartingOnDate: '2027-03-01' }, { cannotBeFilledStartingOnDate: '2027-08-01' }])('is false for a slot tied to a draft with %o', (dates) => {
    expect(slotDatesAreValid(slotRequest(dates), 2027)).toBe(true);
    expect(slotDatesAreValid(slotRequest({ ...dates, opensStartingWithDraftNumber: 2 }), 2027)).toBe(false);
  });

  it('is false for a slot with a problem in its release dates', () => {
    expect(slotDatesAreValid(slotRequest({}, { mustBeReleasedAfterOrOnDate: '2027-02-01', mustBeReleasedBeforeOrOnDate: '2027-02-28' }), 2027)).toBe(true);
    expect(slotDatesAreValid(slotRequest({}, { mustBeReleasedAfterOrOnDate: '2027-02-01', mustBeReleasedBeforeOrOnDate: '2027-02-27' }), 2027)).toBe(false);
  });
});

describe('customScoresAreExplained', () => {
  const explained = { usesCustomScores: true, slotName: 'Announced', slotShortName: 'ANN', slotDescription: '10 points if it is announced' };

  it('is true with a name, short name and description, or without custom scores', () => {
    expect(customScoresAreExplained(slotRequest(explained))).toBe(true);
    expect(customScoresAreExplained(slotRequest())).toBe(true);
  });

  it.each([{ slotName: undefined }, { slotShortName: ' ' }, { slotDescription: undefined }])('is false with %o', (missing) => {
    expect(customScoresAreExplained(slotRequest({ ...explained, ...missing }))).toBe(false);
  });
});

describe('getReleaseDateProblems', () => {
  interface Dates {
    minimum?: string;
    maximum?: string;
    opening?: string;
    closing?: string;
  }

  const cases: { dates: Dates; problems: string[] }[] = [
    { dates: {}, problems: [] },
    { dates: { minimum: '2027-02-01', maximum: '2027-02-28' }, problems: [] },
    { dates: { minimum: '2027-02-02', maximum: '2027-02-28' }, problems: ['RangeTooShort'] },
    { dates: { minimum: '2027-06-01', maximum: '2027-05-01' }, problems: ['MinimumAfterMaximum'] },
    { dates: { minimum: '2027-06-01', maximum: '2027-06-01' }, problems: ['RangeTooShort'] },
    { dates: { minimum: '2027-12-04' }, problems: [] },
    { dates: { minimum: '2027-12-05' }, problems: ['RangeTooShort'] },
    { dates: { maximum: '2027-01-28' }, problems: [] },
    { dates: { maximum: '2027-01-27' }, problems: ['RangeTooShort'] },
    { dates: { minimum: '2027-01-01', maximum: '2027-12-31' }, problems: [] },
    { dates: { minimum: '2026-12-31' }, problems: ['OutsideYear'] },
    { dates: { minimum: '2028-01-01' }, problems: ['OutsideYear'] },
    { dates: { maximum: '2028-01-01' }, problems: ['OutsideYear'] },
    { dates: { opening: '2027-10-01', minimum: '2027-10-01' }, problems: [] },
    { dates: { opening: '2027-10-02', minimum: '2027-10-01' }, problems: ['OpensAfterMinimum'] },
    { dates: { opening: '2027-06-03', maximum: '2027-06-30' }, problems: [] },
    { dates: { opening: '2027-06-04', maximum: '2027-06-30' }, problems: ['OpensTooLate'] },
    { dates: { opening: '2027-06-10', minimum: '2027-06-10', maximum: '2027-06-30' }, problems: ['RangeTooShort'] },
    { dates: { closing: '2027-07-01', maximum: '2027-06-30' }, problems: [] },
    { dates: { closing: '2027-07-02', maximum: '2027-06-30' }, problems: ['ClosesAfterMaximum'] },
    { dates: { closing: '2027-03-01', minimum: '2027-07-01', maximum: '2027-09-30' }, problems: [] }
  ];

  it.each(cases)('finds $problems with $dates', ({ dates, problems }) => {
    const slot = slotRequest(
      { canBeFilledStartingOnDate: dates.opening, cannotBeFilledStartingOnDate: dates.closing },
      { mustBeReleasedAfterOrOnDate: dates.minimum, mustBeReleasedBeforeOrOnDate: dates.maximum }
    );
    expect(getReleaseDateProblems(slot, 2027)).toEqual(problems);
  });
});

describe('getSlotColor and getSlotBackground', () => {
  beforeEach(() => {
    setActivePinia(createPinia());
    const masterGameTags = [
      { name: 'Port', badgeColor: '111111' },
      { name: 'Remake', badgeColor: '222222' }
    ];
    useInterLeagueStore().basicData = { masterGameTags } as unknown as BasicDataViewModel;
  });

  const counterPickStripes = 'linear-gradient(135deg, #aa1e1e 0%, #aa1e1e 50%,#222222 50%, #222222 100%)';
  const flexCounterPickStripes = 'linear-gradient(135deg, #aa1e1e 0%, #aa1e1e 25%,#aa1e1e 25%, #aa1e1e 50%,#111111 50%, #111111 75%,#222222 75%, #222222 100%)';
  const flexStripes = 'linear-gradient(135deg, #111111 0%, #111111 50%,#222222 50%, #222222 100%)';

  it.each([
    { kind: 'a regular slot', requiredTags: [], counterPick: false, color: '#cccccc', background: { backgroundColor: '#cccccc' } },
    { kind: 'a counter pick', requiredTags: [], counterPick: true, color: '#aa1e1e', background: { backgroundColor: '#aa1e1e' } },
    { kind: 'a counter pick with one tag', requiredTags: ['Remake'], counterPick: true, color: '#aa1e1e', background: { backgroundImage: counterPickStripes } },
    { kind: 'a flex counter pick', requiredTags: ['Port', 'Remake'], counterPick: true, color: '#aa1e1e', background: { backgroundImage: flexCounterPickStripes } },
    { kind: 'a slot with one tag', requiredTags: ['Remake'], counterPick: false, color: '#222222', background: { backgroundColor: '#222222' } },
    { kind: 'a flex slot', requiredTags: ['Port', 'Remake'], counterPick: false, color: '#111111', background: { backgroundImage: flexStripes } }
  ])('uses the color set for $kind in place of its usual one', ({ requiredTags, counterPick, color, background }) => {
    const usual = { ...slotRequest({}, { requiredTags }), counterPick };
    expect(getSlotColor(usual)).toBe(color);
    expect(getSlotBackground(usual)).toMatchObject(background);

    const colored = { ...usual, slotColor: '12ab34' };
    expect(getSlotColor(colored)).toBe('#12ab34');
    expect(getSlotBackground(colored)).toEqual({ backgroundColor: '#12ab34' });
  });

  it.each([
    { requiredTags: [], counterPick: false },
    { requiredTags: ['Remake'], counterPick: false },
    { requiredTags: ['Remake'], counterPick: true }
  ])('is the same with banned tags as without, requiring $requiredTags, counter pick: $counterPick', ({ requiredTags, counterPick }) => {
    const withoutBan = { ...slotRequest({}, { requiredTags }), counterPick };
    const withBan = { ...slotRequest({}, { requiredTags, bannedTags: ['Port'] }), counterPick };
    expect(getSlotColor(withBan)).toBe(getSlotColor(withoutBan));
    expect(getSlotBackground(withBan)).toEqual(getSlotBackground(withoutBan));
  });
});

describe('followRemovedDraft', () => {
  it("unties the removed draft's slots, and keeps the others with the same draft under its new number", () => {
    const tiedTo = (opensStartingWithDraftNumber?: number) => slotRequest({ opensStartingWithDraftNumber });
    const slots = { standardGameSlots: [tiedTo(), tiedTo(2), tiedTo(3), tiedTo(4)], counterPickSlots: [tiedTo(3), tiedTo(5)] };
    expect(followRemovedDraft(slots, 3)).toEqual({ standardGameSlots: [tiedTo(), tiedTo(2), tiedTo(), tiedTo(3)], counterPickSlots: [tiedTo(), tiedTo(4)] });
  });
});

describe('copySlotOptions', () => {
  // Required makes a new option a type error here until copySlotOptions is given it.
  const everyRequirement: Required<LeagueSlotRequirementsViewModel> = {
    mustBeReleasedBeforeOrOnDate: '2027-09-30',
    mustBeReleasedAfterOrOnDate: '2027-04-01',
    requiredTags: ['NewGame'],
    bannedTags: ['Port']
  };
  const everyOption: Required<Omit<LeagueSlotRequest, 'leagueSlotID' | 'requirements'>> = {
    slotName: 'Summer Game',
    slotShortName: 'SUM',
    slotDescription: 'A game for the summer',
    slotColor: 'aabbcc',
    usesCustomScores: true,
    opensStartingWithDraftNumber: 2,
    canBeFilledStartingOnDate: '2027-03-01',
    cannotBeFilledStartingOnDate: '2027-08-01'
  };
  const source = slotRequest({ leagueSlotID: 'source', ...everyOption }, everyRequirement);
  const plain = slotRequest({ leagueSlotID: 'a' });
  const groups: SlotOptionGroupName[] = ['Appearance', 'Tags', 'Draft', 'FillDates', 'ReleaseDates', 'CustomScores'];

  it('copies everything but the ID', () => {
    const copied = copySlotOptions(plain, source, 'All');
    expect(copied).toEqual({ ...source, leagueSlotID: 'a' });
    expect(copied.requirements.requiredTags).not.toBe(source.requirements.requiredTags);
  });

  it('copies as much one group at a time', () => {
    expect(groups.reduce((slot, group) => copySlotOptions(slot, source, group), plain)).toEqual({ ...source, leagueSlotID: 'a' });
  });

  it.each([
    ['Appearance', { slotName: undefined, slotShortName: undefined, slotDescription: undefined, slotColor: undefined }, {}],
    ['Tags', {}, { requiredTags: [], bannedTags: [] }],
    ['Draft', { opensStartingWithDraftNumber: undefined }, {}],
    ['FillDates', { canBeFilledStartingOnDate: undefined, cannotBeFilledStartingOnDate: undefined }, {}],
    ['ReleaseDates', {}, { mustBeReleasedAfterOrOnDate: undefined, mustBeReleasedBeforeOrOnDate: undefined }],
    ['CustomScores', { usesCustomScores: false }, {}]
  ] as const)('clears only its own options when the source has none: %s', (group, settings, requirements) => {
    expect(copySlotOptions(source, plain, group)).toEqual({ ...source, ...settings, requirements: { ...source.requirements, ...requirements } });
  });
});

describe('duplicateSlot', () => {
  it('puts a new slot with the same settings after the one it copies', () => {
    const original = slotRequest({ leagueSlotID: 'a', slotName: 'Wildcard', opensStartingWithDraftNumber: 2 }, { requiredTags: ['Remake'], mustBeReleasedAfterOrOnDate: '2027-07-01' });
    const [first, copy, last] = duplicateSlot([original, slot('b')], 0);
    expect(first).toBe(original);
    expect(copy).toEqual({ ...original, leagueSlotID: undefined });
    expect(copy.requirements.requiredTags).not.toBe(original.requirements.requiredTags);
    expect(last.leagueSlotID).toBe('b');
  });
});

describe('placeRemovedSlots', () => {
  // Removes the slots with these IDs one at a time, as the editor does.
  function remove(slots: LeagueSlotRequest[], ids: string[]) {
    let left = slots;
    let removed: RemovedSlot[] = [];
    for (const id of ids) {
      const shown = placeRemovedSlots(left, removed);
      const index = shown.findIndex((x) => x.leagueSlotID === id);
      removed = [...removed, getRemovedSlot(shown, index)];
      left = left.filter((x) => x.leagueSlotID !== id);
    }
    return { left, removed };
  }

  const slots = [slotRequest(), slot('a'), slotRequest(), slotRequest(), slot('b'), slot('c'), slotRequest()];

  it.each([[['a']], [['b']], [['b', 'c']], [['c', 'b']], [['a', 'b', 'c']], [['c', 'b', 'a']], [['b', 'a', 'c']]])('shows slots removed in the order %j where they were', (ids) => {
    const { left, removed } = remove(slots, ids);
    expect(left).toHaveLength(slots.length - ids.length);
    expect(placeRemovedSlots(left, removed)).toEqual(slots);
  });

  it('follows the slot before it when that one moves', () => {
    const { removed } = remove([slot('a'), slot('b'), slot('c')], ['b']);
    expect(placeRemovedSlots([slot('c'), slot('a')], removed).map((x) => x.leagueSlotID)).toEqual(['c', 'a', 'b']);
  });

  it('goes last when the slot before it is gone', () => {
    const { removed } = remove([slot('a'), slot('b'), slot('c')], ['b']);
    expect(placeRemovedSlots([slot('c')], removed).map((x) => x.leagueSlotID)).toEqual(['c', 'b']);
  });
});

describe('resizeSlots', () => {
  const slots = [slot('a'), slot('b'), slot('c', ['Remake']), slot('d', ['ExpansionPack'])];

  it('adds new slots after the last slot without requirements', () => {
    expect(resizedIDs(slots, 6)).toEqual(['a', 'b', 'new', 'new', 'c', 'd']);
  });

  it.each([{ bannedTags: ['Port'] }, { mustBeReleasedAfterOrOnDate: '2027-07-01' }, { mustBeReleasedBeforeOrOnDate: '2027-06-30' }])('treats a slot with %o as one with requirements', (requirements) => {
    const withRequirements = [slot('a'), slotRequest({ leagueSlotID: 'b' }, requirements)];
    expect(resizedIDs(withRequirements, 3)).toEqual(['a', 'new', 'b']);
    expect(resizedIDs(withRequirements, 1)).toEqual(['b']);
  });

  it('adds new slots at the start when every slot has requirements', () => {
    expect(resizedIDs([slot('c', ['Remake'])], 2)).toEqual(['new', 'c']);
  });

  it('adds new slots to an empty list', () => {
    expect(resizedIDs([], 2)).toEqual(['new', 'new']);
  });

  it('removes slots tied to a draft last, unless told to ignore drafts', () => {
    const tied = [slotRequest({ leagueSlotID: 'a' }), slotRequest({ leagueSlotID: 'b', opensStartingWithDraftNumber: 2 })];
    expect(resizeSlots(tied, 1)).toEqual([tied[1]]);
    expect(resizeSlots(tied, 1, true)).toEqual([tied[0]]);
  });

  it('removes the last slots without requirements first', () => {
    expect(resizedIDs(slots, 3)).toEqual(['a', 'c', 'd']);
  });

  it('removes the last slots with requirements once no others are left', () => {
    expect(resizedIDs(slots, 1)).toEqual(['c']);
  });

  it('removes unnamed slots before named ones, and named ones before those with requirements', () => {
    const withName = [slot('a'), slot('b', [], 'Wildcard'), slot('c', ['Remake'])];
    expect(resizedIDs(withName, 2)).toEqual(['b', 'c']);
    expect(resizedIDs(withName, 1)).toEqual(['c']);
  });

  it.each([{ slotShortName: 'WILD' }, { slotDescription: 'Anything goes' }, { slotColor: 'aabbcc' }, { usesCustomScores: true }, { opensStartingWithDraftNumber: 2 }, { canBeFilledStartingOnDate: '2027-03-01' }, { cannotBeFilledStartingOnDate: '2027-08-01' }])('removes unedited slots before one with only %o', (settings) => {
    const withOneEdited = [slotRequest({ leagueSlotID: 'a' }), slotRequest({ leagueSlotID: 'b', ...settings })];
    expect(resizedIDs(withOneEdited, 1)).toEqual(['b']);
  });

  it('removes slots that are not saved yet before saved ones, whatever is set on them', () => {
    const newSlots = [slotRequest({ slotName: 'Wildcard' }), slotRequest({}, { requiredTags: ['Remake'] })];
    const withNew = [slot('a'), ...newSlots, slot('b')];
    expect(resizeSlots(withNew, 3)).toEqual([withNew[0], newSlots[1], withNew[3]]);
    expect(resizedIDs(withNew, 2)).toEqual(['a', 'b']);
    expect(resizedIDs(withNew, 1)).toEqual(['a']);
  });

  it('keeps every slot when the count is unchanged', () => {
    expect(resizeSlots(slots, 4)).toEqual(slots);
  });
});

it('names slots after the kind of game they need, numbered within each kind, whatever else is set on them', () => {
  setActivePinia(createPinia());
  useInterLeagueStore().basicData = { masterGameTags: [{ name: 'Remake', readableName: 'Remake' }] } as unknown as BasicDataViewModel;
  const slots = [slot('a'), slot('b', ['Remake']), slot('c', [], 'Early Bird'), slotRequest({}, { bannedTags: ['Remake'] }), slot('e', ['Remake', 'Remaster']), slot('f', ['Remake'])];
  expect(getDefaultSlotNames(slots, false)).toEqual(['Regular Game 1', 'Remake 1', 'Regular Game 2', 'Regular Game 3', 'Flex Slot 1', 'Remake 2']);
  expect(getDefaultSlotNames(slots.slice(0, 2), true)).toEqual(['Counter Pick 1', 'Counter Pick 2']);
});

it('orders slots by how special they are, the same tags together, and leaves equal ones as they were', () => {
  const fromLeastSpecial = [
    slotRequest({ slotName: 'plain' }),
    slotRequest({ slotName: 'tied', opensStartingWithDraftNumber: 2 }),
    slotRequest({ slotName: 'banned' }, { bannedTags: ['Remake'] }),
    slotRequest({ slotName: 'dated' }, { mustBeReleasedAfterOrOnDate: '2027-04-01' }),
    slotRequest({ slotName: 'closing', cannotBeFilledStartingOnDate: '2027-04-01' }),
    slotRequest({ slotName: 'franchise' }, { requiredTags: ['NewGamingFranchise'] }),
    slotRequest({ slotName: 'expansion 1' }, { requiredTags: ['ExpansionPack'] }),
    slotRequest({ slotName: 'expansion 2' }, { requiredTags: ['ExpansionPack'] }),
    slotRequest({ slotName: 'remake' }, { requiredTags: ['Remake'] }),
    slotRequest({ slotName: 'flex' }, { requiredTags: ['ExpansionPack', 'Remake'] }),
    slotRequest({ slotName: 'custom', usesCustomScores: true })
  ];
  const mixed = [10, 9, 0, 6, 8, 7, 5, 1, 2, 3, 4].map((index) => fromLeastSpecial[index]);
  expect(mixed.toSorted(compareSpecialness).map((x) => x.slotName)).toEqual(fromLeastSpecial.map((x) => x.slotName));
});
