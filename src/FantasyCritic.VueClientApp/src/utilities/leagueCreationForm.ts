import type { DraftSettingsRequest, LeagueYearSettingsRequest } from '@/api/clients';
import { computePreset, defaultNumberOfDrafts, type PresetInput } from '@/utilities/leagueCreationPresets';

// What the create pages' steps hold, saved as the form goes. Each page saves its own fields beside them in pageFields.
export interface LeagueCreationForm<P> {
  presetInput: PresetInput;
  appliedPreset: PresetInput | null;
  leagueYearSettings: LeagueYearSettingsRequest;
  drafts: DraftSettingsRequest[];
  visitedSteps: string[];
  pageFields: P;
}

export type LeagueCreationSteps = Omit<LeagueCreationForm<never>, 'pageFields'>;

export function buildDefaultLeagueCreationSteps(year: number): LeagueCreationSteps {
  const defaultGameMode = 'Standard';
  const defaultExperienceLevel = 'Standard';
  //We don't actually want to show a default number of players, but we have to choose something here to get default values for everything.
  //The code is just simpler if we can always assume that leagueYearSettings is valid.
  const defaultNumberOfPlayers = 6;
  const defaultSettings = computePreset(defaultGameMode, defaultExperienceLevel, defaultNumberOfPlayers, year);

  return {
    presetInput: { playerCount: undefined, gameMode: defaultGameMode, experienceLevel: defaultExperienceLevel, numberOfDrafts: defaultNumberOfDrafts },
    appliedPreset: null,
    leagueYearSettings: defaultSettings.settings,
    drafts: defaultSettings.drafts,
    visitedSteps: ['basics']
  };
}

// Bump these whenever a page's saved form changes shape, including the settings and drafts requests inside it, so that
// forms saved by the old shape are thrown away rather than loaded. leagueCreationForm.test.ts fails as a reminder.
export const createLeagueFormVersion = 2;
export const createConferenceFormVersion = 1;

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
