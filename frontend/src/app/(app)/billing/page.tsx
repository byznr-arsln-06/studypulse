import type { Metadata } from 'next';
import { BillingView } from '@/components/billing/BillingView';

export const metadata: Metadata = {
  title: 'Plan & Kotalar — StudyPulse',
};

export default function BillingPage() {
  return <BillingView />;
}
