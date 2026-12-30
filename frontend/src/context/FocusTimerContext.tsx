'use client';

import React, {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from 'react';
import { apiFetch } from '@/lib/apiClient';
import { extractErrorMessage } from '@/lib/labels';
import { useAuth } from '@/context/AuthContext';
import type {
  CompleteSessionRequest,
  StartSessionRequest,
  StudySessionDto,
  StudySessionMode,
} from '@/types/api';

interface PersistedTimerState {
  userId: string;
  sessionId: string | null;
  mode: StudySessionMode;
  subjectId: string | null;
  subjectName: string | null;
  topicId: string | null;
  topicName: string | null;
  studyRoomId: string | null;
  targetMinutes: number;
  breakMinutes: number;
  isRunning: boolean;
  accumulatedSeconds: number;
  lastResumedAtMs: number | null;
}

export interface StartTimerInput {
  mode: StudySessionMode;
  subjectId?: string | null;
  subjectName?: string | null;
  topicId?: string | null;
  topicName?: string | null;
  studyRoomId?: string | null;
  targetMinutes?: number;
  breakMinutes?: number;
}

interface FocusTimerContextValue {
  sessionId: string | null;
  mode: StudySessionMode;
  subjectId: string | null;
  subjectName: string | null;
  topicId: string | null;
  topicName: string | null;
  targetMinutes: number;
  breakMinutes: number;
  isRunning: boolean;
  hasActiveSession: boolean;
  elapsedSeconds: number;
  remainingSeconds: number | null;
  isSubmitting: boolean;
  timerError: string | null;
  timerSuccess: string | null;
  completionVersion: number;
  clearFeedback: () => void;
  startTimer: (input: StartTimerInput) => Promise<boolean>;
  pauseTimer: () => void;
  resumeTimer: () => void;
  completeTimer: (options: {
    focusRating: number | null;
    sessionNote: string | null;
    overrideMinutes?: number;
    overrideBreakMinutes?: number;
  }) => Promise<StudySessionDto | null>;
  discardTimer: () => void;
}

const TIMER_STORAGE_KEY = 'studypulse.focus_timer.v1';

const DEFAULT_STATE: Omit<PersistedTimerState, 'userId'> = {
  sessionId: null,
  mode: 'Pomodoro',
  subjectId: null,
  subjectName: null,
  topicId: null,
  topicName: null,
  studyRoomId: null,
  targetMinutes: 25,
  breakMinutes: 5,
  isRunning: false,
  accumulatedSeconds: 0,
  lastResumedAtMs: null,
};

const FocusTimerContext = createContext<FocusTimerContextValue | undefined>(
  undefined
);

function loadPersistedState(userId: string): PersistedTimerState {
  if (typeof window === 'undefined') {
    return { userId, ...DEFAULT_STATE };
  }
  try {
    const raw = window.localStorage.getItem(TIMER_STORAGE_KEY);
    if (!raw) {
      return { userId, ...DEFAULT_STATE };
    }
    const parsed = JSON.parse(raw) as PersistedTimerState;
    if (!parsed || parsed.userId !== userId) {
      return { userId, ...DEFAULT_STATE };
    }
    return parsed;
  } catch {
    return { userId, ...DEFAULT_STATE };
  }
}

function savePersistedState(state: PersistedTimerState | null): void {
  if (typeof window === 'undefined') {
    return;
  }
  try {
    if (!state) {
      window.localStorage.removeItem(TIMER_STORAGE_KEY);
    } else {
      window.localStorage.setItem(TIMER_STORAGE_KEY, JSON.stringify(state));
    }
  } catch {
    // Ignore storage error
  }
}

function computeElapsedSeconds(state: PersistedTimerState, nowMs: number): number {
  if (!state.isRunning || !state.lastResumedAtMs) {
    return state.accumulatedSeconds;
  }
  const delta = Math.max(0, Math.floor((nowMs - state.lastResumedAtMs) / 1000));
  return state.accumulatedSeconds + delta;
}

export function FocusTimerProvider({ children }: { children: React.ReactNode }) {
  const { user } = useAuth();
  const [state, setState] = useState<PersistedTimerState>({
    userId: '',
    ...DEFAULT_STATE,
  });
  const [nowMs, setNowMs] = useState<number>(() => Date.now());
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
  const [timerError, setTimerError] = useState<string | null>(null);
  const [timerSuccess, setTimerSuccess] = useState<string | null>(null);
  const [completionVersion, setCompletionVersion] = useState<number>(0);

  useEffect(() => {
    if (!user?.userId) {
      setState({ userId: '', ...DEFAULT_STATE });
      return;
    }
    const loaded = loadPersistedState(user.userId);
    setState(loaded);
    setNowMs(Date.now());
  }, [user?.userId]);

  useEffect(() => {
    if (state.userId) {
      savePersistedState(state);
    }
  }, [state]);

  useEffect(() => {
    if (!state.isRunning) {
      return;
    }
    const id = window.setInterval(() => {
      setNowMs(Date.now());
    }, 1000);
    return () => window.clearInterval(id);
  }, [state.isRunning]);

  const elapsedSeconds = useMemo(
    () => computeElapsedSeconds(state, nowMs),
    [state, nowMs]
  );

  const remainingSeconds = useMemo(() => {
    if (state.mode === 'Stopwatch') {
      return null;
    }
    const totalTarget = Math.max(1, state.targetMinutes) * 60;
    return Math.max(0, totalTarget - elapsedSeconds);
  }, [state.mode, state.targetMinutes, elapsedSeconds]);

  const clearFeedback = useCallback(() => {
    setTimerError(null);
    setTimerSuccess(null);
  }, []);

  const startTimer = useCallback(
    async (input: StartTimerInput): Promise<boolean> => {
      if (!user?.userId) {
        setTimerError('Oturum başlatmak için giriş yapmalısınız.');
        return false;
      }

      setIsSubmitting(true);
      setTimerError(null);
      setTimerSuccess(null);

      const payload: StartSessionRequest = {
        subjectId: input.subjectId ?? null,
        topicId: input.topicId ?? null,
        studyRoomId: input.studyRoomId ?? null,
        mode: input.mode,
      };

      try {
        const created = await apiFetch<StudySessionDto>('/api/sessions/start', {
          method: 'POST',
          body: JSON.stringify(payload),
        });

        const defaultMinutes =
          input.mode === 'Pomodoro' ? 25 : input.mode === 'CustomTimer' ? 45 : 0;

        const nextState: PersistedTimerState = {
          userId: user.userId,
          sessionId: created.id,
          mode: input.mode,
          subjectId: input.subjectId ?? null,
          subjectName: input.subjectName ?? created.subjectName ?? null,
          topicId: input.topicId ?? null,
          topicName: input.topicName ?? created.topicName ?? null,
          studyRoomId: input.studyRoomId ?? null,
          targetMinutes: input.targetMinutes ?? defaultMinutes,
          breakMinutes: input.breakMinutes ?? (input.mode === 'Pomodoro' ? 5 : 0),
          isRunning: true,
          accumulatedSeconds: 0,
          lastResumedAtMs: Date.now(),
        };

        setNowMs(Date.now());
        setState(nextState);
        return true;
      } catch (err) {
        setTimerError(extractErrorMessage(err));
        return false;
      } finally {
        setIsSubmitting(false);
      }
    },
    [user?.userId]
  );

  const pauseTimer = useCallback(() => {
    const currentNow = Date.now();
    setState((prev) => {
      if (!prev.isRunning) {
        return prev;
      }
      const total = computeElapsedSeconds(prev, currentNow);
      return {
        ...prev,
        isRunning: false,
        accumulatedSeconds: total,
        lastResumedAtMs: null,
      };
    });
  }, []);

  const resumeTimer = useCallback(() => {
    const currentNow = Date.now();
    setNowMs(currentNow);
    setState((prev) => {
      if (!prev.sessionId || prev.isRunning) {
        return prev;
      }
      return {
        ...prev,
        isRunning: true,
        lastResumedAtMs: currentNow,
      };
    });
  }, []);

  const completeTimer = useCallback(
    async (options: {
      focusRating: number | null;
      sessionNote: string | null;
      overrideMinutes?: number;
      overrideBreakMinutes?: number;
    }): Promise<StudySessionDto | null> => {
      if (!state.sessionId) {
        setTimerError('Tamamlanacak aktif bir çalışma oturumu bulunamadı.');
        return null;
      }

      setIsSubmitting(true);
      setTimerError(null);
      setTimerSuccess(null);

      const currentElapsed = computeElapsedSeconds(state, Date.now());
      const calculatedMinutes = Math.max(1, Math.round(currentElapsed / 60));
      const netStudyMinutes = Math.min(
        720,
        Math.max(1, options.overrideMinutes ?? calculatedMinutes)
      );

      const payload: CompleteSessionRequest = {
        netStudyMinutes,
        breakMinutes: Math.max(0, options.overrideBreakMinutes ?? state.breakMinutes),
        focusRating: options.focusRating,
        sessionNote: options.sessionNote?.trim() ? options.sessionNote.trim() : null,
      };

      try {
        const completed = await apiFetch<StudySessionDto>(
          `/api/sessions/${state.sessionId}/complete`,
          {
            method: 'POST',
            body: JSON.stringify(payload),
          }
        );

        const resetState: PersistedTimerState = {
          userId: state.userId,
          ...DEFAULT_STATE,
        };
        setState(resetState);
        setTimerSuccess(
          `${completed.netStudyMinutes} dakikalık çalışma oturumu kaydedildi!`
        );
        setCompletionVersion((v) => v + 1);
        return completed;
      } catch (err) {
        setTimerError(extractErrorMessage(err));
        return null;
      } finally {
        setIsSubmitting(false);
      }
    },
    [state]
  );

  const discardTimer = useCallback(() => {
    setTimerError(null);
    setTimerSuccess(null);
    setState((prev) => ({
      userId: prev.userId,
      ...DEFAULT_STATE,
    }));
  }, []);

  const value = useMemo<FocusTimerContextValue>(
    () => ({
      sessionId: state.sessionId,
      mode: state.mode,
      subjectId: state.subjectId,
      subjectName: state.subjectName,
      topicId: state.topicId,
      topicName: state.topicName,
      targetMinutes: state.targetMinutes,
      breakMinutes: state.breakMinutes,
      isRunning: state.isRunning,
      hasActiveSession: Boolean(state.sessionId),
      elapsedSeconds,
      remainingSeconds,
      isSubmitting,
      timerError,
      timerSuccess,
      completionVersion,
      clearFeedback,
      startTimer,
      pauseTimer,
      resumeTimer,
      completeTimer,
      discardTimer,
    }),
    [
      state,
      elapsedSeconds,
      remainingSeconds,
      isSubmitting,
      timerError,
      timerSuccess,
      completionVersion,
      clearFeedback,
      startTimer,
      pauseTimer,
      resumeTimer,
      completeTimer,
      discardTimer,
    ]
  );

  return (
    <FocusTimerContext.Provider value={value}>
      {children}
    </FocusTimerContext.Provider>
  );
}

export function useFocusTimer(): FocusTimerContextValue {
  const ctx = useContext(FocusTimerContext);
  if (!ctx) {
    throw new Error('useFocusTimer yalnızca FocusTimerProvider içinde kullanılabilir.');
  }
  return ctx;
}
