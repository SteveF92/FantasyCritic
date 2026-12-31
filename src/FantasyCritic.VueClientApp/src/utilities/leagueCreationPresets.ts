import type { DraftSettingsRequest, LeagueSlotListsRequest, LeagueSlotRequest, LeagueSlotRequirementsViewModel, LeagueYearSettingsRequest } from '@/api/clients';
import type { SlotDraft } from '@/types/vueTypes';

export type GameMode = 'Standard' | 'Multi Draft' | 'One Shot';
export type ExperienceLevel = 'Beginner' | 'Standard' | 'Advanced';

export interface PresetInput {
  playerCount?: number;
  gameMode: GameMode;
  experienceLevel: ExperienceLevel;
  // Only asked for a multi-draft league.
  numberOfDrafts: number;
}

export const defaultNumberOfDrafts = 2;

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

// In one draft, an even number of counter picks over 2 gives whoever picks first too much of an advantage.
function withoutUnbalancedCounterPicks(counterPicks: number): number {
  return counterPicks > 2 && counterPicks % 2 === 0 ? counterPicks - 1 : counterPicks;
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
    slots.push(buildNewSlotRequirements({ requiredTags: ['NewGamingFranchise'] }));
  }
  if (includeExpansion) {
    slots.push(buildNewSlotRequirements({ requiredTags: ['ExpansionPack'] }));
  }
  if (includeRemake) {
    slots.push(buildNewSlotRequirements({ requiredTags: ['PartialRemake', 'Remake', 'Reimagining', 'DirectorsCut'] }));
  }
  return slots;
}

export function computeSlots(standardGames: number, counterPicks: number, experienceLevel: ExperienceLevel): LeagueSlotListsRequest {
  // The server numbers slots by their order in each list. Special slots go last.
  const specialSlots = computeSpecialSlots(standardGames, experienceLevel);
  const regularSlotCount = standardGames - specialSlots.length;

  const regularSlots = Array.from({ length: regularSlotCount }, () => buildNewSlot({}, {}));
  const tagRestrictedSlots = specialSlots.map((specialSlot) => buildNewSlot({}, { requiredTags: specialSlot.requiredTags }));
  return {
    standardGameSlots: [...regularSlots, ...tagRestrictedSlots],
    counterPickSlots: Array.from({ length: counterPicks }, () => buildNewSlot({}, {}))
  };
}

function buildNewSlot(slotSettings: Partial<LeagueSlotRequest>, requirements: Partial<LeagueSlotRequirementsViewModel>): LeagueSlotRequest {
  return {
    leagueSlotID: undefined,
    slotName: slotSettings.slotName,
    slotShortName: slotSettings.slotShortName,
    slotDescription: slotSettings.slotDescription,
    slotColor: slotSettings.slotColor,
    usesCustomScores: slotSettings.usesCustomScores ?? false,
    opensStartingWithDraftNumber: slotSettings.opensStartingWithDraftNumber,
    canBeFilledStartingOnDate: slotSettings.canBeFilledStartingOnDate,
    cannotBeFilledStartingOnDate: slotSettings.cannotBeFilledStartingOnDate,
    requirements: {
      mustBeReleasedBeforeOrOnDate: requirements.mustBeReleasedBeforeOrOnDate,
      mustBeReleasedAfterOrOnDate: requirements.mustBeReleasedAfterOrOnDate,
      requiredTags: [...(requirements?.requiredTags ?? [])],
      bannedTags: [...(requirements?.bannedTags ?? [])]
    }
  };
}

function buildNewSlotRequirements(requirements: Partial<LeagueSlotRequirementsViewModel>): LeagueSlotRequirementsViewModel {
  return {
    mustBeReleasedBeforeOrOnDate: requirements.mustBeReleasedBeforeOrOnDate,
    mustBeReleasedAfterOrOnDate: requirements.mustBeReleasedAfterOrOnDate,
    requiredTags: [...(requirements?.requiredTags ?? [])],
    bannedTags: [...(requirements?.bannedTags ?? [])]
  };
}

// ---------------------------------------------------------------------------
// Public API
// ---------------------------------------------------------------------------

export function computePreset(gameMode: GameMode, experienceLevel: ExperienceLevel, playerCount: number, year: number, numberOfDrafts = defaultNumberOfDrafts): PresetResult {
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

  const gameCounts = computeGameCounts(recommendedNumberOfGames, draftGameRatio, playerCount);
  const { standardGames, gamesToDraft, counterPicksToDraft } = gameCounts;
  // A One Shot league drafts every counter pick in its one draft.
  const counterPicks = gameMode === 'One Shot' ? withoutUnbalancedCounterPicks(gameCounts.counterPicks) : gameCounts.counterPicks;

  const alwaysBanned = ['Port', 'PlannedForEarlyAccess', 'CurrentlyInEarlyAccess', 'ReleasedInternationally', 'DirectorsCut', 'PartialRemake', 'Remaster'];
  const standardBanned = ['YearlyInstallment', 'ExpansionPack'];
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
    // Bids start off for a multi-draft league, so its drafts fill the whole roster, counter picks included.
    const draftCount = draftsWithGames(standardGames, numberOfDrafts);
    const counterPicksPerDraft = splitAcrossDrafts(counterPicks, draftCount);
    drafts = splitAcrossDrafts(standardGames, draftCount).map((gamesInDraft, index) => ({
      name: getDefaultDraftName(index),
      scheduledDate: undefined,
      gamesToDraft: gamesInDraft,
      counterPicksToDraft: counterPicksPerDraft[index],
      counterPicksMustBeFromThisDraft: true,
      standardGameDraftOrderMode: 'Snake',
      counterPickDraftOrderMode: counterPicksPerDraft[index] > 0 ? getDefaultCounterPickDraftOrderMode(counterPicksPerDraft[index]) : 'Snake'
    }));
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

// Half of the total in the first draft, rounded down, and the rest spread evenly over the others, ties going to earlier
// drafts. The first draft is one of those, so no draft gets more than an earlier one: one counter pick over four drafts
// goes to the first, not the second.
export function splitAcrossDrafts(total: number, numberOfDrafts: number): number[] {
  const laterDrafts = numberOfDrafts - 1;
  if (laterDrafts <= 0) {
    return [total];
  }

  let firstDraft = Math.floor(total / 2);
  while (firstDraft < Math.ceil((total - firstDraft) / laterDrafts)) {
    firstDraft++;
  }
  const remaining = total - firstDraft;
  const later = Array.from({ length: laterDrafts }, (_draft, index) => Math.floor(remaining / laterDrafts) + (index < remaining % laterDrafts ? 1 : 0));
  return [firstDraft, ...later];
}

// The most drafts, up to the number asked for, that leave every draft at least one game.
function draftsWithGames(standardGames: number, numberOfDrafts: number): number {
  let count = numberOfDrafts;
  while (count > 1 && splitAcrossDrafts(standardGames, count).includes(0)) {
    count--;
  }
  return count;
}

export function getDefaultDraftName(draftIndex: number): string {
  return draftIndex === 0 ? 'Initial Draft' : `Draft ${draftIndex + 1}`;
}

// The drafts of a league that doesn't exist yet, as its slots are shown them. The server hasn't given them IDs.
export function draftsForSlots(drafts: DraftSettingsRequest[]): SlotDraft[] {
  return drafts.map((draft, index) => ({
    draftID: `new-draft-${index + 1}`,
    draftNumber: index + 1,
    name: draft.name?.trim() || getDefaultDraftName(index),
    scheduledDate: draft.scheduledDate,
    playStarted: false
  }));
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
