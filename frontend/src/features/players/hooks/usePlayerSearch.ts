import { useQuery } from '@tanstack/react-query';
import { searchPlayers } from '@/services/playerService';

export function usePlayerSearch(query: string) {
  return useQuery({
    queryKey: ['players', 'search', query],
    queryFn: () => searchPlayers(query),
    enabled: query.length >= 2,
    staleTime: 5 * 60 * 1000, // 5 min
  });
}
