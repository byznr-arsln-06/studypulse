import type { Metadata } from 'next';
import { PracticeView } from '@/components/practice/PracticeView';

export const metadata: Metadata = {
  title: 'Soru & Deneme Takibi — StudyPulse',
};

export default function PracticePage() {
  return <PracticeView />;
}
