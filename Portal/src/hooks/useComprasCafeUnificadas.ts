'use client';

import { useCallback, useEffect, useMemo, useRef, useState } from 'react';

import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import {
  COMPRAS_CAFE_PATH,
  INVENTARIO_CAFE_PATH,
  type CompraCafeResumen,
  type InventarioCompraCafeResumen,
} from '@/lib/compras/cafe';
import {
  combinarFilas,
  type FilaCompraUnificada,
} from '@/lib/compras/unificacion';

export type UseComprasCafeUnificadasOptions = {
  canViewCompras: boolean;
  canViewInventario: boolean;
  refreshToken?: number;
};

export type ComprasCafeUnificadasErrors = {
  compras: unknown | null;
  inventario: unknown | null;
};

export type UseComprasCafeUnificadasResult = {
  filas: FilaCompraUnificada[];
  loading: boolean;
  errors: ComprasCafeUnificadasErrors;
  reload: () => Promise<boolean>;
};

export function useComprasCafeUnificadas({
  canViewCompras,
  canViewInventario,
  refreshToken = 0,
}: UseComprasCafeUnificadasOptions): UseComprasCafeUnificadasResult {
  const [compras, setCompras] = useState<CompraCafeResumen[]>([]);
  const [inventario, setInventario] = useState<InventarioCompraCafeResumen[]>([]);
  const [loading, setLoading] = useState(true);
  const [errors, setErrors] = useState<ComprasCafeUnificadasErrors>({
    compras: null,
    inventario: null,
  });
  const requestIdRef = useRef(0);

  const load = useCallback(async (): Promise<boolean> => {
    const requestId = ++requestIdRef.current;
    const isCurrent = () => requestIdRef.current === requestId;

    if (!canViewCompras && !canViewInventario) {
      setCompras([]);
      setInventario([]);
      setErrors({ compras: null, inventario: null });
      setLoading(false);
      return false;
    }

    setLoading(true);
    setErrors({ compras: null, inventario: null });

    if (!canViewCompras) setCompras([]);
    if (!canViewInventario) setInventario([]);

    let ok = true;
    const tasks: Promise<void>[] = [];

    if (canViewCompras) {
      tasks.push(
        apiFetch<CompraCafeResumen[]>(COMPRAS_CAFE_PATH).then(
          (list) => {
            if (!isCurrent()) return;
            setCompras(Array.isArray(list) ? list : []);
          },
          (error: unknown) => {
            ok = false;
            if (!isCurrent()) return;
            setErrors((previous) => ({ ...previous, compras: error ?? new Error('') }));
          },
        ),
      );
    }

    if (canViewInventario) {
      tasks.push(
        apiFetch<InventarioCompraCafeResumen[]>(INVENTARIO_CAFE_PATH).then(
          (list) => {
            if (!isCurrent()) return;
            setInventario(Array.isArray(list) ? list : []);
          },
          (error: unknown) => {
            ok = false;
            if (!isCurrent()) return;
            setErrors((previous) => ({
              ...previous,
              inventario: error ?? new Error(''),
            }));
          },
        ),
      );
    }

    await Promise.allSettled(tasks);
    if (isCurrent()) setLoading(false);
    return ok;
  }, [canViewCompras, canViewInventario]);

  useEffect(() => {
    void load();
    return () => {
      requestIdRef.current += 1;
    };
  }, [load, refreshToken]);

  const reload = useCallback(async (): Promise<boolean> => {
    invalidateApiCache();
    return load();
  }, [load]);

  const filas = useMemo(
    () => combinarFilas(compras, inventario),
    [compras, inventario],
  );

  return { filas, loading, errors, reload };
}
