'use client';

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';

import { ApiError, invalidateApiCache } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import {
  fetchClientesDashboard,
  fetchComprasDashboard,
  fetchInventarioDashboard,
  fetchMovimientosDashboard,
  fetchVentasDashboard,
} from '@/lib/dashboard/api';
import {
  dashboardFilterKey,
  hasAnyDashboardSection,
  selectDashboardSections,
} from '@/lib/dashboard/period';
import type {
  ClientesDashboard,
  ComprasDashboard,
  DashboardFilter,
  DashboardSectionSelection,
  InventarioDashboard,
  MovimientosDashboard,
  VentasDashboard,
} from '@/lib/dashboard/types';

export type DashboardSectionState<T> = {
  data: T | null;
  loading: boolean;
  /** Mensaje técnico opcional; la UI usa una etiqueta i18n genérica. */
  error: string | null;
  /** La API respondió 403: la sección existe pero no está autorizada. */
  forbidden: boolean;
};

export type DashboardDataState = {
  ventas: DashboardSectionState<VentasDashboard>;
  compras: DashboardSectionState<ComprasDashboard>;
  inventario: DashboardSectionState<InventarioDashboard>;
  movimientos: DashboardSectionState<MovimientosDashboard>;
  clientes: DashboardSectionState<ClientesDashboard>;
};

export type UseDashboardDataResult = DashboardDataState & {
  sections: DashboardSectionSelection;
  hasSections: boolean;
  isLoading: boolean;
  lastUpdated: Date | null;
  refresh: () => void;
};

function emptySection<T>(): DashboardSectionState<T> {
  return { data: null, loading: false, error: null, forbidden: false };
}

function loadingSection<T>(): DashboardSectionState<T> {
  return { data: null, loading: true, error: null, forbidden: false };
}

function failedSection<T>(error: unknown): DashboardSectionState<T> {
  if (error instanceof ApiError && error.status === 403) {
    return { data: null, loading: false, error: null, forbidden: true };
  }

  return {
    data: null,
    loading: false,
    error: error instanceof Error ? error.message : '',
    forbidden: false,
  };
}

export function useDashboardData(filter: DashboardFilter): UseDashboardDataResult {
  const { has } = useAuth();
  const filterKey = dashboardFilterKey(filter);
  const filterRef = useRef(filter);
  filterRef.current = filter;

  const sections = useMemo(() => selectDashboardSections(has), [has]);

  const [ventas, setVentas] = useState<DashboardSectionState<VentasDashboard>>(emptySection);
  const [compras, setCompras] = useState<DashboardSectionState<ComprasDashboard>>(emptySection);
  const [inventario, setInventario] =
    useState<DashboardSectionState<InventarioDashboard>>(emptySection);
  const [movimientos, setMovimientos] =
    useState<DashboardSectionState<MovimientosDashboard>>(emptySection);
  const [clientes, setClientes] = useState<DashboardSectionState<ClientesDashboard>>(emptySection);

  const [refreshToken, setRefreshToken] = useState(0);
  const [lastUpdated, setLastUpdated] = useState<Date | null>(null);

  const refresh = useCallback(() => {
    invalidateApiCache();
    setRefreshToken((current) => current + 1);
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    const { signal } = controller;

    setLastUpdated(null);
    setVentas(sections.ventas ? loadingSection() : emptySection());
    setCompras(sections.compras ? loadingSection() : emptySection());
    setInventario(sections.inventario ? loadingSection() : emptySection());
    setMovimientos(sections.movimientos ? loadingSection() : emptySection());
    setClientes(sections.clientes ? loadingSection() : emptySection());

    const tasks: Promise<void>[] = [];

    if (sections.ventas) {
      tasks.push(
        fetchVentasDashboard(filterRef.current, signal).then(
          (data) => {
            if (!signal.aborted) {
              setVentas({ data, loading: false, error: null, forbidden: false });
            }
          },
          (error: unknown) => {
            if (!signal.aborted) setVentas(failedSection(error));
          },
        ),
      );
    }

    if (sections.compras) {
      tasks.push(
        fetchComprasDashboard(filterRef.current, signal).then(
          (data) => {
            if (!signal.aborted) {
              setCompras({ data, loading: false, error: null, forbidden: false });
            }
          },
          (error: unknown) => {
            if (!signal.aborted) setCompras(failedSection(error));
          },
        ),
      );
    }

    if (sections.inventario) {
      tasks.push(
        fetchInventarioDashboard(filterRef.current, signal).then(
          (data) => {
            if (!signal.aborted) {
              setInventario({ data, loading: false, error: null, forbidden: false });
            }
          },
          (error: unknown) => {
            if (!signal.aborted) setInventario(failedSection(error));
          },
        ),
      );
    }

    if (sections.movimientos) {
      tasks.push(
        fetchMovimientosDashboard(filterRef.current, signal).then(
          (data) => {
            if (!signal.aborted) {
              setMovimientos({ data, loading: false, error: null, forbidden: false });
            }
          },
          (error: unknown) => {
            if (!signal.aborted) setMovimientos(failedSection(error));
          },
        ),
      );
    }

    if (sections.clientes) {
      tasks.push(
        fetchClientesDashboard(filterRef.current, signal).then(
          (data) => {
            if (!signal.aborted) {
              setClientes({ data, loading: false, error: null, forbidden: false });
            }
          },
          (error: unknown) => {
            if (!signal.aborted) setClientes(failedSection(error));
          },
        ),
      );
    }

    if (tasks.length === 0) {
      return () => controller.abort();
    }

    void Promise.allSettled(tasks).then(() => {
      if (!signal.aborted) setLastUpdated(new Date());
    });

    return () => controller.abort();
  }, [filterKey, sections, refreshToken]);

  const isLoading =
    ventas.loading ||
    compras.loading ||
    inventario.loading ||
    movimientos.loading ||
    clientes.loading;

  return {
    ventas,
    compras,
    inventario,
    movimientos,
    clientes,
    sections,
    hasSections: hasAnyDashboardSection(sections),
    isLoading,
    lastUpdated,
    refresh,
  };
}
