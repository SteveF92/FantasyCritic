import { describe, expect, it } from 'vitest';
import { computeSlots, computeSpecialSlots } from '@/utilities/leagueCreationPresets';

describe('computeSlots', () => {
  it('puts regular slots first, then special slots, then counter picks', () => {
    const slots = computeSlots(12, 2, 'Standard');
    const standardSlots = slots.filter((x) => !x.counterPick);
    const counterPickSlots = slots.filter((x) => x.counterPick);

    expect(slots).toHaveLength(14);
    expect(standardSlots).toHaveLength(12);
    expect(counterPickSlots).toHaveLength(2);
    expect(slots.slice(12).every((x) => x.counterPick)).toBe(true);

    const specialSlots = computeSpecialSlots(12, 'Standard');
    expect(standardSlots.slice(0, 12 - specialSlots.length).every((x) => x.requirements.requiredTags.length === 0)).toBe(true);
    expect(standardSlots.slice(12 - specialSlots.length).map((x) => x.requirements.requiredTags)).toEqual(specialSlots.map((x) => x.requiredTags));
  });

  it('gives beginners no tag-restricted slots', () => {
    const slots = computeSlots(7, 1, 'Beginner');
    expect(slots).toHaveLength(8);
    expect(slots.every((x) => x.requirements.requiredTags.length === 0)).toBe(true);
  });

  it('creates every slot as new and unnamed', () => {
    const slots = computeSlots(10, 1, 'Advanced');
    expect(slots.every((x) => x.leagueSlotID === undefined && x.slotName === undefined)).toBe(true);
  });

  it('gives no counter pick slots no tags', () => {
    const slots = computeSlots(10, 3, 'Advanced');
    expect(slots.filter((x) => x.counterPick).every((x) => x.requirements.requiredTags.length === 0)).toBe(true);
  });
});
