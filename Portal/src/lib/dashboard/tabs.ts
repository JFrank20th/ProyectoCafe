import type { DashboardSectionSelection } from './types';

/** Orden fijo de las pestañas del Dashboard. */
export const DASHBOARD_TAB_IDS = [
  'resumen',
  'ventas',
  'compras',
  'inventario',
  'clientes',
] as const;

export type DashboardTab = (typeof DASHBOARD_TAB_IDS)[number];

export const DEFAULT_DASHBOARD_TAB: DashboardTab = 'resumen';

/** Claves i18n (namespace `dashboard`) para la etiqueta de cada pestaña. */
export const DASHBOARD_TAB_LABEL_KEYS: Record<DashboardTab, string> = {
  resumen: 'tabResumen',
  ventas: 'tabVentas',
  compras: 'tabCompras',
  inventario: 'tabInventario',
  clientes: 'tabClientes',
};

/** Claves i18n (namespace `dashboard`) para la descripción de cada pestaña. */
export const DASHBOARD_TAB_DESCRIPTION_KEYS: Record<DashboardTab, string> = {
  resumen: 'tabResumenDescription',
  ventas: 'tabVentasDescription',
  compras: 'tabComprasDescription',
  inventario: 'tabInventarioDescription',
  clientes: 'tabClientesDescription',
};

/**
 * Calcula las pestañas visibles según las secciones permitidas.
 *
 * Resumen solo aparece si el usuario tiene al menos una sección permitida.
 * Movimientos no tiene pestaña propia: su contenido vive dentro de Inventario.
 */
export function getAvailableDashboardTabs(
  sections: DashboardSectionSelection,
): DashboardTab[] {
  const hasAnySection = Object.values(sections).some(Boolean);
  if (!hasAnySection) return [];

  const tabs: DashboardTab[] = [...DASHBOARD_TAB_IDS].filter((tab) => {
    if (tab === 'resumen') return true;
    return sections[tab];
  });

  return tabs;
}

/**
 * Resuelve la pestaña activa. Si no hay una activa válida disponible,
 * vuelve a Resumen.
 */
export function resolveDashboardTab(
  activeTab: DashboardTab | null | undefined,
  availableTabs: readonly DashboardTab[],
): DashboardTab {
  if (activeTab && availableTabs.includes(activeTab)) return activeTab;
  return DEFAULT_DASHBOARD_TAB;
}
