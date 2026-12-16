import type { LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueSlotViewModel } from '@/api/clients';

export function slotHasRequirements(requirements: LeagueSlotRequirementsViewModel): boolean {
  return requirements.requiredTags.length > 0;
}

export function slotRequestFromViewModel(slot: LeagueSlotViewModel): LeagueSlotRequest {
  return { leagueSlotID: slot.leagueSlotID, slotName: slot.slotName, requirements: { requiredTags: [...slot.requirements.requiredTags] } };
}

export function newSlotRequest(requiredTags: string[] = []): LeagueSlotRequest {
  return { leagueSlotID: undefined, slotName: undefined, requirements: { requiredTags: [...requiredTags] } };
}

// A standard slot as the roster settings edit it. A special slot with no tags chosen yet is still special here, though
// the request can't tell it from a regular slot.
export interface RosterSlotRow {
  key: number;
  slot: LeagueSlotRequest;
  special: boolean;
}

export function rosterRowsFromSlots(slots: LeagueSlotRequest[], nextKey: () => number): RosterSlotRow[] {
  return slots.map((slot) => ({ key: nextKey(), slot, special: slotHasRequirements(slot.requirements) }));
}

function indexAfterLastRegularRow(rows: RosterSlotRow[]): number {
  return rows.findLastIndex((row) => !row.special) + 1;
}

// New regular slots go after the last regular slot, so special slots that sit at the end stay there. Removed slots are
// the last regular ones, then the last special ones.
export function resizeRosterRows(rows: RosterSlotRow[], count: number, nextKey: () => number): RosterSlotRow[] {
  if (count > rows.length) {
    const added = Array.from({ length: count - rows.length }, () => ({ key: nextKey(), slot: newSlotRequest(), special: false }));
    const insertAt = indexAfterLastRegularRow(rows);
    return [...rows.slice(0, insertAt), ...added, ...rows.slice(insertAt)];
  }

  const remaining = [...rows];
  while (remaining.length > count) {
    const lastRegular = remaining.findLastIndex((row) => !row.special);
    remaining.splice(lastRegular >= 0 ? lastRegular : remaining.length - 1, 1);
  }
  return remaining;
}

// A special slot is made from the last regular slot, moved to the end, so the number of games stays the same.
export function addSpecialRosterRow(rows: RosterSlotRow[]): RosterSlotRow[] {
  const lastRegular = rows.findLastIndex((row) => !row.special);
  if (lastRegular < 0) {
    return rows;
  }

  const converted: RosterSlotRow = { ...rows[lastRegular], special: true };
  return [...rows.slice(0, lastRegular), ...rows.slice(lastRegular + 1), converted];
}

// A removed special slot becomes a regular slot, moved to sit after the last regular slot.
export function removeSpecialRosterRow(rows: RosterSlotRow[], key: number): RosterSlotRow[] {
  const index = rows.findIndex((row) => row.key === key);
  if (index < 0 || !rows[index].special) {
    return rows;
  }

  const converted: RosterSlotRow = { ...rows[index], special: false, slot: { ...rows[index].slot, requirements: { requiredTags: [] } } };
  const others = [...rows.slice(0, index), ...rows.slice(index + 1)];
  const insertAt = indexAfterLastRegularRow(others);
  return [...others.slice(0, insertAt), converted, ...others.slice(insertAt)];
}

export function setRosterRowTags(rows: RosterSlotRow[], key: number, requiredTags: string[]): RosterSlotRow[] {
  return rows.map((row) => (row.key === key ? { ...row, slot: { ...row.slot, requirements: { requiredTags: [...requiredTags] } } } : row));
}

export function resizeCounterPickSlots(slots: LeagueSlotRequest[], count: number): LeagueSlotRequest[] {
  if (count <= slots.length) {
    return slots.slice(0, count);
  }

  return [...slots, ...Array.from({ length: count - slots.length }, () => newSlotRequest())];
}
