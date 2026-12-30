import type { Metadata } from 'next';
import { MistakesView } from '@/components/mistakes/MistakesView';

export const metadata: Metadata = {
  title: 'Hata Defteri — StudyPulse',
};

export default function MistakesPage() {
  return <MistakesView />;
}
