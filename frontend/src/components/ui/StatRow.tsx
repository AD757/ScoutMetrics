'use client';

import AnimatedStat from '@/features/players/components/AnimatedStat';

interface StatRowProps {
  label: string;
  value: string | number;
  highlight?: boolean;
  index?: number;
}

export default function StatRow({ label, value, highlight, index = 0 }: StatRowProps) {
  return (
    <div
      className="flex justify-between items-center py-3 border-b border-[#333333] last:border-0 opacity-0 animate-fade-up"
      style={{ animationDelay: `${index * 60}ms` }}
    >
      <span className="text-xs uppercase tracking-widest text-[#999999]">{label}</span>
      {typeof value === 'number' ? (
        <AnimatedStat
          value={value}
          className={highlight ? 'text-[#e1ff57] font-bold' : 'text-white font-bold'}
        />
      ) : (
        <span className={highlight ? 'text-[#e1ff57] font-bold' : 'text-white font-bold'}>
          {value}
        </span>
      )}
    </div>
  );
}
