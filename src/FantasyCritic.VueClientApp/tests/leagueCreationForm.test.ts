import { describe, expect, it } from 'vitest';
import {
  buildDefaultCreateConferenceFields,
  buildDefaultCreateLeagueFields,
  buildDefaultLeagueCreationSteps,
  buildDefaultRenewLeagueFields,
  createConferenceFormVersion,
  createLeagueFormVersion,
  renewConferenceFormVersion,
  renewLeagueFormVersion,
  startingPointFromResponse,
  type LeagueCreationForm
} from '@/utilities/leagueCreationForm';
import type { DraftSettingsRequest, NewLeagueYearStartingPointResponse } from '@/api/clients';

// Every field of a value, nested ones as paths, an array's by its first item.
function fieldPaths(value: unknown, prefix = ''): string[] {
  if (Array.isArray(value)) {
    return value.length > 0 ? fieldPaths(value[0], `${prefix}[]`) : [];
  }
  if (value === null || typeof value !== 'object') {
    return [];
  }
  return Object.entries(value)
    .sort(([first], [second]) => first.localeCompare(second))
    .flatMap(([key, child]) => {
      const path = prefix ? `${prefix}.${key}` : key;
      return [path, ...fieldPaths(child, path)];
    });
}

// The fields every create page saves for its steps.
const stepFields = [
  'appliedPreset',
  'appliedSameRulesAsLastYear',
  'drafts',
  'drafts[].counterPickDraftOrderMode',
  'drafts[].counterPicksMustBeFromThisDraft',
  'drafts[].counterPicksToDraft',
  'drafts[].gamesToDraft',
  'drafts[].name',
  'drafts[].scheduledDate',
  'drafts[].standardGameDraftOrderMode',
  'leagueYearSettings',
  'leagueYearSettings.allowMoveIntoIneligible',
  'leagueYearSettings.bidsOnlyBeforeNextScheduledDraft',
  'leagueYearSettings.counterPickDeadline',
  'leagueYearSettings.counterPicksBlockDrops',
  'leagueYearSettings.dropOnlyDraftGames',
  'leagueYearSettings.enableBids',
  'leagueYearSettings.grantSuperDrops',
  'leagueYearSettings.ineligibleGameSystem',
  'leagueYearSettings.mightReleaseDroppableDate',
  'leagueYearSettings.minimumBidAmount',
  'leagueYearSettings.pickupSystem',
  'leagueYearSettings.releaseSystem',
  'leagueYearSettings.scoringSystem',
  'leagueYearSettings.slots',
  'leagueYearSettings.slots.counterPickSlots',
  'leagueYearSettings.slots.counterPickSlots[].canBeFilledStartingOnDate',
  'leagueYearSettings.slots.counterPickSlots[].cannotBeFilledStartingOnDate',
  'leagueYearSettings.slots.counterPickSlots[].leagueSlotID',
  'leagueYearSettings.slots.counterPickSlots[].opensStartingWithDraftNumber',
  'leagueYearSettings.slots.counterPickSlots[].requirements',
  'leagueYearSettings.slots.counterPickSlots[].requirements.bannedTags',
  'leagueYearSettings.slots.counterPickSlots[].requirements.mustBeReleasedAfterOrOnDate',
  'leagueYearSettings.slots.counterPickSlots[].requirements.mustBeReleasedBeforeOrOnDate',
  'leagueYearSettings.slots.counterPickSlots[].requirements.requiredTags',
  'leagueYearSettings.slots.counterPickSlots[].slotColor',
  'leagueYearSettings.slots.counterPickSlots[].slotDescription',
  'leagueYearSettings.slots.counterPickSlots[].slotName',
  'leagueYearSettings.slots.counterPickSlots[].slotShortName',
  'leagueYearSettings.slots.counterPickSlots[].usesCustomScores',
  'leagueYearSettings.slots.standardGameSlots',
  'leagueYearSettings.slots.standardGameSlots[].canBeFilledStartingOnDate',
  'leagueYearSettings.slots.standardGameSlots[].cannotBeFilledStartingOnDate',
  'leagueYearSettings.slots.standardGameSlots[].leagueSlotID',
  'leagueYearSettings.slots.standardGameSlots[].opensStartingWithDraftNumber',
  'leagueYearSettings.slots.standardGameSlots[].requirements',
  'leagueYearSettings.slots.standardGameSlots[].requirements.bannedTags',
  'leagueYearSettings.slots.standardGameSlots[].requirements.mustBeReleasedAfterOrOnDate',
  'leagueYearSettings.slots.standardGameSlots[].requirements.mustBeReleasedBeforeOrOnDate',
  'leagueYearSettings.slots.standardGameSlots[].requirements.requiredTags',
  'leagueYearSettings.slots.standardGameSlots[].slotColor',
  'leagueYearSettings.slots.standardGameSlots[].slotDescription',
  'leagueYearSettings.slots.standardGameSlots[].slotName',
  'leagueYearSettings.slots.standardGameSlots[].slotShortName',
  'leagueYearSettings.slots.standardGameSlots[].usesCustomScores',
  'leagueYearSettings.tags',
  'leagueYearSettings.tags.banned',
  'leagueYearSettings.tags.required',
  'leagueYearSettings.tiebreakSystem',
  'leagueYearSettings.tradingSystem',
  'leagueYearSettings.unlimitedUnrestrictedReleaseStatusDroppableGames',
  'leagueYearSettings.unlimitedWillNotReleaseDroppableGames',
  'leagueYearSettings.unlimitedWillReleaseDroppableGames',
  'leagueYearSettings.unrestrictedReleaseStatusDroppableGames',
  'leagueYearSettings.willNotReleaseDroppableGames',
  'leagueYearSettings.willReleaseDroppableGames',
  'leagueYearSettings.year',
  'legacySettingsAcknowledged',
  'presetInput',
  'presetInput.experienceLevel',
  'presetInput.gameMode',
  'presetInput.numberOfDrafts',
  'presetInput.playerCount',
  'sameRulesAsLastYear',
  'visitedSteps'
];

// The fields of each page's saved form at the version below, its own under pageFields. When a form changes shape, bump
// its version, so forms saved in the old shape are thrown away, then record the new fields and version here.
const recordedLeagueVersion = 7;
const recordedLeagueFields = ['customRulesLeague', 'leagueName', 'publicLeague', 'testLeague'];
const recordedConferenceVersion = 6;
const recordedConferenceFields = ['conferenceName', 'customRulesConference', 'primaryLeagueName'];
const recordedRenewLeagueVersion = 5;
const recordedRenewLeagueFields = ['leagueYearName'];
const recordedRenewConferenceVersion = 4;

function savedFields<P>(pageFields: P): string[] {
  const form: LeagueCreationForm<P> = { ...buildDefaultLeagueCreationSteps(2027), pageFields };
  return fieldPaths(form);
}

function expectedFields(pageFields: string[]): string[] {
  return [...stepFields, 'pageFields', ...pageFields.map((field) => `pageFields.${field}`)].sort((first, second) => first.localeCompare(second));
}

describe('the saved create forms', () => {
  it('Create League has the fields recorded for its version', () => {
    const message = 'The Create League form changed shape. Bump createLeagueFormVersion, then update the recorded fields and version.';
    expect(createLeagueFormVersion, message).toBe(recordedLeagueVersion);
    expect(savedFields(buildDefaultCreateLeagueFields()), message).toEqual(expectedFields(recordedLeagueFields));
  });

  it('Create Conference has the fields recorded for its version', () => {
    const message = 'The Create Conference form changed shape. Bump createConferenceFormVersion, then update the recorded fields and version.';
    expect(createConferenceFormVersion, message).toBe(recordedConferenceVersion);
    expect(savedFields(buildDefaultCreateConferenceFields()), message).toEqual(expectedFields(recordedConferenceFields));
  });

  it('Renew League has the fields recorded for its version', () => {
    const message = 'The Renew League form changed shape. Bump renewLeagueFormVersion, then update the recorded fields and version.';
    expect(renewLeagueFormVersion, message).toBe(recordedRenewLeagueVersion);
    expect(savedFields(buildDefaultRenewLeagueFields()), message).toEqual(expectedFields(recordedRenewLeagueFields));
  });

  it('Renew Conference has the fields recorded for its version', () => {
    const message = 'The Renew Conference form changed shape. Bump renewConferenceFormVersion, then update the recorded fields and version.';
    expect(renewConferenceFormVersion, message).toBe(recordedRenewConferenceVersion);
    expect(savedFields(buildDefaultRenewLeagueFields()), message).toEqual(expectedFields(recordedRenewLeagueFields));
  });
});

function startingPointResponse(oneShotMode: boolean, numberOfDrafts: number): NewLeagueYearStartingPointResponse {
  const draft: DraftSettingsRequest = {
    gamesToDraft: 2,
    counterPicksToDraft: 0,
    counterPicksMustBeFromThisDraft: false,
    standardGameDraftOrderMode: 'Snake',
    counterPickDraftOrderMode: 'Snake'
  };
  const defaults = buildDefaultLeagueCreationSteps(2028);
  return { leagueName: 'Test League', year: 2028, oneShotMode, leagueYearSettings: defaults.leagueYearSettings, drafts: Array.from({ length: numberOfDrafts }, () => ({ ...draft })) };
}

describe("a new year's starting point", () => {
  it('is One Shot when last year was', () => {
    expect(startingPointFromResponse(startingPointResponse(true, 1)).gameMode).toBe('One Shot');
  });

  it('is Multi Draft when last year had two drafts or more', () => {
    expect(startingPointFromResponse(startingPointResponse(false, 3)).gameMode).toBe('Multi Draft');
  });

  it('is Standard otherwise', () => {
    expect(startingPointFromResponse(startingPointResponse(false, 1)).gameMode).toBe('Standard');
  });

  it("starts the preset answers on last year's game mode and number of drafts", () => {
    const steps = buildDefaultLeagueCreationSteps(2028, startingPointFromResponse(startingPointResponse(false, 3)));
    expect(steps.presetInput.gameMode).toBe('Multi Draft');
    expect(steps.presetInput.numberOfDrafts).toBe(3);
    expect(steps.presetInput.playerCount).toBeUndefined();
  });
});
