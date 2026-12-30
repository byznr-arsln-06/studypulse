'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  ASSIGNMENT_STATUS_BADGE,
  ASSIGNMENT_STATUS_LABELS,
  extractErrorMessage,
  formatDateTimeTr,
  formatDateTr,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  AssignedTaskDto,
  AssignmentStatus,
  PendingLinkRequestDto,
  ProfileDto,
} from '@/types/api';

export function StudentCoachingView() {
  const { user, syncUser } = useAuth();

  const [inviteCode, setInviteCode] = useState<string | null>(
    user?.inviteCode ?? null
  );
  const [pendingLinks, setPendingLinks] = useState<PendingLinkRequestDto[]>([]);
  const [tasks, setTasks] = useState<AssignedTaskDto[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isBusy, setIsBusy] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [profile, links, assigned] = await Promise.all([
        apiFetch<ProfileDto>('/api/profile/me'),
        apiFetch<PendingLinkRequestDto[]>('/api/coaching/pending-links'),
        apiFetch<AssignedTaskDto[]>('/api/coaching/my-assignments'),
      ]);
      setInviteCode(profile.inviteCode);
      setPendingLinks(links);
      setTasks(assigned);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadData();
    }
  }, [user?.role, loadData]);

  const handleCopyInviteCode = async () => {
    if (!inviteCode) {
      return;
    }
    try {
      await navigator.clipboard.writeText(inviteCode);
      setSuccess('Davet kodu panoya kopyalandı.');
    } catch {
      setError('Davet kodu kopyalanamadı.');
    }
  };

  const handleRegenerateCode = async () => {
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const res = await apiFetch<{ inviteCode: string }>(
        '/api/profile/invite-code/regenerate',
        { method: 'POST' }
      );
      setInviteCode(res.inviteCode);
      syncUser({ inviteCode: res.inviteCode });
      setSuccess('Yeni öğrenci davet kodunuz oluşturuldu.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleRespondLink = async (
    req: PendingLinkRequestDto,
    accept: boolean
  ) => {
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    const roleSegment = req.requesterRole.toLowerCase() === 'parent' ? 'parent' : 'coach';
    try {
      await apiFetch<void>(
        `/api/coaching/pending-links/${roleSegment}/${req.linkId}/respond?accept=${accept}`,
        { method: 'POST' }
      );
      setPendingLinks((prev) => prev.filter((item) => item.linkId !== req.linkId));
      setSuccess(
        accept
          ? `${req.requesterName} bağlantı talebi onaylandı.`
          : `${req.requesterName} bağlantı talebi reddedildi.`
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleUpdateTaskStatus = async (
    taskId: string,
    status: AssignmentStatus
  ) => {
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const updated = await apiFetch<AssignedTaskDto>(
        `/api/coaching/my-assignments/${taskId}/status`,
        {
          method: 'PATCH',
          body: JSON.stringify({ status }),
        }
      );
      setTasks((prev) => prev.map((t) => (t.id === taskId ? updated : t)));
      setSuccess('Ödev durumu güncellendi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="mb-4">
        <h1 className="h3 fw-bold mb-1">Koç & Veli Bağlantıları ve Ödevler</h1>
        <p className="text-secondary mb-0">
          Koçunun ve velinin hesabına bağlanmak için davet kodunu paylaş, gelen
          istekleri onayla ve ödevlerini yönet.
        </p>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Koçluk ve bağlantı bilgileri yükleniyor..." />
      ) : (
        <div className="row g-4">
          <div className="col-lg-5">
            <div className="sp-card p-4 mb-4">
              <h2 className="h6 fw-bold mb-2">Öğrenci Davet Kodun</h2>
              <p className="text-secondary small">
                Koçun veya velin kendi panelinden bu kodu girerek sana bağlantı
                isteği gönderebilir.
              </p>
              <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 p-3 rounded-3 bg-light border mb-3">
                <span className="fs-4 fw-bold text-primary letter-spacing-1">
                  {inviteCode ?? 'Kod yok'}
                </span>
                <div className="d-flex gap-2">
                  <button
                    type="button"
                    className="btn btn-sm btn-outline-primary"
                    disabled={!inviteCode}
                    onClick={() => void handleCopyInviteCode()}
                  >
                    <i className="bi bi-clipboard me-1" aria-hidden="true" />
                    Kopyala
                  </button>
                  <button
                    type="button"
                    className="btn btn-sm btn-outline-secondary"
                    disabled={isBusy}
                    onClick={() => void handleRegenerateCode()}
                  >
                    Yenile
                  </button>
                </div>
              </div>
            </div>

            <div className="sp-card p-4">
              <h2 className="h6 fw-bold mb-3">
                Bekleyen Bağlantı İstekleri ({pendingLinks.length})
              </h2>
              {pendingLinks.length === 0 ? (
                <p className="text-secondary small mb-0">
                  Şu anda onayınızı bekleyen koç veya veli isteği yok.
                </p>
              ) : (
                <div className="d-flex flex-column gap-2">
                  {pendingLinks.map((req) => (
                    <div key={req.linkId} className="p-3 rounded-3 border bg-light">
                      <div className="d-flex justify-content-between align-items-center mb-1">
                        <span className="fw-bold small">{req.requesterName}</span>
                        <span className="badge text-bg-info">
                          {req.requesterRole.toLowerCase() === 'parent'
                            ? 'Veli'
                            : 'Koç'}
                        </span>
                      </div>
                      <div className="text-secondary small mb-2">
                        Talep tarihi: {formatDateTimeTr(req.requestedAtUtc)}
                      </div>
                      <div className="d-flex gap-2">
                        <button
                          type="button"
                          className="btn btn-sm btn-success flex-grow-1"
                          disabled={isBusy}
                          onClick={() => void handleRespondLink(req, true)}
                        >
                          Onayla
                        </button>
                        <button
                          type="button"
                          className="btn btn-sm btn-outline-danger flex-grow-1"
                          disabled={isBusy}
                          onClick={() => void handleRespondLink(req, false)}
                        >
                          Reddet
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>

          <div className="col-lg-7">
            <div className="sp-card p-4">
              <h2 className="h6 fw-bold mb-3">
                Koçumun Atadığı Ödevler ({tasks.length})
              </h2>
              {tasks.length === 0 ? (
                <EmptyState
                  icon="bi-clipboard-check"
                  title="Henüz atanmış ödev yok"
                  description="Koçun tarafından bir ödev atandığında burada ve çalışma planında otomatik görünür."
                />
              ) : (
                <div className="d-flex flex-column gap-3">
                  {tasks.map((task) => (
                    <div key={task.id} className="p-3 rounded-3 border bg-white">
                      <div className="d-flex flex-wrap justify-content-between align-items-start gap-2 mb-2">
                        <div>
                          <h3 className="h6 fw-bold mb-0">{task.title}</h3>
                          <small className="text-secondary">
                            Koç: {task.coachName}
                            {task.subjectName ? ` • ${task.subjectName}` : ''}
                            {task.topicName ? ` (${task.topicName})` : ''}
                          </small>
                        </div>
                        <span
                          className={`badge ${
                            ASSIGNMENT_STATUS_BADGE[task.status]
                          }`}
                        >
                          {ASSIGNMENT_STATUS_LABELS[task.status]}
                        </span>
                      </div>

                      {task.coachNote && (
                        <p className="small bg-light p-2 rounded-2 mb-2">
                          {task.coachNote}
                        </p>
                      )}

                      <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 pt-2 border-top">
                        <div className="small text-secondary">
                          Son Tarih: <strong>{formatDateTr(task.dueDateUtc)}</strong>
                          {task.targetQuestionCount
                            ? ` • Hedef: ${task.targetQuestionCount} soru`
                            : ''}
                          {task.targetMinutes
                            ? ` • ${task.targetMinutes} dk`
                            : ''}
                        </div>

                        <select
                          className="form-select form-select-sm"
                          style={{ width: 'auto' }}
                          aria-label="Ödev durumu"
                          disabled={isBusy}
                          value={task.status}
                          onChange={(e) =>
                            void handleUpdateTaskStatus(
                              task.id,
                              e.target.value as AssignmentStatus
                            )
                          }
                        >
                          {(
                            [
                              'Assigned',
                              'InProgress',
                              'Completed',
                              'Missed',
                            ] as AssignmentStatus[]
                          ).map((st) => (
                            <option key={st} value={st}>
                              {ASSIGNMENT_STATUS_LABELS[st]}
                            </option>
                          ))}
                        </select>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </RoleGuard>
  );
}
