import { Suspense } from 'react';
import PlayersContent from './PlayersContent';

export default function PlayersPage() {
  return (
    <Suspense>
      <PlayersContent />
    </Suspense>
  );
}
