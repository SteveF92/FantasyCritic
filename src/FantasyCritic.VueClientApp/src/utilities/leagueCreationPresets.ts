import type { DraftSettingsRequest, LeagueSlotListsRequest, LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueYearSettingsRequest } from '@/api/clients';

export type GameMode = 'Standard' | 'Multi Draft' | 'One Shot';
export type ExperienceLevel = 'Beginner' | 'Standard' | 'Advanced';

export interface PresetInput {
  playerCount?: number;
  gameMode: GameMode;
  experienceLevel: ExperienceLevel;
}

export interface PresetResult {
  settings: LeagueYearSettingsRequest;
  drafts: DraftSettingsRequest[];
}

export function playerCountIsValid(playerCount: number | null | undefined): playerCount is number {
  return typeof playerCount === 'number' && Number.isInteger(playerCount) && playerCount >= 2 && playerCount <= 20;
}

// ---------------------------------------------------------------------------
// Internal helpers
// ---------------------------------------------------------------------------

function computeGameCounts(
  recommendedNumberOfGames: number,
  draftGameRatio: number,
  playerCount: number
): { standardGames: number; counterPicks: number; gamesToDraft: number; counterPicksToDraft: number } {
  const avgStdGames = Math.floor(recommendedNumberOfGames / 6);
  const avgCPKs = Math.floor(avgStdGames / 6);
  const avgGTD = Math.floor(avgStdGames * draftGameRatio);
  const avgCPKTD = Math.floor(avgCPKs * draftGameRatio);

  const thisStdGames = Math.floor(recommendedNumberOfGames / playerCount);
  const thisCPKs = Math.floor(thisStdGames / 6);
  const thisGTD = Math.floor(thisStdGames * draftGameRatio);
  const thisCPKTD = Math.floor(thisCPKs * draftGameRatio);

  const standardGames = Math.floor((avgStdGames + thisStdGames) / 2);
  let counterPicks = Math.floor((avgCPKs + thisCPKs) / 2);
  const gamesToDraft = Math.floor((avgGTD + thisGTD) / 2);
  let counterPicksToDraft = Math.floor((avgCPKTD + thisCPKTD) / 2);

  if (counterPicks === 0 || counterPicksToDraft === 0) {
    counterPicks = 1;
    counterPicksToDraft = 1;
  }

  return { standardGames, counterPicks, gamesToDraft, counterPicksToDraft };
}

export function computeSpecialSlots(standardGames: number, experienceLevel: ExperienceLevel): LeagueSlotRequirementsViewModel[] {
  if (experienceLevel === 'Beginner') return [];
  const numberOfSpecialSlots = Math.floor(standardGames / 2);
  if (numberOfSpecialSlots < 1) return [];

  const slots: LeagueSlotRequirementsViewModel[] = [];
  const includeExpansion = numberOfSpecialSlots >= 2;
  const includeRemake = numberOfSpecialSlots >= 2;
  const nonNgfCount = (includeExpansion ? 1 : 0) + (includeRemake ? 1 : 0);
  const ngfCount = Math.max(0, numberOfSpecialSlots - nonNgfCount);

  for (let i = 0; i < ngfCount; i++) {
    slots.push({ requiredTags: ['NewGamingFranchise'] });
  }
  if (includeExpansion) {
    slots.push({ requiredTags: ['ExpansionPack'] });
  }
  if (includeRemake) {
    slots.push({ requiredTags: ['PartialRemake', 'Remake', 'Reimagining', 'DirectorsCut'] });
  }
  return slots;
}

export function computeSlots(standardGames: number, counterPicks: number, experienceLevel: ExperienceLevel): LeagueSlotListsRequest {
  // The server numbers slots by their order in each list. Special slots go last.
  const specialSlots = computeSpecialSlots(standardGames, experienceLevel);
  const regularSlotCount = standardGames - specialSlots.length;

  const regularSlots = Array.from({ length: regularSlotCount }, () => buildNewSlot([]));
  const tagRestrictedSlots = specialSlots.map((specialSlot) => buildNewSlot(specialSlot.requiredTags));
  return {
    standardGameSlots: [...regularSlots, ...tagRestrictedSlots],
    counterPickSlots: Array.from({ length: counterPicks }, () => buildNewSlot([]))
  };
}

function buildNewSlot(requiredTags: string[]): LeagueSlotRequest {
  return { leagueSlotID: undefined, slotName: undefined, requirements: { requiredTags: [...requiredTags] } };
}

// ---------------------------------------------------------------------------
// Public API
// ---------------------------------------------------------------------------

export function computePreset(gameMode: GameMode, experienceLevel: ExperienceLevel, playerCount: number, year: number): PresetResult {
  let recommendedNumberOfGames: number;
  let draftGameRatio: number;

  if (experienceLevel === 'Beginner') {
    recommendedNumberOfGames = 42;
    draftGameRatio = 4 / 7;
  } else if (experienceLevel === 'Advanced') {
    recommendedNumberOfGames = 108;
    draftGameRatio = 4 / 9;
  } else {
    recommendedNumberOfGames = 72;
    draftGameRatio = 1 / 2;
  }

  if (gameMode === 'One Shot') {
    recommendedNumberOfGames = Math.floor(recommendedNumberOfGames * 0.75);
    draftGameRatio = 1;
  }

  const { standardGames, counterPicks, gamesToDraft, counterPicksToDraft } = computeGameCounts(recommendedNumberOfGames, draftGameRatio, playerCount);

  const alwaysBanned = ['Port', 'PlannedForEarlyAccess', 'CurrentlyInEarlyAccess', 'ReleasedInternationally'];
  const standardBanned = ['YearlyInstallment', 'DirectorsCut', 'PartialRemake', 'Remaster', 'ExpansionPack'];
  const bannedTags = experienceLevel === 'Beginner' ? alwaysBanned : [...alwaysBanned, ...standardBanned];

  const settings: LeagueYearSettingsRequest = {
    minimumBidAmount: 0,
    enableBids: gameMode !== 'One Shot' && gameMode !== 'Multi Draft',
    tradingSystem: gameMode === 'One Shot' || experienceLevel === 'Beginner' ? 'NoTrades' : 'Standard',
    grantSuperDrops: experienceLevel === 'Beginner',
    pickupSystem: experienceLevel === 'Advanced' ? 'SecretBidding' : 'SemiPublicBiddingSecretCounterPicks',
    counterPicksBlockDrops: experienceLevel === 'Advanced',
    unrestrictedReleaseStatusDroppableGames: 0,
    willNotReleaseDroppableGames: 0,
    unlimitedUnrestrictedReleaseStatusDroppableGames: false,
    unlimitedWillReleaseDroppableGames: false,
    willReleaseDroppableGames: gameMode === 'One Shot' ? 0 : 1,
    unlimitedWillNotReleaseDroppableGames: gameMode !== 'One Shot',
    slots: computeSlots(standardGames, counterPicks, experienceLevel),
    tags: { banned: bannedTags, required: [] },
    year: year,
    dropOnlyDraftGames: false,
    bidsOnlyBeforeNextScheduledDraft: false,
    ...getAdvancedSettingDefaults(year)
  };

  let drafts: DraftSettingsRequest[];
  if (gameMode === 'Multi Draft') {
    const draft1Games = Math.ceil(gamesToDraft / 2);
    const draft2Games = gamesToDraft - draft1Games;
    drafts = [
      {
        name: getDefaultDraftName(0),
        scheduledDate: undefined,
        gamesToDraft: draft1Games,
        counterPicksToDraft,
        counterPicksMustBeFromThisDraft: true,
        standardGameDraftOrderMode: 'Snake',
        counterPickDraftOrderMode: getDefaultCounterPickDraftOrderMode(counterPicksToDraft)
      },
      {
        name: getDefaultDraftName(1),
        scheduledDate: undefined,
        gamesToDraft: Math.max(1, draft2Games),
        counterPicksToDraft: 0,
        counterPicksMustBeFromThisDraft: true,
        standardGameDraftOrderMode: 'Snake',
        counterPickDraftOrderMode: 'Snake'
      }
    ];
  } else if (gameMode === 'One Shot') {
    drafts = [buildOneShotDraft(standardGames, counterPicks)];
  } else {
    drafts = [
      {
        name: getDefaultDraftName(0),
        scheduledDate: undefined,
        gamesToDraft,
        counterPicksToDraft,
        counterPicksMustBeFromThisDraft: true,
        standardGameDraftOrderMode: 'Snake',
        counterPickDraftOrderMode: getDefaultCounterPickDraftOrderMode(counterPicksToDraft)
      }
    ];
  }

  return { settings, drafts };
}

export type AdvancedSettings = Pick<
  LeagueYearSettingsRequest,
  'scoringSystem' | 'tiebreakSystem' | 'releaseSystem' | 'ineligibleGameSystem' | 'counterPickDeadline' | 'mightReleaseDroppableDate' | 'allowMoveIntoIneligible'
>;

export function getAdvancedSettingDefaults(year: number): AdvancedSettings {
  return {
    scoringSystem: 'LinearPositive',
    tiebreakSystem: 'LowestProjectedPoints',
    releaseSystem: 'MustBeReleased',
    ineligibleGameSystem: 'DroppableAsWillNotRelease',
    counterPickDeadline: `${year}-11-01`,
    mightReleaseDroppableDate: `${year}-11-01`,
    allowMoveIntoIneligible: false
  };
}

export function getDefaultDraftName(draftIndex: number): string {
  return draftIndex === 0 ? 'Initial Draft' : `Draft ${draftIndex + 1}`;
}

export function buildOneShotDraft(standardGames: number, counterPicks: number, existing?: Partial<DraftSettingsRequest>): DraftSettingsRequest {
  // The counter pick order follows the number of counter picks, unless the manager chose the other one.
  const choseCounterPickOrder = !!existing?.counterPickDraftOrderMode && existing.counterPickDraftOrderMode !== getDefaultCounterPickDraftOrderMode(existing.counterPicksToDraft ?? 0);
  const counterPickDraftOrderMode = choseCounterPickOrder ? existing.counterPickDraftOrderMode : undefined;
  return {
    name: getDefaultDraftName(0),
    scheduledDate: existing?.scheduledDate,
    gamesToDraft: standardGames,
    counterPicksToDraft: counterPicks,
    counterPicksMustBeFromThisDraft: true,
    standardGameDraftOrderMode: existing?.standardGameDraftOrderMode ?? 'Snake',
    counterPickDraftOrderMode: counterPickDraftOrderMode ?? getDefaultCounterPickDraftOrderMode(counterPicks)
  };
}

export function getDefaultDraft(draftIndex: number, standardGames: number, allocatedSoFar: number): DraftSettingsRequest {
  const remaining = Math.max(1, standardGames - allocatedSoFar);
  return {
    name: getDefaultDraftName(draftIndex),
    scheduledDate: undefined,
    gamesToDraft: remaining,
    counterPicksToDraft: 0,
    counterPicksMustBeFromThisDraft: true,
    standardGameDraftOrderMode: 'Snake',
    counterPickDraftOrderMode: 'Snake'
  };
}

export function getDefaultCounterPickDraftOrderMode(numberOfCounterPicksToDraft: number): string {
  // The whole point of the "Linear" order system is that an even number of counter picks is really bad for the person who
  // also drafted last, since they end up with the least desireable counter pick.
  return numberOfCounterPicksToDraft % 2 === 0 ? 'Linear' : 'Snake';
}

export function usesDefaultDraftOrderModes(draft: DraftSettingsRequest): boolean {
  const counterPickOrderIsDefault = !(draft.counterPicksToDraft > 0) || draft.counterPickDraftOrderMode === getDefaultCounterPickDraftOrderMode(draft.counterPicksToDraft);
  return draft.standardGameDraftOrderMode === 'Snake' && counterPickOrderIsDefault;
}
