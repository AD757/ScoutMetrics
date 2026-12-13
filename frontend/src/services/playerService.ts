import { apiFetch } from '@/lib/api';
import type { PlayerSearchResult, PlayerProfile, ComparisonResult } from '@/types/player';

export async function searchPlayers(query: string): Promise<PlayerSearchResult[]> {
  return apiFetch<PlayerSearchResult[]>(`/api/players?search=${encodeURIComponent(query)}`);
}

export async function getPlayerProfile(externalId: number): Promise<PlayerProfile> {
  return apiFetch<PlayerProfile>(`/api/players/${externalId}`);
}

export async function comparePlayers(idA: number, idB: number): Promise<ComparisonResult> {
  return apiFetch<ComparisonResult>(`/api/comparison?playerA=${idA}&playerB=${idB}`);
}

export async function getFeaturedPlayers(ids: number[]): Promise<PlayerProfile[]> {
  if (ids.length === 0) return [];
  return apiFetch<PlayerProfile[]>(`/api/players/featured?ids=${ids.join(',')}`);
}
