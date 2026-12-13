import { useQuery } from '@tanstack/react-query';
import { getShortlist } from '@/services/shortlistService';

export function useShortlist() {
  return useQuery({
    queryKey: ['shortlist'],
    queryFn: getShortlist,
    staleTime: 5 * 60 * 1000,
  });
}
