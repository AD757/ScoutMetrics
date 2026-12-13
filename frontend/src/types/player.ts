export interface ComparisonResult {
  playerA: PlayerProfile;
  playerB: PlayerProfile;
}

export interface PlayerSearchResult {
  externalPlayerId: number;
  name: string;
  nationality: string;
  position: string | null;
  photoUrl: string | null;
  clubName: string | null;
  clubLogoUrl: string | null;
  season: number;
}

export interface PlayerProfile extends PlayerSearchResult {
  firstName: string;
  lastName: string;
  age: number;
  dateOfBirth: string | null;
  height: string | null;
  weight: string | null;
  league: string | null;
  appearances: number | null;
  goals: number | null;
  assists: number | null;
  minutesPlayed: number | null;
  yellowCards: number | null;
  redCards: number | null;
  rating: string | null;
  shotsTotalPerGame: number | null;
  keyPassesPerGame: number | null;
  dribbleSuccessRate: number | null;
}
