import { useMutation, useQueryClient } from '@tanstack/react-query';
import { addToShortlist, removeFromShortlist, updateNote } from '@/services/shortlistService';

export function useAddToShortlist(onError?: (error: Error) => void) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ externalPlayerId, note }: { externalPlayerId: number; note?: string }) =>
      addToShortlist(externalPlayerId, note),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['shortlist'] });
    },
    onError: onError ?? (() => {}),
  });
}

export function useRemoveFromShortlist(onError?: (error: Error) => void) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: number) => removeFromShortlist(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['shortlist'] });
    },
    onError: onError ?? (() => {}),
  });
}

export function useUpdateNote(onError?: (error: Error) => void) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, note }: { id: number; note: string | null }) => updateNote(id, note),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['shortlist'] });
    },
    onError: onError ?? (() => {}),
  });
}
