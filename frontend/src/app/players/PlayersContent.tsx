'use client';

import { useState, useEffect, useRef } from 'react';
import { useSearchParams, useRouter } from 'next/navigation';
import Image from 'next/image';
import { usePlayerSearch } from '@/features/players/hooks/usePlayerSearch';
import { useFeaturedPlayers, FEATURED_PLAYER_LEAGUES } from '@/features/players/hooks/useFeaturedPlayers';
import PlayerCard from '@/features/players/components/PlayerCard';
import FeaturedPlayerCard from '@/features/players/components/FeaturedPlayerCard';
import type { PlayerSearchResult } from '@/types/player';

const LEAGUE_FILTERS = ['All', 'Premier League', 'La Liga', 'Bundesliga', 'Serie A', 'Ligue 1'] as const;
type LeagueFilter = typeof LEAGUE_FILTERS[number];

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
  const [showDropdown, setShowDropdown] = useState(false);
  const [activeLeague, setActiveLeague] = useState<LeagueFilter>('All');
  const containerRef = useRef<HTMLDivElement>(null);

  // 300ms debounce for both autocomplete and full search
  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedQuery(input);
    }, 300);
    return () => clearTimeout(timer);
  }, [input]);

  // Close dropdown on outside click
  useEffect(() => {
    function handleOutsideClick(e: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) {
        setShowDropdown(false);
      }
    }
    document.addEventListener('mousedown', handleOutsideClick);
    return () => document.removeEventListener('mousedown', handleOutsideClick);
  }, []);

  const hasSearched = debouncedQuery.length >= 2;

  const { data: searchResults, isLoading: searchLoading, isError: searchError } = usePlayerSearch(debouncedQuery);
  const { players: featured, loading: featuredLoading } = useFeaturedPlayers();

  const dropdownResults: PlayerSearchResult[] = (searchResults ?? []).slice(0, 8);
  const showAutoDropdown = showDropdown && debouncedQuery.length >= 2;

  const filteredFeatured = activeLeague === 'All'
    ? featured
    : featured.filter(p => FEATURED_PLAYER_LEAGUES[p.externalPlayerId] === activeLeague);

  return (
    <main className="flex-1 bg-[#1a1a1a] min-h-screen">
      <div className="max-w-[1200px] mx-auto px-6 pt-10 pb-6">
        <h1
          className="text-2xl md:text-3xl uppercase text-white mb-6"
          style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
        >
          Players
        </h1>

        <div ref={containerRef} className="relative mb-8">
          <input
            type="text"
            value={input}
            onChange={(e) => {
              setInput(e.target.value);
              setShowDropdown(true);
            }}
            onFocus={() => setShowDropdown(true)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') setShowDropdown(false);
            }}
            placeholder="Search for a player..."
            role="combobox"
            aria-expanded={showAutoDropdown}
            aria-controls="search-listbox"
            aria-autocomplete="list"
            className="bg-[#242424] border border-[#333333] focus:border-[#e1ff57] focus:outline-none focus:ring-0 rounded-none px-4 py-3 text-white placeholder-[#999999] w-full transition-colors duration-200"
          />

          {/* Autocomplete dropdown */}
          {showAutoDropdown && (
            <div key={debouncedQuery} id="search-listbox" role="listbox" className="absolute top-full left-0 right-0 mt-1 bg-[#242424] border border-[#333333] rounded-lg shadow-xl z-50 overflow-hidden">
              {searchLoading && (
                <div className="px-4 py-3 text-sm text-[#999999]">Searching…</div>
              )}
              {!searchLoading && dropdownResults.length === 0 && (
                <div className="px-4 py-3 text-sm text-[#999999]">No players found</div>
              )}
              {dropdownResults.map((player, index) => (
                <div
                  key={player.externalPlayerId}
                  role="option"
                  aria-selected="false"
                  className="flex items-center gap-3 px-4 py-3 hover:bg-[#2a2a2a] cursor-pointer transition-colors opacity-0 animate-fade-up"
                  style={{ animationDelay: `${index * 40}ms` }}
                  onMouseDown={(e) => {
                    e.preventDefault();
                    router.push(`/players/${player.externalPlayerId}`);
                    setShowDropdown(false);
                  }}
                >
                  <div className="relative w-9 h-9 flex-shrink-0">
                    {player.photoUrl ? (
                      <Image
                        src={player.photoUrl}
                        alt={player.name}
                        fill
                        className="rounded-full object-cover bg-[#2a2a2a]"
                        
                      />
                    ) : (
                      <div className="w-9 h-9 rounded-full bg-[#2a2a2a] flex items-center justify-center text-[#999999] font-bold text-sm">
                        {player.name.charAt(0)}
                      </div>
                    )}
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="text-sm font-semibold text-white truncate">{player.name}</p>
                    <p className="text-xs text-[#999999] truncate">
                      {[player.position, player.clubName].filter(Boolean).join(' · ')}
                    </p>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>

        {/* Featured players — shown when no search query */}
        {!hasSearched && (
          <>
            <div className="flex flex-wrap items-center justify-between gap-3 mb-4">
              <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium">Featured Players</p>
              <div className="flex flex-wrap gap-2">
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
              <div>
                {Array.from({ length: 5 }).map((_, i) => <SkeletonRow key={i} />)}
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

        {hasSearched && searchLoading && (
          <div>
            {Array.from({ length: 5 }).map((_, i) => <SkeletonRow key={i} />)}
          </div>
        )}

        {hasSearched && searchError && (
          <p className="text-center text-[#ff4444] py-16 text-sm">
            Something went wrong. Please try again.
          </p>
        )}

        {hasSearched && !searchLoading && !searchError && searchResults?.length === 0 && (
          <p className="text-center text-[#999999] py-16 text-sm">
            No players found for &ldquo;{debouncedQuery}&rdquo;
          </p>
        )}

        {hasSearched && searchResults && searchResults.length > 0 && (
          <div key={debouncedQuery}>
            {searchResults.map((player, index) => (
              <PlayerCard key={player.externalPlayerId} player={player} index={index} />
            ))}
          </div>
        )}
      </div>
    </main>
  );
}
