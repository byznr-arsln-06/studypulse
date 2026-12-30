import type { Metadata } from 'next';
import 'bootstrap/dist/css/bootstrap.min.css';
import 'bootstrap-icons/font/bootstrap-icons.css';
import './globals.css';
import { BootstrapClient } from '@/components/common/BootstrapClient';
import { AuthProvider } from '@/context/AuthContext';
import { FocusTimerProvider } from '@/context/FocusTimerContext';

export const metadata: Metadata = {
  title: 'StudyPulse — Akıllı YKS & KPSS Çalışma Platformu',
  description:
    'Müfredat takibi, çalışma planlayıcı, odak sayacı, hata defteri, bilgi kartları, canlı çalışma odaları ve gelişim analizi tek platformda.',
};

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  return (
    <html lang="tr">
      <body>
        <BootstrapClient />
        <AuthProvider>
          <FocusTimerProvider>{children}</FocusTimerProvider>
        </AuthProvider>
      </body>
    </html>
  );
}
