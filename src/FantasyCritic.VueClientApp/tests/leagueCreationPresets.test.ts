import { describe, expect, it } from 'vitest';
import { isOneShot } from '@/utilities/editLeagueForm';
import { buildOneShotDraft, computePreset, computeSlots, draftsForSlots, type GameMode } from '@/utilities/leagueCreationPresets';
import { maxStandardGames } from '@/utilities/leagueSettingsValidation';
import { computeSpecialSlots, getMatchingPresets, splitCounterPicksAcrossDrafts, splitGamesAcrossDrafts } from '@/utilities/slotPresets';

describe('computeSlots', () => {
  it('puts regular slots first, then special slots', () => {
    const { standardGameSlots, counterPickSlots } = computeSlots(12, 2, 'Standard');

    expect(standardGameSlots).toHaveLength(12);
    expect(counterPickSlots).toHaveLength(2);

    const specialSlots = computeSpecialSlots(12, 'Standard');
    expect(standardGameSlots.slice(0, 12 - specialSlots.length).every((x) => x.requirements.requiredTags.length === 0)).toBe(true);
    expect(standardGameSlots.slice(12 - specialSlots.length).map((x) => x.requirements.requiredTags)).toEqual(specialSlots.map((x) => x.requiredTags));
  });

  it('gives beginners no tag-restricted slots', () => {
    const { standardGameSlots, counterPickSlots } = computeSlots(7, 1, 'Beginner');

    expect(standardGameSlots).toHaveLength(7);
    expect(counterPickSlots).toHaveLength(1);
    expect(standardGameSlots.every((x) => x.requirements.requiredTags.length === 0)).toBe(true);
  });

  it('creates every slot as new and unnamed', () => {
    const { standardGameSlots, counterPickSlots } = computeSlots(10, 1, 'Advanced');

    expect([...standardGameSlots, ...counterPickSlots].every((x) => x.leagueSlotID === undefined && x.slotName === undefined)).toBe(true);
  });

  it('gives counter pick slots no tags', () => {
    const { counterPickSlots } = computeSlots(10, 3, 'Advanced');

    expect(counterPickSlots).toHaveLength(3);
    expect(counterPickSlots.every((x) => x.requirements.requiredTags.length === 0)).toBe(true);
  });
});

describe('buildOneShotDraft', () => {
  it('has the counter pick order follow the number of counter picks', () => {
    const oneCounterPick = buildOneShotDraft(10, 1);
    expect(oneCounterPick.counterPickDraftOrderMode).toBe('Snake');
    expect(buildOneShotDraft(10, 2, oneCounterPick).counterPickDraftOrderMode).toBe('Linear');
  });

  it('keeps a counter pick order the manager chose', () => {
    const chosen = { ...buildOneShotDraft(10, 2), counterPickDraftOrderMode: 'Snake' };
    expect(buildOneShotDraft(10, 4, chosen).counterPickDraftOrderMode).toBe('Snake');
  });

  it("keeps the draft's name when the roster changes", () => {
    const renamed = { ...buildOneShotDraft(10, 2), name: 'The Big One' };
    expect(buildOneShotDraft(12, 2, renamed).name).toBe('The Big One');
  });
});

describe('computePreset', () => {
  it('has bids on only for a standard league', () => {
    const enableBids = (gameMode: GameMode) => computePreset(gameMode, 'Standard', 6, 2027, 3).settings.enableBids;
    expect([enableBids('Standard'), enableBids('Multi Draft'), enableBids('One Shot')]).toEqual([true, false, false]);
  });

  it('drafts the whole roster in a multi-draft league, since its bids start off', () => {
    for (const experienceLevel of ['Beginner', 'Standard', 'Advanced'] as const) {
      for (const playerCount of [2, 5, 8, 12, 20]) {
        for (const numberOfDrafts of [2, 3, 4, 6, 10]) {
          const { settings, drafts } = computePreset('Multi Draft', experienceLevel, playerCount, 2027, numberOfDrafts);
          expect(settings.enableBids).toBe(false);
          expect(drafts).toHaveLength(numberOfDrafts);
          expect(drafts.reduce((total, draft) => total + draft.gamesToDraft, 0)).toBe(settings.slots.standardGameSlots.length);
          expect(drafts.reduce((total, draft) => total + draft.counterPicksToDraft, 0)).toBe(settings.slots.counterPickSlots.length);
          expect(drafts.every((draft) => draft.gamesToDraft > 0 && draft.counterPicksToDraft <= draft.gamesToDraft)).toBe(true);
        }
      }
    }
  });

  it('ties the slots of a multi-draft league to its drafts, leaving each draft as many open slots as it needs', () => {
    for (const experienceLevel of ['Beginner', 'Standard', 'Advanced'] as const) {
      for (const playerCount of [2, 5, 8, 12, 20]) {
        for (const numberOfDrafts of [2, 3, 4, 6, 10]) {
          const { settings, drafts } = computePreset('Multi Draft', experienceLevel, playerCount, 2027, numberOfDrafts);
          const tied = settings.slots.standardGameSlots.map((slot) => slot.opensStartingWithDraftNumber ?? 1);
          const slotsPerDraft = draftsForSlots(drafts).map(({ draftNumber }) => tied.filter((number) => number === draftNumber).length);
          expect(slotsPerDraft).toEqual(drafts.map((draft) => draft.gamesToDraft));
        }
      }
    }
    const matching = (gameMode: GameMode, experienceLevel: 'Beginner' | 'Standard') => {
      const { settings, drafts } = computePreset(gameMode, experienceLevel, 6, 2027, 3);
      return getMatchingPresets(settings.slots, 2027, drafts.length > 1);
    };
    expect(matching('Multi Draft', 'Standard')).toEqual({ variety: true });
    expect(matching('Multi Draft', 'Beginner')).toEqual({ variety: false });
    expect(matching('Standard', 'Standard')).toEqual({ variety: true });
  });

  it('never has a draft with an even number of counter picks over 2, which the draft settings warn about', () => {
    for (const gameMode of ['Standard', 'Multi Draft', 'One Shot'] as const) {
      for (const experienceLevel of ['Beginner', 'Standard', 'Advanced'] as const) {
        for (let playerCount = 2; playerCount <= 20; playerCount++) {
          for (const numberOfDrafts of gameMode === 'Multi Draft' ? [2, 3, 4, 6, 10] : [1]) {
            const { drafts } = computePreset(gameMode, experienceLevel, playerCount, 2027, numberOfDrafts);
            const unbalanced = drafts.filter((draft) => draft.counterPicksToDraft > 2 && draft.counterPicksToDraft % 2 === 0);
            expect(unbalanced, `${gameMode}, ${experienceLevel}, ${playerCount} players, ${numberOfDrafts} drafts`).toEqual([]);
          }
        }
      }
    }
  });

  it('gives a One Shot league as many counter pick slots as it drafts', () => {
    const { settings, drafts } = computePreset('One Shot', 'Advanced', 2, 2027);
    expect(drafts[0].counterPicksToDraft).toBe(3);
    expect(settings.slots.counterPickSlots).toHaveLength(3);
  });

  it('creates a league that counts as One Shot at every experience level', () => {
    for (const experienceLevel of ['Beginner', 'Standard', 'Advanced'] as const) {
      const { settings, drafts } = computePreset('One Shot', experienceLevel, 6, 2027);
      expect(isOneShot({ leagueYearName: '', leagueYearSettings: settings, firstDraft: drafts[0] }), experienceLevel).toBe(true);
    }
  });

  it('recommends enough games for at least 4 in every draft, and more in the first for a higher experience level', () => {
    const levels = ['Beginner', 'Standard', 'Advanced'] as const;
    const gamesToDraft = (level: (typeof levels)[number], playerCount: number, numberOfDrafts: number) =>
      computePreset('Multi Draft', level, playerCount, 2027, numberOfDrafts).drafts.map((draft) => draft.gamesToDraft);
    const forSixPlayers = (numberOfDrafts: number) => levels.map((level) => gamesToDraft(level, 6, numberOfDrafts));
    expect(forSixPlayers(2)).toEqual([
      [4, 4],
      [6, 6],
      [9, 9]
    ]);
    expect(forSixPlayers(3)).toEqual([
      [4, 4, 4],
      [6, 4, 4],
      [10, 4, 4]
    ]);
    expect(forSixPlayers(4)).toEqual([
      [4, 4, 4, 4],
      [6, 4, 4, 4],
      [10, 4, 4, 4]
    ]);

    for (let numberOfDrafts = 2; numberOfDrafts <= 10; numberOfDrafts++) {
      for (let playerCount = 2; playerCount <= 20; playerCount++) {
        const games = levels.map((level) => gamesToDraft(level, playerCount, numberOfDrafts));
        const totals = games.map((perDraft) => perDraft.reduce((sum, count) => sum + count));
        expect(Math.min(...games.flat())).toBeGreaterThanOrEqual(4);
        expect(totals[0]).toBeLessThan(totals[1]);
        expect(totals[1]).toBeLessThan(totals[2]);
        expect(totals[2]).toBeLessThanOrEqual(maxStandardGames);
      }
    }
  });

  it('leaves the number of games alone in the other game modes', () => {
    expect(computePreset('Standard', 'Standard', 20, 2027, 5).settings.slots.standardGameSlots).toHaveLength(7);
  });
});

describe('splitGamesAcrossDrafts', () => {
  it('takes half in the first draft and spreads the rest, dealing any left over from the first draft on', () => {
    expect(splitGamesAcrossDrafts(11, 3)).toEqual([5, 3, 3]);
    expect(splitGamesAcrossDrafts(10, 3)).toEqual([6, 2, 2]);
    expect(splitGamesAcrossDrafts(12, 4)).toEqual([6, 2, 2, 2]);
    expect(splitGamesAcrossDrafts(10, 4)).toEqual([6, 2, 1, 1]);
    expect(splitGamesAcrossDrafts(15, 4)).toEqual([8, 3, 2, 2]);
  });

  it('takes less than half in the first draft when that gives the later ones 4 each', () => {
    expect(splitGamesAcrossDrafts(12, 3)).toEqual([4, 4, 4]);
    expect(splitGamesAcrossDrafts(14, 3)).toEqual([6, 4, 4]);
    expect(splitGamesAcrossDrafts(16, 4)).toEqual([4, 4, 4, 4]);
    expect(splitGamesAcrossDrafts(18, 4)).toEqual([6, 4, 4, 4]);
    expect(splitGamesAcrossDrafts(22, 4)).toEqual([10, 4, 4, 4]);
    expect(splitGamesAcrossDrafts(24, 4)).toEqual([12, 4, 4, 4]);
  });

  it('never gives a draft more than an earlier one', () => {
    expect(splitGamesAcrossDrafts(10, 2)).toEqual([5, 5]);
    expect(splitGamesAcrossDrafts(11, 2)).toEqual([6, 5]);
    expect(splitGamesAcrossDrafts(1, 2)).toEqual([1, 0]);
    for (let games = 0; games <= 50; games++) {
      for (let numberOfDrafts = 1; numberOfDrafts <= 12; numberOfDrafts++) {
        const split = splitGamesAcrossDrafts(games, numberOfDrafts);
        expect(split).toHaveLength(numberOfDrafts);
        expect(split.reduce((sum, count) => sum + count, 0)).toBe(games);
        expect(split).toEqual(split.toSorted((first, second) => second - first));
      }
    }
  });

  it('puts everything in a single draft', () => {
    expect(splitGamesAcrossDrafts(7, 1)).toEqual([7]);
  });
});

describe('splitCounterPicksAcrossDrafts', () => {
  it('takes half in the first draft, rounded down, and spreads the rest, earlier drafts first', () => {
    expect(splitCounterPicksAcrossDrafts(0, 4)).toEqual([0, 0, 0, 0]);
    expect(splitCounterPicksAcrossDrafts(1, 4)).toEqual([1, 0, 0, 0]);
    expect(splitCounterPicksAcrossDrafts(2, 4)).toEqual([1, 1, 0, 0]);
    expect(splitCounterPicksAcrossDrafts(3, 2)).toEqual([2, 1]);
    expect(splitCounterPicksAcrossDrafts(5, 4)).toEqual([2, 1, 1, 1]);
    expect(splitCounterPicksAcrossDrafts(6, 3)).toEqual([3, 2, 1]);
  });
});
