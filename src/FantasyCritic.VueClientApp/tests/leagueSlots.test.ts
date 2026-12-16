import { describe, expect, it } from 'vitest';

import type { LeagueSlotRequest } from '@/api/clients';
import { addSpecialRosterRow, removeSpecialRosterRow, resizeCounterPickSlots, resizeRosterRows, rosterRowsFromSlots, setRosterRowTags, type RosterSlotRow } from '@/utilities/leagueSlots';

function slot(id: string, requiredTags: string[] = []): LeagueSlotRequest {
  return { leagueSlotID: id, slotName: undefined, requirements: { requiredTags } };
}

function keys(): () => number {
  let key = 0;
  return () => ++key;
}

function describeRows(rows: RosterSlotRow[]): string[] {
  return rows.map((row) => `${row.slot.leagueSlotID ?? 'new'}${row.special ? '*' : ''}`);
}

describe('rosterRowsFromSlots', () => {
  it('marks the slots with required tags as special', () => {
    const rows = rosterRowsFromSlots([slot('a'), slot('b', ['Remake']), slot('c')], keys());
    expect(describeRows(rows)).toEqual(['a', 'b*', 'c']);
  });
});

describe('resizeRosterRows', () => {
  const nextKey = keys();
  const rows = rosterRowsFromSlots([slot('a'), slot('b'), slot('c', ['Remake']), slot('d', ['ExpansionPack'])], nextKey);

  it('adds new slots after the last regular slot', () => {
    expect(describeRows(resizeRosterRows(rows, 6, nextKey))).toEqual(['a', 'b', 'new', 'new', 'c*', 'd*']);
  });

  it('adds new slots at the start when every slot is special', () => {
    const allSpecial = rosterRowsFromSlots([slot('c', ['Remake'])], nextKey);
    expect(describeRows(resizeRosterRows(allSpecial, 2, nextKey))).toEqual(['new', 'c*']);
  });

  it('removes the last regular slots first', () => {
    expect(describeRows(resizeRosterRows(rows, 3, nextKey))).toEqual(['a', 'c*', 'd*']);
  });

  it('removes the last special slots once no regular slot is left', () => {
    expect(describeRows(resizeRosterRows(rows, 1, nextKey))).toEqual(['c*']);
  });

  it('keeps every slot, and its ID, when the count is unchanged', () => {
    expect(resizeRosterRows(rows, 4, nextKey)).toEqual(rows);
  });
});

describe('special slots', () => {
  const nextKey = keys();
  const rows = rosterRowsFromSlots([slot('a'), slot('b'), slot('c', ['Remake'])], nextKey);

  it('makes the last regular slot special and moves it to the end', () => {
    expect(describeRows(addSpecialRosterRow(rows))).toEqual(['a', 'c*', 'b*']);
  });

  it('adds nothing when every slot is special', () => {
    const allSpecial = rosterRowsFromSlots([slot('c', ['Remake'])], nextKey);
    expect(addSpecialRosterRow(allSpecial)).toBe(allSpecial);
  });

  it('makes a removed special slot regular, clears its tags, and moves it after the last regular slot', () => {
    const withTwoSpecial = rosterRowsFromSlots([slot('a'), slot('c', ['Remake']), slot('d', ['ExpansionPack'])], nextKey);
    const removed = removeSpecialRosterRow(withTwoSpecial, withTwoSpecial[2].key);
    expect(describeRows(removed)).toEqual(['a', 'd', 'c*']);
    expect(removed[1].slot.requirements.requiredTags).toEqual([]);
  });

  it('sets the tags of one slot', () => {
    const updated = setRosterRowTags(rows, rows[2].key, ['Remaster']);
    expect(updated.map((row) => row.slot.requirements.requiredTags)).toEqual([[], [], ['Remaster']]);
  });
});

describe('resizeCounterPickSlots', () => {
  it('adds new slots at the end and removes from the end', () => {
    const slots = [slot('x'), slot('y')];
    expect(resizeCounterPickSlots(slots, 3).map((x) => x.leagueSlotID)).toEqual(['x', 'y', undefined]);
    expect(resizeCounterPickSlots(slots, 1).map((x) => x.leagueSlotID)).toEqual(['x']);
  });
});
