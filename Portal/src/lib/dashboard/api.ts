import { apiFetch } from '@/lib/api/client';

import type {
  ClientesDashboard,
  ComprasDashboard,
  DashboardPeriod,
  InventarioDashboard,
  MovimientosDashboard,
  VentasDashboard,
} from './types';

export const DASHBOARD_API_BASE = '/api/v1/dashboard';

function dashboardUrl(path: string, periodo: DashboardPeriod): string {
  return `${DASHBOARD_API_BASE}${path}?periodo=${encodeURIComponent(periodo)}`;
}

export function fetchVentasDashboard(
  periodo: DashboardPeriod,
  signal?: AbortSignal,
): Promise<VentasDashboard> {
  return apiFetch<VentasDashboard>(dashboardUrl('/ventas', periodo), { signal });
}

export function fetchComprasDashboard(
  periodo: DashboardPeriod,
  signal?: AbortSignal,
): Promise<ComprasDashboard> {
  return apiFetch<ComprasDashboard>(dashboardUrl('/compras', periodo), { signal });
}

export function fetchInventarioDashboard(
  periodo: DashboardPeriod,
  signal?: AbortSignal,
): Promise<InventarioDashboard> {
  return apiFetch<InventarioDashboard>(dashboardUrl('/inventario', periodo), { signal });
}

export function fetchMovimientosDashboard(
  periodo: DashboardPeriod,
  signal?: AbortSignal,
): Promise<MovimientosDashboard> {
  return apiFetch<MovimientosDashboard>(dashboardUrl('/inventario/movimientos', periodo), {
    signal,
  });
}

export function fetchClientesDashboard(
  periodo: DashboardPeriod,
  signal?: AbortSignal,
): Promise<ClientesDashboard> {
  return apiFetch<ClientesDashboard>(dashboardUrl('/clientes', periodo), { signal });
}
