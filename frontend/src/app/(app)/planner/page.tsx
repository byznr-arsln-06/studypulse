import type { Metadata } from 'next';
import { PlannerView } from '@/components/planner/PlannerView';

export const metadata: Metadata = {
  title: 'Haftalık Plan & Oturumlar — StudyPulse',
};

export default function PlannerPage() {
  return <PlannerView />;
}
