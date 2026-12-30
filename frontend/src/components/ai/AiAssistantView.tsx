'use client';

import React, { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '@/lib/apiClient';
import { useAuth } from '@/context/AuthContext';
import { extractErrorMessage, toDateOnlyInput } from '@/lib/labels';
import {
  ErrorAlert,
  LoadingState,
  SafeMarkdown,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  AiStudyPlanSuggestionResponse,
  AiSummaryResponse,
  CurrentSubscriptionDto,
  FlashcardDeckDto,
  FlashcardDto,
  StudentDashboardAnalyticsDto,
  StudyPlanItemDto,
} from '@/types/api';

export function AiAssistantView() {
  const { user } = useAuth();

  const [subscription, setSubscription] =
    useState<CurrentSubscriptionDto | null>(null);
  const [decks, setDecks] = useState<FlashcardDeckDto[]>([]);
  const [targetDeckId, setTargetDeckId] = useState<string>('');
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Summarize Note State
  const [noteTitle, setNoteTitle] = useState<string>('');
  const [noteContent, setNoteContent] = useState<string>('');
  const [isSummarizing, setIsSummarizing] = useState<boolean>(false);
  const [summaryResult, setSummaryResult] = useState<AiSummaryResponse | null>(
    null
  );

  // Plan Suggestion State
  const [dailyMinutes, setDailyMinutes] = useState<number>(180);
  const [weakTopicInput, setWeakTopicInput] = useState<string>('');
  const [weakTopics, setWeakTopics] = useState<string[]>([]);
  const [isPlanning, setIsPlanning] = useState<boolean>(false);
  const [planResult, setPlanResult] =
    useState<AiStudyPlanSuggestionResponse | null>(null);

  const loadContext = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const [sub, deckList, dash] = await Promise.all([
        apiFetch<CurrentSubscriptionDto>('/api/billing/me'),
        apiFetch<FlashcardDeckDto[]>('/api/flashcards/decks'),
        apiFetch<StudentDashboardAnalyticsDto>('/api/analytics/dashboard'),
      ]);
      setSubscription(sub);
      setDecks(deckList);
      if (deckList.length > 0) {
        setTargetDeckId((prev) => prev || deckList[0].id);
      }
      if (dash.weakTopics.length > 0) {
        setWeakTopics(dash.weakTopics.map((w) => w.topicName));
      }
      if (dash.dailyGoalMinutes >= 30) {
        setDailyMinutes(Math.min(720, dash.dailyGoalMinutes));
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadContext();
    }
  }, [user?.role, loadContext]);

  const handleSummarize = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!noteContent.trim()) {
      setError('Özetlenecek not içeriği boş olamaz.');
      return;
    }
    setIsSummarizing(true);
    setError(null);
    setSuccess(null);
    try {
      const res = await apiFetch<AiSummaryResponse>('/api/ai/summarize-note', {
        method: 'POST',
        body: JSON.stringify({
          title: noteTitle.trim() || 'Çalışma Notu',
          content: noteContent.trim(),
        }),
      });
      setSummaryResult(res);
      setSubscription((prev) =>
        prev ? { ...prev, todayAiUsed: prev.todayAiUsed + 1 } : prev
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSummarizing(false);
    }
  };

  const handleSaveCardToDeck = async (frontText: string, backText: string) => {
    if (!targetDeckId) {
      setError('Önce Bilgi Kartları sayfasından bir deste oluşturun.');
      return;
    }
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<FlashcardDto>(
        `/api/flashcards/decks/${targetDeckId}/cards`,
        {
          method: 'POST',
          body: JSON.stringify({ frontText, backText }),
        }
      );
      setSuccess('Önerilen kart seçili desteye eklendi!');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  const handleAddWeakTopic = () => {
    const trimmed = weakTopicInput.trim();
    if (!trimmed) {
      return;
    }
    if (!weakTopics.includes(trimmed)) {
      setWeakTopics((prev) => [...prev, trimmed]);
    }
    setWeakTopicInput('');
  };

  const handleSuggestPlan = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsPlanning(true);
    setError(null);
    setSuccess(null);
    try {
      const res = await apiFetch<AiStudyPlanSuggestionResponse>(
        '/api/ai/suggest-plan',
        {
          method: 'POST',
          body: JSON.stringify({
            dailyMinutes,
            weakTopicNames: weakTopics,
          }),
        }
      );
      setPlanResult(res);
      setSubscription((prev) =>
        prev ? { ...prev, todayAiUsed: prev.todayAiUsed + 1 } : prev
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsPlanning(false);
    }
  };

  const handleAddSuggestedBlockToPlan = async (
    topicName: string,
    minutes: number
  ) => {
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<StudyPlanItemDto>('/api/planner', {
        method: 'POST',
        body: JSON.stringify({
          subjectId: null,
          topicId: null,
          title: `[AI Öneri] ${topicName}`,
          plannedDate: toDateOnlyInput(new Date()),
          plannedStartTime: null,
          plannedMinutes: Math.min(720, Math.max(5, minutes)),
        }),
      });
      setSuccess(`"${topicName}" bugünkü çalışma planına eklendi.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">AI Çalışma Asistanı</h1>
          <p className="text-secondary mb-0">
            Ders notlarını özetleyip bilgi kartı üret veya zayıf konularına göre
            günlük blok planı iste.
          </p>
        </div>

        {subscription && (
          <div className="sp-card px-3 py-2 d-flex align-items-center gap-2">
            <i className="bi bi-stars text-primary" aria-hidden="true" />
            <span className="small fw-medium">
              Günlük AI Kullanımı:{' '}
              <strong>
                {subscription.todayAiUsed} / {subscription.dailyAiLimit}
              </strong>
            </span>
          </div>
        )}
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoading ? (
        <LoadingState message="AI asistan hazırlanıyor..." />
      ) : (
        <div className="row g-4">
          <div className="col-lg-6">
            <div className="sp-card p-4 h-100">
              <h2 className="h5 fw-bold mb-3">
                <i className="bi bi-magic text-primary me-2" aria-hidden="true" />
                Not Özetleyici & Kart Üretici
              </h2>
              <form onSubmit={handleSummarize} className="mb-4">
                <div className="mb-3">
                  <label htmlFor="aiNoteTitle" className="form-label small fw-medium">
                    Konu / Not Başlığı
                  </label>
                  <input
                    id="aiNoteTitle"
                    type="text"
                    className="form-control"
                    placeholder="Örn: Hücre Zarından Madde Geçişleri"
                    value={noteTitle}
                    onChange={(e) => setNoteTitle(e.target.value)}
                  />
                </div>
                <div className="mb-3">
                  <label htmlFor="aiNoteContent" className="form-label small fw-medium">
                    Not İçeriği
                  </label>
                  <textarea
                    id="aiNoteContent"
                    rows={5}
                    required
                    className="form-control"
                    placeholder="Özetlemek istediğiniz ders notunu buraya yapıştırın..."
                    value={noteContent}
                    onChange={(e) => setNoteContent(e.target.value)}
                  />
                </div>
                <button
                  type="submit"
                  className="btn btn-primary w-100 fw-semibold"
                  disabled={isSummarizing}
                >
                  {isSummarizing
                    ? 'Özet ve Kartlar Üretiliyor...'
                    : 'Özet Çıkar ve Bilgi Kartı Öner'}
                </button>
              </form>

              {summaryResult && (
                <div className="border-top pt-3">
                  <div className="p-3 rounded-3 bg-light mb-3">
                    <SafeMarkdown content={summaryResult.summaryMarkdown} />
                  </div>

                  {summaryResult.suggestedFlashcards.length > 0 && (
                    <div>
                      <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-2">
                        <span className="fw-semibold small">
                          Önerilen Bilgi Kartları
                        </span>
                        {decks.length > 0 && (
                          <select
                            className="form-select form-select-sm"
                            style={{ width: 'auto' }}
                            aria-label="Hedef deste"
                            value={targetDeckId}
                            onChange={(e) => setTargetDeckId(e.target.value)}
                          >
                            {decks.map((d) => (
                              <option key={d.id} value={d.id}>
                                Deste: {d.title}
                              </option>
                            ))}
                          </select>
                        )}
                      </div>

                      <div className="d-flex flex-column gap-2">
                        {summaryResult.suggestedFlashcards.map((card, idx) => (
                          <div key={idx} className="p-3 rounded-3 border bg-white">
                            <div className="fw-semibold small mb-1">
                              {card.frontText}
                            </div>
                            <div className="text-secondary small mb-2">
                              {card.backText}
                            </div>
                            <button
                              type="button"
                              className="btn btn-sm btn-outline-primary"
                              disabled={decks.length === 0}
                              onClick={() =>
                                void handleSaveCardToDeck(
                                  card.frontText,
                                  card.backText
                                )
                              }
                            >
                              <i className="bi bi-plus-circle me-1" aria-hidden="true" />
                              Desteye Kaydet
                            </button>
                          </div>
                        ))}
                      </div>
                    </div>
                  )}
                </div>
              )}
            </div>
          </div>

          <div className="col-lg-6">
            <div className="sp-card p-4 h-100">
              <h2 className="h5 fw-bold mb-3">
                <i className="bi bi-calendar2-check text-success me-2" aria-hidden="true" />
                Kişisel Çalışma Planı Önerisi
              </h2>
              <form onSubmit={handleSuggestPlan} className="mb-4">
                <div className="mb-3">
                  <label htmlFor="aiDailyMin" className="form-label small fw-medium">
                    Günlük Çalışma Süresi (30–720 dk)
                  </label>
                  <input
                    id="aiDailyMin"
                    type="number"
                    min={30}
                    max={720}
                    required
                    className="form-control"
                    value={dailyMinutes}
                    onChange={(e) =>
                      setDailyMinutes(
                        Math.min(720, Math.max(30, Number(e.target.value) || 60))
                      )
                    }
                  />
                </div>

                <div className="mb-3">
                  <label htmlFor="aiWeakAdd" className="form-label small fw-medium">
                    Öncelikli / Zayıf Konular
                  </label>
                  <div className="input-group mb-2">
                    <input
                      id="aiWeakAdd"
                      type="text"
                      className="form-control"
                      placeholder="Örn: Trigonometri"
                      value={weakTopicInput}
                      onChange={(e) => setWeakTopicInput(e.target.value)}
                      onKeyDown={(e) => {
                        if (e.key === 'Enter') {
                          e.preventDefault();
                          handleAddWeakTopic();
                        }
                      }}
                    />
                    <button
                      type="button"
                      className="btn btn-outline-secondary"
                      onClick={handleAddWeakTopic}
                    >
                      Ekle
                    </button>
                  </div>

                  <div className="d-flex flex-wrap gap-1">
                    {weakTopics.map((topic) => (
                      <span
                        key={topic}
                        className="badge rounded-pill text-bg-light border text-dark d-inline-flex align-items-center gap-1 px-2 py-1"
                      >
                        {topic}
                        <button
                          type="button"
                          className="btn-close"
                          style={{ fontSize: '0.55rem' }}
                          aria-label={`${topic} konusunu kaldır`}
                          onClick={() =>
                            setWeakTopics((prev) =>
                              prev.filter((t) => t !== topic)
                            )
                          }
                        />
                      </span>
                    ))}
                  </div>
                </div>

                <button
                  type="submit"
                  className="btn btn-success w-100 fw-semibold"
                  disabled={isPlanning}
                >
                  {isPlanning ? 'Plan Oluşturuluyor...' : 'Plan Önerisi Oluştur'}
                </button>
              </form>

              {planResult && (
                <div className="border-top pt-3">
                  <div className="alert alert-info small mb-3">
                    {planResult.strategyNote}
                  </div>
                  <div className="d-flex flex-column gap-2">
                    {planResult.blocks.map((block, idx) => (
                      <div key={idx} className="p-3 rounded-3 border bg-light">
                        <div className="d-flex justify-content-between align-items-center mb-1">
                          <span className="fw-bold small">{block.topicName}</span>
                          <span className="badge text-bg-primary">
                            {block.recommendedMinutes} dk
                          </span>
                        </div>
                        <p className="text-secondary small mb-2">
                          {block.focusTip}
                        </p>
                        <button
                          type="button"
                          className="btn btn-sm btn-outline-primary"
                          onClick={() =>
                            void handleAddSuggestedBlockToPlan(
                              block.topicName,
                              block.recommendedMinutes
                            )
                          }
                        >
                          <i className="bi bi-calendar-plus me-1" aria-hidden="true" />
                          Bugünün Planına Ekle
                        </button>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </RoleGuard>
  );
}
