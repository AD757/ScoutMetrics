'use client';
import Link from 'next/link';
import PlayerPortrait from '@/components/ui/PlayerPortrait';
import type { PlayerProfile } from '@/types/player';

export function getInitials(name: string): string {
  return name.split(' ').map(n => n[0]).join('').slice(0, 2).toUpperCase();
}

export default function FeaturedPlayerCard({ player, index = 0 }: { player: PlayerProfile; index?: number }) {
  // Prioritise loading for the first 8 cards — they are above the fold on all viewport sizes
  const aboveFold = index < 8;

  return (
    <Link
      href={`/players/${player.externalPlayerId}`}
      className="group block bg-[#242424] rounded-xl overflow-hidden hover:-translate-y-1 transition-transform duration-300 cursor-pointer opacity-0 animate-fade-up"
      style={{ animationDelay: `${index * 50}ms` }}
    >
      <div className="relative aspect-[3/4] overflow-hidden">
        <div className="absolute inset-0 w-full h-full group-hover:scale-105 transition-transform duration-300 ease-out">
          <PlayerPortrait
            photoUrl={player.photoUrl}
            name={player.name}
            imageClassName="object-cover object-top"
            className="absolute inset-0 w-full h-full"
            priority={aboveFold}
          />
        </div>
        {/* Position badge */}
        <div className="absolute top-2 left-2 bg-[#1a1a1a]/80 text-[#999999] text-[10px] uppercase tracking-wider px-2 py-0.5 rounded z-10">
          {player.position ?? '—'}
        </div>
        {/* Gradient overlay */}
        <div className="absolute bottom-0 left-0 right-0 h-1/2 bg-gradient-to-t from-[#1a1a1a] to-transparent z-10" />
        {/* Text overlay */}
        <div className="absolute bottom-0 left-0 right-0 p-3 z-20 border-b-2 border-transparent group-hover:border-[#e1ff57] transition-colors duration-200">
          <p
            className="text-[#cccccc] group-hover:text-white transition-colors duration-200 text-sm leading-tight truncate"
            style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
          >
            {player.name}
          </p>
          <p className="text-[#999999] text-xs mt-0.5 truncate">{player.clubName ?? '—'}</p>
        </div>
      </div>
    </Link>
  );
}
