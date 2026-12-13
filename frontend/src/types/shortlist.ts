export interface ShortlistEntry {
  id: number;
  externalPlayerId: number;
  name: string;
  position: string | null;
  photoUrl: string | null;
  clubName: string | null;
  nationality: string | null;
  note: string | null;
  addedAt: string;
}
