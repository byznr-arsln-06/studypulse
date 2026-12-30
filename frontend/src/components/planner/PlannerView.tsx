'use client';

import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import { useFocusTimer } from '@/context/FocusTimerContext';
import {
  addDays,
  extractErrorMessage,
  formatDateTimeTr,
  formatDateTr,
  getMondayOfWeek,
  SESSION_MODE_LABELS,
  toDateOnlyInput,
  toTimeOnlyPayload,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  StudyPlanItemDto,
  StudySessionDto,
  StudySessionMode,
  SubjectDto,
} from '@/types/api';

export function PlannerView() {
  const { user } = useAuth();
  const { startTimer, hasActiveSession, completionVersion, isSubmitting: timerBusy } =
    useFocusTimer();

  const [weekStart, setWeekStart] = useState<Date>(() =>
    getMondayOfWeek(new Date())
  );
  const [plans, setPlans] = useState<StudyPlanItemDto[]>([]);
  const [sessions, setSessions] = useState<StudySessionDto[]>([]);
  const [subjects, setSubjects] = useState<SubjectDto[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isSaving, setIsSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Add Plan Modal
  const [showPlanModal, setShowPlanModal] = useState<boolean>(false);
  const [planSubjectId, setPlanSubjectId] = useState<string>('');
  const [planTopicId, setPlanTopicId] = useState<string>('');
  const [planTitle, setPlanTitle] = useState<string>('');
  const [planDate, setPlanDate] = useState<string>(() =>
    toDateOnlyInput(new Date())
  );
  const [planTime, setPlanTime] = useState<string>('09:00');
  const [planMinutes, setPlanMinutes] = useState<number>(60);

  // Reschedule Modal
  const [showRescheduleModal, setShowRescheduleModal] = useState<boolean>(false);
  const [rescheduleFrom, setRescheduleFrom] = useState<string>(() =>
    toDateOnlyInput(addDays(new Date(), -1))
  );
  const [rescheduleTo, setRescheduleTo] = useState<string>(() =>
    toDateOnlyInput(new Date())
  );

  // Manual Session Modal
  const [showManualModal, setShowManualModal] = useState<boolean>(false);
  const [manSubjectId, setManSubjectId] = useState<string>('');
  const [manTopicId, setManTopicId] = useState<string>('');
  const [manMode, setManMode] = useState<StudySessionMode>('Pomodoro');
  const [manDateTime, setManDateTime] = useState<string>(() => {
    const now = new Date();
    now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
    return now.toISOString().slice(0, 16);
  });
  const [manMinutes, setManMinutes] = useState<number>(40);
  const [manBreak, setManBreak] = useState<number>(5);
  const [manRating, setManRating] = useState<number>(4);
  const [manNote, setManNote] = useState<string>('');

  const weekEnd = useMemo(() => addDays(weekStart, 6), [weekStart]);
  const weekDays = useMemo(
    () => Array.from({ length: 7 }, (_, i) => addDays(weekStart, i)),
    [weekStart]
  );

  const loadData = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    const startStr = toDateOnlyInput(weekStart);
    const endStr = toDateOnlyInput(weekEnd);
    try {
      const [planRows, sessionRows, subjectRows] = await Promise.all([
        apiFetch<StudyPlanItemDto[]>(
          `/api/planner?startDate=${startStr}&endDate=${endStr}`
        ),
        apiFetch<StudySessionDto[]>('/api/sessions?days=14'),
        apiFetch<SubjectDto[]>('/api/curriculum/subjects'),
      ]);
      setPlans(planRows);
      setSessions(sessionRows);
      setSubjects(subjectRows);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [weekStart, weekEnd]);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadData();
    }
  }, [user?.role, loadData, completionVersion]);

  const selectedPlanSubject = subjects.find((s) => s.id === planSubjectId);
  const selectedManualSubject = subjects.find((s) => s.id === manSubjectId);

  const handleCreatePlan = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!planTitle.trim()) {
      setError('Plan başlığı zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<StudyPlanItemDto>('/api/planner', {
        method: 'POST',
        body: JSON.stringify({
          subjectId: planSubjectId || null,
          topicId: planTopicId || null,
          title: planTitle.trim(),
          plannedDate: planDate,
          plannedStartTime: toTimeOnlyPayload(planTime),
          plannedMinutes: planMinutes,
        }),
      });
      setShowPlanModal(false);
      setPlanTitle('');
      setSuccess('Çalışma planı eklendi.');
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleTogglePlan = async (planId: string) => {
    setError(null);
    try {
      const updated = await apiFetch<StudyPlanItemDto>(
        `/api/planner/${planId}/toggle`,
        { method: 'PATCH' }
      );
      setPlans((prev) => prev.map((p) => (p.id === planId ? updated : p)));
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleDeletePlan = async (planId: string) => {
    setError(null);
    try {
      await apiFetch<void>(`/api/planner/${planId}`, { method: 'DELETE' });
      setPlans((prev) => prev.filter((p) => p.id !== planId));
      setSuccess('Plan maddesi silindi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleReschedule = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const res = await apiFetch<{ movedCount: number }>('/api/planner/reschedule', {
        method: 'POST',
        body: JSON.stringify({
          fromDate: rescheduleFrom,
          toDate: rescheduleTo,
        }),
      });
      setShowRescheduleModal(false);
      setSuccess(
        res.movedCount > 0
          ? `${res.movedCount} tamamlanmayan görev ${rescheduleTo} tarihine aktarıldı.`
          : 'Seçili kaynak tarihte aktarılacak tamamlanmamış görev bulunamadı.'
      );
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleLogManualSession = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const isoStart = new Date(manDateTime).toISOString();
      const created = await apiFetch<StudySessionDto>('/api/sessions/manual', {
        method: 'POST',
        body: JSON.stringify({
          subjectId: manSubjectId || null,
          topicId: manTopicId || null,
          mode: manMode,
          startedAtUtc: isoStart,
          netStudyMinutes: manMinutes,
          breakMinutes: manBreak,
          focusRating: manRating,
          sessionNote: manNote.trim() ? manNote.trim() : null,
        }),
      });
      setSessions((prev) => [created, ...prev]);
      setShowManualModal(false);
      setManNote('');
      setSuccess(`${created.netStudyMinutes} dakikalık manuel oturum kaydedildi.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Haftalık Çalışma Planı & Oturumlar</h1>
          <p className="text-secondary mb-0">
            Günlük görevlerini planla, yarım kalanları aktar ve odak oturumlarını
            takip et.
          </p>
        </div>

        <div className="d-flex flex-wrap gap-2">
          <button
            type="button"
            className="btn btn-outline-secondary btn-sm"
            onClick={() => setShowRescheduleModal(true)}
          >
            <i className="bi bi-arrow-right-circle me-1" aria-hidden="true" />
            Tamamlanmayanları Aktar
          </button>
          <button
            type="button"
            className="btn btn-outline-primary btn-sm"
            onClick={() => setShowManualModal(true)}
          >
            <i className="bi bi-clock-history me-1" aria-hidden="true" />
            Manuel Oturum Ekle
          </button>
          <button
            type="button"
            className="btn btn-primary btn-sm fw-semibold"
            onClick={() => setShowPlanModal(true)}
          >
            <i className="bi bi-plus-lg me-1" aria-hidden="true" />
            Plan Ekle
          </button>
        </div>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      <div className="sp-card p-3 mb-4 d-flex flex-wrap align-items-center justify-content-between gap-2">
        <button
          type="button"
          className="btn btn-sm btn-light border"
          onClick={() => setWeekStart((d) => addDays(d, -7))}
        >
          <i className="bi bi-chevron-left me-1" aria-hidden="true" />
          Önceki Hafta
        </button>
        <div className="fw-semibold">
          {formatDateTr(toDateOnlyInput(weekStart))} —{' '}
          {formatDateTr(toDateOnlyInput(weekEnd))}
        </div>
        <div className="d-flex gap-2">
          <button
            type="button"
            className="btn btn-sm btn-outline-secondary"
            onClick={() => setWeekStart(getMondayOfWeek(new Date()))}
          >
            Bu Hafta
          </button>
          <button
            type="button"
            className="btn btn-sm btn-light border"
            onClick={() => setWeekStart((d) => addDays(d, 7))}
          >
            Sonraki Hafta
            <i className="bi bi-chevron-right ms-1" aria-hidden="true" />
          </button>
        </div>
      </div>

      {isLoading ? (
        <LoadingState message="Plan ve oturum geçmişi yükleniyor..." />
      ) : (
        <>
          <div className="row g-3 mb-5">
            {weekDays.map((dayObj) => {
              const dateKey = toDateOnlyInput(dayObj);
              const isToday = dateKey === toDateOnlyInput(new Date());
              const dayPlans = plans.filter((p) => p.plannedDate === dateKey);
              const dayLabel = new Intl.DateTimeFormat('tr-TR', {
                weekday: 'long',
                day: '2-digit',
                month: 'short',
              }).format(dayObj);

              return (
                <div key={dateKey} className="col-md-6 col-xl-4">
                  <div
                    className={`sp-card p-3 h-100 ${
                      isToday ? 'border-primary border-2' : ''
                    }`}
                  >
                    <div className="d-flex justify-content-between align-items-center pb-2 mb-3 border-bottom">
                      <span className="fw-bold text-capitalize small">
                        {dayLabel}
                        {isToday && (
                          <span className="badge text-bg-primary ms-2">Bugün</span>
                        )}
                      </span>
                      <button
                        type="button"
                        className="btn btn-link btn-sm p-0 text-decoration-none"
                        onClick={() => {
                          setPlanDate(dateKey);
                          setShowPlanModal(true);
                        }}
                      >
                        + Ekle
                      </button>
                    </div>

                    {dayPlans.length === 0 ? (
                      <p className="text-secondary small mb-0">
                        Bu gün için planlanmış görev yok.
                      </p>
                    ) : (
                      <div className="d-flex flex-column gap-2">
                        {dayPlans.map((item) => (
                          <div
                            key={item.id}
                            className={`p-2 rounded-3 border ${
                              item.isCompleted
                                ? 'bg-success-subtle bg-opacity-25'
                                : 'bg-light'
                            }`}
                          >
                            <div className="d-flex align-items-start justify-content-between gap-2">
                              <div className="form-check mb-0">
                                <input
                                  id={`plan-${item.id}`}
                                  type="checkbox"
                                  className="form-check-input"
                                  checked={item.isCompleted}
                                  onChange={() => void handleTogglePlan(item.id)}
                                />
                                <label
                                  htmlFor={`plan-${item.id}`}
                                  className={`form-check-label fw-semibold small ${
                                    item.isCompleted
                                      ? 'text-decoration-line-through text-secondary'
                                      : ''
                                  }`}
                                >
                                  {item.title}
                                </label>
                              </div>
                              <div className="d-flex gap-1">
                                {!hasActiveSession && !item.isCompleted && (
                                  <button
                                    type="button"
                                    className="btn btn-sm btn-outline-success py-0 px-1"
                                    disabled={timerBusy}
                                    title="Odak Sayacını Başlat"
                                    onClick={() =>
                                      void startTimer({
                                        mode: 'Pomodoro',
                                        subjectId: item.subjectId,
                                        subjectName: item.subjectName,
                                        topicId: item.topicId,
                                        topicName: item.topicName,
                                        targetMinutes: Math.min(
                                          120,
                                          Math.max(15, item.plannedMinutes)
                                        ),
                                      })
                                    }
                                  >
                                    <i className="bi bi-play-fill" aria-hidden="true" />
                                  </button>
                                )}
                                <button
                                  type="button"
                                  className="btn btn-sm btn-outline-danger py-0 px-1"
                                  title="Sil"
                                  onClick={() => void handleDeletePlan(item.id)}
                                >
                                  <i className="bi bi-trash" aria-hidden="true" />
                                </button>
                              </div>
                            </div>

                            <div className="d-flex flex-wrap gap-1 mt-1">
                              {item.subjectName && (
                                <span
                                  className="badge text-white"
                                  style={{
                                    backgroundColor:
                                      item.subjectColorHex || '#4f46e5',
                                    fontSize: '0.7rem',
                                  }}
                                >
                                  {item.subjectName}
                                </span>
                              )}
                              <span className="badge text-bg-light border text-secondary">
                                {item.plannedStartTime
                                  ? `${item.plannedStartTime.slice(0, 5)} • `
                                  : ''}
                                {item.plannedMinutes} dk
                              </span>
                              {item.carriedOverFromDate && (
                                <span className="badge text-bg-warning">
                                  Devreden ({item.carriedOverFromDate})
                                </span>
                              )}
                              {item.assignedTaskId && (
                                <span className="badge text-bg-info">Koç Ödevi</span>
                              )}
                            </div>
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                </div>
              );
            })}
          </div>

          <div className="sp-card p-4">
            <h2 className="h5 fw-bold mb-3">Son 14 Gün Çalışma Oturumları</h2>
            {sessions.length === 0 ? (
              <EmptyState
                icon="bi-stopwatch"
                title="Henüz çalışma oturumu kaydı yok"
                description="Alttaki Odak Sayacı'nı başlatarak veya manuel oturum ekleyerek kayıt oluşturabilirsin."
              />
            ) : (
              <div className="table-responsive">
                <table className="table table-hover align-middle mb-0">
                  <thead className="table-light">
                    <tr>
                      <th>Tarih</th>
                      <th>Ders / Konu</th>
                      <th>Mod</th>
                      <th>Net Süre</th>
                      <th>Odak</th>
                      <th>Not</th>
                    </tr>
                  </thead>
                  <tbody>
                    {sessions.map((s) => (
                      <tr key={s.id}>
                        <td className="small">{formatDateTimeTr(s.startedAtUtc)}</td>
                        <td>
                          <div className="fw-semibold small">
                            {s.subjectName ?? 'Genel Çalışma'}
                          </div>
                          {s.topicName && (
                            <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                              {s.topicName}
                            </div>
                          )}
                        </td>
                        <td>
                          <span className="badge text-bg-light border text-secondary">
                            {SESSION_MODE_LABELS[s.mode]}
                          </span>
                        </td>
                        <td className="fw-semibold text-primary">
                          {s.netStudyMinutes} dk
                        </td>
                        <td>
                          {s.focusRating ? (
                            <span className="text-warning small">
                              {'★'.repeat(s.focusRating)}
                            </span>
                          ) : (
                            '-'
                          )}
                        </td>
                        <td className="small text-secondary">
                          {s.sessionNote ?? '-'}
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

      {showPlanModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleCreatePlan}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Yeni Çalışma Planı Ekle</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowPlanModal(false)} />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="plTitle" className="form-label fw-medium">Başlık</label>
                    <input
                      id="plTitle"
                      type="text"
                      required
                      className="form-control"
                      placeholder="Örn: 40 Paragraf Sorusu"
                      value={planTitle}
                      onChange={(e) => setPlanTitle(e.target.value)}
                    />
                  </div>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="plSub" className="form-label fw-medium">Ders (Opsiyonel)</label>
                      <select
                        id="plSub"
                        className="form-select"
                        value={planSubjectId}
                        onChange={(e) => {
                          setPlanSubjectId(e.target.value);
                          setPlanTopicId('');
                        }}
                      >
                        <option value="">Genel</option>
                        {subjects.map((s) => (
                          <option key={s.id} value={s.id}>{s.name}</option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="plTopic" className="form-label fw-medium">Konu (Opsiyonel)</label>
                      <select
                        id="plTopic"
                        className="form-select"
                        disabled={!selectedPlanSubject}
                        value={planTopicId}
                        onChange={(e) => setPlanTopicId(e.target.value)}
                      >
                        <option value="">Seçiniz</option>
                        {selectedPlanSubject?.topics.map((t) => (
                          <option key={t.id} value={t.id}>{t.name}</option>
                        ))}
                      </select>
                    </div>
                  </div>
                  <div className="row g-3">
                    <div className="col-sm-4">
                      <label htmlFor="plDate" className="form-label fw-medium">Tarih</label>
                      <input id="plDate" type="date" required className="form-control" value={planDate} onChange={(e) => setPlanDate(e.target.value)} />
                    </div>
                    <div className="col-sm-4">
                      <label htmlFor="plTime" className="form-label fw-medium">Saat</label>
                      <input id="plTime" type="time" className="form-control" value={planTime} onChange={(e) => setPlanTime(e.target.value)} />
                    </div>
                    <div className="col-sm-4">
                      <label htmlFor="plMin" className="form-label fw-medium">Süre (dk)</label>
                      <input id="plMin" type="number" min={5} max={720} required className="form-control" value={planMinutes} onChange={(e) => setPlanMinutes(Number(e.target.value) || 30)} />
                    </div>
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowPlanModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isSaving}>
                    {isSaving ? 'Ekleniyor...' : 'Kaydet'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {showRescheduleModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleReschedule}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Tamamlanmayan Görevleri Aktar</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowRescheduleModal(false)} />
                </div>
                <div className="modal-body">
                  <p className="text-secondary small">
                    Seçtiğiniz kaynak tarihte tamamlanmamış tüm görevler hedef tarihe devredilir.
                  </p>
                  <div className="row g-3">
                    <div className="col-sm-6">
                      <label htmlFor="resFrom" className="form-label fw-medium">Kaynak Tarih</label>
                      <input id="resFrom" type="date" required className="form-control" value={rescheduleFrom} onChange={(e) => setRescheduleFrom(e.target.value)} />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="resTo" className="form-label fw-medium">Hedef Tarih</label>
                      <input id="resTo" type="date" required className="form-control" value={rescheduleTo} onChange={(e) => setRescheduleTo(e.target.value)} />
                    </div>
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowRescheduleModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isSaving}>
                    {isSaving ? 'Aktarılıyor...' : 'Aktar'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {showManualModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleLogManualSession}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Geçmiş / Manuel Çalışma Oturumu</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowManualModal(false)} />
                </div>
                <div className="modal-body">
                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="manSub" className="form-label fw-medium">Ders</label>
                      <select
                        id="manSub"
                        className="form-select"
                        value={manSubjectId}
                        onChange={(e) => {
                          setManSubjectId(e.target.value);
                          setManTopicId('');
                        }}
                      >
                        <option value="">Genel</option>
                        {subjects.map((s) => (
                          <option key={s.id} value={s.id}>{s.name}</option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="manTop" className="form-label fw-medium">Konu</label>
                      <select
                        id="manTop"
                        className="form-select"
                        disabled={!selectedManualSubject}
                        value={manTopicId}
                        onChange={(e) => setManTopicId(e.target.value)}
                      >
                        <option value="">Seçiniz</option>
                        {selectedManualSubject?.topics.map((t) => (
                          <option key={t.id} value={t.id}>{t.name}</option>
                        ))}
                      </select>
                    </div>
                  </div>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="manMode" className="form-label fw-medium">Mod</label>
                      <select id="manMode" className="form-select" value={manMode} onChange={(e) => setManMode(e.target.value as StudySessionMode)}>
                        <option value="Pomodoro">Pomodoro</option>
                        <option value="CustomTimer">Özel Sayaç</option>
                        <option value="Stopwatch">Kronometre</option>
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="manDt" className="form-label fw-medium">Başlangıç Zamanı</label>
                      <input id="manDt" type="datetime-local" required className="form-control" value={manDateTime} onChange={(e) => setManDateTime(e.target.value)} />
                    </div>
                  </div>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-4">
                      <label htmlFor="manMin" className="form-label fw-medium">Net Süre (dk)</label>
                      <input id="manMin" type="number" min={1} max={720} required className="form-control" value={manMinutes} onChange={(e) => setManMinutes(Number(e.target.value) || 1)} />
                    </div>
                    <div className="col-sm-4">
                      <label htmlFor="manBrk" className="form-label fw-medium">Mola (dk)</label>
                      <input id="manBrk" type="number" min={0} max={240} className="form-control" value={manBreak} onChange={(e) => setManBreak(Number(e.target.value) || 0)} />
                    </div>
                    <div className="col-sm-4">
                      <label htmlFor="manRat" className="form-label fw-medium">Odak (1–5)</label>
                      <input id="manRat" type="number" min={1} max={5} className="form-control" value={manRating} onChange={(e) => setManRating(Number(e.target.value) || 4)} />
                    </div>
                  </div>
                  <div>
                    <label htmlFor="manNote" className="form-label fw-medium">Not</label>
                    <input id="manNote" type="text" className="form-control" value={manNote} onChange={(e) => setManNote(e.target.value)} placeholder="Kısa çalışma notu..." />
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowManualModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isSaving}>
                    {isSaving ? 'Kaydediliyor...' : 'Oturumu Kaydet'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </RoleGuard>
  );
}
