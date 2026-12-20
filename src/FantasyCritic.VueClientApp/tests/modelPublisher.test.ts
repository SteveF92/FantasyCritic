import { describe, expect, it } from 'vitest';
import { computePreset } from '@/utilities/leagueCreationPresets';
import { buildModelPublisher } from '@/utilities/modelPublisher';

describe('buildModelPublisher', () => {
  it('has a slot for each standard game and counter pick, standard games first', () => {
    const { settings } = computePreset('Standard', 'Standard', 8, 2027);
    const { publisher } = buildModelPublisher(settings, 'Publisher', 'Player');

    const standardCount = settings.slots.standardGameSlots.length;
    const counterPickCount = settings.slots.counterPickSlots.length;
    expect(publisher.gameSlots).toHaveLength(standardCount + counterPickCount);
    expect(publisher.gameSlots.slice(0, standardCount).every((x) => !x.leagueSlot.counterPick)).toBe(true);
    expect(publisher.gameSlots.slice(standardCount).every((x) => x.leagueSlot.counterPick)).toBe(true);
    expect(new Set(publisher.gameSlots.map((x) => x.leagueSlot.leagueSlotID)).size).toBe(publisher.gameSlots.length);
  });

  it('counts unlimited drops as -1', () => {
    const { settings } = computePreset('Standard', 'Standard', 8, 2027);
    const { publisher, leagueYear } = buildModelPublisher({ ...settings, willReleaseDroppableGames: 2, unlimitedWillNotReleaseDroppableGames: true }, 'Publisher', 'Player');

    expect(publisher.willReleaseDroppableGames).toBe(2);
    expect(publisher.willNotReleaseDroppableGames).toBe(-1);
    expect(leagueYear.settings.willNotReleaseDroppableGames).toBe(-1);
  });

  it('has special slots only when a standard slot has tags', () => {
    const beginner = computePreset('Standard', 'Beginner', 8, 2027).settings;
    const standard = computePreset('Standard', 'Standard', 8, 2027).settings;

    expect(buildModelPublisher(beginner, 'Publisher', 'Player').leagueYear.settings.hasSpecialSlots).toBe(false);
    expect(buildModelPublisher(standard, 'Publisher', 'Player').leagueYear.settings.hasSpecialSlots).toBe(true);
  });
});
