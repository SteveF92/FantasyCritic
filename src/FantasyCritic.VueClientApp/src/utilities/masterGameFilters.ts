import type { LocationQuery, LocationQueryRaw } from 'vue-router';

import type { MasterGameYearViewModel, PossibleMasterGameYearViewModel } from '@/api/clients';

export type TagMatch = 'all' | 'any';

export interface MasterGameFilters {
  // Part of the game's name, ignoring case and accents. Empty matches every game.
  name: string;
  // Tag names (not readable names). Empty matches every game.
  tagNames: string[];
  // Whether the game must have every one of tagNames, or any one of them.
  tagMatch: TagMatch;
  // ISO dates (yyyy-MM-dd), both ends included, the game could release between. Either may be null, for no bound on that side.
  releaseDateFrom: string | null;
  releaseDateTo: string | null;
  unreleasedOnly: boolean;
}

export type EligibilityFilter = 'eligibleOnly' | 'eligibleInOpenSlotOnly' | 'ineligibleOnly';
export type TakenStatusFilter = 'taken' | 'notTaken';

// The filters that only mean something for the games of one league. Null matches every game.
export interface LeagueGameFilters {
  eligibility: EligibilityFilter | null;
  takenStatus: TakenStatusFilter | null;
}

export function defaultMasterGameFilters(): MasterGameFilters {
  return { name: '', tagNames: [], tagMatch: 'all', releaseDateFrom: null, releaseDateTo: null, unreleasedOnly: false };
}

export function defaultLeagueGameFilters(): LeagueGameFilters {
  return { eligibility: null, takenStatus: null };
}

type FilterableGame = Pick<MasterGameYearViewModel, 'gameName' | 'tags' | 'releaseDate' | 'minimumReleaseDate' | 'maximumReleaseDate' | 'isReleased'>;
type FilterableLeagueGame = Pick<PossibleMasterGameYearViewModel, 'isEligible' | 'isEligibleInOpenSlot' | 'taken'>;

function normalize(text: string): string {
  return text
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase();
}

// A game with a release date releases on that date; one without could release on any date in its window. It could release
// between the two dates when that window overlaps them.
function couldReleaseBetween(game: FilterableGame, from: string | null, to: string | null): boolean {
  const earliest = game.releaseDate ?? game.minimumReleaseDate;
  const latest = game.releaseDate ?? game.maximumReleaseDate;
  return (!from || latest >= from) && (!to || earliest <= to);
}

export function masterGameMatchesFilters(game: FilterableGame, filters: MasterGameFilters): boolean {
  const name = normalize(filters.name.trim());
  if (name && !normalize(game.gameName).includes(name)) {
    return false;
  }

  const hasTag = (tagName: string) => game.tags.includes(tagName);
  const hasTags = filters.tagMatch === 'any' ? filters.tagNames.some(hasTag) : filters.tagNames.every(hasTag);
  if (filters.tagNames.length > 0 && !hasTags) {
    return false;
  }

  if (!couldReleaseBetween(game, filters.releaseDateFrom, filters.releaseDateTo)) {
    return false;
  }

  if (filters.unreleasedOnly && game.isReleased) {
    return false;
  }

  return true;
}

function matchesEligibility(game: FilterableLeagueGame, eligibility: EligibilityFilter | null): boolean {
  switch (eligibility) {
    case 'eligibleOnly':
      return game.isEligible;
    case 'eligibleInOpenSlotOnly':
      return game.isEligibleInOpenSlot;
    case 'ineligibleOnly':
      return !game.isEligible;
    case null:
      return true;
  }
}

export function leagueGameMatchesFilters(game: FilterableLeagueGame, filters: LeagueGameFilters): boolean {
  if (!matchesEligibility(game, filters.eligibility)) {
    return false;
  }

  return filters.takenStatus === null || game.taken === (filters.takenStatus === 'taken');
}

// The query string keys the filters use, so the page can keep any others it is given.
export const masterGameFilterQueryKeys = ['name', 'tags', 'match', 'from', 'to', 'unreleased'] as const;

function firstQueryValue(value: LocationQuery[string] | undefined): string | null {
  const first = Array.isArray(value) ? value[0] : value;
  return first ?? null;
}

function dateQueryValue(value: LocationQuery[string] | undefined): string | null {
  const date = firstQueryValue(value);
  return date && /^\d{4}-\d{2}-\d{2}$/.test(date) ? date : null;
}

// The filters a query string asks for. A tag the site doesn't have, or a date that isn't one, is left out.
export function filtersFromQuery(query: LocationQuery, knownTagNames: ReadonlySet<string>): MasterGameFilters {
  const tags = firstQueryValue(query.tags);
  return {
    name: firstQueryValue(query.name) ?? '',
    tagNames: tags ? [...new Set(tags.split(','))].filter((tagName) => knownTagNames.has(tagName)) : [],
    tagMatch: firstQueryValue(query.match) === 'any' ? 'any' : 'all',
    releaseDateFrom: dateQueryValue(query.from),
    releaseDateTo: dateQueryValue(query.to),
    unreleasedOnly: firstQueryValue(query.unreleased) === 'true'
  };
}

// The query string for the filters, leaving out each one that is at its default.
export function queryFromFilters(filters: MasterGameFilters): LocationQueryRaw {
  const query: LocationQueryRaw = {};
  if (filters.name) {
    query.name = filters.name;
  }

  if (filters.tagNames.length > 0) {
    query.tags = filters.tagNames.join(',');
  }

  // Kept with fewer than two tags too, where it changes nothing, so a reload shows the choice as it was left.
  if (filters.tagMatch !== 'all') {
    query.match = filters.tagMatch;
  }

  if (filters.releaseDateFrom) {
    query.from = filters.releaseDateFrom;
  }

  if (filters.releaseDateTo) {
    query.to = filters.releaseDateTo;
  }

  if (filters.unreleasedOnly) {
    query.unreleased = 'true';
  }

  return query;
}

// Whether two query strings say the same, whatever order their keys are in.
export function sameQuery(first: LocationQueryRaw, second: LocationQueryRaw): boolean {
  const normalize = (query: LocationQueryRaw) =>
    JSON.stringify(
      Object.entries(query)
        .filter(([, value]) => value !== undefined)
        .sort(([a], [b]) => a.localeCompare(b))
    );
  return normalize(first) === normalize(second);
}
