'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import {
  extractErrorMessage,
  formatDateTr,
  formatMinutes,
  FRIENDSHIP_STATUS_LABELS,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  FriendDto,
  GamificationSummaryDto,
  LeaderboardEntryDto,
} from '@/types/api';

export function SocialView() {
  const { user } = useAuth();

  const [summary, setSummary] = useState<GamificationSummaryDto | null>(null);
  const [friends, setFriends] = useState<FriendDto[]>([]);
  const [leaderboard, setLeaderboard] = useState<LeaderboardEntryDto[]>([]);
  const [friendEmail, setFriendEmail] = useState<string>('');
  const [sentIds, setSentIds] = useState<string[]>([]);

  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isBusy, setIsBusy] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [sumData, friendData, boardData] = await Promise.all([
        apiFetch<GamificationSummaryDto>('/api/gamification/summary'),
        apiFetch<FriendDto[]>('/api/gamification/friends'),
        apiFetch<LeaderboardEntryDto[]>('/api/gamification/leaderboard'),
      ]);
      setSummary(sumData);
      setFriends(friendData);
      setLeaderboard(boardData);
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

  const handleSendFriendRequest = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!friendEmail.trim()) {
      setError('E-posta adresi zorunludur.');
      return;
    }
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<FriendDto>('/api/gamification/friends', {
        method: 'POST',
        body: JSON.stringify({ friendEmail: friendEmail.trim() }),
      });
      setFriends((prev) => [created, ...prev]);
      setSentIds((prev) => [...prev, created.friendshipId]);
      setFriendEmail('');
      setSuccess(`${created.fullName} kullanıcısına arkadaşlık isteği gönderildi.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleRespondFriend = async (friendshipId: string, accept: boolean) => {
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(
        `/api/gamification/friends/${friendshipId}/respond?accept=${accept}`,
        { method: 'POST' }
      );
      setSuccess(
        accept ? 'Arkadaşlık isteği kabul edildi.' : 'Arkadaşlık isteği reddedildi.'
      );
      await loadData();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const xpIntoLevel = summary ? summary.totalXp % 250 : 0;
  const levelPercent = Math.round((xpIntoLevel / 250) * 100);

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="mb-4">
        <h1 className="h3 fw-bold mb-1">Sosyal, Rozetler & Liderlik</h1>
        <p className="text-secondary mb-0">
          Çalışma serini koru, rozetleri topla ve arkadaşlarınla haftalık
          sıralamada yarış.
        </p>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="Oyunlaştırma ve sosyal veriler yükleniyor..." />
      ) : (
        <>
          {summary && (
            <div className="sp-card p-4 mb-4">
              <div className="row g-3 align-items-center">
                <div className="col-md-4">
                  <div className="d-flex align-items-center gap-3">
                    <div
                      className="rounded-4 d-flex align-items-center justify-content-center text-white fw-bold fs-4"
                      style={{
                        width: '60px',
                        height: '60px',
                        backgroundColor: '#4f46e5',
                      }}
                    >
                      S{summary.level}
                    </div>
                    <div>
                      <div className="fw-bold fs-5">Seviye {summary.level}</div>
                      <div className="text-secondary small">
                        Toplam {summary.totalXp} XP
                      </div>
                    </div>
                  </div>
                  <div className="mt-3">
                    <div className="d-flex justify-content-between small text-secondary mb-1">
                      <span>Sonraki seviye</span>
                      <span>{xpIntoLevel} / 250 XP</span>
                    </div>
                    <div className="progress" style={{ height: '7px' }}>
                      <div
                        className="progress-bar bg-primary"
                        style={{ width: `${levelPercent}%` }}
                      />
                    </div>
                  </div>
                </div>

                <div className="col-md-8">
                  <div className="row g-2 text-center">
                    <div className="col-6 col-sm-3">
                      <div className="p-3 rounded-3 bg-light border">
                        <div className="h5 fw-bold text-warning mb-0">
                          {summary.currentStreakDays} gün
                        </div>
                        <small className="text-secondary">Mevcut Seri</small>
                      </div>
                    </div>
                    <div className="col-6 col-sm-3">
                      <div className="p-3 rounded-3 bg-light border">
                        <div className="h5 fw-bold text-primary mb-0">
                          {summary.longestStreakDays} gün
                        </div>
                        <small className="text-secondary">En Uzun Seri</small>
                      </div>
                    </div>
                    <div className="col-6 col-sm-3">
                      <div className="p-3 rounded-3 bg-light border">
                        <div className="h5 fw-bold text-success mb-0">
                          {formatMinutes(summary.totalStudyMinutes)}
                        </div>
                        <small className="text-secondary">Toplam Süre</small>
                      </div>
                    </div>
                    <div className="col-6 col-sm-3">
                      <div className="p-3 rounded-3 bg-light border">
                        <div className="h5 fw-bold text-dark mb-0">
                          {summary.totalQuestionsSolved}
                        </div>
                        <small className="text-secondary">Toplam Soru</small>
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          )}

          <div className="row g-4 mb-4">
            <div className="col-lg-7">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">
                  <i className="bi bi-trophy-fill text-warning me-2" aria-hidden="true" />
                  Haftalık Arkadaş Liderlik Tablosu
                </h2>
                {leaderboard.length === 0 ? (
                  <EmptyState
                    icon="bi-trophy"
                    title="Sıralama verisi henüz yok"
                    description="Çalışma oturumu tamamladıkça ve arkadaş ekledikçe tablo burada görünür."
                  />
                ) : (
                  <div className="table-responsive">
                    <table className="table table-hover align-middle mb-0">
                      <thead className="table-light">
                        <tr>
                          <th>#</th>
                          <th>Öğrenci</th>
                          <th>Haftalık Çalışma</th>
                          <th>Seri</th>
                          <th>XP</th>
                        </tr>
                      </thead>
                      <tbody>
                        {leaderboard.map((entry) => (
                          <tr
                            key={entry.userId}
                            className={entry.isCurrentUser ? 'table-primary' : ''}
                          >
                            <td className="fw-bold">{entry.rank}</td>
                            <td className="small fw-semibold">
                              {entry.fullName}
                              {entry.isCurrentUser && (
                                <span className="badge text-bg-primary ms-2">Sen</span>
                              )}
                            </td>
                            <td className="small">
                              {formatMinutes(entry.weeklyStudyMinutes)}
                            </td>
                            <td className="small">{entry.currentStreakDays} gün</td>
                            <td className="small fw-semibold">{entry.totalXp} XP</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </div>
            </div>

            <div className="col-lg-5">
              <div className="sp-card p-4 h-100">
                <h2 className="h6 fw-bold mb-3">Arkadaşlarım</h2>
                <form onSubmit={handleSendFriendRequest} className="input-group mb-3">
                  <input
                    type="email"
                    required
                    className="form-control form-control-sm"
                    placeholder="Arkadaş e-posta adresi..."
                    value={friendEmail}
                    onChange={(e) => setFriendEmail(e.target.value)}
                  />
                  <button
                    type="submit"
                    className="btn btn-sm btn-primary"
                    disabled={isBusy}
                  >
                    İstek Gönder
                  </button>
                </form>

                {friends.length === 0 ? (
                  <p className="text-secondary small mb-0">
                    Henüz ekli arkadaşınız yok. Yukarıdan e-posta adresiyle davet
                    gönderebilirsiniz.
                  </p>
                ) : (
                  <div className="list-group list-group-flush">
                    {friends.map((fr) => (
                      <div
                        key={fr.friendshipId}
                        className="list-group-item px-0 d-flex flex-wrap justify-content-between align-items-center gap-2"
                      >
                        <div>
                          <div className="fw-semibold small">{fr.fullName}</div>
                          <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                            {fr.currentStreakDays} gün seri • {fr.totalXp} XP
                          </div>
                        </div>

                        {fr.status === 'Pending' ? (
                          sentIds.includes(fr.friendshipId) ? (
                            <span className="badge text-bg-secondary">
                              İstek Gönderildi
                            </span>
                          ) : (
                            <div className="d-flex gap-1">
                              <button
                                type="button"
                                className="btn btn-sm btn-success"
                                disabled={isBusy}
                                onClick={() =>
                                  void handleRespondFriend(fr.friendshipId, true)
                                }
                              >
                                Kabul Et
                              </button>
                              <button
                                type="button"
                                className="btn btn-sm btn-outline-danger"
                                disabled={isBusy}
                                onClick={() =>
                                  void handleRespondFriend(fr.friendshipId, false)
                                }
                              >
                                Reddet
                              </button>
                            </div>
                          )
                        ) : (
                          <span className="badge text-bg-success">
                            {FRIENDSHIP_STATUS_LABELS[fr.status]}
                          </span>
                        )}
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          </div>

          {summary && (
            <div className="sp-card p-4">
              <h2 className="h6 fw-bold mb-3">Başarı Rozetleri</h2>
              <div className="row g-3">
                {summary.badges.map((badge) => (
                  <div key={badge.id} className="col-sm-6 col-lg-3">
                    <div
                      className={`p-3 rounded-3 border h-100 ${
                        badge.isEarned
                          ? 'bg-warning-subtle bg-opacity-25 border-warning'
                          : 'bg-light opacity-75'
                      }`}
                    >
                      <div className="d-flex justify-content-between align-items-center mb-2">
                        <i
                          className={`bi ${
                            badge.isEarned
                              ? 'bi-patch-check-fill text-warning'
                              : 'bi-lock text-secondary'
                          } fs-4`}
                          aria-hidden="true"
                        />
                        <span className="badge text-bg-light border text-dark">
                          +{badge.xpReward} XP
                        </span>
                      </div>
                      <div className="fw-bold small mb-1">{badge.name}</div>
                      <p className="text-secondary small mb-2">
                        {badge.description}
                      </p>
                      {badge.isEarned && badge.earnedAtUtc && (
                        <div className="text-success fw-medium" style={{ fontSize: '0.72rem' }}>
                          Kazanıldı: {formatDateTr(badge.earnedAtUtc)}
                        </div>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}
        </>
      )}
    </RoleGuard>
  );
}
