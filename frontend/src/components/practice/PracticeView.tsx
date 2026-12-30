'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  BRANCHES_BY_EXAM,
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  formatDateTr,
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
  DailyPracticeLogDto,
  ExamType,
  MockExamDto,
  MockExamSubjectInput,
  ScoreBranch,
  SubjectDto,
} from '@/types/api';

export function PracticeView() {
  const { user } = useAuth();
  const [activeTab, setActiveTab] = useState<'daily' | 'mocks'>('daily');

  const [subjects, setSubjects] = useState<SubjectDto[]>([]);
  const [dailyLogs, setDailyLogs] = useState<DailyPracticeLogDto[]>([]);
  const [mockExams, setMockExams] = useState<MockExamDto[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isSaving, setIsSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Daily form
  const [dailySubjectId, setDailySubjectId] = useState<string>('');
  const [dailyTopicId, setDailyTopicId] = useState<string>('');
  const [dailyDate, setDailyDate] = useState<string>(() =>
    toDateOnlyInput(new Date())
  );
  const [dailyCorrect, setDailyCorrect] = useState<number>(20);
  const [dailyWrong, setDailyWrong] = useState<number>(4);
  const [dailyBlank, setDailyBlank] = useState<number>(1);
  const [dailySource, setDailySource] = useState<string>('');

  // Mock Exam form
  const [mockExamType, setMockExamType] = useState<ExamType>('Yks');
  const [mockBranch, setMockBranch] = useState<ScoreBranch>('YksTyt');
  const [mockTitle, setMockTitle] = useState<string>('');
  const [mockPublisher, setMockPublisher] = useState<string>('');
  const [mockDate, setMockDate] = useState<string>(() =>
    toDateOnlyInput(new Date())
  );
  const [mockDuration, setMockDuration] = useState<number>(165);
  const [mockNotes, setMockNotes] = useState<string>('');
  const [mockRows, setMockRows] = useState<MockExamSubjectInput[]>([]);

  const loadData = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [subList, dailyList, mockList] = await Promise.all([
        apiFetch<SubjectDto[]>('/api/curriculum/subjects'),
        apiFetch<DailyPracticeLogDto[]>('/api/practice/daily?days=30'),
        apiFetch<MockExamDto[]>('/api/practice/mocks'),
      ]);
      setSubjects(subList);
      setDailyLogs(dailyList);
      setMockExams(mockList);
      if (subList.length > 0) {
        setDailySubjectId((prev) => prev || subList[0].id);
        setMockRows((prev) =>
          prev.length > 0
            ? prev
            : [
                {
                  subjectId: subList[0].id,
                  correctCount: 0,
                  wrongCount: 0,
                  blankCount: 0,
                },
              ]
        );
      }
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

  const selectedDailySubject = subjects.find((s) => s.id === dailySubjectId);

  const handleLogDaily = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!dailySubjectId) {
      setError('Lütfen bir ders seçin.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<DailyPracticeLogDto>('/api/practice/daily', {
        method: 'POST',
        body: JSON.stringify({
          subjectId: dailySubjectId,
          topicId: dailyTopicId || null,
          practiceDate: dailyDate,
          correctCount: dailyCorrect,
          wrongCount: dailyWrong,
          blankCount: dailyBlank,
          sourceName: dailySource.trim() ? dailySource.trim() : null,
        }),
      });
      setDailyLogs((prev) => [created, ...prev]);
      setDailySource('');
      setSuccess(
        `Soru kaydı eklendi (${created.subjectName} — ${created.netScore} net).`
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleAddMockRow = () => {
    if (subjects.length === 0) {
      return;
    }
    const unused = subjects.find(
      (s) => !mockRows.some((r) => r.subjectId === s.id)
    );
    setMockRows((prev) => [
      ...prev,
      {
        subjectId: (unused ?? subjects[0]).id,
        correctCount: 0,
        wrongCount: 0,
        blankCount: 0,
      },
    ]);
  };

  const handleUpdateMockRow = (
    index: number,
    patch: Partial<MockExamSubjectInput>
  ) => {
    setMockRows((prev) =>
      prev.map((row, idx) => (idx === index ? { ...row, ...patch } : row))
    );
  };

  const handleRemoveMockRow = (index: number) => {
    setMockRows((prev) => prev.filter((_, idx) => idx !== index));
  };

  const handleCreateMock = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!mockTitle.trim()) {
      setError('Deneme adı zorunludur.');
      return;
    }
    if (mockRows.length === 0) {
      setError('En az bir ders sonucu eklemelisiniz.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<MockExamDto>('/api/practice/mocks', {
        method: 'POST',
        body: JSON.stringify({
          examType: mockExamType,
          scoreBranch: mockBranch,
          title: mockTitle.trim(),
          publisherName: mockPublisher.trim() ? mockPublisher.trim() : null,
          examDate: mockDate,
          durationMinutes: mockDuration,
          notes: mockNotes.trim() ? mockNotes.trim() : null,
          subjectResults: mockRows,
        }),
      });
      setMockExams((prev) => [created, ...prev]);
      setMockTitle('');
      setMockPublisher('');
      setMockNotes('');
      setSuccess(
        `"${created.title}" denemesi kaydedildi (Toplam Net: ${created.totalNet}).`
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeleteMock = async (id: string) => {
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(`/api/practice/mocks/${id}`, { method: 'DELETE' });
      setMockExams((prev) => prev.filter((m) => m.id !== id));
      setSuccess('Deneme kaydı silindi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Soru & Deneme Takibi</h1>
          <p className="text-secondary mb-0">
            Günlük çözdüğün soruları ve deneme sınavı sonuçlarını kaydet; netlerin
            sunucuda otomatik hesaplansın.
          </p>
        </div>

        <ul className="nav nav-pills bg-white p-1 rounded-3 border">
          <li className="nav-item">
            <button
              type="button"
              className={`nav-link ${activeTab === 'daily' ? 'active' : ''}`}
              onClick={() => setActiveTab('daily')}
            >
              Günlük Soru Çözümü
            </button>
          </li>
          <li className="nav-item">
            <button
              type="button"
              className={`nav-link ${activeTab === 'mocks' ? 'active' : ''}`}
              onClick={() => setActiveTab('mocks')}
            >
              Deneme Sınavları ({mockExams.length})
            </button>
          </li>
        </ul>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Soru ve deneme kayıtları yükleniyor..." />
      ) : activeTab === 'daily' ? (
        <div className="row g-4">
          <div className="col-lg-4">
            <div className="sp-card p-4">
              <h2 className="h6 fw-bold mb-3">Günlük Soru Ekle</h2>
              <form onSubmit={handleLogDaily}>
                <div className="mb-3">
                  <label htmlFor="dpSub" className="form-label small fw-medium">
                    Ders
                  </label>
                  <select
                    id="dpSub"
                    required
                    className="form-select"
                    value={dailySubjectId}
                    onChange={(e) => {
                      setDailySubjectId(e.target.value);
                      setDailyTopicId('');
                    }}
                  >
                    {subjects.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="mb-3">
                  <label htmlFor="dpTop" className="form-label small fw-medium">
                    Konu (Opsiyonel)
                  </label>
                  <select
                    id="dpTop"
                    className="form-select"
                    value={dailyTopicId}
                    onChange={(e) => setDailyTopicId(e.target.value)}
                  >
                    <option value="">Genel</option>
                    {selectedDailySubject?.topics.map((t) => (
                      <option key={t.id} value={t.id}>
                        {t.name}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="mb-3">
                  <label htmlFor="dpDate" className="form-label small fw-medium">
                    Tarih
                  </label>
                  <input
                    id="dpDate"
                    type="date"
                    required
                    className="form-control"
                    value={dailyDate}
                    onChange={(e) => setDailyDate(e.target.value)}
                  />
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-4">
                    <label htmlFor="dpCor" className="form-label small fw-medium">
                      Doğru
                    </label>
                    <input
                      id="dpCor"
                      type="number"
                      min={0}
                      required
                      className="form-control"
                      value={dailyCorrect}
                      onChange={(e) =>
                        setDailyCorrect(Math.max(0, Number(e.target.value) || 0))
                      }
                    />
                  </div>
                  <div className="col-4">
                    <label htmlFor="dpWrg" className="form-label small fw-medium">
                      Yanlış
                    </label>
                    <input
                      id="dpWrg"
                      type="number"
                      min={0}
                      required
                      className="form-control"
                      value={dailyWrong}
                      onChange={(e) =>
                        setDailyWrong(Math.max(0, Number(e.target.value) || 0))
                      }
                    />
                  </div>
                  <div className="col-4">
                    <label htmlFor="dpBlk" className="form-label small fw-medium">
                      Boş
                    </label>
                    <input
                      id="dpBlk"
                      type="number"
                      min={0}
                      required
                      className="form-control"
                      value={dailyBlank}
                      onChange={(e) =>
                        setDailyBlank(Math.max(0, Number(e.target.value) || 0))
                      }
                    />
                  </div>
                </div>

                <div className="mb-3">
                  <label htmlFor="dpSrc" className="form-label small fw-medium">
                    Kaynak Adı (Opsiyonel)
                  </label>
                  <input
                    id="dpSrc"
                    type="text"
                    className="form-control"
                    placeholder="Örn: 3D TYT Soru Bankası"
                    value={dailySource}
                    onChange={(e) => setDailySource(e.target.value)}
                  />
                </div>

                <button
                  type="submit"
                  className="btn btn-primary w-100 fw-semibold"
                  disabled={isSaving}
                >
                  {isSaving ? 'Kaydediliyor...' : 'Soru Kaydını Ekle'}
                </button>
              </form>
            </div>
          </div>

          <div className="col-lg-8">
            <div className="sp-card p-4">
              <h2 className="h6 fw-bold mb-3">Son 30 Gün Soru Kayıtları</h2>
              {dailyLogs.length === 0 ? (
                <EmptyState
                  icon="bi-pencil-square"
                  title="Henüz günlük soru kaydı yok"
                  description="Soldaki formdan ilk çözülen testini ekleyerek günlük hedeflerini takip edebilirsin."
                />
              ) : (
                <div className="table-responsive">
                  <table className="table table-hover align-middle mb-0">
                    <thead className="table-light">
                      <tr>
                        <th>Tarih</th>
                        <th>Ders / Konu</th>
                        <th>D / Y / B</th>
                        <th>Net</th>
                        <th>Kaynak</th>
                      </tr>
                    </thead>
                    <tbody>
                      {dailyLogs.map((log) => (
                        <tr key={log.id}>
                          <td className="small">{formatDateTr(log.practiceDate)}</td>
                          <td>
                            <div className="fw-semibold small">{log.subjectName}</div>
                            {log.topicName && (
                              <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                                {log.topicName}
                              </div>
                            )}
                          </td>
                          <td className="small">
                            <span className="text-success fw-semibold">{log.correctCount}D</span>{' '}
                            /{' '}
                            <span className="text-danger fw-semibold">{log.wrongCount}Y</span>{' '}
                            / {log.blankCount}B
                          </td>
                          <td>
                            <span className="badge text-bg-primary">
                              {log.netScore} net
                            </span>
                          </td>
                          <td className="small text-secondary">
                            {log.sourceName ?? '-'}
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
      ) : (
        <div className="row g-4">
          <div className="col-lg-5">
            <div className="sp-card p-4">
              <h2 className="h6 fw-bold mb-3">Yeni Deneme Sınavı Kaydet</h2>
              <form onSubmit={handleCreateMock}>
                <div className="mb-3">
                  <label htmlFor="mkTitle" className="form-label small fw-medium">
                    Deneme Başlığı
                  </label>
                  <input
                    id="mkTitle"
                    type="text"
                    required
                    className="form-control"
                    placeholder="Örn: Türkiye Geneli TYT - 4"
                    value={mockTitle}
                    onChange={(e) => setMockTitle(e.target.value)}
                  />
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-sm-5">
                    <label htmlFor="mkExam" className="form-label small fw-medium">
                      Sınav
                    </label>
                    <select
                      id="mkExam"
                      className="form-select"
                      value={mockExamType}
                      onChange={(e) => {
                        const ex = e.target.value as ExamType;
                        setMockExamType(ex);
                        setMockBranch(BRANCHES_BY_EXAM[ex][0]);
                      }}
                    >
                      <option value="Yks">YKS</option>
                      <option value="Kpss">KPSS</option>
                    </select>
                  </div>
                  <div className="col-sm-7">
                    <label htmlFor="mkBranch" className="form-label small fw-medium">
                      Branş
                    </label>
                    <select
                      id="mkBranch"
                      className="form-select"
                      value={mockBranch}
                      onChange={(e) =>
                        setMockBranch(e.target.value as ScoreBranch)
                      }
                    >
                      {BRANCHES_BY_EXAM[mockExamType].map((br) => (
                        <option key={br} value={br}>
                          {SCORE_BRANCH_LABELS[br]}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>

                <div className="row g-2 mb-3">
                  <div className="col-sm-4">
                    <label htmlFor="mkDate" className="form-label small fw-medium">
                      Tarih
                    </label>
                    <input
                      id="mkDate"
                      type="date"
                      required
                      className="form-control"
                      value={mockDate}
                      onChange={(e) => setMockDate(e.target.value)}
                    />
                  </div>
                  <div className="col-sm-3">
                    <label htmlFor="mkDur" className="form-label small fw-medium">
                      Süre (dk)
                    </label>
                    <input
                      id="mkDur"
                      type="number"
                      min={1}
                      required
                      className="form-control"
                      value={mockDuration}
                      onChange={(e) =>
                        setMockDuration(Math.max(1, Number(e.target.value) || 60))
                      }
                    />
                  </div>
                  <div className="col-sm-5">
                    <label htmlFor="mkPub" className="form-label small fw-medium">
                      Yayınevi
                    </label>
                    <input
                      id="mkPub"
                      type="text"
                      className="form-control"
                      placeholder="Örn: Özdebir"
                      value={mockPublisher}
                      onChange={(e) => setMockPublisher(e.target.value)}
                    />
                  </div>
                </div>

                <div className="mb-3">
                  <div className="d-flex justify-content-between align-items-center mb-2">
                    <span className="small fw-semibold">Ders Sonuçları</span>
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-primary"
                      onClick={handleAddMockRow}
                    >
                      + Ders Satırı Ekle
                    </button>
                  </div>

                  <div className="d-flex flex-column gap-2">
                    {mockRows.map((row, idx) => (
                      <div key={idx} className="p-2 rounded-3 bg-light border">
                        <div className="d-flex gap-2 mb-2">
                          <select
                            className="form-select form-select-sm"
                            value={row.subjectId}
                            onChange={(e) =>
                              handleUpdateMockRow(idx, {
                                subjectId: e.target.value,
                              })
                            }
                          >
                            {subjects.map((s) => (
                              <option key={s.id} value={s.id}>
                                {s.name}
                              </option>
                            ))}
                          </select>
                          {mockRows.length > 1 && (
                            <button
                              type="button"
                              className="btn btn-sm btn-outline-danger"
                              onClick={() => handleRemoveMockRow(idx)}
                            >
                              <i className="bi bi-x" aria-hidden="true" />
                            </button>
                          )}
                        </div>
                        <div className="row g-2">
                          <div className="col-4">
                            <input
                              type="number"
                              min={0}
                              className="form-control form-control-sm"
                              placeholder="Doğru"
                              aria-label="Doğru"
                              value={row.correctCount}
                              onChange={(e) =>
                                handleUpdateMockRow(idx, {
                                  correctCount: Math.max(
                                    0,
                                    Number(e.target.value) || 0
                                  ),
                                })
                              }
                            />
                          </div>
                          <div className="col-4">
                            <input
                              type="number"
                              min={0}
                              className="form-control form-control-sm"
                              placeholder="Yanlış"
                              aria-label="Yanlış"
                              value={row.wrongCount}
                              onChange={(e) =>
                                handleUpdateMockRow(idx, {
                                  wrongCount: Math.max(
                                    0,
                                    Number(e.target.value) || 0
                                  ),
                                })
                              }
                            />
                          </div>
                          <div className="col-4">
                            <input
                              type="number"
                              min={0}
                              className="form-control form-control-sm"
                              placeholder="Boş"
                              aria-label="Boş"
                              value={row.blankCount}
                              onChange={(e) =>
                                handleUpdateMockRow(idx, {
                                  blankCount: Math.max(
                                    0,
                                    Number(e.target.value) || 0
                                  ),
                                })
                              }
                            />
                          </div>
                        </div>
                      </div>
                    ))}
                  </div>
                </div>

                <div className="mb-3">
                  <label htmlFor="mkNotes" className="form-label small fw-medium">
                    Değerlendirme Notu
                  </label>
                  <textarea
                    id="mkNotes"
                    rows={2}
                    className="form-control"
                    placeholder="Süre yönetimi, dikkat hataları..."
                    value={mockNotes}
                    onChange={(e) => setMockNotes(e.target.value)}
                  />
                </div>

                <button
                  type="submit"
                  className="btn btn-primary w-100 fw-semibold"
                  disabled={isSaving}
                >
                  {isSaving ? 'Kaydediliyor...' : 'Denemeyi Kaydet'}
                </button>
              </form>
            </div>
          </div>

          <div className="col-lg-7">
            {mockExams.length === 0 ? (
              <EmptyState
                icon="bi-award"
                title="Henüz deneme sınavı kaydınız yok"
                description="Soldaki formdan deneme sınavı sonuçlarınızı girerek toplam net trendinizi takip edin."
              />
            ) : (
              <div className="d-flex flex-column gap-3">
                {mockExams.map((mock) => (
                  <div key={mock.id} className="sp-card p-4">
                    <div className="d-flex flex-wrap justify-content-between align-items-start gap-2 mb-3">
                      <div>
                        <div className="d-flex flex-wrap align-items-center gap-2">
                          <h3 className="h6 fw-bold mb-0">{mock.title}</h3>
                          <span className="badge text-bg-light border text-secondary">
                            {EXAM_TYPE_LABELS[mock.examType]}
                          </span>
                          <span className="badge text-bg-primary">
                            Toplam {mock.totalNet} Net
                          </span>
                        </div>
                        <small className="text-secondary">
                          {formatDateTr(mock.examDate)} • {mock.durationMinutes} dk
                          {mock.publisherName ? ` • ${mock.publisherName}` : ''}
                        </small>
                      </div>
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-danger"
                        onClick={() => void handleDeleteMock(mock.id)}
                      >
                        <i className="bi bi-trash" aria-hidden="true" />
                      </button>
                    </div>

                    <div className="table-responsive">
                      <table className="table table-sm align-middle mb-2">
                        <thead className="table-light">
                          <tr>
                            <th>Ders</th>
                            <th>Doğru</th>
                            <th>Yanlış</th>
                            <th>Boş</th>
                            <th>Net</th>
                          </tr>
                        </thead>
                        <tbody>
                          {mock.subjectResults.map((res) => (
                            <tr key={res.subjectId}>
                              <td className="small fw-medium">{res.subjectName}</td>
                              <td className="small text-success">{res.correctCount}</td>
                              <td className="small text-danger">{res.wrongCount}</td>
                              <td className="small text-secondary">{res.blankCount}</td>
                              <td className="small fw-bold">{res.netScore}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>

                    {mock.notes && (
                      <div className="small text-secondary bg-light p-2 rounded-3">
                        {mock.notes}
                      </div>
                    )}
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      )}
    </RoleGuard>
  );
}
