'use client';

import Image from 'next/image';
import Link from 'next/link';
import { useState } from 'react';
import { useShortlist } from '@/features/shortlist/hooks/useShortlist';
import { useRemoveFromShortlist, useUpdateNote } from '@/features/shortlist/hooks/useShortlistMutations';
import EmptyState from '@/components/ui/EmptyState';
import type { ShortlistEntry } from '@/types/shortlist';

function EntryRow({ entry, index, removingId, onRemove }: { entry: ShortlistEntry; index: number; removingId: number | null; onRemove: (id: number) => void }) {
  const [editing, setEditing] = useState(false);
  const [noteValue, setNoteValue] = useState(entry.note ?? '');
  const [noteError, setNoteError] = useState<string | null>(null);
  const updateNote = useUpdateNote((err) => {
    void err;
    setNoteError('Failed to save note.');
  });

  function saveNote() {
    const trimmed = noteValue.trim() || null;
    setNoteError(null);
    updateNote.mutate(
      { id: entry.id, note: trimmed },
      { onSuccess: () => setNoteError(null) }
    );
    setEditing(false);
  }

  const initials = entry.name
    .split(' ')
    .slice(0, 2)
    .map((n) => n.charAt(0).toUpperCase())
    .join('');

  const isRemoving = removingId === entry.id;

  return (
    <div
      className={[
        'group flex items-center gap-4 py-5 border-b border-[#333333] last:border-0 opacity-0 animate-fade-up',
        isRemoving ? '!opacity-0 transition-opacity duration-200' : '',
      ].join(' ')}
      style={{ animationDelay: `${index * 50}ms` }}
    >
      {/* Avatar */}
      <div className="flex-shrink-0 w-12 h-12 rounded-full overflow-hidden border border-[#333333] bg-[#242424] flex items-center justify-center text-[#999999] text-sm font-bold">
        {entry.photoUrl ? (
          <Image
            src={entry.photoUrl}
            alt={entry.name}
            width={48}
            height={48}
            quality={90}
            className="object-cover"
          />
        ) : (
          <span>{initials}</span>
        )}
      </div>

      {/* Info */}
      <div className="min-w-0 w-28 sm:w-36 flex-shrink-0">
        <p className="font-semibold text-white text-sm truncate">{entry.name}</p>
        {(entry.position || entry.clubName) && (
          <p className="text-xs text-[#999999] truncate">
            {[entry.position, entry.clubName].filter(Boolean).join(' · ')}
          </p>
        )}
        <p className="text-xs text-[#999999] mt-0.5">
          {new Date(entry.addedAt).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })}
        </p>
      </div>

      {/* Note */}
      <div className="flex-1 min-w-0 hidden sm:block">
        {editing ? (
          <input
            type="text"
            className="bg-transparent border-b border-[#999999] text-sm text-[#999999] focus:outline-none px-1 py-0.5 w-full"
            value={noteValue}
            onChange={(e) => setNoteValue(e.target.value)}
            onBlur={saveNote}
            onKeyDown={(e) => {
              if (e.key === 'Enter') saveNote();
              if (e.key === 'Escape') setEditing(false);
            }}
            autoFocus
          />
        ) : (
          <button
            onClick={() => { setNoteValue(entry.note ?? ''); setEditing(true); }}
            className="bg-transparent border-b border-transparent focus:border-[#333333] outline-none text-[#999999] text-sm italic truncate max-w-full hover:text-white transition-colors text-left w-full"
          >
            {entry.note ?? 'Add note…'}
          </button>
        )}
        {noteError && (
          <p className="text-[#ff4444] text-xs mt-1">{noteError}</p>
        )}
      </div>

      {/* Actions */}
      <div className="ml-auto flex flex-col items-end gap-1 flex-shrink-0">
        <div className="flex gap-3 items-center">
          <Link
            href={`/players/${entry.externalPlayerId}`}
            className="text-xs text-[#999999] hover:text-white transition-colors"
          >
            View
          </Link>
          <Link
            href={`/comparison?a=${entry.externalPlayerId}`}
            className="text-xs text-[#999999] hover:text-white transition-colors hidden sm:inline"
          >
            Compare
          </Link>
          <button
            onClick={() => { onRemove(entry.id); }}
            className="text-xs text-[#ff4444] hover:text-red-400 active:scale-95 transition-transform duration-100"
            aria-label="Remove"
          >
            Remove
          </button>
        </div>
      </div>
    </div>
  );
}

export default function ShortlistPage() {
  const { data: entries, isLoading, isError } = useShortlist();
  const [removingId, setRemovingId] = useState<number | null>(null);
  const removeEntry = useRemoveFromShortlist();

  function handleRemove(id: number) {
    setRemovingId(id);
    setTimeout(() => {
      removeEntry.mutate(id, {
        onSettled: () => setRemovingId(null),
      });
    }, 200);
  }

  if (isLoading) {
    return (
      <main className="flex-1 bg-[#1a1a1a] min-h-screen">
        <div className="max-w-[1200px] mx-auto px-6 py-10">
          <h1
            className="text-2xl font-black uppercase text-white mb-8"
            style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
          >
            My Shortlist
          </h1>
          <div>
            {Array.from({ length: 3 }).map((_, i) => (
              <div key={i} className="h-[72px] rounded mb-0 border-b border-[#333333] skeleton bg-[#242424]" />
            ))}
          </div>
        </div>
      </main>
    );
  }

  if (isError) {
    return (
      <main className="flex-1 bg-[#1a1a1a] min-h-screen">
        <div className="max-w-[1200px] mx-auto px-6 py-10">
          <h1
            className="text-2xl font-black uppercase text-white mb-6"
            style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
          >
            My Shortlist
          </h1>
          <p className="text-[#ff4444] text-sm">Failed to load shortlist.</p>
        </div>
      </main>
    );
  }

  const count = entries?.length ?? 0;

  return (
    <main className="flex-1 bg-[#1a1a1a] min-h-screen">
      <div className="max-w-[1200px] mx-auto px-6 py-10">
        <div className="flex items-baseline gap-3 mb-8">
          <h1
            className="text-2xl uppercase text-white"
            style={{ fontFamily: 'var(--font-anton, sans-serif)' }}
          >
            My Shortlist
          </h1>
          {count === 0 ? (
            <span className="bg-[#242424] text-[#999999] text-xs px-2 py-0.5 rounded">
              {count}
            </span>
          ) : (
            <span className="bg-[#e1ff57] text-[#1a1a1a] font-bold text-xs px-2 py-0.5 rounded">
              {count}
            </span>
          )}
        </div>

        {count === 0 ? (
          <EmptyState
            message="No players on your shortlist."
            ctaLabel="Browse Players"
            ctaHref="/players"
          />
        ) : (
          <div>
            {entries!.map((entry, index) => (
              <EntryRow key={entry.id} entry={entry} index={index} removingId={removingId} onRemove={handleRemove} />
            ))}
          </div>
        )}
      </div>
    </main>
  );
}
