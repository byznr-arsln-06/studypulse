import React from 'react';
import Link from 'next/link';

export default function AuthLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <div className="min-vh-100 d-flex flex-column justify-content-between py-4 px-3">
      <header className="container">
        <div className="d-flex align-items-center justify-content-between">
          <Link href="/" className="text-decoration-none d-flex align-items-center gap-2 text-dark">
            <span
              className="rounded-3 d-inline-flex align-items-center justify-content-center text-white fw-bold"
              style={{ width: '38px', height: '38px', backgroundColor: '#4f46e5' }}
            >
              SP
            </span>
            <span className="fs-5 fw-bold">StudyPulse</span>
          </Link>
          <span className="badge text-bg-light border text-secondary">
            YKS & KPSS Hazırlık
          </span>
        </div>
      </header>

      <main className="container my-auto py-4">{children}</main>

      <footer className="container text-center text-secondary small">
        StudyPulse &copy; {new Date().getFullYear()} — Planlı çalışma, ölçülebilir gelişim.
      </footer>
    </div>
  );
}
