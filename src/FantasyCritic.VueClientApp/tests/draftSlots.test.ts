import { describe, expect, it } from 'vitest';

import { gapsLeftByDrafts, mostOpenStandardSlots, picksSkippedByDraft } from '@/utilities/draftSlots';
import { draftSettingsProblems, tooManyGamesToDraftWarning } from '@/utilities/leagueSettingsValidation';

const finished = { playStarted: true, draftFinished: true, gamesToDraft: 5, counterPicksToDraft: 0 };
const active = { playStarted: true, draftFinished: false, gamesToDraft: 5, counterPicksToDraft: 0 };
const upcoming = { playStarted: false, draftFinished: false, gamesToDraft: 5, counterPicksToDraft: 0 };

function slots(count: number, openSlots: number, counterPick: boolean) {
  const game = {} as never;
  return Array.from({ length: count }, (_slot, index) => ({ leagueSlot: { counterPick }, publisherGame: index < openSlots ? undefined : game }));
}

function roster(openSlots: number, openCounterPicks = 0) {
  return { userID: 'user' as string | undefined, publisherName: `${openSlots} open`, gameSlots: [...slots(10, openSlots, false), ...slots(2, openCounterPicks, true)] };
}

function leagueYear(drafts: (typeof finished)[], publishers: ReturnType<typeof roster>[], { enableBids = false, yearFinished = false } = {}) {
  return { drafts, publishers, settings: { enableBids, slots: { standardGameSlots: Array(10), counterPickSlots: Array(2) } }, supportedYear: { finished: yearFinished } };
}

describe('mostOpenStandardSlots', () => {
  it('is the most any one player has, without counter picks', () => {
    expect(mostOpenStandardSlots(leagueYear([finished, upcoming], [roster(5, 2), roster(6, 2)]))).toBe(6);
  });

  it('is none during a draft, or without players', () => {
    expect(mostOpenStandardSlots(leagueYear([active], [roster(7)]))).toBe(0);
    expect(mostOpenStandardSlots(leagueYear([upcoming], []))).toBe(0);
  });
});

function upcomingWith(gamesToDraft: number, counterPicksToDraft = 0) {
  return { ...upcoming, gamesToDraft, counterPicksToDraft };
}

describe('gapsLeftByDrafts', () => {
  it('is what the drafts planned so far leave open', () => {
    expect(gapsLeftByDrafts(leagueYear([finished, upcomingWith(3, 1)], [roster(5, 2), roster(5, 2)]))).toEqual({
      standardGames: { rosterSlots: 10, drafted: 5, toBeDrafted: 3, gap: 2, gapWithDrops: 2, publishersToSkip: [] },
      counterPicks: { rosterSlots: 2, drafted: 0, toBeDrafted: 1, gap: 1, gapWithDrops: 1, publishersToSkip: [] }
    });
  });

  it('counts the player who dropped the most', () => {
    expect(gapsLeftByDrafts(leagueYear([finished, upcoming], [roster(5), roster(6), roster(7)]))?.standardGames).toMatchObject({ gap: 0, gapWithDrops: 2 });
  });

  it('is never negative, and names the players the draft will skip', () => {
    expect(gapsLeftByDrafts(leagueYear([finished, upcomingWith(6)], [roster(5), roster(7)]))?.standardGames).toMatchObject({
      gap: 0,
      gapWithDrops: 1,
      publishersToSkip: ['5 open']
    });
  });

  it('ignores publishers without users', () => {
    expect(gapsLeftByDrafts(leagueYear([finished, upcoming], [roster(5), { ...roster(9), userID: undefined }]))).toBeNull();
  });

  it('goes by the drafts before anyone has joined', () => {
    expect(gapsLeftByDrafts(leagueYear([upcomingWith(8, 2)], []))?.standardGames).toMatchObject({ gap: 2, gapWithDrops: 2 });
  });

  it('counts a league with no draft left', () => {
    expect(gapsLeftByDrafts(leagueYear([finished, finished], [roster(1)]))?.standardGames).toMatchObject({ gap: 0, gapWithDrops: 1 });
  });

  it.each([
    ['the drafts left fill every roster', leagueYear([finished, upcoming], [roster(5), roster(5)])],
    ['bids can fill the slots', leagueYear([finished, upcoming], [roster(6)], { enableBids: true })],
    ['a draft is under way', leagueYear([finished, active, upcoming], [roster(9)])],
    ['the year is finished', leagueYear([finished, upcoming], [roster(6)], { yearFinished: true })]
  ])('is nothing when %s', (_reason, year) => {
    expect(gapsLeftByDrafts(year)).toBeNull();
  });
});

describe('picksSkippedByDraft', () => {
  const standardGames = (...publisherNames: string[]) => ({ counterPick: false, publisherNames });
  const counterPicks = (...publisherNames: string[]) => ({ counterPick: true, publisherNames });

  it('names those without a slot for every game, even once nobody is left short', () => {
    expect(picksSkippedByDraft(leagueYear([finished, upcomingWith(7)], [roster(5), roster(7)]))).toEqual([[], [standardGames('5 open')]]);
  });

  it('lets earlier drafts fill the slots first', () => {
    expect(picksSkippedByDraft(leagueYear([finished, upcomingWith(3), upcomingWith(3)], [roster(5), roster(6)]))).toEqual([[], [], [standardGames('5 open')]]);
  });

  it('leaves alone a draft without the kind of game a player is full of', () => {
    expect(picksSkippedByDraft(leagueYear([upcomingWith(3), upcomingWith(0, 1)], [roster(2, 1)]))).toEqual([[standardGames('2 open')], []]);
  });

  it('keeps counter picks apart, so a player short of both is in each', () => {
    expect(picksSkippedByDraft(leagueYear([upcomingWith(3, 1)], [roster(3, 0), roster(2, 0), roster(3, 1)]))).toEqual([[standardGames('2 open'), counterPicks('3 open', '2 open')]]);
  });

  it('applies in a league with bids too', () => {
    expect(picksSkippedByDraft(leagueYear([finished, upcoming], [roster(4)], { enableBids: true }))).toEqual([[], [standardGames('4 open')]]);
  });

  it.each([
    ['publishers without users', leagueYear([upcoming], [{ ...roster(0), userID: undefined }])],
    ['a finished year', leagueYear([upcoming], [roster(0)], { yearFinished: true })]
  ])('ignores %s', (_reason, year) => {
    expect(picksSkippedByDraft(year)).toEqual([[]]);
  });

  it('waits for a draft under way to finish', () => {
    expect(picksSkippedByDraft(leagueYear([active, upcoming], [roster(5), roster(4)]))).toEqual([[], []]);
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
