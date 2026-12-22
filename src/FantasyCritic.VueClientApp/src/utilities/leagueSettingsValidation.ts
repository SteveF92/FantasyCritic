import type { DraftSettingsRequest, LeagueYearSettingsRequest } from '@/api/clients';
import type { GameMode } from '@/utilities/leagueCreationPresets';

const maxCounterPicks = 50;

type SettingsToCheck = Pick<LeagueYearSettingsRequest, 'slots' | 'enableBids' | 'bidsOnlyBeforeNextScheduledDraft'>;
type DraftToCheck = Pick<DraftSettingsRequest, 'gamesToDraft' | 'scheduledDate'>;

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

export function additionalCounterPicksLimit(league: { standardGames: number; counterPicks: number }, additionalStandardGames: number): number {
  const addedStandardGames = Number.isInteger(additionalStandardGames) && additionalStandardGames > 0 ? additionalStandardGames : 0;
  return Math.max(0, counterPicksLimit(league.standardGames + addedStandardGames) - league.counterPicks);
}

export function emptyDraftProblem(draft: { name: string; gamesToDraft: number; counterPicksToDraft: number }): string | null {
  if (draft.gamesToDraft !== 0 || draft.counterPicksToDraft !== 0) {
    return null;
  }

  return `Draft '${draft.name.trim()}': must draft at least one game.`;
}

export function totalGamesToDraft(drafts: Pick<DraftSettingsRequest, 'gamesToDraft'>[]): number {
  return drafts.reduce((sum, draft) => sum + (draft.gamesToDraft || 0), 0);
}

export function tooManyGamesToDraftWarning(drafts: Pick<DraftSettingsRequest, 'gamesToDraft'>[], standardGames: number): string | null {
  const total = totalGamesToDraft(drafts);
  return total > standardGames ? `Total games to draft across all drafts (${total}) exceeds the total number of games (${standardGames}). Please adjust the numbers below.` : null;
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

export function draftSettingsProblems(settings: SettingsToCheck, gameMode: GameMode, drafts: DraftToCheck[]): string[] {
  const problems: string[] = [];

  if (drafts.length === 0) {
    problems.push('At least one draft is required.');
  } else if (gameMode === 'Multi Draft' && drafts.length < 2) {
    problems.push('Multi Draft Leagues need to have at least 2 drafts.');
  }

  const total = totalGamesToDraft(drafts);
  if (total > settings.slots.standardGameSlots.length) {
    problems.push(`Total games to draft across all drafts (${total}) cannot exceed standard games (${settings.slots.standardGameSlots.length}).`);
  }

  const datesProblem = draftDatesProblem(settings, gameMode, drafts);
  if (datesProblem) {
    problems.push(datesProblem);
  }

  return problems;
}
