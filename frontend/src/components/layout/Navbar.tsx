'use client';

import Link from 'next/link';
import { Suspense, useState, useEffect, useRef } from 'react';
import { usePathname } from 'next/navigation';
import { useShortlist } from '@/features/shortlist/hooks/useShortlist';

function NavLinks({ onLinkClick }: { onLinkClick?: () => void }) {
  const pathname = usePathname();
  const { data: shortlistEntries } = useShortlist();
  const count = shortlistEntries?.length ?? 0;

  function linkClass(href: string) {
    const active = pathname === href || (href !== '/' && pathname.startsWith(href));
    return [
      'relative text-xs uppercase tracking-widest font-medium no-underline transition-colors duration-200',
      active
        ? 'text-[#e1ff57]'
        : 'text-[#999999] hover:text-white',
    ].join(' ');
  }

  return (
    <div className="flex items-center gap-6">
      <Link href="/players" className={[linkClass('/players'), 'group'].join(' ')} onClick={onLinkClick}>
        Players
        <span className={[
          'absolute bottom-0 left-0 w-full h-0.5 bg-[#e1ff57] origin-left transition-transform duration-200',
          pathname === '/players' || pathname.startsWith('/players') ? 'scale-x-100' : 'scale-x-0 group-hover:scale-x-100',
        ].join(' ')} />
      </Link>
      <Link href="/comparison" className={[linkClass('/comparison'), 'group'].join(' ')} onClick={onLinkClick}>
        Compare
        <span className={[
          'absolute bottom-0 left-0 w-full h-0.5 bg-[#e1ff57] origin-left transition-transform duration-200',
          pathname === '/comparison' || pathname.startsWith('/comparison') ? 'scale-x-100' : 'scale-x-0 group-hover:scale-x-100',
        ].join(' ')} />
      </Link>
      <Link
        href="/shortlist"
        className={[linkClass('/shortlist'), 'group flex items-center gap-1.5'].join(' ')}
        onClick={onLinkClick}
      >
        Shortlist
        <span className={[
          'absolute bottom-0 left-0 w-full h-0.5 bg-[#e1ff57] origin-left transition-transform duration-200',
          pathname === '/shortlist' || pathname.startsWith('/shortlist') ? 'scale-x-100' : 'scale-x-0 group-hover:scale-x-100',
        ].join(' ')} />
        {count > 0 ? (
          <span className="inline-flex items-center justify-center text-[#e1ff57] border border-[#e1ff57] text-xs px-1.5 py-0.5 rounded-full min-w-[1.25rem]">
            {count}
          </span>
        ) : (
          <span className="inline-flex items-center justify-center bg-[#242424] text-[#999999] text-xs px-1.5 py-0.5 rounded-full min-w-[1.25rem]">
            {count}
          </span>
        )}
      </Link>
    </div>
  );
}

function NavLinksFallback() {
  return (
    <div className="flex items-center gap-6">
      <span className="text-xs uppercase tracking-widest font-medium text-[#999999]">Players</span>
      <span className="text-xs uppercase tracking-widest font-medium text-[#999999]">Compare</span>
      <span className="text-xs uppercase tracking-widest font-medium text-[#999999]">Shortlist</span>
    </div>
  );
}

export default function Navbar() {
  const [menuOpen, setMenuOpen] = useState(false);
  const overlayRef = useRef<HTMLDivElement>(null);

  // Focus the first interactive element in the overlay when it opens
  useEffect(() => {
    if (menuOpen && overlayRef.current) {
      const first = overlayRef.current.querySelector<HTMLElement>(
        'a, button, [tabindex]:not([tabindex="-1"])'
      );
      first?.focus();
    }
  }, [menuOpen]);

  // Close on Escape key
  useEffect(() => {
    if (!menuOpen) return;
    function onKeyDown(e: KeyboardEvent) {
      if (e.key === 'Escape') setMenuOpen(false);
    }
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, [menuOpen]);

  return (
    <>
      <nav className="bg-[#1a1a1a] sticky top-0 z-50 h-14">
        <div className="max-w-[1200px] mx-auto px-6 h-full flex items-center justify-between">
          <Link href="/" className="text-sm no-underline flex items-baseline">
            <span className="font-black text-white">SCOUT</span>
            <span className="font-black text-[#e1ff57]">METRICS</span>
          </Link>

          {/* Desktop nav */}
          <div className="hidden md:block">
            <Suspense fallback={<NavLinksFallback />}>
              <NavLinks />
            </Suspense>
          </div>

          {/* Mobile hamburger */}
          <button
            className="md:hidden flex flex-col gap-1.5 p-1"
            onClick={() => setMenuOpen(!menuOpen)}
            aria-label={menuOpen ? 'Close menu' : 'Open menu'}
            aria-expanded={menuOpen}
          >
            {menuOpen ? (
              <>
                <span className="block w-6 h-0.5 bg-white rotate-45 translate-y-2 transition-all duration-200" />
                <span className="block w-6 h-0.5 bg-white opacity-0 transition-all duration-200" />
                <span className="block w-6 h-0.5 bg-white -rotate-45 -translate-y-2 transition-all duration-200" />
              </>
            ) : (
              <>
                <span className="block w-6 h-0.5 bg-white transition-all duration-200" />
                <span className="block w-6 h-0.5 bg-white transition-all duration-200" />
                <span className="block w-6 h-0.5 bg-white transition-all duration-200" />
              </>
            )}
          </button>
        </div>
      </nav>

      {/* Mobile full-screen overlay */}
      {menuOpen && (
        <div
          ref={overlayRef}
          role="dialog"
          aria-modal="true"
          aria-label="Navigation menu"
          className="fixed inset-0 bg-[#1a1a1a] z-40 flex flex-col items-center justify-center md:hidden"
        >
          <Suspense fallback={<NavLinksFallback />}>
            <MobileNavLinks onLinkClick={() => setMenuOpen(false)} />
          </Suspense>
        </div>
      )}
    </>
  );
}

function MobileNavLinks({ onLinkClick }: { onLinkClick: () => void }) {
  const pathname = usePathname();
  const { data: shortlistEntries } = useShortlist();
  const count = shortlistEntries?.length ?? 0;

  function linkClass(href: string) {
    const active = pathname === href || (href !== '/' && pathname.startsWith(href));
    return [
      'text-2xl uppercase tracking-widest font-medium no-underline transition-colors duration-200 py-4',
      active ? 'text-[#e1ff57]' : 'text-[#999999] hover:text-white',
    ].join(' ');
  }

  return (
    <div className="flex flex-col items-center gap-2">
      <Link href="/players" className={linkClass('/players')} onClick={onLinkClick}>
        Players
      </Link>
      <Link href="/comparison" className={linkClass('/comparison')} onClick={onLinkClick}>
        Compare
      </Link>
      <Link href="/shortlist" className={[linkClass('/shortlist'), 'flex items-center gap-2'].join(' ')} onClick={onLinkClick}>
        Shortlist
        {count > 0 && (
          <span className="text-sm text-[#e1ff57] border border-[#e1ff57] px-1.5 py-0.5 rounded-full">
            {count}
          </span>
        )}
      </Link>
    </div>
  );
}
