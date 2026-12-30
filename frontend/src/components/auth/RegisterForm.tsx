'use client';

import React, { useEffect, useState } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/context/AuthContext';
import {
  BRANCHES_BY_EXAM,
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  getHomeRouteForRole,
  SCORE_BRANCH_LABELS,
} from '@/lib/labels';
import { ErrorAlert } from '@/components/common/FeedbackStates';
import type { ExamType, ScoreBranch, UserRole } from '@/types/api';

const REGISTERABLE_ROLES: {
  role: UserRole;
  title: string;
  desc: string;
  icon: string;
}[] = [
  {
    role: 'Student',
    title: 'Öğrenci',
    desc: 'YKS / KPSS hazırlık',
    icon: 'bi-mortarboard-fill',
  },
  {
    role: 'Coach',
    title: 'Koç / Öğretmen',
    desc: 'Öğrenci ve ödev takibi',
    icon: 'bi-person-workspace',
  },
  {
    role: 'Parent',
    title: 'Veli',
    desc: 'İlerleme ve özet takibi',
    icon: 'bi-heart-pulse-fill',
  },
];

export function RegisterForm() {
  const { register, user, isInitialized, isAuthenticated } = useAuth();
  const router = useRouter();

  const [fullName, setFullName] = useState<string>('');
  const [email, setEmail] = useState<string>('');
  const [password, setPassword] = useState<string>('');
  const [role, setRole] = useState<UserRole>('Student');
  const [targetExam, setTargetExam] = useState<ExamType>('Yks');
  const [scoreBranch, setScoreBranch] = useState<ScoreBranch>('YksSay');
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (isInitialized && isAuthenticated && user) {
      router.replace(getHomeRouteForRole(user.role));
    }
  }, [isInitialized, isAuthenticated, user, router]);

  const handleExamChange = (nextExam: ExamType) => {
    setTargetExam(nextExam);
    const availableBranches = BRANCHES_BY_EXAM[nextExam];
    if (!availableBranches.includes(scoreBranch)) {
      setScoreBranch(availableBranches[0]);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (fullName.trim().length < 2) {
      setError('Ad soyad en az 2 karakter olmalıdır.');
      return;
    }
    if (!email.includes('@')) {
      setError('Geçerli bir e-posta adresi giriniz.');
      return;
    }
    if (password.length < 6) {
      setError('Şifre en az 6 karakter olmalıdır.');
      return;
    }

    setIsSubmitting(true);
    try {
      const response = await register({
        fullName: fullName.trim(),
        email: email.trim(),
        password,
        role,
        targetExam: role === 'Student' ? targetExam : null,
        scoreBranch: role === 'Student' ? scoreBranch : null,
      });
      router.replace(getHomeRouteForRole(response.role));
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  const branchOptions = BRANCHES_BY_EXAM[targetExam];

  return (
    <div className="row justify-content-center">
      <div className="col-md-9 col-lg-7 col-xl-6">
        <div className="sp-card p-4 p-md-5">
          <div className="text-center mb-4">
            <h1 className="h3 fw-bold mb-1">StudyPulse Hesabı Oluştur</h1>
            <p className="text-secondary mb-0">
              Rolünü seç, birkaç saniyede kişisel çalışma alanını başlat.
            </p>
          </div>

          {error && (
            <ErrorAlert message={error} onDismiss={() => setError(null)} />
          )}

          <form onSubmit={handleSubmit} noValidate>
            <div className="mb-4">
              <label className="form-label fw-semibold">Hesap Türü</label>
              <div className="row g-2">
                {REGISTERABLE_ROLES.map((item) => {
                  const selected = role === item.role;
                  return (
                    <div key={item.role} className="col-sm-4">
                      <button
                        type="button"
                        onClick={() => setRole(item.role)}
                        className={`w-100 text-start p-3 rounded-3 border bg-white h-100 ${
                          selected
                            ? 'border-primary border-2 bg-primary-subtle bg-opacity-10'
                            : 'border-secondary-subtle'
                        }`}
                      >
                        <i
                          className={`bi ${item.icon} fs-4 d-block mb-1 ${
                            selected ? 'text-primary' : 'text-secondary'
                          }`}
                          aria-hidden="true"
                        />
                        <div className="fw-semibold small">{item.title}</div>
                        <div className="text-secondary" style={{ fontSize: '0.75rem' }}>
                          {item.desc}
                        </div>
                      </button>
                    </div>
                  );
                })}
              </div>
            </div>

            <div className="row g-3 mb-3">
              <div className="col-md-6">
                <label htmlFor="regFullName" className="form-label fw-medium">
                  Ad Soyad
                </label>
                <input
                  id="regFullName"
                  type="text"
                  required
                  minLength={2}
                  className="form-control"
                  placeholder="Ad Soyad"
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                />
              </div>
              <div className="col-md-6">
                <label htmlFor="regEmail" className="form-label fw-medium">
                  E-posta
                </label>
                <input
                  id="regEmail"
                  type="email"
                  required
                  autoComplete="email"
                  className="form-control"
                  placeholder="ornek@eposta.com"
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                />
              </div>
            </div>

            <div className="mb-3">
              <label htmlFor="regPassword" className="form-label fw-medium">
                Şifre (en az 6 karakter)
              </label>
              <input
                id="regPassword"
                type="password"
                required
                minLength={6}
                autoComplete="new-password"
                className="form-control"
                placeholder="••••••"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
            </div>

            {role === 'Student' && (
              <div className="p-3 rounded-3 bg-light border mb-4">
                <div className="fw-semibold small text-primary mb-2">
                  <i className="bi bi-bullseye me-1" aria-hidden="true" />
                  Sınav ve Puan Türü Seçimi
                </div>
                <div className="row g-3">
                  <div className="col-sm-5">
                    <label htmlFor="regExam" className="form-label small fw-medium">
                      Hedef Sınav
                    </label>
                    <select
                      id="regExam"
                      className="form-select"
                      value={targetExam}
                      onChange={(e) => handleExamChange(e.target.value as ExamType)}
                    >
                      {(['Yks', 'Kpss'] as ExamType[]).map((ex) => (
                        <option key={ex} value={ex}>
                          {EXAM_TYPE_LABELS[ex]}
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="col-sm-7">
                    <label htmlFor="regBranch" className="form-label small fw-medium">
                      Branş / Puan Türü
                    </label>
                    <select
                      id="regBranch"
                      className="form-select"
                      value={scoreBranch}
                      onChange={(e) => setScoreBranch(e.target.value as ScoreBranch)}
                    >
                      {branchOptions.map((br) => (
                        <option key={br} value={br}>
                          {SCORE_BRANCH_LABELS[br]}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>
              </div>
            )}

            <button
              type="submit"
              className="btn btn-primary btn-lg w-100 fw-semibold"
              disabled={isSubmitting}
            >
              {isSubmitting ? (
                <>
                  <span
                    className="spinner-border spinner-border-sm me-2"
                    aria-hidden="true"
                  />
                  Hesap Oluşturuluyor...
                </>
              ) : (
                'Kayıt Ol ve Başla'
              )}
            </button>
          </form>

          <hr className="my-4" />

          <p className="text-center text-secondary mb-0 small">
            Zaten hesabın var mı?{' '}
            <Link href="/login" className="fw-semibold text-decoration-none">
              Giriş Yap
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
