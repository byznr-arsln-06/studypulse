'use client';

import React, { useEffect, useState } from 'react';
import { useFocusTimer } from '@/context/FocusTimerContext';
import { SESSION_MODE_LABELS } from '@/lib/labels';
import type { StudySessionMode } from '@/types/api';

function formatClock(totalSeconds: number): string {
  const safe = Math.max(0, totalSeconds);
  const hours = Math.floor(safe / 3600);
  const mins = Math.floor((safe % 3600) / 60);
  const secs = safe % 60;
  const mm = String(mins).padStart(2, '0');
  const ss = String(secs).padStart(2, '0');
  if (hours > 0) {
    return `${String(hours).padStart(2, '0')}:${mm}:${ss}`;
  }
  return `${mm}:${ss}`;
}

export function FocusTimerBar() {
  const {
    mode,
    subjectName,
    topicName,
    isRunning,
    hasActiveSession,
    elapsedSeconds,
    remainingSeconds,
    isSubmitting,
    timerError,
    timerSuccess,
    clearFeedback,
    startTimer,
    pauseTimer,
    resumeTimer,
    completeTimer,
    discardTimer,
  } = useFocusTimer();

  const [selectedMode, setSelectedMode] = useState<StudySessionMode>('Pomodoro');
  const [customMinutes, setCustomMinutes] = useState<number>(45);
  const [showCompleteModal, setShowCompleteModal] = useState<boolean>(false);
  const [focusRating, setFocusRating] = useState<number>(4);
  const [sessionNote, setSessionNote] = useState<string>('');
  const [manualNetMinutes, setManualNetMinutes] = useState<number>(25);

  useEffect(() => {
    if (showCompleteModal) {
      setManualNetMinutes(Math.max(1, Math.round(elapsedSeconds / 60)));
    }
  }, [showCompleteModal, elapsedSeconds]);

  const displaySeconds =
    mode === 'Stopwatch' || remainingSeconds === null
      ? elapsedSeconds
      : remainingSeconds;

  const handleQuickStart = async () => {
    await startTimer({
      mode: selectedMode,
      targetMinutes:
        selectedMode === 'Pomodoro'
          ? 25
          : selectedMode === 'CustomTimer'
          ? Math.min(180, Math.max(5, customMinutes))
          : 0,
      breakMinutes: selectedMode === 'Pomodoro' ? 5 : 0,
    });
  };

  const handleCompleteSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    const completed = await completeTimer({
      focusRating,
      sessionNote,
      overrideMinutes: manualNetMinutes,
    });
    if (completed) {
      setShowCompleteModal(false);
      setSessionNote('');
      setFocusRating(4);
    }
  };

  return (
    <>
      <div className="sp-focus-dock py-2 px-3 px-lg-4 sp-no-print">
        {(timerError || timerSuccess) && (
          <div className="mb-2">
            {timerError && (
              <div className="alert alert-danger py-1 px-3 mb-0 d-flex justify-content-between align-items-center small">
                <span>{timerError}</span>
                <button
                  type="button"
                  className="btn-close btn-sm"
                  aria-label="Kapat"
                  onClick={clearFeedback}
                />
              </div>
            )}
            {timerSuccess && (
              <div className="alert alert-success py-1 px-3 mb-0 d-flex justify-content-between align-items-center small">
                <span>{timerSuccess}</span>
                <button
                  type="button"
                  className="btn-close btn-sm"
                  aria-label="Kapat"
                  onClick={clearFeedback}
                />
              </div>
            )}
          </div>
        )}

        {!hasActiveSession ? (
          <div className="d-flex flex-wrap align-items-center justify-content-between gap-2">
            <div className="d-flex align-items-center gap-2">
              <span className="badge text-bg-primary">
                <i className="bi bi-stopwatch me-1" aria-hidden="true" />
                Odak Sayacı
              </span>
              <span className="small text-white-50 d-none d-md-inline">
                Sayfalar arasında gezerken oturumunuz kesintisiz devam eder.
              </span>
            </div>

            <div className="d-flex flex-wrap align-items-center gap-2">
              <select
                className="form-select form-select-sm bg-dark text-white border-secondary"
                style={{ width: 'auto' }}
                aria-label="Sayaç Modu"
                value={selectedMode}
                onChange={(e) => setSelectedMode(e.target.value as StudySessionMode)}
              >
                <option value="Pomodoro">Pomodoro (25 dk)</option>
                <option value="CustomTimer">Özel Sayaç</option>
                <option value="Stopwatch">Kronometre</option>
              </select>

              {selectedMode === 'CustomTimer' && (
                <div className="input-group input-group-sm" style={{ width: '110px' }}>
                  <input
                    type="number"
                    min={5}
                    max={180}
                    className="form-control bg-dark text-white border-secondary"
                    value={customMinutes}
                    onChange={(e) => setCustomMinutes(Number(e.target.value) || 25)}
                    aria-label="Süre (dakika)"
                  />
                  <span className="input-group-text bg-secondary text-white border-secondary">
                    dk
                  </span>
                </div>
              )}

              <button
                type="button"
                className="btn btn-sm btn-primary fw-semibold"
                disabled={isSubmitting}
                onClick={() => void handleQuickStart()}
              >
                {isSubmitting ? (
                  <>
                    <span className="spinner-border spinner-border-sm me-1" aria-hidden="true" />
                    Başlatılıyor
                  </>
                ) : (
                  <>
                    <i className="bi bi-play-fill me-1" aria-hidden="true" />
                    Başlat
                  </>
                )}
              </button>
            </div>
          </div>
        ) : (
          <div className="d-flex flex-wrap align-items-center justify-content-between gap-2">
            <div className="d-flex align-items-center gap-3">
              <div className="fs-4 fw-bold sp-timer-digits text-white">
                {formatClock(displaySeconds)}
              </div>
              <div className="small">
                <div className="d-flex align-items-center gap-2">
                  <span className={`badge ${isRunning ? 'text-bg-success' : 'text-bg-warning'}`}>
                    {isRunning ? 'Çalışıyor' : 'Duraklatıldı'}
                  </span>
                  <span className="text-white-50">{SESSION_MODE_LABELS[mode]}</span>
                </div>
                {(subjectName || topicName) && (
                  <div className="text-info small text-truncate" style={{ maxWidth: '280px' }}>
                    {subjectName}
                    {topicName ? ` • ${topicName}` : ''}
                  </div>
                )}
              </div>
            </div>

            <div className="d-flex align-items-center gap-2">
              {isRunning ? (
                <button
                  type="button"
                  className="btn btn-sm btn-outline-light"
                  onClick={pauseTimer}
                >
                  <i className="bi bi-pause-fill me-1" aria-hidden="true" />
                  Duraklat
                </button>
              ) : (
                <button
                  type="button"
                  className="btn btn-sm btn-outline-success"
                  onClick={resumeTimer}
                >
                  <i className="bi bi-play-fill me-1" aria-hidden="true" />
                  Devam Et
                </button>
              )}

              <button
                type="button"
                className="btn btn-sm btn-success fw-semibold"
                disabled={isSubmitting}
                onClick={() => setShowCompleteModal(true)}
              >
                <i className="bi bi-check2-circle me-1" aria-hidden="true" />
                Tamamla
              </button>

              <button
                type="button"
                className="btn btn-sm btn-outline-danger"
                disabled={isSubmitting}
                onClick={discardTimer}
                title="Kaydetmeden sıfırla"
              >
                <i className="bi bi-x-lg" aria-hidden="true" />
              </button>
            </div>
          </div>
        )}
      </div>

      {showCompleteModal && (
        <div
          className="modal d-block bg-dark bg-opacity-50"
          tabIndex={-1}
          role="dialog"
          aria-modal="true"
        >
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleCompleteSubmit}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Çalışma Oturumunu Tamamla</h5>
                  <button
                    type="button"
                    className="btn-close"
                    aria-label="Kapat"
                    onClick={() => setShowCompleteModal(false)}
                  />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="spNetMinutes" className="form-label fw-medium">
                      Net Çalışma Süresi (dk)
                    </label>
                    <input
                      id="spNetMinutes"
                      type="number"
                      min={1}
                      max={720}
                      required
                      className="form-control"
                      value={manualNetMinutes}
                      onChange={(e) => setManualNetMinutes(Math.max(1, Number(e.target.value) || 1))}
                    />
                    <div className="form-text">
                      Geçen süreye göre otomatik hesaplandı (1–720 dk aralığında düzenleyebilirsiniz).
                    </div>
                  </div>

                  <div className="mb-3">
                    <label className="form-label fw-medium d-block">
                      Odak Kalitesi (1–5)
                    </label>
                    <div className="btn-group w-100" role="group" aria-label="Odak Puanı">
                      {[1, 2, 3, 4, 5].map((rating) => (
                        <button
                          key={rating}
                          type="button"
                          className={`btn ${
                            focusRating === rating ? 'btn-primary' : 'btn-outline-secondary'
                          }`}
                          onClick={() => setFocusRating(rating)}
                        >
                          {rating} ★
                        </button>
                      ))}
                    </div>
                  </div>

                  <div className="mb-2">
                    <label htmlFor="spSessionNote" className="form-label fw-medium">
                      Oturum Notu (İsteğe Bağlı)
                    </label>
                    <textarea
                      id="spSessionNote"
                      rows={2}
                      className="form-control"
                      placeholder="Örn: Paragraf hız testinde 35 soru çözüldü..."
                      value={sessionNote}
                      onChange={(e) => setSessionNote(e.target.value)}
                    />
                  </div>
                </div>
                <div className="modal-footer">
                  <button
                    type="button"
                    className="btn btn-light"
                    onClick={() => setShowCompleteModal(false)}
                  >
                    Vazgeç
                  </button>
                  <button
                    type="submit"
                    className="btn btn-success fw-semibold"
                    disabled={isSubmitting}
                  >
                    {isSubmitting ? 'Kaydediliyor...' : 'Oturumu Kaydet'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
