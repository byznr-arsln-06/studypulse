import type { Metadata } from 'next';
import { ParentView } from '@/components/parent/ParentView';

export const metadata: Metadata = {
  title: 'Veli Takip Portalı — StudyPulse',
};

export default function ParentPage() {
  return <ParentView />;
}
