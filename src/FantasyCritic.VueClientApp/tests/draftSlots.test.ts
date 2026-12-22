import { describe, expect, it } from 'vitest';

import { mostOpenStandardSlots, slotsLeftUnfilled } from '@/utilities/draftSlots';
import { draftSettingsProblems, tooManyGamesToDraftWarning } from '@/utilities/leagueSettingsValidation';

const finished = { playStarted: true, draftFinished: true, gamesToDraft: 5 };
const active = { playStarted: true, draftFinished: false, gamesToDraft: 5 };
const upcoming = { playStarted: false, draftFinished: false, gamesToDraft: 5 };

function roster(openSlots: number) {
  const game = {} as never;
  const slots = Array.from({ length: 10 }, (_slot, index) => ({ leagueSlot: { counterPick: false }, publisherGame: index < openSlots ? undefined : game }));
  return { gameSlots: [...slots, { leagueSlot: { counterPick: true }, publisherGame: undefined }] };
}

function leagueYear(drafts: (typeof finished)[], openSlots: number[], { enableBids = false, yearFinished = false } = {}) {
  return { drafts, publishers: openSlots.map(roster), settings: { enableBids }, supportedYear: { finished: yearFinished } };
}

describe('mostOpenStandardSlots', () => {
  it('is the most any one player has, without counter picks', () => {
    expect(mostOpenStandardSlots(leagueYear([finished, upcoming], [5, 6]))).toBe(6);
  });

  it('is none during a draft, or without players', () => {
    expect(mostOpenStandardSlots(leagueYear([active], [7]))).toBe(0);
    expect(mostOpenStandardSlots(leagueYear([upcoming], []))).toBe(0);
  });
});

describe('slotsLeftUnfilled', () => {
  it('finds a dropped game the drafts left will not replace', () => {
    expect(slotsLeftUnfilled(leagueYear([finished, upcoming], [5, 6]))).toEqual({ openSlots: 6, gamesLeftToDraft: 5 });
  });

  it('counts every draft left', () => {
    expect(slotsLeftUnfilled(leagueYear([finished, { ...upcoming, gamesToDraft: 3 }, { ...upcoming, gamesToDraft: 3 }], [6]))).toBeNull();
  });

  it('finds nothing when the drafts left fill every roster', () => {
    expect(slotsLeftUnfilled(leagueYear([finished, upcoming], [5, 5]))).toBeNull();
  });

  it.each([
    ['bids can fill the slots', leagueYear([finished, upcoming], [6], { enableBids: true })],
    ['the first draft has not happened', leagueYear([upcoming, upcoming], [10])],
    ['no draft is left', leagueYear([finished, finished], [1])],
    ['a draft is under way', leagueYear([finished, active, upcoming], [9])],
    ['the year is finished', leagueYear([finished, upcoming], [6], { yearFinished: true })]
  ])('stays quiet when %s', (_reason, year) => {
    expect(slotsLeftUnfilled(year)).toBeNull();
  });
});

describe('a later draft raised to replace dropped games', () => {
  const drafts = [finished, { ...upcoming, gamesToDraft: 6 }];
  const slot = { requirements: { requiredTags: [] } };
  const settings = { slots: { standardGameSlots: Array(10).fill(slot), counterPickSlots: [] }, enableBids: false, bidsOnlyBeforeNextScheduledDraft: false };

  it('is allowed when someone has the slots for it', () => {
    expect(tooManyGamesToDraftWarning(drafts, 10, 6)).toBeNull();
    expect(draftSettingsProblems(settings, 'Multi Draft', drafts, 6)).toEqual([]);
  });

  it('is too many when nobody does', () => {
    expect(tooManyGamesToDraftWarning(drafts, 10, 5)).toContain('(11) exceeds the total number of games (10)');
    expect(draftSettingsProblems(settings, 'Multi Draft', drafts, 5)).toHaveLength(1);
  });

  it('is no longer a problem once it has been held', () => {
    expect(draftSettingsProblems(settings, 'Multi Draft', [finished, { ...finished, gamesToDraft: 6 }], 0)).toEqual([]);
  });
});
