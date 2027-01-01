import { beforeEach, describe, expect, it } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

import type { BasicDataViewModel } from '@/api/clients';
import { useInterLeagueStore } from '@/store/interLeagueStore';
import { computePreset, computeSlots } from '@/utilities/leagueCreationPresets';
import { getEmptySlotStatus } from '@/utilities/leagueSlots';
import { buildModelPublisher, countRosterSplit, type ModelPublisher } from '@/utilities/modelPublisher';
import { slotRequest } from './slotRequest';

const tags = { NewGamingFranchise: 'New Gaming Franchise', ExpansionPack: 'Expansion Pack', Remake: 'Remake' };

beforeEach(() => {
  setActivePinia(createPinia());
  const masterGameTags = Object.entries(tags).map(([name, readableName]) => ({ name, readableName }));
  useInterLeagueStore().basicData = { masterGameTags } as unknown as BasicDataViewModel;
});

function slotNames({ publisher, lines }: ModelPublisher, counterPick: boolean): string[] {
  return publisher.gameSlots.filter((slot) => slot.leagueSlot.counterPick === counterPick).map((slot) => lines[slot.leagueSlot.leagueSlotID].gameName);
}

describe('buildModelPublisher', () => {
  it('has a slot for each standard game and counter pick, standard games first', () => {
    const { settings, drafts } = computePreset('Standard', 'Standard', 8, 2027);
    const { publisher } = buildModelPublisher(settings, drafts, 'Publisher', 'Player');

    const standardCount = settings.slots.standardGameSlots.length;
    const counterPickCount = settings.slots.counterPickSlots.length;
    expect(publisher.gameSlots).toHaveLength(standardCount + counterPickCount);
    expect(publisher.gameSlots.slice(0, standardCount).every((x) => !x.leagueSlot.counterPick)).toBe(true);
    expect(publisher.gameSlots.slice(standardCount).every((x) => x.leagueSlot.counterPick)).toBe(true);
    expect(new Set(publisher.gameSlots.map((x) => x.leagueSlot.leagueSlotID)).size).toBe(publisher.gameSlots.length);
  });

  it('counts unlimited drops as -1', () => {
    const { settings, drafts } = computePreset('Standard', 'Standard', 8, 2027);
    const { publisher, leagueYear } = buildModelPublisher({ ...settings, willReleaseDroppableGames: 2, unlimitedWillNotReleaseDroppableGames: true }, drafts, 'Publisher', 'Player');

    expect(publisher.willReleaseDroppableGames).toBe(2);
    expect(publisher.willNotReleaseDroppableGames).toBe(-1);
    expect(leagueYear.settings.willNotReleaseDroppableGames).toBe(-1);
  });

  it('has special slots only when a standard slot has tags', () => {
    const beginner = computePreset('Standard', 'Beginner', 8, 2027);
    const standard = computePreset('Standard', 'Standard', 8, 2027);

    expect(buildModelPublisher(beginner.settings, beginner.drafts, 'Publisher', 'Player').leagueYear.settings.hasSpecialSlots).toBe(false);
    expect(buildModelPublisher(standard.settings, standard.drafts, 'Publisher', 'Player').leagueYear.settings.hasSpecialSlots).toBe(true);
  });

  it.each([{ usesCustomScores: true }, { requirements: { requiredTags: [], bannedTags: ['Port'] } }])('has special slots when one has %o', (slotSettings) => {
    const { settings, drafts } = computePreset('Standard', 'Beginner', 8, 2027);
    const standardGameSlots = settings.slots.standardGameSlots.with(0, { ...settings.slots.standardGameSlots[0], ...slotSettings });
    const withSpecialSlot = { ...settings, slots: { ...settings.slots, standardGameSlots } };
    expect(buildModelPublisher(withSpecialSlot, drafts, 'Publisher', 'Player').leagueYear.settings.hasSpecialSlots).toBe(true);
  });

  it('names the drafted slots, then the pickups, and warns only on pickup counter picks', () => {
    const { settings, drafts } = computePreset('Standard', 'Beginner', 8, 2027);
    const counterPickSlots = [...settings.slots.counterPickSlots, ...settings.slots.counterPickSlots];
    const withPickups = { ...settings, slots: { ...settings.slots, counterPickSlots } };
    const twoDrafted = [{ ...drafts[0], gamesToDraft: 2, counterPicksToDraft: 1 }];
    const { publisher, lines } = buildModelPublisher(withPickups, twoDrafted, 'Publisher', 'Player');

    const names = publisher.gameSlots.map((slot) => lines[slot.leagueSlot.leagueSlotID].gameName);
    const standardCount = settings.slots.standardGameSlots.length;
    expect(names.slice(0, 3)).toEqual(['Drafted Game 1', 'Drafted Game 2', 'Pickup Game 1']);
    expect(names[standardCount - 1]).toBe(`Pickup Game ${standardCount - 2}`);
    expect(names.slice(standardCount)).toEqual(['Drafted Counter Pick 1', 'Pickup Counter Pick 1']);

    const warnings = publisher.gameSlots.map((slot) => lines[slot.leagueSlot.leagueSlotID].showCounterPickWarning);
    expect(warnings.filter((x) => x)).toHaveLength(1);
    expect(warnings.at(-1)).toBe(true);
  });

  it('uses the names of the slot editor when any slot is customized, still warning on pickup counter picks', () => {
    const { settings, drafts } = computePreset('Standard', 'Beginner', 8, 2027);
    const standardGameSlots = [slotRequest(), slotRequest({}, { requiredTags: ['Remake'] }), slotRequest({ slotName: 'Early Bird' }), slotRequest()];
    const slots = { standardGameSlots, counterPickSlots: [slotRequest(), slotRequest()] };
    const model = buildModelPublisher({ ...settings, slots }, [{ ...drafts[0], gamesToDraft: 2, counterPicksToDraft: 1 }], 'Publisher', 'Player');

    expect(slotNames(model, false)).toEqual(['Regular Game 1', 'Remake 1', 'Early Bird', 'Regular Game 3']);
    expect(slotNames(model, true)).toEqual(['Counter Pick 1', 'Counter Pick 2']);
    expect(Object.values(model.lines).map((line) => line.showCounterPickWarning)).toEqual([false, false, false, false, false, true]);
  });
});

describe('slots tied to a draft', () => {
  it('are locked until that draft', () => {
    const { settings, drafts } = computePreset('Multi Draft', 'Beginner', 8, 2027);
    const { standardGameSlots, counterPickSlots } = computeSlots(8, 1, 'Beginner');
    const lastIndex = standardGameSlots.length - 1;
    const tied = standardGameSlots.with(lastIndex, { ...standardGameSlots[lastIndex], opensStartingWithDraftNumber: 2 });
    const named = drafts.with(1, { ...drafts[1], name: 'Summer Draft', scheduledDate: '2027-06-15', gamesToDraft: 1 });
    const { publisher, leagueYear } = buildModelPublisher({ ...settings, slots: { standardGameSlots: tied, counterPickSlots } }, named, 'Publisher', 'Player');

    const statuses = publisher.gameSlots.map((slot) => getEmptySlotStatus(slot, leagueYear.drafts));
    expect(statuses[lastIndex]).toMatchObject({ state: 'Locked', draft: { name: 'Summer Draft', draftNumber: 2, scheduledDate: '2027-06-15' } });
    expect(statuses.filter((status) => status)).toHaveLength(1);
    expect(leagueYear.settings.hasSpecialSlots).toBe(false);
  });
});

describe('slots for the first draft', () => {
  const linesForFirstDraft = (model: ModelPublisher) => model.publisher.gameSlots.map((slot) => model.lines[slot.leagueSlot.leagueSlotID].isForFirstDraft);

  it('are the first ones, up to what it drafts, of the games and of the counter picks', () => {
    const { settings, drafts } = computePreset('Multi Draft', 'Beginner', 8, 2027);
    const slots = { standardGameSlots: [slotRequest(), slotRequest(), slotRequest()], counterPickSlots: [slotRequest(), slotRequest()] };
    const counted = [
      { ...drafts[0], gamesToDraft: 2, counterPicksToDraft: 1 },
      { ...drafts[1], gamesToDraft: 1, counterPicksToDraft: 1 }
    ];
    expect(linesForFirstDraft(buildModelPublisher({ ...settings, slots }, counted, 'Publisher', 'Player'))).toEqual([true, true, false, true, false]);
  });

  it.each(['Standard', 'One Shot'] as const)('are not pointed out in a %s league', (gameMode) => {
    const { settings, drafts } = computePreset(gameMode, 'Beginner', 8, 2027);
    expect(linesForFirstDraft(buildModelPublisher(settings, drafts, 'Publisher', 'Player'))).not.toContain(true);
  });
});

describe('one shot lines', () => {
  it('use the names of the slot editor, since nothing is picked up', () => {
    const { settings, drafts } = computePreset('One Shot', 'Beginner', 8, 2027);
    const model = buildModelPublisher(settings, drafts, 'Publisher', 'Player');

    expect(slotNames(model, false)).toEqual(settings.slots.standardGameSlots.map((_slot, index) => `Regular Game ${index + 1}`));
    expect(slotNames(model, true)).toEqual(settings.slots.counterPickSlots.map((_slot, index) => `Counter Pick ${index + 1}`));
    expect(Object.values(model.lines).some((line) => line.showCounterPickWarning)).toBe(false);
  });
});

describe('countRosterSplit', () => {
  it('splits the roster between the drafts and pickups', () => {
    const { settings, drafts } = computePreset('Multi Draft', 'Standard', 8, 2027);
    const split = countRosterSplit(settings, drafts);
    const drafted = drafts.reduce((total, draft) => total + draft.gamesToDraft, 0);

    expect(split.draftedGames).toBe(drafted);
    expect(split.pickupGames).toBe(settings.slots.standardGameSlots.length - drafted);
    expect(split.draftedCounterPicks + split.pickupCounterPicks).toBe(settings.slots.counterPickSlots.length);
  });

  it('never counts more drafted than the roster holds, or a blank count', () => {
    const { settings, drafts } = computePreset('Standard', 'Standard', 8, 2027);
    const overDrafted = [{ ...drafts[0], gamesToDraft: 99, counterPicksToDraft: Number.NaN }];
    const split = countRosterSplit(settings, overDrafted);

    expect(split.draftedGames).toBe(settings.slots.standardGameSlots.length);
    expect(split.pickupGames).toBe(0);
    expect(split.draftedCounterPicks).toBe(0);
  });
});
