import type { LeagueSlotRequest } from '@/api/clients';

// While a league is created, a slot can also be left for pickups. The server knows it only as one with no draft.
export const pickupDraftNumber = 0;

// Nothing waits for the first draft, so its slots aren't tied to it.
export function getDraftNumber(slot: Pick<LeagueSlotRequest, 'opensStartingWithDraftNumber'>): number {
  return slot.opensStartingWithDraftNumber ?? 1;
}

export function setDraftNumber(slot: LeagueSlotRequest, draftNumber: number): LeagueSlotRequest {
  return getDraftNumber(slot) === draftNumber ? slot : { ...slot, opensStartingWithDraftNumber: draftNumber === 1 ? undefined : draftNumber };
}

// Any slots left for pickups go last.
export function sortByDraft(slots: LeagueSlotRequest[]): LeagueSlotRequest[] {
  const position = (slot: LeagueSlotRequest) => (getDraftNumber(slot) === pickupDraftNumber ? Number.MAX_SAFE_INTEGER : getDraftNumber(slot));
  return slots.toSorted((first, second) => position(first) - position(second));
}

// A slot can't have both a draft and opening or closing dates.
export function canWaitForDraft(slot: LeagueSlotRequest): boolean {
  return !slot.canBeFilledStartingOnDate && !slot.cannotBeFilledStartingOnDate;
}

export function countSlotsPerDraft(slots: LeagueSlotRequest[], numberOfDrafts: number): number[] {
  return Array.from({ length: numberOfDrafts }, (_draft, index) => slots.filter((slot) => getDraftNumber(slot) === index + 1).length);
}

// Gives the slots to the drafts in order, and any that are left over to pickups. The numbers may still be being typed, and
// may not add up to the roster.
export function divideAcrossDrafts(slots: LeagueSlotRequest[], slotsPerDraft: number[]): LeagueSlotRequest[] {
  const draftNumbers = slotsPerDraft.flatMap((count, index) => Array.from({ length: Math.min(Math.max(0, Math.trunc(count || 0)), slots.length) }, () => index + 1));
  return slots.map((slot, index) => {
    const draftNumber = draftNumbers[index] ?? pickupDraftNumber;
    return setDraftNumber(slot, draftNumber > 1 && !canWaitForDraft(slot) ? 1 : draftNumber);
  });
}
