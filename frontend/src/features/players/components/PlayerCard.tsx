import Link from 'next/link';
import Image from 'next/image';
import type { PlayerSearchResult } from '@/types/player';

function getInitials(name: string): string {
  return name.split(' ').map(n => n[0]).join('').slice(0, 2).toUpperCase();
}

interface Props {
  player: PlayerSearchResult;
  index: number;
  /** When true, renders a "Compare" link alongside the profile arrow */
  showCompare?: boolean;
}

export function PlayerCard({ player, index, showCompare = false }: Props) {
  const initials = getInitials(player.name);
  return (
    <div
      className="group flex items-center gap-4 py-4 border-b border-[#333333] last:border-0 opacity-0 animate-fade-up"
      style={{ animationDelay: `${index * 40}ms` }}
    >
      {/* Avatar — links to profile */}
      <Link
        href={`/players/${player.externalPlayerId}`}
        className="relative w-12 h-12 flex-shrink-0 overflow-hidden rounded-full block"
        tabIndex={-1}
        aria-hidden="true"
      >
        {player.photoUrl ? (
          <Image
            src={player.photoUrl}
            alt={player.name}
            fill
            sizes="48px"
            quality={90}
            className="rounded-full object-cover bg-[#242424]"
          />
        ) : (
          <div className="w-12 h-12 rounded-full bg-[#242424] flex items-center justify-center text-[#999999] font-bold text-sm">
            {initials}
          </div>
        )}
      </Link>

      {/* Info — links to profile */}
      <Link
        href={`/players/${player.externalPlayerId}`}
        className="flex-1 min-w-0 group/name"
      >
        <p className="font-semibold text-white group-hover/name:text-[#e1ff57] transition-colors truncate">
          {player.name}
        </p>
        <p className="text-xs text-[#999999] truncate">
          {player.position ?? '—'} · {player.nationality ?? '—'}
        </p>
      </Link>

      {/* Club */}
      <div className="flex items-center gap-2 flex-shrink-0 hidden sm:flex">
        {player.clubLogoUrl && (
          <Image
            src={player.clubLogoUrl}
            alt={player.clubName ?? ''}
            width={18}
            height={18}
            className="object-contain"
          />
        )}
        <span className="text-xs text-[#999999] hidden md:block">{player.clubName ?? '—'}</span>
      </div>

      {/* Actions */}
      <div className="flex items-center gap-3 flex-shrink-0">
        {showCompare && (
          <Link
            href={`/comparison?a=${player.externalPlayerId}`}
            className="text-xs text-[#555555] hover:text-[#e1ff57] transition-colors uppercase tracking-widest hidden sm:block"
            title="Open in comparison"
          >
            Compare
          </Link>
        )}
        <Link
          href={`/players/${player.externalPlayerId}`}
          className="text-[#555555] group-hover:text-[#e1ff57] transition-colors text-sm"
          aria-label={`View ${player.name}`}
        >
          →
        </Link>
      </div>
    </div>
  );
}

export default PlayerCard;
