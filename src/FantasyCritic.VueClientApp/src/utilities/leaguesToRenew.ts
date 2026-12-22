import type { LeagueWithStatusViewModel } from '@/api/clients';

// The leagues that someone creating a league for the year may have meant to renew instead: theirs to renew, in use the
// year before, and not yet started for this one. Only the conference manager can renew a conference's leagues.
export function getLeaguesToRenew(leagues: LeagueWithStatusViewModel[], year: number): LeagueWithStatusViewModel[] {
  return leagues.filter((league) => league.isManager && !league.conferenceID && !league.testLeague && !league.archived && league.years.includes(year - 1) && !league.years.includes(year));
}
