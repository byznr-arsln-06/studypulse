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
import type {
  FlashcardDeckDto,
  FlashcardDto,
  SubjectDto,
} from '@/types/api';

const SM2_RATINGS: { quality: number; label: string; variant: string }[] = [
  { quality: 0, label: '0 • Hiç', variant: 'btn-outline-danger' },
  { quality: 1, label: '1 • Zor', variant: 'btn-outline-danger' },
  { quality: 2, label: '2 • Hatırladım gibi', variant: 'btn-outline-warning' },
  { quality: 3, label: '3 • Orta', variant: 'btn-outline-primary' },
  { quality: 4, label: '4 • İyi', variant: 'btn-outline-success' },
  { quality: 5, label: '5 • Çok Kolay', variant: 'btn-success' },
];

export function FlashcardsView() {
  const { user } = useAuth();

  const [decks, setDecks] = useState<FlashcardDeckDto[]>([]);
  const [subjects, setSubjects] = useState<SubjectDto[]>([]);
  const [selectedDeckId, setSelectedDeckId] = useState<string | null>(null);
  const [cards, setCards] = useState<FlashcardDto[]>([]);
  const [dueOnly, setDueOnly] = useState<boolean>(true);
  const [reviewIndex, setReviewIndex] = useState<number>(0);
  const [isFlipped, setIsFlipped] = useState<boolean>(false);

  const [isLoadingDecks, setIsLoadingDecks] = useState<boolean>(true);
  const [isLoadingCards, setIsLoadingCards] = useState<boolean>(false);
  const [isSaving, setIsSaving] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Create Deck Modal
  const [showDeckModal, setShowDeckModal] = useState<boolean>(false);
  const [deckTitle, setDeckTitle] = useState<string>('');
  const [deckDesc, setDeckDesc] = useState<string>('');
  const [deckSubjectId, setDeckSubjectId] = useState<string>('');
  const [deckTopicId, setDeckTopicId] = useState<string>('');

  // Add Card Form
  const [frontText, setFrontText] = useState<string>('');
  const [backText, setBackText] = useState<string>('');

  const loadDecks = useCallback(async () => {
    setIsLoadingDecks(true);
    setError(null);
    try {
      const [deckList, subList] = await Promise.all([
        apiFetch<FlashcardDeckDto[]>('/api/flashcards/decks'),
        apiFetch<SubjectDto[]>('/api/curriculum/subjects'),
      ]);
      setDecks(deckList);
      setSubjects(subList);
      setSelectedDeckId((prev) =>
        prev && deckList.some((d) => d.id === prev)
          ? prev
          : deckList[0]?.id ?? null
      );
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoadingDecks(false);
    }
  }, []);

  const loadCards = useCallback(async (deckId: string, onlyDue: boolean) => {
    setIsLoadingCards(true);
    setError(null);
    try {
      const list = await apiFetch<FlashcardDto[]>(
        `/api/flashcards/decks/${deckId}/cards?dueOnly=${onlyDue}`
      );
      setCards(list);
      setReviewIndex(0);
      setIsFlipped(false);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoadingCards(false);
    }
  }, []);

  useEffect(() => {
    if (user?.role === 'Student') {
      void loadDecks();
    }
  }, [user?.role, loadDecks]);

  useEffect(() => {
    if (selectedDeckId) {
      void loadCards(selectedDeckId, dueOnly);
    } else {
      setCards([]);
    }
  }, [selectedDeckId, dueOnly, loadCards]);

  const selectedDeck = decks.find((d) => d.id === selectedDeckId) ?? null;
  const selectedDeckSubject = subjects.find((s) => s.id === deckSubjectId);
  const activeCard = cards[reviewIndex] ?? null;

  const handleCreateDeck = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!deckTitle.trim()) {
      setError('Deste başlığı zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<FlashcardDeckDto>('/api/flashcards/decks', {
        method: 'POST',
        body: JSON.stringify({
          subjectId: deckSubjectId || null,
          topicId: deckTopicId || null,
          title: deckTitle.trim(),
          description: deckDesc.trim() ? deckDesc.trim() : null,
        }),
      });
      setDecks((prev) => [created, ...prev]);
      setSelectedDeckId(created.id);
      setShowDeckModal(false);
      setDeckTitle('');
      setDeckDesc('');
      setSuccess(`"${created.title}" destesi oluşturuldu.`);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleAddCard = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedDeckId || !frontText.trim() || !backText.trim()) {
      setError('Kartın ön ve arka yüzü zorunludur.');
      return;
    }
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<FlashcardDto>(
        `/api/flashcards/decks/${selectedDeckId}/cards`,
        {
          method: 'POST',
          body: JSON.stringify({
            frontText: frontText.trim(),
            backText: backText.trim(),
          }),
        }
      );
      setFrontText('');
      setBackText('');
      setCards((prev) => [...prev, created]);
      setDecks((prev) =>
        prev.map((d) =>
          d.id === selectedDeckId
            ? {
                ...d,
                totalCards: d.totalCards + 1,
                dueTodayCount: d.dueTodayCount + 1,
              }
            : d
        )
      );
      setSuccess('Yeni bilgi kartı desteye eklendi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleReviewCard = async (cardId: string, quality: number) => {
    setIsSaving(true);
    setError(null);
    setSuccess(null);
    try {
      const updated = await apiFetch<FlashcardDto>(
        `/api/flashcards/cards/${cardId}/review`,
        {
          method: 'POST',
          body: JSON.stringify({ quality }),
        }
      );
      setSuccess(
        `Kart değerlendirildi. Sonraki tekrar aralığı: ${updated.intervalDays} gün.`
      );
      if (selectedDeckId) {
        await Promise.all([loadCards(selectedDeckId, dueOnly), loadDecks()]);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleDeleteCard = async (cardId: string) => {
    setError(null);
    setSuccess(null);
    try {
      await apiFetch<void>(`/api/flashcards/cards/${cardId}`, {
        method: 'DELETE',
      });
      setCards((prev) => prev.filter((c) => c.id !== cardId));
      if (selectedDeckId) {
        await loadDecks();
      }
      setSuccess('Bilgi kartı silindi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    }
  };

  return (
    <RoleGuard allowedRoles={['Student']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Bilgi Kartları (SM-2 Aralıklı Tekrar)</h1>
          <p className="text-secondary mb-0">
            Hatırlama kalitene göre kartların bir sonraki tekrar günü otomatik
            planlanır.
          </p>
        </div>
        <button
          type="button"
          className="btn btn-primary btn-sm fw-semibold"
          onClick={() => setShowDeckModal(true)}
        >
          <i className="bi bi-plus-lg me-1" aria-hidden="true" />
          Yeni Deste Oluştur
        </button>
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {isLoadingDecks ? (
        <LoadingState message="Desteler yükleniyor..." />
      ) : decks.length === 0 ? (
        <EmptyState
          icon="bi-layers"
          title="Henüz bilgi kartı desteniz yok"
          description="İlk destenizi oluşturarak formülleri, tarih notlarını ve kavramları kalıcı hale getirin."
          action={
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => setShowDeckModal(true)}
            >
              İlk Desteyi Oluştur
            </button>
          }
        />
      ) : (
        <div className="row g-4">
          <div className="col-lg-4">
            <div className="sp-card p-3 mb-4">
              <h2 className="h6 fw-bold px-2 mb-3">Destelerim ({decks.length})</h2>
              <div className="list-group list-group-flush">
                {decks.map((deck) => {
                  const isActive = deck.id === selectedDeckId;
                  return (
                    <button
                      key={deck.id}
                      type="button"
                      onClick={() => setSelectedDeckId(deck.id)}
                      className={`list-group-item list-group-item-action rounded-3 border-0 mb-1 ${
                        isActive ? 'active' : ''
                      }`}
                    >
                      <div className="d-flex justify-content-between align-items-center">
                        <span className="fw-semibold small text-truncate">
                          {deck.title}
                        </span>
                        {deck.dueTodayCount > 0 && (
                          <span
                            className={`badge rounded-pill ${
                              isActive ? 'text-bg-light text-primary' : 'text-bg-warning'
                            }`}
                          >
                            {deck.dueTodayCount} tekrar
                          </span>
                        )}
                      </div>
                      <div
                        className={`small mt-1 ${
                          isActive ? 'text-white-50' : 'text-secondary'
                        }`}
                      >
                        {deck.subjectName ?? 'Genel'} • {deck.totalCards} kart
                      </div>
                    </button>
                  );
                })}
              </div>
            </div>

            {selectedDeck && (
              <div className="sp-card p-4">
                <h2 className="h6 fw-bold mb-3">Desteye Kart Ekle</h2>
                <form onSubmit={handleAddCard}>
                  <div className="mb-3">
                    <label htmlFor="fcFront" className="form-label small fw-medium">
                      Ön Yüz (Soru / Kavram)
                    </label>
                    <textarea
                      id="fcFront"
                      rows={2}
                      required
                      className="form-control"
                      placeholder="Örn: Lozan Barış Antlaşması tarihi nedir?"
                      value={frontText}
                      onChange={(e) => setFrontText(e.target.value)}
                    />
                  </div>
                  <div className="mb-3">
                    <label htmlFor="fcBack" className="form-label small fw-medium">
                      Arka Yüz (Cevap / Açıklama)
                    </label>
                    <textarea
                      id="fcBack"
                      rows={3}
                      required
                      className="form-control"
                      placeholder="Örn: 24 Temmuz 1923"
                      value={backText}
                      onChange={(e) => setBackText(e.target.value)}
                    />
                  </div>
                  <button
                    type="submit"
                    className="btn btn-primary w-100 fw-semibold"
                    disabled={isSaving}
                  >
                    {isSaving ? 'Ekleniyor...' : 'Kart Ekle'}
                  </button>
                </form>
              </div>
            )}
          </div>

          <div className="col-lg-8">
            {selectedDeck && (
              <div className="sp-card p-4">
                <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 pb-3 mb-4 border-bottom">
                  <div>
                    <h2 className="h5 fw-bold mb-0">{selectedDeck.title}</h2>
                    {selectedDeck.description && (
                      <small className="text-secondary">{selectedDeck.description}</small>
                    )}
                  </div>
                  <div className="btn-group btn-group-sm" role="group">
                    <button
                      type="button"
                      className={`btn ${dueOnly ? 'btn-primary' : 'btn-outline-secondary'}`}
                      onClick={() => setDueOnly(true)}
                    >
                      Bugün Tekrar ({selectedDeck.dueTodayCount})
                    </button>
                    <button
                      type="button"
                      className={`btn ${!dueOnly ? 'btn-primary' : 'btn-outline-secondary'}`}
                      onClick={() => setDueOnly(false)}
                    >
                      Tüm Kartlar ({selectedDeck.totalCards})
                    </button>
                  </div>
                </div>

                {isLoadingCards ? (
                  <LoadingState message="Kartlar hazırlanıyor..." />
                ) : cards.length === 0 ? (
                  <EmptyState
                    icon="bi-check2-all"
                    title={
                      dueOnly
                        ? 'Bugün tekrar edilecek kart kalmadı!'
                        : 'Bu destede henüz kart yok'
                    }
                    description={
                      dueOnly
                        ? 'Tüm zamanı gelen kartları tamamladın. Dilersen "Tüm Kartlar" sekmesine geçebilir veya yeni kart ekleyebilirsin.'
                        : 'Soldaki formdan yeni bilgi kartları ekleyerek hemen çalışmaya başlayabilirsin.'
                    }
                  />
                ) : (
                  <>
                    {activeCard && (
                      <div className="mb-4">
                        <div className="d-flex justify-content-between align-items-center small text-secondary mb-2">
                          <span>
                            Kart {reviewIndex + 1} / {cards.length}
                          </span>
                          <span>
                            Tekrar: {activeCard.repetitionCount} • Aralık:{' '}
                            {activeCard.intervalDays} gün
                          </span>
                        </div>

                        <div
                          className="sp-card sp-flashcard-stage p-4 p-md-5 d-flex flex-column align-items-center justify-content-center text-center bg-light"
                          onClick={() => setIsFlipped((f) => !f)}
                        >
                          <span className="badge text-bg-light border text-secondary mb-3">
                            {isFlipped ? 'ARKA YÜZ (CEVAP)' : 'ÖN YÜZ (SORU)'}
                          </span>
                          <div className="fs-5 fw-semibold text-dark">
                            {isFlipped ? activeCard.backText : activeCard.frontText}
                          </div>
                          <small className="text-secondary mt-3">
                            {isFlipped
                              ? 'Aşağıdan hatırlama kaliteni seç'
                              : 'Cevabı görmek için karta tıkla'}
                          </small>
                        </div>

                        {!isFlipped ? (
                          <div className="text-center mt-3">
                            <button
                              type="button"
                              className="btn btn-primary px-4"
                              onClick={() => setIsFlipped(true)}
                            >
                              Cevabı Göster
                            </button>
                          </div>
                        ) : (
                          <div className="mt-3">
                            <div className="small text-secondary text-center mb-2">
                              Bu kartı ne kadar iyi hatırladın? (SM-2 Puanı)
                            </div>
                            <div className="row g-2">
                              {SM2_RATINGS.map((r) => (
                                <div key={r.quality} className="col-6 col-sm-4">
                                  <button
                                    type="button"
                                    className={`btn btn-sm ${r.variant} w-100`}
                                    disabled={isSaving}
                                    onClick={() =>
                                      void handleReviewCard(activeCard.id, r.quality)
                                    }
                                  >
                                    {r.label}
                                  </button>
                                </div>
                              ))}
                            </div>
                          </div>
                        )}
                      </div>
                    )}

                    <hr className="my-4" />
                    <h3 className="h6 fw-bold mb-3">Listedeki Kartlar</h3>
                    <div className="list-group list-group-flush">
                      {cards.map((c, idx) => (
                        <div
                          key={c.id}
                          className="list-group-item px-0 d-flex justify-content-between align-items-center gap-2"
                        >
                          <div
                            style={{ cursor: 'pointer' }}
                            onClick={() => {
                              setReviewIndex(idx);
                              setIsFlipped(false);
                            }}
                          >
                            <div className="fw-semibold small">{c.frontText}</div>
                            <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                              Sonraki tekrar: {formatDateTr(c.nextReviewAtUtc)} •{' '}
                              Kolaylık: {c.easeFactor}
                            </div>
                          </div>
                          <button
                            type="button"
                            className="btn btn-sm btn-outline-danger"
                            onClick={() => void handleDeleteCard(c.id)}
                          >
                            <i className="bi bi-trash" aria-hidden="true" />
                          </button>
                        </div>
                      ))}
                    </div>
                  </>
                )}
              </div>
            )}
          </div>
        </div>
      )}

      {showDeckModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleCreateDeck}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Yeni Bilgi Kartı Destesi</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowDeckModal(false)} />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="dkTitle" className="form-label fw-medium">Deste Adı</label>
                    <input id="dkTitle" type="text" required className="form-control" placeholder="Örn: AYT Kimya Organik Tepkimeler" value={deckTitle} onChange={(e) => setDeckTitle(e.target.value)} />
                  </div>
                  <div className="row g-2 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="dkSub" className="form-label fw-medium">Ders</label>
                      <select
                        id="dkSub"
                        className="form-select"
                        value={deckSubjectId}
                        onChange={(e) => {
                          setDeckSubjectId(e.target.value);
                          setDeckTopicId('');
                        }}
                      >
                        <option value="">Genel</option>
                        {subjects.map((s) => (
                          <option key={s.id} value={s.id}>{s.name}</option>
                        ))}
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="dkTop" className="form-label fw-medium">Konu</label>
                      <select
                        id="dkTop"
                        className="form-select"
                        disabled={!selectedDeckSubject}
                        value={deckTopicId}
                        onChange={(e) => setDeckTopicId(e.target.value)}
                      >
                        <option value="">Seçiniz</option>
                        {selectedDeckSubject?.topics.map((t) => (
                          <option key={t.id} value={t.id}>{t.name}</option>
                        ))}
                      </select>
                    </div>
                  </div>
                  <div>
                    <label htmlFor="dkDesc" className="form-label fw-medium">Açıklama</label>
                    <input id="dkDesc" type="text" className="form-control" placeholder="Kısa açıklama..." value={deckDesc} onChange={(e) => setDeckDesc(e.target.value)} />
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowDeckModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isSaving}>
                    {isSaving ? 'Oluşturuluyor...' : 'Oluştur'}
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
