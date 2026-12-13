import { Suspense } from 'react';
import PlayerProfileClient from '@/features/players/components/PlayerProfileClient';

async function ProfileLoader({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  const externalId = parseInt(id, 10);
  return <PlayerProfileClient externalId={isNaN(externalId) ? null : externalId} />;
}

export default function PlayerProfilePage({ params }: { params: Promise<{ id: string }> }) {
  return (
    <Suspense fallback={<PlayerProfileSkeleton />}>
      <ProfileLoader params={params} />
    </Suspense>
  );
}

function PlayerProfileSkeleton() {
  return (
    <main className="flex-1 bg-[#1a1a1a]">
      <div className="bg-[#1a1a1a] py-10">
        <div className="max-w-[1200px] mx-auto px-6 flex gap-8 items-start">
          <div className="w-[180px] h-[180px] skeleton rounded-xl flex-shrink-0 bg-[#242424]" />
          <div className="flex-1 space-y-3">
            <div className="h-5 skeleton rounded w-24 bg-[#242424]" />
            <div className="h-12 skeleton rounded w-64 bg-[#242424]" />
            <div className="h-4 skeleton rounded w-40 bg-[#242424]" />
          </div>
        </div>
      </div>
      <div className="max-w-[1200px] mx-auto px-6 mt-6">
        <div className="bg-[#242424] rounded-2xl border border-[#333333] p-8 grid grid-cols-2 md:grid-cols-4 gap-4">
          {Array.from({ length: 8 }).map((_, i) => (
            <div key={i} className="h-24 skeleton rounded-xl" />
          ))}
        </div>
      </div>
    </main>
  );
}
