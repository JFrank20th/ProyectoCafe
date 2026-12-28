import assert from 'node:assert/strict';
import test from 'node:test';

import type { PublicProduct, PublicSite } from '../lib/api/types';
import {
  addCartItem,
  toCartCatalog,
  updateCartItemQuantity,
  validateCart,
} from '../lib/cart';
import {
  buildOrderError,
  buildOrderRequest,
  buildOrderTotals,
  buildWhatsAppOrderUrl,
  calculateShipping,
  createEmptyCheckoutForm,
  fetchCatalogViaBff,
  generateIdempotencyKey,
  getOrderStatusDescription,
  getOrderStepIndex,
  hasCheckoutErrors,
  isCreateOrderResponse,
  isPublicOrderStatus,
  isStoredOrderTokenExpired,
  isValidOrderCode,
  isValidOrderToken,
  loadOrderToken,
  mapApiFieldErrorsToCheckout,
  normalizeWhatsAppNumber,
  orderStatusBffPath,
  orderTokenStorageKey,
  removeOrderToken,
  saveOrderToken,
  validateCheckoutForm,
} from '../lib/orders';

const SITE: Pick<PublicSite, 'tarifaEnvio' | 'umbralEnvioGratis'> = {
  tarifaEnvio: 12000,
  umbralEnvioGratis: 150000,
};

function makeProduct(overrides: Partial<PublicProduct> = {}): PublicProduct {
  return {
    productoPublicoId: 1,
    slug: 'huila-demo',
    nombre: 'Café Huila Demo',
    tituloEditorial: null,
    resumen: null,
    historia: null,
    notasCata: null,
    alturaMsnm: null,
    variedadTexto: null,
    proceso: 'Lavado',
    cosecha: null,
    tueste: null,
    finca: null,
    region: null,
    productorPublico: null,
    destacado: false,
    orden: 1,
    seoTitle: null,
    seoDescription: null,
    precioDesde: 42000,
    variantes: [
      {
        productoPublicoVarianteId: 10,
        presentacionGramos: 250,
        molienda: 'GranoEntero',
        precio: 42000,
        sku: 'DEMO-250',
        activo: true,
        stockPublico: 10,
      },
    ],
    ...overrides,
  };
}

function validForm() {
  return {
    ...createEmptyCheckoutForm(),
    clienteNombre: '  María Clienta  ',
    clienteEmail: '  maria@example.com ',
    clienteTelefono: '300 123 4567',
    direccionEntrega: ' Calle 1 # 2-3 ',
    ciudad: ' Neiva ',
    departamento: ' Huila ',
    notas: '  Dejar en portería  ',
    aceptaHabeasData: true,
  };
}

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

test('calculateShipping respeta recogida, tarifa plana y umbral de envío gratis', () => {
  assert.equal(
    calculateShipping({ metodoEntrega: 'Recogida', subtotal: 10000, ...SITE }),
    0,
  );
  assert.equal(
    calculateShipping({ metodoEntrega: 'Envio', subtotal: 50000, ...SITE }),
    12000,
  );
  assert.equal(
    calculateShipping({ metodoEntrega: 'Envio', subtotal: 150000, ...SITE }),
    0,
  );
  assert.equal(
    calculateShipping({ metodoEntrega: 'Envio', subtotal: 150000, tarifaEnvio: 8000, umbralEnvioGratis: 0 }),
    8000,
  );

  const totals = buildOrderTotals({
    subtotal: 90000,
    metodoEntrega: 'Envio',
    site: SITE,
  });
  assert.deepEqual(totals, { subtotal: 90000, envio: 12000, total: 102000 });
});

test('validateCheckoutForm exige contacto, dirección de envío y Habeas Data', () => {
  const emptyErrors = validateCheckoutForm(createEmptyCheckoutForm());
  assert.ok(emptyErrors.clienteNombre);
  assert.ok(emptyErrors.clienteEmail);
  assert.ok(emptyErrors.clienteTelefono);
  assert.ok(emptyErrors.direccionEntrega);
  assert.ok(emptyErrors.ciudad);
  assert.ok(emptyErrors.departamento);
  assert.ok(emptyErrors.aceptaHabeasData);
  assert.equal(hasCheckoutErrors(emptyErrors), true);

  const form = validForm();
  assert.deepEqual(validateCheckoutForm(form), {});

  const pickup = {
    ...form,
    metodoEntrega: 'Recogida' as const,
    direccionEntrega: '',
    ciudad: '',
    departamento: '',
  };
  assert.deepEqual(validateCheckoutForm(pickup, { habilitarRecogida: true }), {});
  assert.ok(validateCheckoutForm(pickup, { habilitarRecogida: false }).metodoEntrega);

  assert.ok(validateCheckoutForm({ ...form, clienteEmail: 'no-es-correo' }).clienteEmail);
  assert.ok(validateCheckoutForm({ ...form, clienteTelefono: 'abc' }).clienteTelefono);
  assert.ok(validateCheckoutForm({ ...form, notas: 'x'.repeat(501) }).notas);
});

test('buildOrderRequest normaliza campos y arma solo el payload permitido', () => {
  const form = {
    ...validForm(),
    clienteDocumento: ' 12345 ',
    codigoPostal: ' 410001 ',
    honeypot: '',
  };
  const payload = buildOrderRequest(
    form,
    [
      {
        slug: 'Huila-Demo',
        presentacionGramos: 250,
        molienda: 'GranoEntero',
        cantidad: 2,
      },
    ],
    { source: ' instagram ', medium: null, campaign: ' lanzamiento ' },
  );

  assert.deepEqual(payload.items, [
    {
      productoSlug: 'huila-demo',
      presentacionGramos: 250,
      molienda: 'GranoEntero',
      cantidad: 2,
    },
  ]);
  assert.equal(payload.clienteNombre, 'María Clienta');
  assert.equal(payload.clienteEmail, 'maria@example.com');
  assert.equal(payload.clienteDocumento, '12345');
  assert.equal(payload.direccionEntrega, 'Calle 1 # 2-3');
  assert.equal(payload.ciudad, 'Neiva');
  assert.equal(payload.departamento, 'Huila');
  assert.equal(payload.codigoPostal, '410001');
  assert.equal(payload.notas, 'Dejar en portería');
  assert.equal(payload.aceptaHabeasData, true);
  assert.equal(payload.honeypot, '');
  assert.equal(payload.utmSource, 'instagram');
  assert.equal(payload.utmMedium, undefined);
  assert.equal(payload.utmCampaign, 'lanzamiento');

  const pickup = buildOrderRequest(
    {
      ...validForm(),
      metodoEntrega: 'Recogida',
      direccionEntrega: 'Calle 1',
      ciudad: 'Neiva',
      departamento: 'Huila',
    },
    [{ slug: 'huila-demo', presentacionGramos: 250, molienda: 'V60', cantidad: 1 }],
  );
  assert.equal(pickup.direccionEntrega, undefined);
  assert.equal(pickup.ciudad, undefined);
  assert.equal(pickup.departamento, undefined);
});

test('el flujo de carrito + refresco de catálogo detecta precio y stock actualizados', () => {
  const initial = makeProduct();
  const catalog = toCartCatalog([initial]);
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
    },
    catalog,
  );
  assert.equal(added.ok, true);
  if (!added.ok) return;

  const lines = updateCartItemQuantity(added.lines, 10, 3);
  const updated = makeProduct({
    precioDesde: 45000,
    variantes: [{ ...initial.variantes[0], precio: 45000, stockPublico: 2 }],
  });
  const validation = validateCart(lines, toCartCatalog([updated]));
  assert.equal(validation.needsSync, true);
  assert.equal(validation.lines[0].precioUnitario, 45000);
  assert.equal(validation.lines[0].cantidad, 2);
  assert.equal(validation.lines[0].cantidadAjustada, true);
  assert.equal(validation.subtotal, 90000);
  assert.equal(validation.linesActualizadas[0].cantidad, 2);
  assert.equal(validation.linesActualizadas[0].stockPublico, 2);
});

test('token de consulta se guarda en sessionStorage, valida y expira', () => {
  const storage = new MemoryStorage();
  const token = 'abcdefghijklmnopqrstuvwxyz0123456789ABCDEFG';
  assert.equal(isValidOrderToken(token), true);
  assert.equal(isValidOrderToken('corto'), false);
  assert.equal(isValidOrderCode('GRT-0123456789ABCDEF'), true);
  assert.equal(isValidOrderCode('../otro'), false);

  assert.equal(
    saveOrderToken(storage, 'grt-0123456789abcdef', {
      token,
      expiresAt: '2026-12-23T12:00:00Z',
    }),
    true,
  );
  assert.equal(orderTokenStorageKey('grt-0123456789abcdef'), `grieta:order-token:v1:GRT-0123456789ABCDEF`);
  const loaded = loadOrderToken(storage, 'GRT-0123456789ABCDEF');
  assert.deepEqual(loaded, { token, expiresAt: '2026-12-23T12:00:00Z' });
  assert.equal(
    isStoredOrderTokenExpired(loaded, new Date('2026-12-24T00:00:00Z').getTime()),
    true,
  );
  assert.equal(
    isStoredOrderTokenExpired(loaded, new Date('2026-12-22T00:00:00Z').getTime()),
    false,
  );

  removeOrderToken(storage, 'GRT-0123456789ABCDEF');
  assert.equal(loadOrderToken(storage, 'GRT-0123456789ABCDEF'), null);
});

test('isStoredOrderTokenExpired interpreta instantes ISO con Z u offset', () => {
  const zEntry = { expiresAt: '2026-12-23T12:00:00Z' };
  assert.equal(
    isStoredOrderTokenExpired(zEntry, new Date('2026-12-23T11:59:59Z').getTime()),
    false,
  );
  assert.equal(
    isStoredOrderTokenExpired(zEntry, new Date('2026-12-23T12:00:00Z').getTime()),
    true,
  );

  const offsetEntry = { expiresAt: '2026-12-23T07:00:00-05:00' };
  assert.equal(
    isStoredOrderTokenExpired(offsetEntry, new Date('2026-12-23T11:59:59Z').getTime()),
    false,
  );
  assert.equal(
    isStoredOrderTokenExpired(offsetEntry, new Date('2026-12-23T12:00:00Z').getTime()),
    true,
  );

  assert.equal(
    isStoredOrderTokenExpired({ expiresAt: 'no-es-fecha' }, Date.now()),
    false,
  );
  assert.equal(isStoredOrderTokenExpired(null, Date.now()), false);
});

test('el enlace de WhatsApp solo incluye el código público y no el token', () => {
  assert.equal(normalizeWhatsAppNumber('300 000 0000'), '573000000000');
  assert.equal(normalizeWhatsAppNumber('+57 300 000 0000'), '573000000000');
  assert.equal(normalizeWhatsAppNumber('123'), null);

  const url = buildWhatsAppOrderUrl('3000000000', 'GRT-ABC123');
  assert.ok(url?.startsWith('https://wa.me/573000000000?text='));
  assert.ok(url?.includes('GRT-ABC123'));
  assert.ok(!url?.includes('token'));
  assert.equal(buildWhatsAppOrderUrl(null, 'GRT-ABC123'), null);
});

test('buildOrderError interpreta 409, 400, 429 y 404 del BFF/API', () => {
  const conflict = buildOrderError(
    409,
    JSON.stringify({ title: 'Conflicto', detail: 'No hay stock suficiente para Café.' }),
  );
  assert.equal(conflict.kind, 'stock');
  assert.equal(conflict.message, 'No hay stock suficiente para Café.');

  const validation = buildOrderError(
    400,
    JSON.stringify({
      title: 'One or more validation errors occurred.',
      errors: {
        ClienteEmail: ['El correo electrónico no es válido.'],
        Items: ['El pedido debe tener al menos un producto.'],
      },
    }),
  );
  assert.equal(validation.kind, 'validation');
  assert.equal(validation.message, 'El correo electrónico no es válido.');
  const mapped = mapApiFieldErrorsToCheckout(validation.fieldErrors);
  assert.equal(mapped.formErrors.clienteEmail, 'El correo electrónico no es válido.');
  assert.deepEqual(mapped.generalErrors, ['El pedido debe tener al menos un producto.']);

  const limited = buildOrderError(429, '', undefined, '45');
  assert.equal(limited.kind, 'rate-limit');
  assert.equal(limited.retryAfterSeconds, 45);

  const notFound = buildOrderError(404, '');
  assert.equal(notFound.kind, 'not-found');
  assert.ok(notFound.message.includes('expiró'));
});

test('helpers de estado y guardas de respuesta', () => {
  assert.equal(getOrderStepIndex('Nuevo'), 0);
  assert.equal(getOrderStepIndex('Enviado'), 3);
  assert.equal(getOrderStepIndex('Cancelado'), -1);
  assert.ok(getOrderStatusDescription('Nuevo', 'Transferencia').includes('transferencia'));
  assert.ok(getOrderStatusDescription('Cancelado').includes('cancelado'));
  assert.equal(orderStatusBffPath('GRT-ABC'), '/api/public/orders/GRT-ABC');

  const response = {
    pedidoPublicoId: 1,
    codigoPublico: 'GRT-ABC',
    tokenConsulta: 'x'.repeat(43),
    tokenConsultaExpiraEn: '2026-12-23T12:00:00Z',
    estado: 'Nuevo',
    estadoPago: 'Pendiente',
    moneda: 'COP',
    subtotal: 42000,
    envio: 12000,
    total: 54000,
    esReintentoIdempotente: false,
    items: [],
  };
  assert.equal(isCreateOrderResponse(response), true);
  assert.equal(isCreateOrderResponse({ ...response, codigoPublico: '' }), false);
  assert.equal(
    isPublicOrderStatus({
      codigoPublico: 'GRT-ABC',
      estado: 'Nuevo',
      total: 54000,
      items: [],
    }),
    true,
  );
  assert.equal(isPublicOrderStatus({ codigoPublico: 'GRT-ABC' }), false);

  const key = generateIdempotencyKey();
  assert.ok(key.startsWith('web-'));
  assert.ok(key.length <= 128);
});

test('fetchCatalogViaBff pagina el catálogo por el mismo origen sin cookies', async () => {
  const requests: Array<{ url: string; init?: RequestInit }> = [];
  const fetcher = (async (input: RequestInfo | URL, init?: RequestInit) => {
    requests.push({ url: String(input), init });
    const page = Number(new URL(String(input), 'http://localhost').searchParams.get('page'));
    const items = page === 1 ? [makeProduct({ slug: 'uno' })] : [makeProduct({ slug: 'dos' })];
    return new Response(
      JSON.stringify({ items, page, pageSize: 48, total: 2, totalPages: 2 }),
      { status: 200, headers: { 'Content-Type': 'application/json' } },
    );
  }) as typeof fetch;

  const products = await fetchCatalogViaBff(fetcher);
  assert.deepEqual(
    products.map((product) => product.slug),
    ['uno', 'dos'],
  );
  assert.equal(requests.length, 2);
  assert.equal(requests[0].url, '/api/public/products?page=1&pageSize=48');
  assert.equal(requests[0].init?.credentials, 'omit');
  assert.equal(requests[0].init?.cache, 'no-store');
});
