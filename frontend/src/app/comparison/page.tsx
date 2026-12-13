'use client';

import { useState, useEffect, useRef, Suspense } from 'react';
import Image from 'next/image';
import Link from 'next/link';
import { useSearchParams } from 'next/navigation';
import { usePlayerSearch } from '@/features/players/hooks/usePlayerSearch';
import { useComparison } from '@/features/comparison/hooks/useComparison';
import { useFeaturedPlayers } from '@/features/players/hooks/useFeaturedPlayers';
import { getPlayerProfile } from '@/services/playerService';
import type { PlayerSearchResult, PlayerProfile } from '@/types/player';

// --- Suggested pairs ---

const SUGGESTED_PAIRS = [
  { labelA: 'Mbappé',     idA: 278,    labelB: 'Haaland',   idB: 1100   },
  { labelA: 'Salah',      idA: 306,    labelB: 'Saka',      idB: 1460   },
  { labelA: 'Bellingham', idA: 129718, labelB: 'Musiala',   idB: 181812 },
  { labelA: 'Pedri',      idA: 133609, labelB: 'De Bruyne', idB: 629    },
];

// --- Drawer ---

interface DrawerProps {
  onSelect: (player: PlayerSearchResult) => void;
  onClose: () => void;
  excludedPlayerId?: number;
}

function SearchDrawer({ onSelect, onClose, excludedPlayerId }: DrawerProps) {
  const [input, setInput] = useState('');
  const [debouncedQuery, setDebouncedQuery] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);

  // Move focus to search input when drawer opens
  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  // Close on Escape key
  useEffect(() => {
    function handleKeyDown(e: KeyboardEvent) {
      if (e.key === 'Escape') onClose();
    }
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [onClose]);

  useEffect(() => {
    const timer = setTimeout(() => setDebouncedQuery(input), 300);
    return () => clearTimeout(timer);
  }, [input]);

  const { data: results, isLoading } = usePlayerSearch(debouncedQuery);
  const { players: featuredPlayers, loading: featuredLoading } = useFeaturedPlayers();

  function handlePick(player: PlayerSearchResult) {
    onSelect(player);
    onClose();
  }

  const showSearch = debouncedQuery.length >= 2;

  // Filter excluded player from both suggestions and search results
  const filteredSuggestions = featuredPlayers.filter(
    p => p.externalPlayerId !== excludedPlayerId
  );
  const filteredResults = (results ?? []).filter(
    p => p.externalPlayerId !== excludedPlayerId
  );

  return (
    <>
      {/* Overlay */}
      <div
        className="fixed inset-0 bg-black/60 z-40"
        onClick={onClose}
      />
      {/* Drawer */}
      <div
        role="dialog"
        aria-modal="true"
        aria-label="Add a player"
        className="fixed inset-y-0 right-0 w-96 bg-[#1a1a1a] border-l border-[#333333] shadow-2xl z-50 flex flex-col animate-slide-in-right"
      >
        {/* Header */}
        <div className="px-6 py-4 border-b border-[#333333] flex items-center justify-between">
          <span className="font-semibold text-white">Add a player</span>
          <button
            onClick={onClose}
            className="text-[#999999] hover:text-white transition-colors text-xl leading-none"
            aria-label="Close drawer"
          >
            ×
          </button>
        </div>

        {/* Search input */}
        <div className="mx-6 mt-4">
          <input
            ref={inputRef}
            type="text"
            value={input}
            onChange={(e) => setInput(e.target.value)}
            placeholder="Search player…"
            className="bg-[#242424] border border-[#333333] rounded-xl px-4 py-3 text-white placeholder-[#999999] focus:border-[#e1ff57] focus:outline-none w-full transition-colors duration-200"
          />
        </div>

        {/* Results / Suggestions */}
        <div className="flex-1 overflow-y-auto mt-3">
          {/* Search results */}
          {showSearch && isLoading && (
            <p className="text-sm text-[#999999] px-6 py-3">Searching…</p>
          )}
          {showSearch && !isLoading && filteredResults.length === 0 && (
            <p className="text-xs text-[#999999] px-6 py-3">No results</p>
          )}
          {showSearch && filteredResults.length > 0 && filteredResults.map((player) => (
            <DrawerPlayerRow
              key={player.externalPlayerId}
              player={player}
              onPick={handlePick}
            />
          ))}

          {/* Featured suggestions — shown before user types */}
          {!showSearch && (
            <>
              <p className="text-xs uppercase tracking-widest text-[#e1ff57] px-6 py-2">Featured Players</p>
              {featuredLoading && (
                <p className="text-sm text-[#999999] px-6 py-3">Loading…</p>
              )}
              {!featuredLoading && filteredSuggestions.map((player) => (
                <DrawerPlayerRow
                  key={player.externalPlayerId}
                  player={player}
                  onPick={handlePick}
                />
              ))}
            </>
          )}
        </div>
      </div>
    </>
  );
}

interface DrawerPlayerRowProps {
  player: PlayerSearchResult;
  onPick: (player: PlayerSearchResult) => void;
}

function DrawerPlayerRow({ player, onPick }: DrawerPlayerRowProps) {
  return (
    <button
      className="w-full text-left bg-transparent border-0 cursor-pointer p-0"
      onClick={() => onPick(player)}
    >
      <div className="flex items-center gap-3 px-6 py-3 hover:bg-[#242424] transition-colors">
        <div className="relative w-10 h-10 flex-shrink-0">
          {player.photoUrl ? (
            <Image
              src={player.photoUrl}
              alt={player.name}
              fill
              sizes="40px"
              quality={90}
              className="rounded-full object-cover border border-[#333333]"
            />
          ) : (
            <div className="w-10 h-10 rounded-full bg-[#242424] border border-[#333333] flex items-center justify-center text-[#999999] font-bold text-sm">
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
        <span
          className="bg-[#e1ff57] text-[#1a1a1a] text-xs font-bold px-3 py-1 rounded-full flex-shrink-0 hover:opacity-90 hover:brightness-110 transition-opacity active:scale-95 transition-transform duration-100"
          aria-hidden="true"
        >
          Add
        </span>
      </div>
    </button>
  );
}

// --- Hero card (empty) ---

interface EmptyHeroCardProps {
  onAdd: () => void;
}

function EmptyHeroCard({ onAdd }: EmptyHeroCardProps) {
  return (
    <button
      className="w-full bg-[#242424] border border-dashed border-[#333333] rounded-xl h-24 cursor-pointer hover:border-[#999999] transition-all group flex flex-col items-center justify-center gap-1"
      onClick={onAdd}
    >
      <span className="text-3xl text-[#333333] group-hover:text-[#999999] transition-colors leading-none select-none">
        +
      </span>
      <p className="text-xs text-[#999999] group-hover:text-white transition-colors">
        Select a player
      </p>
    </button>
  );
}

// --- Hero card (filled) ---

interface FilledHeroCardProps {
  player: PlayerSearchResult;
  onClear: () => void;
  onAdd: () => void;
}

function FilledHeroCard({ player, onClear, onAdd }: FilledHeroCardProps) {
  return (
    <div className="relative w-full bg-[#242424] border border-[#333333] rounded-xl overflow-hidden">
      <div className="flex items-center gap-4 px-4 py-4">
        {/* Photo */}
        <div className="relative w-16 h-16 flex-shrink-0 bg-[#1a1a1a] rounded-lg overflow-hidden">
          {player.photoUrl ? (
            <Image
              src={player.photoUrl}
              alt={player.name}
              fill
              sizes="64px"
              quality={90}
              style={{ objectFit: 'contain', objectPosition: 'center' }}
            />
          ) : (
            <div className="absolute inset-0 flex items-center justify-center text-[#999999] font-black text-xl">
              {player.name.charAt(0)}
            </div>
          )}
        </div>
        {/* Info */}
        <div className="flex-1 min-w-0">
          <p className="font-black text-white text-lg leading-tight truncate"
             style={{ fontFamily: 'var(--font-anton, sans-serif)' }}>
            {player.name.toUpperCase()}
          </p>
          <p className="text-xs text-[#999999] mt-0.5 truncate">
            {[player.position, player.clubName].filter(Boolean).join(' · ')}
          </p>
        </div>
        {/* Actions */}
        <div className="flex items-center gap-2 flex-shrink-0">
          <button
            onClick={onAdd}
            className="text-xs text-[#999999] hover:text-white border border-[#333333] hover:border-[#555] px-3 py-1.5 rounded-xl transition-colors"
            aria-label="Change player"
          >
            Change
          </button>
          <button
            className="text-[#555] hover:text-[#ff4444] w-7 h-7 flex items-center justify-center transition-colors text-lg"
            onClick={onClear}
            aria-label="Remove player"
          >
            ×
          </button>
        </div>
      </div>
    </div>
  );
}

// --- Suggested comparison pair card ---

interface SuggestedPairCardProps {
  labelA: string;
  labelB: string;
  onLoad: () => void;
  loading: boolean;
}

function SuggestedPairCard({ labelA, labelB, onLoad, loading }: SuggestedPairCardProps) {
  return (
    <button
      onClick={onLoad}
      disabled={loading}
      className="group flex items-center gap-2 px-4 py-3 bg-[#242424] border border-[#333333] rounded-xl hover:border-[#e1ff57] transition-all duration-150 text-left disabled:opacity-50 disabled:cursor-wait"
    >
      <span className="text-sm font-semibold text-white truncate">{labelA}</span>
      <span className="text-xs text-[#999999] flex-shrink-0">vs</span>
      <span className="text-sm font-semibold text-white truncate">{labelB}</span>
    </button>
  );
}

// --- Progress bar for stat rows ---

interface StatProgressBarProps {
  valueA: number;
  valueB: number;
  side: 'a' | 'b';
  winnerSide: 'a' | 'b' | 'none';
  mounted: boolean;
}

function StatProgressBar({ valueA, valueB, side, winnerSide, mounted }: StatProgressBarProps) {
  const total = valueA + valueB;
  const pctA = total === 0 ? 50 : (valueA / total) * 100;
  const pctB = 100 - pctA;
  const pct = side === 'a' ? pctA : pctB;
  const isWinner = (side === 'a' && winnerSide === 'a') || (side === 'b' && winnerSide === 'b');
  const realWidth = `${pct.toFixed(1)}%`;

  return (
    <div className={`h-0.5 rounded-full mt-1 overflow-hidden ${side === 'a' ? 'ml-auto' : ''}`} style={{ width: '100%', maxWidth: '100%' }}>
      <div
        className="h-full rounded-full transition-[width] duration-700 ease-out"
        style={{
          width: mounted ? realWidth : '0%',
          background: isWinner ? '#e1ff57' : '#333333',
          float: side === 'a' ? 'right' : 'left',
        }}
      />
    </div>
  );
}

// --- Stat row ---

function higher(a: number | null | undefined, b: number | null | undefined): 'a' | 'b' | 'none' {
  if (a == null || b == null) return 'none';
  if (a > b) return 'a';
  if (b > a) return 'b';
  return 'none';
}

interface StatRowProps {
  label: string;
  valueA: number | null | undefined;
  valueB: number | null | undefined;
  format?: (v: number) => string;
  index?: number;
  mounted: boolean;
}

function StatRow({ label, valueA, valueB, format, index = 0, mounted }: StatRowProps) {
  const h = higher(valueA, valueB);
  const fmt = format ?? ((v: number) => String(v));

  return (
    <div
      className="grid grid-cols-[1fr_100px_1fr] sm:grid-cols-[1fr_140px_1fr] items-center py-5 px-6 border-b border-[#333333] last:border-0 hover:bg-[#2a2a2a] transition-colors duration-150 opacity-0 animate-fade-up"
      style={{ animationDelay: `${index * 50}ms` }}
    >
      {/* Player A value */}
      <div className="text-right">
        <span
          className={
            h === 'a'
              ? 'text-[#e1ff57] font-black text-2xl tabular-nums'
              : 'text-[#999999] text-xl tabular-nums font-medium'
          }
          style={{ fontVariantNumeric: 'tabular-nums' }}
        >
          {valueA != null ? fmt(valueA) : '—'}
        </span>
        {valueA != null && valueB != null && (
          <StatProgressBar valueA={valueA} valueB={valueB} side="a" winnerSide={h} mounted={mounted} />
        )}
      </div>

      {/* Label */}
      <span className="text-xs uppercase tracking-widest text-[#999999] text-center px-2 break-words">
        {label}
      </span>

      {/* Player B value */}
      <div className="text-left">
        <span
          className={
            h === 'b'
              ? 'text-[#e1ff57] font-black text-2xl tabular-nums'
              : 'text-[#999999] text-xl tabular-nums font-medium'
          }
          style={{ fontVariantNumeric: 'tabular-nums' }}
        >
          {valueB != null ? fmt(valueB) : '—'}
        </span>
        {valueA != null && valueB != null && (
          <StatProgressBar valueA={valueA} valueB={valueB} side="b" winnerSide={h} mounted={mounted} />
        )}
      </div>
    </div>
  );
}

// --- Player name header above stats table ---

function PlayerNameHeader({ player }: { player: PlayerProfile }) {
  const initials = player.name
    .split(' ')
    .slice(0, 2)
    .map((n) => n.charAt(0).toUpperCase())
    .join('');

  return (
    <div className="flex flex-col items-center gap-2 text-center py-6">
      <div className="relative w-16 h-16">
        {player.photoUrl ? (
          <Image
            src={player.photoUrl}
            alt={player.name}
            fill
            sizes="64px"
            quality={90}
            className="rounded-full object-cover border-2 border-[#333333]"
          />
        ) : (
          <div className="w-16 h-16 rounded-full bg-[#242424] border-2 border-[#333333] flex items-center justify-center text-[#999999] text-xl font-black">
            {initials}
          </div>
        )}
      </div>
      <p className="font-black text-white text-base leading-tight">{player.name}</p>
      <p className="text-xs text-[#999999]">
        {[player.position, player.clubName].filter(Boolean).join(' · ')}
      </p>
    </div>
  );
}

// --- Main comparison content ---

function ComparisonContent() {
  const searchParams = useSearchParams();
  const [selectedA, setSelectedA] = useState<PlayerSearchResult | null>(null);
  const [selectedB, setSelectedB] = useState<PlayerSearchResult | null>(null);
  const [drawerTarget, setDrawerTarget] = useState<'a' | 'b' | null>(null);
  const [mounted, setMounted] = useState(false);
  const [pairLoading, setPairLoading] = useState(false);

  useEffect(() => {
    const timer = setTimeout(() => setMounted(true), 50);
    return () => clearTimeout(timer);
  }, []);

  useEffect(() => {
    if (!mounted) return;
    const rawA = searchParams.get('a');
    if (!rawA) return;
    const idA = parseInt(rawA, 10);
    if (isNaN(idA)) return;
    getPlayerProfile(idA)
      .then((profile) => setSelectedA(profile))
      .catch(() => { /* user can search manually */ });
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [mounted]);

  const idA = selectedA?.externalPlayerId ?? null;
  const idB = selectedB?.externalPlayerId ?? null;

  const { data: comparison, isLoading, isError } = useComparison(idA, idB);

  function handleDrawerSelect(player: PlayerSearchResult) {
    if (drawerTarget === 'a') {
      setSelectedA(player);
    } else if (drawerTarget === 'b') {
      setSelectedB(player);
    }
    setDrawerTarget(null);
  }

  async function handleSuggestedPair(idPairA: number, idPairB: number) {
    setPairLoading(true);
    try {
      const profileA = await getPlayerProfile(idPairA);
      const profileB = await getPlayerProfile(idPairB);
      setSelectedA(profileA);
      setSelectedB(profileB);
    } catch {
      // silently fail — user can select manually
    } finally {
      setPairLoading(false);
    }
  }

  const neitherSelected = !selectedA && !selectedB;

  return (
    <main className="flex-1 bg-[#1a1a1a]">
      <div className="max-w-[1200px] mx-auto px-6 py-10">
        {/* Back navigation */}
        <Link href="/players" className="text-xs text-[#999999] hover:text-white transition-colors inline-block mb-6">
          ← Players
        </Link>

        <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium mb-2">Player Comparison</p>
        <p className="text-xs text-[#555555] uppercase tracking-widest mb-6">2023/24 Season · Side-by-side statistics</p>

        {/* Two hero cards */}
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-6 mb-8">
          {/* Card A */}
          {selectedA ? (
            <FilledHeroCard
              player={selectedA}
              onClear={() => setSelectedA(null)}
              onAdd={() => setDrawerTarget('a')}
            />
          ) : (
            <EmptyHeroCard onAdd={() => setDrawerTarget('a')} />
          )}

          {/* Card B */}
          {selectedB ? (
            <FilledHeroCard
              player={selectedB}
              onClear={() => setSelectedB(null)}
              onAdd={() => setDrawerTarget('b')}
            />
          ) : (
            <EmptyHeroCard onAdd={() => setDrawerTarget('b')} />
          )}
        </div>

        {/* Reset button — shown when at least one player is selected */}
        {(selectedA || selectedB) && (
          <div className="flex justify-end mb-2">
            <button
              onClick={() => { setSelectedA(null); setSelectedB(null); }}
              className="text-xs text-[#999999] hover:text-white transition-colors"
            >
              Reset comparison
            </button>
          </div>
        )}

        {/* Suggested pairs — only shown when neither player is selected */}
        {neitherSelected && (
          <div className="mb-8">
            <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium mb-3">Try a comparison</p>
            <div className="grid grid-cols-2 sm:grid-cols-4 gap-3">
              {SUGGESTED_PAIRS.map((pair) => (
                <SuggestedPairCard
                  key={`${pair.idA}-${pair.idB}`}
                  labelA={pair.labelA}
                  labelB={pair.labelB}
                  loading={pairLoading}
                  onLoad={() => handleSuggestedPair(pair.idA, pair.idB)}
                />
              ))}
            </div>
          </div>
        )}

        {/* Loading */}
        {isLoading && idA !== null && idB !== null && idA !== idB && (
          <div className="text-center text-[#999999] text-sm py-16">
            Loading comparison…
          </div>
        )}

        {/* Error */}
        {isError && (
          <div className="text-center text-[#ff4444] text-sm py-16">
            Could not load comparison. One or both players may not have data available.
          </div>
        )}

        {/* Stats table */}
        {comparison && (
          <div className="bg-[#242424] border border-[#333333] rounded-2xl mt-8 overflow-hidden animate-scale-in">
            {/* Player name headers */}
            <div className="grid grid-cols-[1fr_100px_1fr] sm:grid-cols-[1fr_140px_1fr] border-b border-[#333333]">
              <PlayerNameHeader player={comparison.playerA} />
              <div className="flex items-center justify-center">
                <span className="text-xs uppercase tracking-widest text-[#999999]">vs</span>
              </div>
              <PlayerNameHeader player={comparison.playerB} />
            </div>

            {/* Stat rows */}
            <StatRow label="Appearances" valueA={comparison.playerA.appearances} valueB={comparison.playerB.appearances} index={0} mounted={mounted} />
            <StatRow label="Goals" valueA={comparison.playerA.goals} valueB={comparison.playerB.goals} index={1} mounted={mounted} />
            <StatRow label="Assists" valueA={comparison.playerA.assists} valueB={comparison.playerB.assists} index={2} mounted={mounted} />
            <StatRow label="Minutes" valueA={comparison.playerA.minutesPlayed} valueB={comparison.playerB.minutesPlayed} index={3} mounted={mounted} />
            <StatRow label="Yellow Cards" valueA={comparison.playerA.yellowCards} valueB={comparison.playerB.yellowCards} index={4} mounted={mounted} />
            <StatRow label="Red Cards" valueA={comparison.playerA.redCards} valueB={comparison.playerB.redCards} index={5} mounted={mounted} />
            <StatRow
              label="Rating"
              valueA={comparison.playerA.rating != null ? parseFloat(comparison.playerA.rating) : null}
              valueB={comparison.playerB.rating != null ? parseFloat(comparison.playerB.rating) : null}
              format={(v) => v.toFixed(2)}
              index={6}
              mounted={mounted}
            />
            <StatRow
              label="Shots/Game"
              valueA={comparison.playerA.shotsTotalPerGame}
              valueB={comparison.playerB.shotsTotalPerGame}
              format={(v) => v.toFixed(2)}
              index={7}
              mounted={mounted}
            />
            <StatRow
              label="Key Passes/Game"
              valueA={comparison.playerA.keyPassesPerGame}
              valueB={comparison.playerB.keyPassesPerGame}
              format={(v) => v.toFixed(2)}
              index={8}
              mounted={mounted}
            />
            <StatRow
              label="Dribble Success %"
              valueA={comparison.playerA.dribbleSuccessRate}
              valueB={comparison.playerB.dribbleSuccessRate}
              format={(v) => `${v.toFixed(1)}%`}
              index={9}
              mounted={mounted}
            />
          </div>
        )}

        {!comparison && !isLoading && !isError && (
          <p className="text-center text-[#999999] text-sm mt-8">
            Select two different players above to see a side-by-side comparison.
          </p>
        )}
      </div>

      {/* Search drawer */}
      {drawerTarget !== null && (
        <SearchDrawer
          onSelect={handleDrawerSelect}
          onClose={() => setDrawerTarget(null)}
          excludedPlayerId={
            drawerTarget === 'a'
              ? (selectedB?.externalPlayerId)
              : (selectedA?.externalPlayerId)
          }
        />
      )}
    </main>
  );
}

export default function ComparisonPage() {
  return (
    <Suspense>
      <ComparisonContent />
    </Suspense>
  );
}
