'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  formatDateTr,
  formatMinutes,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  LinkedStudentSummaryDto,
  ParentStudentOverviewDto,
} from '@/types/api';

export function ParentView() {
  const { user } = useAuth();

  const [children, setChildren] = useState<ParentStudentOverviewDto[]>([]);
  const [inviteCode, setInviteCode] = useState<string>('');
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isBusy, setIsBusy] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const loadChildren = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const list = await apiFetch<ParentStudentOverviewDto[]>(
        '/api/parent/children/overview'
      );
      setChildren(list);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (user?.role === 'Parent') {
      void loadChildren();
    }
  }, [user?.role, loadChildren]);

  const handleLinkChild = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!inviteCode.trim()) {
      setError('Öğrenci davet kodu zorunludur.');
      return;
    }
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const linked = await apiFetch<LinkedStudentSummaryDto>(
        '/api/parent/children/link',
        {
          method: 'POST',
          body: JSON.stringify({ studentInviteCode: inviteCode.trim() }),
        }
      );
      setInviteCode('');
      setSuccess(
        `${linked.studentName} için veli takip isteği gönderildi. Öğrenci kendi panelinden onayladığında veriler burada görünecektir.`
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  return (
    <RoleGuard allowedRoles={['Parent']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Veli Öğrenci Takip Portalı</h1>
          <p className="text-secondary mb-0">
            Öğrencinizin günlük çalışma süresini, haftalık soru performansını ve
            son deneme netlerini takip edin.
          </p>
        </div>

        <form onSubmit={handleLinkChild} className="input-group" style={{ maxWidth: '320px' }}>
          <input
            type="text"
            required
            className="form-control form-control-sm text-uppercase"
            placeholder="Öğrenci Kodu (SP-XXXXXX)"
            value={inviteCode}
            onChange={(e) => setInviteCode(e.target.value)}
          />
          <button
            type="submit"
            className="btn btn-sm btn-primary fw-semibold"
            disabled={isBusy}
          >
            Bağlan
          </button>
        </form>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Öğrenci özetleri yükleniyor..." />
      ) : children.length === 0 ? (
        <EmptyState
          icon="bi-heart-pulse"
          title="Henüz onaylı öğrenci bağlantınız yok"
          description="Sağ üstten öğrencinizin davet kodunu girin; öğrenci kendi Koç & Veli Onayları ekranından onayladıktan sonra özet kartı burada açılır."
        />
      ) : (
        <div className="row g-4">
          {children.map((child) => (
            <div key={child.studentId} className="col-lg-6">
              <div className="sp-card p-4 h-100">
                <div className="d-flex justify-content-between align-items-start gap-2 pb-3 mb-3 border-bottom">
                  <div>
                    <h2 className="h5 fw-bold mb-1">{child.studentName}</h2>
                    {child.targetExam && (
                      <span className="badge text-bg-light border text-secondary">
                        Hedef: {EXAM_TYPE_LABELS[child.targetExam]}
                      </span>
                    )}
                  </div>
                  <span className="badge text-bg-warning">
                    <i className="bi bi-fire me-1" aria-hidden="true" />
                    {child.currentStreakDays} Gün Seri
                  </span>
                </div>

                <div className="row g-3 mb-4">
                  <div className="col-6 col-sm-3">
                    <div className="p-2 rounded-3 bg-light border text-center">
                      <div className="fw-bold text-primary">
                        {formatMinutes(child.todayStudyMinutes)}
                      </div>
                      <small className="text-secondary">Bugün</small>
                    </div>
                  </div>
                  <div className="col-6 col-sm-3">
                    <div className="p-2 rounded-3 bg-light border text-center">
                      <div className="fw-bold text-dark">
                        {formatMinutes(child.weeklyStudyMinutes)}
                      </div>
                      <small className="text-secondary">Haftalık</small>
                    </div>
                  </div>
                  <div className="col-6 col-sm-3">
                    <div className="p-2 rounded-3 bg-light border text-center">
                      <div className="fw-bold text-success">
                        {child.weeklyQuestionsSolved}
                      </div>
                      <small className="text-secondary">Haftalık Soru</small>
                    </div>
                  </div>
                  <div className="col-6 col-sm-3">
                    <div className="p-2 rounded-3 bg-light border text-center">
                      <div className="fw-bold text-info">
                        {child.completedAssignmentsCount} /{' '}
                        {child.completedAssignmentsCount +
                          child.pendingAssignmentsCount}
                      </div>
                      <small className="text-secondary">Ödev Tamam</small>
                    </div>
                  </div>
                </div>

                <h3 className="h6 fw-bold mb-2">Son Deneme Sınavları</h3>
                {child.recentMocks.length === 0 ? (
                  <p className="text-secondary small mb-0">
                    Henüz kaydedilmiş deneme sınavı yok.
                  </p>
                ) : (
                  <div className="table-responsive">
                    <table className="table table-sm align-middle mb-0">
                      <thead className="table-light">
                        <tr>
                          <th>Deneme</th>
                          <th>Tarih</th>
                          <th>Toplam Net</th>
                        </tr>
                      </thead>
                      <tbody>
                        {child.recentMocks.map((m, idx) => (
                          <tr key={idx}>
                            <td className="small fw-medium">{m.title}</td>
                            <td className="small text-secondary">
                              {formatDateTr(m.examDate)}
                            </td>
                            <td className="small fw-bold text-primary">
                              {m.totalNet} net
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            </div>
          ))}
        </div>
      )}
    </RoleGuard>
  );
}
