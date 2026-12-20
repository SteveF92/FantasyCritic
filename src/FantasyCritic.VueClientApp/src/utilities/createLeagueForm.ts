import type { DraftSettingsRequest, LeagueYearSettingsRequest } from '@/api/clients';
import { computePreset, defaultNumberOfDrafts, type PresetInput } from '@/utilities/leagueCreationPresets';

// Bump this whenever the form below changes shape, including the settings and drafts requests inside it, so that forms
// saved by the old shape are thrown away rather than loaded. createLeagueForm.test.ts fails as a reminder.
export const createLeagueFormVersion = 1;

export interface CreateLeagueForm {
  leagueName: string;
  presetInput: PresetInput;
  appliedPreset: PresetInput | null;
  leagueYearSettings: LeagueYearSettingsRequest;
  drafts: DraftSettingsRequest[];
  publicLeague: boolean;
  testLeague: boolean;
  customRulesLeague: boolean;
  visitedSteps: string[];
}

export function buildDefaultCreateLeagueForm(year: number): CreateLeagueForm {
  const defaultGameMode = 'Standard';
  const defaultExperienceLevel = 'Standard';
  //We don't actually want to show a default number of players, but we have to choose something here to get default values for everything.
  //The code is just simpler if we can always assume that leagueYearSettings is valid.
  const defaultNumberOfPlayers = 6;
  const defaultSettings = computePreset(defaultGameMode, defaultExperienceLevel, defaultNumberOfPlayers, year);

  return {
    leagueName: '',
    presetInput: { playerCount: undefined, gameMode: defaultGameMode, experienceLevel: defaultExperienceLevel, numberOfDrafts: defaultNumberOfDrafts },
    appliedPreset: null,
    leagueYearSettings: defaultSettings.settings,
    drafts: defaultSettings.drafts,
    publicLeague: true,
    testLeague: false,
    customRulesLeague: false,
    visitedSteps: ['basics']
  };
}
