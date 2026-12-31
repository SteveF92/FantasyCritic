import { describe, expect, it } from 'vitest';
import { buildOneShotDraft, computePreset, computeSlots, draftsForSlots, type GameMode } from '@/utilities/leagueCreationPresets';
import { computeSpecialSlots, getMatchingPresets, splitAcrossDrafts } from '@/utilities/slotPresets';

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
          expect(drafts.length).toBeLessThanOrEqual(numberOfDrafts);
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
          const laterTags = settings.slots.standardGameSlots.filter((slot) => slot.opensStartingWithDraftNumber).flatMap((slot) => slot.requirements.requiredTags);
          expect(laterTags.every((tag) => tag === 'NewGamingFranchise')).toBe(true);
        }
      }
    }
    const matching = (gameMode: GameMode, experienceLevel: 'Beginner' | 'Standard') => {
      const { settings, drafts } = computePreset(gameMode, experienceLevel, 6, 2027, 3);
      return getMatchingPresets(settings.slots, 2027, drafts.length);
    };
    expect(matching('Multi Draft', 'Standard')).toEqual(['Tags', 'Draft']);
    expect(matching('Multi Draft', 'Beginner')).toEqual(['Draft']);
    expect(matching('Standard', 'Standard')).toEqual(['Tags']);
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

  it('holds the number of drafts asked for when the roster allows it', () => {
    const { drafts } = computePreset('Multi Draft', 'Standard', 8, 2027, 3);
    expect(drafts.map((draft) => draft.gamesToDraft)).toEqual([5, 3, 2]);
    expect(drafts.map((draft) => draft.counterPicksToDraft)).toEqual([1, 0, 0]);
  });
});

describe('splitAcrossDrafts', () => {
  it('takes half in the first draft, rounded down, and spreads the rest, earlier drafts first', () => {
    expect(splitAcrossDrafts(10, 2)).toEqual([5, 5]);
    expect(splitAcrossDrafts(11, 2)).toEqual([6, 5]);
    expect(splitAcrossDrafts(12, 3)).toEqual([6, 3, 3]);
    expect(splitAcrossDrafts(11, 3)).toEqual([5, 3, 3]);
    expect(splitAcrossDrafts(11, 4)).toEqual([5, 2, 2, 2]);
  });

  it('never gives a draft more than an earlier one', () => {
    expect(splitAcrossDrafts(0, 4)).toEqual([0, 0, 0, 0]);
    expect(splitAcrossDrafts(1, 4)).toEqual([1, 0, 0, 0]);
    expect(splitAcrossDrafts(2, 4)).toEqual([1, 1, 0, 0]);
    expect(splitAcrossDrafts(3, 4)).toEqual([1, 1, 1, 0]);
    expect(splitAcrossDrafts(4, 4)).toEqual([2, 1, 1, 0]);
    expect(splitAcrossDrafts(5, 4)).toEqual([2, 1, 1, 1]);
    expect(splitAcrossDrafts(6, 4)).toEqual([3, 1, 1, 1]);
  });

  it('puts everything in a single draft', () => {
    expect(splitAcrossDrafts(7, 1)).toEqual([7]);
  });
});
