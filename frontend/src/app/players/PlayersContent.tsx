'use client';

import { useState, useEffect } from 'react';
import { useSearchParams, useRouter } from 'next/navigation';
import { usePlayerSearch } from '@/features/players/hooks/usePlayerSearch';
import { useFeaturedPlayers, FEATURED_PLAYER_LEAGUES } from '@/features/players/hooks/useFeaturedPlayers';
import PlayerCard from '@/features/players/components/PlayerCard';
import FeaturedPlayerCard from '@/features/players/components/FeaturedPlayerCard';

const LEAGUE_FILTERS = ['All', 'Premier League', 'La Liga', 'Bundesliga', 'Serie A', 'Ligue 1'] as const;
type LeagueFilter = typeof LEAGUE_FILTERS[number];

function SkeletonCard() {
  return (
    <div className="bg-[#242424] rounded-xl overflow-hidden">
      <div className="aspect-[3/4] skeleton" />
    </div>
  );
}

function SkeletonRow() {
  return (
    <div className="flex items-center gap-4 py-4 border-b border-[#333333]">
      <div className="w-12 h-12 rounded-full skeleton flex-shrink-0 bg-[#242424]" />
      <div className="flex-1 space-y-2">
        <div className="h-3 skeleton rounded w-40" />
        <div className="h-2 skeleton rounded w-24" />
      </div>
    </div>
  );
}

export default function PlayersContent() {
  const searchParams = useSearchParams();
  const router = useRouter();
  const initialQ = searchParams.get('q') ?? '';
  const [input, setInput] = useState(initialQ);
  const [debouncedQuery, setDebouncedQuery] = useState(initialQ);
  const [activeLeague, setActiveLeague] = useState<LeagueFilter>('All');

  // 400ms debounce — slightly longer than before to reduce quota burn on fast typing
  useEffect(() => {
    const timer = setTimeout(() => setDebouncedQuery(input.trim()), 400);
    return () => clearTimeout(timer);
  }, [input]);

  const isSearching = debouncedQuery.length >= 4;

  const { data: searchResults, isLoading: searchLoading, isError: searchError, isFetching } = usePlayerSearch(debouncedQuery);
  const { players: featured, loading: featuredLoading } = useFeaturedPlayers();

  const filteredFeatured = activeLeague === 'All'
    ? featured
    : featured.filter(p => FEATURED_PLAYER_LEAGUES[p.externalPlayerId] === activeLeague);

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    const q = input.trim();
    if (q.length >= 4) {
      router.push(`/players?q=${encodeURIComponent(q)}`, { scroll: false });
    }
  }

  function handleClear() {
    setInput('');
    setDebouncedQuery('');
    router.push('/players', { scroll: false });
  }

  const resultCount = searchResults?.length ?? 0;
  const showResults = isSearching && !searchLoading;

  return (
    <main className="flex-1 bg-[#1a1a1a] min-h-screen">
      <div className="max-w-[1200px] mx-auto px-6 pt-10 pb-16">

        {/* Page heading */}
        <h1
          className="text-2xl md:text-3xl uppercase text-white mb-2"
          style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
        >
          Players
        </h1>
        <p className="text-xs text-[#555555] uppercase tracking-widest mb-6">
          Search the full API-Football database · 2023/24 season
        </p>

        {/* Search input */}
        <form onSubmit={handleSubmit} className="relative mb-8">
          <div className="flex items-stretch border border-[#333333] focus-within:border-[#e1ff57] transition-colors duration-200 rounded-xl overflow-hidden">
            {/* Search icon */}
            <div className="flex items-center pl-4 text-[#555555] flex-shrink-0">
              <svg width="16" height="16" viewBox="0 0 16 16" fill="none" aria-hidden="true">
                <circle cx="6.5" cy="6.5" r="5" stroke="currentColor" strokeWidth="1.5" />
                <path d="M10.5 10.5L14 14" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
              </svg>
            </div>

            <input
              type="text"
              value={input}
              onChange={e => setInput(e.target.value)}
              placeholder="Search players by name…"
              aria-label="Search players"
              autoComplete="off"
              className="flex-1 bg-transparent border-0 focus:outline-none focus:ring-0 text-white placeholder-[#555555] px-3 py-3.5 text-sm"
            />

            {/* Spinner while fetching */}
            {isFetching && (
              <div className="flex items-center pr-3">
                <div className="w-4 h-4 border-2 border-[#555555] border-t-[#e1ff57] rounded-full animate-spin" />
              </div>
            )}

            {/* Clear button */}
            {input.length > 0 && !isFetching && (
              <button
                type="button"
                onClick={handleClear}
                className="flex items-center pr-3 text-[#555555] hover:text-white transition-colors"
                aria-label="Clear search"
              >
                <svg width="14" height="14" viewBox="0 0 14 14" fill="none" aria-hidden="true">
                  <path d="M1 1L13 13M13 1L1 13" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
                </svg>
              </button>
            )}

            <button
              type="submit"
              className="bg-[#e1ff57] text-[#1a1a1a] font-bold px-5 text-xs uppercase tracking-widest hover:brightness-110 active:scale-95 transition-all flex-shrink-0"
            >
              Search
            </button>
          </div>

          {/* Search hint — only shown before first query */}
          {!isSearching && (
            <p className="text-[10px] text-[#444444] mt-2 uppercase tracking-widest">
              Type at least 4 characters to search
            </p>
          )}
        </form>

        {/* ── SEARCH RESULTS ── */}
        {isSearching && (
          <>
            {/* Loading skeleton */}
            {searchLoading && (
              <div>
                {Array.from({ length: 6 }).map((_, i) => <SkeletonRow key={i} />)}
              </div>
            )}

            {/* Error state */}
            {searchError && !searchLoading && (
              <div className="text-center py-16">
                <p className="text-[#ff4444] text-sm mb-2">Search unavailable right now.</p>
                <p className="text-[#555555] text-xs">The API may be temporarily rate-limited. Try again shortly.</p>
              </div>
            )}

            {/* Result count header + list */}
            {showResults && !searchError && (
              <>
                {resultCount > 0 ? (
                  <>
                    <div className="flex items-center justify-between mb-4">
                      <p className="text-xs uppercase tracking-widest text-[#999999]">
                        {resultCount} result{resultCount !== 1 ? 's' : ''} for
                        <span className="text-white ml-1">&ldquo;{debouncedQuery}&rdquo;</span>
                      </p>
                      <p className="text-[10px] text-[#444444] uppercase tracking-widest hidden sm:block">
                        API-Football · 2023/24
                      </p>
                    </div>
                    <div key={debouncedQuery}>
                      {searchResults!.map((player, index) => (
                        <PlayerCard
                          key={player.externalPlayerId}
                          player={player}
                          index={index}
                          showCompare
                        />
                      ))}
                    </div>
                  </>
                ) : (
                  <div className="text-center py-16">
                    <p className="text-[#999999] text-sm mb-2">
                      No players found for &ldquo;{debouncedQuery}&rdquo;
                    </p>
                    <p className="text-[#555555] text-xs">
                      Try a different spelling or a shorter name fragment.
                    </p>
                  </div>
                )}
              </>
            )}
          </>
        )}

        {/* ── FEATURED PLAYERS (shown when no search query) ── */}
        {!isSearching && (
          <>
            <div className="flex flex-wrap items-center justify-between gap-3 mb-4">
              <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium">Featured Players</p>
              <div className="flex flex-wrap gap-2 items-center">
                <span className="text-[10px] uppercase tracking-widest text-[#555555] border border-[#333333] px-2 py-0.5 rounded-full">
                  2023/24 Season
                </span>
                {LEAGUE_FILTERS.map(league => (
                  <button
                    key={league}
                    onClick={() => setActiveLeague(league)}
                    className={[
                      'text-xs px-3 py-1 rounded-full border transition-colors duration-150',
                      activeLeague === league
                        ? 'bg-[#e1ff57] text-[#1a1a1a] border-[#e1ff57] font-bold'
                        : 'bg-transparent text-[#999999] border-[#333333] hover:border-white hover:text-white',
                    ].join(' ')}
                  >
                    {league}
                  </button>
                ))}
              </div>
            </div>

            {featuredLoading ? (
              <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-4">
                {Array.from({ length: 8 }).map((_, i) => <SkeletonCard key={i} />)}
              </div>
            ) : (
              <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-4">
                {filteredFeatured.map((player, i) => (
                  <FeaturedPlayerCard key={player.externalPlayerId} player={player} index={i} />
                ))}
              </div>
            )}
          </>
        )}
      </div>
    </main>
  );
}
