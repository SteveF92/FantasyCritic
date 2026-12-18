import { describe, expect, it } from 'vitest';
import { filtersFromQuery, masterGameMatchesFilters, queryFromFilters, sameQuery, type MasterGameFilters } from '@/utilities/masterGameFilters';

const noFilters: MasterGameFilters = { name: '', tagNames: [], tagMatch: 'all', releaseDate: null };

function game(overrides: Partial<Parameters<typeof masterGameMatchesFilters>[0]> = {}) {
  return {
    gameName: 'Pokémon Legends',
    tags: ['NewGame', 'PlannedForEarlyAccess'],
    releaseDate: undefined,
    minimumReleaseDate: '2027-01-01',
    maximumReleaseDate: '2027-03-31',
    ...overrides
  };
}

describe('masterGameMatchesFilters', () => {
  it('matches every game with no filters', () => {
    expect(masterGameMatchesFilters(game(), noFilters)).toBe(true);
  });

  it('matches part of the name, ignoring case and accents', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, name: 'pokemon leg' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, name: '  POKÉMON ' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, name: 'zelda' })).toBe(false);
  });

  it('no longer matches the name filter against tags or dates', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, name: 'NewGame' })).toBe(false);
    expect(masterGameMatchesFilters(game(), { ...noFilters, name: '2027' })).toBe(false);
  });

  it('needs any one selected tag when matching any', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, tagMatch: 'any', tagNames: ['Remake', 'NewGame'] })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, tagMatch: 'any', tagNames: ['Remake', 'Remaster'] })).toBe(false);
  });

  it('matches every game with no tags when matching any', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, tagMatch: 'any' })).toBe(true);
  });

  it('needs every selected tag', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, tagNames: ['NewGame'] })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, tagNames: ['NewGame', 'PlannedForEarlyAccess'] })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, tagNames: ['NewGame', 'Remake'] })).toBe(false);
  });

  it('matches an unreleased game whose window includes the date, ends included', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDate: '2027-01-01' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDate: '2027-02-15' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDate: '2027-03-31' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDate: '2027-04-01' })).toBe(false);
  });

  it('matches a released game only on its release date', () => {
    const released = game({ releaseDate: '2027-02-10', minimumReleaseDate: '2027-02-10', maximumReleaseDate: '2027-02-10' });
    expect(masterGameMatchesFilters(released, { ...noFilters, releaseDate: '2027-02-10' })).toBe(true);
    expect(masterGameMatchesFilters(released, { ...noFilters, releaseDate: '2027-02-11' })).toBe(false);
  });

  it('needs every filter at once', () => {
    expect(masterGameMatchesFilters(game(), { name: 'pokemon', tagNames: ['NewGame'], tagMatch: 'all', releaseDate: '2027-02-15' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { name: 'pokemon', tagNames: ['NewGame'], tagMatch: 'all', releaseDate: '2027-05-01' })).toBe(false);
  });
});

describe('filtersFromQuery', () => {
  const knownTags = new Set(['NewGame', 'Remake', 'Remaster']);

  it('reads every filter', () => {
    expect(filtersFromQuery({ name: 'zelda', tags: 'NewGame,Remake', match: 'any', date: '2027-03-01' }, knownTags)).toEqual({
      name: 'zelda',
      tagNames: ['NewGame', 'Remake'],
      tagMatch: 'any',
      releaseDate: '2027-03-01'
    });
  });

  it('gives no filters for an empty query', () => {
    expect(filtersFromQuery({}, knownTags)).toEqual(noFilters);
  });

  it('leaves out tags the site does not have, repeats, a bad match and a bad date', () => {
    expect(filtersFromQuery({ tags: 'NewGame,Nonsense,NewGame', match: 'some', date: 'March' }, knownTags)).toEqual({ ...noFilters, tagNames: ['NewGame'] });
  });

  it('takes the first of a repeated key', () => {
    expect(filtersFromQuery({ name: ['first', 'second'] }, knownTags).name).toBe('first');
  });
});

describe('queryFromFilters', () => {
  it('leaves out every filter at its default', () => {
    expect(queryFromFilters(noFilters)).toEqual({});
  });

  it('writes each filter that is set, and reads back the same', () => {
    const filters: MasterGameFilters = { name: 'zelda', tagNames: ['Remake', 'NewGame'], tagMatch: 'any', releaseDate: '2027-03-01' };
    const query = queryFromFilters(filters);

    expect(query).toEqual({ name: 'zelda', tags: 'Remake,NewGame', match: 'any', date: '2027-03-01' });
    expect(filtersFromQuery(query as Record<string, string>, new Set(['NewGame', 'Remake']))).toEqual(filters);
  });
});

describe('sameQuery', () => {
  it('ignores the order of keys and unset values', () => {
    expect(sameQuery({ a: '1', b: '2' }, { b: '2', a: '1', c: undefined })).toBe(true);
  });

  it('sees a different value', () => {
    expect(sameQuery({ a: '1' }, { a: '2' })).toBe(false);
  });
});