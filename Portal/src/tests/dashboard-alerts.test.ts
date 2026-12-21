import assert from 'node:assert/strict';
import { test } from 'node:test';

import {
  buildDashboardAlerts,
  type DashboardAlertsInput,
} from '@/lib/dashboard/alerts';
import {
  buildAvailablePresentationBars,
  buildDryingProgress,
  buildPresentationBars,
  buildPurchaseTypeBars,
} from '@/lib/dashboard/chart-data';

type VentasInput = NonNullable<DashboardAlertsInput['ventas']>;
type ComprasInput = NonNullable<DashboardAlertsInput['compras']>;
type InventarioInput = NonNullable<DashboardAlertsInput['inventario']>;

function normalized(value: string): string {
  return value.replace(/\u00A0/g, ' ');
}

function makeVentas(overrides: Partial<VentasInput> = {}): VentasInput {
  return {
    cartera: {
      monto: 0,
      ventasConSaldo: 0,
      montoMayor30Dias: 0,
      ventasMayor30Dias: 0,
    },
    entregas: { abiertas: 0, porEstado: [] },
    ventasPorEstadoPago: [],
    ...overrides,
  };
}

function makeCompras(
  pendientes = 0,
  kgPendientes = 0,
  overrides: Partial<ComprasInput> = {},
): ComprasInput {
  return {
    secado: {
      pendientes,
      kgPendientes,
      completadas: 0,
      porcentajeCompletado: 0,
      items: [],
    },
    comprasPendientesSecado: pendientes,
    kgPendientesSecado: kgPendientes,
    ...overrides,
  };
}

function makeInventario(overrides: Partial<InventarioInput> = {}): InventarioInput {
  return {
    lotesVencidos: [],
    lotesPorVencer: [],
    lotesBloqueadosConStock: 0,
    ...overrides,
  };
}

function lote(codigo: string) {
  return {
    loteId: 1,
    codigo,
    fechaProduccion: '2026-11-01',
    fechaVencimiento: '2026-11-20',
    dias: -10,
    paquetes: 5,
    kg: 1.25,
    estado: 1,
  };
}

test('ordena las alertas por severidad: error, warning, info', () => {
  const alerts = buildDashboardAlerts({
    locale: 'es-CO',
    inventario: makeInventario({
      lotesVencidos: [lote('L-1'), lote('L-2')],
      lotesPorVencer: [lote('L-3')],
      lotesBloqueadosConStock: 1,
    }),
    compras: makeCompras(2, 25),
    ventas: makeVentas({
      cartera: {
        monto: 500000,
        ventasConSaldo: 3,
        montoMayor30Dias: 250000,
        ventasMayor30Dias: 1,
      },
      entregas: { abiertas: 4, porEstado: [] },
      ventasPorEstadoPago: [
        { estado: 1, cantidad: 2, monto: 100000 },
        { estado: 2, cantidad: 3, monto: 300000 },
        { estado: 3, cantidad: 1, monto: 200000 },
      ],
    }),
  });

  assert.deepEqual(
    alerts.map((alert) => alert.id),
    [
      'inventario-vencidos',
      'inventario-por-vencer',
      'inventario-bloqueados',
      'compras-secado-pendiente',
      'ventas-cartera-30',
      'ventas-entregas-abiertas',
      'ventas-abono-parcial',
    ],
  );
  assert.deepEqual(
    alerts.map((alert) => alert.severity),
    ['error', 'warning', 'warning', 'warning', 'warning', 'info', 'info'],
  );
});

test('cada alerta usa cifras reales y enlaza al módulo existente', () => {
  const alerts = buildDashboardAlerts({
    locale: 'es-CO',
    inventario: makeInventario({
      lotesVencidos: [lote('L-1'), lote('L-2')],
      lotesPorVencer: [lote('L-3')],
      lotesBloqueadosConStock: 4,
    }),
    compras: makeCompras(3, 12.5),
    ventas: makeVentas({
      cartera: {
        monto: 1234567,
        ventasConSaldo: 2,
        montoMayor30Dias: 1234567,
        ventasMayor30Dias: 2,
      },
      entregas: { abiertas: 5, porEstado: [] },
      ventasPorEstadoPago: [{ estado: 2, cantidad: 6, monto: 900000 }],
    }),
  });

  const byId = new Map(alerts.map((alert) => [alert.id, alert]));

  assert.equal(byId.get('inventario-vencidos')?.messageKey, 'alertExpiredLots');
  assert.equal(byId.get('inventario-vencidos')?.params.count, '2');
  assert.equal(byId.get('inventario-vencidos')?.href, '/inventario/CafeTostado');

  assert.equal(byId.get('inventario-por-vencer')?.params.count, '1');
  assert.equal(byId.get('inventario-bloqueados')?.params.count, '4');

  assert.equal(byId.get('compras-secado-pendiente')?.params.count, '3');
  assert.equal(
    normalized(byId.get('compras-secado-pendiente')?.params.kg ?? ''),
    '12,5 kg',
  );
  assert.equal(byId.get('compras-secado-pendiente')?.href, '/compras/cafe');

  assert.equal(byId.get('ventas-cartera-30')?.params.count, '2');
  assert.equal(
    normalized(byId.get('ventas-cartera-30')?.params.amount ?? ''),
    '$ 1.234.567',
  );
  assert.equal(byId.get('ventas-cartera-30')?.href, '/dashboard/ventas');

  assert.equal(byId.get('ventas-entregas-abiertas')?.params.count, '5');
  // Solo el estado 2 (abono parcial) cuenta para esta alerta.
  assert.equal(byId.get('ventas-abono-parcial')?.params.count, '6');
});

test('la alerta de secado usa el pendiente real del KPI, no solo el estado', () => {
  const alerts = buildDashboardAlerts({
    locale: 'es-CO',
    ventas: null,
    inventario: null,
    compras: makeCompras(2, 30, {
      secado: {
        pendientes: 9,
        kgPendientes: 999,
        completadas: 0,
        porcentajeCompletado: 0,
        items: [],
      },
      comprasPendientesSecado: 2,
      kgPendientesSecado: 30,
    }),
  });

  const alert = alerts.find((item) => item.id === 'compras-secado-pendiente');
  assert.ok(alert);
  assert.equal(alert.params.count, '2');
  assert.equal(normalized(alert.params.kg), '30 kg');
});

test('omite las alertas de secciones sin permiso o no disponibles', () => {
  const alerts = buildDashboardAlerts({
    locale: 'es-CO',
    ventas: null,
    inventario: null,
    compras: makeCompras(1, 10),
  });

  assert.deepEqual(
    alerts.map((alert) => alert.id),
    ['compras-secado-pendiente'],
  );

  const sinVentas = buildDashboardAlerts({
    locale: 'es-CO',
    ventas: makeVentas(),
    inventario: null,
    compras: makeCompras(1, 10),
  });

  assert.deepEqual(
    sinVentas.map((alert) => alert.id),
    ['compras-secado-pendiente'],
  );
});

test('con datos disponibles y ninguna condición devuelve la alerta success', () => {
  const alerts = buildDashboardAlerts({
    locale: 'es-CO',
    ventas: makeVentas(),
    compras: makeCompras(),
    inventario: makeInventario(),
  });

  assert.deepEqual(alerts, [
    {
      id: 'sin-alertas',
      severity: 'success',
      messageKey: 'alertNoAlerts',
      params: {},
      href: null,
    },
  ]);
});

test('sin ninguna sección disponible no inventa la alerta de sin alertas', () => {
  const alerts = buildDashboardAlerts({
    locale: 'es-CO',
    ventas: null,
    compras: null,
    inventario: null,
  });

  assert.deepEqual(alerts, []);
});

test('un lote con stock 0 no llega a la alerta porque la API no lo devuelve', () => {
  // La API filtra los lotes con paquetes = 0; el builder solo cuenta los
  // elementos recibidos y no reinterpreta el stock.
  const alerts = buildDashboardAlerts({
    locale: 'es-CO',
    ventas: null,
    compras: null,
    inventario: makeInventario({
      lotesVencidos: [],
      lotesPorVencer: [],
      lotesBloqueadosConStock: 0,
    }),
  });

  assert.deepEqual(
    alerts.map((alert) => alert.id),
    ['sin-alertas'],
  );
});

test('el progreso de secado usa completadas / (completadas + pendientes)', () => {
  const progress = buildDryingProgress(3, 1);
  assert.deepEqual(progress, {
    percentage: 75,
    completadas: 3,
    pendientes: 1,
    total: 4,
  });

  assert.deepEqual(buildDryingProgress(0, 0), {
    percentage: null,
    completadas: 0,
    pendientes: 0,
    total: 0,
  });

  assert.equal(buildDryingProgress(5, 0).percentage, 100);
  assert.equal(buildDryingProgress(0, 5).percentage, 0);
});

test('las barras de compras por tipo conservan el orden y calculan la proporción', () => {
  const bars = buildPurchaseTypeBars([
    { tipo: ' Pergamino ', compras: 2, kg: 250, total: 1_000_000 },
    { tipo: 'Seco', compras: 1, kg: 125, total: 500_000 },
  ]);

  assert.deepEqual(
    bars.map((row) => row.label),
    ['Pergamino', 'Seco'],
  );
  assert.deepEqual(
    bars.map((row) => row.relativePercent),
    [100, 50],
  );
  assert.equal(bars[0].kg, 250);
  assert.notEqual(bars[0].key, bars[1].key);
});

test('las tarjetas de inventario usan paquetes, se ordenan por cantidad y no usan stock mínimo', () => {
  const bars = buildPresentationBars([
    { presentacion: '250 g', paquetes: 3, kg: 9 },
    { presentacion: '500 g', paquetes: 10, kg: 5 },
    { presentacion: '1 kg', paquetes: 2, kg: 2 },
  ]);

  assert.deepEqual(
    bars.map((row) => row.label),
    ['500 g', '250 g', '1 kg'],
  );
  assert.deepEqual(
    bars.map((row) => row.relativePercent),
    [100, 30, 20],
  );
  assert.equal(bars[0].paquetes, 10);
  assert.ok(Math.abs(bars[0].sharePercent - (10 / 15) * 100) < 0.0001);
  assert.ok(Math.abs(bars[1].sharePercent - (3 / 15) * 100) < 0.0001);

  const empty = buildPresentationBars([
    { presentacion: '250 g', paquetes: 0, kg: 0 },
    { presentacion: '500 g', paquetes: Number.NaN, kg: 0 },
  ]);
  assert.deepEqual(
    empty.map((row) => row.paquetes),
    [0, 0],
  );
  assert.deepEqual(
    empty.map((row) => row.sharePercent),
    [0, 0],
  );
});

test('solo las presentaciones con paquetes disponibles se muestran como stock vendible', () => {
  const bars = buildAvailablePresentationBars([
    { presentacion: '250 g', paquetes: 0, kg: 0 },
    { presentacion: '454 g', paquetes: 6, kg: 2.724 },
    { presentacion: '2.500 g', paquetes: 2, kg: 5 },
  ]);

  assert.deepEqual(
    bars.map((row) => row.label),
    ['454 g', '2.500 g'],
  );
  assert.deepEqual(
    bars.map((row) => row.paquetes),
    [6, 2],
  );
});
