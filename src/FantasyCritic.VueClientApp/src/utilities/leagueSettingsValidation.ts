import type { DraftSettingsRequest, LeagueYearSettingsRequest, SpecialGameSlotViewModel } from '@/api/clients';
import type { GameMode } from '@/utilities/leagueCreationPresets';

const maxCounterPicks = 50;

type SettingsToCheck = Pick<LeagueYearSettingsRequest, 'standardGames' | 'enableBids' | 'bidsOnlyBeforeNextScheduledDraft' | 'specialGameSlots'>;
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

export function untaggedSpecialSlotProblem(specialGameSlots: SpecialGameSlotViewModel[]): string | null {
  if (specialGameSlots.every((slot) => slot.requiredTags.length > 0)) {
    return null;
  }

  return 'All of your special slots must list at least one tag.';
}

export function draftDatesProblem(settings: SettingsToCheck, gameMode: GameMode, drafts: DraftToCheck[]): string | null {
  const bidsStopAtNextDraft = settings.enableBids && settings.bidsOnlyBeforeNextScheduledDraft;
  if (gameMode !== 'Multi Draft' || !bidsStopAtNextDraft || drafts.slice(1).every((draft) => draft.scheduledDate)) {
    return null;
  }

  return "'Only allow bids before next scheduled draft' is enabled — all drafts after the first must have a scheduled date.";
}

export function leagueSettingsProblems(settings: SettingsToCheck, gameMode: GameMode, drafts: DraftToCheck[]): string[] {
  const problems: string[] = [];

  if (drafts.length === 0) {
    problems.push('At least one draft is required.');
  } else if (gameMode === 'Multi Draft' && drafts.length < 2) {
    problems.push('Multi Draft Leagues need to have at least 2 drafts.');
  }

  const totalGamesToDraft = drafts.reduce((sum, draft) => sum + draft.gamesToDraft, 0);
  if (totalGamesToDraft > settings.standardGames) {
    problems.push(`Total games to draft across all drafts (${totalGamesToDraft}) cannot exceed standard games (${settings.standardGames}).`);
  }

  const datesProblem = draftDatesProblem(settings, gameMode, drafts);
  if (datesProblem) {
    problems.push(datesProblem);
  }

  if (settings.specialGameSlots.length > settings.standardGames) {
    problems.push('You cannot have more special game slots than the number of games per player.');
  }

  const tagProblem = untaggedSpecialSlotProblem(settings.specialGameSlots);
  if (tagProblem) {
    problems.push(tagProblem);
  }

  return problems;
}
