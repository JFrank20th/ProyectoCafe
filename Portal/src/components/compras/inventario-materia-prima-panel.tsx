'use client';

import { useEffect, useMemo, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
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

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  INVENTARIO_CAFE_PATH,
  estadoInventarioColor,
  estadoInventarioKey,
  formatFecha,
  formatKg,
  type EstadoInventarioCompraCafe,
  type InventarioCompraCafeResumen,
} from '@/lib/compras/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { InventarioCompraDetalleDialog } from './inventario-compra-detalle-dialog';

export type InventarioMateriaPrimaPanelProps = {
  canView: boolean;
  canRegisterSecado: boolean;
  refreshToken: number;
  onSecadoRegistered?: () => void;
};

export function InventarioMateriaPrimaPanel({
  canView,
  canRegisterSecado,
  refreshToken,
  onSecadoRegistered,
}: InventarioMateriaPrimaPanelProps) {
  const tco = useTranslations('compras');
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const locale = useLocale();

  const [items, setItems] = useState<InventarioCompraCafeResumen[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [caficultorFiltro, setCaficultorFiltro] = useState('all');
  const [variedadFiltro, setVariedadFiltro] = useState('all');
  const [tipoFiltro, setTipoFiltro] = useState('all');
  const [estadoFiltro, setEstadoFiltro] = useState('all');
  const [soloDisponibles, setSoloDisponibles] = useState(false);
  const [selectedCompraId, setSelectedCompraId] = useState<number | null>(null);
  const [detailOpen, setDetailOpen] = useState(false);
  const [localRefreshToken, setLocalRefreshToken] = useState(0);

  useEffect(() => {
    if (!canView) {
      setItems([]);
      setLoading(false);
      return;
    }

    let active = true;
    setLoading(true);
    setError(null);

    apiFetch<InventarioCompraCafeResumen[]>(INVENTARIO_CAFE_PATH)
      .then((list) => {
        if (active) setItems(list);
      })
      .catch((requestError) => {
        if (active) {
          setError(
            resolveInventoryError(requestError, tco('errorLoadingInventory'), {
              conflict: tco('conflictError'),
              forbidden: tco('forbiddenError'),
              notFound: tco('notFoundError'),
            }),
          );
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView, refreshToken, localRefreshToken]);

  const caficultorOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const item of items) {
      map.set(item.caficultorId, item.caficultorNombreAplicado);
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [items]);

  const variedadOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const item of items) {
      if (item.variedadCafeId) {
        map.set(
          item.variedadCafeId,
          item.variedadNombreAplicado ?? tco('notSpecified'),
        );
      }
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [items, tco]);

  const tipoOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const item of items) {
      map.set(item.tipoCompraCafeId, item.tipoCompraNombreAplicado);
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [items]);

  const filtered = useMemo(
    () =>
      items.filter((item) => {
        if (
          caficultorFiltro !== 'all' &&
          String(item.caficultorId) !== caficultorFiltro
        ) {
          return false;
        }
        if (
          variedadFiltro !== 'all' &&
          String(item.variedadCafeId ?? '') !== variedadFiltro
        ) {
          return false;
        }
        if (
          tipoFiltro !== 'all' &&
          String(item.tipoCompraCafeId) !== tipoFiltro
        ) {
          return false;
        }
        if (estadoFiltro !== 'all' && String(item.estado) !== estadoFiltro) {
          return false;
        }
        if (soloDisponibles && item.pesoDisponibleKg <= 0.001) {
          return false;
        }
        return true;
      }),
    [
      items,
      caficultorFiltro,
      variedadFiltro,
      tipoFiltro,
      estadoFiltro,
      soloDisponibles,
    ],
  );

  const { sortedRows: sortedItems, sortProps: inventarioSortProps } = useTableSort(
    filtered,
    {
      numero: (item) => item.numeroCompra,
      fecha: (item) => item.fechaCompra,
      caficultor: (item) =>
        `${item.caficultorNombreAplicado} ${item.caficultorIdentificacionAplicada}`,
      tipo: (item) => item.tipoCompraNombreAplicado,
      variedad: (item) => item.variedadNombreAplicado,
      comprado: (item) => item.pesoInicialKg,
      secado: (item) => item.pesoFinalSecadoKg,
      consumido: (item) => item.pesoConsumidoKg,
      ajustado: (item) => item.pesoAjustadoKg,
      disponible: (item) => item.pesoDisponibleKg,
      estado: (item) => item.estado,
    },
  );

  function clearFilters() {
    setCaficultorFiltro('all');
    setVariedadFiltro('all');
    setTipoFiltro('all');
    setEstadoFiltro('all');
    setSoloDisponibles(false);
  }

  function openDetail(compraCafeId: number) {
    setSelectedCompraId(compraCafeId);
    setDetailOpen(true);
  }

  function handleSecadoRegistered() {
    if (onSecadoRegistered) {
      onSecadoRegistered();
      return;
    }
    setLocalRefreshToken((value) => value + 1);
  }

  const filtersActive =
    caficultorFiltro !== 'all' ||
    variedadFiltro !== 'all' ||
    tipoFiltro !== 'all' ||
    estadoFiltro !== 'all' ||
    soloDisponibles;

  return (
    <>
      <Card variant="outlined">
        <CardHeader title={tco('inventoryFiltersTitle')} />
        <CardContent sx={{ pt: 0 }}>
          <Stack
            direction={{ xs: 'column', md: 'row' }}
            spacing={2}
            alignItems={{ xs: 'stretch', md: 'center' }}
            useFlexGap
            flexWrap="wrap"
          >
            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
              <InputLabel id="inventario-caficultor-filter-label">
                {tco('caficultor')}
              </InputLabel>
              <Select
                labelId="inventario-caficultor-filter-label"
                label={tco('caficultor')}
                value={caficultorFiltro}
                onChange={(event: SelectChangeEvent) =>
                  setCaficultorFiltro(event.target.value)
                }
              >
                <MenuItem value="all">{tco('allCaficultores')}</MenuItem>
                {caficultorOptions.map(([id, nombre]) => (
                  <MenuItem key={id} value={String(id)}>
                    {nombre}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 200 } }}>
              <InputLabel id="inventario-variedad-filter-label">
                {tco('variedad')}
              </InputLabel>
              <Select
                labelId="inventario-variedad-filter-label"
                label={tco('variedad')}
                value={variedadFiltro}
                onChange={(event: SelectChangeEvent) =>
                  setVariedadFiltro(event.target.value)
                }
              >
                <MenuItem value="all">{tco('allVariedades')}</MenuItem>
                {variedadOptions.map(([id, nombre]) => (
                  <MenuItem key={id} value={String(id)}>
                    {nombre}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 190 } }}>
              <InputLabel id="inventario-tipo-filter-label">
                {tco('tipoCompra')}
              </InputLabel>
              <Select
                labelId="inventario-tipo-filter-label"
                label={tco('tipoCompra')}
                value={tipoFiltro}
                onChange={(event: SelectChangeEvent) =>
                  setTipoFiltro(event.target.value)
                }
              >
                <MenuItem value="all">{tco('allTipos')}</MenuItem>
                {tipoOptions.map(([id, nombre]) => (
                  <MenuItem key={id} value={String(id)}>
                    {nombre}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 190 } }}>
              <InputLabel id="inventario-estado-filter-label">
                {tf('status')}
              </InputLabel>
              <Select
                labelId="inventario-estado-filter-label"
                label={tf('status')}
                value={estadoFiltro}
                onChange={(event: SelectChangeEvent) =>
                  setEstadoFiltro(event.target.value)
                }
              >
                <MenuItem value="all">{tco('allStatuses')}</MenuItem>
                {(
                  [1, 2, 3, 4, 5] as EstadoInventarioCompraCafe[]
                ).map((estado) => (
                  <MenuItem key={estado} value={String(estado)}>
                    {tco(estadoInventarioKey(estado))}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <Button
              variant={soloDisponibles ? 'contained' : 'outlined'}
              onClick={() => setSoloDisponibles((value) => !value)}
            >
              {tco('inventoryOnlyAvailable')}
            </Button>

            <Button
              variant="text"
              onClick={clearFilters}
              disabled={!filtersActive}
            >
              {tco('clearFilters')}
            </Button>
          </Stack>
        </CardContent>
      </Card>

      {error ? <Alert severity="error">{error}</Alert> : null}

      <Card variant="outlined">
        <CardHeader
          title={tco('inventoryTitle')}
          subheader={tco('inventoryCount', { count: filtered.length })}
        />
        <CardContent sx={{ pt: 0 }}>
          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : filtered.length === 0 ? (
            <Alert severity="info">
              {items.length === 0
                ? tco('noInventory')
                : tco('noFilteredInventory')}
            </Alert>
          ) : (
            <ResponsiveTable summaryColumns={[0, 2, 10]}>
              <Table size="small" sx={{ minWidth: 1500 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...inventarioSortProps('numero')}>{tco('tableNumero')}</SortableTableCell>
                    <SortableTableCell {...inventarioSortProps('fecha')}>{tco('tableFecha')}</SortableTableCell>
                    <SortableTableCell {...inventarioSortProps('caficultor')}>{tco('tableCaficultor')}</SortableTableCell>
                    <SortableTableCell {...inventarioSortProps('tipo')}>{tco('tableTipo')}</SortableTableCell>
                    <SortableTableCell {...inventarioSortProps('variedad')}>{tco('tableVariedad')}</SortableTableCell>
                    <SortableTableCell align="right" {...inventarioSortProps('comprado')}>{tco('inventoryPurchasedKg')}</SortableTableCell>
                    <SortableTableCell align="right" {...inventarioSortProps('secado')}>{tco('inventoryDriedKg')}</SortableTableCell>
                    <SortableTableCell align="right" {...inventarioSortProps('consumido')}>{tco('inventoryConsumedKg')}</SortableTableCell>
                    <SortableTableCell align="right" {...inventarioSortProps('ajustado')}>{tco('inventoryAdjustedKg')}</SortableTableCell>
                    <SortableTableCell align="right" {...inventarioSortProps('disponible')}>{tco('inventoryAvailableKg')}</SortableTableCell>
                    <SortableTableCell {...inventarioSortProps('estado')}>{tf('status')}</SortableTableCell>
                    <TableCell align="right">{tf('actions')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedItems.map((item) => (
                    <TableRow key={item.compraCafeId} hover>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          #{item.numeroCompra}
                        </Typography>
                      </TableCell>
                      <TableCell>{formatFecha(locale, item.fechaCompra)}</TableCell>
                      <TableCell>
                        <Stack spacing={0.25}>
                          <Typography variant="body2">
                            {item.caficultorNombreAplicado}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            {item.caficultorIdentificacionAplicada}
                          </Typography>
                        </Stack>
                      </TableCell>
                      <TableCell>{item.tipoCompraNombreAplicado}</TableCell>
                      <TableCell>
                        {item.variedadNombreAplicado ?? tco('notSpecified')}
                      </TableCell>
                      <TableCell align="right">
                        {formatKg(locale, item.pesoInicialKg)}
                      </TableCell>
                      <TableCell align="right">
                        <Stack spacing={0.25} alignItems="flex-end">
                          <Typography variant="body2">
                            {formatKg(locale, item.pesoFinalSecadoKg)}
                          </Typography>
                          {item.pesoPendienteSecadoKg > 0.001 ? (
                            <Typography variant="caption" color="warning.main">
                              {tco('inventoryPendingKg', {
                                kg: formatKg(locale, item.pesoPendienteSecadoKg),
                              })}
                            </Typography>
                          ) : null}
                        </Stack>
                      </TableCell>
                      <TableCell align="right">
                        {formatKg(locale, item.pesoConsumidoKg)}
                      </TableCell>
                      <TableCell align="right">
                        {formatKg(locale, item.pesoAjustadoKg)}
                      </TableCell>
                      <TableCell align="right">
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {formatKg(locale, item.pesoDisponibleKg)}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          color={estadoInventarioColor(item.estado)}
                          label={tco(estadoInventarioKey(item.estado))}
                        />
                      </TableCell>
                      <TableCell align="right">
                        <Button
                          size="small"
                          variant="outlined"
                          onClick={() => openDetail(item.compraCafeId)}
                        >
                          {tco('viewInventoryDetail')}
                        </Button>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </ResponsiveTable>
          )}
        </CardContent>
      </Card>

      <InventarioCompraDetalleDialog
        open={detailOpen}
        compraCafeId={selectedCompraId}
        canRegisterSecado={canRegisterSecado}
        onClose={() => setDetailOpen(false)}
        onSecadoRegistered={handleSecadoRegistered}
      />
    </>
  );
}
