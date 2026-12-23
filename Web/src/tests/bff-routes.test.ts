import assert from 'node:assert/strict';
import { createServer, type IncomingMessage, type ServerResponse } from 'node:http';
import type { AddressInfo } from 'node:net';
import test from 'node:test';

import { GET as getOrder } from '../app/api/public/orders/[code]/route';
import { POST as createOrder } from '../app/api/public/orders/route';
import { GET as getProducts } from '../app/api/public/products/route';
import {
  BFF_ORDER_BODY_LIMIT,
  forwardToPublicApi,
  resetBffRateLimits,
} from '../lib/server/bff';

type CapturedRequest = {
  method: string;
  url: string;
  headers: IncomingMessage['headers'];
  body: string;
};

type MockHandler = (
  request: CapturedRequest,
  response: ServerResponse,
) => void | Promise<void>;

async function startMockApi(handler: MockHandler) {
  const captured: CapturedRequest[] = [];
  let activeHandler = handler;

  const server = createServer(async (req, res) => {
    const chunks: Buffer[] = [];
    for await (const chunk of req) {
      chunks.push(Buffer.isBuffer(chunk) ? chunk : Buffer.from(chunk));
    }
    const capturedRequest: CapturedRequest = {
      method: req.method ?? '',
      url: req.url ?? '',
      headers: req.headers,
      body: Buffer.concat(chunks).toString('utf8'),
    };
    captured.push(capturedRequest);
    try {
      await activeHandler(capturedRequest, res);
    } catch {
      if (!res.headersSent) {
        res.statusCode = 500;
      }
      res.end();
    }
  });

  await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
  const address = server.address() as AddressInfo;
  process.env.PC_WEB_API_URL = `http://127.0.0.1:${address.port}`;
  process.env.PC_WEB_PUBLIC_ORIGIN = 'http://localhost:3020';

  return {
    captured,
    setHandler(next: MockHandler) {
      activeHandler = next;
    },
    async close() {
      await new Promise<void>((resolve) => server.close(() => resolve()));
    },
  };
}

function jsonResponse(response: ServerResponse, status: number, body: unknown, headers?: Record<string, string>) {
  response.statusCode = status;
  response.setHeader('Content-Type', 'application/json; charset=utf-8');
  if (headers) {
    for (const [key, value] of Object.entries(headers)) {
      response.setHeader(key, value);
    }
  }
  response.end(JSON.stringify(body));
}

const ORDER_TOKEN = 'abcdefghijklmnopqrstuvwxyz0123456789ABCDEFG';

test.beforeEach(() => {
  resetBffRateLimits();
});

test.afterEach(() => {
  delete process.env.PC_WEB_API_URL;
  delete process.env.PC_WEB_PUBLIC_ORIGIN;
  resetBffRateLimits();
});

test('POST /api/public/orders reenvía al backend sin cookies ni Authorization y propaga estados', async () => {
  const mock = await startMockApi((req, res) => {
    jsonResponse(
      res,
      201,
      {
        pedidoPublicoId: 7,
        codigoPublico: 'GRT-ABCDEF0123456789',
        tokenConsulta: ORDER_TOKEN,
        tokenConsultaExpiraEn: '2026-12-23T12:00:00Z',
        estado: 'Nuevo',
        estadoPago: 'Pendiente',
        moneda: 'COP',
        subtotal: 42000,
        envio: 12000,
        total: 54000,
        esReintentoIdempotente: false,
        items: [],
      },
      { 'Set-Cookie': 'pc_at=admin-leak; HttpOnly', 'X-Internal': 'hidden' },
    );
  });

  try {
    const response = await createOrder(
      new Request('http://localhost:3020/api/public/orders', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
          Origin: 'http://localhost:3020',
          'Idempotency-Key': 'key-123',
          'X-Forwarded-For': '198.51.100.10, 203.0.113.7',
          Cookie: 'pc_at=admin-cookie; pc_csrf=csrf-cookie',
          Authorization: 'Bearer admin-token',
        },
        body: JSON.stringify({
          clienteNombre: 'María',
          items: [{ productoSlug: 'huila', presentacionGramos: 250, molienda: 'GranoEntero', cantidad: 1 }],
        }),
      }),
    );

    assert.equal(response.status, 201);
    const payload = (await response.json()) as { codigoPublico: string; tokenConsulta: string };
    assert.equal(payload.codigoPublico, 'GRT-ABCDEF0123456789');

    const upstream = mock.captured[0];
    assert.equal(upstream.method, 'POST');
    assert.equal(upstream.url, '/api/public/v1/orders');
    assert.equal(upstream.headers['idempotency-key'], 'key-123');
    assert.equal(upstream.headers['x-forwarded-for'], '203.0.113.7');
    assert.equal(upstream.headers.cookie, undefined);
    assert.equal(upstream.headers.authorization, undefined);
    assert.equal(upstream.headers['content-type'], 'application/json');

    assert.equal(response.headers.get('referrer-policy'), 'no-referrer');
    assert.equal(response.headers.get('cache-control'), 'no-store');
    assert.equal(response.headers.get('x-content-type-options'), 'nosniff');
    assert.equal(response.headers.get('set-cookie'), null);
    assert.equal(response.headers.get('x-internal'), null);
    assert.equal(response.headers.get('access-control-allow-origin'), null);
  } finally {
    await mock.close();
  }
});

test('POST /api/public/orders valida origen, tamaño, JSON, tipo e Idempotency-Key', async () => {
  const mock = await startMockApi((_req, res) => {
    jsonResponse(res, 200, { ok: true });
  });

  try {
    const baseUrl = 'http://localhost:3020/api/public/orders';
    const validBody = JSON.stringify({ items: [] });

    const crossOrigin = await createOrder(
      new Request(baseUrl, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Idempotency-Key': 'key',
          Origin: 'https://evil.example',
        },
        body: validBody,
      }),
    );
    assert.equal(crossOrigin.status, 403);

    const missingKey = await createOrder(
      new Request(baseUrl, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Origin: 'http://localhost:3020' },
        body: validBody,
      }),
    );
    assert.equal(missingKey.status, 400);

    const wrongContentType = await createOrder(
      new Request(baseUrl, {
        method: 'POST',
        headers: {
          'Content-Type': 'text/plain',
          'Idempotency-Key': 'key',
          Origin: 'http://localhost:3020',
        },
        body: validBody,
      }),
    );
    assert.equal(wrongContentType.status, 415);

    const invalidJson = await createOrder(
      new Request(baseUrl, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Idempotency-Key': 'key',
          Origin: 'http://localhost:3020',
        },
        body: '{no-json',
      }),
    );
    assert.equal(invalidJson.status, 400);

    const oversized = await createOrder(
      new Request(baseUrl, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Idempotency-Key': 'key',
          Origin: 'http://localhost:3020',
        },
        body: JSON.stringify({ data: 'a'.repeat(BFF_ORDER_BODY_LIMIT + 100) }),
      }),
    );
    assert.equal(oversized.status, 413);

    assert.equal(mock.captured.length, 0);
  } finally {
    await mock.close();
  }
});

test('POST /api/public/orders conserva el 409 de stock del backend', async () => {
  const mock = await startMockApi((_req, res) => {
    jsonResponse(res, 409, {
      title: 'Conflicto',
      detail: 'No hay stock suficiente para Café Huila.',
      status: 409,
    });
  });

  try {
    const response = await createOrder(
      new Request('http://localhost:3020/api/public/orders', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'Idempotency-Key': 'key-stock',
          Origin: 'http://localhost:3020',
        },
        body: JSON.stringify({ items: [] }),
      }),
    );
    assert.equal(response.status, 409);
    const body = (await response.json()) as { detail: string };
    assert.equal(body.detail, 'No hay stock suficiente para Café Huila.');
    assert.equal(response.headers.get('cache-control'), 'no-store');
  } finally {
    await mock.close();
  }
});

test('forwardToPublicApi devuelve 504 si el backend excede el tiempo límite', async () => {
  const mock = await startMockApi(async (_req, res) => {
    await new Promise((resolve) => setTimeout(resolve, 120));
    jsonResponse(res, 200, { ok: true });
  });

  try {
    const response = await forwardToPublicApi({
      path: '/orders/GRT-ABC',
      method: 'GET',
      timeoutMs: 20,
    });
    assert.equal(response.status, 504);
    const body = (await response.json()) as { title: string };
    assert.equal(body.title, 'Tiempo de espera agotado');
  } finally {
    await mock.close();
  }
});

test('GET /api/public/orders/[code] envía X-Order-Token al backend y protege la respuesta', async () => {
  const mock = await startMockApi((req, res) => {
    if (req.headers['x-order-token'] !== ORDER_TOKEN) {
      res.statusCode = 404;
      res.end();
      return;
    }
    jsonResponse(res, 200, {
      codigoPublico: 'GRT-ABC123',
      estado: 'Nuevo',
      estadoPago: 'Pendiente',
      metodoEntrega: 'Envio',
      metodoPago: 'Contraentrega',
      moneda: 'COP',
      subtotal: 42000,
      envio: 12000,
      total: 54000,
      creadoEn: '2026-12-22T12:00:00Z',
      actualizadoEn: null,
      items: [],
    });
  });

  const logged: string[] = [];
  const originalConsole = {
    log: console.log,
    info: console.info,
    warn: console.warn,
    error: console.error,
    debug: console.debug,
  };
  console.log = (...args: unknown[]) => logged.push(args.map(String).join(' '));
  console.info = (...args: unknown[]) => logged.push(args.map(String).join(' '));
  console.warn = (...args: unknown[]) => logged.push(args.map(String).join(' '));
  console.error = (...args: unknown[]) => logged.push(args.map(String).join(' '));
  console.debug = (...args: unknown[]) => logged.push(args.map(String).join(' '));

  try {
    const response = await getOrder(
      new Request('http://localhost:3020/api/public/orders/GRT-ABC123', {
        method: 'GET',
        headers: {
          Origin: 'http://localhost:3020',
          'X-Order-Token': ORDER_TOKEN,
          Cookie: 'pc_at=admin-cookie',
          Authorization: 'Bearer admin-token',
        },
      }),
      { params: Promise.resolve({ code: 'GRT-ABC123' }) },
    );

    assert.equal(response.status, 200);
    const upstream = mock.captured[0];
    assert.equal(upstream.method, 'GET');
    assert.equal(upstream.url, '/api/public/v1/orders/GRT-ABC123');
    assert.equal(upstream.headers['x-order-token'], ORDER_TOKEN);
    assert.equal(upstream.headers.cookie, undefined);
    assert.equal(upstream.headers.authorization, undefined);
    assert.ok(!upstream.url.includes(ORDER_TOKEN));

    assert.equal(response.headers.get('referrer-policy'), 'no-referrer');
    assert.equal(response.headers.get('cache-control'), 'no-store');
    assert.equal(response.headers.get('x-content-type-options'), 'nosniff');
    assert.equal(response.headers.get('access-control-allow-origin'), null);
    assert.ok(!logged.join('\n').includes(ORDER_TOKEN));
  } finally {
    console.log = originalConsole.log;
    console.info = originalConsole.info;
    console.warn = originalConsole.warn;
    console.error = originalConsole.error;
    console.debug = originalConsole.debug;
    await mock.close();
  }
});

test('GET /api/public/orders/[code] valida código/token y aplica rate limit', async () => {
  const mock = await startMockApi((_req, res) => {
    jsonResponse(res, 200, {
      codigoPublico: 'GRT-ABC123',
      estado: 'Nuevo',
      estadoPago: 'Pendiente',
      metodoEntrega: 'Envio',
      metodoPago: 'Contraentrega',
      moneda: 'COP',
      subtotal: 1,
      envio: 0,
      total: 1,
      creadoEn: '2026-12-22T12:00:00Z',
      actualizadoEn: null,
      items: [],
    });
  });

  try {
    const invalidCode = await getOrder(
      new Request('http://localhost:3020/api/public/orders/..', {
        headers: { 'X-Order-Token': ORDER_TOKEN },
      }),
      { params: Promise.resolve({ code: '../etc' }) },
    );
    assert.equal(invalidCode.status, 400);

    const missingToken = await getOrder(
      new Request('http://localhost:3020/api/public/orders/GRT-ABC123'),
      { params: Promise.resolve({ code: 'GRT-ABC123' }) },
    );
    assert.equal(missingToken.status, 400);

    const invalidToken = await getOrder(
      new Request('http://localhost:3020/api/public/orders/GRT-ABC123', {
        headers: { 'X-Order-Token': 'short' },
      }),
      { params: Promise.resolve({ code: 'GRT-ABC123' }) },
    );
    assert.equal(invalidToken.status, 400);
    assert.equal(mock.captured.length, 0);

    const makeRequest = () =>
      new Request('http://localhost:3020/api/public/orders/GRT-ABC123', {
        headers: {
          'X-Order-Token': ORDER_TOKEN,
          'X-Forwarded-For': '198.51.100.20',
        },
      });
    for (let index = 0; index < 30; index += 1) {
      const ok = await getOrder(makeRequest(), { params: Promise.resolve({ code: 'GRT-ABC123' }) });
      assert.equal(ok.status, 200);
    }
    const limited = await getOrder(makeRequest(), { params: Promise.resolve({ code: 'GRT-ABC123' }) });
    assert.equal(limited.status, 429);
    assert.ok(Number(limited.headers.get('retry-after')) >= 1);
    assert.equal(mock.captured.length, 30);
  } finally {
    await mock.close();
  }
});

test('GET /api/public/products filtra la query permitida y no reenvía cookies', async () => {
  const mock = await startMockApi((_req, res) => {
    jsonResponse(res, 200, { items: [], page: 2, pageSize: 24, total: 0, totalPages: 0 });
  });

  try {
    const response = await getProducts(
      new Request(
        'http://localhost:3020/api/public/products?page=2&pageSize=24&proceso=Lavado&busqueda=huila&destacado=true&extra=1&cookie=bad',
        {
          headers: {
            Origin: 'http://localhost:3020',
            Cookie: 'pc_at=admin-cookie',
            Authorization: 'Bearer admin',
          },
        },
      ),
    );
    assert.equal(response.status, 200);
    const upstream = mock.captured[0];
    assert.equal(upstream.method, 'GET');
    assert.equal(
      upstream.url,
      '/api/public/v1/products?page=2&pageSize=24&proceso=Lavado&busqueda=huila&destacado=true',
    );
    assert.equal(upstream.headers.cookie, undefined);
    assert.equal(upstream.headers.authorization, undefined);
    assert.equal(response.headers.get('cache-control'), 'no-store');
    assert.equal(response.headers.get('access-control-allow-origin'), null);
  } finally {
    await mock.close();
  }
});
