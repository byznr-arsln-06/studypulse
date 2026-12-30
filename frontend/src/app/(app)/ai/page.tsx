import type { Metadata } from 'next';
import { AiAssistantView } from '@/components/ai/AiAssistantView';

export const metadata: Metadata = {
  title: 'AI Çalışma Asistanı — StudyPulse',
};

export default function AiPage() {
  return <AiAssistantView />;
}
