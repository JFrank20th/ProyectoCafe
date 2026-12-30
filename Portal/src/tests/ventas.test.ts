import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { afterEach, test } from 'node:test';

import { ApiError } from '@/lib/api/client';
import { addDaysDateOnly, todayBusinessDate } from '@/lib/fechas';
import type { LoteCafeResumen } from '@/lib/inventario/cafe';
import {
  anularPagoVenta,
  anulateVenta,
  buildFechaVentaPayload,
  calcularDescuentoLinea,
  calcularSubtotalBruto,
  calcularSubtotalNeto,
  calcularTotalVenta,
  calcularTotalesHistorial,
  calcularTotalesVenta,
  calculateVentaPaymentSummary,
  cancelVenta,
  contarUnidadesVenta,
  countLotesSinTrazabilidad,
  createVenta,
  desglosarPresentacionesVenta,
  estadoEntregaTranslationKey,
  estadoPagoBorradorTranslationKey,
  estadoPagoTranslationKey,
  estadoPagoVentaTranslationKey,
  esVentaRegistrada,
  esVentaSinCobro,
  filterLotesVendibles,
  getCodigosLoteVenta,
  getDescuentoMontoDetalle,
  getSubtotalNetoDetalle,
  isLoteVendible,
  MOTIVO_ANULACION_PAGO_MAX_LENGTH,
  MOTIVO_OBSEQUIO_MAX_LENGTH,
  redondearMoneda,
  redondearPorcentaje,
  registerPagoVenta,
  updateEstadoEntregaVenta,
  validateFechaVentaInput,
  validateMotivoAnulacionPago,
  validateMotivoObsequio,
  validatePagoVentaInput,
  validarDescuentoLinea,
} from '@/lib/ventas/ventas';
import {
  buildVentasHistorialQuery,
  ESTADO_PAGO_SIN_COBRO,
  SIN_CLIENTE_FILTRO,
} from '@/lib/ventas/historial';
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

test('anularPagoVenta calls the payment annulment endpoint with the reason', async () => {
  installBrowser();
  respond(204);

  await anularPagoVenta(42, 9, { motivo: 'Pago duplicado' });

  assert.equal(calls.length, 1);
  assert.equal(calls[0].url, '/api/backend/api/v1/ventas/ventas/42/pagos/9/anular');
  assert.equal(calls[0].init.method, 'POST');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), { motivo: 'Pago duplicado' });
});

test('anularPagoVenta propagates backend errors', async () => {
  installBrowser();
  respond(409, { message: 'El pago ya fue anulado.' });

  await assert.rejects(
    () => anularPagoVenta(42, 9, { motivo: 'Pago duplicado' }),
    (error: unknown) => {
      assert.ok(error instanceof ApiError);
      assert.equal(error.status, 409);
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

test('unique lot codes from sale details keep order and ignore empty or duplicate values', () => {
  assert.deepEqual(getCodigosLoteVenta(undefined), []);
  assert.deepEqual(getCodigosLoteVenta([]), []);
  assert.deepEqual(
    getCodigosLoteVenta([
      { codigoLote: 'L-2026-01' },
      { codigoLote: ' L-2026-02 ' },
      { codigoLote: 'L-2026-01' },
      { codigoLote: null },
      { codigoLote: '   ' },
      { codigoLote: 'L-2026-03' },
    ]),
    ['L-2026-01', 'L-2026-02', 'L-2026-03'],
  );
});

type DetalleFixture = {
  ventaDetalleId: number;
  cantidadPaquetes: number;
  presentacionNombre?: string;
  esObsequio?: boolean;
};

function ventaHistorialBase(
  overrides: Partial<{
    estado: number;
    detalles: DetalleFixture[];
    total: number;
    totalNeto: number | null;
    montoPagado: number;
    saldoPendiente: number;
  }> = {},
) {
  return {
    estado: 1,
    detalles: [],
    total: 0,
    montoPagado: 0,
    saldoPendiente: 0,
    ...overrides,
  } as Parameters<typeof calcularTotalesHistorial>[number][number];
}

test('esVentaRegistrada only accepts registered sales and tolerates missing values', () => {
  assert.equal(esVentaRegistrada({ estado: 1 }), true);
  assert.equal(esVentaRegistrada({ estado: 2 }), false);
  assert.equal(esVentaRegistrada({ estado: 3 }), false);
  assert.equal(esVentaRegistrada({ estado: null }), false);
  assert.equal(esVentaRegistrada(null), false);
  assert.equal(esVentaRegistrada(undefined), false);
});

test('contarUnidadesVenta sums unidades across mixed presentations and lines', () => {
  assert.equal(contarUnidadesVenta([]), 0);
  assert.equal(contarUnidadesVenta(undefined), 0);
  assert.equal(
    contarUnidadesVenta([
      { cantidadPaquetes: 2 },
      { cantidadPaquetes: 1 },
      { cantidadPaquetes: 3 },
    ]),
    6,
  );

  const detalles = [
    { ventaDetalleId: 1, presentacionNombre: '250 g', cantidadPaquetes: 4 },
    { ventaDetalleId: 2, presentacionNombre: '454 g', cantidadPaquetes: 2 },
    { ventaDetalleId: 3, presentacionNombre: '2.500 g', cantidadPaquetes: 1 },
  ];
  assert.equal(contarUnidadesVenta(detalles), 7);
});

test('contarUnidadesVenta counts gift lines as unidades', () => {
  const detalles = [
    { ventaDetalleId: 1, cantidadPaquetes: 2, esObsequio: false },
    { ventaDetalleId: 2, cantidadPaquetes: 3, esObsequio: true },
  ];

  assert.equal(contarUnidadesVenta(detalles), 5);
});

test('desglosarPresentacionesVenta garantiza las tres presentaciones estándar en orden', () => {
  const desglose = desglosarPresentacionesVenta([
    {
      presentacionCafeId: 2,
      presentacionCodigo: "454G",
      presentacionNombre: "454 g",
      pesoUnitarioGramos: 454,
      cantidadPaquetes: 2,
    },
  ]);

  assert.deepEqual(desglose, [
    {
      presentacionCafeId: null,
      presentacionNombre: null,
      pesoUnitarioGramos: 250,
      cantidadPaquetes: 0,
    },
    {
      presentacionCafeId: 2,
      presentacionNombre: "454 g",
      pesoUnitarioGramos: 454,
      cantidadPaquetes: 2,
    },
    {
      presentacionCafeId: null,
      presentacionNombre: null,
      pesoUnitarioGramos: 2500,
      cantidadPaquetes: 0,
    },
  ]);
});

test('desglosarPresentacionesVenta agrupa cantidades y conserva presentaciones adicionales', () => {
  const desglose = desglosarPresentacionesVenta([
    {
      presentacionCafeId: 1,
      presentacionCodigo: "250G",
      presentacionNombre: "250 g",
      pesoUnitarioGramos: 250,
      cantidadPaquetes: 2,
    },
    {
      presentacionCafeId: 3,
      presentacionCodigo: "2500G",
      presentacionNombre: "2.500 g",
      pesoUnitarioGramos: 2500,
      cantidadPaquetes: 1,
    },
    {
      presentacionCafeId: 1,
      presentacionCodigo: "250G",
      presentacionNombre: "250 g",
      pesoUnitarioGramos: 250,
      cantidadPaquetes: 4,
    },
    {
      presentacionCafeId: 4,
      presentacionCodigo: "500G",
      presentacionNombre: "500 g",
      pesoUnitarioGramos: 500,
      cantidadPaquetes: 1,
    },
  ]);

  assert.deepEqual(
    desglose.map((item) => [item.pesoUnitarioGramos, item.cantidadPaquetes]),
    [
      [250, 6],
      [454, 0],
      [2500, 1],
      [500, 1],
    ],
  );
});

test('el historial muestra el desglose por presentación y unifica total/pagado y estado/pago', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'ventas-historial-panel.tsx'),
    'utf8',
  );

  assert.match(source, /desglosarPresentacionesVenta/);
  assert.match(
    source,
    /const desglose = desglosarPresentacionesVenta\(presentaciones\)\.filter\(/,
  );
  assert.match(source, /\(item\) => item\.cantidadPaquetes > 0/);
  assert.match(source, /DesglosePresentacionesCell/);
  assert.match(source, /`\$\{ts\('totalLabel'\)\} \/ \$\{ts\('paidLabel'\)\}`/);
  assert.match(
    source,
    /`\$\{tf\('status'\)\} \/ \$\{ts\('paymentStatusLabel'\)\}`/,
  );
});

test('calcularTotalesHistorial counts gift unidades of registered sales', () => {
  const ventas = [
    ventaHistorialBase({
      estado: 1,
      detalles: [
        { ventaDetalleId: 1, cantidadPaquetes: 2 },
        { ventaDetalleId: 2, cantidadPaquetes: 3, esObsequio: true },
      ],
      total: 50000,
      montoPagado: 50000,
      saldoPendiente: 0,
    }),
  ];

  assert.deepEqual(calcularTotalesHistorial(ventas), {
    productos: 5,
    total: 50000,
    pagado: 50000,
    saldo: 0,
  });
});

test('calcularTotalesHistorial sums products, total, paid and balance', () => {
  const ventas = [
    ventaHistorialBase({
      detalles: [
        { ventaDetalleId: 1, cantidadPaquetes: 2 },
        { ventaDetalleId: 2, cantidadPaquetes: 1 },
      ],
      total: 120000,
      montoPagado: 100000,
      saldoPendiente: 20000,
    }),
    ventaHistorialBase({
      detalles: [{ ventaDetalleId: 3, cantidadPaquetes: 4 }],
      total: 80000,
      montoPagado: 80000,
      saldoPendiente: 0,
    }),
  ];

  assert.deepEqual(calcularTotalesHistorial(ventas), {
    productos: 7,
    total: 200000,
    pagado: 180000,
    saldo: 20000,
  });
});

test('calcularTotalesHistorial returns zeroes for an empty list', () => {
  assert.deepEqual(calcularTotalesHistorial([]), {
    productos: 0,
    total: 0,
    pagado: 0,
    saldo: 0,
  });
});

test('calcularTotalesHistorial handles sales with different numbers of details', () => {
  const ventas = [
    ventaHistorialBase({
      detalles: [],
      total: 0,
      montoPagado: 0,
      saldoPendiente: 0,
    }),
    ventaHistorialBase({
      detalles: [{ ventaDetalleId: 1, cantidadPaquetes: 1 }],
      total: 30000,
      montoPagado: 10000,
      saldoPendiente: 20000,
    }),
    ventaHistorialBase({
      detalles: [
        { ventaDetalleId: 2, cantidadPaquetes: 2 },
        { ventaDetalleId: 3, cantidadPaquetes: 1 },
        { ventaDetalleId: 4, cantidadPaquetes: 3 },
        { ventaDetalleId: 5, cantidadPaquetes: 1 },
      ],
      total: 90000,
      montoPagado: 45000,
      saldoPendiente: 45000,
    }),
  ];

  assert.deepEqual(calcularTotalesHistorial(ventas), {
    productos: 8,
    total: 120000,
    pagado: 55000,
    saldo: 65000,
  });
});

test('calcularTotalesHistorial reflects only the filtered subset', () => {
  const ventas = [
    ventaHistorialBase({
      detalles: [
        { ventaDetalleId: 1, cantidadPaquetes: 2 },
        { ventaDetalleId: 2, cantidadPaquetes: 3 },
      ],
      total: 50000,
      montoPagado: 50000,
      saldoPendiente: 0,
    }),
    ventaHistorialBase({
      detalles: [{ ventaDetalleId: 3, cantidadPaquetes: 4 }],
      total: 0,
      montoPagado: 0,
      saldoPendiente: 0,
    }),
    ventaHistorialBase({
      detalles: [{ ventaDetalleId: 4, cantidadPaquetes: 1 }],
      total: 75000,
      montoPagado: 25000,
      saldoPendiente: 50000,
    }),
  ];

  const soloSinCobro = ventas.filter((venta) => venta.total <= 0);
  assert.deepEqual(calcularTotalesHistorial(soloSinCobro), {
    productos: 4,
    total: 0,
    pagado: 0,
    saldo: 0,
  });

  const subconjunto = ventas.slice(0, 2);
  assert.deepEqual(calcularTotalesHistorial(subconjunto), {
    productos: 9,
    total: 50000,
    pagado: 50000,
    saldo: 0,
  });
});

test('calcularTotalesHistorial excluye ventas canceladas y anuladas de todos los totales', () => {
  const ventas = [
    ventaHistorialBase({
      estado: 1,
      detalles: [
        { ventaDetalleId: 1, cantidadPaquetes: 2 },
        { ventaDetalleId: 2, cantidadPaquetes: 3 },
      ],
      total: 100000,
      montoPagado: 60000,
      saldoPendiente: 40000,
    }),
    ventaHistorialBase({
      estado: 2,
      detalles: [{ ventaDetalleId: 3, cantidadPaquetes: 4 }],
      total: 50000,
      montoPagado: 20000,
      saldoPendiente: 30000,
    }),
    ventaHistorialBase({
      estado: 3,
      detalles: [
        { ventaDetalleId: 4, cantidadPaquetes: 1 },
        { ventaDetalleId: 5, cantidadPaquetes: 2 },
      ],
      total: 70000,
      montoPagado: 70000,
      saldoPendiente: 0,
    }),
  ];

  assert.deepEqual(calcularTotalesHistorial(ventas), {
    productos: 5,
    total: 100000,
    pagado: 60000,
    saldo: 40000,
  });
});

test('calcularTotalesHistorial returns zeroes when all sales are cancelled or annulled', () => {
  const ventas = [
    ventaHistorialBase({
      estado: 2,
      detalles: [{ ventaDetalleId: 1, cantidadPaquetes: 2 }],
      total: 50000,
      montoPagado: 20000,
      saldoPendiente: 30000,
    }),
    ventaHistorialBase({
      estado: 3,
      detalles: [
        { ventaDetalleId: 2, cantidadPaquetes: 1 },
        { ventaDetalleId: 3, cantidadPaquetes: 3 },
      ],
      total: 70000,
      montoPagado: 70000,
      saldoPendiente: 0,
    }),
  ];

  assert.deepEqual(calcularTotalesHistorial(ventas), {
    productos: 0,
    total: 0,
    pagado: 0,
    saldo: 0,
  });
});

test('calcularTotalesHistorial prefers totalNeto over total when present', () => {
  const ventas = [
    ventaHistorialBase({
      estado: 1,
      detalles: [{ ventaDetalleId: 1, cantidadPaquetes: 3 }],
      total: 120000,
      totalNeto: 100000,
      montoPagado: 100000,
      saldoPendiente: 0,
    }),
  ];

  assert.deepEqual(calcularTotalesHistorial(ventas), {
    productos: 3,
    total: 100000,
    pagado: 100000,
    saldo: 0,
  });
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

test('sale payment summary ignores annulled payments and keeps active ones', () => {
  const pagos = [
    { monto: 50000, anuladoEn: null as string | null },
    { monto: 25000, anuladoEn: '2026-12-29T10:00:00Z' },
    { monto: 10000, anuladoEn: undefined },
    { monto: 15000, anuladoEn: '2026-12-29T11:00:00Z' },
  ];

  assert.deepEqual(calculateVentaPaymentSummary(150000, pagos), {
    totalVenta: 150000,
    totalPagado: 60000,
    saldoPendiente: 90000,
  });
  assert.deepEqual(calculateVentaPaymentSummary(150000, [pagos[1]]), {
    totalVenta: 150000,
    totalPagado: 0,
    saldoPendiente: 150000,
  });
});

test('payment annulment reason validation trims text and limits it to 250 characters', () => {
  assert.equal(MOTIVO_ANULACION_PAGO_MAX_LENGTH, 250);
  assert.equal(validateMotivoAnulacionPago(''), 'required');
  assert.equal(validateMotivoAnulacionPago('   '), 'required');
  assert.equal(validateMotivoAnulacionPago('A'.repeat(250)), null);
  assert.equal(validateMotivoAnulacionPago('A'.repeat(251)), 'maxLength');
  assert.equal(validateMotivoAnulacionPago('  Pago duplicado  '), null);
});

test('payment validation mirrors the sale detail rules', () => {
  const past = addDaysDateOnly(todayBusinessDate(), -1);
  const futureIso = addDaysDateOnly(todayBusinessDate(), 1);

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

test('fecha de venta anterior se envia como inicio del dia de negocio en ISO UTC', () => {
  assert.equal(
    buildFechaVentaPayload('2026-12-20', '2026-12-29'),
    '2026-12-20T05:00:00.000Z',
  );
  assert.equal(
    buildFechaVentaPayload(' 2026-12-20 ', '2026-12-29'),
    '2026-12-20T05:00:00.000Z',
  );
});

test('fecha de venta actual se envia como null para conservar el comportamiento', () => {
  const today = todayBusinessDate();
  assert.equal(buildFechaVentaPayload(today, today), null);
  assert.equal(buildFechaVentaPayload('2026-12-29', '2026-12-29'), null);
});

test('validacion de fecha de venta rechaza vacia, invalida y futura', () => {
  const today = '2026-12-29';
  assert.equal(validateFechaVentaInput('', today), 'required');
  assert.equal(validateFechaVentaInput('   ', today), 'required');
  assert.equal(validateFechaVentaInput('2026-02-31', today), 'invalid');
  assert.equal(validateFechaVentaInput(addDaysDateOnly(today, 1), today), 'future');
  assert.equal(validateFechaVentaInput(today, today), null);
  assert.equal(validateFechaVentaInput('2026-12-20', today), null);
});

test('el dialogo de nueva venta incluye el campo de fecha de venta con el contrato esperado', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'venta-form-dialog.tsx'),
    'utf8',
  );

  assert.match(source, /type="date"/);
  assert.match(source, /label=\{ts\('fechaVentaLabel'\)\}/);
  assert.match(source, /htmlInput: \{ max: todayBusinessDate\(\) \}/);
  assert.match(source, /useState<string>\(\(\) => todayBusinessDate\(\)\)/);
  assert.match(source, /validateFechaVentaInput\(fechaVenta, today\)/);
  assert.match(source, /buildFechaVentaPayload\(fechaVenta, today\)/);
  assert.match(source, /setFechaVenta\(todayBusinessDate\(\)\)/);
  assert.equal(source.includes('fechaVenta: null'), false);
  assert.match(source, /ts\('fechaVentaHelp'\)/);
});

test('los textos de fecha de venta existen en los cuatro idiomas', () => {
  const keys = [
    'fechaVentaLabel',
    'fechaVentaHelp',
    'fechaVentaRequired',
    'fechaVentaInvalid',
    'fechaVentaFuture',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };

    for (const key of keys) {
      assert.equal(
        typeof messages.sales?.[key],
        'string',
        `Falta sales.${key} en ${locale}.json`,
      );
      assert.ok(messages.sales?.[key]?.trim(), `sales.${key} está vacío en ${locale}.json`);
    }
  }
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
        fechaPago: '2026-12-19',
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
    fechaPago: '2026-12-19',
    metodoPago: 'Transferencia',
    referencia: 'TRX-1',
  });
  assert.equal(calls[0].url, '/api/backend/api/v1/ventas/ventas/42/pagos');
  assert.equal(calls[0].init.method, 'POST');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), {
    monto: 5000,
    fechaPago: '2026-12-19',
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
  assert.equal(
    estadoPagoVentaTranslationKey({ total: 50000, estadoPago: null }),
    'paymentStatusNotApplicable',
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

test('historial query sends repeated parameters for multi-select filters', () => {
  const query = buildVentasHistorialQuery({
    clienteIds: ['3', '1'],
    loteCafeIds: ['10', '20'],
    estados: ['1', '2'],
    estadosPago: ['1', '3'],
    estadosEntrega: ['1', '4'],
  });
  const params = new URLSearchParams(query);

  assert.deepEqual(params.getAll('clienteId'), ['3', '1']);
  assert.deepEqual(params.getAll('loteCafeId'), ['10', '20']);
  assert.deepEqual(params.getAll('estado'), ['1', '2']);
  assert.deepEqual(params.getAll('estadoPago'), ['1', '3']);
  assert.deepEqual(params.getAll('estadoEntrega'), ['1', '4']);
});

test('historial query maps Sin cobro to estadoPago=4', () => {
  assert.equal(ESTADO_PAGO_SIN_COBRO, '4');
  const query = buildVentasHistorialQuery({
    estadosPago: [ESTADO_PAGO_SIN_COBRO],
  });
  assert.equal(query, 'estadoPago=4');
  assert.equal(query.includes('noCharge'), false);
});

test('historial query omits empty lists and blank simple filters', () => {
  assert.equal(buildVentasHistorialQuery({}), '');
  assert.equal(
    buildVentasHistorialQuery({
      numeroVenta: '   ',
      clienteIds: [],
      loteCafeIds: [],
      estados: [],
      estadosPago: [],
      estadosEntrega: [],
      fechaDesde: ' ',
      fechaHasta: '',
    }),
    '',
  );
});

test('historial query includes pagination parameters alongside filters', () => {
  const query = buildVentasHistorialQuery({
    numeroVenta: '42',
    estados: ['1'],
    pagina: 2,
    tamanoPagina: 50,
  });
  const params = new URLSearchParams(query);

  assert.equal(params.get('numeroVenta'), '42');
  assert.deepEqual(params.getAll('estado'), ['1']);
  assert.equal(params.get('pagina'), '2');
  assert.equal(params.get('tamanoPagina'), '50');
});

test('historial query trims and validates pagination parameters', () => {
  assert.equal(buildVentasHistorialQuery({ pagina: '', tamanoPagina: null }), '');
  assert.equal(buildVentasHistorialQuery({ pagina: 0, tamanoPagina: -1 }), '');
  assert.equal(buildVentasHistorialQuery({ pagina: 1.5, tamanoPagina: 'abc' }), '');
  assert.equal(
    buildVentasHistorialQuery({ pagina: ' 3 ', tamanoPagina: ' 100 ' }),
    'pagina=3&tamanoPagina=100',
  );
});

test('historial query combines simple and repeated filters', () => {
  const query = buildVentasHistorialQuery({
    numeroVenta: ' 42 ',
    clienteIds: ['1', '2'],
    loteCafeIds: ['9'],
    estados: ['1'],
    estadosPago: ['2', '4'],
    estadosEntrega: ['3'],
    fechaDesde: '2026-01-01',
    fechaHasta: '2026-01-31',
  });
  const params = new URLSearchParams(query);

  assert.equal(params.get('numeroVenta'), '42');
  assert.deepEqual(params.getAll('clienteId'), ['1', '2']);
  assert.deepEqual(params.getAll('loteCafeId'), ['9']);
  assert.deepEqual(params.getAll('estado'), ['1']);
  assert.deepEqual(params.getAll('estadoPago'), ['2', '4']);
  assert.deepEqual(params.getAll('estadoEntrega'), ['3']);
  assert.equal(params.get('fechaDesde'), '2026-01-01');
  assert.equal(params.get('fechaHasta'), '2026-01-31');
});

test('historial query maps Sin cliente to sinCliente=true and combines it with clienteId', () => {
  const params = new URLSearchParams(
    buildVentasHistorialQuery({
      clienteIds: [SIN_CLIENTE_FILTRO, '3', '1'],
    }),
  );
  assert.deepEqual(params.getAll('clienteId'), ['3', '1']);
  assert.equal(params.get('sinCliente'), 'true');

  const explicit = new URLSearchParams(
    buildVentasHistorialQuery({ sinCliente: true }),
  );
  assert.equal(explicit.get('sinCliente'), 'true');

  const onlyClients = new URLSearchParams(
    buildVentasHistorialQuery({ clienteIds: ['2'] }),
  );
  assert.equal(onlyClients.get('sinCliente'), null);
  assert.deepEqual(onlyClients.getAll('clienteId'), ['2']);
});

test('historial query sends grouped ordering and pagination parameters', () => {
  const query = buildVentasHistorialQuery({
    clienteIds: [SIN_CLIENTE_FILTRO],
    estados: ['1'],
    pagina: 3,
    tamanoPagina: 50,
    ordenarPor: 'ultimaVenta',
    direccion: 'desc',
  });
  const params = new URLSearchParams(query);

  assert.equal(params.get('sinCliente'), 'true');
  assert.deepEqual(params.getAll('clienteId'), []);
  assert.deepEqual(params.getAll('estado'), ['1']);
  assert.equal(params.get('pagina'), '3');
  assert.equal(params.get('tamanoPagina'), '50');
  assert.equal(params.get('ordenarPor'), 'ultimaVenta');
  assert.equal(params.get('direccion'), 'desc');
});

test('historial query omits invalid grouped ordering and direction parameters', () => {
  const params = new URLSearchParams(
    buildVentasHistorialQuery({
      ordenarPor: 'desconocido',
      direccion: 'sideways',
    }),
  );
  assert.equal(params.get('ordenarPor'), null);
  assert.equal(params.get('direccion'), null);
  assert.equal(
    new URLSearchParams(
      buildVentasHistorialQuery({ ordenarPor: ' total ', direccion: ' ASC ' }),
    ).get('ordenarPor'),
    'total',
  );
  assert.equal(
    new URLSearchParams(
      buildVentasHistorialQuery({ ordenarPor: ' total ', direccion: ' ASC ' }),
    ).get('direccion'),
    'asc',
  );
});

test('el historial agrupado consulta el resumen por cliente y refresca el grupo expandido', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'ventas-historial-panel.tsx'),
    'utf8',
  );

  assert.match(source, /\/api\/v1\/ventas\/ventas\/resumen-clientes/);
  assert.match(source, /SIN_CLIENTE_FILTRO/);
  assert.match(source, /handleGroupSort/);
  assert.match(source, /handleToggleGroup/);
  assert.match(source, /loadVentasGrupo/);
  assert.match(source, /VentaDetalleDialog/);
});

test('el historial agrupado usa los totales globales de registradas y no computables', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'ventas-historial-panel.tsx'),
    'utf8',
  );

  assert.match(source, /totalVentasRegistradas/);
  assert.match(source, /totalVentasNoComputables/);
  assert.match(source, /vista === 'grouped'/);
});

test('el historial usa filtros múltiples y no filtra Sin cobro localmente', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'ventas-historial-panel.tsx'),
    'utf8',
  );

  assert.match(source, /buildVentasHistorialQuery/);
  assert.match(source, /MultiAutocompleteFilter/);
  assert.match(source, /MultiSelectFilter/);
  assert.match(source, /ESTADO_PAGO_SIN_COBRO/);
  assert.equal(source.includes('filteredItems'), false);
  assert.equal(source.includes("'noCharge'"), false);
});

test('el historial valida el número de venta antes de consultar', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'ventas-historial-panel.tsx'),
    'utf8',
  );

  assert.match(source, /saleNumberInvalid/);
  assert.match(source, /inputMode: 'numeric'/);
});

test('los textos de filtros múltiples existen en los cuatro idiomas', () => {
  const keys = [
    'allPaymentStatuses',
    'allDeliveryStatuses',
    'filterSearchPlaceholder',
    'filterNoOptions',
    'filterMoreSelected',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };

    for (const key of keys) {
      assert.equal(
        typeof messages.sales?.[key],
        'string',
        `Falta sales.${key} en ${locale}.json`,
      );
      assert.ok(messages.sales?.[key]?.trim(), `sales.${key} está vacío en ${locale}.json`);
    }
  }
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

test('el detalle permite cancelar o anular ventas entregadas con advertencia y confirmación específicas', () => {
  const source = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'venta-detalle-dialog.tsx'),
    'utf8',
  );

  assert.equal(source.includes('estadoEntrega !== 4'), false);
  assert.match(source, /ventaActual\.estado === 1 \?/);
  assert.match(source, /const isDelivered = ventaActual\.estadoEntrega === 4;/);
  assert.match(source, /isDelivered \? ts\('confirmCancelDeliveredSale'\) : ts\('confirmCancelSale'\)/);
  assert.match(source, /isDelivered \? ts\('confirmAnulateDeliveredSale'\) : ts\('confirmAnulateSale'\)/);
  assert.match(source, /deliveredSaleActionWarningTitle/);
  assert.match(source, /deliveredSaleActionWarningInventory/);
  assert.match(source, /deliveredSaleActionWarningPayments/);
  assert.match(source, /deliveredSaleActionWarningReturned/);
});

test('el detalle permite anular pagos con permiso, confirmación y advertencia de entrega', () => {
  const page = readFileSync(
    join(process.cwd(), 'src', 'app', 'dashboard', 'ventas', 'page.tsx'),
    'utf8',
  );
  const panel = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'ventas-historial-panel.tsx'),
    'utf8',
  );
  const detail = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'venta-detalle-dialog.tsx'),
    'utf8',
  );
  const table = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'venta-pagos-table.tsx'),
    'utf8',
  );

  assert.match(page, /const canAnularPayments = has\('Ventas\.Ventas', 'Eliminar'\);/);
  assert.match(panel, /canAnularPayments = false/);
  assert.match(panel, /canAnularPayments=\{canAnularPayments\}/);
  assert.match(detail, /canAnularPayments = false/);
  assert.match(detail, /canAnularPayments && ventaActual\.estado === 1 && !ventaSinCobro/);
  const submitAnnulStart = detail.indexOf('async function submitAnularPago');
  const submitAnnulEnd = detail.indexOf('async function submitDelivery');
  assert.ok(submitAnnulStart >= 0 && submitAnnulEnd > submitAnnulStart);
  const submitAnnulBlock = detail.slice(submitAnnulStart, submitAnnulEnd);
  assert.match(submitAnnulBlock, /anularPagoVenta\(/);
  assert.match(submitAnnulBlock, /validateMotivoAnulacionPago/);
  assert.match(submitAnnulBlock, /refreshVenta\(\)/);
  assert.match(submitAnnulBlock, /onUpdated\?\.\(\)/);
  assert.match(detail, /annulPaymentDeliveredWarning/);
  assert.match(detail, /isDelivered \?/);
  assert.match(table, /paymentStatusAnnulled/);
  assert.match(table, /motivoAnulacion/);
  assert.match(table, /anuladoPorUsuarioId/);
  assert.match(table, /anuladoEn/);
  assert.match(table, /anulado \? null :/);
});

test('los textos de anulación de pagos existen en los cuatro idiomas', () => {
  const keys = [
    'paymentStatusAnnulled',
    'paymentAnnulledReasonLabel',
    'paymentAnnulledAtLabel',
    'paymentAnnulledByLabel',
    'userIdentifier',
    'annulPaymentAction',
    'annulPaymentTitle',
    'annulPaymentSummaryTitle',
    'annulPaymentReason',
    'annulPaymentDeliveredWarning',
    'annulPaymentNoRefundHint',
    'annulPaymentConfirmAction',
    'paymentAnnulledSuccess',
    'anulatePaymentError',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };

    for (const key of keys) {
      assert.equal(
        typeof messages.sales?.[key],
        'string',
        `Falta sales.${key} en ${locale}.json`,
      );
      assert.ok(messages.sales?.[key]?.trim(), `sales.${key} está vacío en ${locale}.json`);
    }
  }
});

test('los textos de la vista agrupada por cliente existen en los cuatro idiomas', () => {
  const keys = [
    'viewModeLabel',
    'viewModeSales',
    'viewModeByClient',
    'salesGroupSummaryCount',
    'salesCountLabel',
    'unitsColumnLabel',
    'lastSaleColumnLabel',
    'nonComputableSalesBadge',
    'expandClientGroup',
    'collapseClientGroup',
    'noClientSummariesForFilters',
    'noSalesForGroup',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };

    for (const key of keys) {
      assert.equal(
        typeof messages.sales?.[key],
        'string',
        `Falta sales.${key} en ${locale}.json`,
      );
      assert.ok(messages.sales?.[key]?.trim(), `sales.${key} está vacío en ${locale}.json`);
    }
  }
});

test('los textos de advertencia para ventas entregadas existen en los cuatro idiomas', () => {
  const keys = [
    'deliveredSaleActionWarningTitle',
    'deliveredSaleActionWarningInventory',
    'deliveredSaleActionWarningPayments',
    'deliveredSaleActionWarningReturned',
    'confirmCancelDeliveredSale',
    'confirmAnulateDeliveredSale',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };

    for (const key of keys) {
      assert.equal(
        typeof messages.sales?.[key],
        'string',
        `Falta sales.${key} en ${locale}.json`,
      );
      assert.ok(messages.sales?.[key]?.trim(), `sales.${key} está vacío en ${locale}.json`);
    }
  }
});

test('descuento porcentual redondea porcentaje y monto como el backend', () => {
  const subtotalBruto = calcularSubtotalBruto(2, 20000);
  const descuento = { modalidad: 1 as const, valor: 12.34567 };

  assert.equal(subtotalBruto, 40000);
  assert.equal(validarDescuentoLinea(subtotalBruto, descuento), null);
  assert.equal(calcularDescuentoLinea(subtotalBruto, descuento), 4938.28);
  assert.equal(calcularSubtotalNeto(subtotalBruto, descuento), 35061.72);
});

test('descuento de valor fijo respeta el monto y resta del subtotal neto', () => {
  const subtotalBruto = calcularSubtotalBruto(1, 20000);
  const descuento = { modalidad: 2 as const, valor: 3500 };

  assert.equal(subtotalBruto, 20000);
  assert.equal(validarDescuentoLinea(subtotalBruto, descuento), null);
  assert.equal(calcularDescuentoLinea(subtotalBruto, descuento), 3500);
  assert.equal(calcularSubtotalNeto(subtotalBruto, descuento), 16500);
});

test('linea sin descuento conserva su subtotal bruto y descuento cero', () => {
  const subtotalBruto = calcularSubtotalBruto(3, 12000);

  assert.equal(subtotalBruto, 36000);
  assert.equal(validarDescuentoLinea(subtotalBruto, null), null);
  assert.equal(validarDescuentoLinea(subtotalBruto, undefined), null);
  assert.equal(calcularDescuentoLinea(subtotalBruto, null), 0);
  assert.equal(calcularDescuentoLinea(subtotalBruto, undefined), 0);
  assert.equal(calcularSubtotalNeto(subtotalBruto, null), 36000);
});

test('total de venta suma subtotales netos de multiples lineas e ignora obsequios', () => {
  const lineas = [
    {
      cantidad: 2,
      precioUnitario: 20000,
      descuento: { modalidad: 1 as const, valor: 12.34567 },
    },
    {
      cantidad: 1,
      precioUnitario: 20000,
      descuento: { modalidad: 2 as const, valor: 3500 },
    },
    {
      cantidad: 1,
      precioUnitario: 20000,
      descuento: null,
    },
    {
      cantidad: 1,
      precioUnitario: 20000,
      esObsequio: true,
      descuento: { modalidad: 2 as const, valor: 1000 },
    },
  ];

  assert.deepEqual(calcularTotalesVenta(lineas), {
    subtotalBruto: 80000,
    descuentoTotal: 8438.28,
    total: 71561.72,
  });
  assert.equal(calcularTotalVenta(lineas), 71561.72);
});

test('validacion de descuento rechaza valores invalidos, porcentajes fuera de rango y excesos', () => {
  assert.equal(validarDescuentoLinea(20000, { modalidad: 1, valor: 0 }), 'invalid');
  assert.equal(validarDescuentoLinea(20000, { modalidad: 1, valor: -5 }), 'invalid');
  assert.equal(validarDescuentoLinea(20000, { modalidad: 1, valor: 100 }), 'percentageRange');
  assert.equal(validarDescuentoLinea(20000, { modalidad: 1, valor: 150 }), 'percentageRange');
  assert.equal(
    validarDescuentoLinea(20000, { modalidad: 1, valor: 0.00001 }),
    'percentageRange',
  );
  assert.equal(validarDescuentoLinea(20000, { modalidad: 2, valor: 0 }), 'invalid');
  assert.equal(validarDescuentoLinea(20000, { modalidad: 2, valor: 20000 }), 'exceedsSubtotal');
  assert.equal(validarDescuentoLinea(20000, { modalidad: 2, valor: 25000 }), 'exceedsSubtotal');
  assert.equal(validarDescuentoLinea(20000, { modalidad: 2, valor: 0.001 }), 'exceedsSubtotal');
  assert.equal(
    validarDescuentoLinea(20000, { modalidad: 99 as 1, valor: 10 }),
    'invalid',
  );
  assert.equal(
    validarDescuentoLinea(20000, { modalidad: 2, valor: 1000 }, true),
    'giftNotAllowed',
  );
});

test('redondeo monetario y de porcentaje usa AwayFromZero a 2 y 4 decimales', () => {
  assert.equal(redondearMoneda(1.005), 1.01);
  assert.equal(redondearMoneda(2.675), 2.68);
  assert.equal(redondearMoneda(-1.005), -1.01);
  assert.equal(redondearMoneda(4938.280000000001), 4938.28);
  assert.equal(redondearPorcentaje(12.34567), 12.3457);
  assert.equal(redondearPorcentaje(33.33335), 33.3334);

  const descuento = { modalidad: 2 as const, valor: 1000.005 };
  assert.equal(calcularDescuentoLinea(5000, descuento), 1000.01);
  assert.equal(calcularSubtotalNeto(5000, descuento), 3999.99);
});

test('los textos de descuento por linea existen en los cuatro idiomas', () => {
  const keys = [
    'discountLabel',
    'discountApply',
    'discountRemove',
    'discountModalityLabel',
    'discountModalityPercentage',
    'discountModalityFixed',
    'discountRequired',
    'discountInvalid',
    'discountPercentageRange',
    'discountExceedsSubtotal',
    'discountGiftNotAllowed',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };

    for (const key of keys) {
      assert.equal(
        typeof messages.sales?.[key],
        'string',
        `Falta sales.${key} en ${locale}.json`,
      );
      assert.ok(messages.sales?.[key]?.trim(), `sales.${key} está vacío en ${locale}.json`);
    }
  }
});

test('los montos de detalle usan subtotal neto y descuento del backend con respaldo local', () => {
  const conDescuento = {
    subtotal: 40000,
    descuentoMonto: 4938.28,
    descuentoPorcentaje: 12.3457,
    subtotalNeto: 35061.72,
  };
  assert.equal(getSubtotalNetoDetalle(conDescuento), 35061.72);
  assert.equal(getDescuentoMontoDetalle(conDescuento), 4938.28);

  const sinSubtotalNeto = {
    subtotal: 20000,
    descuentoMonto: 3500,
    descuentoPorcentaje: null,
  };
  assert.equal(getSubtotalNetoDetalle(sinSubtotalNeto), 16500);
  assert.equal(getDescuentoMontoDetalle(sinSubtotalNeto), 3500);

  const soloNeto = { subtotal: 20000, subtotalNeto: 16500 };
  assert.equal(getSubtotalNetoDetalle(soloNeto), 16500);
  assert.equal(getDescuentoMontoDetalle(soloNeto), 3500);

  const sinDescuento = { subtotal: 36000, descuentoMonto: 0 };
  assert.equal(getSubtotalNetoDetalle(sinDescuento), 36000);
  assert.equal(getDescuentoMontoDetalle(sinDescuento), 0);

  const obsequio = {
    subtotal: 20000,
    descuentoMonto: 1000,
    subtotalNeto: 19000,
    esObsequio: true,
  };
  assert.equal(getSubtotalNetoDetalle(obsequio), 0);
  assert.equal(getDescuentoMontoDetalle(obsequio), 0);
});

test('los textos de descuento en detalle e historial existen en los cuatro idiomas', () => {
  const keys = [
    'finalTotalLabel',
    'discountLineLegend',
    'discountLineLegendWithPercentage',
    'discountAppliedLabel',
  ];

  for (const locale of ['es', 'en', 'fr', 'pt']) {
    const messages = JSON.parse(
      readFileSync(join(process.cwd(), 'messages', `${locale}.json`), 'utf8'),
    ) as { sales?: Record<string, string> };

    for (const key of keys) {
      assert.equal(
        typeof messages.sales?.[key],
        'string',
        `Falta sales.${key} en ${locale}.json`,
      );
      assert.ok(messages.sales?.[key]?.trim(), `sales.${key} está vacío en ${locale}.json`);
    }
  }
});

test('el detalle ordena por subtotal neto y el historial conserva el total neto', () => {
  const detail = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'venta-detalle-dialog.tsx'),
    'utf8',
  );
  const panel = readFileSync(
    join(process.cwd(), 'src', 'components', 'ventas', 'ventas-historial-panel.tsx'),
    'utf8',
  );

  assert.match(detail, /subtotal: \(detalle\) => getSubtotalNetoDetalle\(detalle\)/);
  assert.match(detail, /discountLineLegendWithPercentage/);
  assert.match(detail, /finalTotalLabel/);
  assert.match(detail, /calculateVentaPaymentSummary\(ventaActual\.total, ventaActual\.pagos\)/);
  assert.match(panel, /discountAppliedLabel/);
  assert.match(panel, /formatCop\(locale, venta\.total\)/);
});
