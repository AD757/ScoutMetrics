import { useQuery } from '@tanstack/react-query';
import { getFeaturedPlayers } from '@/services/playerService';
import { CACHE_VERSION } from '@/lib/queryClient';
import type { PlayerProfile } from '@/types/player';

export const FEATURED_IDS = [
  // Premier League
  1100,   // E. Haaland (Manchester City)
  306,    // Mohamed Salah (Liverpool)
  1460,   // B. Saka (Arsenal)
  631,    // P. Foden (Manchester City)
  629,    // K. De Bruyne (Manchester City)
  // La Liga
  278,    // Kylian Mbappé (Real Madrid)
  129718, // J. Bellingham (Real Madrid)
  762,    // Vinícius Jr (Real Madrid)
  133609, // Pedri (Barcelona)
  // Bundesliga
  184,    // H. Kane (Bayern München)
  181812, // J. Musiala (Bayern München)
  203224, // F. Wirtz (Bayer Leverkusen)
  // Serie A — Inter
  217,    // Lautaro Martínez (Inter) — verified id (was 723)
  21509,  // M. Thuram (Inter) — verified id (was 199077)
  30558,  // N. Barella (Inter) — verified id (was 19220)
  // Serie A — AC Milan
  22236,  // R. Leao (AC Milan) — verified id (was 2295)
  17,     // C. Pulisic (AC Milan) — verified id (was 1485)
  36902,  // T. Reijnders (AC Milan) — verified id (was 284541)
  // Serie A — Juventus
  30415,  // D. Vlahovic (Juventus) — verified id (was 521)
  339883, // K. Yildiz (Juventus) — verified id (was 350011)
  // Ligue 1 — PSG
  161904, // B. Barcola (Paris Saint Germain) — verified id (was 348981)
  41585,  // G. Ramos (Paris Saint Germain) — verified id (was 299918)
  9,      // A. Hakimi (Paris Saint Germain) — verified id (was 92)
  153,    // O. Dembélé (Paris Saint Germain) — new addition
];

export const FEATURED_PLAYER_LEAGUES: Record<number, string> = {
  // Premier League
  1100:   'Premier League',
  306:    'Premier League',
  1460:   'Premier League',
  631:    'Premier League',
  629:    'Premier League',
  // La Liga
  278:    'La Liga',
  129718: 'La Liga',
  762:    'La Liga',
  133609: 'La Liga',
  // Bundesliga
  184:    'Bundesliga',
  181812: 'Bundesliga',
  203224: 'Bundesliga',
  // Serie A
  217:    'Serie A',
  21509:  'Serie A',
  30558:  'Serie A',
  22236:  'Serie A',
  17:     'Serie A',
  36902:  'Serie A',
  30415:  'Serie A',
  339883: 'Serie A',
  // Ligue 1
  161904: 'Ligue 1',
  41585:  'Ligue 1',
  9:      'Ligue 1',
  153:    'Ligue 1',
};

export function useFeaturedPlayers(): { players: PlayerProfile[]; loading: boolean } {
  const { data, isLoading } = useQuery<PlayerProfile[]>({
    queryKey: ['featured-players', CACHE_VERSION, FEATURED_IDS],
    queryFn: () => getFeaturedPlayers(FEATURED_IDS),
    staleTime: 30 * 60 * 1000, // 30 minutes
  });

  return {
    players: data ?? [],
    loading: isLoading,
  };
}
