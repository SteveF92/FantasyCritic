import { describe, expect, it } from 'vitest';
import {
  defaultLeagueGameFilters,
  defaultMasterGameFilters,
  filtersFromQuery,
  leagueGameMatchesFilters,
  masterGameMatchesFilters,
  queryFromFilters,
  sameQuery,
  type MasterGameFilters
} from '@/utilities/masterGameFilters';

const noFilters = defaultMasterGameFilters();

function game(overrides: Partial<Parameters<typeof masterGameMatchesFilters>[0]> = {}) {
  return {
    gameName: 'Pokémon Legends',
    tags: ['NewGame', 'PlannedForEarlyAccess'],
    releaseDate: undefined,
    minimumReleaseDate: '2027-01-01',
    maximumReleaseDate: '2027-03-31',
    isReleased: false,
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

  // The game's window is January to March 2027.
  it('matches an unreleased game whose window overlaps the range, ends included', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2027-03-31', releaseDateTo: '2027-06-30' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2026-10-01', releaseDateTo: '2027-01-01' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2027-02-01', releaseDateTo: '2027-02-28' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2026-01-01', releaseDateTo: '2027-12-31' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2027-04-01', releaseDateTo: '2027-06-30' })).toBe(false);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2026-01-01', releaseDateTo: '2026-12-31' })).toBe(false);
  });

  it('leaves either end of the range open when it is not set', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2027-03-31' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateFrom: '2027-04-01' })).toBe(false);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateTo: '2027-01-01' })).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...noFilters, releaseDateTo: '2026-12-31' })).toBe(false);
  });

  it('matches a released game only when its release date is in the range', () => {
    const released = game({ releaseDate: '2027-02-10', minimumReleaseDate: '2027-01-01', maximumReleaseDate: '2027-03-31' });
    expect(masterGameMatchesFilters(released, { ...noFilters, releaseDateFrom: '2027-02-10', releaseDateTo: '2027-02-10' })).toBe(true);
    expect(masterGameMatchesFilters(released, { ...noFilters, releaseDateFrom: '2027-02-11' })).toBe(false);
  });

  it('leaves out released games when only unreleased ones are wanted', () => {
    expect(masterGameMatchesFilters(game(), { ...noFilters, unreleasedOnly: true })).toBe(true);
    expect(masterGameMatchesFilters(game({ isReleased: true }), { ...noFilters, unreleasedOnly: true })).toBe(false);
    expect(masterGameMatchesFilters(game({ isReleased: true }), noFilters)).toBe(true);
  });

  it('needs every filter at once', () => {
    const filters: MasterGameFilters = { ...noFilters, name: 'pokemon', tagNames: ['NewGame'], releaseDateFrom: '2027-02-15', unreleasedOnly: true };
    expect(masterGameMatchesFilters(game(), filters)).toBe(true);
    expect(masterGameMatchesFilters(game(), { ...filters, releaseDateFrom: '2027-05-01' })).toBe(false);
    expect(masterGameMatchesFilters(game({ isReleased: true }), filters)).toBe(false);
  });
});

describe('leagueGameMatchesFilters', () => {
  const noLeagueFilters = defaultLeagueGameFilters();
  const eligible = { isEligible: true, isEligibleInOpenSlot: false, taken: false };
  const eligibleInOpenSlot = { isEligible: true, isEligibleInOpenSlot: true, taken: false };
  const ineligible = { isEligible: false, isEligibleInOpenSlot: false, taken: false };
  const taken = { ...eligible, taken: true };

  it('matches every game with no filters', () => {
    for (const leagueGame of [eligible, eligibleInOpenSlot, ineligible, taken]) {
      expect(leagueGameMatchesFilters(leagueGame, noLeagueFilters)).toBe(true);
    }
  });

  it.each([
    ['eligibleOnly', [true, true, false]],
    ['eligibleInOpenSlotOnly', [false, true, false]],
    ['ineligibleOnly', [false, false, true]]
  ] as const)('matches %s', (eligibility, expected) => {
    const matches = [eligible, eligibleInOpenSlot, ineligible].map((leagueGame) => leagueGameMatchesFilters(leagueGame, { ...noLeagueFilters, eligibility }));
    expect(matches).toEqual(expected);
  });

  it('matches games by whether they are taken', () => {
    expect(leagueGameMatchesFilters(taken, { ...noLeagueFilters, takenStatus: 'taken' })).toBe(true);
    expect(leagueGameMatchesFilters(eligible, { ...noLeagueFilters, takenStatus: 'taken' })).toBe(false);
    expect(leagueGameMatchesFilters(taken, { ...noLeagueFilters, takenStatus: 'notTaken' })).toBe(false);
    expect(leagueGameMatchesFilters(eligible, { ...noLeagueFilters, takenStatus: 'notTaken' })).toBe(true);
  });

  it('needs both filters at once', () => {
    expect(leagueGameMatchesFilters(taken, { eligibility: 'eligibleOnly', takenStatus: 'taken' })).toBe(true);
    expect(leagueGameMatchesFilters(taken, { eligibility: 'ineligibleOnly', takenStatus: 'taken' })).toBe(false);
  });
});

describe('filtersFromQuery', () => {
  const knownTags = new Set(['NewGame', 'Remake', 'Remaster']);

  it('reads every filter', () => {
    expect(filtersFromQuery({ name: 'zelda', tags: 'NewGame,Remake', match: 'any', from: '2027-03-01', to: '2027-03-31', unreleased: 'true' }, knownTags)).toEqual({
      name: 'zelda',
      tagNames: ['NewGame', 'Remake'],
      tagMatch: 'any',
      releaseDateFrom: '2027-03-01',
      releaseDateTo: '2027-03-31',
      unreleasedOnly: true
    });
  });

  it('gives no filters for an empty query', () => {
    expect(filtersFromQuery({}, knownTags)).toEqual(noFilters);
  });

  it('leaves out tags the site does not have, repeats, a bad match, a bad date and a bad unreleased', () => {
    expect(filtersFromQuery({ tags: 'NewGame,Nonsense,NewGame', match: 'some', from: 'March', to: '2027-3-1', unreleased: 'yes' }, knownTags)).toEqual({ ...noFilters, tagNames: ['NewGame'] });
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
    const filters: MasterGameFilters = { name: 'zelda', tagNames: ['Remake', 'NewGame'], tagMatch: 'any', releaseDateFrom: '2027-03-01', releaseDateTo: '2027-03-31', unreleasedOnly: true };
    const query = queryFromFilters(filters);

    expect(query).toEqual({ name: 'zelda', tags: 'Remake,NewGame', match: 'any', from: '2027-03-01', to: '2027-03-31', unreleased: 'true' });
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