'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  BRANCHES_BY_EXAM,
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  SCORE_BRANCH_LABELS,
  USER_ROLE_LABELS,
} from '@/lib/labels';
import {
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import type {
  ExamProfileDto,
  ExamType,
  ProfileDto,
  ScoreBranch,
} from '@/types/api';

export function ProfileView() {
  const { syncUser } = useAuth();

  const [profile, setProfile] = useState<ProfileDto | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isSaving, setIsSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // General profile
  const [fullName, setFullName] = useState<string>('');
  const [timeZoneId, setTimeZoneId] = useState<string>('Europe/Istanbul');

  // Exam profile (Student)
  const [targetExam, setTargetExam] = useState<ExamType>('Yks');
  const [scoreBranch, setScoreBranch] = useState<ScoreBranch>('YksSay');
  const [examDate, setExamDate] = useState<string>('');
  const [dailyMinutes, setDailyMinutes] = useState<number>(240);
  const [dailyQuestions, setDailyQuestions] = useState<number>(150);
  const [targetNet, setTargetNet] = useState<string>('');
  const [targetScore, setTargetScore] = useState<string>('');
  const [preferredStart, setPreferredStart] = useState<string>('09:00');

  const loadProfile = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const data = await apiFetch<ProfileDto>('/api/profile/me');
      setProfile(data);
      setFullName(data.fullName);
      setTimeZoneId(data.timeZoneId || 'Europe/Istanbul');

      if (data.examProfile) {
        setTargetExam(data.examProfile.targetExam);
        setScoreBranch(data.examProfile.scoreBranch);
        setExamDate(
          data.examProfile.examDateUtc
            ? data.examProfile.examDateUtc.slice(0, 10)
            : ''
        );
        setDailyMinutes(data.examProfile.dailyStudyGoalMinutes);
        setDailyQuestions(data.examProfile.dailyQuestionGoal);
        setTargetNet(
          data.examProfile.targetNet !== null
            ? String(data.examProfile.targetNet)
            : ''
        );
        setTargetScore(
          data.examProfile.targetScore !== null
            ? String(data.examProfile.targetScore)
            : ''
        );
        setPreferredStart(data.examProfile.preferredStudyStartTime || '09:00');
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadProfile();
  }, [loadProfile]);

  const handleSaveGeneral = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!fullName.trim()) {
      setError('Ad soyad boş bırakılamaz.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const updated = await apiFetch<ProfileDto>('/api/profile/me', {
        method: 'PUT',
        body: JSON.stringify({
          fullName: fullName.trim(),
          timeZoneId: timeZoneId.trim() || 'Europe/Istanbul',
        }),
      });
      setProfile(updated);
      syncUser({ fullName: updated.fullName });
      setSuccess('Profil bilgileri güncellendi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleSaveExamProfile = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const updatedExam = await apiFetch<ExamProfileDto>('/api/profile/exam', {
        method: 'PUT',
        body: JSON.stringify({
          targetExam,
          scoreBranch,
          examDateUtc: examDate ? new Date(`${examDate}T09:00:00Z`).toISOString() : null,
          dailyStudyGoalMinutes: dailyMinutes,
          dailyQuestionGoal: dailyQuestions,
          targetNet: targetNet.trim() ? Number(targetNet) : null,
          targetScore: targetScore.trim() ? Number(targetScore) : null,
          preferredStudyStartTime: preferredStart || '09:00',
        }),
      });
      setProfile((prev) =>
        prev ? { ...prev, examProfile: updatedExam } : prev
      );
      setSuccess('Sınav hedefleriniz kaydedildi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleRegenerateInvite = async () => {
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const res = await apiFetch<{ inviteCode: string }>(
        '/api/profile/invite-code/regenerate',
        { method: 'POST' }
      );
      setProfile((prev) =>
        prev ? { ...prev, inviteCode: res.inviteCode } : prev
      );
      syncUser({ inviteCode: res.inviteCode });
      setSuccess('Yeni davet kodu üretildi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div>
      <div className="mb-4">
        <h1 className="h3 fw-bold mb-1">Profil & Hedefler</h1>
        <p className="text-secondary mb-0">
          Hesap bilgilerini, saat dilimini ve sınav hedeflerini buradan
          güncelleyebilirsin.
        </p>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading || !profile ? (
        <LoadingState message="Profil bilgileri yükleniyor..." />
      ) : (
        <div className="row g-4">
          <div className="col-lg-5">
            <div className="sp-card p-4 mb-4">
              <h2 className="h6 fw-bold mb-3">Genel Hesap Bilgileri</h2>
              <form onSubmit={handleSaveGeneral}>
                <div className="mb-3">
                  <label className="form-label small fw-medium">E-posta</label>
                  <input
                    type="text"
                    disabled
                    className="form-control bg-light"
                    value={profile.email}
                  />
                </div>
                <div className="mb-3">
                  <label className="form-label small fw-medium">Rol</label>
                  <input
                    type="text"
                    disabled
                    className="form-control bg-light"
                    value={USER_ROLE_LABELS[profile.role]}
                  />
                </div>
                <div className="mb-3">
                  <label htmlFor="pfName" className="form-label small fw-medium">
                    Ad Soyad
                  </label>
                  <input
                    id="pfName"
                    type="text"
                    required
                    className="form-control"
                    value={fullName}
                    onChange={(e) => setFullName(e.target.value)}
                  />
                </div>
                <div className="mb-3">
                  <label htmlFor="pfTz" className="form-label small fw-medium">
                    Saat Dilimi
                  </label>
                  <input
                    id="pfTz"
                    type="text"
                    className="form-control"
                    value={timeZoneId}
                    onChange={(e) => setTimeZoneId(e.target.value)}
                  />
                </div>
                <button
                  type="submit"
                  className="btn btn-primary w-100 fw-semibold"
                  disabled={isSaving}
                >
                  {isSaving ? 'Kaydediliyor...' : 'Bilgileri Güncelle'}
                </button>
              </form>
            </div>

            {profile.role === 'Student' && (
              <div className="sp-card p-4">
                <h2 className="h6 fw-bold mb-2">Koç / Veli Davet Kodu</h2>
                <p className="text-secondary small">
                  Bu kodu koçunla veya velinle paylaşarak seni takip etmelerini
                  onaylayabilirsin.
                </p>
                <div className="d-flex justify-content-between align-items-center p-3 rounded-3 bg-light border">
                  <span className="fs-5 fw-bold text-primary">
                    {profile.inviteCode ?? '-'}
                  </span>
                  <button
                    type="button"
                    className="btn btn-sm btn-outline-secondary"
                    disabled={isSaving}
                    onClick={() => void handleRegenerateInvite()}
                  >
                    Yeni Kod Üret
                  </button>
                </div>
              </div>
            )}
          </div>

          {profile.role === 'Student' && (
            <div className="col-lg-7">
              <div className="sp-card p-4">
                <h2 className="h6 fw-bold mb-3">Sınav Profili & Günlük Hedefler</h2>
                <form onSubmit={handleSaveExamProfile}>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-5">
                      <label htmlFor="pfExam" className="form-label small fw-medium">
                        Hedef Sınav
                      </label>
                      <select
                        id="pfExam"
                        className="form-select"
                        value={targetExam}
                        onChange={(e) => {
                          const ex = e.target.value as ExamType;
                          setTargetExam(ex);
                          if (!BRANCHES_BY_EXAM[ex].includes(scoreBranch)) {
                            setScoreBranch(BRANCHES_BY_EXAM[ex][0]);
                          }
                        }}
                      >
                        {(['Yks', 'Kpss'] as ExamType[]).map((ex) => (
                          <option key={ex} value={ex}>
                            {EXAM_TYPE_LABELS[ex]}
                          </option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-7">
                      <label htmlFor="pfBranch" className="form-label small fw-medium">
                        Branş / Puan Türü
                      </label>
                      <select
                        id="pfBranch"
                        className="form-select"
                        value={scoreBranch}
                        onChange={(e) =>
                          setScoreBranch(e.target.value as ScoreBranch)
                        }
                      >
                        {BRANCHES_BY_EXAM[targetExam].map((br) => (
                          <option key={br} value={br}>
                            {SCORE_BRANCH_LABELS[br]}
                          </option>
                        ))}
                      </select>
                    </div>
                  </div>

                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="pfExamDate" className="form-label small fw-medium">
                        Hedef Sınav Tarihi
                      </label>
                      <input
                        id="pfExamDate"
                        type="date"
                        className="form-control"
                        value={examDate}
                        onChange={(e) => setExamDate(e.target.value)}
                      />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="pfPrefStart" className="form-label small fw-medium">
                        Tercih Edilen Başlangıç Saati
                      </label>
                      <input
                        id="pfPrefStart"
                        type="time"
                        className="form-control"
                        value={preferredStart}
                        onChange={(e) => setPreferredStart(e.target.value)}
                      />
                    </div>
                  </div>

                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="pfMinGoal" className="form-label small fw-medium">
                        Günlük Çalışma Hedefi (15–960 dk)
                      </label>
                      <input
                        id="pfMinGoal"
                        type="number"
                        min={15}
                        max={960}
                        required
                        className="form-control"
                        value={dailyMinutes}
                        onChange={(e) =>
                          setDailyMinutes(Number(e.target.value) || 240)
                        }
                      />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="pfQGoal" className="form-label small fw-medium">
                        Günlük Soru Hedefi (0–2000)
                      </label>
                      <input
                        id="pfQGoal"
                        type="number"
                        min={0}
                        max={2000}
                        required
                        className="form-control"
                        value={dailyQuestions}
                        onChange={(e) =>
                          setDailyQuestions(Number(e.target.value) || 0)
                        }
                      />
                    </div>
                  </div>

                  <div className="row g-3 mb-4">
                    <div className="col-sm-6">
                      <label htmlFor="pfTNet" className="form-label small fw-medium">
                        Hedef Net (Opsiyonel)
                      </label>
                      <input
                        id="pfTNet"
                        type="number"
                        step="0.25"
                        className="form-control"
                        placeholder="Örn: 95.5"
                        value={targetNet}
                        onChange={(e) => setTargetNet(e.target.value)}
                      />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="pfTScore" className="form-label small fw-medium">
                        Hedef Puan (Opsiyonel)
                      </label>
                      <input
                        id="pfTScore"
                        type="number"
                        step="0.01"
                        className="form-control"
                        placeholder="Örn: 485"
                        value={targetScore}
                        onChange={(e) => setTargetScore(e.target.value)}
                      />
                    </div>
                  </div>

                  <button
                    type="submit"
                    className="btn btn-primary fw-semibold"
                    disabled={isSaving}
                  >
                    {isSaving ? 'Kaydediliyor...' : 'Sınav Hedeflerini Kaydet'}
                  </button>
                </form>
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
