import assert from 'node:assert/strict';
import { test } from 'node:test';

import {
  DASHBOARD_PERIODS,
  DASHBOARD_PERIOD_LABEL_KEYS,
  DEFAULT_DASHBOARD_PERIOD,
  formatPeriodRange,
  hasAnyDashboardSection,
  isDashboardPeriod,
  selectDashboardSections,
} from '@/lib/dashboard/period';
import { createPermissionSet, hasModuleAction } from '@/lib/auth/permissions';

function hasFor(permissions: string[]) {
  const set = createPermissionSet(permissions);
  return (modulo: string, accion: string) => hasModuleAction(set, modulo, accion);
}

test('dashboard expone los cuatro períodos y el predeterminado 30d', () => {
  assert.deepEqual(DASHBOARD_PERIODS, ['7d', '30d', '90d', 'mes']);
  assert.equal(DEFAULT_DASHBOARD_PERIOD, '30d');
  assert.equal(isDashboardPeriod('7d'), true);
  assert.equal(isDashboardPeriod('mes'), true);
  assert.equal(isDashboardPeriod('1y'), false);
  assert.equal(isDashboardPeriod(null), false);
});

test('cada período tiene una clave i18n propia', () => {
  const labels = DASHBOARD_PERIODS.map((period) => DASHBOARD_PERIOD_LABEL_KEYS[period]);

  assert.deepEqual(labels, ['period7d', 'period30d', 'period90d', 'periodMonth']);
  assert.equal(new Set(labels).size, labels.length);
});

test('formatPeriodRange respeta las fechas inclusivas devueltas por la API', () => {
  assert.equal(
    formatPeriodRange({ desde: '2026-11-01', hasta: '2026-11-30' }, 'en-US'),
    'Nov 1, 2026 – Nov 30, 2026',
  );
  assert.equal(
    formatPeriodRange({ desde: '2026-11-30', hasta: '2026-11-30' }, 'en-US'),
    'Nov 30, 2026',
  );
  assert.equal(formatPeriodRange({ desde: '', hasta: '2026-11-30' }, 'en-US'), '');
});

test('el rango no se desplaza por zona horaria', () => {
  // El día 1 se interpreta como DateOnly UTC; nunca debe convertirse al día anterior.
  assert.match(
    formatPeriodRange({ desde: '2026-11-01', hasta: '2026-11-01' }, 'en-US'),
    /Nov 1, 2026/,
  );
});

test('las secciones se seleccionan según los permisos vigentes', () => {
  const full = selectDashboardSections(
    hasFor([
      'perm:Ventas.Ventas:Ver',
      'perm:Ventas.Clientes:Ver',
      'perm:Compras.Compras:Ver',
      'perm:Inventario.Lotes:Ver',
      'perm:Inventario.Existencias:Ver',
      'perm:Inventario.Movimientos:Ver',
    ]),
  );

  assert.deepEqual(full, {
    ventas: true,
    compras: true,
    inventario: true,
    movimientos: true,
    clientes: true,
  });
  assert.equal(hasAnyDashboardSection(full), true);
});

test('un usuario solo de Compras no obtiene secciones de Ventas', () => {
  const sections = selectDashboardSections(hasFor(['perm:Compras.Compras:Ver']));

  assert.deepEqual(sections, {
    ventas: false,
    compras: true,
    inventario: false,
    movimientos: false,
    clientes: false,
  });
});

test('Compras.Inventario por sí solo no muestra el dashboard de compras', () => {
  // El endpoint /dashboard/compras exige Compras.Compras:Ver; el inventario de
  // materia prima se consulta dentro del módulo de Compras.
  const sections = selectDashboardSections(hasFor(['perm:Compras.Inventario:Ver']));

  assert.equal(sections.compras, false);
});

test('Inventario exige Lotes y Existencias; Movimientos exige además su permiso', () => {
  const soloLotes = selectDashboardSections(hasFor(['perm:Inventario.Lotes:Ver']));
  assert.equal(soloLotes.inventario, false);
  assert.equal(soloLotes.movimientos, false);

  const inventarioCompleto = selectDashboardSections(
    hasFor(['perm:Inventario.Lotes:Ver', 'perm:Inventario.Existencias:Ver']),
  );
  assert.equal(inventarioCompleto.inventario, true);
  assert.equal(inventarioCompleto.movimientos, false);

  const conMovimientos = selectDashboardSections(
    hasFor([
      'perm:Inventario.Lotes:Ver',
      'perm:Inventario.Existencias:Ver',
      'perm:Inventario.Movimientos:Ver',
    ]),
  );
  assert.equal(conMovimientos.inventario, true);
  assert.equal(conMovimientos.movimientos, true);
});

test('Clientes depende de Ventas.Clientes y una cuenta sin permisos no tiene secciones', () => {
  const clientes = selectDashboardSections(hasFor(['perm:Ventas.Clientes:Ver']));
  assert.equal(clientes.clientes, true);
  assert.equal(clientes.ventas, false);

  const vacio = selectDashboardSections(hasFor([]));
  assert.equal(hasAnyDashboardSection(vacio), false);
});
