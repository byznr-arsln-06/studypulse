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
import {
  clearAuthSession,
  getAuthSession,
  getRefreshToken,
  setAuthSessionFromResponse,
  subscribeAuthChange,
  updateStoredUser,
  type StoredUser,
} from '@/lib/authStorage';
import type { AuthResponse, LoginRequest, RegisterRequest } from '@/types/api';

interface AuthContextValue {
  user: StoredUser | null;
  isInitialized: boolean;
  isAuthenticated: boolean;
  login: (request: LoginRequest) => Promise<AuthResponse>;
  register: (request: RegisterRequest) => Promise<AuthResponse>;
  logout: () => Promise<void>;
  syncUser: (partial: Partial<StoredUser>) => void;
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<StoredUser | null>(null);
  const [isInitialized, setIsInitialized] = useState<boolean>(false);

  useEffect(() => {
    const existing = getAuthSession();
    setUser(existing?.user ?? null);
    setIsInitialized(true);

    const unsubscribe = subscribeAuthChange((session) => {
      setUser(session?.user ?? null);
    });

    return unsubscribe;
  }, []);

  const login = useCallback(async (request: LoginRequest): Promise<AuthResponse> => {
    const response = await apiFetch<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(request),
    });
    const session = setAuthSessionFromResponse(response);
    setUser(session.user);
    return response;
  }, []);

  const register = useCallback(async (request: RegisterRequest): Promise<AuthResponse> => {
    const response = await apiFetch<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(request),
    });
    const session = setAuthSessionFromResponse(response);
    setUser(session.user);
    return response;
  }, []);

  const logout = useCallback(async (): Promise<void> => {
    const refreshToken = getRefreshToken();
    try {
      if (refreshToken) {
        await apiFetch<void>('/api/auth/logout', {
          method: 'POST',
          body: JSON.stringify({ refreshToken }),
          keepalive: true,
        });
      }
    } catch {
      // Çıkış sırasında ağ veya süresi dolmuş oturum hatasını yoksay ve yerel oturumu temizle
    } finally {
      clearAuthSession();
      setUser(null);
    }
  }, []);

  const syncUser = useCallback((partial: Partial<StoredUser>) => {
    updateStoredUser(partial);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isInitialized,
      isAuthenticated: Boolean(user),
      login,
      register,
      logout,
      syncUser,
    }),
    [user, isInitialized, login, register, logout, syncUser]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error('useAuth yalnızca AuthProvider içinde kullanılabilir.');
  }
  return ctx;
}
