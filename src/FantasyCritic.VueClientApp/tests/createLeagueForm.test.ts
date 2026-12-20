import { describe, expect, it } from 'vitest';
import { buildDefaultCreateLeagueForm, createLeagueFormVersion } from '@/utilities/createLeagueForm';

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

// The fields of the saved form at the version below. When the form changes shape, bump createLeagueFormVersion, so forms
// saved in the old shape are thrown away, then record the new fields and version here.
const recordedVersion = 1;
const recordedFields = [
  'appliedPreset',
  'customRulesLeague',
  'drafts',
  'drafts[].counterPickDraftOrderMode',
  'drafts[].counterPicksMustBeFromThisDraft',
  'drafts[].counterPicksToDraft',
  'drafts[].gamesToDraft',
  'drafts[].name',
  'drafts[].scheduledDate',
  'drafts[].standardGameDraftOrderMode',
  'leagueName',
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
  'leagueYearSettings.slots.counterPickSlots[].leagueSlotID',
  'leagueYearSettings.slots.counterPickSlots[].requirements',
  'leagueYearSettings.slots.counterPickSlots[].requirements.requiredTags',
  'leagueYearSettings.slots.counterPickSlots[].slotName',
  'leagueYearSettings.slots.standardGameSlots',
  'leagueYearSettings.slots.standardGameSlots[].leagueSlotID',
  'leagueYearSettings.slots.standardGameSlots[].requirements',
  'leagueYearSettings.slots.standardGameSlots[].requirements.requiredTags',
  'leagueYearSettings.slots.standardGameSlots[].slotName',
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
  'presetInput',
  'presetInput.experienceLevel',
  'presetInput.gameMode',
  'presetInput.numberOfDrafts',
  'presetInput.playerCount',
  'publicLeague',
  'testLeague',
  'visitedSteps'
];

describe('the saved Create League form', () => {
  it('has the fields recorded for its version', () => {
    const fields = fieldPaths(buildDefaultCreateLeagueForm(2027));
    const message = 'The Create League form changed shape. Bump createLeagueFormVersion, then update recordedFields and recordedVersion.';
    expect(createLeagueFormVersion, message).toBe(recordedVersion);
    expect(fields, message).toEqual(recordedFields);
  });
});
