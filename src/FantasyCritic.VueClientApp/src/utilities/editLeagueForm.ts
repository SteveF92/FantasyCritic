import type { DraftSettingsRequest, LeagueYearSettingsRequest } from '@/api/clients';

// What Edit League's year sections hold, saved together.
export interface EditLeagueYearForm {
  leagueYearName: string;
  leagueYearSettings: LeagueYearSettingsRequest;
  // Null for a multi-draft league, whose drafts are edited on Manage Drafts.
  firstDraft: DraftSettingsRequest | null;
}

export type YearSectionKey = 'roster' | 'draft' | 'inSeason' | 'advanced';

// Each section's part of the form. A setting that isn't placed in another section counts as In-Season's.
function splitIntoSections(form: EditLeagueYearForm): Record<YearSectionKey, unknown> {
  const { slots, tags, scoringSystem, tiebreakSystem, releaseSystem, ineligibleGameSystem, counterPickDeadline, mightReleaseDroppableDate, allowMoveIntoIneligible, ...inSeason } =
    form.leagueYearSettings;
  return {
    roster: { leagueYearName: form.leagueYearName.trim(), slots, tags },
    draft: form.firstDraft,
    inSeason,
    advanced: { scoringSystem, tiebreakSystem, releaseSystem, ineligibleGameSystem, counterPickDeadline, mightReleaseDroppableDate, allowMoveIntoIneligible }
  };
}

// A value as it's compared: null, undefined and an emptied field are all missing, and a list of names, such as banned
// tags, is the same in any order.
function comparable(value: unknown): unknown {
  if (value === null || value === undefined || value === '') {
    return undefined;
  }
  if (Array.isArray(value)) {
    return value.every((item) => typeof item === 'string') ? value.toSorted() : value.map(comparable);
  }
  if (typeof value === 'object') {
    const fields = Object.entries(value).map(([key, field]) => [key, comparable(field)] as const);
    return Object.fromEntries(fields.filter(([, field]) => field !== undefined).toSorted(([first], [second]) => first.localeCompare(second)));
  }
  return value;
}

function isSame(first: unknown, second: unknown): boolean {
  return JSON.stringify(comparable(first)) === JSON.stringify(comparable(second));
}

export function changedSections(loaded: EditLeagueYearForm, current: EditLeagueYearForm): YearSectionKey[] {
  const loadedSections = splitIntoSections(loaded);
  const currentSections = splitIntoSections(current);
  return (Object.keys(loadedSections) as YearSectionKey[]).filter((key) => !isSame(loadedSections[key], currentSections[key]));
}
