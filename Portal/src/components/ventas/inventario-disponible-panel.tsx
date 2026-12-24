'use client';

import { useEffect, useMemo, useState } from 'react';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  type ExistenciaCafe,
  type LoteCafeResumen,
  type PresentacionCafe,
  type TipoCafe,
} from '@/lib/inventario/cafe';
import {
  countLotesSinTrazabilidad,
  filterLotesVendibles,
} from '@/lib/ventas/ventas';


import Alert from '@mui/material/Alert';

import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';

import Typography from '@mui/material/Typography';

type ConsolidatedExistencia = ExistenciaCafe & { loteCodigo: string };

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
  const locale = useLocale();

  const [lotes, setLotes] = useState<LoteCafeResumen[]>([]);
  const [presentaciones, setPresentaciones] = useState<PresentacionCafe[]>([]);
  const [tiposCafe, setTiposCafe] = useState<TipoCafe[]>([]);
  const [existencias, setExistencias] = useState<ExistenciaCafe[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [loteFiltro, setLoteFiltro] = useState<string>('all');
  const [presentacionFiltro, setPresentacionFiltro] = useState<string>('all');
  const [tipoCafeFiltro, setTipoCafeFiltro] = useState<string>('all');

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

  const loteCodigoById = useMemo(
    () => new Map(lotes.map((lote) => [lote.loteCafeId, lote.codigoLote])),
    [lotes],
  );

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

  const filteredExistencias = useMemo<ConsolidatedExistencia[]>(() => {
    const blockedIds = new Set(blockedLotes.map((lote) => lote.loteCafeId));
    return existencias
      .filter((existencia) => {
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
        return true;
      })
      .map((existencia) => ({
        ...existencia,
        loteCodigo:
          loteCodigoById.get(existencia.loteCafeId) ?? String(existencia.loteCafeId),
      }));
  }, [
    existencias,
    presentacionFiltro,
    tipoCafeFiltro,
    blockedLotes,
    loteFiltro,
    loteCodigoById,
  ]);

  const { sortedRows: sortedExistencias, sortProps: existenciaSortProps } =
    useTableSort(filteredExistencias, {
      lote: (existencia) => existencia.loteCodigo,
      presentacion: (existencia) => existencia.presentacionNombre,
      tipoCafe: (existencia) => existencia.tipoCafeNombre,
      paquetes: (existencia) => existencia.cantidadPaquetes,
      pesoNeto: (existencia) => existencia.pesoNetoKg,
    });

  function clearFilters() {
    setLoteFiltro('all');
    setPresentacionFiltro('all');
    setTipoCafeFiltro('all');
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
        subheader={ts('inventoryCount', { count: filteredExistencias.length })}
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

            <Button
              variant="text"
              onClick={clearFilters}
              disabled={
                loteFiltro === 'all' &&
                presentacionFiltro === 'all' &&
                tipoCafeFiltro === 'all'
              }
            >
              {ti('clearFilters')}
            </Button>
          </Stack>

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : filteredExistencias.length === 0 ? (
            <Alert severity="info">{ts('noAvailableInventory')}</Alert>
          ) : (
            <ResponsiveTable summaryColumns={[0, 1]}>
              <Table size="small" sx={{ minWidth: 720 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...existenciaSortProps('lote')}>{tf('lotCode')}</SortableTableCell>
                    <SortableTableCell {...existenciaSortProps('presentacion')}>{tf('presentation')}</SortableTableCell>
                    <SortableTableCell {...existenciaSortProps('tipoCafe')}>{tf('coffeeType')}</SortableTableCell>
                    <SortableTableCell align="right" {...existenciaSortProps('paquetes')}>{tf('packages')}</SortableTableCell>
                    <SortableTableCell align="right" {...existenciaSortProps('pesoNeto')}>{tf('netWeight')}</SortableTableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedExistencias.map((existencia) => (
                    <TableRow key={existencia.loteCafeExistenciaId} hover>
                      <TableCell>{existencia.loteCodigo}</TableCell>
                      <TableCell>
                        <Stack spacing={0.25}>
                          <Typography variant="body2">{existencia.presentacionNombre}</Typography>
                          <Typography variant="caption" color="text.secondary">
                            {existencia.presentacionCodigo}
                          </Typography>
                        </Stack>
                      </TableCell>
                      <TableCell>
                        <Stack spacing={0.25}>
                          <Typography variant="body2">{existencia.tipoCafeNombre}</Typography>
                          <Typography variant="caption" color="text.secondary">
                            {existencia.tipoCafeCodigo}
                          </Typography>
                        </Stack>
                      </TableCell>
                      <TableCell align="right">
                        {new Intl.NumberFormat(locale, { maximumFractionDigits: 0 }).format(
                          existencia.cantidadPaquetes,
                        )}
                      </TableCell>
                      <TableCell align="right">
                        {new Intl.NumberFormat(locale, {
                          minimumFractionDigits: 0,
                          maximumFractionDigits: 3,
                        }).format(existencia.pesoNetoKg)}{' '}
                        kg
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </ResponsiveTable>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}