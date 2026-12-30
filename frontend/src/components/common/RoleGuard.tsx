'use client';

import React from 'react';
import Link from 'next/link';
import { useAuth } from '@/context/AuthContext';
import { getHomeRouteForRole, USER_ROLE_LABELS } from '@/lib/labels';
import type { UserRole } from '@/types/api';

export function RoleGuard({
  allowedRoles,
  children,
}: {
  allowedRoles: UserRole[];
  children: React.ReactNode;
}) {
  const { user } = useAuth();

  if (!user) {
    return null;
  }

  if (!allowedRoles.includes(user.role)) {
    const homeHref = getHomeRouteForRole(user.role);
    return (
      <div className="sp-card p-4 p-md-5 text-center my-4">
        <div className="sp-empty-icon mx-auto mb-3 bg-warning-subtle">
          <i className="bi bi-shield-lock fs-2 text-warning" aria-hidden="true" />
        </div>
        <h2 className="h5 fw-bold mb-2">Bu Sayfa Hesap Rolünüze Açık Değil</h2>
        <p className="text-secondary mb-3">
          Şu anda <strong>{USER_ROLE_LABELS[user.role]}</strong> hesabı ile oturum
          açtınız. Ana çalışma alanınıza dönebilirsiniz.
        </p>
        <Link href={homeHref} className="btn btn-primary">
          <i className="bi bi-house-door me-2" aria-hidden="true" />
          Ana Sayfama Dön
        </Link>
      </div>
    );
  }

  return <>{children}</>;
}
