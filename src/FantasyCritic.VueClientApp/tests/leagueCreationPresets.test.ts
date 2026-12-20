import { describe, expect, it } from 'vitest';
import { buildOneShotDraft, computeSlots, computeSpecialSlots } from '@/utilities/leagueCreationPresets';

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
