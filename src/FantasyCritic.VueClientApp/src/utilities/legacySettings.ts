import type { LeagueYearSettingsRequest } from '@/api/clients';
import { getAdvancedSettingDefaults, type GameMode } from '@/utilities/leagueCreationPresets';

// Settings that are still allowed but no longer recommended.
export type LegacySetting = 'scoringSystem' | 'ineligibleGameSystem';

// 1 point per point over 90.
const recommendedScoringSystem = 'LinearPositive';

// A One Shot league doesn't show how it handles ineligible games, so that one only counts for the other game modes.
export function legacySettings(settings: Pick<LeagueYearSettingsRequest, LegacySetting>, gameMode: GameMode): LegacySetting[] {
  const legacy: LegacySetting[] = [];
  if (settings.scoringSystem !== recommendedScoringSystem) {
    legacy.push('scoringSystem');
  }
  if (settings.ineligibleGameSystem === 'CaseByCase' && gameMode !== 'One Shot') {
    legacy.push('ineligibleGameSystem');
  }
  return legacy;
}

// The settings with each of the given legacy settings back on its default, which is never a legacy option.
export function withDefaultsFor<T extends Pick<LeagueYearSettingsRequest, LegacySetting>>(settings: T, legacy: LegacySetting[], year: number): T {
  const defaults = getAdvancedSettingDefaults(year);
  const changes: Partial<Pick<LeagueYearSettingsRequest, LegacySetting>> = {};
  for (const setting of legacy) {
    changes[setting] = defaults[setting];
  }
  return { ...settings, ...changes };
}
