import { useQuery } from '@tanstack/react-query';
import { comparePlayers } from '@/services/playerService';

export function useComparison(idA: number | null, idB: number | null) {
  return useQuery({
    queryKey: ['comparison', idA, idB],
    queryFn: () => comparePlayers(idA!, idB!),
    enabled: idA !== null && idB !== null && idA !== idB,
    staleTime: 10 * 60 * 1000,
  });
}
