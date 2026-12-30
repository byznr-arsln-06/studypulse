import type { Metadata } from 'next';
import { AnalyticsView } from '@/components/analytics/AnalyticsView';

export const metadata: Metadata = {
  title: 'Analiz & Raporlar — StudyPulse',
};

export default function AnalyticsPage() {
  return <AnalyticsView />;
}
