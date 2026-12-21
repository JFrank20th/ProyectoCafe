import type { SessionUser } from '@/lib/auth/types';
import { normalizePermission } from '@/lib/auth/permissions';
import { normalizeRoleNames } from '@/lib/auth/roles';

export const AUTH_COOKIE_NAME = process.env['PROYECTOCAFE_AUTH_COOKIE_NAME'] || 'pc_at';

export type ServerSession = {
  user: SessionUser;
};

const DEFAULT_SESSION_TIMEOUT_MS = 5000;

function resolveDefaultSessionTimeoutMs(): number {
  const raw = process.env['PROYECTOCAFE_SESSION_TIMEOUT_MS'];
  if (!raw) return DEFAULT_SESSION_TIMEOUT_MS;

  const parsed = Number.parseInt(raw, 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : DEFAULT_SESSION_TIMEOUT_MS;
}

type FetchSessionOptions = {
  apiUrl?: string;
  cookieName?: string;
  timeoutMs?: number;
  fetchImpl?: typeof fetch;
};

/**
 * URL de la API para el servidor del Portal (middleware, Server Components y
 * Route Handlers).
 *
 * `PROYECTOCAFE_API_URL_INTERNAL` solo se lee en el servidor: permite que el
 * contenedor del Portal use el host interno de la red de Compose
 * (`http://api:8080`) mientras el navegador sigue usando `PROYECTOCAFE_API_URL`
 * (`http://localhost:5000`). Si no se define, se usa la URL pública.
 */
export function getServerApiBaseUrl(): string {
  return (
    process.env['PROYECTOCAFE_API_URL_INTERNAL'] ||
    process.env['PROYECTOCAFE_API_URL'] ||
    process.env['NEXT_PUBLIC_PROYECTOCAFE_API_URL'] ||
    'http://localhost:5000'
  );
}

function joinUrl(base: string, path: string): string {
  return `${base.replace(/\/+$/, '')}${path.startsWith('/') ? path : `/${path}`}`;
}

function toStringArray(value: unknown): string[] {
  if (!Array.isArray(value)) return [];
  return value.filter((item): item is string => typeof item === 'string' && item.trim().length > 0);
}

function toSession(body: unknown): ServerSession | null {
  if (!body || typeof body !== 'object' || Array.isArray(body)) return null;

  const data = body as Record<string, unknown>;
  const email = data['email'];
  const name = data['name'];

  if (typeof email !== 'string' || email.trim().length === 0) return null;

  const roles = normalizeRoleNames(toStringArray(data['roles']));
  const permissions = toStringArray(data['permissions']).map(normalizePermission);

  return {
    user: {
      email,
      name: typeof name === 'string' && name.trim().length > 0 ? name : email,
      roles,
      permissions,
    },
  };
}

/**
 * Valida el JWT contra la API usando la cookie HttpOnly.
 *
 * La API es la fuente de verdad: comprueba firma, expiración y que el usuario
 * siga activo. Cualquier error de red o respuesta no válida se trata como
 * sesión inexistente (fail closed).
 */
type SessionCacheEntry = {
  expiresAt: number;
  session: ServerSession;
};

type FetchSessionCache = {
  entries: Map<string, SessionCacheEntry>;
  inFlight: Map<string, Promise<ServerSession | null>>;
};

/**
 * Caché corta por token para evitar que cada navegación (y cada prefetch del
 * sidebar) vuelva a consultar /auth/me en la API. Las respuestas inválidas no
 * se cachean y la API sigue validando el JWT en cada operación.
 */
const SESSION_CACHE_TTL_MS = 30_000;
const SESSION_CACHE_MAX_ENTRIES = 500;
const sessionCacheByFetch = new WeakMap<typeof fetch, FetchSessionCache>();

function getFetchSessionCache(fetchImpl: typeof fetch): FetchSessionCache {
  let cache = sessionCacheByFetch.get(fetchImpl);
  if (!cache) {
    cache = { entries: new Map(), inFlight: new Map() };
    sessionCacheByFetch.set(fetchImpl, cache);
  }
  return cache;
}

function pruneSessionCache(cache: FetchSessionCache, now: number) {
  for (const [key, entry] of cache.entries) {
    if (entry.expiresAt <= now) {
      cache.entries.delete(key);
    }
  }

  while (cache.entries.size >= SESSION_CACHE_MAX_ENTRIES) {
    const oldestKey = cache.entries.keys().next().value;
    if (oldestKey === undefined) break;
    cache.entries.delete(oldestKey);
  }
}

export async function fetchSessionFromCookie(
  token: string | null | undefined,
  options: FetchSessionOptions = {},
): Promise<ServerSession | null> {
  if (!token) return null;

  const apiUrl = options.apiUrl ?? getServerApiBaseUrl();
  const cookieName = options.cookieName ?? AUTH_COOKIE_NAME;
  const fetchImpl = options.fetchImpl ?? fetch;
  const timeoutMs = options.timeoutMs ?? resolveDefaultSessionTimeoutMs();
  const cacheKey = `${apiUrl}|${cookieName}|${token}`;
  const cache = getFetchSessionCache(fetchImpl);
  const now = Date.now();
  const cached = cache.entries.get(cacheKey);

  if (cached) {
    if (cached.expiresAt > now) {
      return cached.session;
    }
    cache.entries.delete(cacheKey);
  }

  const pending = cache.inFlight.get(cacheKey);
  if (pending) {
    return pending;
  }

  const request = (async (): Promise<ServerSession | null> => {
    const controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), timeoutMs);

    try {
      const response = await fetchImpl(joinUrl(apiUrl, '/api/v1/auth/me'), {
        method: 'GET',
        headers: {
          accept: 'application/json',
          cookie: `${cookieName}=${token}`,
        },
        cache: 'no-store',
        signal: controller.signal,
      });

      if (!response.ok) return null;

      return toSession(await response.json());
    } catch {
      return null;
    } finally {
      clearTimeout(timeout);
    }
  })();

  cache.inFlight.set(cacheKey, request);

  try {
    const session = await request;

    if (session) {
      const currentTime = Date.now();
      pruneSessionCache(cache, currentTime);
      cache.entries.set(cacheKey, {
        expiresAt: currentTime + SESSION_CACHE_TTL_MS,
        session,
      });
    }

    return session;
  } finally {
    cache.inFlight.delete(cacheKey);
  }
}
