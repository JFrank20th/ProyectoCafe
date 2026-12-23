import { getRuntimeConfig } from '../runtime-config';

/**
 * Utilidades compartidas por los route handlers BFF de `pc-web`.
 *
 * - Reenvían al backend usando `PC_WEB_API_URL` desde el servidor.
 * - Nunca reenvían cookies de administración (`pc_at`, `pc_csrf`) ni la
 *   cabecera `Cookie`/`Authorization` del navegador público.
 * - No emiten cabeceras CORS: el navegador siempre consume el mismo origen.
 * - No registran cuerpos, tokens ni PII en logs.
 */

export const BFF_ORDER_BODY_LIMIT = 64 * 1024;
export const BFF_MAX_RESPONSE_BYTES = 512 * 1024;
export const BFF_ORDER_TIMEOUT_MS = 8000;
export const BFF_QUERY_TIMEOUT_MS = 5000;
export const BFF_PRODUCTS_TIMEOUT_MS = 5000;

export const BFF_RATE_LIMITS = {
  orders: { limit: 20, windowMs: 60_000 },
  orderQuery: { limit: 30, windowMs: 60_000 },
  products: { limit: 120, windowMs: 60_000 },
} as const;

export const BFF_SECURITY_HEADERS: Readonly<Record<string, string>> = {
  'Cache-Control': 'no-store',
  Pragma: 'no-cache',
  'Referrer-Policy': 'no-referrer',
  'X-Content-Type-Options': 'nosniff',
  'X-Frame-Options': 'DENY',
  'Content-Security-Policy': "default-src 'none'; frame-ancestors 'none'",
  'Strict-Transport-Security': 'max-age=31536000; includeSubDomains',
};

const FORBIDDEN_UPSTREAM_HEADERS = new Set([
  'cookie',
  'authorization',
  'proxy-authorization',
  'set-cookie',
  'host',
  'connection',
  'content-length',
  'transfer-encoding',
]);

export class BodyTooLargeError extends Error {
  constructor() {
    super('Request body exceeds limit');
    this.name = 'BodyTooLargeError';
  }
}

export class ResponseTooLargeError extends Error {
  constructor() {
    super('Upstream response exceeds limit');
    this.name = 'ResponseTooLargeError';
  }
}

export type RateLimitResult = {
  allowed: boolean;
  retryAfterSeconds: number;
};

type RateBucket = {
  count: number;
  resetAt: number;
};

const rateBuckets = new Map<string, RateBucket>();

export function resetBffRateLimits(): void {
  rateBuckets.clear();
}

function getClientIp(request: Request): string {
  const forwarded = request.headers.get('x-forwarded-for');
  if (forwarded) {
    const parts = forwarded
      .split(',')
      .map((part) => part.trim())
      .filter(Boolean);
    const candidate = parts[parts.length - 1] ?? '';
    if (candidate && candidate.length <= 64 && /^[0-9a-fA-F:.]+$/.test(candidate)) {
      return candidate;
    }
  }

  const realIp = (request.headers.get('x-real-ip') ?? '').trim();
  if (realIp && realIp.length <= 64 && /^[0-9a-fA-F:.]+$/.test(realIp)) {
    return realIp;
  }

  return 'unknown';
}

export function checkBffRateLimit(
  scope: keyof typeof BFF_RATE_LIMITS,
  request: Request,
  now: number = Date.now(),
): RateLimitResult {
  const config = BFF_RATE_LIMITS[scope];
  const key = `${scope}:${getClientIp(request)}`;
  const existing = rateBuckets.get(key);

  if (!existing || existing.resetAt <= now) {
    rateBuckets.set(key, { count: 1, resetAt: now + config.windowMs });
    return { allowed: true, retryAfterSeconds: 0 };
  }

  if (existing.count >= config.limit) {
    return {
      allowed: false,
      retryAfterSeconds: Math.max(1, Math.ceil((existing.resetAt - now) / 1000)),
    };
  }

  existing.count += 1;
  return { allowed: true, retryAfterSeconds: 0 };
}

export function getForwardedClientIp(request: Request): string | null {
  const ip = getClientIp(request);
  return ip === 'unknown' ? null : ip;
}

export function createProblemResponse(
  status: number,
  title: string,
  detail?: string,
  extraHeaders?: Record<string, string>,
): Response {
  const body: Record<string, unknown> = {
    type: 'about:blank',
    title,
    status,
  };
  if (detail) {
    body.detail = detail;
  }

  return new Response(JSON.stringify(body), {
    status,
    headers: {
      'Content-Type': 'application/problem+json; charset=utf-8',
      ...BFF_SECURITY_HEADERS,
      ...(extraHeaders ?? {}),
    },
  });
}

export function rejectCrossOrigin(request: Request): Response | null {
  const fetchSite = (request.headers.get('sec-fetch-site') ?? '').trim().toLowerCase();
  if (fetchSite === 'cross-site') {
    return createProblemResponse(403, 'Origen no permitido', 'La solicitud debe ser del mismo origen.');
  }

  const originHeader = request.headers.get('origin');
  if (!originHeader) {
    return null;
  }

  let origin: string;
  try {
    origin = new URL(originHeader).origin;
  } catch {
    return createProblemResponse(403, 'Origen no permitido', 'Origen inválido.');
  }

  const allowed = new Set<string>();
  try {
    allowed.add(new URL(request.url).origin);
  } catch {
    // request.url inválida: solo se compara con el origen público configurado.
  }
  try {
    allowed.add(new URL(getRuntimeConfig().PUBLIC_ORIGIN).origin);
  } catch {
    // Sin origen público válido no se agrega nada.
  }

  if (!allowed.has(origin)) {
    return createProblemResponse(403, 'Origen no permitido', 'La solicitud debe ser del mismo origen.');
  }

  return null;
}

export async function readLimitedBody(request: Request, maxBytes: number): Promise<Uint8Array> {
  const declared = request.headers.get('content-length');
  if (declared !== null) {
    const length = Number(declared);
    if (Number.isFinite(length) && length > maxBytes) {
      throw new BodyTooLargeError();
    }
  }

  if (!request.body) {
    return new Uint8Array(0);
  }

  const reader = request.body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;

  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) {
        break;
      }
      if (!value) {
        continue;
      }
      total += value.byteLength;
      if (total > maxBytes) {
        try {
          await reader.cancel();
        } catch {
          // Ignorar errores al cancelar el stream.
        }
        throw new BodyTooLargeError();
      }
      chunks.push(value);
    }
  } finally {
    reader.releaseLock();
  }

  const combined = new Uint8Array(total);
  let offset = 0;
  for (const chunk of chunks) {
    combined.set(chunk, offset);
    offset += chunk.byteLength;
  }
  return combined;
}

export function parseJsonObject(bytes: Uint8Array): Record<string, unknown> | null {
  if (bytes.byteLength === 0) {
    return null;
  }

  try {
    const text = new TextDecoder('utf-8', { fatal: true }).decode(bytes);
    const parsed: unknown = JSON.parse(text);
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) {
      return null;
    }
    return parsed as Record<string, unknown>;
  } catch {
    return null;
  }
}

async function readLimitedResponseBody(
  response: Response,
  maxBytes: number,
): Promise<Uint8Array> {
  if (!response.body) {
    return new Uint8Array(0);
  }

  const reader = response.body.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;

  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) {
        break;
      }
      if (!value) {
        continue;
      }
      total += value.byteLength;
      if (total > maxBytes) {
        try {
          await reader.cancel();
        } catch {
          // Ignorar errores al cancelar el stream.
        }
        throw new ResponseTooLargeError();
      }
      chunks.push(value);
    }
  } finally {
    reader.releaseLock();
  }

  const combined = new Uint8Array(total);
  let offset = 0;
  for (const chunk of chunks) {
    combined.set(chunk, offset);
    offset += chunk.byteLength;
  }
  return combined;
}

export type ForwardOptions = {
  path: string;
  method: 'GET' | 'POST';
  headers?: Record<string, string | undefined>;
  body?: Uint8Array | string;
  timeoutMs?: number;
  maxResponseBytes?: number;
};

function safeUpstreamHeaders(
  input: Record<string, string | undefined> | undefined,
  body: Uint8Array | string | undefined,
): Record<string, string> {
  const headers: Record<string, string> = { Accept: 'application/json' };

  if (input) {
    for (const [rawName, rawValue] of Object.entries(input)) {
      if (typeof rawValue !== 'string') {
        continue;
      }
      const name = rawName.trim();
      const lower = name.toLowerCase();
      if (!name || FORBIDDEN_UPSTREAM_HEADERS.has(lower) || !/^[A-Za-z0-9-]+$/.test(name)) {
        continue;
      }
      const value = rawValue.replace(/[\r\n]/g, '').trim();
      if (value) {
        headers[name] = value;
      }
    }
  }

  if (body !== undefined && !headers['Content-Type'] && !headers['content-type']) {
    headers['Content-Type'] = 'application/json';
  }

  return headers;
}

export async function forwardToPublicApi(options: ForwardOptions): Promise<Response> {
  const baseUrl = getRuntimeConfig().API_URL.replace(/\/+$/, '');
  const normalizedPath = options.path.startsWith('/') ? options.path : `/${options.path}`;
  const url = `${baseUrl}/api/public/v1${normalizedPath}`;
  const timeoutMs = options.timeoutMs ?? BFF_QUERY_TIMEOUT_MS;
  const maxResponseBytes = options.maxResponseBytes ?? BFF_MAX_RESPONSE_BYTES;
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), Math.max(1, timeoutMs));

  try {
    const headers = safeUpstreamHeaders(options.headers, options.body);
    const response = await fetch(url, {
      method: options.method,
      headers,
      body: options.method === 'POST' ? (options.body as BodyInit | undefined) : undefined,
      signal: controller.signal,
      cache: 'no-store',
      redirect: 'error',
    });

    const responseBytes = await readLimitedResponseBody(response, maxResponseBytes);
    const responseHeaders: Record<string, string> = { ...BFF_SECURITY_HEADERS };

    const contentType = response.headers.get('content-type');
    if (contentType) {
      responseHeaders['Content-Type'] = contentType;
    }
    const retryAfter = response.headers.get('retry-after');
    if (retryAfter && retryAfter.length <= 64 && !/[\r\n]/.test(retryAfter)) {
      responseHeaders['Retry-After'] = retryAfter;
    }

    const isBodyless = response.status === 204 || response.status === 304;
    const body = isBodyless
      ? null
      : (responseBytes.buffer.slice(
          responseBytes.byteOffset,
          responseBytes.byteOffset + responseBytes.byteLength,
        ) as ArrayBuffer);
    return new Response(body, {
      status: response.status,
      headers: responseHeaders,
    });
  } catch (error) {
    if (controller.signal.aborted || (error instanceof Error && error.name === 'AbortError')) {
      return createProblemResponse(
        504,
        'Tiempo de espera agotado',
        'El servicio tardó demasiado en responder. Intenta de nuevo.',
      );
    }
    if (error instanceof ResponseTooLargeError) {
      return createProblemResponse(
        502,
        'Respuesta inválida',
        'El servicio devolvió una respuesta demasiado grande.',
      );
    }
    return createProblemResponse(
      502,
      'Servicio no disponible',
      'No pudimos conectar con el servicio. Intenta de nuevo en unos minutos.',
    );
  } finally {
    clearTimeout(timer);
  }
}

/**
 * Arma la ruta pública de productos permitiendo solo parámetros de lectura
 * conocidos; evita reenviar query arbitraria al backend.
 */
export function buildProductsUpstreamPath(requestUrl: string): string {
  const source = new URL(requestUrl).searchParams;
  const target = new URLSearchParams();

  const page = source.get('page');
  if (page && /^\d{1,4}$/.test(page)) {
    target.set('page', page);
  }
  const pageSize = source.get('pageSize');
  if (pageSize && /^\d{1,3}$/.test(pageSize)) {
    target.set('pageSize', pageSize);
  }
  const proceso = (source.get('proceso') ?? '').trim();
  if (proceso && proceso.length <= 30) {
    target.set('proceso', proceso);
  }
  const busqueda = (source.get('busqueda') ?? '').trim();
  if (busqueda && busqueda.length <= 120) {
    target.set('busqueda', busqueda);
  }
  const destacado = (source.get('destacado') ?? '').trim().toLowerCase();
  if (destacado === 'true' || destacado === 'false') {
    target.set('destacado', destacado);
  }

  const query = target.toString();
  return query ? `/products?${query}` : '/products';
}
