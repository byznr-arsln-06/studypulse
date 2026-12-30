import { API_BASE_URL } from '@/lib/config';
import {
  clearAuthSession,
  getAccessToken,
  getRefreshToken,
  setAuthSessionFromResponse,
} from '@/lib/authStorage';
import type { AuthResponse, ProblemDetails } from '@/types/api';

export class ApiError extends Error {
  public readonly status: number;
  public readonly title?: string;
  public readonly detail?: string;

  constructor(status: number, message: string, title?: string, detail?: string) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.title = title;
    this.detail = detail;
  }
}

let activeRefreshPromise: Promise<boolean> | null = null;

function buildUrl(path: string): string {
  const normalized = path.startsWith('/') ? path : `/${path}`;
  return `${API_BASE_URL}${normalized}`;
}

async function parseErrorResponse(response: Response): Promise<ApiError> {
  const fallbackMessage = `İstek başarısız oldu (${response.status}).`;

  try {
    const contentType = response.headers.get('content-type') ?? '';
    if (contentType.includes('application/json') || contentType.includes('application/problem+json')) {
      const problem = (await response.json()) as ProblemDetails & { message?: string };
      const message = problem.detail || problem.message || problem.title || fallbackMessage;
      return new ApiError(response.status, message, problem.title, problem.detail);
    }

    const text = await response.text();
    if (text && text.trim().length > 0 && text.length < 300) {
      return new ApiError(response.status, text.trim());
    }
  } catch {
    // Response body parse failed; return generic error with status
  }

  return new ApiError(response.status, fallbackMessage);
}

export async function refreshAccessToken(): Promise<boolean> {
  if (activeRefreshPromise) {
    return activeRefreshPromise;
  }

  const refreshToken = getRefreshToken();
  if (!refreshToken) {
    return false;
  }

  activeRefreshPromise = (async () => {
    try {
      const response = await fetch(buildUrl('/api/auth/refresh'), {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ refreshToken }),
      });

      if (!response.ok) {
        clearAuthSession();
        return false;
      }

      const authData = (await response.json()) as AuthResponse;
      setAuthSessionFromResponse(authData);
      return true;
    } catch {
      return false;
    } finally {
      activeRefreshPromise = null;
    }
  })();

  return activeRefreshPromise;
}

function shouldSkipRefresh(path: string): boolean {
  return (
    path.startsWith('/api/auth/login') ||
    path.startsWith('/api/auth/register') ||
    path.startsWith('/api/auth/refresh')
  );
}

function createHeaders(options: RequestInit, token: string | null): Headers {
  const headers = new Headers(options.headers);
  const isFormData = typeof FormData !== 'undefined' && options.body instanceof FormData;

  if (!isFormData && !headers.has('Content-Type') && options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  return headers;
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit = {}
): Promise<T> {
  const execute = async (token: string | null): Promise<Response> => {
    const headers = createHeaders(options, token);
    return fetch(buildUrl(path), {
      ...options,
      headers,
    });
  };

  try {
    let response = await execute(getAccessToken());

    if (response.status === 401 && !shouldSkipRefresh(path)) {
      const refreshed = await refreshAccessToken();
      if (refreshed) {
        response = await execute(getAccessToken());
      } else {
        clearAuthSession();
      }
    }

    if (!response.ok) {
      throw await parseErrorResponse(response);
    }

    if (response.status === 204) {
      return undefined as T;
    }

    const contentLength = response.headers.get('content-length');
    if (contentLength === '0') {
      return undefined as T;
    }

    const text = await response.text();
    if (!text) {
      return undefined as T;
    }

    return JSON.parse(text) as T;
  } catch (err) {
    if (err instanceof ApiError) {
      throw err;
    }
    throw new ApiError(
      0,
      err instanceof Error && err.message
        ? `Sunucuya bağlanılamadı: ${err.message}`
        : 'Sunucuya bağlanılamadı. Lütfen bağlantınızı kontrol edin.'
    );
  }
}

export async function apiFetchBlob(
  path: string,
  options: RequestInit = {}
): Promise<{ blob: Blob; contentType: string; fileName: string | null }> {
  const execute = async (token: string | null): Promise<Response> => {
    const headers = createHeaders(options, token);
    return fetch(buildUrl(path), {
      ...options,
      headers,
    });
  };

  try {
    let response = await execute(getAccessToken());

    if (response.status === 401 && !shouldSkipRefresh(path)) {
      const refreshed = await refreshAccessToken();
      if (refreshed) {
        response = await execute(getAccessToken());
      } else {
        clearAuthSession();
      }
    }

    if (!response.ok) {
      throw await parseErrorResponse(response);
    }

    const blob = await response.blob();
    const contentType = response.headers.get('content-type') ?? blob.type ?? 'application/octet-stream';
    const disposition = response.headers.get('content-disposition') ?? '';
    const match = disposition.match(/filename\*?=(?:UTF-8'')?["']?([^"';]+)["']?/i);
    const fileName = match?.[1] ? decodeURIComponent(match[1]) : null;

    return { blob, contentType, fileName };
  } catch (err) {
    if (err instanceof ApiError) {
      throw err;
    }
    throw new ApiError(
      0,
      err instanceof Error && err.message
        ? `Dosya indirilemedi: ${err.message}`
        : 'Sunucuya bağlanılamadı.'
    );
  }
}
