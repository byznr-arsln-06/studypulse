'use client';

import React, { useEffect, useState } from 'react';
import Link from 'next/link';
import { usePathname, useRouter } from 'next/navigation';
import { useAuth } from '@/context/AuthContext';
import { USER_ROLE_LABELS } from '@/lib/labels';
import { LoadingState } from '@/components/common/FeedbackStates';
import { NotificationBell } from '@/components/layout/NotificationBell';
import { FocusTimerBar } from '@/components/layout/FocusTimerBar';
import type { UserRole } from '@/types/api';

interface NavItem {
  href: string;
  label: string;
  icon: string;
}

interface NavGroup {
  title: string;
  items: NavItem[];
}

function getNavGroups(role: UserRole): NavGroup[] {
  if (role === 'Coach') {
    return [
      {
        title: 'Koçluk Alanı',
        items: [
          { href: '/coach', label: 'Koçluk Paneli', icon: 'bi-people-fill' },
          { href: '/rooms', label: 'Çalışma Odaları', icon: 'bi-door-open' },
        ],
      },
      {
        title: 'Hesap',
        items: [
          { href: '/billing', label: 'Plan & Kotalar', icon: 'bi-credit-card' },
          { href: '/profile', label: 'Profil Ayarları', icon: 'bi-person-circle' },
        ],
      },
    ];
  }

  if (role === 'Parent') {
    return [
      {
        title: 'Veli Takibi',
        items: [
          { href: '/parent', label: 'Öğrenci Takip Portalı', icon: 'bi-heart-pulse' },
        ],
      },
      {
        title: 'Hesap',
        items: [
          { href: '/profile', label: 'Profil Ayarları', icon: 'bi-person-circle' },
        ],
      },
    ];
  }

  if (role === 'Admin') {
    return [
      {
        title: 'Yönetim',
        items: [
          { href: '/admin', label: 'Sistem & Müfredat', icon: 'bi-shield-check' },
        ],
      },
      {
        title: 'Hesap',
        items: [
          { href: '/profile', label: 'Profil Ayarları', icon: 'bi-person-circle' },
        ],
      },
    ];
  }

  return [
    {
      title: 'Genel',
      items: [
        { href: '/dashboard', label: 'Genel Bakış', icon: 'bi-grid-1x2-fill' },
        { href: '/curriculum', label: 'Müfredat & Konular', icon: 'bi-journal-bookmark' },
        { href: '/planner', label: 'Haftalık Plan', icon: 'bi-calendar-week' },
        { href: '/rooms', label: 'Çalışma Odaları', icon: 'bi-people' },
      ],
    },
    {
      title: 'Ölçme & Pekiştirme',
      items: [
        { href: '/practice', label: 'Soru & Deneme', icon: 'bi-pencil-square' },
        { href: '/mistakes', label: 'Hata Defteri', icon: 'bi-exclamation-diamond' },
        { href: '/flashcards', label: 'Bilgi Kartları', icon: 'bi-layers' },
        { href: '/notes', label: 'Notlar & Kaynaklar', icon: 'bi-file-earmark-text' },
      ],
    },
    {
      title: 'Analiz & Destek',
      items: [
        { href: '/analytics', label: 'Analiz & Raporlar', icon: 'bi-graph-up-arrow' },
        { href: '/ai', label: 'AI Çalışma Asistanı', icon: 'bi-stars' },
        { href: '/coaching', label: 'Koç & Veli Onayları', icon: 'bi-person-check' },
        { href: '/social', label: 'Sosyal & Rozetler', icon: 'bi-trophy' },
      ],
    },
    {
      title: 'Hesap',
      items: [
        { href: '/billing', label: 'Plan & Kotalar', icon: 'bi-gem' },
        { href: '/profile', label: 'Profil & Hedefler', icon: 'bi-sliders' },
      ],
    },
  ];
}

export function AppShell({ children }: { children: React.ReactNode }) {
  const { user, isInitialized, isAuthenticated, logout } = useAuth();
  const pathname = usePathname();
  const router = useRouter();
  const [mobileMenuOpen, setMobileMenuOpen] = useState<boolean>(false);

  useEffect(() => {
    if (isInitialized && !isAuthenticated) {
      router.replace('/login');
    }
  }, [isInitialized, isAuthenticated, router]);

  useEffect(() => {
    setMobileMenuOpen(false);
  }, [pathname]);

  if (!isInitialized || !isAuthenticated || !user) {
    return (
      <div className="min-vh-100 d-flex align-items-center justify-content-center">
        <LoadingState message="Oturum doğrulanıyor..." />
      </div>
    );
  }

  const navGroups = getNavGroups(user.role);

  const handleLogout = async () => {
    await logout();
    router.replace('/login');
  };

  const renderNavContent = () => (
    <div className="d-flex flex-column h-100 p-3">
      <div className="d-flex align-items-center gap-2 px-2 pb-3 mb-2 border-bottom">
        <span
          className="rounded-3 d-inline-flex align-items-center justify-content-center text-white fw-bold"
          style={{ width: '36px', height: '36px', backgroundColor: '#4f46e5' }}
        >
          SP
        </span>
        <div>
          <div className="fw-bold lh-1">StudyPulse</div>
          <small className="text-secondary">{USER_ROLE_LABELS[user.role]}</small>
        </div>
      </div>

      <nav className="flex-grow-1 overflow-auto" aria-label="Ana Menü">
        {navGroups.map((group) => (
          <div key={group.title} className="mb-3">
            <div
              className="text-uppercase text-secondary fw-semibold px-2 mb-1"
              style={{ fontSize: '0.7rem', letterSpacing: '0.06em' }}
            >
              {group.title}
            </div>
            <div className="d-flex flex-column gap-1">
              {group.items.map((item) => {
                const isActive =
                  pathname === item.href || pathname.startsWith(`${item.href}/`);
                return (
                  <Link
                    key={item.href}
                    href={item.href}
                    className={`sp-nav-link ${isActive ? 'active' : ''}`}
                  >
                    <i className={`bi ${item.icon}`} aria-hidden="true" />
                    <span>{item.label}</span>
                  </Link>
                );
              })}
            </div>
          </div>
        ))}
      </nav>

      <div className="pt-3 border-top">
        <button
          type="button"
          className="btn btn-outline-danger btn-sm w-100 d-flex align-items-center justify-content-center gap-2"
          onClick={() => void handleLogout()}
        >
          <i className="bi bi-box-arrow-right" aria-hidden="true" />
          Güvenli Çıkış
        </button>
      </div>
    </div>
  );

  return (
    <div className="sp-shell">
      <aside className="sp-sidebar d-none d-lg-block">{renderNavContent()}</aside>

      {mobileMenuOpen && (
        <div
          className="d-lg-none position-fixed top-0 start-0 w-100 h-100 bg-dark bg-opacity-50"
          style={{ zIndex: 1045 }}
          onClick={() => setMobileMenuOpen(false)}
        >
          <aside
            className="bg-white h-100 shadow-lg"
            style={{ width: '270px', maxWidth: '85vw' }}
            onClick={(e) => e.stopPropagation()}
          >
            <div className="d-flex justify-content-end p-2 border-bottom">
              <button
                type="button"
                className="btn-close"
                aria-label="Menüyü kapat"
                onClick={() => setMobileMenuOpen(false)}
              />
            </div>
            <div style={{ height: 'calc(100% - 45px)', overflowY: 'auto' }}>
              {renderNavContent()}
            </div>
          </aside>
        </div>
      )}

      <div className="sp-main-column">
        <header className="sp-topbar py-2 px-3 px-lg-4">
          <div className="d-flex align-items-center justify-content-between gap-3">
            <div className="d-flex align-items-center gap-2">
              <button
                type="button"
                className="btn btn-light border d-lg-none"
                aria-label="Menüyü aç"
                onClick={() => setMobileMenuOpen(true)}
              >
                <i className="bi bi-list fs-5" aria-hidden="true" />
              </button>
              <span className="fw-semibold d-lg-none">StudyPulse</span>
              <span className="badge text-bg-light border text-secondary d-none d-sm-inline-flex align-items-center gap-1">
                <i className="bi bi-person-badge" aria-hidden="true" />
                {USER_ROLE_LABELS[user.role]}
              </span>
            </div>

            <div className="d-flex align-items-center gap-2 gap-sm-3">
              <NotificationBell />

              <div className="dropdown">
                <button
                  type="button"
                  className="btn btn-light border dropdown-toggle d-flex align-items-center gap-2"
                  data-bs-toggle="dropdown"
                  aria-expanded="false"
                >
                  <i className="bi bi-person-circle text-primary" aria-hidden="true" />
                  <span className="d-none d-sm-inline text-truncate" style={{ maxWidth: '150px' }}>
                    {user.fullName}
                  </span>
                </button>
                <ul className="dropdown-menu dropdown-menu-end shadow-sm border-0 rounded-3">
                  <li className="px-3 py-2 border-bottom">
                    <div className="fw-semibold small">{user.fullName}</div>
                    <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                      {user.email}
                    </div>
                  </li>
                  <li>
                    <Link className="dropdown-item py-2" href="/profile">
                      <i className="bi bi-sliders me-2" aria-hidden="true" />
                      Profil & Ayarlar
                    </Link>
                  </li>
                  <li>
                    <button
                      type="button"
                      className="dropdown-item py-2 text-danger"
                      onClick={() => void handleLogout()}
                    >
                      <i className="bi bi-box-arrow-right me-2" aria-hidden="true" />
                      Çıkış Yap
                    </button>
                  </li>
                </ul>
              </div>
            </div>
          </div>
        </header>

        <main className="sp-content-wrap container-fluid py-4 px-3 px-lg-4">
          {children}
        </main>

        {user.role === 'Student' && <FocusTimerBar />}
      </div>
    </div>
  );
}
