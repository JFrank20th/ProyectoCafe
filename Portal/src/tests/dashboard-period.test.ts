import assert from 'node:assert/strict';
import { test } from 'node:test';

import {
  DASHBOARD_FILTER_LABEL_KEYS,
  DASHBOARD_FILTER_OPTIONS,
  DASHBOARD_PERIODS,
  DASHBOARD_PERIOD_LABEL_KEYS,
  DEFAULT_DASHBOARD_FILTER,
  DEFAULT_DASHBOARD_PERIOD,
  buildDashboardQueryString,
  formatPeriodRange,
  getDefaultCustomRange,
  hasAnyDashboardSection,
  isCustomRangeValid,
  isDashboardPeriod,
  isValidDateOnly,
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

test('el selector incluye rango personalizado y todo el historial', () => {
  assert.deepEqual(DASHBOARD_FILTER_OPTIONS, [
    '7d',
    '30d',
    '90d',
    'mes',
    'personalizado',
    'todo',
  ]);
  assert.equal(DASHBOARD_FILTER_LABEL_KEYS.personalizado, 'periodCustom');
  assert.equal(DASHBOARD_FILTER_LABEL_KEYS.todo, 'periodAll');
  assert.deepEqual(DEFAULT_DASHBOARD_FILTER, { mode: 'preset', period: '30d' });
});

test('buildDashboardQueryString arma la consulta según el filtro', () => {
  assert.equal(
    buildDashboardQueryString({ mode: 'preset', period: '90d' }),
    'periodo=90d',
  );
  assert.equal(buildDashboardQueryString({ mode: 'all' }), 'periodo=todo');
  assert.equal(
    buildDashboardQueryString({
      mode: 'custom',
      desde: '2026-11-01',
      hasta: '2026-11-30',
    }),
    'periodo=personalizado&desde=2026-11-01&hasta=2026-11-30',
  );
});

test('valida fechas reales y que el rango no esté invertido', () => {
  assert.equal(isValidDateOnly('2026-11-30'), true);
  assert.equal(isValidDateOnly('2026-02-31'), false);
  assert.equal(isValidDateOnly('2026-2-3'), false);
  assert.equal(isValidDateOnly(''), false);
  assert.equal(isCustomRangeValid('2026-11-01', '2026-11-30'), true);
  assert.equal(isCustomRangeValid('2026-11-30', '2026-11-30'), true);
  assert.equal(isCustomRangeValid('2026-11-30', '2026-11-01'), false);
  assert.equal(isCustomRangeValid('2026-11-01', ''), false);
});

test('el rango personalizado inicial cubre los últimos 30 días inclusivos', () => {
  assert.deepEqual(getDefaultCustomRange(new Date(2026, 10, 30, 15, 45)), {
    desde: '2026-11-01',
    hasta: '2026-11-30',
  });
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

test('Compras.Inventario no da acceso de consulta ni al dashboard de compras', () => {
  // La consulta de compras exige Compras.Compras:Ver; Compras.Inventario:Crear
  // solo conserva operaciones de inventario/regularización.
  for (const permission of [
    'perm:Compras.Inventario:Ver',
    'perm:Compras.Inventario:Crear',
  ]) {
    const sections = selectDashboardSections(hasFor([permission]));
    assert.equal(sections.compras, false);
  }

  const sections = selectDashboardSections(hasFor(['perm:Compras.Compras:Ver']));
  assert.equal(sections.compras, true);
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
