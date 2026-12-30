'use client';

import React, { useEffect } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/context/AuthContext';
import { getHomeRouteForRole } from '@/lib/labels';

export function HomeActions() {
  const { user, isInitialized, isAuthenticated } = useAuth();
  const router = useRouter();

  useEffect(() => {
    if (isInitialized && isAuthenticated && user) {
      router.replace(getHomeRouteForRole(user.role));
    }
  }, [isInitialized, isAuthenticated, user, router]);

  if (isInitialized && isAuthenticated && user) {
    return (
      <Link href={getHomeRouteForRole(user.role)} className="btn btn-primary btn-lg px-4">
        Panelime Git
        <i className="bi bi-arrow-right ms-2" aria-hidden="true" />
      </Link>
    );
  }

  return (
    <div className="d-flex flex-wrap gap-3">
      <Link href="/register" className="btn btn-primary btn-lg px-4 fw-semibold">
        Ücretsiz Başla
        <i className="bi bi-arrow-right ms-2" aria-hidden="true" />
      </Link>
      <Link href="/login" className="btn btn-outline-dark btn-lg px-4 fw-semibold">
        Giriş Yap
      </Link>
    </div>
  );
}
