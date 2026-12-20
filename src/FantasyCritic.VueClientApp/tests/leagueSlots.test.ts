import { describe, expect, it } from 'vitest';

import type { LeagueSlotRequest } from '@/api/clients';
import { resizeSlots } from '@/utilities/leagueSlots';

function slot(id: string, requiredTags: string[] = [], slotName?: string): LeagueSlotRequest {
  return { leagueSlotID: id, slotName, requirements: { requiredTags } };
}

function resizedIDs(slots: LeagueSlotRequest[], count: number): string[] {
  return resizeSlots(slots, count).map((x) => x.leagueSlotID ?? 'new');
}

describe('resizeSlots', () => {
  const slots = [slot('a'), slot('b'), slot('c', ['Remake']), slot('d', ['ExpansionPack'])];

  it('adds new slots after the last slot without requirements', () => {
    expect(resizedIDs(slots, 6)).toEqual(['a', 'b', 'new', 'new', 'c', 'd']);
  });

  it('adds new slots at the start when every slot has requirements', () => {
    expect(resizedIDs([slot('c', ['Remake'])], 2)).toEqual(['new', 'c']);
  });

  it('adds new slots to an empty list', () => {
    expect(resizedIDs([], 2)).toEqual(['new', 'new']);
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

  it('keeps every slot when the count is unchanged', () => {
    expect(resizeSlots(slots, 4)).toEqual(slots);
  });
});
