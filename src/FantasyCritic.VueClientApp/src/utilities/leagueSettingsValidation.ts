import type { DraftSettingsRequest, LeagueSlotListsRequest, LeagueYearSettingsRequest } from '@/api/clients';
import type { GameMode } from '@/utilities/leagueCreationPresets';

export const maxStandardGames = 50;
const maxCounterPicks = 50;

type SettingsToCheck = Pick<LeagueYearSettingsRequest, 'slots' | 'enableBids' | 'bidsOnlyBeforeNextScheduledDraft'>;
type DraftGames = Pick<DraftSettingsRequest, 'gamesToDraft'> & { playStarted?: boolean };
type DraftToCheck = DraftGames & Pick<DraftSettingsRequest, 'scheduledDate'>;

export function counterPicksLimit(standardGames: number): number {
  if (!Number.isInteger(standardGames) || standardGames < 0) {
    return maxCounterPicks;
  }

  return Math.min(maxCounterPicks, standardGames);
}

export function counterPicksToDraftLimit(draft: Pick<DraftSettingsRequest, 'gamesToDraft' | 'counterPicksMustBeFromThisDraft'>): number {
  if (!draft.counterPicksMustBeFromThisDraft || !Number.isInteger(draft.gamesToDraft) || draft.gamesToDraft < 0) {
    return maxCounterPicks;
  }

  return Math.min(maxCounterPicks, draft.gamesToDraft);
}

export function emptyDraftProblem(draft: { name: string; gamesToDraft: number; counterPicksToDraft: number }): string | null {
  if (draft.gamesToDraft !== 0 || draft.counterPicksToDraft !== 0) {
    return null;
  }

  return `Draft '${draft.name.trim()}': must draft at least one game.`;
}

export function hasTooManyCounterPicks(draft: Pick<DraftSettingsRequest, 'gamesToDraft' | 'counterPicksToDraft' | 'counterPicksMustBeFromThisDraft'>): boolean {
  return draft.counterPicksMustBeFromThisDraft && draft.counterPicksToDraft > draft.gamesToDraft;
}

export function totalGamesToDraft(drafts: DraftGames[]): number {
  return drafts.reduce((sum, draft) => sum + (draft.gamesToDraft || 0), 0);
}

// As the server decides whether a draft can start: drafts can add up to more than the roster when they replace dropped
// games, so long as someone has the open slots for the ones left.
export function tooManyGamesToDraft(drafts: DraftGames[], standardGames: number, openSlots = 0): boolean {
  const gamesLeftToDraft = totalGamesToDraft(drafts.filter((draft) => !draft.playStarted));
  return totalGamesToDraft(drafts) > standardGames && gamesLeftToDraft > openSlots;
}

// A draft with more games or counter picks than slots that are open by then, which the server won't start.
export interface SlotShortage {
  draftNumber: number;
  counterPick: boolean;
  toDraft: number;
  openSlots: number;
}

type DraftCounts = Pick<DraftSettingsRequest, 'gamesToDraft' | 'counterPicksToDraft'>;

// For a league that hasn't drafted yet, so every slot is empty. The drafts before one are taken to fill their slots first.
export function findSlotShortages(slots: LeagueSlotListsRequest, drafts: DraftCounts[]): SlotShortage[] {
  return [false, true].flatMap((counterPick) => {
    const slotList = counterPick ? slots.counterPickSlots : slots.standardGameSlots;
    // Then the drafts themselves don't fit the roster, however its slots are divided.
    if (!counterPick && totalGamesToDraft(drafts) > slotList.length) {
      return [];
    }

    let filledSlots = 0;
    return drafts.flatMap((draft, index) => {
      const draftNumber = index + 1;
      const toDraft = (counterPick ? draft.counterPicksToDraft : draft.gamesToDraft) || 0;
      const openSlots = slotList.filter((slot) => (slot.opensStartingWithDraftNumber ?? 1) <= draftNumber).length - filledSlots;
      filledSlots += Math.min(toDraft, openSlots);
      return toDraft > openSlots ? [{ draftNumber, counterPick, toDraft, openSlots }] : [];
    });
  });
}

export function bidsStopAtNextDraft(settings: Pick<SettingsToCheck, 'enableBids' | 'bidsOnlyBeforeNextScheduledDraft'>): boolean {
  return settings.enableBids && settings.bidsOnlyBeforeNextScheduledDraft;
}

export function draftDatesProblem(settings: SettingsToCheck, gameMode: GameMode, drafts: DraftToCheck[]): string | null {
  if (gameMode !== 'Multi Draft' || !bidsStopAtNextDraft(settings) || drafts.slice(1).every((draft) => draft.scheduledDate)) {
    return null;
  }

  return "'Only allow bids before next scheduled draft' is enabled — all drafts after the first must have a scheduled date.";
}

export function draftSettingsProblems(settings: SettingsToCheck, gameMode: GameMode, drafts: DraftToCheck[], openSlots = 0): string[] {
  const problems: string[] = [];

  if (drafts.length === 0) {
    problems.push('At least one draft is required.');
  } else if (gameMode === 'Multi Draft' && drafts.length < 2) {
    problems.push('Multi Draft Leagues need to have at least 2 drafts.');
  }

  if (tooManyGamesToDraft(drafts, settings.slots.standardGameSlots.length, openSlots)) {
    problems.push(`Total games to draft across all drafts (${totalGamesToDraft(drafts)}) cannot exceed standard games (${settings.slots.standardGameSlots.length}).`);
  }

  const datesProblem = draftDatesProblem(settings, gameMode, drafts);
  if (datesProblem) {
    problems.push(datesProblem);
  }

  return problems;
}
