import type { DraftSettingsRequest, LeagueDraftViewModel, LeagueSlotListsRequest, LeagueSlotRequest, LeagueYearViewModel } from '@/api/clients';
import { getEasternToday } from '@/utilities/easternToday';
import { formatDateLong } from '@/utilities/formatters';
import { newSlotRequest } from '@/utilities/leagueSlots';
import { getDraftNumber } from '@/utilities/slotDrafts';

type DraftToStart = Pick<DraftSettingsRequest, 'scheduledDate' | 'gamesToDraft' | 'counterPicksToDraft'> & { draftNumber?: number; playStarted?: boolean; draftFinished?: boolean };

interface SlotShortage {
  toDraft: number;
  fillable: number;
}

// Why the server won't let a draft start on the day it's held, because of when its slots can be filled.
export interface DraftStartProblem {
  // The scheduled date, or today for a draft that has none or is overdue.
  date: string;
  isScheduled: boolean;
  games?: SlotShortage;
  counterPicks?: SlotShortage;
  // Whether it's already too late for a slot that no one had a chance to fill.
  missesSlots: boolean;
}

// The day a draft really started, which may not be its scheduled date, or undefined if it hasn't.
export function getDateHeld(draft: Pick<LeagueDraftViewModel, 'playStarted' | 'draftStartedTimestamp'>): string | undefined {
  return draft.playStarted ? formatDateLong(draft.draftStartedTimestamp) || '—' : undefined;
}

// A game counts as released on its release day, so the last day for releases is already too late to pick one up.
function isTooLate(slot: LeagueSlotRequest, date: string): boolean {
  return [slot.cannotBeFilledStartingOnDate, slot.requirements.mustBeReleasedBeforeOrOnDate].some((lastDate) => !!lastDate && date >= lastDate);
}

// The slots that each player has filled, by ID.
export function getFilledSlots({ publishers }: Pick<LeagueYearViewModel, 'publishers'>): Set<string>[] {
  return publishers.map((publisher) => new Set(publisher.gameSlots.filter((slot) => slot.publisherGame).map((slot) => slot.leagueSlot.leagueSlotID)));
}

// The most games that any player could draft. The drafts before this one that haven't started are taken to fill the slots
// that close in the meantime first.
function countFillableSlots(slots: LeagueSlotRequest[], filledSlots: Set<string>[], draftNumber: number, date: string, gamesInStartedDrafts: number, gamesInEarlierDrafts: number): number {
  const rosters = filledSlots.length > 0 ? filledSlots : [new Set<string>()];
  const counts = rosters.map((filled) => {
    const openSlots = slots.filter((slot) => !slot.leagueSlotID || !filled.has(slot.leagueSlotID));
    const unlocked = openSlots.filter((slot) => getDraftNumber(slot) <= draftNumber);
    const closed = unlocked.filter((slot) => isTooLate(slot, date)).length;
    const usable = unlocked.filter((slot) => !isTooLate(slot, date) && !(slot.canBeFilledStartingOnDate && date < slot.canBeFilledStartingOnDate)).length;
    return {
      fillable: Math.max(0, Math.min(usable, usable + closed - gamesInEarlierDrafts)),
      // Games picked up between drafts never stop a draft that someone can still pick in, so the slots they took still count.
      pickedUp: Math.max(0, slots.length - gamesInStartedDrafts - openSlots.length)
    };
  });
  return counts.some(({ fillable }) => fillable > 0) ? Math.max(...counts.map(({ fillable, pickedUp }) => fillable + pickedUp)) : 0;
}

// What would stop each draft, by the rules of DraftFunctions.GetStartDraftResult. A later draft without a date could be held at
// any time, so it isn't checked. Having too few slots altogether isn't about dates or drafts, and is left to other messages.
export function getDraftStartProblems(slots: LeagueSlotListsRequest, drafts: DraftToStart[], filledSlots: Set<string>[] = []): (DraftStartProblem | null)[] {
  // A draft that is under way is still filling the slots.
  if (drafts.some((draft) => draft.playStarted && !draft.draftFinished)) {
    return drafts.map(() => null);
  }

  const today = getEasternToday();

  return drafts.map((draft, index) => {
    if (draft.playStarted || (!draft.scheduledDate && index > 0)) {
      return null;
    }
    const date = draft.scheduledDate && draft.scheduledDate > today ? draft.scheduledDate : today;
    // Deleting a draft doesn't renumber the later ones. The drafts of a league that doesn't exist yet have no numbers.
    const draftNumber = draft.draftNumber ?? index + 1;

    const getShortage = (list: LeagueSlotRequest[], getCount: (draft: DraftToStart) => number): SlotShortage | undefined => {
      const sumEarlier = (started: boolean) => drafts.slice(0, index).reduce((sum, earlier) => (!!earlier.playStarted === started ? sum + getCount(earlier) : sum), 0);
      const toDraft = getCount(draft);
      const count = (someSlots: LeagueSlotRequest[]) => countFillableSlots(someSlots, filledSlots, draftNumber, date, sumEarlier(true), sumEarlier(false));
      const fillable = count(list);
      const fillableAtAnyTime = count(list.map(({ leagueSlotID }) => ({ ...newSlotRequest(), leagueSlotID })));
      return toDraft > fillable && toDraft <= fillableAtAnyTime ? { toDraft, fillable } : undefined;
    };
    const games = getShortage(slots.standardGameSlots, (x) => x.gamesToDraft);
    const counterPicks = getShortage(slots.counterPickSlots, (x) => x.counterPicksToDraft);
    // The first draft is the first chance to fill every slot, and a later one only for its own.
    const missesSlots = [...slots.standardGameSlots, ...slots.counterPickSlots].some((slot) => (index === 0 || getDraftNumber(slot) === draftNumber) && isTooLate(slot, date));
    return games || counterPicks || missesSlots ? { date, isScheduled: !!draft.scheduledDate, games, counterPicks, missesSlots } : null;
  });
}
