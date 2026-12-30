'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import { useFocusTimer } from '@/context/FocusTimerContext';
import {
  BRANCHES_BY_EXAM,
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  formatDateTimeTr,
  SCORE_BRANCH_LABELS,
  TOPIC_STATUS_BADGE,
  TOPIC_STATUS_LABELS,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  ExamType,
  ScoreBranch,
  SubjectDto,
  TopicProgressItemDto,
  TopicStatus,
} from '@/types/api';

export function CurriculumView() {
  const { user } = useAuth();
  const { startTimer, hasActiveSession, isSubmitting: timerBusy } =
    useFocusTimer();

  const [subjects, setSubjects] = useState<SubjectDto[]>([]);
  const [examFilter, setExamFilter] = useState<ExamType | 'ALL'>('ALL');
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [expandedSubjectId, setExpandedSubjectId] = useState<string | null>(null);

  // Subject create state
  const [showNewSubject, setShowNewSubject] = useState<boolean>(false);
  const [newSubName, setNewSubName] = useState<string>('');
  const [newSubExam, setNewSubExam] = useState<ExamType>('Yks');
  const [newSubBranch, setNewSubBranch] = useState<ScoreBranch>('YksTyt');
  const [newSubColor, setNewSubColor] = useState<string>('#4f46e5');
  const [isSaving, setIsSaving] = useState<boolean>(false);

  // Topic create state
  const [topicModalSubject, setTopicModalSubject] = useState<SubjectDto | null>(null);
  const [newTopicName, setNewTopicName] = useState<string>('');
  const [newTopicMinutes, setNewTopicMinutes] = useState<number>(60);
  const [newTopicDifficulty, setNewTopicDifficulty] = useState<number>(3);

  // Progress update modal state
  const [editingTopic, setEditingTopic] = useState<TopicProgressItemDto | null>(
    null
  );
  const [editStatus, setEditStatus] = useState<TopicStatus>('InProgress');
  const [editConfidence, setEditConfidence] = useState<number>(3);
  const [editSummary, setEditSummary] = useState<string>('');

  const loadSubjects = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const query = examFilter === 'ALL' ? '' : `?examType=${examFilter}`;
      const data = await apiFetch<SubjectDto[]>(
        `/api/curriculum/subjects${query}`
      );
      setSubjects(data);
      setExpandedSubjectId((prev) =>
        prev && data.some((s) => s.id === prev) ? prev : data[0]?.id ?? null
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [examFilter]);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadSubjects();
    }
  }, [user?.role, loadSubjects]);

  const handleCreateSubject = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newSubName.trim()) {
      setError('Ders adı zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<SubjectDto>('/api/curriculum/subjects', {
        method: 'POST',
        body: JSON.stringify({
          examType: newSubExam,
          scoreBranch: newSubBranch,
          name: newSubName.trim(),
          colorHex: newSubColor,
        }),
      });
      setSubjects((prev) => [...prev, created]);
      setExpandedSubjectId(created.id);
      setShowNewSubject(false);
      setNewSubName('');
      setSuccess(`"${created.name}" özel dersi eklendi.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeleteSubject = async (subject: SubjectDto) => {
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(`/api/curriculum/subjects/${subject.id}`, {
        method: 'DELETE',
      });
      setSubjects((prev) => prev.filter((s) => s.id !== subject.id));
      setSuccess(`"${subject.name}" dersi silindi.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleCreateTopic = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!topicModalSubject || !newTopicName.trim()) {
      setError('Konu adı zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<TopicProgressItemDto>(
        '/api/curriculum/topics',
        {
          method: 'POST',
          body: JSON.stringify({
            subjectId: topicModalSubject.id,
            parentTopicId: null,
            name: newTopicName.trim(),
            estimatedMinutes: newTopicMinutes,
            difficultyLevel: newTopicDifficulty,
          }),
        }
      );
      setSubjects((prev) =>
        prev.map((s) =>
          s.id === topicModalSubject.id
            ? { ...s, topics: [...s.topics, created] }
            : s
        )
      );
      setTopicModalSubject(null);
      setNewTopicName('');
      setSuccess(`"${created.name}" konusu eklendi.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const openEditTopic = (topic: TopicProgressItemDto) => {
    setEditingTopic(topic);
    setEditStatus(topic.status);
    setEditConfidence(topic.confidenceScore);
    setEditSummary(topic.personalSummary ?? '');
  };

  const handleSaveProgress = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editingTopic) {
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const updated = await apiFetch<TopicProgressItemDto>(
        `/api/curriculum/topics/${editingTopic.id}/progress`,
        {
          method: 'PUT',
          body: JSON.stringify({
            status: editStatus,
            confidenceScore: editConfidence,
            personalSummary: editSummary.trim() ? editSummary.trim() : null,
          }),
        }
      );
      setSubjects((prev) =>
        prev.map((s) =>
          s.id === updated.subjectId
            ? {
                ...s,
                topics: s.topics.map((t) => (t.id === updated.id ? updated : t)),
              }
            : s
        )
      );
      setEditingTopic(null);
      setSuccess(`"${updated.name}" konu ilerlemesi güncellendi.`);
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
          <h1 className="h3 fw-bold mb-1">Müfredat & Konu Takibi</h1>
          <p className="text-secondary mb-0">
            Hazır YKS/KPSS konularındaki durumunu ve güven puanını güncelle veya
            özel ders ekle.
          </p>
        </div>
        <div className="d-flex flex-wrap gap-2">
          <div className="btn-group" role="group" aria-label="Sınav filtresi">
            {(['ALL', 'Yks', 'Kpss'] as const).map((filter) => (
              <button
                key={filter}
                type="button"
                className={`btn btn-sm ${
                  examFilter === filter ? 'btn-primary' : 'btn-outline-secondary'
                }`}
                onClick={() => setExamFilter(filter)}
              >
                {filter === 'ALL' ? 'Tümü' : EXAM_TYPE_LABELS[filter]}
              </button>
            ))}
          </div>
          <button
            type="button"
            className="btn btn-primary btn-sm fw-semibold"
            onClick={() => setShowNewSubject(true)}
          >
            <i className="bi bi-plus-lg me-1" aria-hidden="true" />
            Özel Ders Ekle
          </button>
        </div>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Müfredat dersleri yükleniyor..." />
      ) : subjects.length === 0 ? (
        <EmptyState
          icon="bi-journal-bookmark"
          title="Bu filtrede ders bulunamadı"
          description="Tüm sınav türlerini görüntüleyebilir veya yeni bir özel ders oluşturabilirsin."
          action={
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => setShowNewSubject(true)}
            >
              Özel Ders Ekle
            </button>
          }
        />
      ) : (
        <div className="d-flex flex-column gap-3">
          {subjects.map((subject) => {
            const totalTopics = subject.topics.length;
            const completedCount = subject.topics.filter(
              (t) => t.status === 'Completed'
            ).length;
            const percent =
              totalTopics > 0
                ? Math.round((completedCount / totalTopics) * 100)
                : 0;
            const isExpanded = expandedSubjectId === subject.id;

            return (
              <div key={subject.id} className="sp-card overflow-hidden">
                <div
                  className="p-3 p-md-4 d-flex flex-wrap align-items-center justify-content-between gap-3"
                  style={{ cursor: 'pointer' }}
                  onClick={() =>
                    setExpandedSubjectId(isExpanded ? null : subject.id)
                  }
                >
                  <div className="d-flex align-items-center gap-3">
                    <span
                      className="rounded-circle flex-shrink-0"
                      style={{
                        width: '14px',
                        height: '14px',
                        backgroundColor: subject.colorHex || '#4f46e5',
                      }}
                    />
                    <div>
                      <div className="d-flex flex-wrap align-items-center gap-2">
                        <h2 className="h6 fw-bold mb-0">{subject.name}</h2>
                        <span className="badge text-bg-light border text-secondary">
                          {EXAM_TYPE_LABELS[subject.examType]}
                        </span>
                        {subject.scoreBranch && (
                          <span className="badge text-bg-light border text-secondary">
                            {SCORE_BRANCH_LABELS[subject.scoreBranch]}
                          </span>
                        )}
                        {!subject.isSystemTemplate && (
                          <span className="badge text-bg-info">Özel Ders</span>
                        )}
                      </div>
                      <small className="text-secondary">
                        {completedCount} / {totalTopics} konu tamamlandı (%{percent})
                      </small>
                    </div>
                  </div>

                  <div
                    className="d-flex align-items-center gap-2"
                    onClick={(e) => e.stopPropagation()}
                  >
                    <div
                      className="progress d-none d-md-flex"
                      style={{ width: '120px', height: '8px' }}
                    >
                      <div
                        className="progress-bar"
                        style={{
                          width: `${percent}%`,
                          backgroundColor: subject.colorHex || '#4f46e5',
                        }}
                      />
                    </div>
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-primary"
                      onClick={() => setTopicModalSubject(subject)}
                    >
                      <i className="bi bi-plus-circle me-1" aria-hidden="true" />
                      Konu Ekle
                    </button>
                    {!subject.isSystemTemplate && (
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-danger"
                        disabled={isSaving}
                        onClick={() => void handleDeleteSubject(subject)}
                        title="Özel dersi sil"
                      >
                        <i className="bi bi-trash" aria-hidden="true" />
                      </button>
                    )}
                    <button
                      type="button"
                      className="btn btn-sm btn-light border"
                      onClick={() =>
                        setExpandedSubjectId(isExpanded ? null : subject.id)
                      }
                      aria-label="Konuları aç veya kapat"
                    >
                      <i
                        className={`bi ${
                          isExpanded ? 'bi-chevron-up' : 'bi-chevron-down'
                        }`}
                        aria-hidden="true"
                      />
                    </button>
                  </div>
                </div>

                {isExpanded && (
                  <div className="border-top bg-light bg-opacity-50 p-3 p-md-4">
                    {subject.topics.length === 0 ? (
                      <p className="text-secondary small mb-0">
                        Bu derse henüz konu eklenmemiş. Sağ üstten yeni konu
                        ekleyebilirsiniz.
                      </p>
                    ) : (
                      <div className="table-responsive">
                        <table className="table table-hover align-middle mb-0 bg-white rounded-3 overflow-hidden">
                          <thead className="table-light">
                            <tr>
                              <th>Konu</th>
                              <th>Durum</th>
                              <th>Güven</th>
                              <th>Tahmini / Zorluk</th>
                              <th>Son Çalışma</th>
                              <th className="text-end">İşlem</th>
                            </tr>
                          </thead>
                          <tbody>
                            {subject.topics.map((topic) => (
                              <tr key={topic.id}>
                                <td>
                                  <div className="fw-semibold small">{topic.name}</div>
                                  {topic.personalSummary && (
                                    <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                                      {topic.personalSummary}
                                    </div>
                                  )}
                                </td>
                                <td>
                                  <span
                                    className={`badge ${
                                      TOPIC_STATUS_BADGE[topic.status]
                                    }`}
                                  >
                                    {TOPIC_STATUS_LABELS[topic.status]}
                                  </span>
                                </td>
                                <td>
                                  <span className="text-warning fw-semibold small">
                                    {'★'.repeat(topic.confidenceScore)}
                                    {'☆'.repeat(Math.max(0, 5 - topic.confidenceScore))}
                                  </span>
                                </td>
                                <td className="small text-secondary">
                                  {topic.estimatedMinutes} dk • Zorluk {topic.difficultyLevel}/5
                                </td>
                                <td className="small text-secondary">
                                  {formatDateTimeTr(topic.lastStudiedAtUtc)}
                                </td>
                                <td className="text-end">
                                  <div className="d-inline-flex gap-1">
                                    {!hasActiveSession && (
                                      <button
                                        type="button"
                                        className="btn btn-sm btn-outline-success"
                                        disabled={timerBusy}
                                        title="Bu konuda Pomodoro başlat"
                                        onClick={() =>
                                          void startTimer({
                                            mode: 'Pomodoro',
                                            subjectId: subject.id,
                                            subjectName: subject.name,
                                            topicId: topic.id,
                                            topicName: topic.name,
                                            targetMinutes: 25,
                                            breakMinutes: 5,
                                          })
                                        }
                                      >
                                        <i className="bi bi-play-fill" aria-hidden="true" />
                                      </button>
                                    )}
                                    <button
                                      type="button"
                                      className="btn btn-sm btn-outline-primary"
                                      onClick={() => openEditTopic(topic)}
                                    >
                                      Güncelle
                                    </button>
                                  </div>
                                </td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                )}
              </div>
            );
          })}
        </div>
      )}

      {showNewSubject && (
        <div
          className="modal d-block bg-dark bg-opacity-50"
          tabIndex={-1}
          role="dialog"
          aria-modal="true"
        >
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleCreateSubject}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Yeni Özel Ders Oluştur</h5>
                  <button
                    type="button"
                    className="btn-close"
                    aria-label="Kapat"
                    onClick={() => setShowNewSubject(false)}
                  />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="subName" className="form-label fw-medium">
                      Ders Adı
                    </label>
                    <input
                      id="subName"
                      type="text"
                      required
                      className="form-control"
                      placeholder="Örn: AYT Geometri Tekrar"
                      value={newSubName}
                      onChange={(e) => setNewSubName(e.target.value)}
                    />
                  </div>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="subExam" className="form-label fw-medium">
                        Sınav Türü
                      </label>
                      <select
                        id="subExam"
                        className="form-select"
                        value={newSubExam}
                        onChange={(e) => {
                          const ex = e.target.value as ExamType;
                          setNewSubExam(ex);
                          setNewSubBranch(BRANCHES_BY_EXAM[ex][0]);
                        }}
                      >
                        <option value="Yks">YKS</option>
                        <option value="Kpss">KPSS</option>
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="subBranch" className="form-label fw-medium">
                        Branş
                      </label>
                      <select
                        id="subBranch"
                        className="form-select"
                        value={newSubBranch}
                        onChange={(e) =>
                          setNewSubBranch(e.target.value as ScoreBranch)
                        }
                      >
                        {BRANCHES_BY_EXAM[newSubExam].map((br) => (
                          <option key={br} value={br}>
                            {SCORE_BRANCH_LABELS[br]}
                          </option>
                        ))}
                      </select>
                    </div>
                  </div>
                  <div>
                    <label htmlFor="subColor" className="form-label fw-medium">
                      Renk Etiketi
                    </label>
                    <input
                      id="subColor"
                      type="color"
                      className="form-control form-control-color"
                      value={newSubColor}
                      onChange={(e) => setNewSubColor(e.target.value)}
                    />
                  </div>
                </div>
                <div className="modal-footer">
                  <button
                    type="button"
                    className="btn btn-light"
                    onClick={() => setShowNewSubject(false)}
                  >
                    Vazgeç
                  </button>
                  <button
                    type="submit"
                    className="btn btn-primary"
                    disabled={isSaving}
                  >
                    {isSaving ? 'Ekleniyor...' : 'Dersi Oluştur'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {topicModalSubject && (
        <div
          className="modal d-block bg-dark bg-opacity-50"
          tabIndex={-1}
          role="dialog"
          aria-modal="true"
        >
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleCreateTopic}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">
                    Konu Ekle — {topicModalSubject.name}
                  </h5>
                  <button
                    type="button"
                    className="btn-close"
                    aria-label="Kapat"
                    onClick={() => setTopicModalSubject(null)}
                  />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="topName" className="form-label fw-medium">
                      Konu Adı
                    </label>
                    <input
                      id="topName"
                      type="text"
                      required
                      className="form-control"
                      placeholder="Örn: Analitik Geometri"
                      value={newTopicName}
                      onChange={(e) => setNewTopicName(e.target.value)}
                    />
                  </div>
                  <div className="row g-3">
                    <div className="col-sm-6">
                      <label htmlFor="topMin" className="form-label fw-medium">
                        Tahmini Süre (dk)
                      </label>
                      <input
                        id="topMin"
                        type="number"
                        min={15}
                        max={600}
                        className="form-control"
                        value={newTopicMinutes}
                        onChange={(e) =>
                          setNewTopicMinutes(Number(e.target.value) || 60)
                        }
                      />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="topDiff" className="form-label fw-medium">
                        Zorluk (1–5)
                      </label>
                      <input
                        id="topDiff"
                        type="number"
                        min={1}
                        max={5}
                        className="form-control"
                        value={newTopicDifficulty}
                        onChange={(e) =>
                          setNewTopicDifficulty(Number(e.target.value) || 3)
                        }
                      />
                    </div>
                  </div>
                </div>
                <div className="modal-footer">
                  <button
                    type="button"
                    className="btn btn-light"
                    onClick={() => setTopicModalSubject(null)}
                  >
                    Vazgeç
                  </button>
                  <button
                    type="submit"
                    className="btn btn-primary"
                    disabled={isSaving}
                  >
                    {isSaving ? 'Kaydediliyor...' : 'Konu Ekle'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {editingTopic && (
        <div
          className="modal d-block bg-dark bg-opacity-50"
          tabIndex={-1}
          role="dialog"
          aria-modal="true"
        >
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleSaveProgress}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">
                    İlerleme Güncelle — {editingTopic.name}
                  </h5>
                  <button
                    type="button"
                    className="btn-close"
                    aria-label="Kapat"
                    onClick={() => setEditingTopic(null)}
                  />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="editTopicStatus" className="form-label fw-medium">
                      Çalışma Durumu
                    </label>
                    <select
                      id="editTopicStatus"
                      className="form-select"
                      value={editStatus}
                      onChange={(e) => setEditStatus(e.target.value as TopicStatus)}
                    >
                      {(
                        [
                          'NotStarted',
                          'InProgress',
                          'NeedsReview',
                          'Completed',
                        ] as TopicStatus[]
                      ).map((st) => (
                        <option key={st} value={st}>
                          {TOPIC_STATUS_LABELS[st]}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="mb-3">
                    <label className="form-label fw-medium d-block">
                      Konu Hakimiyet / Güven Puanı
                    </label>
                    <div className="btn-group w-100" role="group">
                      {[1, 2, 3, 4, 5].map((score) => (
                        <button
                          key={score}
                          type="button"
                          className={`btn ${
                            editConfidence === score
                              ? 'btn-warning'
                              : 'btn-outline-secondary'
                          }`}
                          onClick={() => setEditConfidence(score)}
                        >
                          {score} ★
                        </button>
                      ))}
                    </div>
                  </div>
                  <div>
                    <label htmlFor="editTopicNote" className="form-label fw-medium">
                      Kişisel Özet Notu
                    </label>
                    <textarea
                      id="editTopicNote"
                      rows={3}
                      className="form-control"
                      placeholder="Tekrar edilmesi gereken formüller veya püf noktalar..."
                      value={editSummary}
                      onChange={(e) => setEditSummary(e.target.value)}
                    />
                  </div>
                </div>
                <div className="modal-footer">
                  <button
                    type="button"
                    className="btn btn-light"
                    onClick={() => setEditingTopic(null)}
                  >
                    Vazgeç
                  </button>
                  <button
                    type="submit"
                    className="btn btn-primary"
                    disabled={isSaving}
                  >
                    {isSaving ? 'Kaydediliyor...' : 'Kaydet'}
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
