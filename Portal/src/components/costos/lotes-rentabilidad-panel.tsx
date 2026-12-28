'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';

import RefreshIcon from '@mui/icons-material/Refresh';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Skeleton from '@mui/material/Skeleton';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { SectionCard } from '@/components/dashboard/section-card';
import { TablaLotesRentabilidad } from '@/components/costos/tabla-lotes-rentabilidad';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import { getResumenRentabilidad } from '@/lib/costos/api';
import {
  estadoCosteoKey,
  estadosCosteoDisponibles,
} from '@/lib/costos/lote';
import { formatInteger } from '@/lib/dashboard/format';
import { extractDateOnly, isDateOnlyInRange } from '@/lib/fechas';
import type { LoteCafeResumen } from '@/lib/inventario/cafe';
import type {
  RentabilidadLoteResumen,
  RentabilidadResumen,
} from '@/lib/costos/rentabilidad';

type MargenFiltro = 'all' | 'high' | 'medium' | 'negative' | 'none';

export type LotesRentabilidadPanelProps = {
  canOpenCostSheet: boolean;
  canLoadInventoryLotes: boolean;
};

type LoteConVariedad = RentabilidadLoteResumen & { variedad: string | null };

function variedadDeLote(lote: LoteCafeResumen): string {
  const nombres = (lote.variedades ?? [])
    .map((variedad) => variedad.nombre)
    .filter(Boolean)
    .join(', ');
  return nombres || lote.variedadCafeNombre || '';
}

function normalizar(value: string): string {
  return value
    .toLocaleLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '');
}

export function LotesRentabilidadPanel({
  canOpenCostSheet,
  canLoadInventoryLotes,
}: LotesRentabilidadPanelProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  const [resumen, setResumen] = useState<RentabilidadResumen | null>(null);
  const [inventario, setInventario] = useState<LoteCafeResumen[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);

  const [query, setQuery] = useState('');
  const [fechaDesde, setFechaDesde] = useState('');
  const [fechaHasta, setFechaHasta] = useState('');
  const [estadoCosteo, setEstadoCosteo] = useState('');
  const [variedadFiltro, setVariedadFiltro] = useState('');
  const [margenFiltro, setMargenFiltro] = useState<MargenFiltro>('all');

  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    async function load() {
      setLoading(true);
      setError(null);

      const [resumenResult, lotesResult] = await Promise.allSettled([
        getResumenRentabilidad(undefined, controller.signal, {
          incluirSinVentas: true,
        }),
        canLoadInventoryLotes
          ? apiFetch<LoteCafeResumen[]>('/api/v1/inventario/lotes', {
              signal: controller.signal,
            })
          : Promise.resolve([] as LoteCafeResumen[]),
      ]);

      if (!active) return;

      if (resumenResult.status === 'fulfilled') {
        setResumen(resumenResult.value);
      } else if (!controller.signal.aborted) {
        setResumen(null);
        setError(
          resumenResult.reason instanceof Error
            ? resumenResult.reason.message
            : t('errorLoadingResumen'),
        );
      }

      setInventario(lotesResult.status === 'fulfilled' ? lotesResult.value : []);

      if (active) setLoading(false);
    }

    void load();
    return () => {
      active = false;
      controller.abort();
    };
  }, [canLoadInventoryLotes, refreshToken, t]);

  const variedadesPorLote = useMemo(() => {
    const map = new Map<number, string>();
    for (const lote of inventario) {
      map.set(lote.loteCafeId, variedadDeLote(lote));
    }
    return map;
  }, [inventario]);

  const rows = useMemo<LoteConVariedad[]>(() => {
    return (resumen?.topLotes ?? []).map((lote) => ({
      ...lote,
      variedad: variedadesPorLote.get(lote.loteCafeId) ?? null,
    }));
  }, [resumen?.topLotes, variedadesPorLote]);

  const estadosDisponibles = useMemo(
    () => estadosCosteoDisponibles(rows.map((row) => row.estadoCosteo)),
    [rows],
  );

  const variedadOptions = useMemo(() => {
    const set = new Set<string>();
    for (const row of rows) {
      if (row.variedad) set.add(row.variedad);
    }
    return [...set].sort((a, b) => a.localeCompare(b));
  }, [rows]);

  const filtered = useMemo(() => {
    const queryNormalized = normalizar(query.trim());

    return rows.filter((row) => {
      const fecha = extractDateOnly(row.fechaProduccion);
      if (!isDateOnlyInRange(fecha, fechaDesde || undefined, fechaHasta || undefined)) {
        return false;
      }
      if (estadoCosteo && String(row.estadoCosteo) !== estadoCosteo) return false;

      if (variedadFiltro) {
        const variedad = row.variedad ?? '';
        if (variedad !== variedadFiltro) return false;
      }

      const margen = row.margenNeto ?? null;
      switch (margenFiltro) {
        case 'high':
          if (margen === null || margen < 30) return false;
          break;
        case 'medium':
          if (margen === null || margen < 0 || margen >= 30) return false;
          break;
        case 'negative':
          if (margen === null || margen >= 0) return false;
          break;
        case 'none':
          if (margen !== null) return false;
          break;
        default:
          break;
      }

      if (queryNormalized) {
        const haystack = normalizar(`${row.codigoLote} ${row.variedad ?? ''}`);
        if (!haystack.includes(queryNormalized)) return false;
      }

      return true;
    });
  }, [estadoCosteo, fechaDesde, fechaHasta, margenFiltro, query, rows, variedadFiltro]);

  const refresh = useCallback(() => {
    invalidateApiCache();
    setRefreshToken((value) => value + 1);
  }, []);

  function clearFilters() {
    setQuery('');
    setFechaDesde('');
    setFechaHasta('');
    setEstadoCosteo('');
    setVariedadFiltro('');
    setMargenFiltro('all');
  }

  return (
    <Stack spacing={2} sx={{ minWidth: 0 }}>
      <SectionCard
        title={t('lotesFiltrosTitle')}
        subtitle={t('lotesFiltrosSubtitle')}
        icon={undefined}
        minHeight={0}
      >
        <Box
          sx={{
            display: 'grid',
            gap: 1.5,
            gridTemplateColumns: {
              xs: 'minmax(0, 1fr)',
              sm: 'repeat(2, minmax(0, 1fr))',
              lg: 'repeat(3, minmax(0, 1fr))',
            },
            '& > *': { minWidth: 0 },
          }}
        >
          <TextField
            size="small"
            label={t('filterSearch')}
            value={query}
            onChange={(event) => setQuery(event.target.value)}
            fullWidth
          />
          <TextField
            size="small"
            type="date"
            label={t('filterDesde')}
            value={fechaDesde}
            onChange={(event) => setFechaDesde(event.target.value)}
            slotProps={{ inputLabel: { shrink: true } }}
            fullWidth
          />
          <TextField
            size="small"
            type="date"
            label={t('filterHasta')}
            value={fechaHasta}
            onChange={(event) => setFechaHasta(event.target.value)}
            slotProps={{ inputLabel: { shrink: true } }}
            fullWidth
          />
          <TextField
            select
            size="small"
            label={t('filterEstadoCosteo')}
            value={estadoCosteo}
            onChange={(event) => setEstadoCosteo(event.target.value)}
            fullWidth
          >
            <MenuItem value="">{t('allCostingStates')}</MenuItem>
            {estadosDisponibles.map((estado) => (
              <MenuItem key={estado} value={String(estado)}>
                {t(estadoCosteoKey(estado))}
              </MenuItem>
            ))}
          </TextField>
          <TextField
            select
            size="small"
            label={t('filterVariedad')}
            value={variedadFiltro}
            onChange={(event) => setVariedadFiltro(event.target.value)}
            fullWidth
            disabled={!canLoadInventoryLotes}
            helperText={!canLoadInventoryLotes ? t('varietyPermissionMissing') : undefined}
          >
            <MenuItem value="">{t('allVariedades')}</MenuItem>
            {variedadOptions.map((variedad) => (
              <MenuItem key={variedad} value={variedad}>
                {variedad}
              </MenuItem>
            ))}
          </TextField>
          <TextField
            select
            size="small"
            label={t('filterMargen')}
            value={margenFiltro}
            onChange={(event) => setMargenFiltro(event.target.value as MargenFiltro)}
            fullWidth
          >
            <MenuItem value="all">{t('marginAll')}</MenuItem>
            <MenuItem value="high">{t('marginHigh')}</MenuItem>
            <MenuItem value="medium">{t('marginMedium')}</MenuItem>
            <MenuItem value="negative">{t('marginNegative')}</MenuItem>
            <MenuItem value="none">{t('marginNone')}</MenuItem>
          </TextField>
        </Box>

        <Stack
          direction="row"
          spacing={1}
          alignItems="center"
          justifyContent="space-between"
          sx={{ mt: 1.5 }}
        >
          <Typography variant="body2" color="text.secondary">
            {t('lotesCount', { count: formatInteger(locale, filtered.length) })}
          </Typography>
          <Stack direction="row" spacing={1}>
            <Button size="small" variant="text" onClick={clearFilters}>
              {t('clearFilters')}
            </Button>
            <Button
              size="small"
              variant="outlined"
              startIcon={<RefreshIcon />}
              onClick={refresh}
              disabled={loading}
            >
              {t('refresh')}
            </Button>
          </Stack>
        </Stack>
      </SectionCard>

      {error ? (
        <Alert
          severity="error"
          action={
            <Button color="inherit" size="small" onClick={refresh}>
              {t('retry')}
            </Button>
          }
        >
          {error}
        </Alert>
      ) : null}

      <SectionCard
        title={t('lotesCostosTitle')}
        subtitle={t('lotesCostosSubtitle')}
        minHeight={240}
        contentSx={{ pt: 1 }}
      >
        {loading ? (
          <Stack spacing={1} aria-busy="true">
            {Array.from({ length: 5 }).map((_, index) => (
              <Skeleton key={index} variant="text" height={42} />
            ))}
          </Stack>
        ) : filtered.length === 0 ? (
          <Alert severity="info">{t('noLotesPeriodo')}</Alert>
        ) : (
          <TablaLotesRentabilidad
            rows={filtered}
            canOpenCostSheet={canOpenCostSheet}
            showVariety={canLoadInventoryLotes}
          />
        )}
      </SectionCard>
    </Stack>
  );
}
