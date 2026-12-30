'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  extractErrorMessage,
  formatDateTimeTr,
  isSafeHttpUrl,
  RESOURCE_TYPE_LABELS,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SafeMarkdown,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  ResourceType,
  StudyNoteDto,
  StudyResourceDto,
  SubjectDto,
} from '@/types/api';

export function NotesView() {
  const { user } = useAuth();
  const [activeTab, setActiveTab] = useState<'notes' | 'resources'>('notes');

  const [subjects, setSubjects] = useState<SubjectDto[]>([]);
  const [notes, setNotes] = useState<StudyNoteDto[]>([]);
  const [resources, setResources] = useState<StudyResourceDto[]>([]);
  const [filterSubjectId, setFilterSubjectId] = useState<string>('');
  const [searchQuery, setSearchQuery] = useState<string>('');

  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isSaving, setIsSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Note modal state
  const [showNoteModal, setShowNoteModal] = useState<boolean>(false);
  const [editingNoteId, setEditingNoteId] = useState<string | null>(null);
  const [noteTitle, setNoteTitle] = useState<string>('');
  const [noteSubjectId, setNoteSubjectId] = useState<string>('');
  const [noteTopicId, setNoteTopicId] = useState<string>('');
  const [noteContent, setNoteContent] = useState<string>('');
  const [noteTags, setNoteTags] = useState<string>('');
  const [notePinned, setNotePinned] = useState<boolean>(false);

  // Resource modal state
  const [showResModal, setShowResModal] = useState<boolean>(false);
  const [resTitle, setResTitle] = useState<string>('');
  const [resSubjectId, setResSubjectId] = useState<string>('');
  const [resType, setResType] = useState<ResourceType>('QuestionBank');
  const [resUrl, setResUrl] = useState<string>('');
  const [resTotal, setResTotal] = useState<number>(200);
  const [resCompleted, setResCompleted] = useState<number>(0);

  const loadSubjects = useCallback(async () => {
    try {
      const list = await apiFetch<SubjectDto[]>('/api/curriculum/subjects');
      setSubjects(list);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  }, []);

  const loadContent = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    const noteParams = new URLSearchParams();
    if (filterSubjectId) {
      noteParams.set('subjectId', filterSubjectId);
    }
    if (searchQuery.trim()) {
      noteParams.set('search', searchQuery.trim());
    }
    const resParams = new URLSearchParams();
    if (filterSubjectId) {
      resParams.set('subjectId', filterSubjectId);
    }
    try {
      const [noteRows, resRows] = await Promise.all([
        apiFetch<StudyNoteDto[]>(
          `/api/notes${noteParams.toString() ? `?${noteParams.toString()}` : ''}`
        ),
        apiFetch<StudyResourceDto[]>(
          `/api/resources${resParams.toString() ? `?${resParams.toString()}` : ''}`
        ),
      ]);
      setNotes(noteRows);
      setResources(resRows);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [filterSubjectId, searchQuery]);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadSubjects();
    }
  }, [user?.role, loadSubjects]);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadContent();
    }
  }, [user?.role, loadContent]);

  const selectedNoteSubject = subjects.find((s) => s.id === noteSubjectId);

  const openCreateNote = () => {
    setEditingNoteId(null);
    setNoteTitle('');
    setNoteSubjectId('');
    setNoteTopicId('');
    setNoteContent('');
    setNoteTags('');
    setNotePinned(false);
    setShowNoteModal(true);
  };

  const openEditNote = (note: StudyNoteDto) => {
    setEditingNoteId(note.id);
    setNoteTitle(note.title);
    setNoteSubjectId(note.subjectId ?? '');
    setNoteTopicId(note.topicId ?? '');
    setNoteContent(note.markdownContent);
    setNoteTags(note.tags.join(', '));
    setNotePinned(note.isPinned);
    setShowNoteModal(true);
  };

  const handleSaveNote = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!noteTitle.trim()) {
      setError('Not başlığı zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);

    const parsedTags = noteTags
      .split(',')
      .map((t) => t.trim())
      .filter(Boolean);

    const payload = {
      subjectId: noteSubjectId || null,
      topicId: noteTopicId || null,
      title: noteTitle.trim(),
      markdownContent: noteContent,
      tags: parsedTags.length > 0 ? parsedTags : null,
      isPinned: notePinned,
    };

    try {
      if (editingNoteId) {
        await apiFetch<StudyNoteDto>(`/api/notes/${editingNoteId}`, {
          method: 'PUT',
          body: JSON.stringify(payload),
        });
        setSuccess('Ders notu güncellendi.');
      } else {
        await apiFetch<StudyNoteDto>('/api/notes', {
          method: 'POST',
          body: JSON.stringify(payload),
        });
        setSuccess('Yeni ders notu eklendi.');
      }
      setShowNoteModal(false);
      await loadContent();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeleteNote = async (id: string) => {
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(`/api/notes/${id}`, { method: 'DELETE' });
      setNotes((prev) => prev.filter((n) => n.id !== id));
      setSuccess('Not silindi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleCreateResource = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!resTitle.trim()) {
      setError('Kaynak adı zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<StudyResourceDto>('/api/resources', {
        method: 'POST',
        body: JSON.stringify({
          subjectId: resSubjectId || null,
          title: resTitle.trim(),
          type: resType,
          urlOrLocation: resUrl.trim() ? resUrl.trim() : null,
          totalUnits: resTotal,
          completedUnits: resCompleted,
        }),
      });
      setResources((prev) => [created, ...prev]);
      setShowResModal(false);
      setResTitle('');
      setResUrl('');
      setSuccess(`"${created.title}" kaynağı eklendi.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleUpdateResourceProgress = async (
    resourceId: string,
    completedUnits: number
  ) => {
    setError(null);
    try {
      const updated = await apiFetch<StudyResourceDto>(
        `/api/resources/${resourceId}/progress`,
        {
          method: 'PATCH',
          body: JSON.stringify({ completedUnits }),
        }
      );
      setResources((prev) =>
        prev.map((r) => (r.id === resourceId ? updated : r))
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleDeleteResource = async (resourceId: string) => {
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(`/api/resources/${resourceId}`, {
        method: 'DELETE',
      });
      setResources((prev) => prev.filter((r) => r.id !== resourceId));
      setSuccess('Kaynak silindi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Notlar & Kaynak Takibi</h1>
          <p className="text-secondary mb-0">
            Markdown destekli ders notlarını düzenle ve soru bankası / video
            kaynak ilerlemeni takip et.
          </p>
        </div>

        <div className="d-flex flex-wrap gap-2">
          <ul className="nav nav-pills bg-white p-1 rounded-3 border">
            <li className="nav-item">
              <button
                type="button"
                className={`nav-link py-1 ${activeTab === 'notes' ? 'active' : ''}`}
                onClick={() => setActiveTab('notes')}
              >
                Ders Notları ({notes.length})
              </button>
            </li>
            <li className="nav-item">
              <button
                type="button"
                className={`nav-link py-1 ${
                  activeTab === 'resources' ? 'active' : ''
                }`}
                onClick={() => setActiveTab('resources')}
              >
                Kaynaklar ({resources.length})
              </button>
            </li>
          </ul>

          {activeTab === 'notes' ? (
            <button
              type="button"
              className="btn btn-primary btn-sm fw-semibold"
              onClick={openCreateNote}
            >
              <i className="bi bi-plus-lg me-1" aria-hidden="true" />
              Yeni Not
            </button>
          ) : (
            <button
              type="button"
              className="btn btn-primary btn-sm fw-semibold"
              onClick={() => setShowResModal(true)}
            >
              <i className="bi bi-plus-lg me-1" aria-hidden="true" />
              Kaynak Ekle
            </button>
          )}
        </div>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      <div className="sp-card p-3 mb-4">
        <div className="row g-2">
          <div className="col-md-5">
            <select
              className="form-select form-select-sm"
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
          </div>
          {activeTab === 'notes' && (
            <div className="col-md-7">
              <input
                type="search"
                className="form-control form-control-sm"
                placeholder="Not başlığı, içerik veya etiket ara..."
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
              />
            </div>
          )}
        </div>
      </div>

      {isLoading ? (
        <LoadingState message="Notlar ve kaynaklar yükleniyor..." />
      ) : activeTab === 'notes' ? (
        notes.length === 0 ? (
          <EmptyState
            icon="bi-file-earmark-text"
            title="Henüz ders notu bulunmuyor"
            description="Önemli özetleri, formülleri ve sözel bilgileri buraya kaydedebilirsin."
            action={
              <button
                type="button"
                className="btn btn-primary"
                onClick={openCreateNote}
              >
                İlk Notu Oluştur
              </button>
            }
          />
        ) : (
          <div className="row g-3">
            {notes.map((note) => (
              <div key={note.id} className="col-md-6">
                <div className="sp-card p-4 h-100 d-flex flex-column justify-content-between">
                  <div>
                    <div className="d-flex justify-content-between align-items-start gap-2 mb-2">
                      <div className="d-flex flex-wrap gap-1">
                        {note.isPinned && (
                          <span className="badge text-bg-warning">
                            <i className="bi bi-pin-angle-fill me-1" aria-hidden="true" />
                            Sabitli
                          </span>
                        )}
                        {note.subjectName && (
                          <span className="badge text-bg-light border text-secondary">
                            {note.subjectName}
                          </span>
                        )}
                      </div>
                      <small className="text-secondary">
                        {formatDateTimeTr(note.updatedAtUtc)}
                      </small>
                    </div>

                    <h2 className="h6 fw-bold mb-2">{note.title}</h2>
                    <div className="small text-dark bg-light p-3 rounded-3 mb-2">
                      <SafeMarkdown content={note.markdownContent || '*İçerik boş*'} />
                    </div>

                    {note.tags.length > 0 && (
                      <div className="d-flex flex-wrap gap-1 mt-2">
                        {note.tags.map((tag) => (
                          <span
                            key={tag}
                            className="badge rounded-pill text-bg-primary bg-opacity-10 text-primary"
                          >
                            #{tag}
                          </span>
                        ))}
                      </div>
                    )}
                  </div>

                  <div className="d-flex justify-content-end gap-2 pt-3 mt-3 border-top">
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-primary"
                      onClick={() => openEditNote(note)}
                    >
                      Düzenle
                    </button>
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-danger"
                      onClick={() => void handleDeleteNote(note.id)}
                    >
                      Sil
                    </button>
                  </div>
                </div>
              </div>
            ))}
          </div>
        )
      ) : resources.length === 0 ? (
        <EmptyState
          icon="bi-book"
          title="Henüz kaynak eklenmedi"
          description="Çözdüğün soru bankalarını veya izlediğin video serilerini ekleyip ilerleme yüzdesini takip edebilirsin."
          action={
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => setShowResModal(true)}
            >
              Kaynak Ekle
            </button>
          }
        />
      ) : (
        <div className="row g-3">
          {resources.map((res) => (
            <div key={res.id} className="col-md-6">
              <div className="sp-card p-4 h-100 d-flex flex-column justify-content-between">
                <div>
                  <div className="d-flex justify-content-between align-items-start gap-2 mb-2">
                    <span className="badge text-bg-light border text-secondary">
                      {RESOURCE_TYPE_LABELS[res.type]}
                    </span>
                    {res.subjectName && (
                      <span className="badge text-bg-primary bg-opacity-10 text-primary">
                        {res.subjectName}
                      </span>
                    )}
                  </div>
                  <h2 className="h6 fw-bold mb-1">{res.title}</h2>
                  {res.urlOrLocation && (
                    <div className="small text-secondary mb-2">
                      {isSafeHttpUrl(res.urlOrLocation) ? (
                        <a
                          href={res.urlOrLocation}
                          target="_blank"
                          rel="noopener noreferrer"
                        >
                          Kaynağa Git <i className="bi bi-box-arrow-up-right" aria-hidden="true" />
                        </a>
                      ) : (
                        <span>Konum: {res.urlOrLocation}</span>
                      )}
                    </div>
                  )}

                  <div className="d-flex justify-content-between small fw-medium mt-3 mb-1">
                    <span>
                      {res.completedUnits} / {res.totalUnits} birim
                    </span>
                    <span className="text-primary">%{res.completionPercent}</span>
                  </div>
                  <div className="progress mb-3" style={{ height: '8px' }}>
                    <div
                      className="progress-bar bg-success"
                      style={{ width: `${Math.min(100, res.completionPercent)}%` }}
                    />
                  </div>
                </div>

                <div className="d-flex flex-wrap align-items-center justify-content-between gap-2 pt-2 border-top">
                  <div className="input-group input-group-sm" style={{ width: '190px' }}>
                    <button
                      type="button"
                      className="btn btn-outline-secondary"
                      disabled={res.completedUnits <= 0}
                      onClick={() =>
                        void handleUpdateResourceProgress(
                          res.id,
                          res.completedUnits - 1
                        )
                      }
                    >
                      -1
                    </button>
                    <input
                      type="number"
                      min={0}
                      max={res.totalUnits}
                      aria-label="Tamamlanan birim"
                      className="form-control text-center"
                      value={res.completedUnits}
                      onChange={(e) =>
                        void handleUpdateResourceProgress(
                          res.id,
                          Number(e.target.value) || 0
                        )
                      }
                    />
                    <button
                      type="button"
                      className="btn btn-outline-primary"
                      disabled={res.completedUnits >= res.totalUnits}
                      onClick={() =>
                        void handleUpdateResourceProgress(
                          res.id,
                          res.completedUnits + 1
                        )
                      }
                    >
                      +1
                    </button>
                  </div>

                  <button
                    type="button"
                    className="btn btn-sm btn-outline-danger"
                    onClick={() => void handleDeleteResource(res.id)}
                  >
                    <i className="bi bi-trash" aria-hidden="true" />
                  </button>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}

      {showNoteModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-lg modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleSaveNote}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">
                    {editingNoteId ? 'Ders Notunu Düzenle' : 'Yeni Ders Notu'}
                  </h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowNoteModal(false)} />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="ntTitle" className="form-label fw-medium">Başlık</label>
                    <input id="ntTitle" type="text" required className="form-control" value={noteTitle} onChange={(e) => setNoteTitle(e.target.value)} />
                  </div>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="ntSub" className="form-label fw-medium">Ders</label>
                      <select
                        id="ntSub"
                        className="form-select"
                        value={noteSubjectId}
                        onChange={(e) => {
                          setNoteSubjectId(e.target.value);
                          setNoteTopicId('');
                        }}
                      >
                        <option value="">Genel</option>
                        {subjects.map((s) => (
                          <option key={s.id} value={s.id}>{s.name}</option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="ntTop" className="form-label fw-medium">Konu</label>
                      <select
                        id="ntTop"
                        className="form-select"
                        disabled={!selectedNoteSubject}
                        value={noteTopicId}
                        onChange={(e) => setNoteTopicId(e.target.value)}
                      >
                        <option value="">Seçiniz</option>
                        {selectedNoteSubject?.topics.map((t) => (
                          <option key={t.id} value={t.id}>{t.name}</option>
                        ))}
                      </select>
                    </div>
                  </div>
                  <div className="mb-3">
                    <label htmlFor="ntContent" className="form-label fw-medium">
                      İçerik (Markdown destekler: # Başlık, - Liste, **Kalın**)
                    </label>
                    <textarea id="ntContent" rows={6} className="form-control" value={noteContent} onChange={(e) => setNoteContent(e.target.value)} />
                  </div>
                  <div className="row g-3 align-items-center">
                    <div className="col-sm-8">
                      <label htmlFor="ntTags" className="form-label fw-medium">Etiketler (virgülle ayır)</label>
                      <input id="ntTags" type="text" className="form-control" placeholder="türev, formül, kritik" value={noteTags} onChange={(e) => setNoteTags(e.target.value)} />
                    </div>
                    <div className="col-sm-4 pt-sm-4">
                      <div className="form-check">
                        <input id="ntPin" type="checkbox" className="form-check-input" checked={notePinned} onChange={(e) => setNotePinned(e.target.checked)} />
                        <label htmlFor="ntPin" className="form-check-label">Üste Sabitle</label>
                      </div>
                    </div>
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowNoteModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isSaving}>
                    {isSaving ? 'Kaydediliyor...' : 'Notu Kaydet'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {showResModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleCreateResource}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Yeni Kaynak Ekle</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowResModal(false)} />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="rsTitle" className="form-label fw-medium">Kaynak Adı</label>
                    <input id="rsTitle" type="text" required className="form-control" placeholder="Örn: Bilgi Sarmal TYT Matematik" value={resTitle} onChange={(e) => setResTitle(e.target.value)} />
                  </div>
                  <div className="row g-2 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="rsType" className="form-label fw-medium">Tür</label>
                      <select id="rsType" className="form-select" value={resType} onChange={(e) => setResType(e.target.value as ResourceType)}>
                        {(Object.keys(RESOURCE_TYPE_LABELS) as ResourceType[]).map((rt) => (
                          <option key={rt} value={rt}>{RESOURCE_TYPE_LABELS[rt]}</option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="rsSub" className="form-label fw-medium">Ders</label>
                      <select id="rsSub" className="form-select" value={resSubjectId} onChange={(e) => setResSubjectId(e.target.value)}>
                        <option value="">Genel</option>
                        {subjects.map((s) => (
                          <option key={s.id} value={s.id}>{s.name}</option>
                        ))}
                      </select>
                    </div>
                  </div>
                  <div className="mb-3">
                    <label htmlFor="rsUrl" className="form-label fw-medium">Bağlantı veya Konum (Opsiyonel)</label>
                    <input id="rsUrl" type="text" className="form-control" placeholder="https://... veya Çalışma Masası" value={resUrl} onChange={(e) => setResUrl(e.target.value)} />
                  </div>
                  <div className="row g-2">
                    <div className="col-sm-6">
                      <label htmlFor="rsTotal" className="form-label fw-medium">Toplam Birim (Test/Sayfa/Video)</label>
                      <input id="rsTotal" type="number" min={1} required className="form-control" value={resTotal} onChange={(e) => setResTotal(Math.max(1, Number(e.target.value) || 1))} />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="rsComp" className="form-label fw-medium">Tamamlanan</label>
                      <input id="rsComp" type="number" min={0} className="form-control" value={resCompleted} onChange={(e) => setResCompleted(Math.max(0, Number(e.target.value) || 0))} />
                    </div>
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowResModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isSaving}>
                    {isSaving ? 'Ekleniyor...' : 'Kaydet'}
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
