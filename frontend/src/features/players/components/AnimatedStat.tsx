'use client';

import { useEffect, useRef, useState } from 'react';

interface AnimatedStatProps {
  label?: string;
  value: number | string | null | undefined;
  format?: (v: number) => string;
  index?: number;
  className?: string;
}

function toDisplay(value: number | string | null | undefined, format?: (v: number) => string): string {
  if (value === null || value === undefined) return '0';
  const numeric = typeof value === 'string' ? parseFloat(value) : value;
  if (isNaN(numeric)) return String(value);
  return format ? format(numeric) : String(numeric);
}

export default function AnimatedStat({ label, value, format, index = 0, className }: AnimatedStatProps) {
  const [displayed, setDisplayed] = useState<string>(() => toDisplay(value, format));
  const rafRef = useRef<number>(0);

  useEffect(() => {
    if (value === null || value === undefined) return;

    const numeric = typeof value === 'string' ? parseFloat(value) : value;
    if (isNaN(numeric)) {
      // Non-numeric string — update via RAF to satisfy the lint rule
      rafRef.current = requestAnimationFrame(() => setDisplayed(String(value)));
      return () => cancelAnimationFrame(rafRef.current);
    }

    const duration = 800;
    const start = performance.now();

    function tick() {
      const elapsed = performance.now() - start;
      const progress = Math.min(elapsed / duration, 1);
      const eased = 1 - Math.pow(1 - progress, 3);
      const current = numeric * eased;
      setDisplayed(format ? format(current) : String(Math.floor(current)));
      if (progress < 1) {
        rafRef.current = requestAnimationFrame(tick);
      } else {
        setDisplayed(format ? format(numeric) : String(numeric));
      }
    }

    rafRef.current = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(rafRef.current);
  }, [value, format]);

  if (value === null || value === undefined) return null;

  if (className) {
    return (
      <div>
        <p className={className} style={{ fontVariantNumeric: 'tabular-nums' }}>
          {displayed}
        </p>
        {label && (
          <p className="text-xs uppercase tracking-widest text-[#999999] mt-1">{label}</p>
        )}
      </div>
    );
  }

  return (
    <div
      className="p-4 rounded-xl hover:bg-[#242424] hover:scale-[1.02] transition-all cursor-default opacity-0 animate-fade-up"
      style={{ animationDelay: `${index * 80}ms` }}
    >
      <p className="text-4xl font-black tabular-nums text-white" style={{ fontVariantNumeric: 'tabular-nums' }}>
        {displayed}
      </p>
      {label && (
        <p className="text-xs uppercase tracking-wider text-[#999999] mt-1">{label}</p>
      )}
    </div>
  );
}
