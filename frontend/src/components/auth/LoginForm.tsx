'use client';

import React, { useEffect, useState } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/context/AuthContext';
import { extractErrorMessage, getHomeRouteForRole } from '@/lib/labels';
import { ErrorAlert } from '@/components/common/FeedbackStates';

export function LoginForm() {
  const { login, user, isInitialized, isAuthenticated } = useAuth();
  const router = useRouter();

  const [email, setEmail] = useState<string>('');
  const [password, setPassword] = useState<string>('');
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (isInitialized && isAuthenticated && user) {
      router.replace(getHomeRouteForRole(user.role));
    }
  }, [isInitialized, isAuthenticated, user, router]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (!email.trim() || !password) {
      setError('E-posta ve şifre alanları zorunludur.');
      return;
    }

    setIsSubmitting(true);
    try {
      const response = await login({
        email: email.trim(),
        password,
      });
      router.replace(getHomeRouteForRole(response.role));
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="row justify-content-center">
      <div className="col-md-7 col-lg-5">
        <div className="sp-card p-4 p-md-5">
          <div className="text-center mb-4">
            <h1 className="h3 fw-bold mb-1">Tekrar Hoş Geldin</h1>
            <p className="text-secondary mb-0">
              StudyPulse hesabına giriş yap ve çalışmaya devam et.
            </p>
          </div>

          {error && (
            <ErrorAlert message={error} onDismiss={() => setError(null)} />
          )}

          <form onSubmit={handleSubmit} noValidate>
            <div className="mb-3">
              <label htmlFor="loginEmail" className="form-label fw-medium">
                E-posta Adresi
              </label>
              <input
                id="loginEmail"
                type="email"
                autoComplete="email"
                required
                className="form-control form-control-lg"
                placeholder="ornek@eposta.com"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
              />
            </div>

            <div className="mb-4">
              <label htmlFor="loginPassword" className="form-label fw-medium">
                Şifre
              </label>
              <input
                id="loginPassword"
                type="password"
                autoComplete="current-password"
                required
                className="form-control form-control-lg"
                placeholder="••••••"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
              />
            </div>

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
                  Giriş Yapılıyor...
                </>
              ) : (
                'Giriş Yap'
              )}
            </button>
          </form>

          <hr className="my-4" />

          <p className="text-center text-secondary mb-0 small">
            Henüz hesabın yok mu?{' '}
            <Link href="/register" className="fw-semibold text-decoration-none">
              Ücretsiz Kayıt Ol
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}
