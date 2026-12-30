import { getServerApiBaseUrl } from '@/lib/auth/server-session';

/**
 * BFF same-origin del Portal (`/api/backend/...` → API .NET).
 *
 * Objetivo: que el navegador del Portal nunca llame directamente a `pc-api`.
 * Las cookies `pc_at`/`pc_csrf` se emiten para el host del Portal porque este
 * proxy elimina el atributo `Domain` de cada `Set-Cookie` recibido del backend.
 * Así quedan aisladas de otros subdominios (por ejemplo `pc-web`).
 *
 * Guardrails:
 * - Allowlist explícita de rutas y métodos (no es un proxy abierto).
 * - Solo se reenvían cabeceras necesarias; nunca `Authorization`.
 * - Límites de tamaño de petición/respuesta y timeout hacia la API.
 * - Nunca se emiten cabeceras CORS: el navegador consume el mismo origen.
 */

export const BACKEND_PROXY_PREFIX = '/api/backend';

export const BACKEND_PROXY_DEFAULT_TIMEOUT_MS = 15_000;
export const BACKEND_PROXY_UPLOAD_TIMEOUT_MS = 30_000;
export const BACKEND_PROXY_JSON_BODY_LIMIT = 1024 * 1024;
export const BACKEND_PROXY_UPLOAD_BODY_LIMIT = 9 * 1024 * 1024;
export const BACKEND_PROXY_MAX_RESPONSE_BYTES = 16 * 1024 * 1024;
export const BACKEND_PROXY_MAX_QUERY_LENGTH = 4096;

export type BackendHttpMethod = 'GET' | 'POST' | 'PUT' | 'DELETE';

type RouteRule = {
  pattern: RegExp;
  methods: readonly BackendHttpMethod[];
};

const INVITATION_TOKEN = '[A-Za-z0-9._~%-]{1,256}';
const ID = '\\d+';

function catalogRules(basePath: string): RouteRule[] {
  return [
    { pattern: new RegExp(`^${basePath}$`), methods: ['GET', 'POST'] },
    { pattern: new RegExp(`^${basePath}/${ID}$`), methods: ['GET', 'PUT', 'DELETE'] },
  ];
}

function inventarioCatalogRules(segment: string): RouteRule[] {
  return [
    { pattern: new RegExp(`^/api/v1/inventario/${segment}$`), methods: ['GET', 'POST'] },
    {
      pattern: new RegExp(`^/api/v1/inventario/${segment}/${ID}$`),
      methods: ['GET', 'PUT', 'DELETE'],
    },
  ];
}

const BACKEND_ROUTE_RULES: readonly RouteRule[] = [
  // Autenticación y sesión.
  { pattern: /^\/api\/v1\/auth\/(?:login|logout|refresh)$/, methods: ['POST'] },
  { pattern: /^\/api\/v1\/auth\/me$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/auth\/register$/, methods: ['POST'] },
  {
    pattern: new RegExp(`^/api/v1/auth/invitations/${INVITATION_TOKEN}$`),
    methods: ['GET'],
  },
  {
    pattern: new RegExp(`^/api/v1/auth/invitations/${INVITATION_TOKEN}/accept$`),
    methods: ['POST'],
  },

  // Administración.
  { pattern: /^\/api\/v1\/admin\/users$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/admin\/users\/access-options$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/admin\/users\/invitations$/, methods: ['GET', 'POST'] },
  { pattern: new RegExp(`^/api/v1/admin/users/invitations/${ID}$`), methods: ['DELETE'] },
  { pattern: new RegExp(`^/api/v1/admin/users/${ID}/access$`), methods: ['GET', 'PUT'] },
  {
    pattern: new RegExp(
      `^/api/v1/admin/users/${ID}/(?:activate|activate-with-access|deactivate)$`,
    ),
    methods: ['POST'],
  },
  { pattern: new RegExp(`^/api/v1/admin/users/${ID}/roles$`), methods: ['PUT'] },
  { pattern: new RegExp(`^/api/v1/admin/users/${ID}$`), methods: ['DELETE'] },
  { pattern: /^\/api\/v1\/admin\/roles$/, methods: ['GET', 'POST'] },
  { pattern: new RegExp(`^/api/v1/admin/roles/${ID}/duplicate$`), methods: ['POST'] },
  { pattern: new RegExp(`^/api/v1/admin/roles/${ID}/permissions$`), methods: ['GET', 'PUT'] },
  { pattern: new RegExp(`^/api/v1/admin/roles/${ID}$`), methods: ['PUT', 'DELETE'] },
  { pattern: /^\/api\/v1\/admin\/access\/review$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/admin\/permissions\/catalog$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/admin\/permissions\/catalog\/review$/, methods: ['POST'] },

  // Compras de café.
  ...catalogRules('/api/v1/compras/caficultores'),
  ...catalogRules('/api/v1/compras/tipos-compra'),
  ...catalogRules('/api/v1/compras/variedades'),
  { pattern: /^\/api\/v1\/compras\/compras$/, methods: ['GET', 'POST'] },
  { pattern: new RegExp(`^/api/v1/compras/compras/${ID}$`), methods: ['GET', 'DELETE'] },
  {
    pattern: new RegExp(`^/api/v1/compras/compras/${ID}/secado$`),
    methods: ['POST', 'PUT'],
  },
  { pattern: /^\/api\/v1\/compras\/inventario$/, methods: ['GET'] },
  { pattern: new RegExp(`^/api/v1/compras/inventario/${ID}$`), methods: ['GET'] },
  {
    pattern: new RegExp(`^/api/v1/compras/inventario/${ID}/movimientos$`),
    methods: ['GET'],
  },

  // Costos y rentabilidad.
  { pattern: /^\/api\/v1\/costos\/conceptos-sugeridos$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/costos\/parametros$/, methods: ['GET', 'PUT'] },
  {
    pattern: new RegExp(`^/api/v1/costos/lotes/${ID}/costos$`),
    methods: ['GET', 'POST'],
  },
  { pattern: new RegExp(`^/api/v1/costos/lotes/${ID}/costeo$`), methods: ['GET'] },
  {
    pattern: new RegExp(`^/api/v1/costos/lotes/${ID}/costos/${ID}$`),
    methods: ['PUT', 'DELETE'],
  },
  {
    pattern: new RegExp(`^/api/v1/costos/lotes/${ID}/rentabilidad$`),
    methods: ['GET'],
  },
  { pattern: /^\/api\/v1\/costos\/rentabilidad\/resumen$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/costos\/rentabilidad\/simulacion$/, methods: ['POST'] },

  // Dashboard.
  {
    pattern:
      /^\/api\/v1\/dashboard\/(?:ventas|compras|inventario|inventario\/movimientos|clientes)$/,
    methods: ['GET'],
  },

  // Inventario.
  { pattern: /^\/api\/v1\/inventario\/lotes$/, methods: ['GET', 'POST'] },
  { pattern: new RegExp(`^/api/v1/inventario/lotes/${ID}$`), methods: ['GET', 'PUT', 'DELETE'] },
  {
    pattern: new RegExp(`^/api/v1/inventario/lotes/${ID}/regularizar-trazabilidad$`),
    methods: ['POST'],
  },
  {
    pattern: new RegExp(`^/api/v1/inventario/lotes/${ID}/consumos$`),
    methods: ['PUT'],
  },
  {
    pattern: new RegExp(`^/api/v1/inventario/lotes/${ID}/existencias$`),
    methods: ['GET'],
  },
  {
    pattern: new RegExp(`^/api/v1/inventario/lotes/${ID}/movimientos$`),
    methods: ['GET', 'POST'],
  },
  { pattern: /^\/api\/v1\/inventario\/existencias$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/inventario\/movimientos$/, methods: ['GET'] },
  ...inventarioCatalogRules('presentaciones'),
  ...inventarioCatalogRules('tipos-tueste'),
  ...inventarioCatalogRules('tipos-cafe'),

  // Ventas, precios, clientes y comisiones.
  { pattern: /^\/api\/v1\/ventas\/precios$/, methods: ['GET', 'POST'] },
  { pattern: new RegExp(`^/api/v1/ventas/precios/${ID}$`), methods: ['GET', 'PUT'] },
  { pattern: /^\/api\/v1\/ventas\/clientes$/, methods: ['GET', 'POST'] },
  { pattern: new RegExp(`^/api/v1/ventas/clientes/${ID}$`), methods: ['GET', 'PUT'] },
  { pattern: /^\/api\/v1\/ventas\/previsualizacion$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/ventas\/ventas$/, methods: ['GET', 'POST'] },
  { pattern: /^\/api\/v1\/ventas\/ventas\/lotes$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/ventas\/ventas\/resumen-clientes$/, methods: ['GET'] },
  { pattern: new RegExp(`^/api/v1/ventas/ventas/${ID}$`), methods: ['GET'] },
  { pattern: new RegExp(`^/api/v1/ventas/ventas/${ID}/pagos$`), methods: ['GET', 'POST'] },
  {
    pattern: new RegExp(`^/api/v1/ventas/ventas/${ID}/pagos/${ID}/anular$`),
    methods: ['POST'],
  },
  {
    pattern: new RegExp(`^/api/v1/ventas/ventas/${ID}/resumen-financiero$`),
    methods: ['GET'],
  },
  {
    pattern: new RegExp(`^/api/v1/ventas/ventas/${ID}/estado-entrega$`),
    methods: ['PUT'],
  },
  {
    pattern: new RegExp(`^/api/v1/ventas/ventas/${ID}/(?:cancelar|anular)$`),
    methods: ['POST'],
  },
  ...catalogRules('/api/v1/ventas/vendedores'),
  ...catalogRules('/api/v1/ventas/reglas-comision'),
  { pattern: /^\/api\/v1\/ventas\/comisiones$/, methods: ['GET'] },
  { pattern: new RegExp(`^/api/v1/ventas/comisiones/${ID}$`), methods: ['GET'] },
  {
    pattern: new RegExp(`^/api/v1/ventas/comisiones/${ID}/(?:pagar|anular)$`),
    methods: ['POST'],
  },

  // Administración de la web pública desde el Portal.
  { pattern: /^\/api\/v1\/web\/(?:products|stories)$/, methods: ['GET', 'POST'] },
  {
    pattern: new RegExp(`^/api/v1/web/(?:products|stories)/${ID}$`),
    methods: ['GET', 'PUT', 'DELETE'],
  },
  {
    pattern: new RegExp(`^/api/v1/web/(?:products|stories)/${ID}/estado$`),
    methods: ['POST'],
  },
  { pattern: /^\/api\/v1\/web\/media$/, methods: ['GET'] },
  { pattern: /^\/api\/v1\/web\/media\/upload$/, methods: ['POST'] },
  { pattern: new RegExp(`^/api/v1/web/media/${ID}$`), methods: ['DELETE'] },
  { pattern: /^\/api\/v1\/web\/orders$/, methods: ['GET'] },
  { pattern: new RegExp(`^/api/v1/web/orders/${ID}$`), methods: ['GET'] },
  {
    pattern: new RegExp(`^/api/v1/web/orders/${ID}/(?:estado|pago|notas|convertir-venta)$`),
    methods: ['POST'],
  },
  { pattern: /^\/api\/v1\/web\/settings$/, methods: ['GET', 'PUT'] },
];

export function getAllowedBackendMethods(pathname: string): readonly BackendHttpMethod[] {
  const methods = new Set<BackendHttpMethod>();
  for (const rule of BACKEND_ROUTE_RULES) {
    if (rule.pattern.test(pathname)) {
      for (const method of rule.methods) methods.add(method);
    }
  }
  return [...methods];
}

export function isAllowedBackendRoute(pathname: string, method: string): boolean {
  const normalizedMethod = method.toUpperCase() as BackendHttpMethod;
  return getAllowedBackendMethods(pathname).includes(normalizedMethod);
}

/**
 * Elimina el atributo `Domain` de un `Set-Cookie` para que la cookie quede
 * host-only del host del Portal (nunca compartida con `pc-web`).
 */
export function stripCookieDomain(setCookie: string): string {
  return setCookie
    .split(';')
    .map((part) => part.trim())
    .filter((part) => part.length > 0 && !/^domain\s*=/i.test(part))
    .join('; ');
}

class BodyTooLargeError extends Error {}
class ResponseTooLargeError extends Error {}

async function readLimitedStream(
  stream: ReadableStream<Uint8Array> | null,
  maxBytes: number,
  tooLarge: () => Error,
): Promise<Uint8Array> {
  if (!stream) return new Uint8Array(0);

  const reader = stream.getReader();
  const chunks: Uint8Array[] = [];
  let total = 0;

  try {
    for (;;) {
      const { done, value } = await reader.read();
      if (done) break;
      if (!value) continue;

      total += value.byteLength;
      if (total > maxBytes) {
        try {
          await reader.cancel();
        } catch {
          // Ignorar errores al cancelar el stream.
        }
        throw tooLarge();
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

async function readLimitedRequestBody(request: Request, maxBytes: number): Promise<Uint8Array> {
  const declared = request.headers.get('content-length');
  if (declared !== null) {
    const length = Number(declared);
    if (Number.isFinite(length) && length > maxBytes) {
      throw new BodyTooLargeError();
    }
  }
  return readLimitedStream(request.body, maxBytes, () => new BodyTooLargeError());
}

function getClientIp(request: Request): string | null {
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

  return null;
}

function isSameOriginRequest(request: Request): boolean {
  const fetchSite = (request.headers.get('sec-fetch-site') ?? '').trim().toLowerCase();
  if (fetchSite === 'cross-site') return false;

  const originHeader = request.headers.get('origin');
  if (!originHeader) return true;

  let origin: string;
  try {
    origin = new URL(originHeader).origin;
  } catch {
    return false;
  }

  const allowedOrigins = new Set<string>();
  try {
    allowedOrigins.add(new URL(request.url).origin);
  } catch {
    // request.url inválida: solo se comparan orígenes configurados.
  }

  const host = (request.headers.get('host') ?? '').trim();
  if (host) {
    const forwardedProto = (request.headers.get('x-forwarded-proto') ?? '').split(',')[0]?.trim();
    let fallbackProtocol = 'https:';
    try {
      fallbackProtocol = new URL(request.url).protocol;
    } catch {
      // Mantener https por defecto.
    }
    try {
      allowedOrigins.add(new URL(`${forwardedProto || fallbackProtocol.replace(':', '')}://${host}`).origin);
    } catch {
      // Host inválido: no se agrega.
    }
  }

  for (const configured of [
    process.env['PORTAL_PUBLIC_ORIGIN'],
    process.env['NEXT_PUBLIC_APP_URL'],
  ]) {
    if (!configured) continue;
    try {
      allowedOrigins.add(new URL(configured).origin);
    } catch {
      // Ignorar configuración mal formada.
    }
  }

  return allowedOrigins.has(origin);
}

function proxyError(
  status: number,
  code: string,
  message: string,
  extraHeaders?: Record<string, string>,
): Response {
  return new Response(JSON.stringify({ error: { code, message } }), {
    status,
    headers: {
      'Content-Type': 'application/json; charset=utf-8',
      'Cache-Control': 'no-store',
      'X-Content-Type-Options': 'nosniff',
      ...(extraHeaders ?? {}),
    },
  });
}

export type BackendProxyContext = {
  params: Promise<{ path?: string[] }>;
};

function resolveRequestPath(path: unknown): string | null {
  if (!Array.isArray(path) || path.length === 0) return null;
  const segments: string[] = [];
  for (const entry of path) {
    if (typeof entry !== 'string' || entry.length === 0) return null;
    if (entry === '.' || entry === '..') return null;
    if (/[\\/?#\u0000-\u001f\u007f]/.test(entry)) return null;
    segments.push(encodeURIComponent(entry));
  }
  return `/${segments.join('/')}`;
}

export async function handleBackendProxyRequest(
  request: Request,
  context: BackendProxyContext,
): Promise<Response> {
  if (!isSameOriginRequest(request)) {
    return proxyError(403, 'FORBIDDEN', 'Origen no permitido.');
  }

  const method = request.method.toUpperCase();
  if (method === 'OPTIONS') {
    return proxyError(405, 'METHOD_NOT_ALLOWED', 'Método no permitido.', {
      Allow: 'GET, POST, PUT, DELETE',
    });
  }
  if (!['GET', 'POST', 'PUT', 'DELETE'].includes(method)) {
    return proxyError(405, 'METHOD_NOT_ALLOWED', 'Método no permitido.', {
      Allow: 'GET, POST, PUT, DELETE',
    });
  }

  let params: { path?: string[] };
  try {
    params = await context.params;
  } catch {
    return proxyError(404, 'NOT_FOUND', 'Ruta no permitida.');
  }

  const pathname = resolveRequestPath(params?.path);
  if (!pathname) {
    return proxyError(404, 'NOT_FOUND', 'Ruta no permitida.');
  }

  const allowedMethods = getAllowedBackendMethods(pathname);
  if (allowedMethods.length === 0) {
    return proxyError(404, 'NOT_FOUND', 'Ruta no permitida.');
  }
  if (!allowedMethods.includes(method as BackendHttpMethod)) {
    return proxyError(405, 'METHOD_NOT_ALLOWED', 'Método no permitido.', {
      Allow: allowedMethods.join(', '),
    });
  }

  let requestUrl: URL;
  try {
    requestUrl = new URL(request.url);
  } catch {
    return proxyError(400, 'BAD_REQUEST', 'Solicitud inválida.');
  }
  if (requestUrl.search.length > BACKEND_PROXY_MAX_QUERY_LENGTH) {
    return proxyError(414, 'URI_TOO_LONG', 'Los parámetros de consulta son demasiado largos.');
  }

  const isUpload = pathname === '/api/v1/web/media/upload';
  const maxBodyBytes = isUpload
    ? BACKEND_PROXY_UPLOAD_BODY_LIMIT
    : BACKEND_PROXY_JSON_BODY_LIMIT;
  const timeoutMs = isUpload
    ? BACKEND_PROXY_UPLOAD_TIMEOUT_MS
    : BACKEND_PROXY_DEFAULT_TIMEOUT_MS;

  let requestBody: Uint8Array | undefined;
  if (method !== 'GET') {
    try {
      const bytes = await readLimitedRequestBody(request, maxBodyBytes);
      if (bytes.byteLength > 0) requestBody = bytes;
    } catch (error) {
      if (error instanceof BodyTooLargeError) {
        return proxyError(413, 'PAYLOAD_TOO_LARGE', 'El cuerpo de la solicitud es demasiado grande.');
      }
      return proxyError(400, 'BAD_REQUEST', 'No se pudo leer el cuerpo de la solicitud.');
    }
  }

  let baseUrl: string;
  try {
    const parsed = new URL(getServerApiBaseUrl());
    if (parsed.protocol !== 'http:' && parsed.protocol !== 'https:') {
      throw new Error('Unsupported API protocol');
    }
    baseUrl = parsed.href.replace(/\/+$/, '');
  } catch {
    return proxyError(502, 'BAD_GATEWAY', 'La API no está configurada correctamente.');
  }

  const upstreamHeaders = new Headers();
  upstreamHeaders.set('Accept', request.headers.get('accept') || 'application/json');
  const cookie = request.headers.get('cookie');
  if (cookie) upstreamHeaders.set('Cookie', cookie);
  const csrf = request.headers.get('x-csrf');
  if (csrf) upstreamHeaders.set('X-CSRF', csrf);
  const contentType = request.headers.get('content-type');
  if (contentType) upstreamHeaders.set('Content-Type', contentType);
  const clientIp = getClientIp(request);
  if (clientIp) upstreamHeaders.set('X-Forwarded-For', clientIp);

  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const upstream = await fetch(`${baseUrl}${pathname}${requestUrl.search}`, {
      method,
      headers: upstreamHeaders,
      body: requestBody as BodyInit | undefined,
      signal: controller.signal,
      cache: 'no-store',
      redirect: 'error',
    });

    const responseBytes = await readLimitedStream(
      upstream.body,
      BACKEND_PROXY_MAX_RESPONSE_BYTES,
      () => new ResponseTooLargeError(),
    );

    const responseHeaders = new Headers();
    responseHeaders.set('Cache-Control', 'no-store');
    responseHeaders.set('X-Content-Type-Options', 'nosniff');

    const upstreamContentType = upstream.headers.get('content-type');
    if (upstreamContentType) {
      responseHeaders.set('Content-Type', upstreamContentType);
    }
    const retryAfter = upstream.headers.get('retry-after');
    if (retryAfter && retryAfter.length <= 64 && !/[\r\n]/.test(retryAfter)) {
      responseHeaders.set('Retry-After', retryAfter);
    }

    const headersWithSetCookie = upstream.headers as Headers & {
      getSetCookie?: () => string[];
    };
    const setCookies =
      typeof headersWithSetCookie.getSetCookie === 'function'
        ? headersWithSetCookie.getSetCookie()
        : [];
    for (const cookieHeader of setCookies) {
      const cleaned = stripCookieDomain(cookieHeader);
      if (cleaned) responseHeaders.append('Set-Cookie', cleaned);
    }

    const isBodyless = upstream.status === 204 || upstream.status === 304;
    const body = isBodyless
      ? null
      : (responseBytes.buffer.slice(
          responseBytes.byteOffset,
          responseBytes.byteOffset + responseBytes.byteLength,
        ) as ArrayBuffer);

    return new Response(body, {
      status: upstream.status,
      headers: responseHeaders,
    });
  } catch (error) {
    if (controller.signal.aborted || (error instanceof Error && error.name === 'AbortError')) {
      return proxyError(504, 'GATEWAY_TIMEOUT', 'La API tardó demasiado en responder.');
    }
    if (error instanceof ResponseTooLargeError) {
      return proxyError(502, 'BAD_GATEWAY', 'La API devolvió una respuesta demasiado grande.');
    }
    return proxyError(502, 'BAD_GATEWAY', 'No se pudo conectar con la API.');
  } finally {
    clearTimeout(timer);
  }
}
