import type { LocationQuery, LocationQueryRaw } from 'vue-router';

import type { MasterGameYearViewModel } from '@/api/clients';

export type TagMatch = 'all' | 'any';

export interface MasterGameFilters {
  // Part of the game's name, ignoring case and accents. Empty matches every game.
  name: string;
  // Tag names (not readable names). Empty matches every game.
  tagNames: string[];
  // Whether the game must have every one of tagNames, or any one of them.
  tagMatch: TagMatch;
  // An ISO date (yyyy-MM-dd) the game could release on. Null matches every game.
  releaseDate: string | null;
}

type FilterableGame = Pick<MasterGameYearViewModel, 'gameName' | 'tags' | 'releaseDate' | 'minimumReleaseDate' | 'maximumReleaseDate'>;

function normalize(text: string): string {
  return text
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase();
}

// A game with a release date releases on that date; one without could release on any date in its window.
function couldReleaseOn(game: FilterableGame, date: string): boolean {
  if (game.releaseDate) {
    return game.releaseDate === date;
  }

  return game.minimumReleaseDate <= date && date <= game.maximumReleaseDate;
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

  if (filters.releaseDate && !couldReleaseOn(game, filters.releaseDate)) {
    return false;
  }

  return true;
}

// The query string keys the filters use, so the page can keep any others it is given.
export const masterGameFilterQueryKeys = ['name', 'tags', 'match', 'date'] as const;

function firstQueryValue(value: LocationQuery[string] | undefined): string | null {
  const first = Array.isArray(value) ? value[0] : value;
  return first ?? null;
}

// The filters a query string asks for. A tag the site doesn't have, or a date that isn't one, is left out.
export function filtersFromQuery(query: LocationQuery, knownTagNames: ReadonlySet<string>): MasterGameFilters {
  const tags = firstQueryValue(query.tags);
  const date = firstQueryValue(query.date);
  return {
    name: firstQueryValue(query.name) ?? '',
    tagNames: tags ? [...new Set(tags.split(','))].filter((tagName) => knownTagNames.has(tagName)) : [],
    tagMatch: firstQueryValue(query.match) === 'any' ? 'any' : 'all',
    releaseDate: date && /^\d{4}-\d{2}-\d{2}$/.test(date) ? date : null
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

  if (filters.releaseDate) {
    query.date = filters.releaseDate;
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
