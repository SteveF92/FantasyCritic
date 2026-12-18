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
