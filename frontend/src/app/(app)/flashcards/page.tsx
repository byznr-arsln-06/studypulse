import type { Metadata } from 'next';
import { FlashcardsView } from '@/components/flashcards/FlashcardsView';

export const metadata: Metadata = {
  title: 'Bilgi Kartları — StudyPulse',
};

export default function FlashcardsPage() {
  return <FlashcardsView />;
}
