import { buildLoginRedirect, isPublicRoute } from '@/lib/routes';

/**
 * Todas las llamadas del navegador pasan por el BFF same-origin del Portal.
 * El navegador nunca llama directamente a `pc-api` ni conoce su URL: así
 * `pc_at`/`pc_csrf` quedan host-only del host del Portal.
 */
export const API_PROXY_PREFIX = '/api/backend';

function buildProxyUrl(path: string) {
  const trimmedPath = path.startsWith('/') ? path : `/${path}`;
  return `${API_PROXY_PREFIX}${trimmedPath}`;
}

export class ApiError extends Error {
  status: number;
  bodyText?: string;

  constructor(message: string, status: number, bodyText?: string) {
    super(message);
    this.status = status;
    this.bodyText = bodyText;
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return Boolean(value) && typeof value === 'object' && !Array.isArray(value);
}

function describeErrorBody(bodyText: string | undefined, fallback: string) {
  if (!bodyText) {
    return fallback;
  }

  try {
    const data: unknown = JSON.parse(bodyText);
    if (!isRecord(data)) {
      return fallback;
    }

    const maybeError = data.error;
    if (isRecord(maybeError)) {
      const message = maybeError.message;
      if (typeof message === 'string' && message.trim()) {
        return message;
      }
    }

    const maybeMessage = data.message;
    if (typeof maybeMessage === 'string' && maybeMessage.trim()) {
      return maybeMessage;
    }

    const maybeErrors = data.errors;
    if (isRecord(maybeErrors)) {
      for (const value of Object.values(maybeErrors)) {
        if (!Array.isArray(value)) {
          continue;
        }

        const first = value.find((entry) => typeof entry === 'string' && entry.trim());
        if (typeof first === 'string') {
          return first;
        }
      }
    }

    const maybeDetail = data.detail;
    if (typeof maybeDetail === 'string' && maybeDetail.trim()) {
      return maybeDetail;
    }

    const maybeTitle = data.title;
    if (typeof maybeTitle === 'string' && maybeTitle.trim()) {
      return maybeTitle;
    }
  } catch {
    return fallback;
  }

  return fallback;
}

const GET_CACHE_TTL_MS = 15_000;
const GET_CACHE_MAX_ENTRIES = 200;

type ApiCacheEntry = {
  expiresAt: number;
  value: unknown;
};

type ApiCache = {
  entries: Map<string, ApiCacheEntry>;
  inFlight: Map<string, Promise<unknown>>;
};

// La caché vive por ventana para aislar pruebas y no compartir datos entre
// sesiones/pestañas del navegador.
const apiCacheByWindow = new WeakMap<object, ApiCache>();

function getApiCache(): ApiCache | null {
  if (typeof window === 'undefined') return null;

  let cache = apiCacheByWindow.get(window);
  if (!cache) {
    cache = { entries: new Map(), inFlight: new Map() };
    apiCacheByWindow.set(window, cache);
  }
  return cache;
}

function cloneCacheValue<T>(value: T): T {
  if (typeof structuredClone === 'function') {
    try {
      return structuredClone(value);
    } catch {
      return value;
    }
  }
  return value;
}

function pruneApiCache(cache: ApiCache) {
  const now = Date.now();
  for (const [key, entry] of cache.entries) {
    if (entry.expiresAt <= now) {
      cache.entries.delete(key);
    }
  }

  while (cache.entries.size >= GET_CACHE_MAX_ENTRIES) {
    const oldestKey = cache.entries.keys().next().value;
    if (oldestKey === undefined) break;
    cache.entries.delete(oldestKey);
  }
}

/** Fuerza que la próxima lectura vuelva a la API (p. ej. botón Actualizar). */
export function invalidateApiCache(): void {
  const cache = getApiCache();
  if (!cache) return;
  cache.entries.clear();
  cache.inFlight.clear();
}

export async function apiFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const url = buildProxyUrl(path);
  const method = (init?.method ?? 'GET').toUpperCase();
  const isSafe = method === 'GET' || method === 'HEAD' || method === 'OPTIONS';
  const isGet = method === 'GET';
  const forceReload = init?.cache === 'reload';
  const skipCache = init?.cache === 'no-store' || !isGet;
  const cache = getApiCache();
  const cacheKey = url;

  if (isGet && !forceReload && cache) {
    const cached = cache.entries.get(cacheKey);
    if (cached) {
      if (cached.expiresAt > Date.now()) {
        return cloneCacheValue(cached.value as T);
      }
      cache.entries.delete(cacheKey);
    }
  }

  if (isGet && !forceReload && cache && !init?.signal) {
    const pending = cache.inFlight.get(cacheKey);
    if (pending) {
      return (pending as Promise<T>).then((value) => cloneCacheValue(value));
    }
  }

  const request = (async (): Promise<T> => {
    const headers = new Headers(init?.headers);
    const isFormData = typeof FormData !== 'undefined' && init?.body instanceof FormData;
    if (!headers.has('Content-Type') && init?.body && !isFormData) {
      headers.set('Content-Type', 'application/json');
    }

    // Cookie-based auth: token is sent automatically by browser.
    // CSRF protection: for non-idempotent methods, send X-CSRF header.
    const isUnsafe = !isSafe;
    if (isUnsafe && !headers.has('X-CSRF')) {
      const csrf = readCookie('pc_csrf');
      if (csrf) headers.set('X-CSRF', csrf);
    }

    const response = await fetch(url, {
      ...init,
      headers,
      cache: 'no-store',
      credentials: 'include',
    });

    if (response.status === 204) {
      return undefined as unknown as T;
    }

    const contentType = response.headers.get('content-type') ?? '';
    const isJson = contentType.includes('application/json');

    if (!response.ok) {
      const bodyText = await response.text().catch(() => '');
      const fallbackMessage = response.status === 401
        ? 'No autorizado.'
        : response.status === 403
          ? 'No tienes permisos.'
          : `Error HTTP ${response.status}.`;
      const message = response.status === 401 || response.status === 403
        ? fallbackMessage
        : describeErrorBody(bodyText, fallbackMessage);

      if (response.status === 401) {
        if (typeof window !== 'undefined') {
          const pathname = window.location.pathname;
          const current = pathname + window.location.search;
          if (!isPublicRoute(pathname)) {
            window.location.replace(buildLoginRedirect(current));
          }
        }
      }

      throw new ApiError(message, response.status, bodyText);
    }

    if (isJson) {
      return (await response.json()) as T;
    }

    // Fallback for unexpected non-json
    return (await response.text()) as unknown as T;
  })();

  if (isGet && !skipCache && cache) {
    const participatesInFlight = !forceReload && !init?.signal;
    if (participatesInFlight) {
      cache.inFlight.set(cacheKey, request);
    }

    try {
      const result = await request;
      if (result !== undefined) {
        pruneApiCache(cache);
        cache.entries.set(cacheKey, {
          expiresAt: Date.now() + GET_CACHE_TTL_MS,
          value: cloneCacheValue(result),
        });
      }
      return result;
    } finally {
      if (participatesInFlight) {
        cache.inFlight.delete(cacheKey);
      }
    }
  }

  try {
    return await request;
  } finally {
    if (!isSafe && cache) {
      cache.entries.clear();
      cache.inFlight.clear();
    }
  }
}

function readCookie(name: string): string | null {
  if (typeof document === 'undefined') return null;
  const match = document.cookie.match(new RegExp(`(?:^|; )${escapeRegExp(name)}=([^;]*)`));
  return match ? decodeURIComponent(match[1]) : null;
}

function escapeRegExp(value: string) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}
