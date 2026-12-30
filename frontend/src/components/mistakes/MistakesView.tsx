'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import { extractErrorMessage, formatDateTr } from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import { MistakeImagePreview } from '@/components/mistakes/MistakeImagePreview';
import type { MistakeEntryDto, MockExamDto, SubjectDto } from '@/types/api';

const MAX_UPLOAD_BYTES = 5 * 1024 * 1024;

export function MistakesView() {
  const { user } = useAuth();

  const [mistakes, setMistakes] = useState<MistakeEntryDto[]>([]);
  const [subjects, setSubjects] = useState<SubjectDto[]>([]);
  const [mocks, setMocks] = useState<MockExamDto[]>([]);
  const [filterSubjectId, setFilterSubjectId] = useState<string>('');
  const [unresolvedOnly, setUnresolvedOnly] = useState<boolean>(false);

  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isSaving, setIsSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Create form state
  const [subjectId, setSubjectId] = useState<string>('');
  const [topicId, setTopicId] = useState<string>('');
  const [mockExamId, setMockExamId] = useState<string>('');
  const [title, setTitle] = useState<string>('');
  const [analysisNote, setAnalysisNote] = useState<string>('');
  const [sourceName, setSourceName] = useState<string>('');
  const [selectedFile, setSelectedFile] = useState<File | null>(null);

  const loadReferenceData = useCallback(async () => {
    try {
      const [subList, mockList] = await Promise.all([
        apiFetch<SubjectDto[]>('/api/curriculum/subjects'),
        apiFetch<MockExamDto[]>('/api/practice/mocks'),
      ]);
      setSubjects(subList);
      setMocks(mockList);
      if (subList.length > 0) {
        setSubjectId((prev) => prev || subList[0].id);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  }, []);

  const loadMistakes = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    const params = new URLSearchParams();
    if (filterSubjectId) {
      params.set('subjectId', filterSubjectId);
    }
    if (unresolvedOnly) {
      params.set('unresolvedOnly', 'true');
    }
    const qs = params.toString() ? `?${params.toString()}` : '';
    try {
      const data = await apiFetch<MistakeEntryDto[]>(`/api/mistakes${qs}`);
      setMistakes(data);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [filterSubjectId, unresolvedOnly]);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadReferenceData();
    }
  }, [user?.role, loadReferenceData]);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadMistakes();
    }
  }, [user?.role, loadMistakes]);

  const selectedSubject = subjects.find((s) => s.id === subjectId);

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0] ?? null;
    if (!file) {
      setSelectedFile(null);
      return;
    }
    if (file.size > MAX_UPLOAD_BYTES) {
      setError('Dosya boyutu en fazla 5 MB olabilir.');
      e.target.value = '';
      setSelectedFile(null);
      return;
    }
    setSelectedFile(file);
  };

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!subjectId || !title.trim()) {
      setError('Ders ve hata başlığı zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);

    const formData = new FormData();
    formData.append('SubjectId', subjectId);
    if (topicId) {
      formData.append('TopicId', topicId);
    }
    if (mockExamId) {
      formData.append('MockExamId', mockExamId);
    }
    formData.append('Title', title.trim());
    if (analysisNote.trim()) {
      formData.append('AnalysisNote', analysisNote.trim());
    }
    if (sourceName.trim()) {
      formData.append('SourceName', sourceName.trim());
    }
    if (selectedFile) {
      formData.append('Image', selectedFile);
    }

    try {
      const created = await apiFetch<MistakeEntryDto>('/api/mistakes', {
        method: 'POST',
        body: formData,
      });
      setMistakes((prev) => [created, ...prev]);
      setTitle('');
      setAnalysisNote('');
      setSourceName('');
      setSelectedFile(null);
      setSuccess('Hata defteri kaydı oluşturuldu.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleReview = async (mistakeId: string, resolved: boolean) => {
    setError(null);
    setSuccess(null);
    try {
      const updated = await apiFetch<MistakeEntryDto>(
        `/api/mistakes/${mistakeId}/review`,
        {
          method: 'POST',
          body: JSON.stringify({ resolved }),
        }
      );
      setMistakes((prev) =>
        prev.map((item) => (item.id === mistakeId ? updated : item))
      );
      setSuccess(
        resolved
          ? 'Hata çözüldü olarak işaretlendi.'
          : 'Tekrar kaydı işlendi ve sonraki tekrar tarihi planlandı.'
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleDelete = async (mistakeId: string) => {
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(`/api/mistakes/${mistakeId}`, { method: 'DELETE' });
      setMistakes((prev) => prev.filter((m) => m.id !== mistakeId));
      setSuccess('Hata kaydı silindi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Hata Defteri</h1>
          <p className="text-secondary mb-0">
            Yanlış veya boş bıraktığın soruları fotoğrafıyla kaydet, tekrar
            döngüleriyle kalıcı öğren.
          </p>
        </div>

        <div className="d-flex flex-wrap align-items-center gap-2">
          <select
            className="form-select form-select-sm"
            style={{ width: 'auto' }}
            aria-label="Derse göre filtrele"
            value={filterSubjectId}
            onChange={(e) => setFilterSubjectId(e.target.value)}
          >
            <option value="">Tüm Dersler</option>
            {subjects.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </select>
          <div className="form-check form-switch mb-0 ms-1">
            <input
              id="onlyUnresolved"
              type="checkbox"
              className="form-check-input"
              checked={unresolvedOnly}
              onChange={(e) => setUnresolvedOnly(e.target.checked)}
            />
            <label htmlFor="onlyUnresolved" className="form-check-label small">
              Sadece Çözülmemiş
            </label>
          </div>
        </div>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      <div className="row g-4">
        <div className="col-lg-4">
          <div className="sp-card p-4">
            <h2 className="h6 fw-bold mb-3">Yeni Hata Kaydı</h2>
            <form onSubmit={handleCreate}>
              <div className="mb-3">
                <label htmlFor="misTitle" className="form-label small fw-medium">
                  Soru / Hata Başlığı
                </label>
                <input
                  id="misTitle"
                  type="text"
                  required
                  className="form-control"
                  placeholder="Örn: Türev Ekstremum Nokta Sorusu"
                  value={title}
                  onChange={(e) => setTitle(e.target.value)}
                />
              </div>

              <div className="mb-3">
                <label htmlFor="misSub" className="form-label small fw-medium">
                  Ders
                </label>
                <select
                  id="misSub"
                  required
                  className="form-select"
                  value={subjectId}
                  onChange={(e) => {
                    setSubjectId(e.target.value);
                    setTopicId('');
                  }}
                >
                  {subjects.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="row g-2 mb-3">
                <div className="col-sm-6">
                  <label htmlFor="misTop" className="form-label small fw-medium">
                    Konu
                  </label>
                  <select
                    id="misTop"
                    className="form-select"
                    value={topicId}
                    onChange={(e) => setTopicId(e.target.value)}
                  >
                    <option value="">Genel</option>
                    {selectedSubject?.topics.map((t) => (
                      <option key={t.id} value={t.id}>
                        {t.name}
                      </option>
                    ))}
                  </select>
                </div>
                <div className="col-sm-6">
                  <label htmlFor="misMock" className="form-label small fw-medium">
                    Deneme (Opsiyonel)
                  </label>
                  <select
                    id="misMock"
                    className="form-select"
                    value={mockExamId}
                    onChange={(e) => setMockExamId(e.target.value)}
                  >
                    <option value="">Yok</option>
                    {mocks.map((m) => (
                      <option key={m.id} value={m.id}>
                        {m.title}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div className="mb-3">
                <label htmlFor="misNote" className="form-label small fw-medium">
                  Hata Analizi & Doğru Çözüm Notu
                </label>
                <textarea
                  id="misNote"
                  rows={3}
                  className="form-control"
                  placeholder="Neden yanlış yaptım? Püf nokta nedir?"
                  value={analysisNote}
                  onChange={(e) => setAnalysisNote(e.target.value)}
                />
              </div>

              <div className="mb-3">
                <label htmlFor="misSrc" className="form-label small fw-medium">
                  Kaynak / Test Adı
                </label>
                <input
                  id="misSrc"
                  type="text"
                  className="form-control"
                  placeholder="Örn: Orijinal AYT Test 4"
                  value={sourceName}
                  onChange={(e) => setSourceName(e.target.value)}
                />
              </div>

              <div className="mb-4">
                <label htmlFor="misFile" className="form-label small fw-medium">
                  Soru Görseli / PDF (Max 5 MB)
                </label>
                <input
                  id="misFile"
                  type="file"
                  accept=".jpg,.jpeg,.png,.webp,.pdf"
                  className="form-control"
                  onChange={handleFileChange}
                />
                {selectedFile && (
                  <div className="form-text text-primary">
                    Seçilen dosya: {selectedFile.name}
                  </div>
                )}
              </div>

              <button
                type="submit"
                className="btn btn-primary w-100 fw-semibold"
                disabled={isSaving}
              >
                {isSaving ? 'Yükleniyor...' : 'Hata Defterine Ekle'}
              </button>
            </form>
          </div>
        </div>

        <div className="col-lg-8">
          {isLoading ? (
            <LoadingState message="Hata defteri kayıtları yükleniyor..." />
          ) : mistakes.length === 0 ? (
            <EmptyState
              icon="bi-journal-check"
              title="Kriterlere uygun hata kaydı yok"
              description="Yeni yanlış soru ekleyebilir veya filtreleri temizleyebilirsin."
            />
          ) : (
            <div className="row g-3">
              {mistakes.map((item) => (
                <div key={item.id} className="col-md-6">
                  <div className="sp-card p-3 h-100 d-flex flex-column justify-content-between">
                    <div>
                      <div className="d-flex justify-content-between align-items-start gap-2 mb-2">
                        <span className="badge text-bg-light border text-secondary">
                          {item.subjectName}
                        </span>
                        <span
                          className={`badge ${
                            item.isResolved ? 'text-bg-success' : 'text-bg-warning'
                          }`}
                        >
                          {item.isResolved ? 'Çözüldü' : 'Tekrar Bekliyor'}
                        </span>
                      </div>

                      <h3 className="h6 fw-bold mb-1">{item.title}</h3>
                      {item.topicName && (
                        <div className="text-secondary small mb-2">
                          Konu: {item.topicName}
                        </div>
                      )}
                      {item.analysisNote && (
                        <p className="small text-dark bg-light p-2 rounded-3 mb-2">
                          {item.analysisNote}
                        </p>
                      )}

                      {item.imageFileId && (
                        <MistakeImagePreview
                          fileId={item.imageFileId}
                          altText={item.title}
                        />
                      )}
                    </div>

                    <div className="pt-3 mt-3 border-top">
                      <div className="d-flex justify-content-between small text-secondary mb-2">
                        <span>Tekrar: {item.reviewCount} kez</span>
                        <span>Sonraki: {formatDateTr(item.nextReviewAtUtc)}</span>
                      </div>
                      <div className="d-flex flex-wrap gap-1">
                        {!item.isResolved && (
                          <>
                            <button
                              type="button"
                              className="btn btn-sm btn-outline-primary flex-grow-1"
                              onClick={() => void handleReview(item.id, false)}
                            >
                              Tekrar Ettim
                            </button>
                            <button
                              type="button"
                              className="btn btn-sm btn-success flex-grow-1"
                              onClick={() => void handleReview(item.id, true)}
                            >
                              Çözüldü
                            </button>
                          </>
                        )}
                        <button
                          type="button"
                          className="btn btn-sm btn-outline-danger"
                          onClick={() => void handleDelete(item.id)}
                          title="Sil"
                        >
                          <i className="bi bi-trash" aria-hidden="true" />
                        </button>
                      </div>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </RoleGuard>
  );
}
