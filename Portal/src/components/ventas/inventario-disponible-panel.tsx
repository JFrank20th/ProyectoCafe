'use client';

import { useEffect, useMemo, useState } from 'react';

import { LoteInventarioCard } from '@/components/ventas/lote-inventario-card';
import { useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  type ExistenciaCafe,
  type LoteCafeResumen,
  type PresentacionCafe,
  type TipoCafe,
} from '@/lib/inventario/cafe';
import {
  agruparExistenciasPorLote,
  contarPresentacionesDisponibles,
  listarTiposTuesteDisponibles,
  normalizarTipoTueste,
} from '@/lib/ventas/inventario-disponible';
import {
  countLotesSinTrazabilidad,
  filterLotesVendibles,
} from '@/lib/ventas/ventas';

import Alert from '@mui/material/Alert';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

export type InventarioDisponiblePanelProps = {
  canQuery: boolean;
  canLoadCatalogs: boolean;
  refreshToken?: number;
};

export function InventarioDisponiblePanel({
  canQuery,
  canLoadCatalogs,
  refreshToken = 0,
}: InventarioDisponiblePanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');
  const ti = useTranslations('inventory');

  const [lotes, setLotes] = useState<LoteCafeResumen[]>([]);
  const [presentaciones, setPresentaciones] = useState<PresentacionCafe[]>([]);
  const [tiposCafe, setTiposCafe] = useState<TipoCafe[]>([]);
  const [existencias, setExistencias] = useState<ExistenciaCafe[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [loteFiltro, setLoteFiltro] = useState<string>('all');
  const [presentacionFiltro, setPresentacionFiltro] = useState<string>('all');
  const [tipoCafeFiltro, setTipoCafeFiltro] = useState<string>('all');
  const [tipoTuesteFiltro, setTipoTuesteFiltro] = useState<string>('all');

  async function loadAll(force = false) {
    if (!canQuery) {
      setLotes([]);
      setExistencias([]);
      setError(null);
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);

    const requestInit: RequestInit | undefined = force ? { cache: 'reload' } : undefined;

    try {
      // Una sola lectura de existencias para todos los lotes; el filtro por
      // lote se resuelve en memoria y no vuelve a consultar la API.
      const [lotesList, existenciasList] = await Promise.all([
        apiFetch<LoteCafeResumen[]>('/api/v1/inventario/lotes', requestInit),
        apiFetch<ExistenciaCafe[]>('/api/v1/inventario/existencias', requestInit),
      ]);

      setLotes(lotesList);
      setExistencias(existenciasList);
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : ts('inventoryLoadError'),
      );
    } finally {
      setLoading(false);
    }
  }

  async function loadCatalogs() {
    if (!canLoadCatalogs) return;

    try {
      const [presentacionesList, tiposList] = await Promise.all([
        apiFetch<PresentacionCafe[]>('/api/v1/inventario/presentaciones'),
        apiFetch<TipoCafe[]>('/api/v1/inventario/tipos-cafe'),
      ]);
      setPresentaciones(presentacionesList);
      setTiposCafe(tiposList);
    } catch {
      // Los filtros de catálogo son opcionales; no bloquean la consulta principal.
    }
  }

  useEffect(() => {
    void loadAll(refreshToken > 0);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canQuery, refreshToken]);

  useEffect(() => {
    void loadCatalogs();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canLoadCatalogs]);

  const blockedLotes = useMemo(
    () => lotes.filter((lote) => lote.trazabilidadCompleta === false),
    [lotes],
  );

  const traceableLotes = useMemo(
    () => filterLotesVendibles(lotes),
    [lotes],
  );

  const blockedLotesCount = useMemo(
    () => countLotesSinTrazabilidad(lotes),
    [lotes],
  );

  const tiposTuesteDisponibles = useMemo(
    () => listarTiposTuesteDisponibles(traceableLotes),
    [traceableLotes],
  );

  const tipoTuestePorLoteId = useMemo(
    () =>
      new Map(
        lotes.map((lote) => [
          lote.loteCafeId,
          normalizarTipoTueste(lote.tipoTuesteCafeNombre),
        ]),
      ),
    [lotes],
  );

  const filteredExistencias = useMemo<ExistenciaCafe[]>(() => {
    const blockedIds = new Set(blockedLotes.map((lote) => lote.loteCafeId));
    return existencias.filter((existencia) => {
      if (existencia.cantidadPaquetes <= 0) return false;
      if (blockedIds.has(existencia.loteCafeId)) return false;
      if (
        loteFiltro !== 'all' &&
        String(existencia.loteCafeId) !== loteFiltro
      ) {
        return false;
      }
      if (
        presentacionFiltro !== 'all' &&
        String(existencia.presentacionCafeId) !== presentacionFiltro
      ) {
        return false;
      }
      if (
        tipoCafeFiltro !== 'all' &&
        String(existencia.tipoCafeId) !== tipoCafeFiltro
      ) {
        return false;
      }
      if (
        tipoTuesteFiltro !== 'all' &&
        tipoTuestePorLoteId.get(existencia.loteCafeId) !== tipoTuesteFiltro
      ) {
        return false;
      }
      return true;
    });
  }, [
    existencias,
    presentacionFiltro,
    tipoCafeFiltro,
    tipoTuesteFiltro,
    tipoTuestePorLoteId,
    blockedLotes,
    loteFiltro,
  ]);

  const lotesDisponibles = useMemo(
    () => agruparExistenciasPorLote(filteredExistencias, lotes),
    [filteredExistencias, lotes],
  );

  const presentacionesDisponiblesCount = useMemo(
    () => contarPresentacionesDisponibles(lotesDisponibles),
    [lotesDisponibles],
  );

  function clearFilters() {
    setLoteFiltro('all');
    setPresentacionFiltro('all');
    setTipoCafeFiltro('all');
    setTipoTuesteFiltro('all');
  }

  if (!canQuery) {
    return (
      <Alert severity="info">{ts('inventoryNoPermission')}</Alert>
    );
  }

  return (
    <Card variant="outlined">
      <CardHeader
        title={ts('inventoryTitle')}
        subheader={ts('inventorySummary', {
          lots: lotesDisponibles.length,
          presentations: presentacionesDisponiblesCount,
        })}
        action={
          <Button
            variant="outlined"
            size="small"
            onClick={() => void loadAll(true)}
            disabled={loading}
          >
            {tc('refresh')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {error ? <Alert severity="error">{error}</Alert> : null}
          {blockedLotesCount > 0 ? (
            <Alert severity="warning">
              {ts('inventoryBlockedLotsWarning', { count: blockedLotesCount })}
            </Alert>
          ) : null}

          <Stack
            direction={{ xs: 'column', md: 'row' }}
            spacing={2}
            alignItems={{ xs: 'stretch', md: 'center' }}
            useFlexGap
            flexWrap="wrap"
          >
            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
              <InputLabel id="ventas-lote-filter-label">{ts('filterByLot')}</InputLabel>
              <Select
                labelId="ventas-lote-filter-label"
                label={ts('filterByLot')}
                value={loteFiltro}
                onChange={(event: SelectChangeEvent) => setLoteFiltro(event.target.value)}
              >
                <MenuItem value="all">{ts('allLots')}</MenuItem>
                {traceableLotes.map((lote) => (
                  <MenuItem key={lote.loteCafeId} value={String(lote.loteCafeId)}>
                    {lote.codigoLote}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
              <InputLabel id="ventas-presentacion-filter-label">{tf('presentation')}</InputLabel>
              <Select
                labelId="ventas-presentacion-filter-label"
                label={tf('presentation')}
                value={presentacionFiltro}
                onChange={(event: SelectChangeEvent) => setPresentacionFiltro(event.target.value)}
                disabled={!canLoadCatalogs}
              >
                <MenuItem value="all">{ts('allPresentations')}</MenuItem>
                {presentaciones.map((presentacion) => (
                  <MenuItem
                    key={presentacion.presentacionCafeId}
                    value={String(presentacion.presentacionCafeId)}
                  >
                    {presentacion.nombre}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
              <InputLabel id="ventas-tipo-cafe-filter-label">{tf('coffeeType')}</InputLabel>
              <Select
                labelId="ventas-tipo-cafe-filter-label"
                label={tf('coffeeType')}
                value={tipoCafeFiltro}
                onChange={(event: SelectChangeEvent) => setTipoCafeFiltro(event.target.value)}
                disabled={!canLoadCatalogs}
              >
                <MenuItem value="all">{ts('allCoffeeTypes')}</MenuItem>
                {tiposCafe.map((tipoCafe) => (
                  <MenuItem key={tipoCafe.tipoCafeId} value={String(tipoCafe.tipoCafeId)}>
                    {tipoCafe.nombre}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
              <InputLabel id="ventas-tipo-tueste-filter-label">
                {ti('tipoTuesteLabel')}
              </InputLabel>
              <Select
                labelId="ventas-tipo-tueste-filter-label"
                label={ti('tipoTuesteLabel')}
                value={tipoTuesteFiltro}
                onChange={(event: SelectChangeEvent) => setTipoTuesteFiltro(event.target.value)}
              >
                <MenuItem value="all">{ts('allRoastTypes')}</MenuItem>
                {tiposTuesteDisponibles.map((tipoTueste) => (
                  <MenuItem key={tipoTueste} value={tipoTueste}>
                    {tipoTueste}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <Button
              variant="text"
              onClick={clearFilters}
              disabled={
                loteFiltro === 'all' &&
                presentacionFiltro === 'all' &&
                tipoCafeFiltro === 'all' &&
                tipoTuesteFiltro === 'all'
              }
            >
              {ti('clearFilters')}
            </Button>
          </Stack>

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : lotesDisponibles.length === 0 ? (
            <Alert severity="info">{ts('noAvailableInventory')}</Alert>
          ) : (
            <Box
              role="list"
              aria-label={ts('inventoryTitle')}
              sx={{
                display: 'grid',
                gap: 2,
                alignItems: 'stretch',
                gridTemplateColumns: {
                  xs: 'minmax(0, 1fr)',
                  sm: 'repeat(auto-fill, minmax(300px, 1fr))',
                },
                minWidth: 0,
              }}
            >
              {lotesDisponibles.map((lote) => (
                <LoteInventarioCard key={lote.loteCafeId} lote={lote} />
              ))}
            </Box>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}