import { useQuery } from '@tanstack/react-query';
import { getPlayerProfile } from '@/services/playerService';

export function usePlayerProfile(externalId: number | null) {
  return useQuery({
    queryKey: ['players', 'profile', externalId],
    queryFn: () => getPlayerProfile(externalId!),
    enabled: externalId !== null,
    staleTime: 15 * 60 * 1000, // 15 min
  });
}
