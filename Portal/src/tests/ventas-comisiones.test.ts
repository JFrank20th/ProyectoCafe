import assert from 'node:assert/strict';
import { afterEach, test } from 'node:test';

import { todayDateInput } from '@/lib/costos/operations';
import {
  DEFAULT_COMISIONES_TAB,
  anularComision,
  calcularComisionVenta,
  createReglaComision,
  createVendedor,
  estadoComisionDeTab,
  fetchComisiones,
  fetchVendedores,
  findReglaVigente,
  isReglaVigente,
  pagarComision,
  reglaComisionResumenKey,
  reglaComisionToFormValues,
  validateReglaComisionInput,
  validateVendedorInput,
  vendedoresSeleccionables,
  type ReglaComision,
  type ReglaComisionFormValues,
  type Vendedor,
  type VendedorFormValues,
} from '@/lib/ventas/comisiones';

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
      pathname: '/costos',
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

function regla(overrides: Partial<ReglaComision> = {}): ReglaComision {
  return {
    reglaComisionId: 1,
    nombre: 'Comisión 5%',
    modalidad: 1,
    valor: 5,
    vigenteDesde: '2026-01-01',
    vigenteHasta: null,
    estado: 1,
    creadoEn: '2026-01-01T00:00:00Z',
    ...overrides,
  };
}

function vendedor(overrides: Partial<Vendedor> = {}): Vendedor {
  return {
    vendedorId: 1,
    nombre: 'Ana',
    reglaComisionId: 1,
    estado: 1,
    creadoEn: '2026-01-01T00:00:00Z',
    ...overrides,
  };
}

test('percentage-of-sale commission uses the sale total and rounds to cents', () => {
  const result = calcularComisionVenta({
    modalidad: 1,
    valor: 5,
    totalVenta: 1_425_000,
    unidadesVendidas: 121,
  });

  assert.deepEqual(result, { base: 1_425_000, monto: 71_250 });
});

test('fixed commission modalities use the sale or the sold units', () => {
  assert.deepEqual(
    calcularComisionVenta({
      modalidad: 2,
      valor: 12_500,
      totalVenta: 900_000,
      unidadesVendidas: 10,
    }),
    { base: 900_000, monto: 12_500 },
  );

  assert.deepEqual(
    calcularComisionVenta({
      modalidad: 3,
      valor: 750.555,
      totalVenta: 900_000,
      unidadesVendidas: 10,
    }),
    { base: 10, monto: 7_505.55 },
  );
});

test('profit commission needs the applied cost and never becomes negative', () => {
  assert.equal(
    calcularComisionVenta({
      modalidad: 4,
      valor: 10,
      totalVenta: 1_000,
      unidadesVendidas: 1,
    }),
    null,
  );

  assert.deepEqual(
    calcularComisionVenta({
      modalidad: 4,
      valor: 10,
      totalVenta: 1_000,
      unidadesVendidas: 1,
      costoProduccionAplicado: 600,
    }),
    { base: 400, monto: 40 },
  );

  assert.deepEqual(
    calcularComisionVenta({
      modalidad: 4,
      valor: 10,
      totalVenta: 500,
      unidadesVendidas: 1,
      costoProduccionAplicado: 700,
    }),
    { base: -200, monto: 0 },
  );
});

test('commission rules are valid only inside their effective range', () => {
  assert.equal(isReglaVigente(regla(), '2026-06-15'), true);
  assert.equal(isReglaVigente(regla(), '2025-12-31'), false);
  assert.equal(isReglaVigente(regla({ estado: 2 }), '2026-06-15'), false);
  assert.equal(
    isReglaVigente(regla({ vigenteHasta: '2026-06-14' }), '2026-06-15'),
    false,
  );

  assert.equal(findReglaVigente(1, [regla()], '2026-06-15')?.reglaComisionId, 1);
  assert.equal(findReglaVigente(2, [regla()], '2026-06-15'), null);
});

test('only active sellers with a current rule can be selected in a sale', () => {
  const reglas = [
    regla(),
    regla({ reglaComisionId: 2, nombre: 'Vencida', vigenteHasta: '2026-01-31' }),
  ];

  const seleccionables = vendedoresSeleccionables(
    [
      vendedor(),
      vendedor({ vendedorId: 2, estado: 2 }),
      vendedor({ vendedorId: 3, reglaComisionId: 2 }),
      vendedor({ vendedorId: 4, reglaComisionId: null }),
    ],
    reglas,
    '2026-06-15',
  );

  assert.deepEqual(seleccionables.map((item) => item.vendedorId), [1]);

  // Sin permiso para leer reglas se confía en la API y solo se filtra lo básico.
  assert.deepEqual(
    vendedoresSeleccionables([vendedor(), vendedor({ vendedorId: 2, estado: 2 })]).map(
      (item) => item.vendedorId,
    ),
    [1],
  );
});

test('seller and rule form validations mirror the API rules', () => {
  const vendedorValues: VendedorFormValues = {
    nombre: '',
    documento: 'x'.repeat(31),
    reglaComisionId: '',
    estado: 1,
  };
  const vendedorErrors = validateVendedorInput(vendedorValues);
  assert.equal(vendedorErrors.nombre, 'required');
  assert.equal(vendedorErrors.documento, 'maxLength');

  const reglaValues: ReglaComisionFormValues = {
    nombre: 'Comisión',
    modalidad: 1,
    valor: '101',
    vigenteDesde: '2026-06-15',
    vigenteHasta: '2026-06-01',
    estado: 1,
    observacion: '',
  };
  const reglaErrors = validateReglaComisionInput(reglaValues);
  assert.equal(reglaErrors.valor, 'percentageRange');
  assert.equal(reglaErrors.vigenteHasta, 'dateRange');

  assert.deepEqual(
    validateReglaComisionInput({
      ...reglaValues,
      valor: '5',
      vigenteHasta: '',
    }),
    {},
  );
});

test('commission tabs default to pending and map to the API state filter', () => {
  assert.equal(DEFAULT_COMISIONES_TAB, 'pending');
  assert.equal(estadoComisionDeTab('pending'), 1);
  assert.equal(estadoComisionDeTab('paid'), 2);
  assert.equal(estadoComisionDeTab('all'), undefined);
});

test('rule summaries use plain-language keys and inline rules start today', () => {
  assert.equal(reglaComisionResumenKey(1), 'ruleSummaryPercentageSale');
  assert.equal(reglaComisionResumenKey(2), 'ruleSummaryFixedSale');
  assert.equal(reglaComisionResumenKey(3), 'ruleSummaryFixedUnit');
  assert.equal(reglaComisionResumenKey(4), 'ruleSummaryPercentageProfit');

  const values = reglaComisionToFormValues(null);
  assert.equal(values.vigenteDesde, todayDateInput());
  assert.equal(values.modalidad, 1);
  assert.equal(values.estado, 1);
  assert.equal(values.vigenteHasta, '');
});

test('commission endpoints use the expected paths, methods and payloads', async () => {
  installBrowser();
  respond(200, []);

  await fetchVendedores();
  await fetchComisiones({ vendedorId: 3, estadoComision: 1, fechaDesde: '2026-06-01' });

  assert.equal(calls[0].url, 'https://api.test/api/v1/ventas/vendedores');
  assert.equal(calls[1].url.includes('vendedorId=3'), true);
  assert.equal(calls[1].url.includes('estado=1'), true);
  assert.equal(calls[1].url.includes('fechaDesde=2026-06-01'), true);

  calls = [];
  respond(201, { reglaComisionId: 9 });
  await createReglaComision({
    nombre: 'Comisión 4%',
    modalidad: 1,
    valor: 4,
    vigenteDesde: '2026-06-01',
    vigenteHasta: null,
    estado: 1,
    observacion: null,
  });

  assert.equal(calls[0].url, 'https://api.test/api/v1/ventas/reglas-comision');
  assert.equal(calls[0].init.method, 'POST');
  assert.equal(calls[0].init.headers instanceof Headers, true);
  assert.equal(new Headers(calls[0].init.headers).get('X-CSRF'), 'csrf-token');

  calls = [];
  respond(201, { vendedorId: 7 });
  await createVendedor({
    nombre: 'Ana',
    documento: null,
    usuarioId: null,
    reglaComisionId: 9,
    estado: 1,
  });

  assert.equal(calls[0].url, 'https://api.test/api/v1/ventas/vendedores');
  assert.equal(calls[0].init.method, 'POST');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), {
    nombre: 'Ana',
    documento: null,
    usuarioId: null,
    reglaComisionId: 9,
    estado: 1,
  });

  calls = [];
  respond(204);
  await pagarComision(5, { fechaPago: '2026-06-20', referenciaPago: 'TRX-1' });
  await anularComision(6, 'Motivo válido');

  assert.equal(calls[0].url, 'https://api.test/api/v1/ventas/comisiones/5/pagar');
  assert.deepEqual(JSON.parse(String(calls[0].init.body)), {
    fechaPago: '2026-06-20',
    referenciaPago: 'TRX-1',
  });
  assert.equal(calls[1].url, 'https://api.test/api/v1/ventas/comisiones/6/anular');
  assert.deepEqual(JSON.parse(String(calls[1].init.body)), { motivo: 'Motivo válido' });
});
