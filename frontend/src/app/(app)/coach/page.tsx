import type { Metadata } from 'next';
import { CoachView } from '@/components/coach/CoachView';

export const metadata: Metadata = {
  title: 'Koçluk Paneli — StudyPulse',
};

export default function CoachPage() {
  return <CoachView />;
}
