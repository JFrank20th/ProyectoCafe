import assert from 'node:assert/strict';
import test from 'node:test';

import { selectDashboardSections } from '@/lib/dashboard/period';
import {
  DASHBOARD_TAB_IDS,
  getAvailableDashboardTabs,
  resolveDashboardTab,
  type DashboardTab,
} from '@/lib/dashboard/tabs';
import type { DashboardSectionSelection } from '@/lib/dashboard/types';

function sectionsFor(permissions: readonly string[]): DashboardSectionSelection {
  const allowed = new Set(permissions);
  return selectDashboardSections((modulo, accion) => allowed.has(`${modulo}.${accion}`));
}

const ALL_PERMISSIONS = [
  'Ventas.Ventas.Ver',
  'Compras.Compras.Ver',
  'Inventario.Lotes.Ver',
  'Inventario.Existencias.Ver',
  'Inventario.Movimientos.Ver',
  'Ventas.Clientes.Ver',
] as const;

test('sin permisos no hay pestañas disponibles', () => {
  const sections = sectionsFor([]);

  assert.deepEqual(getAvailableDashboardTabs(sections), []);
});

test('solo Ventas muestra Resumen y Ventas', () => {
  const sections = sectionsFor(['Ventas.Ventas.Ver']);

  assert.deepEqual(getAvailableDashboardTabs(sections), ['resumen', 'ventas']);
});

test('solo Clientes muestra Resumen y Clientes', () => {
  const sections = sectionsFor(['Ventas.Clientes.Ver']);

  assert.deepEqual(getAvailableDashboardTabs(sections), ['resumen', 'clientes']);
});

test('Inventario sin Movimientos muestra Resumen e Inventario', () => {
  const sections = sectionsFor(['Inventario.Lotes.Ver', 'Inventario.Existencias.Ver']);

  assert.equal(sections.inventario, true);
  assert.equal(sections.movimientos, false);
  assert.deepEqual(getAvailableDashboardTabs(sections), ['resumen', 'inventario']);
});

test('Inventario con Movimientos mantiene solo la pestaña Inventario', () => {
  const sections = sectionsFor([
    'Inventario.Lotes.Ver',
    'Inventario.Existencias.Ver',
    'Inventario.Movimientos.Ver',
  ]);

  assert.equal(sections.inventario, true);
  assert.equal(sections.movimientos, true);

  const tabs = getAvailableDashboardTabs(sections);
  assert.deepEqual(tabs, ['resumen', 'inventario']);
  assert.equal((tabs as string[]).includes('movimientos'), false);
});

test('con todos los permisos las pestañas respetan el orden fijo', () => {
  const sections = sectionsFor(ALL_PERMISSIONS);

  assert.deepEqual(DASHBOARD_TAB_IDS, [
    'resumen',
    'ventas',
    'compras',
    'inventario',
    'clientes',
  ]);
  assert.deepEqual(getAvailableDashboardTabs(sections), [
    'resumen',
    'ventas',
    'compras',
    'inventario',
    'clientes',
  ]);
});

test('la pestaña activa vuelve a Resumen cuando deja de estar disponible', () => {
  const available: DashboardTab[] = ['resumen', 'ventas'];

  assert.equal(resolveDashboardTab('ventas', available), 'ventas');
  assert.equal(resolveDashboardTab('compras', available), 'resumen');
  assert.equal(resolveDashboardTab(null, available), 'resumen');
  assert.equal(resolveDashboardTab('clientes', []), 'resumen');
});
