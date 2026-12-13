'use client';

import { useState } from 'react';
import Image from 'next/image';
import Link from 'next/link';
import { usePlayerProfile } from '@/features/players/hooks/usePlayerProfile';
import { useShortlist } from '@/features/shortlist/hooks/useShortlist';
import { useAddToShortlist, useRemoveFromShortlist } from '@/features/shortlist/hooks/useShortlistMutations';
import AnimatedStat from './AnimatedStat';
import StatRow from '@/components/ui/StatRow';

interface Props {
  externalId: number | null;
}

export default function PlayerProfileClient({ externalId }: Props) {
  const [addError, setAddError] = useState<string | null>(null);
  const { data: player, isLoading, isError } = usePlayerProfile(externalId);
  const { data: shortlistEntries } = useShortlist();
  const addToShortlist = useAddToShortlist((err) => {
    if (err.message.includes('409')) {
      setAddError('Already on shortlist');
    } else {
      setAddError('Failed to add to shortlist. Try again.');
    }
  });
  const removeFromShortlist = useRemoveFromShortlist();

  const shortlistEntry = shortlistEntries?.find((e) => e.externalPlayerId === externalId) ?? null;

  if (externalId === null) {
    return (
      <main className="flex-1 bg-[#1a1a1a] max-w-[1200px] mx-auto px-6 py-8">
        <p className="text-[#ff4444]">Invalid player ID.</p>
        <Link href="/players" className="text-[#999999] hover:text-white mt-4 inline-block">
          ← Back to search
        </Link>
      </main>
    );
  }

  if (isLoading) {
    return (
      <main className="flex-1 bg-[#1a1a1a]">
        <div className="bg-[#1a1a1a] py-12">
          <div className="max-w-[1200px] mx-auto px-6 flex gap-10 items-end">
            <div className="hidden md:block w-[240px] h-[300px] skeleton rounded-xl flex-shrink-0" />
            <div className="w-[160px] h-[200px] md:hidden skeleton rounded-xl flex-shrink-0" />
            <div className="flex-1 space-y-3">
              <div className="h-3 skeleton rounded w-24" />
              <div className="h-16 skeleton rounded w-64" />
              <div className="h-4 skeleton rounded w-40" />
            </div>
          </div>
        </div>
        <div className="max-w-[1200px] mx-auto px-6 mt-10">
          <div className="flex gap-8">
            {Array.from({ length: 4 }).map((_, i) => (
              <div key={i} className="h-16 w-24 skeleton rounded" />
            ))}
          </div>
        </div>
      </main>
    );
  }

  if (isError || !player) {
    return (
      <main className="flex-1 bg-[#1a1a1a] max-w-[1200px] mx-auto px-6 py-8">
        <p className="text-[#ff4444]">Player not found or an error occurred.</p>
        <Link href="/players" className="text-[#999999] hover:text-white mt-4 inline-block">
          ← Back to search
        </Link>
      </main>
    );
  }

  const initials = player.name
    .split(' ')
    .slice(0, 2)
    .map((n) => n.charAt(0).toUpperCase())
    .join('');

  const hasAttacking =
    player.goals !== null || player.assists !== null || player.shotsTotalPerGame !== null;

  const hasPerformance =
    player.rating !== null || player.keyPassesPerGame !== null || player.dribbleSuccessRate !== null;

  const hasDiscipline =
    player.yellowCards !== null || player.redCards !== null;

  const noStats =
    player.goals === null &&
    player.assists === null &&
    player.appearances === null &&
    player.minutesPlayed === null;

  return (
    <main className="flex-1 bg-[#1a1a1a]">
      {/* Hero section */}
      <div className="bg-[#1a1a1a]">
        <div className="max-w-[1200px] mx-auto px-6">
          <div className="flex flex-col md:flex-row gap-6 md:gap-16 items-center md:items-end py-8 md:py-16">

            {/* Photo — left on desktop, top on mobile, fixed size */}
            <div className="flex-shrink-0 w-[200px] h-[240px] md:w-[260px] md:h-[320px] relative bg-[#242424] rounded-xl overflow-hidden">
              {player.photoUrl ? (
                <Image
                  src={player.photoUrl}
                  alt={player.name}
                  fill
                  sizes="(max-width: 768px) 200px, 260px"
                  quality={90}
                  className="object-cover object-top"
                  priority
                />
              ) : (
                <div className="absolute inset-0 flex items-center justify-center text-[#999999] text-5xl font-black">
                  {initials}
                </div>
              )}
            </div>

            {/* Info — right on desktop */}
            <div className="flex-1 min-w-0 opacity-0 animate-slide-up-fade">
              <Link
                href="/players"
                className="text-xs text-[#999999] hover:text-white transition-colors inline-block mb-4"
              >
                ← Players
              </Link>

              {(player.nationality || player.position) && (
                <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium mb-2">
                  {[player.nationality, player.position].filter(Boolean).join(' · ')}
                </p>
              )}

              <h1
                className="text-4xl md:text-7xl uppercase leading-none text-white"
                style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
              >
                {player.name}
              </h1>

              {/* Club row */}
              <div className="flex flex-wrap items-center gap-2 mt-3">
                {player.clubLogoUrl && player.clubName && (
                  <Image
                    src={player.clubLogoUrl}
                    alt={player.clubName}
                    width={20}
                    height={20}
                    
                  />
                )}
                {player.clubName && (
                  <span className="text-[#f0f0f0] text-sm font-medium">{player.clubName}</span>
                )}
                {player.nationality && (
                  <>
                    <span className="text-[#444]">·</span>
                    <span className="text-[#999999] text-sm">{player.nationality}</span>
                  </>
                )}
                {player.age != null && (
                  <>
                    <span className="text-[#444]">·</span>
                    <span className="text-[#999999] text-sm">{player.age} yrs</span>
                  </>
                )}
              </div>

              {/* Season badge */}
              <div className="mt-3">
                <span className="bg-[#242424] text-[#999999] text-xs px-3 py-1 rounded-full">
                  {`${player.season}/${String(player.season + 1).slice(2)}`}
                </span>
              </div>

              {/* Action buttons */}
              <div className="mt-6 flex flex-wrap items-center gap-3">
                {shortlistEntry ? (
                  <button
                    onClick={() => removeFromShortlist.mutate(shortlistEntry.id)}
                    disabled={removeFromShortlist.isPending}
                    className="border border-[#e1ff57] text-[#e1ff57] px-5 py-2.5 text-sm font-medium rounded-xl transition-all active:scale-95 disabled:opacity-50"
                  >
                    ✓ On Shortlist
                  </button>
                ) : (
                  <button
                    onClick={() => {
                      if (externalId !== null) {
                        setAddError(null);
                        addToShortlist.mutate(
                          { externalPlayerId: externalId },
                          { onSuccess: () => setAddError(null) }
                        );
                      }
                    }}
                    disabled={addToShortlist.isPending}
                    className="bg-[#e1ff57] text-[#1a1a1a] font-bold px-5 py-2.5 text-sm rounded-xl hover:brightness-110 transition-all active:scale-95 disabled:opacity-50"
                  >
                    {addToShortlist.isPending ? 'Adding…' : '+ Shortlist'}
                  </button>
                )}
                <Link
                  href={`/comparison?a=${externalId}`}
                  className="border border-[#444] text-white px-5 py-2.5 text-sm rounded-xl hover:border-white transition-colors"
                >
                  Compare
                </Link>
              </div>
              {addError && (
                <p className="text-[#ff4444] text-xs mt-2">{addError}</p>
              )}
            </div>

          </div>
        </div>
      </div>

      {/* Overview row */}
      {!noStats && (
        <div className="bg-[#242424] border-y border-[#333333]">
          <div className="max-w-[1200px] mx-auto px-6 py-4 flex flex-row flex-wrap">
            {player.appearances !== null && (
              <div className="w-1/2 sm:w-auto sm:flex-1 px-5 py-4 border-r border-b sm:border-b-0 border-[#333333]">
                <AnimatedStat value={player.appearances} className="text-3xl sm:text-4xl md:text-5xl font-black tabular-nums text-white" />
                <p className="text-[10px] sm:text-xs uppercase tracking-widest text-[#999999] mt-1">Appearances</p>
              </div>
            )}
            {player.goals !== null && (
              <div className="w-1/2 sm:w-auto sm:flex-1 px-5 py-4 sm:border-r border-b sm:border-b-0 border-[#333333]">
                <AnimatedStat value={player.goals} className="text-3xl sm:text-4xl md:text-5xl font-black tabular-nums text-white" />
                <p className="text-[10px] sm:text-xs uppercase tracking-widest text-[#999999] mt-1">Goals</p>
              </div>
            )}
            {player.assists !== null && (
              <div className="w-1/2 sm:w-auto sm:flex-1 px-5 py-4 border-r border-[#333333]">
                <AnimatedStat value={player.assists} className="text-3xl sm:text-4xl md:text-5xl font-black tabular-nums text-white" />
                <p className="text-[10px] sm:text-xs uppercase tracking-widest text-[#999999] mt-1">Assists</p>
              </div>
            )}
            {player.minutesPlayed !== null && (
              <div className="w-1/2 sm:w-auto sm:flex-1 px-5 py-4">
                <AnimatedStat value={player.minutesPlayed} className="text-3xl sm:text-4xl md:text-5xl font-black tabular-nums text-white" />
                <p className="text-[10px] sm:text-xs uppercase tracking-widest text-[#999999] mt-1">Minutes</p>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Detailed stats */}
      <div className="max-w-[1200px] mx-auto px-6 py-10">
        <div className="flex items-center gap-3 mb-8">
          <p className="text-xs uppercase tracking-widest text-[#999999]">
            {player.season}/{String(player.season + 1).slice(2)} Season Statistics
          </p>
          <span className="text-[10px] uppercase tracking-widest text-[#555555] border border-[#333333] px-2 py-0.5 rounded-full flex-shrink-0">
            {player.season}/{String(player.season + 1).slice(2)}
          </span>
        </div>

        {noStats ? (
          <p className="text-[#999999] text-sm">No statistics available for this season.</p>
        ) : (
          <>
            {hasAttacking && (
              <>
                <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium mb-4">Attacking</p>
                {player.goals !== null && (
                  <StatRow label="Goals" value={player.goals} highlight={(player.goals ?? 0) > 0} index={0} />
                )}
                {player.assists !== null && (
                  <StatRow label="Assists" value={player.assists} highlight={(player.assists ?? 0) > 0} index={1} />
                )}
                {player.shotsTotalPerGame !== null && (
                  <StatRow label="Shots/Game" value={player.shotsTotalPerGame.toFixed(2)} index={2} />
                )}
              </>
            )}

            {hasPerformance && (
              <>
                <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium mb-4 mt-8">Performance</p>
                {player.rating !== null && (
                  <StatRow label="Rating" value={parseFloat(player.rating).toFixed(2)} index={0} />
                )}
                {player.keyPassesPerGame !== null && (
                  <StatRow label="Key Passes/Game" value={player.keyPassesPerGame.toFixed(2)} index={1} />
                )}
                {player.dribbleSuccessRate !== null && (
                  <StatRow label="Dribble Success %" value={`${player.dribbleSuccessRate.toFixed(1)}%`} index={2} />
                )}
              </>
            )}

            {hasDiscipline && (
              <>
                <p className="text-xs uppercase tracking-widest text-[#e1ff57] font-medium mb-4 mt-8">Discipline</p>
                {player.yellowCards !== null && (
                  <StatRow label="Yellow Cards" value={player.yellowCards} index={0} />
                )}
                {player.redCards !== null && (
                  <StatRow label="Red Cards" value={player.redCards} index={1} />
                )}
              </>
            )}
          </>
        )}
      </div>
    </main>
  );
}
