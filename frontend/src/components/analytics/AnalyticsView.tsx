'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch, apiFetchBlob } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import { extractErrorMessage, formatMinutes } from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import {
  MockNetChart,
  StudyTrendChart,
  SubjectDistributionChart,
} from '@/components/analytics/ChartsPanel';
import type { StudentDashboardAnalyticsDto } from '@/types/api';

export function AnalyticsView() {
  const { user } = useAuth();
  const [data, setData] = useState<StudentDashboardAnalyticsDto | null>(null);
  const [exportDays, setExportDays] = useState<number>(30);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isExporting, setIsExporting] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const loadAnalytics = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const dto = await apiFetch<StudentDashboardAnalyticsDto>(
        '/api/analytics/dashboard'
      );
      setData(dto);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadAnalytics();
    }
  }, [user?.role, loadAnalytics]);

  const handleDownloadCsv = async () => {
    setIsExporting(true);
    setError(null);
    setSuccess(null);
    try {
      const result = await apiFetchBlob(
        `/api/analytics/export/csv?days=${exportDays}`
      );
      const url = URL.createObjectURL(result.blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = result.fileName ?? `studypulse-rapor-${exportDays}gun.csv`;
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
      setSuccess('CSV çalışma raporu indirildi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsExporting(false);
    }
  };

  const handlePrint = () => {
    window.print();
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Gelişim Analizi & Raporlar</h1>
          <p className="text-secondary mb-0">
            Çalışma süresi, soru yoğunluğu, ders dağılımı ve deneme net grafiklerin.
          </p>
        </div>

        <div className="d-flex flex-wrap align-items-center gap-2 sp-no-print">
          <select
            className="form-select form-select-sm"
            style={{ width: 'auto' }}
            aria-label="CSV gün aralığı"
            value={exportDays}
            onChange={(e) => setExportDays(Number(e.target.value) || 30)}
          >
            <option value={14}>Son 14 Gün</option>
            <option value={30}>Son 30 Gün</option>
            <option value={60}>Son 60 Gün</option>
            <option value={90}>Son 90 Gün</option>
          </select>
          <button
            type="button"
            className="btn btn-outline-primary btn-sm"
            disabled={isExporting}
            onClick={() => void handleDownloadCsv()}
          >
            <i className="bi bi-file-earmark-spreadsheet me-1" aria-hidden="true" />
            {isExporting ? 'İndiriliyor...' : 'CSV İndir'}
          </button>
          <button
            type="button"
            className="btn btn-primary btn-sm"
            onClick={handlePrint}
          >
            <i className="bi bi-printer me-1" aria-hidden="true" />
            Yazdırılabilir Rapor
          </button>
        </div>
      </div>

      {error && (
        <ErrorAlert
          message={error}
          onRetry={() => void loadAnalytics()}
          onDismiss={() => setError(null)}
        />
      )}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Analiz grafikleri oluşturuluyor..." />
      ) : !data ? (
        <EmptyState
          icon="bi-graph-up"
          title="Analiz verisi alınamadı"
          description="Lütfen sayfayı yenileyerek tekrar deneyin."
        />
      ) : (
        <>
          <div className="row g-4 mb-4">
            <div className="col-lg-7">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">
                  Son 14 Gün Çalışma Süresi & Çözülen Soru
                </h2>
                <StudyTrendChart data={data.last14DaysTrend} />
              </div>
            </div>

            <div className="col-lg-5">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">Derslere Göre Çalışma Dağılımı</h2>
                {data.subjectDistribution.length === 0 ? (
                  <p className="text-secondary small my-5 text-center">
                    Henüz ders bazlı çalışma veya soru verisi bulunmuyor.
                  </p>
                ) : (
                  <SubjectDistributionChart data={data.subjectDistribution} />
                )}
              </div>
            </div>
          </div>

          <div className="row g-4 mb-4">
            <div className="col-lg-6">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">Deneme Sınavı Net Gelişimi</h2>
                {data.mockNetTrend.length === 0 ? (
                  <p className="text-secondary small my-4">
                    Henüz deneme kaydı bulunmuyor.
                  </p>
                ) : (
                  <MockNetChart data={data.mockNetTrend} />
                )}
              </div>
            </div>

            <div className="col-lg-6">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">Ders Performans Özeti</h2>
                {data.subjectDistribution.length === 0 ? (
                  <p className="text-secondary small my-4">
                    Henüz ders bazlı özet oluşmadı.
                  </p>
                ) : (
                  <div className="table-responsive">
                    <table className="table table-sm align-middle mb-0">
                      <thead className="table-light">
                        <tr>
                          <th>Ders</th>
                          <th>Çalışma</th>
                          <th>Soru</th>
                          <th>Ort. Net</th>
                        </tr>
                      </thead>
                      <tbody>
                        {data.subjectDistribution.map((s) => (
                          <tr key={s.subjectId}>
                            <td className="fw-semibold small">
                              <span
                                className="sp-subject-dot me-2"
                                style={{ backgroundColor: s.colorHex || '#4f46e5' }}
                              />
                              {s.subjectName}
                            </td>
                            <td className="small">{formatMinutes(s.studyMinutes)}</td>
                            <td className="small">{s.questionsSolved}</td>
                            <td className="small fw-bold text-primary">
                              {s.averageNet}
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            </div>
          </div>

          <div className="sp-card p-4">
            <h2 className="h6 fw-bold mb-3">Zayıf Konu & Hata Defteri Uyarıları</h2>
            {data.weakTopics.length === 0 ? (
              <p className="text-secondary small mb-0">
                Güven puanı düşük işaretlenmiş konu bulunmuyor.
              </p>
            ) : (
              <div className="table-responsive">
                <table className="table table-hover align-middle mb-0">
                  <thead className="table-light">
                    <tr>
                      <th>Ders</th>
                      <th>Konu</th>
                      <th>Güven Puanı</th>
                      <th>Çözülmemiş Hata</th>
                    </tr>
                  </thead>
                  <tbody>
                    {data.weakTopics.map((wt) => (
                      <tr key={wt.topicId}>
                        <td className="small">{wt.subjectName}</td>
                        <td className="small fw-semibold">{wt.topicName}</td>
                        <td>
                          <span className="badge text-bg-warning">
                            {wt.confidenceScore} / 5
                          </span>
                        </td>
                        <td>
                          <span className="badge text-bg-danger">
                            {wt.unresolvedMistakeCount}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      )}
    </RoleGuard>
  );
}
