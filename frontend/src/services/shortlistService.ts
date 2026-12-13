import { apiFetch } from '@/lib/api';
import type { ShortlistEntry } from '@/types/shortlist';

export async function getShortlist(): Promise<ShortlistEntry[]> {
  return apiFetch<ShortlistEntry[]>('/api/shortlist');
}

export async function addToShortlist(externalPlayerId: number, note?: string): Promise<ShortlistEntry> {
  return apiFetch<ShortlistEntry>('/api/shortlist', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ externalPlayerId, note: note ?? null }),
  });
}

export async function removeFromShortlist(id: number): Promise<void> {
  await apiFetch<void>(`/api/shortlist/${id}`, { method: 'DELETE' });
}

export async function updateNote(id: number, note: string | null): Promise<void> {
  await apiFetch<void>(`/api/shortlist/${id}/note`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ note }),
  });
}
