'use client';

import React, { useCallback, useEffect, useState } from 'react';
import Link from 'next/link';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import { useFocusTimer } from '@/context/FocusTimerContext';
import {
  ASSIGNMENT_STATUS_BADGE,
  ASSIGNMENT_STATUS_LABELS,
  extractErrorMessage,
  formatDateTr,
  formatMinutes,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import {
  MockNetChart,
  StudyTrendChart,
} from '@/components/analytics/ChartsPanel';
import type {
  AssignedTaskDto,
  GamificationSummaryDto,
  StudentDashboardAnalyticsDto,
} from '@/types/api';

export function DashboardView() {
  const { user } = useAuth();
  const { completionVersion, startTimer, hasActiveSession, isSubmitting } =
    useFocusTimer();

  const [analytics, setAnalytics] =
    useState<StudentDashboardAnalyticsDto | null>(null);
  const [gamification, setGamification] =
    useState<GamificationSummaryDto | null>(null);
  const [tasks, setTasks] = useState<AssignedTaskDto[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  const loadDashboard = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [dashboardData, gamificationData, assignedTasks] =
        await Promise.all([
          apiFetch<StudentDashboardAnalyticsDto>('/api/analytics/dashboard'),
          apiFetch<GamificationSummaryDto>('/api/gamification/summary'),
          apiFetch<AssignedTaskDto[]>('/api/coaching/my-assignments'),
        ]);
      setAnalytics(dashboardData);
      setGamification(gamificationData);
      setTasks(assignedTasks);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadDashboard();
    }
  }, [user?.role, loadDashboard, completionVersion]);

  const studyPercent = analytics
    ? Math.min(
        100,
        Math.round(
          (analytics.todayStudyMinutes / Math.max(1, analytics.dailyGoalMinutes)) *
            100
        )
      )
    : 0;

  const questionPercent = analytics
    ? Math.min(
        100,
        Math.round(
          (analytics.todayQuestionsSolved /
            Math.max(1, analytics.dailyQuestionGoal)) *
            100
        )
      )
    : 0;

  const pendingTasks = tasks.filter(
    (t) => t.status === 'Assigned' || t.status === 'InProgress'
  );

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">
            Merhaba, {user?.fullName.split(' ')[0]} 👋
          </h1>
          <p className="text-secondary mb-0">
            Bugünkü çalışma hedeflerin, zayıf konuların ve son performans özetin.
          </p>
        </div>
        <div className="d-flex flex-wrap gap-2">
          {!hasActiveSession && (
            <button
              type="button"
              className="btn btn-primary fw-semibold"
              disabled={isSubmitting}
              onClick={() =>
                void startTimer({
                  mode: 'Pomodoro',
                  targetMinutes: 25,
                  breakMinutes: 5,
                })
              }
            >
              <i className="bi bi-play-circle me-2" aria-hidden="true" />
              25 dk Odak Başlat
            </button>
          )}
          <Link href="/practice" className="btn btn-outline-primary">
            <i className="bi bi-plus-circle me-2" aria-hidden="true" />
            Soru / Deneme Gir
          </Link>
        </div>
      </div>

      {error && (
        <ErrorAlert
          message={error}
          onRetry={() => void loadDashboard()}
          onDismiss={() => setError(null)}
        />
      )}

      {isLoading ? (
        <LoadingState message="Panel verileri hazırlanıyor..." />
      ) : analytics ? (
        <>
          <div className="row g-3 mb-4">
            <div className="col-sm-6 col-xl-3">
              <div className="sp-card p-3 h-100">
                <div className="d-flex justify-content-between align-items-center mb-2">
                  <span className="text-secondary small fw-medium">
                    Bugünkü Çalışma
                  </span>
                  <i className="bi bi-clock-history text-primary fs-5" aria-hidden="true" />
                </div>
                <div className="h4 fw-bold mb-1">
                  {formatMinutes(analytics.todayStudyMinutes)}
                </div>
                <div className="small text-secondary mb-2">
                  Hedef: {formatMinutes(analytics.dailyGoalMinutes)} (%{studyPercent})
                </div>
                <div className="progress" style={{ height: '7px' }}>
                  <div
                    className="progress-bar bg-primary"
                    role="progressbar"
                    style={{ width: `${studyPercent}%` }}
                    aria-valuenow={studyPercent}
                    aria-valuemin={0}
                    aria-valuemax={100}
                  />
                </div>
              </div>
            </div>

            <div className="col-sm-6 col-xl-3">
              <div className="sp-card p-3 h-100">
                <div className="d-flex justify-content-between align-items-center mb-2">
                  <span className="text-secondary small fw-medium">
                    Bugünkü Soru
                  </span>
                  <i className="bi bi-check2-square text-success fs-5" aria-hidden="true" />
                </div>
                <div className="h4 fw-bold mb-1">
                  {analytics.todayQuestionsSolved} soru
                </div>
                <div className="small text-secondary mb-2">
                  Hedef: {analytics.dailyQuestionGoal} soru (%{questionPercent})
                </div>
                <div className="progress" style={{ height: '7px' }}>
                  <div
                    className="progress-bar bg-success"
                    role="progressbar"
                    style={{ width: `${questionPercent}%` }}
                    aria-valuenow={questionPercent}
                    aria-valuemin={0}
                    aria-valuemax={100}
                  />
                </div>
              </div>
            </div>

            <div className="col-sm-6 col-xl-3">
              <div className="sp-card p-3 h-100">
                <div className="d-flex justify-content-between align-items-center mb-2">
                  <span className="text-secondary small fw-medium">
                    Seri & Seviye
                  </span>
                  <i className="bi bi-fire text-warning fs-5" aria-hidden="true" />
                </div>
                <div className="h4 fw-bold mb-1">
                  {analytics.currentStreakDays} Gün Seri
                </div>
                <div className="small text-secondary">
                  {gamification
                    ? `Seviye ${gamification.level} • ${gamification.totalXp} XP`
                    : 'Aktif seri'}
                </div>
                {analytics.daysUntilExam !== null && (
                  <div className="mt-2 badge text-bg-light border text-dark">
                    <i className="bi bi-calendar-event me-1" aria-hidden="true" />
                    Sınava {analytics.daysUntilExam} gün kaldı
                  </div>
                )}
              </div>
            </div>

            <div className="col-sm-6 col-xl-3">
              <div className="sp-card p-3 h-100">
                <div className="d-flex justify-content-between align-items-center mb-2">
                  <span className="text-secondary small fw-medium">
                    Bekleyen Tekrarlar
                  </span>
                  <i className="bi bi-layers text-info fs-5" aria-hidden="true" />
                </div>
                <div className="d-flex justify-content-between align-items-center mb-2">
                  <span className="small">Bilgi Kartı</span>
                  <Link href="/flashcards" className="badge text-bg-primary text-decoration-none">
                    {analytics.dueFlashcardsCount} kart
                  </Link>
                </div>
                <div className="d-flex justify-content-between align-items-center mb-2">
                  <span className="small">Çözülmemiş Hata</span>
                  <Link href="/mistakes" className="badge text-bg-danger text-decoration-none">
                    {analytics.unresolvedMistakesCount} soru
                  </Link>
                </div>
                <div className="d-flex justify-content-between align-items-center">
                  <span className="small">Koç Ödevi</span>
                  <Link href="/coaching" className="badge text-bg-warning text-decoration-none">
                    {pendingTasks.length} görev
                  </Link>
                </div>
              </div>
            </div>
          </div>

          <div className="row g-4 mb-4">
            <div className="col-lg-7">
              <div className="sp-card p-4 h-100">
                <div className="d-flex justify-content-between align-items-center mb-3">
                  <h2 className="h6 fw-bold mb-0">Son 14 Gün Çalışma & Soru Trendi</h2>
                  <Link href="/analytics" className="small text-decoration-none">
                    Detaylı Analiz →
                  </Link>
                </div>
                <StudyTrendChart data={analytics.last14DaysTrend} />
              </div>
            </div>

            <div className="col-lg-5">
              <div className="sp-card p-4 h-100">
                <div className="d-flex justify-content-between align-items-center mb-3">
                  <h2 className="h6 fw-bold mb-0">Deneme Sınavı Net Trendi</h2>
                  <Link href="/practice" className="small text-decoration-none">
                    Deneme Ekle →
                  </Link>
                </div>
                {analytics.mockNetTrend.length === 0 ? (
                  <EmptyState
                    icon="bi-bar-chart"
                    title="Henüz deneme kaydı yok"
                    description="İlk deneme sınavını ekleyerek net gelişimini grafikte görebilirsin."
                    action={
                      <Link href="/practice" className="btn btn-sm btn-primary">
                        Deneme Ekle
                      </Link>
                    }
                  />
                ) : (
                  <MockNetChart data={analytics.mockNetTrend} />
                )}
              </div>
            </div>
          </div>

          <div className="row g-4">
            <div className="col-lg-6">
              <div className="sp-card p-4 h-100">
                <div className="d-flex justify-content-between align-items-center mb-3">
                  <h2 className="h6 fw-bold mb-0">
                    <i className="bi bi-exclamation-circle text-warning me-2" aria-hidden="true" />
                    Öncelikli Tekrar Gereken Konular
                  </h2>
                  <Link href="/curriculum" className="small text-decoration-none">
                    Müfredata Git →
                  </Link>
                </div>
                {analytics.weakTopics.length === 0 ? (
                  <p className="text-secondary small mb-0">
                    Şu anda düşük güven puanlı konu bulunmuyor. Müfredattan konu
                    durumlarını güncelledikçe burası otomatik şekillenir.
                  </p>
                ) : (
                  <div className="list-group list-group-flush">
                    {analytics.weakTopics.map((topic) => (
                      <div
                        key={topic.topicId}
                        className="list-group-item px-0 d-flex justify-content-between align-items-center gap-2"
                      >
                        <div>
                          <div className="fw-semibold small">{topic.topicName}</div>
                          <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                            {topic.subjectName}
                          </div>
                        </div>
                        <div className="d-flex align-items-center gap-2">
                          <span className="badge text-bg-warning">
                            Güven: {topic.confidenceScore}/5
                          </span>
                          {topic.unresolvedMistakeCount > 0 && (
                            <span className="badge text-bg-danger">
                              {topic.unresolvedMistakeCount} hata
                            </span>
                          )}
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>

            <div className="col-lg-6">
              <div className="sp-card p-4 h-100">
                <div className="d-flex justify-content-between align-items-center mb-3">
                  <h2 className="h6 fw-bold mb-0">
                    <i className="bi bi-list-check text-primary me-2" aria-hidden="true" />
                    Aktif Koç Ödevlerin
                  </h2>
                  <Link href="/coaching" className="small text-decoration-none">
                    Tümünü Gör →
                  </Link>
                </div>
                {pendingTasks.length === 0 ? (
                  <p className="text-secondary small mb-0">
                    Bekleyen koç ödeviniz bulunmuyor.
                  </p>
                ) : (
                  <div className="list-group list-group-flush">
                    {pendingTasks.slice(0, 5).map((task) => (
                      <div
                        key={task.id}
                        className="list-group-item px-0 d-flex justify-content-between align-items-center gap-2"
                      >
                        <div>
                          <div className="fw-semibold small">{task.title}</div>
                          <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                            {task.coachName} • Son tarih: {formatDateTr(task.dueDateUtc)}
                          </div>
                        </div>
                        <span className={`badge ${ASSIGNMENT_STATUS_BADGE[task.status]}`}>
                          {ASSIGNMENT_STATUS_LABELS[task.status]}
                        </span>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          </div>
        </>
      ) : null}
    </RoleGuard>
  );
}
