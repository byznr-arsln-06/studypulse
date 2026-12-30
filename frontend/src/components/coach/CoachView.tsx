'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  ASSIGNMENT_STATUS_BADGE,
  ASSIGNMENT_STATUS_LABELS,
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  formatDateTr,
  formatMinutes,
  LINK_STATUS_LABELS,
  SCORE_BRANCH_LABELS,
  toDateOnlyInput,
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
  LinkedStudentSummaryDto,
  SubjectDto,
} from '@/types/api';

export function CoachView() {
  const { user } = useAuth();

  const [students, setStudents] = useState<LinkedStudentSummaryDto[]>([]);
  const [tasks, setTasks] = useState<AssignedTaskDto[]>([]);
  const [subjects, setSubjects] = useState<SubjectDto[]>([]);
  const [filterStudentId, setFilterStudentId] = useState<string>('');

  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isBusy, setIsBusy] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Link Student form
  const [inviteCode, setInviteCode] = useState<string>('');

  // Assign Task form
  const [taskStudentId, setTaskStudentId] = useState<string>('');
  const [taskSubjectId, setTaskSubjectId] = useState<string>('');
  const [taskTopicId, setTaskTopicId] = useState<string>('');
  const [taskTitle, setTaskTitle] = useState<string>('');
  const [taskNote, setTaskNote] = useState<string>('');
  const [taskQuestions, setTaskQuestions] = useState<string>('40');
  const [taskMinutes, setTaskMinutes] = useState<string>('60');
  const [taskDueDate, setTaskDueDate] = useState<string>(() =>
    toDateOnlyInput(new Date())
  );

  const loadData = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const qs = filterStudentId ? `?studentId=${filterStudentId}` : '';
      const [studentList, taskList, subjectList] = await Promise.all([
        apiFetch<LinkedStudentSummaryDto[]>('/api/coaching/students'),
        apiFetch<AssignedTaskDto[]>(`/api/coaching/assignments${qs}`),
        apiFetch<SubjectDto[]>('/api/curriculum/subjects'),
      ]);
      setStudents(studentList);
      setTasks(taskList);
      setSubjects(subjectList);
      const firstActive = studentList.find((s) => s.status === 'Active');
      if (firstActive) {
        setTaskStudentId((prev) => prev || firstActive.studentId);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [filterStudentId]);

  useEffect(() => {
    if (user?.role === 'Coach') {
      void loadData();
    }
  }, [user?.role, loadData]);

  const activeStudents = students.filter((s) => s.status === 'Active');
  const selectedSubject = subjects.find((s) => s.id === taskSubjectId);

  const handleLinkStudent = async (e: React.FormEvent) => {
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
        '/api/coaching/students/link',
        {
          method: 'POST',
          body: JSON.stringify({ studentInviteCode: inviteCode.trim() }),
        }
      );
      setStudents((prev) => [linked, ...prev]);
      setInviteCode('');
      setSuccess(
        `${linked.studentName} için bağlantı talebi gönderildi. Öğrencinin onaylaması bekleniyor.`
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleAssignTask = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!taskStudentId || !taskTitle.trim()) {
      setError('Aktif bir öğrenci ve ödev başlığı seçmelisiniz.');
      return;
    }
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<AssignedTaskDto>(
        '/api/coaching/assignments',
        {
          method: 'POST',
          body: JSON.stringify({
            studentId: taskStudentId,
            subjectId: taskSubjectId || null,
            topicId: taskTopicId || null,
            title: taskTitle.trim(),
            coachNote: taskNote.trim() ? taskNote.trim() : null,
            targetQuestionCount: taskQuestions.trim()
              ? Number(taskQuestions)
              : null,
            targetMinutes: taskMinutes.trim() ? Number(taskMinutes) : null,
            dueDateUtc: new Date(`${taskDueDate}T21:00:00Z`).toISOString(),
          }),
        }
      );
      setTasks((prev) => [created, ...prev]);
      setTaskTitle('');
      setTaskNote('');
      setSuccess(`"${created.title}" ödevi ${created.studentName} öğrencisine atandı.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  return (
    <RoleGuard allowedRoles={['Coach']}>
      <div className="mb-4">
        <h1 className="h3 fw-bold mb-1">Koçluk Paneli</h1>
        <p className="text-secondary mb-0">
          Öğrencilerini davet koduyla bağla, haftalık çalışma ödevleri ata ve
          ilerlemelerini takip et.
        </p>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Öğrenci ve ödev verileri yükleniyor..." />
      ) : (
        <div className="row g-4">
          <div className="col-lg-5">
            <div className="sp-card p-4 mb-4">
              <h2 className="h6 fw-bold mb-2">Öğrenci Bağla (Davet Kodu)</h2>
              <p className="text-secondary small">
                Öğrencinizin profilinde yer alan <code>SP-XXXXXX</code> kodunu
                girin.
              </p>
              <form onSubmit={handleLinkStudent} className="input-group">
                <input
                  type="text"
                  required
                  className="form-control text-uppercase"
                  placeholder="SP-XXXXXX"
                  value={inviteCode}
                  onChange={(e) => setInviteCode(e.target.value)}
                />
                <button
                  type="submit"
                  className="btn btn-primary fw-semibold"
                  disabled={isBusy}
                >
                  Bağlantı İste
                </button>
              </form>
            </div>

            <div className="sp-card p-4">
              <h2 className="h6 fw-bold mb-3">Ödev Ata</h2>
              {activeStudents.length === 0 ? (
                <p className="text-secondary small mb-0">
                  Ödev atayabilmek için en az bir aktif onaylı öğrenciniz
                  olmalıdır.
                </p>
              ) : (
                <form onSubmit={handleAssignTask}>
                  <div className="mb-3">
                    <label htmlFor="tkStu" className="form-label small fw-medium">
                      Öğrenci
                    </label>
                    <select
                      id="tkStu"
                      required
                      className="form-select"
                      value={taskStudentId}
                      onChange={(e) => setTaskStudentId(e.target.value)}
                    >
                      {activeStudents.map((s) => (
                        <option key={s.studentId} value={s.studentId}>
                          {s.studentName}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div className="mb-3">
                    <label htmlFor="tkTitle" className="form-label small fw-medium">
                      Ödev Başlığı
                    </label>
                    <input
                      id="tkTitle"
                      type="text"
                      required
                      className="form-control"
                      placeholder="Örn: TYT Problem Kampı - Gün 3"
                      value={taskTitle}
                      onChange={(e) => setTaskTitle(e.target.value)}
                    />
                  </div>

                  <div className="row g-2 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="tkSub" className="form-label small fw-medium">
                        Ders (Opsiyonel)
                      </label>
                      <select
                        id="tkSub"
                        className="form-select"
                        value={taskSubjectId}
                        onChange={(e) => {
                          setTaskSubjectId(e.target.value);
                          setTaskTopicId('');
                        }}
                      >
                        <option value="">Genel</option>
                        {subjects.map((s) => (
                          <option key={s.id} value={s.id}>
                            {s.name}
                          </option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="tkTop" className="form-label small fw-medium">
                        Konu (Opsiyonel)
                      </label>
                      <select
                        id="tkTop"
                        className="form-select"
                        disabled={!selectedSubject}
                        value={taskTopicId}
                        onChange={(e) => setTaskTopicId(e.target.value)}
                      >
                        <option value="">Seçiniz</option>
                        {selectedSubject?.topics.map((t) => (
                          <option key={t.id} value={t.id}>
                            {t.name}
                          </option>
                        ))}
                      </select>
                    </div>
                  </div>

                  <div className="row g-2 mb-3">
                    <div className="col-sm-4">
                      <label htmlFor="tkQ" className="form-label small fw-medium">
                        Hedef Soru
                      </label>
                      <input
                        id="tkQ"
                        type="number"
                        min={0}
                        className="form-control"
                        value={taskQuestions}
                        onChange={(e) => setTaskQuestions(e.target.value)}
                      />
                    </div>
                    <div className="col-sm-4">
                      <label htmlFor="tkMin" className="form-label small fw-medium">
                        Hedef dk
                      </label>
                      <input
                        id="tkMin"
                        type="number"
                        min={10}
                        className="form-control"
                        value={taskMinutes}
                        onChange={(e) => setTaskMinutes(e.target.value)}
                      />
                    </div>
                    <div className="col-sm-4">
                      <label htmlFor="tkDue" className="form-label small fw-medium">
                        Son Tarih
                      </label>
                      <input
                        id="tkDue"
                        type="date"
                        required
                        className="form-control"
                        value={taskDueDate}
                        onChange={(e) => setTaskDueDate(e.target.value)}
                      />
                    </div>
                  </div>

                  <div className="mb-3">
                    <label htmlFor="tkNote" className="form-label small fw-medium">
                      Koç Notu
                    </label>
                    <textarea
                      id="tkNote"
                      rows={2}
                      className="form-control"
                      placeholder="Süre tutarak çözmeni istiyorum..."
                      value={taskNote}
                      onChange={(e) => setTaskNote(e.target.value)}
                    />
                  </div>

                  <button
                    type="submit"
                    className="btn btn-primary w-100 fw-semibold"
                    disabled={isBusy}
                  >
                    {isBusy ? 'Atanıyor...' : 'Ödevi Ata'}
                  </button>
                </form>
              )}
            </div>
          </div>

          <div className="col-lg-7">
            <div className="sp-card p-4 mb-4">
              <h2 className="h6 fw-bold mb-3">
                Öğrencilerim ({students.length})
              </h2>
              {students.length === 0 ? (
                <EmptyState
                  icon="bi-people"
                  title="Henüz bağlı öğrenciniz yok"
                  description="Sol üstteki formdan öğrenci davet kodu girerek bağlantı talebi gönderebilirsiniz."
                />
              ) : (
                <div className="table-responsive">
                  <table className="table table-hover align-middle mb-0">
                    <thead className="table-light">
                      <tr>
                        <th>Öğrenci</th>
                        <th>Hedef</th>
                        <th>Durum</th>
                        <th>Seri / 7 Gün</th>
                        <th>Son Deneme</th>
                      </tr>
                    </thead>
                    <tbody>
                      {students.map((st) => (
                        <tr key={st.linkId}>
                          <td>
                            <div className="fw-semibold small">
                              {st.studentName}
                            </div>
                            <div
                              className="text-secondary"
                              style={{ fontSize: '0.78rem' }}
                            >
                              {st.studentEmail}
                            </div>
                          </td>
                          <td className="small">
                            {st.targetExam
                              ? EXAM_TYPE_LABELS[st.targetExam]
                              : '-'}
                            {st.scoreBranch
                              ? ` • ${SCORE_BRANCH_LABELS[st.scoreBranch]}`
                              : ''}
                          </td>
                          <td>
                            <span
                              className={`badge ${
                                st.status === 'Active'
                                  ? 'text-bg-success'
                                  : 'text-bg-warning'
                              }`}
                            >
                              {LINK_STATUS_LABELS[st.status]}
                            </span>
                          </td>
                          <td className="small">
                            {st.currentStreakDays} gün •{' '}
                            {formatMinutes(st.last7DaysStudyMinutes)}
                          </td>
                          <td className="small fw-semibold">
                            {st.latestMockNet !== null
                              ? `${st.latestMockNet} net`
                              : '-'}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            <div className="sp-card p-4">
              <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
                <h2 className="h6 fw-bold mb-0">Atanan Ödevler ({tasks.length})</h2>
                <select
                  className="form-select form-select-sm"
                  style={{ width: 'auto' }}
                  aria-label="Öğrenciye göre filtrele"
                  value={filterStudentId}
                  onChange={(e) => setFilterStudentId(e.target.value)}
                >
                  <option value="">Tüm Öğrenciler</option>
                  {activeStudents.map((s) => (
                    <option key={s.studentId} value={s.studentId}>
                      {s.studentName}
                    </option>
                  ))}
                </select>
              </div>

              {tasks.length === 0 ? (
                <p className="text-secondary small mb-0">
                  Bu filtrede atanmış ödev bulunmuyor.
                </p>
              ) : (
                <div className="d-flex flex-column gap-2">
                  {tasks.map((t) => (
                    <div key={t.id} className="p-3 rounded-3 border bg-light">
                      <div className="d-flex justify-content-between align-items-start gap-2">
                        <div>
                          <div className="fw-semibold small">{t.title}</div>
                          <div
                            className="text-secondary"
                            style={{ fontSize: '0.78rem' }}
                          >
                            {t.studentName}
                            {t.subjectName ? ` • ${t.subjectName}` : ''} • Son
                            tarih: {formatDateTr(t.dueDateUtc)}
                          </div>
                        </div>
                        <span
                          className={`badge ${ASSIGNMENT_STATUS_BADGE[t.status]}`}
                        >
                          {ASSIGNMENT_STATUS_LABELS[t.status]}
                        </span>
                      </div>
                      {t.coachNote && (
                        <div className="small text-secondary mt-1">
                          {t.coachNote}
                        </div>
                      )}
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
