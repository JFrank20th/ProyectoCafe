import { apiFetch } from '@/lib/api/client';

import type {
  ClientesDashboard,
  ComprasDashboard,
  DashboardFilter,
  InventarioDashboard,
  MovimientosDashboard,
  VentasDashboard,
} from './types';
import { buildDashboardQueryString } from './period';

export const DASHBOARD_API_BASE = '/api/v1/dashboard';

function dashboardUrl(path: string, filter: DashboardFilter): string {
  return `${DASHBOARD_API_BASE}${path}?${buildDashboardQueryString(filter)}`;
}

export function fetchVentasDashboard(
  filter: DashboardFilter,
  signal?: AbortSignal,
): Promise<VentasDashboard> {
  return apiFetch<VentasDashboard>(dashboardUrl('/ventas', filter), { signal });
}

export function fetchComprasDashboard(
  filter: DashboardFilter,
  signal?: AbortSignal,
): Promise<ComprasDashboard> {
  return apiFetch<ComprasDashboard>(dashboardUrl('/compras', filter), { signal });
}

export function fetchInventarioDashboard(
  filter: DashboardFilter,
  signal?: AbortSignal,
): Promise<InventarioDashboard> {
  return apiFetch<InventarioDashboard>(dashboardUrl('/inventario', filter), { signal });
}

export function fetchMovimientosDashboard(
  filter: DashboardFilter,
  signal?: AbortSignal,
): Promise<MovimientosDashboard> {
  return apiFetch<MovimientosDashboard>(dashboardUrl('/inventario/movimientos', filter), {
    signal,
  });
}

export function fetchClientesDashboard(
  filter: DashboardFilter,
  signal?: AbortSignal,
): Promise<ClientesDashboard> {
  return apiFetch<ClientesDashboard>(dashboardUrl('/clientes', filter), { signal });
}
