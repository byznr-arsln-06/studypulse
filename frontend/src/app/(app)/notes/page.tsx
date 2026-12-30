import type { Metadata } from 'next';
import { NotesView } from '@/components/notes/NotesView';

export const metadata: Metadata = {
  title: 'Notlar & Kaynaklar — StudyPulse',
};

export default function NotesPage() {
  return <NotesView />;
}
