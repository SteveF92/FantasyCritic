// A conference player in one of the lists of Assign Players. Someone in two leagues is in both of their lists.
export interface AssignedPlayer {
  // Unique across the lists, wherever the player is moved.
  entryID: string;
  userID: string;
  displayName: string;
}

export interface LeagueAssignment {
  leagueID: string;
  leagueName: string;
  locked: boolean;
  draftStarted: boolean;
  collapsed: boolean;
  players: AssignedPlayer[];
}
