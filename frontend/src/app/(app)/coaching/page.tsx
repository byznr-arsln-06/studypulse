import type { Metadata } from 'next';
import { StudentCoachingView } from '@/components/coaching/StudentCoachingView';

export const metadata: Metadata = {
  title: 'Koçluk & Veli Onayları — StudyPulse',
};

export default function CoachingPage() {
  return <StudentCoachingView />;
}
