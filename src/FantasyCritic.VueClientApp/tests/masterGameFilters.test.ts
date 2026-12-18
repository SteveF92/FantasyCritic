import { describe, expect, it } from 'vitest';
import { masterGameMatchesFilters, type MasterGameFilters } from '@/utilities/masterGameFilters';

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
