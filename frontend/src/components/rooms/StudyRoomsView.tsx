'use client';

import React, { useCallback, useEffect, useRef, useState } from 'react';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { apiFetch } from '@/lib/apiClient';
import { getAccessToken } from '@/lib/authStorage';
import { API_BASE_URL } from '@/lib/config';
import { useAuth } from '@/context/AuthContext';
import {
  EXAM_TYPE_LABELS,
  extractErrorMessage,
  formatDateTimeTr,
  ROOM_STATUS_BADGE,
  ROOM_STATUS_LABELS,
} from '@/lib/labels';
import {
  EmptyState,
  ErrorAlert,
  LoadingState,
  SuccessAlert,
} from '@/components/common/FeedbackStates';
import { RoleGuard } from '@/components/common/RoleGuard';
import type {
  ExamType,
  RoomParticipantStatus,
  StudyRoomDto,
  StudyRoomMessageDto,
} from '@/types/api';

function formatCountdown(seconds: number): string {
  const safe = Math.max(0, seconds);
  const mins = Math.floor(safe / 60);
  const secs = safe % 60;
  return `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
}

export function StudyRoomsView() {
  const { user } = useAuth();

  const [rooms, setRooms] = useState<StudyRoomDto[]>([]);
  const [examFilter, setExamFilter] = useState<ExamType | 'ALL'>('ALL');
  const [activeRoom, setActiveRoom] = useState<StudyRoomDto | null>(null);
  const [messages, setMessages] = useState<StudyRoomMessageDto[]>([]);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isBusy, setIsBusy] = useState<boolean>(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // SignalR state
  const [hubStatus, setHubStatus] = useState<
    'disconnected' | 'connecting' | 'connected' | 'reconnecting'
  >('disconnected');
  const connectionRef = useRef<HubConnection | null>(null);
  const activeRoomIdRef = useRef<string | null>(null);

  // Room timer tick
  const [nowMs, setNowMs] = useState<number>(() => Date.now());

  // Create room modal
  const [showCreateModal, setShowCreateModal] = useState<boolean>(false);
  const [newName, setNewName] = useState<string>('');
  const [newDesc, setNewDesc] = useState<string>('');
  const [newExam, setNewExam] = useState<ExamType>('Yks');
  const [newIsPrivate, setNewIsPrivate] = useState<boolean>(false);
  const [newCapacity, setNewCapacity] = useState<number>(10);
  const [newPomodoro, setNewPomodoro] = useState<number>(25);
  const [newBreak, setNewBreak] = useState<number>(5);

  // Join modal
  const [joinTargetRoom, setJoinTargetRoom] = useState<StudyRoomDto | null>(null);
  const [joinCode, setJoinCode] = useState<string>('');
  const [joinSubject, setJoinSubject] = useState<string>('');

  // Active room controls
  const [myStatus, setMyStatus] = useState<RoomParticipantStatus>('Studying');
  const [mySubject, setMySubject] = useState<string>('');
  const [chatText, setChatText] = useState<string>('');
  const messagesEndRef = useRef<HTMLDivElement | null>(null);

  const loadRooms = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const q = examFilter === 'ALL' ? '' : `?examType=${examFilter}`;
      const list = await apiFetch<StudyRoomDto[]>(`/api/rooms${q}`);
      setRooms(list);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [examFilter]);

  useEffect(() => {
    if (user && (user.role === 'Student' || user.role === 'Coach')) {
      void loadRooms();
    }
  }, [user, loadRooms]);

  useEffect(() => {
    if (!activeRoom?.timerStartedAtUtc) {
      return;
    }
    const id = window.setInterval(() => setNowMs(Date.now()), 1000);
    return () => window.clearInterval(id);
  }, [activeRoom?.timerStartedAtUtc]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages.length]);

  const disconnectSignalR = useCallback(async (roomIdToLeave?: string) => {
    const conn = connectionRef.current;
    connectionRef.current = null;
    if (!conn) {
      setHubStatus('disconnected');
      return;
    }
    try {
      if (
        roomIdToLeave &&
        conn.state === HubConnectionState.Connected
      ) {
        await conn.invoke('LeaveRoomGroupAsync', roomIdToLeave);
      }
      await conn.stop();
    } catch {
      // Ignore cleanup errors during disconnect
    } finally {
      setHubStatus('disconnected');
    }
  }, []);

  const connectSignalR = useCallback(
    async (roomId: string) => {
      await disconnectSignalR(activeRoomIdRef.current ?? undefined);

      setHubStatus('connecting');
      const connection = new HubConnectionBuilder()
        .withUrl(`${API_BASE_URL}/hubs/study-rooms`, {
          accessTokenFactory: () => getAccessToken() ?? '',
        })
        .withAutomaticReconnect()
        .configureLogging(LogLevel.Warning)
        .build();

      connection.on('RoomUpdated', (updated: StudyRoomDto) => {
        if (updated.id === activeRoomIdRef.current) {
          setActiveRoom(updated);
          setNowMs(Date.now());
        }
        setRooms((prev) =>
          prev.map((r) => (r.id === updated.id ? updated : r))
        );
      });

      connection.on('RoomMessageReceived', (msg: StudyRoomMessageDto) => {
        if (msg.studyRoomId !== activeRoomIdRef.current) {
          return;
        }
        setMessages((prev) =>
          prev.some((m) => m.id === msg.id) ? prev : [...prev, msg]
        );
      });

      connection.onreconnecting(() => setHubStatus('reconnecting'));
      connection.onreconnected(async () => {
        setHubStatus('connected');
        if (activeRoomIdRef.current) {
          try {
            await connection.invoke('JoinRoomGroupAsync', activeRoomIdRef.current);
          } catch {
            // Re-join failed silently; user can reload room
          }
        }
      });
      connection.onclose(() => setHubStatus('disconnected'));

      connectionRef.current = connection;
      activeRoomIdRef.current = roomId;

      try {
        await connection.start();
        await connection.invoke('JoinRoomGroupAsync', roomId);
        setHubStatus('connected');
      } catch (err) {
        setHubStatus('disconnected');
        setError(
          `Canlı oda bağlantısı kurulamadı: ${extractErrorMessage(err)}`
        );
      }
    },
    [disconnectSignalR]
  );

  useEffect(() => {
    return () => {
      void disconnectSignalR(activeRoomIdRef.current ?? undefined);
      activeRoomIdRef.current = null;
    };
  }, [disconnectSignalR]);

  const enterRoomSession = useCallback(
    async (room: StudyRoomDto) => {
      setActiveRoom(room);
      const me = room.participants.find((p) => p.userId === user?.userId);
      if (me) {
        setMyStatus(me.status);
        setMySubject(me.currentSubjectName ?? '');
      }
      try {
        const recent = await apiFetch<StudyRoomMessageDto[]>(
          `/api/rooms/${room.id}/messages`
        );
        setMessages(recent);
      } catch (err) {
        setError(extractErrorMessage(err));
      }
      await connectSignalR(room.id);
    },
    [connectSignalR, user?.userId]
  );

  const handleCreateRoom = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newName.trim()) {
      setError('Oda adı zorunludur.');
      return;
    }
    setIsBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const created = await apiFetch<StudyRoomDto>('/api/rooms', {
        method: 'POST',
        body: JSON.stringify({
          name: newName.trim(),
          description: newDesc.trim() ? newDesc.trim() : null,
          examType: newExam,
          isPrivate: newIsPrivate,
          maxCapacity: newCapacity,
          pomodoroMinutes: newPomodoro,
          breakMinutes: newBreak,
        }),
      });
      setShowCreateModal(false);
      setNewName('');
      setNewDesc('');
      setSuccess(`"${created.name}" odası oluşturuldu.`);
      await loadRooms();
      await enterRoomSession(created);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleJoinRoom = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!joinTargetRoom) {
      return;
    }
    setIsBusy(true);
    setError(null);
    try {
      const joined = await apiFetch<StudyRoomDto>(
        `/api/rooms/${joinTargetRoom.id}/join`,
        {
          method: 'POST',
          body: JSON.stringify({
            accessCode: joinTargetRoom.isPrivate ? joinCode.trim() : null,
            currentSubjectName: joinSubject.trim() ? joinSubject.trim() : null,
          }),
        }
      );
      setJoinTargetRoom(null);
      setJoinCode('');
      setJoinSubject('');
      await enterRoomSession(joined);
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleLeaveRoom = async () => {
    if (!activeRoom) {
      return;
    }
    const leavingId = activeRoom.id;
    setIsBusy(true);
    setError(null);
    try {
      await disconnectSignalR(leavingId);
      activeRoomIdRef.current = null;
      await apiFetch<void>(`/api/rooms/${leavingId}/leave`, {
        method: 'POST',
      });
      setActiveRoom(null);
      setMessages([]);
      await loadRooms();
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleUpdateStatus = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeRoom) {
      return;
    }
    setIsBusy(true);
    setError(null);
    try {
      await apiFetch<void>(`/api/rooms/${activeRoom.id}/status`, {
        method: 'PUT',
        body: JSON.stringify({
          status: myStatus,
          currentSubjectName: mySubject.trim() ? mySubject.trim() : null,
        }),
      });
      setSuccess('Oda durumunuz güncellendi.');
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleControlTimer = async (start: boolean, isBreakPhase: boolean) => {
    if (!activeRoom) {
      return;
    }
    setIsBusy(true);
    setError(null);
    try {
      const updated = await apiFetch<StudyRoomDto>(
        `/api/rooms/${activeRoom.id}/timer`,
        {
          method: 'POST',
          body: JSON.stringify({ start, isBreakPhase }),
        }
      );
      setActiveRoom(updated);
      setNowMs(Date.now());
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleSendMessage = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!activeRoom || !chatText.trim()) {
      return;
    }
    const content = chatText.trim();
    setChatText('');
    setError(null);
    try {
      const sent = await apiFetch<StudyRoomMessageDto>(
        `/api/rooms/${activeRoom.id}/messages`,
        {
          method: 'POST',
          body: JSON.stringify({ content }),
        }
      );
      setMessages((prev) =>
        prev.some((m) => m.id === sent.id) ? prev : [...prev, sent]
      );
    } catch (err) {
      setChatText(content);
      setError(extractErrorMessage(err));
    }
  };

  const getRoomRemainingSeconds = (room: StudyRoomDto): number => {
    const phaseTotal =
      (room.isBreakPhase ? room.breakMinutes : room.pomodoroMinutes) * 60;
    if (!room.timerStartedAtUtc) {
      return phaseTotal;
    }
    const startedMs = new Date(room.timerStartedAtUtc).getTime();
    const elapsed = Math.max(0, Math.floor((nowMs - startedMs) / 1000));
    return Math.max(0, phaseTotal - elapsed);
  };

  return (
    <RoleGuard allowedRoles={['Student', 'Coach']}>
      <div className="d-flex flex-wrap align-items-center justify-content-between gap-3 mb-4">
        <div>
          <h1 className="h3 fw-bold mb-1">Canlı Çalışma Odaları</h1>
          <p className="text-secondary mb-0">
            SignalR ile anlık senkronize Pomodoro odalarına katıl, diğer
            öğrencilerle birlikte odaklan.
          </p>
        </div>

        {!activeRoom && (
          <div className="d-flex flex-wrap gap-2">
            <div className="btn-group" role="group">
              {(['ALL', 'Yks', 'Kpss'] as const).map((ex) => (
                <button
                  key={ex}
                  type="button"
                  className={`btn btn-sm ${
                    examFilter === ex ? 'btn-primary' : 'btn-outline-secondary'
                  }`}
                  onClick={() => setExamFilter(ex)}
                >
                  {ex === 'ALL' ? 'Tümü' : EXAM_TYPE_LABELS[ex]}
                </button>
              ))}
            </div>
            <button
              type="button"
              className="btn btn-primary btn-sm fw-semibold"
              onClick={() => setShowCreateModal(true)}
            >
              <i className="bi bi-plus-lg me-1" aria-hidden="true" />
              Yeni Oda Aç
            </button>
          </div>
        )}
      </div>

      {error && <ErrorAlert message={error} onDismiss={() => setError(null)} />}
      {success && (
        <SuccessAlert message={success} onDismiss={() => setSuccess(null)} />
      )}

      {activeRoom ? (
        <div className="row g-4">
          <div className="col-lg-7">
            <div className="sp-card p-4 mb-4">
              <div className="d-flex flex-wrap justify-content-between align-items-start gap-3 pb-3 mb-3 border-bottom">
                <div>
                  <div className="d-flex flex-wrap align-items-center gap-2 mb-1">
                    <h2 className="h4 fw-bold mb-0">{activeRoom.name}</h2>
                    <span className="badge text-bg-light border text-secondary">
                      {EXAM_TYPE_LABELS[activeRoom.examType]}
                    </span>
                    <span
                      className={`badge ${
                        hubStatus === 'connected'
                          ? 'text-bg-success'
                          : hubStatus === 'reconnecting' ||
                            hubStatus === 'connecting'
                          ? 'text-bg-warning'
                          : 'text-bg-secondary'
                      }`}
                    >
                      {hubStatus === 'connected'
                        ? 'Canlı Bağlı'
                        : hubStatus === 'reconnecting'
                        ? 'Yeniden Bağlanıyor'
                        : hubStatus === 'connecting'
                        ? 'Bağlanıyor'
                        : 'Bağlantı Yok'}
                    </span>
                  </div>
                  <p className="text-secondary small mb-0">
                    Kurucu: {activeRoom.hostName}
                    {activeRoom.description ? ` • ${activeRoom.description}` : ''}
                  </p>
                  {activeRoom.isPrivate && activeRoom.accessCode && (
                    <div className="mt-2">
                      <span className="badge text-bg-dark">
                        Özel Erişim Kodu: {activeRoom.accessCode}
                      </span>
                    </div>
                  )}
                </div>

                <button
                  type="button"
                  className="btn btn-outline-danger btn-sm"
                  disabled={isBusy}
                  onClick={() => void handleLeaveRoom()}
                >
                  <i className="bi bi-door-closed me-1" aria-hidden="true" />
                  Odadan Ayrıl
                </button>
              </div>

              <div className="text-center py-4 rounded-4 bg-light border mb-4">
                <span
                  className={`badge mb-2 ${
                    activeRoom.isBreakPhase ? 'text-bg-warning' : 'text-bg-primary'
                  }`}
                >
                  {activeRoom.isBreakPhase
                    ? `Mola Fazı (${activeRoom.breakMinutes} dk)`
                    : `Odak Fazı (${activeRoom.pomodoroMinutes} dk)`}
                </span>
                <div className="display-3 fw-bold sp-timer-digits">
                  {formatCountdown(getRoomRemainingSeconds(activeRoom))}
                </div>
                <div className="small text-secondary mt-1">
                  {activeRoom.timerStartedAtUtc
                    ? 'Ortak sayaç çalışıyor'
                    : 'Kurucunun sayacı başlatması bekleniyor'}
                </div>

                {activeRoom.hostUserId === user?.userId && (
                  <div className="d-flex flex-wrap justify-content-center gap-2 mt-3">
                    <button
                      type="button"
                      className="btn btn-sm btn-primary"
                      disabled={isBusy}
                      onClick={() => void handleControlTimer(true, false)}
                    >
                      <i className="bi bi-play-fill me-1" aria-hidden="true" />
                      Odak Başlat
                    </button>
                    <button
                      type="button"
                      className="btn btn-sm btn-warning"
                      disabled={isBusy}
                      onClick={() => void handleControlTimer(true, true)}
                    >
                      <i className="bi bi-cup-hot me-1" aria-hidden="true" />
                      Mola Başlat
                    </button>
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-secondary"
                      disabled={isBusy}
                      onClick={() =>
                        void handleControlTimer(false, activeRoom.isBreakPhase)
                      }
                    >
                      <i className="bi bi-stop-fill me-1" aria-hidden="true" />
                      Durdur
                    </button>
                  </div>
                )}
              </div>

              <form onSubmit={handleUpdateStatus} className="row g-2 align-items-end mb-4">
                <div className="col-sm-4">
                  <label htmlFor="roomMyStatus" className="form-label small fw-medium">
                    Durumum
                  </label>
                  <select
                    id="roomMyStatus"
                    className="form-select form-select-sm"
                    value={myStatus}
                    onChange={(e) =>
                      setMyStatus(e.target.value as RoomParticipantStatus)
                    }
                  >
                    <option value="Studying">Çalışıyor</option>
                    <option value="OnBreak">Molada</option>
                    <option value="Idle">Beklemede</option>
                  </select>
                </div>
                <div className="col-sm-5">
                  <label htmlFor="roomMySubject" className="form-label small fw-medium">
                    Çalıştığım Ders
                  </label>
                  <input
                    id="roomMySubject"
                    type="text"
                    className="form-control form-control-sm"
                    placeholder="Örn: AYT Matematik"
                    value={mySubject}
                    onChange={(e) => setMySubject(e.target.value)}
                  />
                </div>
                <div className="col-sm-3">
                  <button
                    type="submit"
                    className="btn btn-sm btn-outline-primary w-100"
                    disabled={isBusy}
                  >
                    Güncelle
                  </button>
                </div>
              </form>

              <h3 className="h6 fw-bold mb-2">
                Katılımcılar ({activeRoom.participants.length} /{' '}
                {activeRoom.maxCapacity})
              </h3>
              <div className="list-group list-group-flush">
                {activeRoom.participants.map((p) => (
                  <div
                    key={p.userId}
                    className="list-group-item px-0 d-flex justify-content-between align-items-center"
                  >
                    <div>
                      <span className="fw-semibold small">{p.fullName}</span>
                      {p.userId === activeRoom.hostUserId && (
                        <span className="badge text-bg-light border text-primary ms-2">
                          Kurucu
                        </span>
                      )}
                      {p.currentSubjectName && (
                        <div className="text-secondary" style={{ fontSize: '0.78rem' }}>
                          {p.currentSubjectName}
                        </div>
                      )}
                    </div>
                    <span className={`badge ${ROOM_STATUS_BADGE[p.status]}`}>
                      {ROOM_STATUS_LABELS[p.status]}
                    </span>
                  </div>
                ))}
              </div>
            </div>
          </div>

          <div className="col-lg-5">
            <div className="sp-card p-4 d-flex flex-column" style={{ height: '540px' }}>
              <h2 className="h6 fw-bold pb-2 mb-3 border-bottom">
                <i className="bi bi-chat-dots me-2 text-primary" aria-hidden="true" />
                Oda Sohbeti
              </h2>

              <div className="flex-grow-1 overflow-auto mb-3 pe-1">
                {messages.length === 0 ? (
                  <p className="text-secondary small text-center my-5">
                    Henüz mesaj yok. Diğer katılımcılara motivasyon mesajı
                    gönderebilirsin!
                  </p>
                ) : (
                  <div className="d-flex flex-column gap-2">
                    {messages.map((msg) => {
                      const isMine = msg.userId === user?.userId;
                      return (
                        <div
                          key={msg.id}
                          className={`p-2 rounded-3 ${
                            isMine
                              ? 'bg-primary text-white align-self-end'
                              : 'bg-light border align-self-start'
                          }`}
                          style={{ maxWidth: '85%' }}
                        >
                          <div
                            className={`fw-semibold ${
                              isMine ? 'text-white-50' : 'text-secondary'
                            }`}
                            style={{ fontSize: '0.72rem' }}
                          >
                            {msg.senderName} • {formatDateTimeTr(msg.sentAtUtc)}
                          </div>
                          <div className="small">{msg.content}</div>
                        </div>
                      );
                    })}
                    <div ref={messagesEndRef} />
                  </div>
                )}
              </div>

              <form onSubmit={handleSendMessage} className="input-group">
                <input
                  type="text"
                  className="form-control"
                  placeholder="Mesaj yaz..."
                  value={chatText}
                  onChange={(e) => setChatText(e.target.value)}
                />
                <button type="submit" className="btn btn-primary">
                  <i className="bi bi-send" aria-hidden="true" />
                </button>
              </form>
            </div>
          </div>
        </div>
      ) : isLoading ? (
        <LoadingState message="Aktif çalışma odaları listeleniyor..." />
      ) : rooms.length === 0 ? (
        <EmptyState
          icon="bi-door-open"
          title="Şu anda aktif çalışma odası bulunmuyor"
          description="İlk odayı oluşturarak arkadaşlarınla aynı Pomodoro ritminde çalışmaya başlayabilirsin."
          action={
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => setShowCreateModal(true)}
            >
              Yeni Oda Aç
            </button>
          }
        />
      ) : (
        <div className="row g-3">
          {rooms.map((room) => (
            <div key={room.id} className="col-md-6 col-xl-4">
              <div className="sp-card sp-card-hover p-4 h-100 d-flex flex-column justify-content-between">
                <div>
                  <div className="d-flex justify-content-between align-items-start gap-2 mb-2">
                    <h2 className="h6 fw-bold mb-0">{room.name}</h2>
                    <span className="badge text-bg-light border text-secondary">
                      {EXAM_TYPE_LABELS[room.examType]}
                    </span>
                  </div>
                  <p className="text-secondary small mb-3">
                    {room.description || 'Ortak odaklanma odası'}
                  </p>
                  <div className="d-flex flex-wrap gap-2 mb-3">
                    <span className="badge text-bg-primary bg-opacity-10 text-primary">
                      {room.pomodoroMinutes} / {room.breakMinutes} dk
                    </span>
                    <span className="badge text-bg-light border text-secondary">
                      {room.activeParticipantCount} / {room.maxCapacity} kişi
                    </span>
                    {room.isPrivate && (
                      <span className="badge text-bg-warning">
                        <i className="bi bi-lock-fill me-1" aria-hidden="true" />
                        Özel Oda
                      </span>
                    )}
                  </div>
                </div>

                <div className="d-flex justify-content-between align-items-center pt-2 border-top">
                  <small className="text-secondary">
                    Kurucu: {room.hostName}
                  </small>
                  <button
                    type="button"
                    className="btn btn-sm btn-primary"
                    onClick={() => {
                      const alreadyInside = room.participants.some(
                        (p) => p.userId === user?.userId
                      );
                      if (alreadyInside) {
                        void enterRoomSession(room);
                      } else {
                        setJoinTargetRoom(room);
                      }
                    }}
                  >
                    Odaya Gir
                  </button>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}

      {showCreateModal && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleCreateRoom}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Yeni Çalışma Odası Aç</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setShowCreateModal(false)} />
                </div>
                <div className="modal-body">
                  <div className="mb-3">
                    <label htmlFor="roomName" className="form-label fw-medium">Oda Adı</label>
                    <input id="roomName" type="text" required className="form-control" placeholder="Örn: Sayısal Gece Kampı" value={newName} onChange={(e) => setNewName(e.target.value)} />
                  </div>
                  <div className="mb-3">
                    <label htmlFor="roomDesc" className="form-label fw-medium">Açıklama</label>
                    <input id="roomDesc" type="text" className="form-control" placeholder="Sessiz odak ve soru çözümü" value={newDesc} onChange={(e) => setNewDesc(e.target.value)} />
                  </div>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="roomExam" className="form-label fw-medium">Sınav Türü</label>
                      <select id="roomExam" className="form-select" value={newExam} onChange={(e) => setNewExam(e.target.value as ExamType)}>
                        <option value="Yks">YKS</option>
                        <option value="Kpss">KPSS</option>
                      </select>
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="roomCap" className="form-label fw-medium">Kapasite</label>
                      <input id="roomCap" type="number" min={2} max={50} className="form-control" value={newCapacity} onChange={(e) => setNewCapacity(Number(e.target.value) || 10)} />
                    </div>
                  </div>
                  <div className="row g-3 mb-3">
                    <div className="col-sm-6">
                      <label htmlFor="roomPom" className="form-label fw-medium">Pomodoro (dk)</label>
                      <input id="roomPom" type="number" min={10} max={120} className="form-control" value={newPomodoro} onChange={(e) => setNewPomodoro(Number(e.target.value) || 25)} />
                    </div>
                    <div className="col-sm-6">
                      <label htmlFor="roomBrk" className="form-label fw-medium">Mola (dk)</label>
                      <input id="roomBrk" type="number" min={2} max={30} className="form-control" value={newBreak} onChange={(e) => setNewBreak(Number(e.target.value) || 5)} />
                    </div>
                  </div>
                  <div className="form-check">
                    <input id="roomPrivate" type="checkbox" className="form-check-input" checked={newIsPrivate} onChange={(e) => setNewIsPrivate(e.target.checked)} />
                    <label htmlFor="roomPrivate" className="form-check-label">
                      Özel Oda (Erişim kodu ile katılım)
                    </label>
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setShowCreateModal(false)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isBusy}>
                    {isBusy ? 'Oluşturuluyor...' : 'Odayı Başlat'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}

      {joinTargetRoom && (
        <div className="modal d-block bg-dark bg-opacity-50" tabIndex={-1} role="dialog" aria-modal="true">
          <div className="modal-dialog modal-dialog-centered">
            <div className="modal-content rounded-4 border-0 shadow">
              <form onSubmit={handleJoinRoom}>
                <div className="modal-header">
                  <h5 className="modal-title fw-bold">Odaya Katıl — {joinTargetRoom.name}</h5>
                  <button type="button" className="btn-close" aria-label="Kapat" onClick={() => setJoinTargetRoom(null)} />
                </div>
                <div className="modal-body">
                  {joinTargetRoom.isPrivate && (
                    <div className="mb-3">
                      <label htmlFor="joinRoomCode" className="form-label fw-medium">
                        Özel Oda Erişim Kodu
                      </label>
                      <input
                        id="joinRoomCode"
                        type="text"
                        required
                        className="form-control text-uppercase"
                        placeholder="Örn: AB12CD"
                        value={joinCode}
                        onChange={(e) => setJoinCode(e.target.value)}
                      />
                    </div>
                  )}
                  <div>
                    <label htmlFor="joinRoomSub" className="form-label fw-medium">
                      Çalışacağın Ders (Opsiyonel)
                    </label>
                    <input
                      id="joinRoomSub"
                      type="text"
                      className="form-control"
                      placeholder="Örn: TYT Paragraf"
                      value={joinSubject}
                      onChange={(e) => setJoinSubject(e.target.value)}
                    />
                  </div>
                </div>
                <div className="modal-footer">
                  <button type="button" className="btn btn-light" onClick={() => setJoinTargetRoom(null)}>Vazgeç</button>
                  <button type="submit" className="btn btn-primary" disabled={isBusy}>
                    {isBusy ? 'Katılınıyor...' : 'Katıl'}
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
