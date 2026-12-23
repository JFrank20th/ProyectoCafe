import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';
import { createServer, type IncomingMessage, type ServerResponse } from 'node:http';
import type { AddressInfo } from 'node:net';
import test from 'node:test';

import { GET as getPublicOrder } from '../app/api/public/orders/[code]/route';
import { POST as postPublicOrder } from '../app/api/public/orders/route';
import { GET as getPublicProducts } from '../app/api/public/products/route';
import type { PublicProduct, PublicSite } from '../lib/api/types';
import {
  addCartItem,
  toCartCatalog,
  updateCartItemQuantity,
  validateCart,
} from '../lib/cart';
import {
  buildOrderRequest,
  createEmptyCheckoutForm,
  generateIdempotencyKey,
  loadOrderToken,
  saveOrderToken,
  validateCheckoutForm,
} from '../lib/orders';
import { resetBffRateLimits } from '../lib/server/bff';

type FakeOrder = {
  id: number;
  codigoPublico: string;
  tokenConsulta: string | null;
  tokenConsultaExpiraEn: string;
  estado: string;
  estadoPago: string;
  clienteNombre: string;
  clienteEmail: string;
  clienteTelefono: string;
  metodoEntrega: string;
  metodoPago: string;
  moneda: string;
  subtotal: number;
  envio: number;
  total: number;
  idempotencyKey: string;
  creadoEn: string;
  actualizadoEn: string | null;
  items: Array<{
    nombreProducto: string;
    slugProducto: string;
    presentacionGramos: number;
    molienda: string;
    precioUnitario: number;
    cantidad: number;
    subtotal: number;
  }>;
};

type CapturedUpstream = {
  method: string;
  url: string;
  headers: IncomingMessage['headers'];
  body: string;
};

class MemoryStorage {
  private readonly values = new Map<string, string>();

  get length(): number {
    return this.values.size;
  }

  clear(): void {
    this.values.clear();
  }

  getItem(key: string): string | null {
    return this.values.get(key) ?? null;
  }

  key(index: number): string | null {
    return [...this.values.keys()][index] ?? null;
  }

  removeItem(key: string): void {
    this.values.delete(key);
  }

  setItem(key: string, value: string): void {
    this.values.set(key, value);
  }
}

const ADMIN_COOKIE = 'pc_at=admin-session; pc_csrf=csrf-value';

async function startFakePcApi() {
  const captured: CapturedUpstream[] = [];
  const state: {
    price: number;
    stock: number;
    site: PublicSite;
    orders: FakeOrder[];
    nextOrderId: number;
  } = {
    price: 42000,
    stock: 10,
    site: {
      tarifaEnvio: 12000,
      umbralEnvioGratis: 150000,
      habilitarRecogida: true,
      contactoEmail: 'hola@grieta.test',
      whatsApp: '3000000000',
      telefono: null,
      instagramUrl: null,
      facebookUrl: null,
      tikTokUrl: null,
      textoLegalPrivacidad: null,
      textoLegalTerminos: null,
      textoLegalEnvios: null,
      seoTituloGlobal: null,
      seoDescripcionGlobal: null,
    },
    orders: [],
    nextOrderId: 1,
  };

  function product(): PublicProduct {
    return {
      productoPublicoId: 1,
      slug: 'huila-demo',
      nombre: 'Café Huila Demo',
      tituloEditorial: 'Microlote de la montaña',
      resumen: 'Café de origen con notas florales.',
      historia: null,
      notasCata: 'Jazmín, panela, cítricos.',
      alturaMsnm: 1750,
      variedadTexto: 'Castillo',
      proceso: 'Lavado',
      cosecha: '2026',
      tueste: 'Medio',
      finca: 'La Esperanza',
      region: 'Huila',
      productorPublico: 'Familia caficultora',
      destacado: true,
      orden: 1,
      seoTitle: null,
      seoDescription: null,
      precioDesde: state.price,
      variantes: [
        {
          productoPublicoVarianteId: 10,
          presentacionGramos: 250,
          molienda: 'GranoEntero',
          precio: state.price,
          sku: 'HUE-250-GE',
          activo: true,
          stockPublico: state.stock,
        },
      ],
    };
  }

  function orderSummary(order: FakeOrder) {
    return {
      pedidoPublicoId: order.id,
      codigoPublico: order.codigoPublico,
      estado: order.estado,
      estadoPago: order.estadoPago,
      clienteNombre: order.clienteNombre,
      clienteEmail: order.clienteEmail,
      clienteTelefono: order.clienteTelefono,
      moneda: order.moneda,
      total: order.total,
      ventaId: null,
      creadoEn: order.creadoEn,
      actualizadoEn: order.actualizadoEn,
    };
  }

  function orderStatus(order: FakeOrder) {
    return {
      codigoPublico: order.codigoPublico,
      estado: order.estado,
      estadoPago: order.estadoPago,
      metodoEntrega: order.metodoEntrega,
      metodoPago: order.metodoPago,
      moneda: order.moneda,
      subtotal: order.subtotal,
      envio: order.envio,
      total: order.total,
      creadoEn: order.creadoEn,
      actualizadoEn: order.actualizadoEn,
      items: order.items,
    };
  }

  function createResponse(order: FakeOrder, token: string | null, replay: boolean) {
    return {
      pedidoPublicoId: order.id,
      codigoPublico: order.codigoPublico,
      tokenConsulta: token,
      tokenConsultaExpiraEn: order.tokenConsultaExpiraEn,
      estado: order.estado,
      estadoPago: order.estadoPago,
      moneda: order.moneda,
      subtotal: order.subtotal,
      envio: order.envio,
      total: order.total,
      esReintentoIdempotente: replay,
      items: order.items,
    };
  }

  function sendJson(res: ServerResponse, status: number, body: unknown) {
    res.statusCode = status;
    res.setHeader('Content-Type', 'application/json; charset=utf-8');
    res.end(JSON.stringify(body));
  }

  function hasAdminCookie(req: IncomingMessage) {
    return (req.headers.cookie ?? '').includes('pc_at=admin-session');
  }

  const server = createServer(async (req, res) => {
    const chunks: Buffer[] = [];
    for await (const chunk of req) {
      chunks.push(Buffer.isBuffer(chunk) ? chunk : Buffer.from(chunk));
    }
    const body = Buffer.concat(chunks).toString('utf8');
    const url = new URL(req.url ?? '/', 'http://127.0.0.1');
    const method = req.method ?? 'GET';
    captured.push({ method, url: req.url ?? '', headers: req.headers, body });

    if (method === 'GET' && url.pathname === '/api/public/v1/site') {
      sendJson(res, 200, state.site);
      return;
    }

    if (method === 'GET' && url.pathname === '/api/public/v1/products') {
      sendJson(res, 200, {
        items: [product()],
        page: 1,
        pageSize: 48,
        total: 1,
        totalPages: 1,
      });
      return;
    }

    if (method === 'POST' && url.pathname === '/api/public/v1/orders') {
      const idempotencyKey = String(req.headers['idempotency-key'] ?? '').trim();
      if (!idempotencyKey) {
        sendJson(res, 400, {
          title: 'Validation',
          errors: { 'Idempotency-Key': ['La cabecera Idempotency-Key es requerida.'] },
        });
        return;
      }

      const existing = state.orders.find((order) => order.idempotencyKey === idempotencyKey);
      if (existing) {
        sendJson(res, 200, createResponse(existing, null, true));
        return;
      }

      const payload = JSON.parse(body) as {
        items: Array<{
          productoSlug: string;
          presentacionGramos: number;
          molienda: string;
          cantidad: number;
        }>;
        clienteNombre: string;
        clienteEmail: string;
        clienteTelefono: string;
        metodoEntrega: string;
        metodoPago: string;
        aceptaHabeasData: boolean;
      };

      if (!payload.aceptaHabeasData) {
        sendJson(res, 400, {
          title: 'Validation',
          errors: { AceptaHabeasData: ['Debes aceptar la política de Habeas Data.'] },
        });
        return;
      }

      const line = payload.items[0];
      if (!line || line.productoSlug !== 'huila-demo' || line.cantidad <= 0) {
        sendJson(res, 400, {
          title: 'Validation',
          errors: { Items: ['El pedido debe tener al menos un producto.'] },
        });
        return;
      }

      if (state.stock < line.cantidad) {
        sendJson(res, 409, {
          title: 'Conflicto',
          detail: 'No hay stock suficiente para Café Huila Demo.',
          status: 409,
        });
        return;
      }

      // El backend recalcula siempre con su precio vigente, ignorando lo que envíe el cliente.
      const price = state.price;
      const subtotal = price * line.cantidad;
      const envio =
        payload.metodoEntrega === 'Recogida' ||
        (state.site.umbralEnvioGratis > 0 && subtotal >= state.site.umbralEnvioGratis)
          ? 0
          : state.site.tarifaEnvio;
      const total = subtotal + envio;
      state.stock -= line.cantidad;

      const now = new Date('2026-12-22T15:00:00.000Z').toISOString();
      const token = randomBytes(32).toString('base64url');
      const order: FakeOrder = {
        id: state.nextOrderId++,
        codigoPublico: `GRT-${randomBytes(8).toString('hex').toUpperCase()}`,
        tokenConsulta: token,
        tokenConsultaExpiraEn: '2026-12-23T15:00:00.000Z',
        estado: 'Nuevo',
        estadoPago: 'Pendiente',
        clienteNombre: payload.clienteNombre,
        clienteEmail: payload.clienteEmail,
        clienteTelefono: payload.clienteTelefono,
        metodoEntrega: payload.metodoEntrega,
        metodoPago: payload.metodoPago,
        moneda: 'COP',
        subtotal,
        envio,
        total,
        idempotencyKey,
        creadoEn: now,
        actualizadoEn: null,
        items: [
          {
            nombreProducto: 'Café Huila Demo',
            slugProducto: 'huila-demo',
            presentacionGramos: line.presentacionGramos,
            molienda: line.molienda,
            precioUnitario: price,
            cantidad: line.cantidad,
            subtotal,
          },
        ],
      };
      state.orders.push(order);
      sendJson(res, 201, createResponse(order, token, false));
      return;
    }

    if (method === 'GET' && url.pathname.startsWith('/api/public/v1/orders/')) {
      const code = decodeURIComponent(url.pathname.split('/').pop() ?? '');
      const token = String(req.headers['x-order-token'] ?? '');
      const order = state.orders.find(
        (candidate) => candidate.codigoPublico === code && candidate.tokenConsulta === token,
      );
      if (!order) {
        res.statusCode = 404;
        res.end();
        return;
      }
      sendJson(res, 200, orderStatus(order));
      return;
    }

    if (url.pathname.startsWith('/api/v1/web/')) {
      if (!hasAdminCookie(req)) {
        res.statusCode = 401;
        res.end();
        return;
      }

      if (method === 'GET' && url.pathname === '/api/v1/web/orders') {
        const codigo = url.searchParams.get('codigo');
        const orders = codigo
          ? state.orders.filter((order) => order.codigoPublico === codigo)
          : state.orders;
        sendJson(res, 200, {
          items: orders.map(orderSummary),
          page: 1,
          pageSize: 50,
          total: orders.length,
          totalPages: orders.length > 0 ? 1 : 0,
        });
        return;
      }

      const stateMatch = /^\/api\/v1\/web\/orders\/(\d+)\/estado$/.exec(url.pathname);
      if (method === 'POST' && stateMatch) {
        const order = state.orders.find((candidate) => candidate.id === Number(stateMatch[1]));
        if (!order) {
          res.statusCode = 404;
          res.end();
          return;
        }
        const payload = JSON.parse(body) as { estado: string };
        if (order.estado === 'Cancelado' || order.estado === 'Entregado') {
          sendJson(res, 409, { detail: 'Transición de estado no permitida.' });
          return;
        }
        order.estado = payload.estado;
        order.actualizadoEn = new Date('2026-12-22T16:30:00.000Z').toISOString();
        res.statusCode = 204;
        res.end();
        return;
      }
    }

    res.statusCode = 404;
    res.end();
  });

  await new Promise<void>((resolve) => server.listen(0, '127.0.0.1', resolve));
  const address = server.address() as AddressInfo;
  const baseUrl = `http://127.0.0.1:${address.port}`;
  process.env.PC_WEB_API_URL = baseUrl;
  process.env.PC_WEB_PUBLIC_ORIGIN = 'http://localhost:3020';
  resetBffRateLimits();

  return {
    baseUrl,
    state,
    captured,
    async close() {
      await new Promise<void>((resolve) => server.close(() => resolve()));
      delete process.env.PC_WEB_API_URL;
      delete process.env.PC_WEB_PUBLIC_ORIGIN;
      resetBffRateLimits();
    },
  };
}

test('flujo completo: carrito → checkout BFF → /web/pedidos → cambio de estado → consulta pública', async () => {
  const api = await startFakePcApi();

  try {
    // 1. Catálogo inicial a través del BFF (mismo origen que usaría el navegador).
    const catalogResponse = await getPublicProducts(
      new Request('http://localhost:3020/api/public/products?page=1&pageSize=48', {
        headers: {
          Origin: 'http://localhost:3020',
          Cookie: ADMIN_COOKIE,
          Authorization: 'Bearer admin',
        },
      }),
    );
    assert.equal(catalogResponse.status, 200);
    const catalogData = (await catalogResponse.json()) as { items: PublicProduct[] };
    assert.equal(catalogData.items[0].variantes[0].precio, 42000);

    // 2. Carrito en cliente.
    const catalog = toCartCatalog(catalogData.items);
    const added = addCartItem(
      [],
      {
        productoPublicoId: 1,
        slug: 'huila-demo',
        nombre: 'Café Huila Demo',
        productoPublicoVarianteId: 10,
        presentacionGramos: 250,
        molienda: 'GranoEntero',
        precio: 42000,
        stockPublico: 10,
        cantidad: 1,
        proceso: 'Lavado',
      },
      catalog,
    );
    assert.equal(added.ok, true);
    if (!added.ok) return;
    const cartLines = updateCartItemQuantity(added.lines, 10, 2);

    // 3. El precio y stock cambian antes de confirmar; el checkout refresca por el BFF.
    api.state.price = 45000;
    api.state.stock = 3;
    const refreshedResponse = await getPublicProducts(
      new Request('http://localhost:3020/api/public/products?page=1&pageSize=48', {
        headers: { Origin: 'http://localhost:3020', Cookie: ADMIN_COOKIE },
      }),
    );
    const refreshedData = (await refreshedResponse.json()) as { items: PublicProduct[] };
    const refreshedValidation = validateCart(cartLines, toCartCatalog(refreshedData.items));
    assert.equal(refreshedValidation.needsSync, true);
    assert.equal(refreshedValidation.subtotal, 90000);
    assert.equal(refreshedValidation.lines[0].precioUnitario, 45000);

    // 4. Checkout arma el payload y lo envía al BFF con Idempotency-Key.
    const form = {
      ...createEmptyCheckoutForm(),
      clienteNombre: 'María Clienta',
      clienteEmail: 'maria@example.com',
      clienteTelefono: '3001234567',
      metodoEntrega: 'Envio' as const,
      direccionEntrega: 'Calle 1 # 2-3',
      ciudad: 'Neiva',
      departamento: 'Huila',
      metodoPago: 'Contraentrega' as const,
      aceptaHabeasData: true,
    };
    assert.deepEqual(validateCheckoutForm(form), {});
    const payload = buildOrderRequest(form, refreshedValidation.linesActualizadas);
    const idempotencyKey = generateIdempotencyKey();
    const orderRequest = () =>
      new Request('http://localhost:3020/api/public/orders', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
          Origin: 'http://localhost:3020',
          'Idempotency-Key': idempotencyKey,
          'X-Forwarded-For': '203.0.113.44',
          // Simula cookies de administración presentes en el navegador: el BFF
          // no debe reenviarlas ni el cliente debe depender de ellas.
          Cookie: ADMIN_COOKIE,
          Authorization: 'Bearer admin-session',
        },
        body: JSON.stringify(payload),
      });

    const createdResponse = await postPublicOrder(orderRequest());
    assert.equal(createdResponse.status, 201);
    const created = (await createdResponse.json()) as {
      pedidoPublicoId: number;
      codigoPublico: string;
      tokenConsulta: string;
      tokenConsultaExpiraEn: string;
      subtotal: number;
      envio: number;
      total: number;
    };
    assert.equal(created.subtotal, 90000);
    assert.equal(created.envio, 12000);
    assert.equal(created.total, 102000);
    assert.ok(created.tokenConsulta.length >= 40);
    assert.equal(api.state.stock, 1);
    assert.equal(api.state.orders.length, 1);

    // 5. Doble envío con la misma Idempotency-Key no duplica pedido ni stock.
    const replayResponse = await postPublicOrder(orderRequest());
    assert.equal(replayResponse.status, 200);
    const replay = (await replayResponse.json()) as {
      codigoPublico: string;
      esReintentoIdempotente: boolean;
      tokenConsulta: string | null;
    };
    assert.equal(replay.codigoPublico, created.codigoPublico);
    assert.equal(replay.esReintentoIdempotente, true);
    assert.equal(replay.tokenConsulta, null);
    assert.equal(api.state.stock, 1);
    assert.equal(api.state.orders.length, 1);

    // 6. Se guarda el token en sessionStorage y la consulta pública usa X-Order-Token.
    const storage = new MemoryStorage();
    assert.equal(
      saveOrderToken(storage, created.codigoPublico, {
        token: created.tokenConsulta,
        expiresAt: created.tokenConsultaExpiraEn,
      }),
      true,
    );
    const stored = loadOrderToken(storage, created.codigoPublico);
    assert.equal(stored?.token, created.tokenConsulta);
    const token = stored?.token ?? '';

    const lookupRequest = () =>
      new Request(
        `http://localhost:3020/api/public/orders/${encodeURIComponent(created.codigoPublico)}`,
        {
          headers: {
            Origin: 'http://localhost:3020',
            'X-Order-Token': token,
            Cookie: ADMIN_COOKIE,
          },
        },
      );
    const publicLookup = await getPublicOrder(lookupRequest(), {
      params: Promise.resolve({ code: created.codigoPublico }),
    });
    assert.equal(publicLookup.status, 200);
    const publicOrder = (await publicLookup.json()) as { estado: string; total: number };
    assert.equal(publicOrder.estado, 'Nuevo');
    assert.equal(publicOrder.total, 102000);
    assert.equal(publicLookup.headers.get('referrer-policy'), 'no-referrer');
    assert.equal(publicLookup.headers.get('cache-control'), 'no-store');

    // 7. Equivalente a la bandeja /web/pedidos del Portal (cliente autenticado con cookie admin).
    const adminListResponse = await fetch(
      `${api.baseUrl}/api/v1/web/orders?codigo=${encodeURIComponent(created.codigoPublico)}`,
      { headers: { Cookie: ADMIN_COOKIE } },
    );
    assert.equal(adminListResponse.status, 200);
    const adminList = (await adminListResponse.json()) as {
      items: Array<{ pedidoPublicoId: number; codigoPublico: string; total: number; estado: string }>;
    };
    const listed = adminList.items.find((item) => item.codigoPublico === created.codigoPublico);
    assert.ok(listed);
    assert.equal(listed?.total, 102000);
    assert.equal(listed?.estado, 'Nuevo');

    const stateResponse = await fetch(
      `${api.baseUrl}/api/v1/web/orders/${listed?.pedidoPublicoId}/estado`,
      {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Cookie: ADMIN_COOKIE },
        body: JSON.stringify({ estado: 'Confirmado', nota: 'Confirmado en Portal' }),
      },
    );
    assert.equal(stateResponse.status, 204);

    // 8. La consulta pública refleja el cambio de estado del Portal.
    const updatedLookup = await getPublicOrder(lookupRequest(), {
      params: Promise.resolve({ code: created.codigoPublico }),
    });
    assert.equal(updatedLookup.status, 200);
    const updatedOrder = (await updatedLookup.json()) as {
      estado: string;
      actualizadoEn: string | null;
    };
    assert.equal(updatedOrder.estado, 'Confirmado');
    assert.ok(updatedOrder.actualizadoEn);

    // Un cliente sin cookie admin no puede acceder a la bandeja administrativa.
    const unauthorizedAdmin = await fetch(`${api.baseUrl}/api/v1/web/orders`);
    assert.equal(unauthorizedAdmin.status, 401);

    // 9. Conflicto de stock: 409 sin crear pedido.
    api.state.stock = 0;
    const conflictResponse = await postPublicOrder(
      new Request('http://localhost:3020/api/public/orders', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Origin: 'http://localhost:3020',
          'Idempotency-Key': 'key-sin-stock',
          Cookie: ADMIN_COOKIE,
        },
        body: JSON.stringify(payload),
      }),
    );
    assert.equal(conflictResponse.status, 409);
    const conflict = (await conflictResponse.json()) as { detail: string };
    assert.ok(conflict.detail.includes('stock'));
    assert.equal(api.state.orders.length, 1);

    // 10. Auditoría de tráfico: el BFF nunca llamó a endpoints admin ni reenvió cookies.
    const publicCalls = api.captured.filter((call) => call.url.startsWith('/api/public/v1/'));
    assert.ok(publicCalls.length >= 7);
    for (const call of publicCalls) {
      assert.equal(call.headers.cookie, undefined);
      assert.equal(call.headers.authorization, undefined);
      assert.ok(!call.url.includes(token), 'El token no debe ir en la URL');
    }

    const adminCalls = api.captured.filter((call) => call.url.startsWith('/api/v1/web/'));
    const authorizedAdminCalls = adminCalls.filter((call) =>
      (call.headers.cookie ?? '').includes('pc_at=admin-session'),
    );
    assert.ok(authorizedAdminCalls.length >= 2);
    // Solo la comprobación explícita sin cookie debe quedar sin autenticación;
    // el BFF nunca invoca rutas administrativas.
    assert.equal(adminCalls.length - authorizedAdminCalls.length, 1);

    assert.ok(
      api.captured.some(
        (call) =>
          call.url === `/api/public/v1/orders/${encodeURIComponent(created.codigoPublico)}` &&
          call.headers['x-order-token'] === token,
      ),
    );
  } finally {
    await api.close();
  }
});
