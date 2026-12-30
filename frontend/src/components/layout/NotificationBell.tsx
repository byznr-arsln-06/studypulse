'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import {
  extractErrorMessage,
  formatDateTimeTr,
  NOTIFICATION_TYPE_LABELS,
} from '@/lib/labels';
import type { NotificationDto } from '@/types/api';

export function NotificationBell() {
  const [notifications, setNotifications] = useState<NotificationDto[]>([]);
  const [isOpen, setIsOpen] = useState<boolean>(false);
  const [isLoading, setIsLoading] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [isUpdating, setIsUpdating] = useState<boolean>(false);

  const loadNotifications = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const data = await apiFetch<NotificationDto[]>('/api/notifications');
      setNotifications(data);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadNotifications();
  }, [loadNotifications]);

  const unreadCount = notifications.filter((n) => !n.isRead).length;

  const handleToggle = () => {
    const nextOpen = !isOpen;
    setIsOpen(nextOpen);
    if (nextOpen) {
      void loadNotifications();
    }
  };

  const handleMarkRead = async (id: string) => {
    setIsUpdating(true);
    setError(null);
    try {
      await apiFetch<void>(`/api/notifications/${id}/read`, {
        method: 'PATCH',
      });
      setNotifications((prev) =>
        prev.map((item) => (item.id === id ? { ...item, isRead: true } : item))
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsUpdating(false);
    }
  };

  const handleMarkAllRead = async () => {
    if (unreadCount === 0) {
      return;
    }
    setIsUpdating(true);
    setError(null);
    try {
      await apiFetch<void>('/api/notifications/read-all', {
        method: 'PATCH',
      });
      setNotifications((prev) => prev.map((item) => ({ ...item, isRead: true })));
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsUpdating(false);
    }
  };

  return (
    <div className="position-relative">
      <button
        type="button"
        className="btn btn-light border position-relative rounded-circle d-flex align-items-center justify-content-center"
        style={{ width: '40px', height: '40px' }}
        onClick={handleToggle}
        aria-label="Bildirimler"
        aria-expanded={isOpen}
      >
        <i className="bi bi-bell fs-5 text-dark" aria-hidden="true" />
        {unreadCount > 0 && (
          <span
            className="position-absolute top-0 start-100 translate-middle badge rounded-pill bg-danger"
            style={{ fontSize: '0.68rem' }}
          >
            {unreadCount > 99 ? '99+' : unreadCount}
          </span>
        )}
      </button>

      {isOpen && (
        <div
          className="sp-card position-absolute end-0 mt-2 p-0 shadow-lg"
          style={{ width: '340px', maxWidth: '90vw', zIndex: 1050 }}
        >
          <div className="d-flex align-items-center justify-content-between px-3 py-2 border-bottom">
            <span className="fw-semibold small">
              Bildirimler {unreadCount > 0 ? `(${unreadCount} yeni)` : ''}
            </span>
            <div className="d-flex align-items-center gap-2">
              {unreadCount > 0 && (
                <button
                  type="button"
                  className="btn btn-link btn-sm p-0 text-decoration-none"
                  disabled={isUpdating}
                  onClick={() => void handleMarkAllRead()}
                >
                  Tümünü Okundu Yap
                </button>
              )}
              <button
                type="button"
                className="btn-close btn-sm"
                aria-label="Bildirim panelini kapat"
                onClick={() => setIsOpen(false)}
              />
            </div>
          </div>

          <div style={{ maxHeight: '340px', overflowY: 'auto' }}>
            {isLoading && (
              <div className="p-4 text-center text-secondary small">
                <div className="spinner-border spinner-border-sm me-2" role="status" />
                Bildirimler yükleniyor...
              </div>
            )}

            {!isLoading && error && (
              <div className="p-3 text-danger small">
                {error}
                <button
                  type="button"
                  className="btn btn-sm btn-link p-0 ms-2"
                  onClick={() => void loadNotifications()}
                >
                  Tekrar Dene
                </button>
              </div>
            )}

            {!isLoading && !error && notifications.length === 0 && (
              <div className="p-4 text-center text-secondary small">
                <i className="bi bi-bell-slash d-block fs-4 mb-1" aria-hidden="true" />
                Henüz bildiriminiz bulunmuyor.
              </div>
            )}

            {!isLoading &&
              !error &&
              notifications.slice(0, 15).map((item) => (
                <div
                  key={item.id}
                  className={`px-3 py-2 border-bottom ${
                    item.isRead ? 'bg-white' : 'bg-primary-subtle bg-opacity-25'
                  }`}
                >
                  <div className="d-flex justify-content-between align-items-start gap-2">
                    <span className="badge text-bg-light border text-secondary" style={{ fontSize: '0.68rem' }}>
                      {NOTIFICATION_TYPE_LABELS[item.type]}
                    </span>
                    <span className="text-muted" style={{ fontSize: '0.7rem' }}>
                      {formatDateTimeTr(item.createdAtUtc)}
                    </span>
                  </div>
                  <div className="fw-semibold small mt-1">{item.title}</div>
                  <div className="text-secondary small">{item.message}</div>
                  {!item.isRead && (
                    <button
                      type="button"
                      className="btn btn-link btn-sm p-0 mt-1 text-decoration-none"
                      disabled={isUpdating}
                      onClick={() => void handleMarkRead(item.id)}
                    >
                      Okundu işaretle
                    </button>
                  )}
                </div>
              ))}
          </div>
        </div>
      )}
    </div>
  );
}
