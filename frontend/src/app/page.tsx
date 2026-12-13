'use client';
import { useState } from 'react';
import { useRouter } from 'next/navigation';
import Image from 'next/image';
import Link from 'next/link';
import { useFeaturedPlayers, FEATURED_PLAYER_LEAGUES } from '@/features/players/hooks/useFeaturedPlayers';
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

export default function HomePage() {
  const [searchInput, setSearchInput] = useState('');
  const [activeLeague, setActiveLeague] = useState<LeagueFilter>('All');
  const router = useRouter();
  const { players, loading } = useFeaturedPlayers();

  function handleSearch(e: React.FormEvent) {
    e.preventDefault();
    if (searchInput.trim().length >= 2) {
      router.push(`/players?q=${encodeURIComponent(searchInput.trim())}`);
    }
  }

  const filteredPlayers = activeLeague === 'All'
    ? players
    : players.filter(p => FEATURED_PLAYER_LEAGUES[p.externalPlayerId] === activeLeague);

  const heroPlayers = players.slice(0, 3);

  return (
    <main className="flex-1 bg-[#1a1a1a]">
      {/* Hero section */}
      <section className="min-h-[70vh] bg-[#1a1a1a] flex items-center">
        <div className="grid grid-cols-1 md:grid-cols-2 gap-12 items-center max-w-[1200px] mx-auto px-6 py-16 w-full">
          {/* Left column */}
          <div>
            <span className="text-xs uppercase tracking-widest font-medium text-[#e1ff57]">
              Player Intelligence
            </span>
            <h1
              className="text-6xl md:text-8xl uppercase leading-none text-white mt-3"
              style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
            >
              <span className="block opacity-0 animate-fade-up" style={{ animationDelay: '0ms' }}>SEE THE GAME</span>
              <span className="block opacity-0 animate-fade-up" style={{ animationDelay: '120ms' }}>BEYOND THE</span>
              <span className="block opacity-0 animate-fade-up" style={{ animationDelay: '240ms' }}>NUMBERS.</span>
            </h1>
            <p className="text-[#999999] text-lg mt-6 max-w-sm opacity-0 animate-fade-up" style={{ animationDelay: '360ms' }}>
              Explore player performance, compare talent and build your scouting shortlist.
            </p>
            <p className="text-xs uppercase tracking-widest text-[#555555] mt-3 opacity-0 animate-fade-up" style={{ animationDelay: '420ms' }}>
              Statistics based on the 2023/24 season
            </p>
            <form onSubmit={handleSearch} className="mt-8 opacity-0 animate-fade-up" style={{ animationDelay: '480ms' }}>
              <div className="flex max-w-md border border-[#333333] focus-within:border-[#e1ff57] transition-colors duration-200 rounded-xl overflow-hidden">
                <input
                  value={searchInput}
                  onChange={e => setSearchInput(e.target.value)}
                  placeholder="Search for a player..."
                  className="flex-1 bg-[#242424] border-0 focus:outline-none focus:ring-0 text-white placeholder-[#999999] px-4 py-3"
                />
                <button
                  type="submit"
                  className="bg-[#e1ff57] text-[#1a1a1a] font-bold px-6 py-3 hover:brightness-110 transition-all active:scale-95 flex-shrink-0"
                >
                  Search
                </button>
              </div>
            </form>
          </div>

          {/* Right column — staggered featured player cards */}
          <div className="hidden md:block">
            <div className="relative min-h-[400px]">
              {!loading && heroPlayers.length > 0 && (
                <>
                  {/* Card 0 — top left, slight rotation */}
                  <div
                    className="absolute w-36 rounded-xl overflow-hidden bg-[#242424] opacity-0 animate-fade-up"
                    style={{ top: '0px', left: '20px', transform: 'rotate(-2deg)', zIndex: 1, animationDelay: '300ms' }}
                  >
                    <HeroCard player={heroPlayers[0]} />
                  </div>
                  {/* Card 1 — center, slightly larger */}
                  {heroPlayers.length > 1 && (
                    <div
                      className="absolute w-44 rounded-xl overflow-hidden bg-[#242424] opacity-0 animate-fade-up"
                      style={{ top: '40px', left: '130px', transform: 'rotate(0deg)', zIndex: 2, animationDelay: '450ms' }}
                    >
                      <HeroCard player={heroPlayers[1]} large />
                    </div>
                  )}
                  {/* Card 2 — bottom right, slight rotation */}
                  {heroPlayers.length > 2 && (
                    <div
                      className="absolute w-36 rounded-xl overflow-hidden bg-[#242424] opacity-0 animate-fade-up"
                      style={{ top: '100px', left: '290px', transform: 'rotate(1deg)', zIndex: 1, animationDelay: '600ms' }}
                    >
                      <HeroCard player={heroPlayers[2]} />
                    </div>
                  )}
                </>
              )}
              {loading && (
                <div className="absolute inset-0 flex items-center justify-center">
                  <div className="w-36 h-48 skeleton rounded-xl" />
                </div>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* Featured players strip */}
      <section className="bg-[#1a1a1a] pb-16 opacity-0 animate-fade-up" style={{ animationDelay: '560ms' }}>
        <div className="max-w-[1200px] mx-auto px-6 mb-5">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium">Featured Players</p>
            <div className="flex flex-wrap gap-2">
              {LEAGUE_FILTERS.map(league => (
                <button
                  key={league}
                  onClick={() => setActiveLeague(league)}
                  className={[
                    'text-xs px-3 py-1 rounded-full border transition-colors duration-150 active:scale-95 transition-transform duration-100',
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
        </div>
        <div className="max-w-[1200px] mx-auto px-6">
          <div className="grid grid-cols-2 sm:grid-cols-4 lg:grid-cols-6 gap-3">
            {loading
              ? Array.from({ length: 12 }).map((_, i) => <SkeletonCard key={i} />)
              : filteredPlayers.map((player, i) => <FeaturedPlayerCard key={player.externalPlayerId} player={player} index={i} />)
            }
          </div>
        </div>
      </section>

      {/* Footer strip */}
      <div className="border-t border-[#333333]">
        <p className="text-[#999999] text-xs text-center tracking-widest uppercase py-6">
          Premier League · La Liga · Bundesliga · Serie A · Ligue 1
        </p>
      </div>
    </main>
  );
}

interface HeroCardPlayer {
  externalPlayerId: number;
  name: string;
  clubName: string | null;
  photoUrl: string | null | undefined;
  goals?: number | null;
}

function HeroCard({ player, large }: { player: HeroCardPlayer; large?: boolean }) {
  return (
    <Link href={`/players/${player.externalPlayerId}`} className="block">
      <div className={`relative ${large ? 'aspect-[3/4]' : 'aspect-[3/4]'} bg-[#1a1a1a]`}>
        {player.photoUrl ? (
          <Image
            src={player.photoUrl}
            alt={player.name}
            fill
            sizes="(max-width: 768px) 0px, 176px"
            quality={90}
            className="object-cover object-top"
          />
        ) : (
          <div className="absolute inset-0 flex items-center justify-center text-[#999999] text-2xl font-black">
            {player.name.charAt(0)}
          </div>
        )}
        {/* Gradient overlay */}
        <div className="absolute bottom-0 left-0 right-0 h-1/2 bg-gradient-to-t from-[#1a1a1a] to-transparent" />
        {/* Text overlay */}
        <div className="absolute bottom-0 left-0 right-0 p-2">
          <p
            className="text-white text-xs leading-tight truncate"
            style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
          >
            {player.name}
          </p>
          {player.clubName && (
            <p className="text-[#999999] text-[10px] truncate">{player.clubName}</p>
          )}
        </div>
      </div>
    </Link>
  );
}
