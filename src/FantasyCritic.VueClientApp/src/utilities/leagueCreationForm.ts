import type { DraftSettingsRequest, LeagueViewModel, LeagueYearSettingsRequest, NewLeagueYearStartingPointResponse } from '@/api/clients';
import { computePreset, defaultNumberOfDrafts, type GameMode, type PresetInput } from '@/utilities/leagueCreationPresets';

export type SameRulesAnswer = 'Yes' | 'No';

// Where each page that uses the create steps lives, which the steps put in the URL with the current step.
export type LeagueCreationPageRoute =
  { name: 'createLeague' } | { name: 'createConference' } | { name: 'renewLeague'; params: { leagueid: string } } | { name: 'renewConference'; params: { conferenceid: string } };

// What the create pages' steps hold, saved as the form goes. Each page saves its own fields beside them in pageFields.
export interface LeagueCreationForm<P> {
  // Asked only when starting a new year: whether to start from last year's rules. Null until answered, and always on the
  // create pages.
  sameRulesAsLastYear: SameRulesAnswer | null;
  presetInput: PresetInput;
  // The answers that filled in the later steps, to tell when they have changed since.
  appliedSameRulesAsLastYear: SameRulesAnswer | null;
  appliedPreset: PresetInput | null;
  leagueYearSettings: LeagueYearSettingsRequest;
  drafts: DraftSettingsRequest[];
  visitedSteps: string[];
  // Whether the manager agreed to keep the legacy settings on, since they last chose one.
  legacySettingsAcknowledged: boolean;
  pageFields: P;
}

export type LeagueCreationSteps = Omit<LeagueCreationForm<never>, 'pageFields'>;

// Last year's settings and drafts, which a new year's steps can start from, and the game mode they make.
export interface LeagueCreationStartingPoint {
  league: LeagueViewModel;
  settings: LeagueYearSettingsRequest;
  drafts: DraftSettingsRequest[];
  gameMode: GameMode;
}

export function startingPointFromResponse(response: NewLeagueYearStartingPointResponse): LeagueCreationStartingPoint {
  const gameMode: GameMode = response.oneShotMode ? 'One Shot' : response.drafts.length >= 2 ? 'Multi Draft' : 'Standard';
  return { league: response.league, settings: response.leagueYearSettings, drafts: response.drafts, gameMode };
}

// A new year's game mode and number of drafts start from last year's.
export function buildDefaultLeagueCreationSteps(year: number, startingPoint?: LeagueCreationStartingPoint): LeagueCreationSteps {
  const defaultGameMode = startingPoint?.gameMode ?? 'Standard';
  const defaultExperienceLevel = 'Standard';
  //We don't actually want to show a default number of players, but we have to choose something here to get default values for everything.
  //The code is just simpler if we can always assume that leagueYearSettings is valid.
  const defaultNumberOfPlayers = 6;
  const numberOfDrafts = startingPoint && startingPoint.drafts.length >= 2 ? startingPoint.drafts.length : defaultNumberOfDrafts;
  const defaultSettings = computePreset(defaultGameMode, defaultExperienceLevel, defaultNumberOfPlayers, year, numberOfDrafts);

  return {
    sameRulesAsLastYear: null,
    presetInput: { playerCount: undefined, gameMode: defaultGameMode, experienceLevel: defaultExperienceLevel, numberOfDrafts },
    appliedSameRulesAsLastYear: null,
    appliedPreset: null,
    leagueYearSettings: defaultSettings.settings,
    drafts: defaultSettings.drafts,
    visitedSteps: ['basics'],
    legacySettingsAcknowledged: false
  };
}

// Bump these whenever a page's saved form changes shape, including the settings and drafts requests inside it, so that
// forms saved by the old shape are thrown away rather than loaded. leagueCreationForm.test.ts fails as a reminder.
export const createLeagueFormVersion = 4;
export const createConferenceFormVersion = 3;
export const renewLeagueFormVersion = 2;
export const renewConferenceFormVersion = 1;

export interface CreateLeagueFields {
  leagueName: string;
  publicLeague: boolean;
  testLeague: boolean;
  customRulesLeague: boolean;
}

export function buildDefaultCreateLeagueFields(): CreateLeagueFields {
  return { leagueName: '', publicLeague: true, testLeague: false, customRulesLeague: false };
}

export interface CreateConferenceFields {
  conferenceName: string;
  primaryLeagueName: string;
  customRulesConference: boolean;
}

export function buildDefaultCreateConferenceFields(): CreateConferenceFields {
  return { conferenceName: '', primaryLeagueName: '', customRulesConference: false };
}

// The fields of both Renew League and Renew Conference, whose name is for the primary league.
export interface RenewLeagueFields {
  leagueYearName: string;
}

export function buildDefaultRenewLeagueFields(): RenewLeagueFields {
  return { leagueYearName: '' };
}
