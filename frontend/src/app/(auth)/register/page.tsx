import type { Metadata } from 'next';
import { RegisterForm } from '@/components/auth/RegisterForm';

export const metadata: Metadata = {
  title: 'Kayıt Ol — StudyPulse',
};

export default function RegisterPage() {
  return <RegisterForm />;
}
