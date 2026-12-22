import type { LeagueDraftViewModel, LeagueYearViewModel, PublisherSlotViewModel } from '@/api/clients';
import { totalGamesToDraft } from '@/utilities/leagueSettingsValidation';

interface LeagueYearRosters {
  drafts: Pick<LeagueDraftViewModel, 'playStarted' | 'draftFinished' | 'gamesToDraft'>[];
  publishers: { gameSlots: (Pick<PublisherSlotViewModel, 'publisherGame'> & { leagueSlot: Pick<PublisherSlotViewModel['leagueSlot'], 'counterPick'> })[] }[];
  settings: Pick<LeagueYearViewModel['settings'], 'enableBids'>;
  supportedYear: Pick<LeagueYearViewModel['supportedYear'], 'finished'>;
}

export interface UnfilledSlots {
  openSlots: number;
  gamesLeftToDraft: number;
}

// The most open standard slots any player has. None while a draft is under way, since it's still filling them.
export function mostOpenStandardSlots({ drafts, publishers }: Pick<LeagueYearRosters, 'drafts' | 'publishers'>): number {
  if (drafts.some((draft) => draft.playStarted && !draft.draftFinished)) {
    return 0;
  }
  return Math.max(0, ...publishers.map((publisher) => publisher.gameSlots.filter((slot) => !slot.leagueSlot.counterPick && !slot.publisherGame).length));
}

// Without bids, only a draft fills an open slot, so a dropped game stays unreplaced unless a later draft has a game for it.
export function slotsLeftUnfilled(leagueYear: LeagueYearRosters): UnfilledSlots | null {
  const { drafts, settings, supportedYear } = leagueYear;
  const draftsLeft = drafts.filter((draft) => !draft.playStarted);
  const isBetweenDrafts = drafts.some((draft) => draft.draftFinished) && draftsLeft.length > 0;
  if (settings.enableBids || supportedYear.finished || !isBetweenDrafts) {
    return null;
  }

  const openSlots = mostOpenStandardSlots(leagueYear);
  const gamesLeftToDraft = totalGamesToDraft(draftsLeft);
  return openSlots > gamesLeftToDraft ? { openSlots, gamesLeftToDraft } : null;
}
