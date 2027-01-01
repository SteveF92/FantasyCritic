import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import type { LeagueSlotRequest } from '@/api/clients';
import { getDateHeld, getDraftStartProblems } from '@/utilities/draftStart';
import { slotRequest } from './slotRequest';

const today = '2027-02-10';
const tomorrow = '2027-02-11';

beforeEach(() => {
  vi.useFakeTimers({ now: new Date(`${today}T17:00:00Z`), toFake: ['Date'] });
});

afterEach(() => {
  vi.useRealTimers();
});

const draft = (gamesToDraft: number, options: { draftNumber?: number; counterPicksToDraft?: number; scheduledDate?: string; playStarted?: boolean; draftFinished?: boolean } = {}) => ({ gamesToDraft, counterPicksToDraft: 0, ...options });
const finished = { playStarted: true, draftFinished: true };
const plain = (count: number) => Array.from({ length: count }, () => slotRequest());
const withIDs = (slots: LeagueSlotRequest[]) => slots.map((slot, index) => ({ ...slot, leagueSlotID: `${index + 1}` }));
const filled = (count: number) => new Set(Array.from({ length: count }, (_slot, index) => `${index + 1}`));

function problems(standardGameSlots: LeagueSlotRequest[], drafts: ReturnType<typeof draft>[], filledSlots: Set<string>[] = []) {
  return getDraftStartProblems({ standardGameSlots, counterPickSlots: [] }, drafts, filledSlots);
}

// The same cases as the server's StartDraftSlotTests.
describe('the date held', () => {
  it('is the day the draft really started', () => {
    expect(getDateHeld({ playStarted: true, draftStartedTimestamp: '2027-02-03T17:00:00Z' })).toBe('February 03, 2027');
  });

  it('is unknown until the draft starts', () => {
    expect(getDateHeld({ playStarted: false, draftStartedTimestamp: undefined })).toBeUndefined();
  });
});

describe('as on the server', () => {
  it('a draft can replace dropped games, and games picked up between drafts do not stop it', () => {
    const late = slotRequest({ canBeFilledStartingOnDate: tomorrow });
    const secondDraftWith = (gamesToDraft: number, ...filledSlots: number[]) =>
      problems(withIDs([...plain(9), late]), [draft(5, finished), draft(gamesToDraft, { scheduledDate: today })], filledSlots.map(filled))[1]?.games;
    expect(secondDraftWith(4, 5, 5)).toBeUndefined();
    expect(secondDraftWith(5, 5, 5)).toEqual({ toDraft: 5, fillable: 4 });
    expect(secondDraftWith(5, 4, 5)).toBeUndefined();
    expect(secondDraftWith(6, 4, 5)).toEqual({ toDraft: 6, fillable: 5 });
    expect(secondDraftWith(4, 7, 7)).toBeUndefined();
  });

  it('a draft cannot start when pickups filled every slot that is open, even the ones it was planned to fill', () => {
    const slots = withIDs([...plain(3), slotRequest({ canBeFilledStartingOnDate: tomorrow })]);
    const secondDraftWith = (...filledSlots: number[]) => problems(slots, [draft(1, finished), draft(2, { scheduledDate: today })], filledSlots.map(filled))[1]?.games;
    expect(secondDraftWith(3, 3)).toEqual({ toDraft: 2, fillable: 0 });
    expect(secondDraftWith(3, 2)).toBeUndefined();
    expect(secondDraftWith(4, 4)).toBeUndefined();
  });

  it('slots tied to a later draft do not count, and those tied to the draft do', () => {
    const slots = [...plain(2), slotRequest({ opensStartingWithDraftNumber: 2 })];
    expect(problems(slots, [draft(2), draft(1, { scheduledDate: tomorrow })])).toEqual([null, null]);
    expect(problems(slots, [draft(3), draft(0, { scheduledDate: tomorrow })])[0]?.games).toEqual({ toDraft: 3, fillable: 2 });
  });

  it('a draft keeps its number, and its slots, after an earlier one is deleted', () => {
    const own = slotRequest({ opensStartingWithDraftNumber: 3 });
    const closed = slotRequest({ opensStartingWithDraftNumber: 3 }, { mustBeReleasedBeforeOrOnDate: today });
    const thirdDraft = draft(2, { draftNumber: 3, scheduledDate: tomorrow });
    const thirdDraftWith = (...slots: LeagueSlotRequest[]) => problems(withIDs([...plain(2), ...slots]), [draft(2, { ...finished, draftNumber: 1 }), thirdDraft], [filled(2)])[1];
    expect(thirdDraftWith(own, own)).toBeNull();
    expect(thirdDraftWith(own, own, closed)?.missesSlots).toBe(true);
  });

  it.each([
    [{ canBeFilledStartingOnDate: today }, false],
    [{ canBeFilledStartingOnDate: tomorrow }, true],
    [{ cannotBeFilledStartingOnDate: tomorrow }, false],
    [{ cannotBeFilledStartingOnDate: today }, true]
  ])('a slot with %o counts only while it is open', (dates, isShort) => {
    expect(problems([slotRequest(), slotRequest(dates)], [draft(2)])[0]?.games).toEqual(isShort ? { toDraft: 2, fillable: 1 } : undefined);
  });

  it.each([
    [slotRequest({ cannotBeFilledStartingOnDate: today }), true],
    [slotRequest({ cannotBeFilledStartingOnDate: tomorrow }), false],
    [slotRequest({}, { mustBeReleasedBeforeOrOnDate: today }), true],
    [slotRequest({}, { mustBeReleasedBeforeOrOnDate: tomorrow }), false]
  ])('the first draft cannot start once it is too late for any slot', (slot, tooLate) => {
    const problem = problems([slotRequest(), slot], [draft(1)])[0];
    expect(problem?.missesSlots).toEqual(tooLate ? true : undefined);
    expect(problem?.games).toBeUndefined();
  });

  it('a later draft is only stopped by a missed slot of its own', () => {
    const missed = { mustBeReleasedBeforeOrOnDate: today };
    const drafts = [draft(1, finished), draft(1, { scheduledDate: today })];
    expect(problems(withIDs([...plain(2), slotRequest({}, missed)]), drafts, [filled(1)])[1]).toBeNull();
    expect(problems(withIDs([...plain(2), slotRequest({ opensStartingWithDraftNumber: 2 }, missed)]), drafts, [filled(1)])[1]?.missesSlots).toBe(true);
  });
});

describe('the date', () => {
  const slots = [slotRequest(), slotRequest({ canBeFilledStartingOnDate: '2027-04-01' })];

  it('is the scheduled one, or today for a first draft without one or an overdue draft', () => {
    expect(problems(slots, [draft(2, { scheduledDate: '2027-04-01' })])).toEqual([null]);
    expect(problems(slots, [draft(2, { scheduledDate: '2027-03-01' })])[0]).toMatchObject({ date: '2027-03-01', isScheduled: true });
    expect(problems(slots, [draft(2)])[0]).toMatchObject({ date: today, isScheduled: false });
    expect(problems(slots, [draft(2, { scheduledDate: '2027-01-05' })])[0]).toMatchObject({ date: today, isScheduled: true });
  });

  it('is unknown for a later draft without one, and no longer matters once a draft has started', () => {
    const closing = [slotRequest(), slotRequest({ opensStartingWithDraftNumber: 2 }, { mustBeReleasedBeforeOrOnDate: '2027-06-30' })];
    expect(problems(closing, [draft(1), draft(1)])).toEqual([null, null]);
    expect(problems(closing, [draft(1), draft(1, { scheduledDate: '2027-08-01' })])[1]?.missesSlots).toBe(true);
    expect(problems(slots, [draft(2, finished)])).toEqual([null]);
    expect(problems(closing, [draft(1, { playStarted: true }), draft(1, { scheduledDate: '2027-08-01' })])).toEqual([null, null]);
  });
});

it('leaves having too few slots altogether, or a blank count, to other messages', () => {
  expect(problems(plain(3), [draft(4)])).toEqual([null]);
  expect(problems(plain(4), [draft(3), draft(2, { scheduledDate: tomorrow })])).toEqual([null, null]);
  expect(problems([slotRequest({ canBeFilledStartingOnDate: tomorrow })], [draft(Number.NaN)])).toEqual([null]);
});

it('takes the earlier drafts to fill the slots that close first', () => {
  const closing = slotRequest({ cannotBeFilledStartingOnDate: '2027-04-01' });
  const drafts = (first: number, second: number) => [draft(first), draft(second, { scheduledDate: '2027-05-01' })];
  expect(problems([closing, closing, ...plain(2)], drafts(2, 2))).toEqual([null, null]);
  expect(problems([closing, closing, ...plain(2)], drafts(1, 3))[1]?.games).toEqual({ toDraft: 3, fillable: 2 });
});

it('checks counter picks too', () => {
  const counterPickSlots = [slotRequest({ canBeFilledStartingOnDate: tomorrow }), slotRequest({ cannotBeFilledStartingOnDate: today })];
  const [problem] = getDraftStartProblems({ standardGameSlots: plain(2), counterPickSlots }, [draft(2, { counterPicksToDraft: 1 })]);
  expect(problem).toEqual({ date: today, isScheduled: false, games: undefined, counterPicks: { toDraft: 1, fillable: 0 }, missesSlots: true });
});
