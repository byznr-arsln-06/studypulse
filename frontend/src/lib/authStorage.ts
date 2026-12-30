import type { AuthResponse, UserRole } from '@/types/api';

export interface StoredUser {
  userId: string;
  fullName: string;
  email: string;
  role: UserRole;
  expiresAtUtc: string;
  inviteCode: string | null;
}

export interface AuthSession {
  accessToken: string;
  refreshToken: string;
  user: StoredUser;
}

const STORAGE_KEY = 'studypulse.auth.session.v1';

type AuthListener = (session: AuthSession | null) => void;
const listeners = new Set<AuthListener>();

export function subscribeAuthChange(listener: AuthListener): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

function notifyListeners(session: AuthSession | null): void {
  for (const listener of listeners) {
    listener(session);
  }
}

export function getAuthSession(): AuthSession | null {
  if (typeof window === 'undefined') {
    return null;
  }

  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }
    const parsed = JSON.parse(raw) as AuthSession;
    if (!parsed?.accessToken || !parsed?.refreshToken || !parsed?.user?.userId) {
      return null;
    }
    return parsed;
  } catch {
    return null;
  }
}

export function getAccessToken(): string | null {
  return getAuthSession()?.accessToken ?? null;
}

export function getRefreshToken(): string | null {
  return getAuthSession()?.refreshToken ?? null;
}

export function setAuthSessionFromResponse(response: AuthResponse): AuthSession {
  const session: AuthSession = {
    accessToken: response.accessToken,
    refreshToken: response.refreshToken,
    user: {
      userId: response.userId,
      fullName: response.fullName,
      email: response.email,
      role: response.role,
      expiresAtUtc: response.expiresAtUtc,
      inviteCode: response.inviteCode,
    },
  };

  if (typeof window !== 'undefined') {
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    } catch {
      // Storage quota or privacy mode fallback
    }
  }

  notifyListeners(session);
  return session;
}

export function updateStoredUser(partial: Partial<StoredUser>): void {
  const current = getAuthSession();
  if (!current) {
    return;
  }
  const updated: AuthSession = {
    ...current,
    user: {
      ...current.user,
      ...partial,
    },
  };

  if (typeof window !== 'undefined') {
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(updated));
    } catch {
      // Ignore storage write failure
    }
  }

  notifyListeners(updated);
}

export function clearAuthSession(): void {
  if (typeof window !== 'undefined') {
    try {
      window.localStorage.removeItem(STORAGE_KEY);
    } catch {
      // Ignore storage remove failure
    }
  }
  notifyListeners(null);
}
