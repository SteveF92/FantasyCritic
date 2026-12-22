import { describe, expect, it } from 'vitest';
import { getLeaguesToRenew } from '@/utilities/leaguesToRenew';
import type { LeagueWithStatusViewModel } from '@/api/clients';

function league(changes: Partial<LeagueWithStatusViewModel> = {}): LeagueWithStatusViewModel {
  return { leagueID: 'league', isManager: true, conferenceID: null, testLeague: false, archived: false, years: [2026], ...changes } as LeagueWithStatusViewModel;
}

describe('getLeaguesToRenew', () => {
  it('finds a league last played the year before', () => {
    const leagues = [league(), league({ leagueID: 'older', years: [2024, 2025, 2026] })];
    expect(getLeaguesToRenew(leagues, 2027)).toEqual(leagues);
  });

  it.each([
    ['already started for the year', { years: [2026, 2027] }],
    ['last played two years before', { years: [2025] }],
    ['someone else manages', { isManager: false }],
    ['in a conference', { conferenceID: 'conference' }],
    ['a test league', { testLeague: true }],
    ['archived', { archived: true }]
  ])('leaves out a league that is %s', (_, changes: Partial<LeagueWithStatusViewModel>) => {
    expect(getLeaguesToRenew([league(changes)], 2027)).toEqual([]);
  });
});
