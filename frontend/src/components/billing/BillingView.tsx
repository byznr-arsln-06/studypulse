'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import {
  extractErrorMessage,
  formatDateTr,
  PLAN_CODE_LABELS,
  SUBSCRIPTION_STATUS_LABELS,
} from '@/lib/labels';
import {
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import type { CurrentSubscriptionDto, SubscriptionPlanDto } from '@/types/api';

export function BillingView() {
  const [plans, setPlans] = useState<SubscriptionPlanDto[]>([]);
  const [current, setCurrent] = useState<CurrentSubscriptionDto | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isBusy, setIsBusy] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const [showUpgradeModal, setShowUpgradeModal] = useState<boolean>(false);
  const [mockCardLast4, setMockCardLast4] = useState<string>('4242');

  const loadBilling = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [planRows, currentSub] = await Promise.all([
        apiFetch<SubscriptionPlanDto[]>('/api/billing/plans'),
        apiFetch<CurrentSubscriptionDto>('/api/billing/me'),
      ]);
      setPlans(planRows);
      setCurrent(currentSub);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadBilling();
  }, [loadBilling]);

  const handleUpgradePro = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const updated = await apiFetch<CurrentSubscriptionDto>(
        '/api/billing/upgrade',
        {
          method: 'POST',
          body: JSON.stringify({
            targetPlan: 'Pro',
            mockCardLast4: mockCardLast4.trim() || '4242',
          }),
        }
      );
      setCurrent(updated);
      setShowUpgradeModal(false);
      setSuccess('StudyPulse Pro aboneliğiniz aktif edildi!');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleCancelToFree = async () => {
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const updated = await apiFetch<CurrentSubscriptionDto>(
        '/api/billing/cancel',
        { method: 'POST' }
      );
      setCurrent(updated);
      setSuccess('Aboneliğiniz Ücretsiz Temel Plana geçirildi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const usedMb = current
    ? (current.usedStorageBytes / (1024 * 1024)).toFixed(2)
    : '0';

  return (
    <div>
      <div className="mb-4">
        <h1 className="h3 fw-bold mb-1">Abonelik Planı & Kotalar</h1>
        <p className="text-secondary mb-0">
          Günlük AI hakkını, hata defteri dosya depolama alanını ve özel oda
          kotanı görüntüle.
        </p>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Abonelik ve kota bilgileri yükleniyor..." />
      ) : (
        <>
          {current && (
            <div className="sp-card p-4 mb-4">
              <div className="d-flex flex-wrap justify-content-between align-items-center gap-3 mb-3">
                <div>
                  <span className="badge text-bg-primary mb-2">
                    {PLAN_CODE_LABELS[current.planCode]}
                  </span>
                  <h2 className="h5 fw-bold mb-0">{current.planName}</h2>
                  <small className="text-secondary">
                    Durum: {SUBSCRIPTION_STATUS_LABELS[current.status]} •
                    Başlangıç: {formatDateTr(current.startsAtUtc)}
                    {current.endsAtUtc
                      ? ` • Yenileme: ${formatDateTr(current.endsAtUtc)}`
                      : ''}
                  </small>
                </div>

                {current.planCode === 'Pro' ? (
                  <button
                    type="button"
                    className="btn btn-outline-danger btn-sm"
                    disabled={isBusy}
                    onClick={() => void handleCancelToFree()}
                  >
                    Ücretsiz Plana Geç
                  </button>
                ) : (
                  <button
                    type="button"
                    className="btn btn-primary fw-semibold"
                    onClick={() => setShowUpgradeModal(true)}
                  >
                    <i className="bi bi-gem me-2" aria-hidden="true" />
                    Pro Plana Yükselt
                  </button>
                )}
              </div>

              <div className="row g-3 pt-3 border-top">
                <div className="col-md-4">
                  <div className="small text-secondary mb-1">
                    Bugünkü AI Kullanımı
                  </div>
                  <div className="fw-bold mb-1">
                    {current.todayAiUsed} / {current.dailyAiLimit}
                  </div>
                  <div className="progress" style={{ height: '7px' }}>
                    <div
                      className="progress-bar bg-primary"
                      style={{
                        width: `${Math.min(
                          100,
                          Math.round(
                            (current.todayAiUsed /
                              Math.max(1, current.dailyAiLimit)) *
                              100
                          )
                        )}%`,
                      }}
                    />
                  </div>
                </div>

                <div className="col-md-4">
                  <div className="small text-secondary mb-1">Depolama Alanı</div>
                  <div className="fw-bold mb-1">
                    {usedMb} MB / {current.maxStorageMb} MB
                  </div>
                  <div className="progress" style={{ height: '7px' }}>
                    <div
                      className="progress-bar bg-success"
                      style={{
                        width: `${Math.min(
                          100,
                          Math.round(
                            (Number(usedMb) / Math.max(1, current.maxStorageMb)) *
                              100
                          )
                        )}%`,
                      }}
                    />
                  </div>
                </div>

                <div className="col-md-4">
                  <div className="small text-secondary mb-1">
                    Özel Çalışma Odası Hakkı
                  </div>
                  <div className="fw-bold">{current.maxPrivateRooms} aktif oda</div>
                </div>
              </div>
            </div>
          )}

          <div className="row g-4">
            {plans.map((plan) => {
              const isCurrent = current?.planCode === plan.code;
              return (
                <div key={plan.id} className="col-md-6">
                  <div
                    className={`sp-card p-4 h-100 d-flex flex-column justify-content-between ${
                      plan.code === 'Pro' ? 'border-primary border-2' : ''
                    }`}
                  >
                    <div>
                      <div className="d-flex justify-content-between align-items-center mb-2">
                        <h3 className="h5 fw-bold mb-0">{plan.name}</h3>
                        {isCurrent && (
                          <span className="badge text-bg-success">Mevcut Plan</span>
                        )}
                      </div>
                      <div className="display-6 fw-bold text-primary mb-3">
                        {plan.monthlyPriceTry === 0
                          ? 'Ücretsiz'
                          : `${plan.monthlyPriceTry} ₺ / ay`}
                      </div>
                      <ul className="list-unstyled d-flex flex-column gap-2 small mb-4">
                        <li>
                          <i className="bi bi-check-circle-fill text-success me-2" aria-hidden="true" />
                          Günlük <strong>{plan.dailyAiLimit}</strong> AI asistan isteği
                        </li>
                        <li>
                          <i className="bi bi-check-circle-fill text-success me-2" aria-hidden="true" />
                          <strong>{plan.maxPrivateRooms}</strong> özel çalışma odası
                        </li>
                        <li>
                          <i className="bi bi-check-circle-fill text-success me-2" aria-hidden="true" />
                          <strong>{plan.maxStorageMb} MB</strong> hata defteri görsel alanı
                        </li>
                      </ul>
                    </div>

                    {!isCurrent && plan.code === 'Pro' && (
                      <button
                        type="button"
                        className="btn btn-primary w-100 fw-semibold"
                        onClick={() => setShowUpgradeModal(true)}
                      >
                        Pro Plana Geç
                      </button>
                    )}
                    {!isCurrent && plan.code === 'Free' && (
                      <button
                        type="button"
                        className="btn btn-outline-secondary w-100"
                        disabled={isBusy}
                        onClick={() => void handleCancelToFree()}
                      >
                        Temel Plana Dön
                      </button>
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        </>
      )}

      {showUpgradeModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleUpgradePro}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">StudyPulse Pro Geçiş (Test Ödeme)</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowUpgradeModal(false)} />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="cardLast4" className="form-label fw-medium">
                      Test Kartı Son 4 Hane
                    </label>
                    <input
                      id="cardLast4"
                      type="text"
                      maxLength={4}
                      required
                      className="form-control"
                      value={mockCardLast4}
                      onChange={(e) => setMockCardLast4(e.target.value)}
                    />
                    <div className="form-text">
                      Test ödeme servisi: <strong>4242</strong> gibi değerler
                      onaylanır, <strong>0000</strong> reddedilir.
                    </div>
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowUpgradeModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary fw-semibold" disabled={isBusy}>
                    {isBusy ? 'İşleniyor...' : 'Ödemeyi Onayla ve Yükselt'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
