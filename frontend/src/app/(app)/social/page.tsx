import type { Metadata } from 'next';
import { SocialView } from '@/components/social/SocialView';

export const metadata: Metadata = {
  title: 'Sosyal & Rozetler — StudyPulse',
};

export default function SocialPage() {
  return <SocialView />;
}
