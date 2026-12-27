import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { afterEach, test } from 'node:test';

import { ApiError } from '@/lib/api/client';
import type { LoteCafeResumen } from '@/lib/inventario/cafe';
import {
  anulateVenta,
  calculateVentaPaymentSummary,
  cancelVenta,
  countLotesSinTrazabilidad,
  createVenta,
  estadoEntregaTranslationKey,
  estadoPagoBorradorTranslationKey,
  estadoPagoTranslationKey,
  estadoPagoVentaTranslationKey,
  esVentaSinCobro,
  filterLotesVendibles,
  isLoteVendible,
  MOTIVO_OBSEQUIO_MAX_LENGTH,
  registerPagoVenta,
  updateEstadoEntregaVenta,
  validateMotivoObsequio,
  validatePagoVentaInput,
} from '@/lib/ventas/ventas';
import { buildPrevisualizacionVentaQuery } from '@/lib/ventas/previsualizacion';

const originalFetch = globalThis.fetch;
const originalWindow = (globalThis as { window?: unknown }).window;
const originalDocument = (globalThis as { document?: unknown }).document;

let calls: Array<{ url: string; init: RequestInit }> = [];

function installBrowser() {
  calls = [];
  (globalThis as { window?: unknown }).window = {
    __RUNTIME_ENV__: {
      API_URL: 'https://api.test/',
      APP_NAME: 'Grieta',
      APP_VERSION: 'test',
    },
    location: {
      pathname: '/dashboard/ventas',
      search: '',
      replace: () => undefined,
    },
  };
  (globalThis as { document?: unknown }).document = {
    cookie: 'pc_csrf=csrf-token',
  };
}

function respond(status: number, body: unknown = null) {
  globalThis.fetch = async (input, init) => {
    calls.push({ url: String(input), init: init ?? {} });
    return new Response(body === null ? null : JSON.stringify(body), {
      status,
      headers: body === null ? undefined : { 'content-type': 'application/json' },
    });
  };
}

afterEach(() => {
  globalThis.fetch = originalFetch;
  (globalThis as { window?: unknown }).window = originalWindow;
  (globalThis as { document?: unknown }).document = originalDocument;
});

test('cancelVenta calls the cancellation endpoint with the trimmed reason', async () => {
  installBrowser();
  respond(204);

  await cancelVenta(7, '  Motivo de prueba  ');

  assert.equal(calls.length, 1);
  assert.equal(calls[0].url, '/api/backend/api/v1/ventas/ventas/7/cancelar');
  assert.equal(calls[0].init.method, 'POST');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), { motivo: '  Motivo de prueba  ' });
});

test('anulateVenta calls the annulment endpoint with the reason', async () => {
  installBrowser();
  respond(204);

  await anulateVenta(9, 'Motivo administrativo');

  assert.equal(calls.length, 1);
  assert.equal(calls[0].url, '/api/backend/api/v1/ventas/ventas/9/anular');
  assert.equal(calls[0].init.method, 'POST');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), { motivo: 'Motivo administrativo' });
});

test('cancelVenta propagates backend validation errors', async () => {
  installBrowser();
  respond(400, { errors: { motivo: ['El motivo es requerido.'] } });

  await assert.rejects(
    () => cancelVenta(7, ''),
    (error: unknown) => {
      assert.ok(error instanceof ApiError);
      assert.equal(error.status, 400);
      return true;
    },
  );
});

test('anulateVenta propagates backend validation errors', async () => {
  installBrowser();
  respond(400, { errors: { motivo: ['El motivo no puede exceder 250 caracteres.'] } });

  await assert.rejects(
    () => anulateVenta(9, 'A'.repeat(251)),
    (error: unknown) => {
      assert.ok(error instanceof ApiError);
      assert.equal(error.status, 400);
      return true;
    },
  );
});
test('only lots with complete traceability are sellable', () => {
  const lotes = [
    { ...({} as LoteCafeResumen), loteCafeId: 1, trazabilidadCompleta: true },
    { ...({} as LoteCafeResumen), loteCafeId: 2, trazabilidadCompleta: false },
    { ...({} as LoteCafeResumen), loteCafeId: 3 },
  ];

  assert.equal(isLoteVendible(lotes[0]), true);
  assert.equal(isLoteVendible(lotes[1]), false);
  assert.equal(isLoteVendible(lotes[2]), true);
  assert.deepEqual(
    filterLotesVendibles(lotes).map((lote) => lote.loteCafeId),
    [1, 3],
  );
  assert.equal(countLotesSinTrazabilidad(lotes), 1);
});

test('sale payment summary calculates pending balance from total and registered payments', () => {
  assert.deepEqual(calculateVentaPaymentSummary(150000, []), {
    totalVenta: 150000,
    totalPagado: 0,
    saldoPendiente: 150000,
  });
  assert.deepEqual(
    calculateVentaPaymentSummary(150000, [{ monto: 50000 }, { monto: 25000 }]),
    {
      totalVenta: 150000,
      totalPagado: 75000,
      saldoPendiente: 75000,
    },
  );
  assert.deepEqual(calculateVentaPaymentSummary(150000, [{ monto: 150000 }]), {
    totalVenta: 150000,
    totalPagado: 150000,
    saldoPendiente: 0,
  });
});

test('payment validation mirrors the sale detail rules', () => {
  const today = new Date();
  const pastDate = new Date(today.getTime() - 24 * 60 * 60 * 1000);
  const past = `${pastDate.getFullYear()}-${String(pastDate.getMonth() + 1).padStart(2, '0')}-${String(pastDate.getDate()).padStart(2, '0')}`;
  const future = new Date(today.getTime() + 24 * 60 * 60 * 1000);
  const futureIso = `${future.getFullYear()}-${String(future.getMonth() + 1).padStart(2, '0')}-${String(future.getDate()).padStart(2, '0')}`;

  assert.equal(validatePagoVentaInput('', 40000, past), 'invalid');
  assert.equal(validatePagoVentaInput('0', 40000, past), 'invalid');
  assert.equal(validatePagoVentaInput('-5', 40000, past), 'invalid');
  assert.equal(validatePagoVentaInput('50000', 40000, past), 'exceeds');
  assert.equal(validatePagoVentaInput('40000', 40000, past), null);
  assert.equal(validatePagoVentaInput(' 12500 ', 40000, past), null);
  assert.equal(validatePagoVentaInput('40000', 40000, ''), 'dateRequired');
  assert.equal(validatePagoVentaInput('40000', 40000, 'fecha-invalida'), 'dateRequired');
  assert.equal(validatePagoVentaInput('40000', 40000, futureIso), 'dateInvalid');
});

test('sale creation and payment/delivery endpoints use the shared contracts', async () => {
  installBrowser();
  respond(201, { ventaId: 42 });

  await createVenta({
    clienteId: null,
    vendedorId: null,
    fechaVenta: null,
    observacion: null,
    estadoEntrega: 3,
    pagos: [
      {
        monto: 10000,
        fechaPago: '2026-12-19T00:00:00.000Z',
        metodoPago: 'Efectivo',
        referencia: null,
      },
    ],
    detalles: [
      {
        loteCafeId: 1,
        presentacionCafeId: 2,
        tipoCafeId: 3,
        precioVentaId: 4,
        cantidadPaquetes: 2,
      },
    ],
  });

  assert.equal(calls[0].url, '/api/backend/api/v1/ventas/ventas');
  assert.equal(calls[0].init.method, 'POST');
  const createBody = JSON.parse(String(calls[0].init.body));
  assert.equal(createBody.estadoEntrega, 3);
  assert.equal(createBody.pagos.length, 1);
  assert.equal(createBody.pagos[0].monto, 10000);

  calls = [];
  respond(201, { pagoVentaId: 9 });
  await registerPagoVenta(42, {
    monto: 5000,
    fechaPago: '2026-12-19T00:00:00.000Z',
    metodoPago: 'Transferencia',
    referencia: 'TRX-1',
  });
  assert.equal(calls[0].url, '/api/backend/api/v1/ventas/ventas/42/pagos');
  assert.equal(calls[0].init.method, 'POST');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), {
    monto: 5000,
    fechaPago: '2026-12-19T00:00:00.000Z',
    metodoPago: 'Transferencia',
    referencia: 'TRX-1',
  });

  calls = [];
  respond(204);
  await updateEstadoEntregaVenta(42, 4);
  assert.equal(calls[0].url, '/api/backend/api/v1/ventas/ventas/42/estado-entrega');
  assert.equal(calls[0].init.method, 'PUT');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), { estadoEntrega: 4 });
});

test('delivery and payment state helpers map stable translation keys', () => {
  assert.equal(estadoEntregaTranslationKey(1), 'deliveryStatusPendingPreparation');
  assert.equal(estadoEntregaTranslationKey(3), 'deliveryStatusReadyToDeliver');
  assert.equal(estadoEntregaTranslationKey(4), 'deliveryStatusDelivered');
  assert.equal(estadoEntregaTranslationKey(99), 'deliveryStatusPendingPreparation');
  assert.equal(estadoPagoTranslationKey(1), 'paymentStatusPending');
  assert.equal(estadoPagoTranslationKey(2), 'paymentStatusPartial');
  assert.equal(estadoPagoTranslationKey(3), 'paymentStatusPaid');
});

test('draft payment state shows no charge when the sale total is zero', () => {
  assert.equal(estadoPagoBorradorTranslationKey(0, 0), 'paymentStatusNoCharge');
  assert.equal(estadoPagoBorradorTranslationKey(0, 10000), 'paymentStatusNoCharge');
  assert.equal(estadoPagoBorradorTranslationKey(50000, 0), 'paymentStatusPending');
  assert.equal(estadoPagoBorradorTranslationKey(50000, 20000), 'paymentStatusPartial');
  assert.equal(estadoPagoBorradorTranslationKey(50000, 50000), 'paymentStatusPaid');
});

test('registered zero-total sales are shown as no charge and not as pending debt', () => {
  assert.equal(esVentaSinCobro({ total: 0 }), true);
  assert.equal(esVentaSinCobro({ total: 1000 }), false);

  assert.equal(
    estadoPagoVentaTranslationKey({ total: 0, estadoPago: 3 }),
    'paymentStatusNoCharge',
  );
  assert.equal(
    estadoPagoVentaTranslationKey({ total: 0, estadoPago: 1 }),
    'paymentStatusNoCharge',
  );
  assert.equal(
    estadoPagoVentaTranslationKey({ total: 50000, estadoPago: 1 }),
    'paymentStatusPending',
  );
  assert.equal(
    estadoPagoVentaTranslationKey({ total: 50000, estadoPago: 2 }),
    'paymentStatusPartial',
  );
  assert.equal(
    estadoPagoVentaTranslationKey({ total: 50000, estadoPago: 3 }),
    'paymentStatusPaid',
  );
});

test('gift reason validation requires text and limits it to 250 characters', () => {
  assert.equal(MOTIVO_OBSEQUIO_MAX_LENGTH, 250);
  assert.equal(validateMotivoObsequio(''), 'required');
  assert.equal(validateMotivoObsequio('   '), 'required');
  assert.equal(validateMotivoObsequio('A'.repeat(250)), null);
  assert.equal(validateMotivoObsequio('A'.repeat(251)), 'maxLength');
  assert.equal(validateMotivoObsequio('  Degustación en tienda  '), null);
});

test('preview query requests gift mode only when the line is a gift', () => {
  const normal = buildPrevisualizacionVentaQuery({
    loteCafeId: 1,
    presentacionCafeId: 2,
    tipoCafeId: 3,
    cantidad: 4,
    precioVentaId: 5,
  });
  assert.equal(normal.includes('esObsequio='), false);

  const gift = buildPrevisualizacionVentaQuery({
    loteCafeId: 1,
    presentacionCafeId: 2,
    tipoCafeId: 3,
    cantidad: 4,
    precioVentaId: 5,
    esObsequio: true,
  });
  assert.equal(gift.includes('esObsequio=true'), true);
  assert.equal(gift.includes('precioVentaId=5'), true);
  assert.equal(gift.includes('cantidad=4'), true);
});

test('el modal de nueva venta oculta costo, utilidad y margen sin quitar la previsualización', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'venta-form-dialog.tsx'),
    'utf8',
  );

  assert.equal(source.includes('lineCostLabel'), false);
  assert.equal(source.includes('lineProfitLabel'), false);
  assert.equal(source.includes('lineMarginLabel'), false);
  assert.match(source, /getPrevisualizacionVenta/);
  assert.match(source, /costoPrevisualizado/);
  assert.match(source, /precioReferenciaUnitario/);
});

test('la tabla de productos usa columnas fluidas y fila secundaria para el obsequio', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'venta-form-dialog.tsx'),
    'utf8',
  );

  assert.match(source, /tableLayout: \{ xs: 'auto', lg: 'fixed' \}/);
  assert.match(source, /<colgroup>/);
  assert.match(source, /maxWidth="xl"/);
  assert.match(source, /colSpan=\{tableColumnCount\}/);
  assert.equal(source.includes('minWidth: 220'), false);
});

test('sale creation sends gift flags and reasons per detail line', async () => {
  installBrowser();
  respond(201, { ventaId: 77 });

  await createVenta({
    clienteId: null,
    vendedorId: null,
    fechaVenta: null,
    observacion: null,
    estadoEntrega: 1,
    pagos: [],
    detalles: [
      {
        loteCafeId: 1,
        presentacionCafeId: 2,
        tipoCafeId: 3,
        precioVentaId: 4,
        cantidadPaquetes: 1,
        esObsequio: false,
        motivoObsequio: null,
      },
      {
        loteCafeId: 1,
        presentacionCafeId: 2,
        tipoCafeId: 3,
        precioVentaId: 4,
        cantidadPaquetes: 2,
        esObsequio: true,
        motivoObsequio: 'Degustación en tienda',
      },
    ],
  });

  const body = JSON.parse(String(calls[0].init.body));
  assert.deepEqual(body.pagos, []);
  assert.equal(body.detalles[0].esObsequio, false);
  assert.equal(body.detalles[0].motivoObsequio, null);
  assert.equal(body.detalles[1].esObsequio, true);
  assert.equal(body.detalles[1].motivoObsequio, 'Degustación en tienda');
});
