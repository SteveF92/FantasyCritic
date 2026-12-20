import type { LeagueSlotRequest, LeagueYearSettingsRequest, PublisherSlotViewModel, PublisherViewModel } from '@/api/clients';
import type { GameTableLeagueYear } from '@/types/gameTableLeagueYear';
import { slotHasRequirements } from '@/utilities/leagueSlots';

export interface ModelPublisher {
  publisher: PublisherViewModel;
  leagueYear: GameTableLeagueYear;
}

const startingBudget = 100;

// The game tables count unlimited drops as -1, as the server sends them.
function dropCount(count: number, unlimited: boolean): number {
  return unlimited ? -1 : count;
}

function buildSlot(slot: LeagueSlotRequest, index: number, counterPick: boolean): PublisherSlotViewModel {
  return {
    leagueSlot: {
      leagueSlotID: slot.leagueSlotID ?? `model-${counterPick ? 'counter-pick' : 'standard'}-${index}`,
      counterPick,
      slotNumber: index + 1,
      slotName: slot.slotName,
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
export function buildModelPublisher(settings: LeagueYearSettingsRequest, publisherName: string, playerName: string): ModelPublisher {
  const willReleaseDroppableGames = dropCount(settings.willReleaseDroppableGames, settings.unlimitedWillReleaseDroppableGames);
  const willNotReleaseDroppableGames = dropCount(settings.willNotReleaseDroppableGames, settings.unlimitedWillNotReleaseDroppableGames);
  const unrestrictedReleaseStatusDroppableGames = dropCount(settings.unrestrictedReleaseStatusDroppableGames, settings.unlimitedUnrestrictedReleaseStatusDroppableGames);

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
    gameSlots: [...settings.slots.standardGameSlots.map((slot, index) => buildSlot(slot, index, false)), ...settings.slots.counterPickSlots.map((slot, index) => buildSlot(slot, index, true))],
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
      hasSpecialSlots: settings.slots.standardGameSlots.some((slot) => slotHasRequirements(slot.requirements)),
      willReleaseDroppableGames,
      willNotReleaseDroppableGames,
      unrestrictedReleaseStatusDroppableGames
    },
    publishers: [publisher]
  };

  return { publisher, leagueYear };
}
