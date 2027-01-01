import type { DraftSettingsRequest, LeagueSlotRequest, LeagueYearSettingsRequest, PublisherSlotViewModel, PublisherViewModel } from '@/api/clients';
import type { GameTableLeagueYear } from '@/types/gameTableLeagueYear';
import type { SlotDraft } from '@/types/vueTypes';
import { draftsForSlots } from '@/utilities/leagueCreationPresets';
import { getDefaultSlotNames, slotHasRequirements } from '@/utilities/leagueSlots';
import { slotsDecideNumbers } from '@/utilities/slotAssignments';

// What a model publisher's slot shows in place of a game.
export interface ModelSlotLine {
  gameName: string;
  // Only said of a league with several drafts.
  isForFirstDraft: boolean;
  showCounterPickWarning: boolean;
}

export interface ModelPublisher {
  publisher: PublisherViewModel;
  leagueYear: GameTableLeagueYear;
  // Keyed by the slot's leagueSlotID.
  lines: Record<string, ModelSlotLine>;
}

// How many of each player's games and counter picks come from the drafts, and how many are left to pick up.
export interface RosterSplit {
  draftedGames: number;
  pickupGames: number;
  draftedCounterPicks: number;
  pickupCounterPicks: number;
}

function draftCount(count: number): number {
  return Number.isFinite(count) ? Math.max(0, count) : 0;
}

export function countRosterSplit(settings: LeagueYearSettingsRequest, drafts: DraftSettingsRequest[]): RosterSplit {
  const standardGames = settings.slots.standardGameSlots.length;
  const counterPicks = settings.slots.counterPickSlots.length;
  const draftedGames = Math.min(
    standardGames,
    drafts.reduce((total, draft) => total + draftCount(draft.gamesToDraft), 0)
  );
  const draftedCounterPicks = Math.min(
    counterPicks,
    drafts.reduce((total, draft) => total + draftCount(draft.counterPicksToDraft), 0)
  );
  return {
    draftedGames,
    pickupGames: standardGames - draftedGames,
    draftedCounterPicks,
    pickupCounterPicks: counterPicks - draftedCounterPicks
  };
}

// The drafted slots come first, then the pickups. Only a pickup counter pick can be left empty at the end of the year, so
// only those warn. The slots have the names that the slot editor gives them, unless they are all alike and some are for
// pickups. Then it only matters which are drafted, and each kind is numbered from one.
function buildLines(slots: PublisherSlotViewModel[], drafted: number, forFirstDraft: number, counterPick: boolean, allAlike: boolean): [string, ModelSlotLine][] {
  const kind = counterPick ? 'Counter Pick' : 'Game';
  const leagueSlots = slots.map((slot) => slot.leagueSlot);
  const defaultNames = getDefaultSlotNames(leagueSlots, counterPick);
  return slots.map((slot, index) => {
    const isDrafted = index < drafted;
    let gameName: string;
    if (!allAlike || drafted >= slots.length) {
      gameName = slot.leagueSlot.slotName || defaultNames[index];
    } else {
      const number = isDrafted ? index + 1 : index - drafted + 1;
      gameName = `${isDrafted ? 'Drafted' : 'Pickup'} ${kind} ${number}`;
    }
    return [slot.leagueSlot.leagueSlotID, { gameName, isForFirstDraft: index < forFirstDraft, showCounterPickWarning: counterPick && !isDrafted }];
  });
}

const startingBudget = 100;

// The game tables count unlimited drops as -1, as the server sends them.
function dropCount(count: number, unlimited: boolean): number {
  return unlimited ? -1 : count;
}

function buildSlot(slot: LeagueSlotRequest, index: number, counterPick: boolean, drafts: SlotDraft[]): PublisherSlotViewModel {
  return {
    leagueSlot: {
      leagueSlotID: slot.leagueSlotID ?? `model-${counterPick ? 'counter-pick' : 'standard'}-${index}`,
      counterPick,
      slotNumber: index + 1,
      slotName: slot.slotName,
      slotShortName: slot.slotShortName,
      slotDescription: slot.slotDescription,
      slotColor: slot.slotColor,
      usesCustomScores: slot.usesCustomScores,
      opensStartingWithDraftID: drafts.find((draft) => draft.draftNumber === slot.opensStartingWithDraftNumber)?.draftID,
      canBeFilledStartingOnDate: slot.canBeFilledStartingOnDate,
      cannotBeFilledStartingOnDate: slot.cannotBeFilledStartingOnDate,
      requirements: slot.requirements
    },
    publisherGame: undefined,
    eligibilityErrors: [],
    gameMeetsSlotCriteria: true,
    gameEligibleInAnyLeagueSlot: true,
    showWarningRow: false,
    ineligibleGameSystemValue: '',
    gameIsCancelled: false,
    counterPickedGameIsInvalid: false,
    projectedFantasyPoints: undefined
  };
}

// An empty publisher as the league's settings would make one, for settings pages to show before the league exists.
export function buildModelPublisher(settings: LeagueYearSettingsRequest, drafts: DraftSettingsRequest[], publisherName: string, playerName: string): ModelPublisher {
  const willReleaseDroppableGames = dropCount(settings.willReleaseDroppableGames, settings.unlimitedWillReleaseDroppableGames);
  const willNotReleaseDroppableGames = dropCount(settings.willNotReleaseDroppableGames, settings.unlimitedWillNotReleaseDroppableGames);
  const unrestrictedReleaseStatusDroppableGames = dropCount(settings.unrestrictedReleaseStatusDroppableGames, settings.unlimitedUnrestrictedReleaseStatusDroppableGames);

  const slotDrafts = draftsForSlots(drafts);
  const standardSlots = settings.slots.standardGameSlots.map((slot, index) => buildSlot(slot, index, false, slotDrafts));
  const counterPickSlots = settings.slots.counterPickSlots.map((slot, index) => buildSlot(slot, index, true, slotDrafts));
  const split = countRosterSplit(settings, drafts);
  const hasSpecialSlots = settings.slots.standardGameSlots.some((slot) => slot.usesCustomScores || slotHasRequirements(slot.requirements));
  const allAlike = !slotsDecideNumbers(settings.slots);
  const [gamesForFirstDraft, counterPicksForFirstDraft] = drafts.length > 1 ? [drafts[0].gamesToDraft, drafts[0].counterPicksToDraft] : [0, 0];
  const lines = Object.fromEntries([
    ...buildLines(standardSlots, split.draftedGames, gamesForFirstDraft, false, allAlike),
    ...buildLines(counterPickSlots, split.draftedCounterPicks, counterPicksForFirstDraft, true, allAlike)
  ]);

  const publisher: PublisherViewModel = {
    publisherID: 'model-publisher',
    leagueID: 'model-league',
    publisherName,
    leagueName: '',
    playerName,
    year: settings.year,
    draftPosition: 1,
    autoDraftMode: 'Off',
    onlyAutoDraftFromWatchlist: false,
    games: [],
    formerGames: [],
    gameSlots: [...standardSlots, ...counterPickSlots],
    totalFantasyPoints: 0,
    totalProjectedPoints: 0,
    budget: startingBudget,
    nextToDraft: false,
    userIsInLeague: true,
    publicLeague: false,
    outstandingInvite: false,
    gamesReleased: 0,
    gamesWillRelease: 0,
    unrestrictedReleaseStatusGamesDropped: 0,
    willNotReleaseGamesDropped: 0,
    willReleaseGamesDropped: 0,
    unrestrictedReleaseStatusDroppableGames,
    willNotReleaseDroppableGames,
    willReleaseDroppableGames,
    superDropsAvailable: 0
  };

  const leagueYear: GameTableLeagueYear = {
    supportedYear: { year: settings.year, finished: false },
    settings: {
      counterPickDeadline: settings.counterPickDeadline,
      hasSpecialSlots,
      willReleaseDroppableGames,
      willNotReleaseDroppableGames,
      unrestrictedReleaseStatusDroppableGames
    },
    drafts: slotDrafts,
    publishers: [publisher]
  };

  return { publisher, leagueYear, lines };
}
