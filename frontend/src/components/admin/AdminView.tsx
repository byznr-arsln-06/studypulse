'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  BRANCHES_BY_EXAM,
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  formatDateTr,
  PLAN_CODE_LABELS,
  SCORE_BRANCH_LABELS,
  USER_ROLE_LABELS,
} from '@/lib/labels';
import {
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  AdminSystemOverviewDto,
  AdminUserDto,
  ExamType,
  ScoreBranch,
  SubjectDto,
} from '@/types/api';

export function AdminView() {
  const { user } = useAuth();

  const [overview, setOverview] = useState<AdminSystemOverviewDto | null>(null);
  const [users, setUsers] = useState<AdminUserDto[]>([]);
  const [templateSubjects, setTemplateSubjects] = useState<SubjectDto[]>([]);
  const [searchTerm, setSearchTerm] = useState<string>('');

  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isBusy, setIsBusy] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Template Subject Form
  const [subExam, setSubExam] = useState<ExamType>('Yks');
  const [subBranch, setSubBranch] = useState<ScoreBranch>('YksTyt');
  const [subName, setSubName] = useState<string>('');
  const [subColor, setSubColor] = useState<string>('#4f46e5');
  const [subOrder, setSubOrder] = useState<number>(15);

  // Template Topic Form
  const [topSubjectId, setTopSubjectId] = useState<string>('');
  const [topName, setTopName] = useState<string>('');
  const [topOrder, setTopOrder] = useState<number>(1);
  const [topMinutes, setTopMinutes] = useState<number>(90);
  const [topDifficulty, setTopDifficulty] = useState<number>(3);

  const loadData = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [ovData, userRows, subjectRows] = await Promise.all([
        apiFetch<AdminSystemOverviewDto>('/api/admin/overview'),
        apiFetch<AdminUserDto[]>('/api/admin/users'),
        apiFetch<SubjectDto[]>('/api/curriculum/subjects'),
      ]);
      setOverview(ovData);
      setUsers(userRows);
      const sysSubs = subjectRows.filter((s) => s.isSystemTemplate);
      setTemplateSubjects(sysSubs);
      if (sysSubs.length > 0) {
        setTopSubjectId((prev) => prev || sysSubs[0].id);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (user?.role === 'Admin') {
      void loadData();
    }
  }, [user?.role, loadData]);

  const handleToggleUser = async (target: AdminUserDto) => {
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(`/api/admin/users/${target.id}/toggle-active`, {
        method: 'PATCH',
      });
      setUsers((prev) =>
        prev.map((u) =>
          u.id === target.id ? { ...u, isActive: !u.isActive } : u
        )
      );
      setSuccess(
        `${target.fullName} hesabı ${
          target.isActive ? 'pasife alındı' : 'aktif edildi'
        }.`
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleCreateTemplateSubject = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!subName.trim()) {
      setError('Şablon ders adı zorunludur.');
      return;
    }
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<{ id: string }>('/api/admin/curriculum/subjects', {
        method: 'POST',
        body: JSON.stringify({
          examType: subExam,
          scoreBranch: subBranch,
          name: subName.trim(),
          colorHex: subColor,
          orderIndex: subOrder,
        }),
      });
      setSubName('');
      setSuccess('Sistem şablon dersi oluşturuldu.');
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleCreateTemplateTopic = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!topSubjectId || !topName.trim()) {
      setError('Şablon ders ve konu adı zorunludur.');
      return;
    }
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<{ id: string }>('/api/admin/curriculum/topics', {
        method: 'POST',
        body: JSON.stringify({
          subjectId: topSubjectId,
          name: topName.trim(),
          orderIndex: topOrder,
          estimatedMinutes: topMinutes,
          difficultyLevel: topDifficulty,
        }),
      });
      setTopName('');
      setSuccess('Sistem şablon konusu eklendi.');
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const filteredUsers = users.filter((u) => {
    const q = searchTerm.trim().toLowerCase();
    if (!q) {
      return true;
    }
    return (
      u.fullName.toLowerCase().includes(q) ||
      u.email.toLowerCase().includes(q) ||
      u.role.toLowerCase().includes(q)
    );
  });

  return (
    <RoleGuard allowedRoles={['Admin']}>
      <div className="mb-4">
        <h1 className="h3 fw-bold mb-1">Sistem & Müfredat Yönetimi</h1>
        <p className="text-secondary mb-0">
          Platform metriklerini izle, kullanıcı hesaplarını yönet ve sistem
          müfredat şablonlarını genişlet.
        </p>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Sistem verileri yükleniyor..." />
      ) : (
        <>
          {overview && (
            <div className="row g-3 mb-4">
              <div className="col-6 col-md-4 col-xl-2">
                <div className="sp-card p-3 text-center">
                  <div className="h4 fw-bold text-primary mb-0">
                    {overview.totalUsers}
                  </div>
                  <small className="text-secondary">Toplam Kullanıcı</small>
                </div>
              </div>
              <div className="col-6 col-md-4 col-xl-2">
                <div className="sp-card p-3 text-center">
                  <div className="h4 fw-bold text-success mb-0">
                    {overview.activeStudents}
                  </div>
                  <small className="text-secondary">Aktif Öğrenci</small>
                </div>
              </div>
              <div className="col-6 col-md-4 col-xl-2">
                <div className="sp-card p-3 text-center">
                  <div className="h4 fw-bold text-info mb-0">
                    {overview.activeCoaches}
                  </div>
                  <small className="text-secondary">Aktif Koç</small>
                </div>
              </div>
              <div className="col-6 col-md-4 col-xl-2">
                <div className="sp-card p-3 text-center">
                  <div className="h4 fw-bold text-dark mb-0">
                    {overview.activeRoomsCount}
                  </div>
                  <small className="text-secondary">Aktif Oda</small>
                </div>
              </div>
              <div className="col-6 col-md-4 col-xl-2">
                <div className="sp-card p-3 text-center">
                  <div className="h4 fw-bold text-warning mb-0">
                    {overview.proSubscribersCount}
                  </div>
                  <small className="text-secondary">Pro Abone</small>
                </div>
              </div>
              <div className="col-6 col-md-4 col-xl-2">
                <div className="sp-card p-3 text-center">
                  <div className="h4 fw-bold text-secondary mb-0">
                    {overview.systemSubjectsCount}
                  </div>
                  <small className="text-secondary">Şablon Ders</small>
                </div>
              </div>
            </div>
          )}

          <div className="row g-4 mb-4">
            <div className="col-lg-6">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">Şablon Ders Ekle</h2>
                <form onSubmit={handleCreateTemplateSubject}>
                  <div className="mb-3">
                    <label htmlFor="adSubName" className="form-label small fw-medium">
                      Ders Adı
                    </label>
                    <input
                      id="adSubName"
                      type="text"
                      required
                      className="form-control"
                      placeholder="Örn: AYT Edebiyat"
                      value={subName}
                      onChange={(e) => setSubName(e.target.value)}
                    />
                  </div>
                  <div className="row g-2 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="adSubEx" className="form-label small fw-medium">
                        Sınav
                      </label>
                      <select
                        id="adSubEx"
                        className="form-select"
                        value={subExam}
                        onChange={(e) => {
                          const ex = e.target.value as ExamType;
                          setSubExam(ex);
                          setSubBranch(BRANCHES_BY_EXAM[ex][0]);
                        }}
                      >
                        {(['Yks', 'Kpss'] as ExamType[]).map((ex) => (
                          <option key={ex} value={ex}>
                            {EXAM_TYPE_LABELS[ex]}
                          </option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="adSubBr" className="form-label small fw-medium">
                        Branş
                      </label>
                      <select
                        id="adSubBr"
                        className="form-select"
                        value={subBranch}
                        onChange={(e) =>
                          setSubBranch(e.target.value as ScoreBranch)
                        }
                      >
                        {BRANCHES_BY_EXAM[subExam].map((br) => (
                          <option key={br} value={br}>
                            {SCORE_BRANCH_LABELS[br]}
                          </option>
                        ))}
                      </select>
                    </div>
                  </div>
                  <div className="row g-2 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="adSubOrd" className="form-label small fw-medium">
                        Sıra No
                      </label>
                      <input
                        id="adSubOrd"
                        type="number"
                        className="form-control"
                        value={subOrder}
                        onChange={(e) => setSubOrder(Number(e.target.value) || 1)}
                      />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="adSubClr" className="form-label small fw-medium">
                        Renk
                      </label>
                      <input
                        id="adSubClr"
                        type="color"
                        className="form-control form-control-color w-100"
                        value={subColor}
                        onChange={(e) => setSubColor(e.target.value)}
                      />
                    </div>
                  </div>
                  <button
                    type="submit"
                    className="btn btn-primary w-100 fw-semibold"
                    disabled={isBusy}
                  >
                    Şablon Ders Oluştur
                  </button>
                </form>
              </div>
            </div>

            <div className="col-lg-6">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">Şablon Konu Ekle</h2>
                <form onSubmit={handleCreateTemplateTopic}>
                  <div className="mb-3">
                    <label htmlFor="adTopSub" className="form-label small fw-medium">
                      Sistem Şablon Dersi
                    </label>
                    <select
                      id="adTopSub"
                      required
                      className="form-select"
                      value={topSubjectId}
                      onChange={(e) => setTopSubjectId(e.target.value)}
                    >
                      {templateSubjects.map((s) => (
                        <option key={s.id} value={s.id}>
                          {s.name} ({EXAM_TYPE_LABELS[s.examType]})
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="mb-3">
                    <label htmlFor="adTopName" className="form-label small fw-medium">
                      Konu Adı
                    </label>
                    <input
                      id="adTopName"
                      type="text"
                      required
                      className="form-control"
                      placeholder="Örn: Divan Edebiyatı"
                      value={topName}
                      onChange={(e) => setTopName(e.target.value)}
                    />
                  </div>
                  <div className="row g-2 mb-3">
                    <div className="col-4">
                      <label htmlFor="adTopOrd" className="form-label small fw-medium">
                        Sıra
                      </label>
                      <input
                        id="adTopOrd"
                        type="number"
                        className="form-control"
                        value={topOrder}
                        onChange={(e) => setTopOrder(Number(e.target.value) || 1)}
                      />
                    </div>
                    <div className="col-4">
                      <label htmlFor="adTopMin" className="form-label small fw-medium">
                        Süre (dk)
                      </label>
                      <input
                        id="adTopMin"
                        type="number"
                        min={15}
                        max={600}
                        className="form-control"
                        value={topMinutes}
                        onChange={(e) =>
                          setTopMinutes(Number(e.target.value) || 60)
                        }
                      />
                    </div>
                    <div className="col-4">
                      <label htmlFor="adTopDif" className="form-label small fw-medium">
                        Zorluk (1-5)
                      </label>
                      <input
                        id="adTopDif"
                        type="number"
                        min={1}
                        max={5}
                        className="form-control"
                        value={topDifficulty}
                        onChange={(e) =>
                          setTopDifficulty(Number(e.target.value) || 3)
                        }
                      />
                    </div>
                  </div>
                  <button
                    type="submit"
                    className="btn btn-primary w-100 fw-semibold"
                    disabled={isBusy || templateSubjects.length === 0}
                  >
                    Şablon Konu Ekle
                  </button>
                </form>
              </div>
            </div>
          </div>

          <div className="sp-card p-4">
            <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
              <h2 className="h6 fw-bold mb-0">
                Kullanıcı Yönetimi ({filteredUsers.length})
              </h2>
              <input
                type="search"
                className="form-control form-control-sm"
                style={{ maxWidth: '280px' }}
                placeholder="Ad, e-posta veya rol ara..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
              />
            </div>

            <div className="table-responsive">
              <table className="table table-hover align-middle mb-0">
                <thead className="table-light">
                  <tr>
                    <th>Kullanıcı</th>
                    <th>Rol</th>
                    <th>Plan</th>
                    <th>Durum</th>
                    <th>Kayıt Tarihi</th>
                    <th className="text-end">İşlem</th>
                  </tr>
                </thead>
                <tbody>
                  {filteredUsers.map((u) => {
                    const isSelf = u.id === user?.userId;
                    return (
                      <tr key={u.id}>
                        <td>
                          <div className="fw-semibold small">{u.fullName}</div>
                          <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                            {u.email}
                          </div>
                        </td>
                        <td>
                          <span className="badge text-bg-light border text-secondary">
                            {USER_ROLE_LABELS[u.role]}
                          </span>
                        </td>
                        <td className="small">{PLAN_CODE_LABELS[u.activePlan]}</td>
                        <td>
                          <span
                            className={`badge ${
                              u.isActive ? 'text-bg-success' : 'text-bg-danger'
                            }`}
                          >
                            {u.isActive ? 'Aktif' : 'Pasif'}
                          </span>
                        </td>
                        <td className="small text-secondary">
                          {formatDateTr(u.createdAtUtc)}
                        </td>
                        <td className="text-end">
                          <button
                            type="button"
                            className={`btn btn-sm ${
                              u.isActive
                                ? 'btn-outline-danger'
                                : 'btn-outline-success'
                            }`}
                            disabled={isBusy || isSelf}
                            onClick={() => void handleToggleUser(u)}
                          >
                            {u.isActive ? 'Pasifleştir' : 'Aktifleştir'}
                          </button>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}
    </RoleGuard>
  );
}
