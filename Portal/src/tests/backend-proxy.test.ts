import assert from 'node:assert/strict';
import { afterEach, test } from 'node:test';

import { GET, OPTIONS, POST, PUT } from '../app/api/backend/[...path]/route';
import {
  BACKEND_PROXY_JSON_BODY_LIMIT,
  isAllowedBackendRoute,
  stripCookieDomain,
} from '@/lib/server/backend-proxy';

type FetchCall = {
  url: string;
  init: RequestInit;
};

const originalFetch = globalThis.fetch;
const originalInternalUrl = process.env['PROYECTOCAFE_API_URL_INTERNAL'];
const originalPublicUrl = process.env['PROYECTOCAFE_API_URL'];

let calls: FetchCall[] = [];

function installBackendEnv() {
  calls = [];
  process.env['PROYECTOCAFE_API_URL_INTERNAL'] = 'http://api.internal:8080';
  delete process.env['PROYECTOCAFE_API_URL'];
}

function mockFetch(
  respond: (call: FetchCall) => Response | Promise<Response>,
): void {
  globalThis.fetch = (async (input: RequestInfo | URL, init?: RequestInit) => {
    const call = { url: String(input), init: init ?? {} };
    calls.push(call);
    return respond(call);
  }) as typeof fetch;
}

function context(path: string[]) {
  return { params: Promise.resolve({ path }) };
}

function request(path: string, init?: RequestInit) {
  return new Request(`http://localhost:3010/api/backend/${path}`, init);
}

function jsonResponse(body: unknown, status = 200, extraHeaders?: Headers): Response {
  const headers = new Headers(extraHeaders);
  if (!headers.has('content-type')) {
    headers.set('content-type', 'application/json');
  }
  return new Response(JSON.stringify(body), { status, headers });
}

afterEach(() => {
  globalThis.fetch = originalFetch;
  if (originalInternalUrl === undefined) delete process.env['PROYECTOCAFE_API_URL_INTERNAL'];
  else process.env['PROYECTOCAFE_API_URL_INTERNAL'] = originalInternalUrl;
  if (originalPublicUrl === undefined) delete process.env['PROYECTOCAFE_API_URL'];
  else process.env['PROYECTOCAFE_API_URL'] = originalPublicUrl;
});

test('POST /api/backend/auth/login forwards cookies/CSRF/body and strips Domain from Set-Cookie', async () => {
  installBackendEnv();
  const upstreamHeaders = new Headers();
  upstreamHeaders.set('content-type', 'application/json');
  upstreamHeaders.append(
    'set-cookie',
    'pc_at=jwt-token; Path=/; Domain=.orangemushroom-7496c01d.centralus.azurecontainerapps.io; HttpOnly; Secure; SameSite=Lax',
  );
  upstreamHeaders.append(
    'set-cookie',
    'pc_csrf=csrf-new; Path=/; Domain=orangemushroom-7496c01d.centralus.azurecontainerapps.io; Secure; SameSite=Lax',
  );
  upstreamHeaders.set('access-control-allow-origin', 'https://pc-portal.example');
  upstreamHeaders.set('x-internal', 'hidden');

  mockFetch(() => jsonResponse({ user: { email: 'admin@local' } }, 200, upstreamHeaders));

  const response = await POST(
    request('api/v1/auth/login?trace=1', {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
        cookie: 'pc_at=old-token; pc_csrf=csrf-old',
        'x-csrf': 'csrf-old',
        authorization: 'Bearer should-not-forward',
        origin: 'http://localhost:3010',
        'x-forwarded-for': '10.0.0.1, 203.0.113.7',
      },
      body: JSON.stringify({ email: 'admin@local', password: 'secret' }),
    }),
    context(['api', 'v1', 'auth', 'login']),
  );

  assert.equal(response.status, 200);
  assert.deepEqual(await response.json(), { user: { email: 'admin@local' } });
  assert.equal(response.headers.get('cache-control'), 'no-store');
  assert.equal(response.headers.get('x-content-type-options'), 'nosniff');
  assert.equal(response.headers.get('access-control-allow-origin'), null);
  assert.equal(response.headers.get('x-internal'), null);

  const setCookies = response.headers.getSetCookie();
  assert.equal(setCookies.length, 2);
  for (const cookie of setCookies) {
    assert.doesNotMatch(cookie, /(?:^|;)\s*domain\s*=/i);
  }
  const authCookie = setCookies.find((cookie) => cookie.startsWith('pc_at='));
  const csrfCookie = setCookies.find((cookie) => cookie.startsWith('pc_csrf='));
  assert.ok(authCookie);
  assert.ok(csrfCookie);
  assert.match(authCookie, /HttpOnly/i);
  assert.match(authCookie, /Secure/i);
  assert.match(authCookie, /SameSite=Lax/i);
  assert.doesNotMatch(csrfCookie, /HttpOnly/i);
  assert.match(csrfCookie, /SameSite=Lax/i);

  assert.equal(calls.length, 1);
  assert.equal(calls[0].url, 'http://api.internal:8080/api/v1/auth/login?trace=1');
  assert.equal(calls[0].init.method, 'POST');
  assert.equal(calls[0].init.redirect, 'error');

  const upstream = new Headers(calls[0].init.headers);
  assert.equal(upstream.get('cookie'), 'pc_at=old-token; pc_csrf=csrf-old');
  assert.equal(upstream.get('x-csrf'), 'csrf-old');
  assert.equal(upstream.get('content-type'), 'application/json');
  assert.equal(upstream.get('x-forwarded-for'), '203.0.113.7');
  assert.equal(upstream.get('authorization'), null);
  assert.equal(upstream.get('origin'), null);
  assert.deepEqual(
    JSON.parse(new TextDecoder().decode(calls[0].init.body as Uint8Array)),
    { email: 'admin@local', password: 'secret' },
  );
});

test('GET /api/backend/auth/me forwards Cookie to /api/v1/auth/me without CORS headers', async () => {
  installBackendEnv();
  mockFetch(() =>
    jsonResponse(
      { email: 'admin@local', name: 'Admin', roles: [], permissions: [] },
      200,
      new Headers({ 'access-control-allow-origin': '*' }),
    ),
  );

  const response = await GET(
    request('api/v1/auth/me', {
      headers: {
        cookie: 'pc_at=session-token',
        origin: 'http://localhost:3010',
      },
    }),
    context(['api', 'v1', 'auth', 'me']),
  );

  assert.equal(response.status, 200);
  assert.equal(response.headers.get('access-control-allow-origin'), null);
  assert.equal(calls.length, 1);
  assert.equal(calls[0].url, 'http://api.internal:8080/api/v1/auth/me');
  const upstream = new Headers(calls[0].init.headers);
  assert.equal(upstream.get('cookie'), 'pc_at=session-token');
});

test('POST /api/backend/auth/logout relays cookie deletion without Domain', async () => {
  installBackendEnv();
  const headers = new Headers();
  headers.append(
    'set-cookie',
    'pc_at=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/; domain=orangemushroom-7496c01d.centralus.azurecontainerapps.io; samesite=lax; secure; httponly',
  );
  mockFetch(() => new Response(null, { status: 204, headers }));

  const response = await POST(
    request('api/v1/auth/logout', {
      method: 'POST',
      headers: { cookie: 'pc_at=session-token', 'x-csrf': 'csrf-token' },
    }),
    context(['api', 'v1', 'auth', 'logout']),
  );

  assert.equal(response.status, 204);
  const cookies = response.headers.getSetCookie();
  assert.equal(cookies.length, 1);
  assert.match(cookies[0], /^pc_at=;/);
  assert.doesNotMatch(cookies[0], /domain=/i);
  assert.match(cookies[0], /expires=Thu, 01 Jan 1970/i);
});

test('backend proxy rejects paths and methods outside the allowlist before calling the API', async () => {
  installBackendEnv();
  mockFetch(() => jsonResponse({ ok: true }));

  const unknown = await GET(
    request('api/public/v1/orders'),
    context(['api', 'public', 'v1', 'orders']),
  );
  assert.equal(unknown.status, 404);
  assert.equal(unknown.headers.get('access-control-allow-origin'), null);

  const traversal = await GET(
    request('api/v1/admin/../secret'),
    context(['api', 'v1', 'admin', '..', 'secret']),
  );
  assert.equal(traversal.status, 404);

  const wrongMethod = await PUT(
    request('api/v1/auth/login', {
      method: 'PUT',
      headers: { 'content-type': 'application/json' },
      body: '{}',
    }),
    context(['api', 'v1', 'auth', 'login']),
  );
  assert.equal(wrongMethod.status, 405);
  assert.equal(wrongMethod.headers.get('allow'), 'POST');

  const preflight = await OPTIONS();
  assert.equal(preflight.status, 405);
  assert.equal(preflight.headers.get('access-control-allow-origin'), null);

  assert.equal(calls.length, 0);
  assert.equal(isAllowedBackendRoute('/api/v1/inventario/lotes/12', 'PUT'), true);
  assert.equal(isAllowedBackendRoute('/api/v1/inventario/lotes/12', 'GET'), true);
  assert.equal(isAllowedBackendRoute('/api/v1/inventario/lotes/12/consumos', 'PUT'), true);
  assert.equal(isAllowedBackendRoute('/api/v1/inventario/lotes/12/consumos', 'POST'), false);
  assert.equal(isAllowedBackendRoute('/api/v1/admin/roles', 'GET'), true);
  assert.equal(isAllowedBackendRoute('/api/v1/admin/roles', 'PATCH'), false);
  assert.equal(isAllowedBackendRoute('/api/v1/ventas/ventas/lotes', 'GET'), true);
  assert.equal(isAllowedBackendRoute('/api/v1/ventas/ventas/lotes', 'POST'), false);
  assert.equal(isAllowedBackendRoute('/api/v1/ventas/ventas/lotes/1', 'GET'), false);
  assert.equal(
    isAllowedBackendRoute('/api/v1/ventas/ventas/resumen-clientes', 'GET'),
    true,
  );
  assert.equal(
    isAllowedBackendRoute('/api/v1/ventas/ventas/resumen-clientes', 'POST'),
    false,
  );
  assert.equal(
    isAllowedBackendRoute('/api/v1/ventas/ventas/resumen-clientes/1', 'GET'),
    false,
  );
  assert.equal(
    isAllowedBackendRoute('/api/v1/ventas/ventas/42/pagos/9/anular', 'POST'),
    true,
  );
  assert.equal(
    isAllowedBackendRoute('/api/v1/ventas/ventas/42/pagos/9/anular', 'GET'),
    false,
  );
  assert.equal(isAllowedBackendRoute('/api/public/v1/products', 'GET'), false);
});

test('GET /api/backend/api/v1/ventas/ventas/resumen-clientes forwards the grouped history query', async () => {
  installBackendEnv();
  mockFetch(() => jsonResponse({ items: [], totalGrupos: 0, totalVentas: 0 }));

  const response = await GET(
    request(
      'api/v1/ventas/ventas/resumen-clientes?sinCliente=true&ordenarPor=total&direccion=desc&pagina=1&tamanoPagina=25',
      {
        headers: {
          cookie: 'pc_at=session-token',
          origin: 'http://localhost:3010',
        },
      },
    ),
    context(['api', 'v1', 'ventas', 'ventas', 'resumen-clientes']),
  );

  assert.equal(response.status, 200);
  assert.equal(calls.length, 1);
  assert.equal(
    calls[0].url,
    'http://api.internal:8080/api/v1/ventas/ventas/resumen-clientes?sinCliente=true&ordenarPor=total&direccion=desc&pagina=1&tamanoPagina=25',
  );
  assert.equal(calls[0].init.method, 'GET');
  const upstream = new Headers(calls[0].init.headers);
  assert.equal(upstream.get('cookie'), 'pc_at=session-token');
});

test('POST /api/backend/api/v1/ventas/ventas/42/pagos/9/anular forwards the annulment request', async () => {
  installBackendEnv();
  mockFetch(() => new Response(null, { status: 204 }));

  const response = await POST(
    request('api/v1/ventas/ventas/42/pagos/9/anular', {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
        cookie: 'pc_at=session-token; pc_csrf=csrf-token',
        'x-csrf': 'csrf-token',
      },
      body: JSON.stringify({ motivo: 'Pago duplicado' }),
    }),
    context(['api', 'v1', 'ventas', 'ventas', '42', 'pagos', '9', 'anular']),
  );

  assert.equal(response.status, 204);
  assert.equal(calls.length, 1);
  assert.equal(
    calls[0].url,
    'http://api.internal:8080/api/v1/ventas/ventas/42/pagos/9/anular',
  );
  assert.equal(calls[0].init.method, 'POST');
  const upstream = new Headers(calls[0].init.headers);
  assert.equal(upstream.get('cookie'), 'pc_at=session-token; pc_csrf=csrf-token');
  assert.equal(upstream.get('x-csrf'), 'csrf-token');
  assert.deepEqual(
    JSON.parse(new TextDecoder().decode(calls[0].init.body as Uint8Array)),
    { motivo: 'Pago duplicado' },
  );
});

test('backend proxy rejects cross-origin requests without emitting CORS', async () => {
  installBackendEnv();
  mockFetch(() => jsonResponse({ ok: true }));

  const response = await POST(
    request('api/v1/auth/login', {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
        origin: 'https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io',
        'sec-fetch-site': 'same-site',
      },
      body: '{}',
    }),
    context(['api', 'v1', 'auth', 'login']),
  );

  assert.equal(response.status, 403);
  assert.equal(response.headers.get('access-control-allow-origin'), null);
  assert.equal(calls.length, 0);
});

test('backend proxy enforces request body size and returns 504 on upstream timeout', async () => {
  installBackendEnv();
  mockFetch(() => jsonResponse({ ok: true }));

  const oversized = await POST(
    request('api/v1/auth/login', {
      method: 'POST',
      headers: { 'content-type': 'application/json', origin: 'http://localhost:3010' },
      body: 'a'.repeat(BACKEND_PROXY_JSON_BODY_LIMIT + 1),
    }),
    context(['api', 'v1', 'auth', 'login']),
  );
  assert.equal(oversized.status, 413);
  assert.equal(calls.length, 0);

  installBackendEnv();
  mockFetch(() => Promise.reject(new DOMException('Aborted', 'AbortError')));
  const timeout = await GET(
    request('api/v1/auth/me', { headers: { cookie: 'pc_at=token' } }),
    context(['api', 'v1', 'auth', 'me']),
  );
  assert.equal(timeout.status, 504);
  assert.equal(timeout.headers.get('access-control-allow-origin'), null);
});

test('stripCookieDomain removes only the Domain attribute', () => {
  assert.equal(
    stripCookieDomain('pc_at=abc; Path=/; Domain=.example.com; HttpOnly; SameSite=Lax'),
    'pc_at=abc; Path=/; HttpOnly; SameSite=Lax',
  );
  assert.equal(
    stripCookieDomain('pc_csrf=xyz; domain=example.com; Secure'),
    'pc_csrf=xyz; Secure',
  );
});
