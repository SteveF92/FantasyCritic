import type { LeagueDraftViewModel, LeagueYearViewModel, PublisherSlotViewModel, PublisherViewModel } from '@/api/clients';

interface LeagueYearRosters {
  drafts: Pick<LeagueDraftViewModel, 'playStarted' | 'draftFinished' | 'gamesToDraft' | 'counterPicksToDraft'>[];
  publishers: (Pick<PublisherViewModel, 'userID' | 'publisherName'> & {
    gameSlots: (Pick<PublisherSlotViewModel, 'publisherGame'> & { leagueSlot: Pick<PublisherSlotViewModel['leagueSlot'], 'counterPick'> })[];
  })[];
  settings: Pick<LeagueYearViewModel['settings'], 'enableBids'> & { slots: { standardGameSlots: unknown[]; counterPickSlots: unknown[] } };
  supportedYear: Pick<LeagueYearViewModel['supportedYear'], 'finished'>;
}

export interface DraftGap {
  rosterSlots: number;
  drafted: number;
  toBeDrafted: number;
  gap: number;
  // What the player with the most open slots is left short. It differs from the gap once games have been dropped.
  gapWithDrops: number;
  // Players without an open slot for every game to be drafted. The draft skips their turns once they're full.
  publishersToSkip: string[];
}

export interface DraftGaps {
  standardGames: DraftGap;
  counterPicks: DraftGap;
}

export interface SkippedPicks {
  counterPick: boolean;
  publisherNames: string[];
}

function openSlots(publisher: Pick<LeagueYearRosters['publishers'][number], 'gameSlots'>, counterPick: boolean): number {
  return publisher.gameSlots.filter((slot) => slot.leagueSlot.counterPick === counterPick && !slot.publisherGame).length;
}

function draftIsUnderWay(drafts: LeagueYearRosters['drafts']): boolean {
  return drafts.some((draft) => draft.playStarted && !draft.draftFinished);
}

// The most open standard slots any player has. None while a draft is under way, since it's still filling them.
export function mostOpenStandardSlots({ drafts, publishers }: Pick<LeagueYearRosters, 'drafts' | 'publishers'>): number {
  if (draftIsUnderWay(drafts)) {
    return 0;
  }
  return Math.max(0, ...publishers.map((publisher) => openSlots(publisher, false)));
}

function gamesInDraft(draft: LeagueYearRosters['drafts'][number], counterPick: boolean): number {
  return counterPick ? draft.counterPicksToDraft : draft.gamesToDraft;
}

function draftGap({ drafts, publishers }: LeagueYearRosters, rosterSlots: number, counterPick: boolean): DraftGap {
  const total = (started: boolean) => drafts.filter((draft) => draft.playStarted === started).reduce((sum, draft) => sum + gamesInDraft(draft, counterPick), 0);
  const drafted = total(true);
  const toBeDrafted = total(false);
  const gap = Math.max(0, rosterSlots - drafted - toBeDrafted);

  // A publisher with no user never drafts.
  const players = publishers.filter((publisher) => publisher.userID).map((publisher) => ({ name: publisher.publisherName, openSlots: openSlots(publisher, counterPick) }));
  const gapWithDrops = players.length > 0 ? Math.max(0, ...players.map((player) => player.openSlots - toBeDrafted)) : gap;
  const publishersToSkip = players.filter((player) => player.openSlots < toBeDrafted).map((player) => player.name);

  return { rosterSlots, drafted, toBeDrafted, gap, gapWithDrops, publishersToSkip };
}

// For each draft, the publishers without an open slot for all of its games, whose turns it skips once they're full. The
// drafts before it are taken to fill their slots first. None for a draft that has started, or while one is under way.
export function picksSkippedByDraft({ drafts, publishers, supportedYear }: Pick<LeagueYearRosters, 'drafts' | 'publishers' | 'supportedYear'>): SkippedPicks[][] {
  if (supportedYear.finished || draftIsUnderWay(drafts)) {
    return drafts.map(() => []);
  }

  const players = publishers.filter((publisher) => publisher.userID);
  return drafts.map((draft, index) => {
    if (draft.playStarted) {
      return [];
    }
    const draftsUpToThis = drafts.slice(0, index + 1).filter((earlier) => !earlier.playStarted);
    return [false, true]
      .filter((counterPick) => gamesInDraft(draft, counterPick) > 0)
      .map((counterPick) => {
        const slotsNeeded = draftsUpToThis.reduce((sum, earlier) => sum + gamesInDraft(earlier, counterPick), 0);
        return { counterPick, publisherNames: players.filter((player) => openSlots(player, counterPick) < slotsNeeded).map((player) => player.publisherName) };
      })
      .filter((skipped) => skipped.publisherNames.length > 0);
  });
}

// Without bids, only drafts fill rosters. Null unless the drafts left will leave some player short.
export function gapsLeftByDrafts(leagueYear: LeagueYearRosters): DraftGaps | null {
  const { drafts, settings, supportedYear } = leagueYear;
  if (settings.enableBids || supportedYear.finished || draftIsUnderWay(drafts)) {
    return null;
  }

  const standardGames = draftGap(leagueYear, settings.slots.standardGameSlots.length, false);
  const counterPicks = draftGap(leagueYear, settings.slots.counterPickSlots.length, true);
  return standardGames.gapWithDrops > 0 || counterPicks.gapWithDrops > 0 ? { standardGames, counterPicks } : null;
}
