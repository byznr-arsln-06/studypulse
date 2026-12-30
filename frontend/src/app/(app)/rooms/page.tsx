import type { Metadata } from 'next';
import { StudyRoomsView } from '@/components/rooms/StudyRoomsView';

export const metadata: Metadata = {
  title: 'Canlı Çalışma Odaları — StudyPulse',
};

export default function RoomsPage() {
  return <StudyRoomsView />;
}
