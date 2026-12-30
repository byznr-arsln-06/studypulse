import type { Metadata } from 'next';
import { AdminView } from '@/components/admin/AdminView';

export const metadata: Metadata = {
  title: 'Yönetim Paneli — StudyPulse',
};

export default function AdminPage() {
  return <AdminView />;
}
