'use client';

import { useMemo, useState } from 'react';

import { IconSearch } from '@tabler/icons-react';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import FormControl from '@mui/material/FormControl';
import InputAdornment from '@mui/material/InputAdornment';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableFooter from '@mui/material/TableFooter';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TableSortLabel from '@mui/material/TableSortLabel';
import Tabs from '@mui/material/Tabs';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { invalidateApiCache } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import { useComprasCafeUnificadas } from '@/hooks/useComprasCafeUnificadas';
import {
  derivarEstadoUnificadoCompra,
  estadoUnificadoColor,
  estadoUnificadoKey,
  formatCop,
  formatFecha,
  formatKg,
  type CompraCafeDetalle,
  type EstadoUnificadoCompraCafe,
} from '@/lib/compras/cafe';
import {
  filtrarFilas,
  filtrosVacios,
  type FilaCompraUnificada,
  type FiltrosCompraUnificados,
} from '@/lib/compras/unificacion';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import type { SortDirection } from '@/lib/table-sort';
import { CaficultoresPanel } from '@/components/compras/caficultores-panel';
import { CompraCafeDetalleUnificadoDialog } from '@/components/compras/compra-cafe-detalle-unificado-dialog';
import { CompraCafeFormDialog } from '@/components/compras/compra-cafe-form-dialog';
import { CompraCatalogoPanel } from '@/components/compras/compra-catalogo-panel';

type ComprasTab = 'compras' | 'caficultores' | 'variedades' | 'tipos';

const ESTADOS_UNIFICADOS: readonly EstadoUnificadoCompraCafe[] = [
  'pendienteSecado',
  'enSecado',
  'disponible',
  'parcialmenteUtilizada',
  'agotada',
];

function GroupedSortableTableCell<K extends string>({
  columns,
  activeKey,
  direction,
  onSort,
  align = 'left',
}: {
  columns: ReadonlyArray<{ columnKey: K; label: string }>;
  activeKey: K | null;
  direction: SortDirection;
  onSort: (key: K) => void;
  align?: 'left' | 'center' | 'right';
}) {
  const activeColumn = columns.find(({ columnKey }) => columnKey === activeKey);
  const activeDirection: SortDirection = activeColumn ? direction : 'asc';

  return (
    <TableCell
      align={align}
      sortDirection={activeColumn ? activeDirection : false}
      aria-sort={
        activeColumn
          ? activeDirection === 'asc'
            ? 'ascending'
            : 'descending'
          : 'none'
      }
      sx={{ whiteSpace: 'nowrap', verticalAlign: 'bottom' }}
    >
      <Stack
        spacing={0}
        alignItems={align === 'right' ? 'flex-end' : 'flex-start'}
      >
        {columns.map(({ columnKey, label }) => {
          const active = activeKey === columnKey;
          const currentDirection: SortDirection = active ? direction : 'asc';
          return (
            <TableSortLabel
              key={columnKey}
              active={active}
              direction={currentDirection}
              onClick={() => onSort(columnKey)}
              sx={{
                minHeight: 0,
                lineHeight: 1.1,
                '& .MuiTableSortLabel-icon': {
                  fontSize: 14,
                  marginLeft: '2px',
                  marginRight: 0,
                },
              }}
            >
              {label}
            </TableSortLabel>
          );
        })}
      </Stack>
    </TableCell>
  );
}

export default function ComprasCafePage() {
  const nav = useTranslations('navigation');
  const tp = useTranslations('pages');
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();
  const { has } = useAuth();

  const canViewCompras = has('Compras.Compras', 'Ver');
  const canCreateCompras = has('Compras.Compras', 'Crear');
  const canEditCompras = has('Compras.Compras', 'Editar');
  const canDeleteCompras = has('Compras.Compras', 'Eliminar');
  const canRegisterSecado = has('Compras.Secado', 'Crear');
  const canViewCaficultores = has('Compras.Caficultores', 'Ver');
  const canCreateCaficultores = has('Compras.Caficultores', 'Crear');
  const canEditCaficultores = has('Compras.Caficultores', 'Editar');
  const canDeleteCaficultores = has('Compras.Caficultores', 'Eliminar');
  const canViewTipos = has('Compras.Tipos', 'Ver');
  const canCreateTipos = has('Compras.Tipos', 'Crear');
  const canEditTipos = has('Compras.Tipos', 'Editar');
  const canDeleteTipos = has('Compras.Tipos', 'Eliminar');
  const canViewVariedades = has('Compras.Variedades', 'Ver');
  const canCreateVariedades = has('Compras.Variedades', 'Crear');
  const canEditVariedades = has('Compras.Variedades', 'Editar');
  const canDeleteVariedades = has('Compras.Variedades', 'Eliminar');

  const canAccessCompras =
    canViewCompras ||
    canViewCaficultores ||
    canViewVariedades ||
    canViewTipos;
  const canRegisterCompra =
    canCreateCompras && canViewCaficultores && canViewTipos && canViewVariedades;

  const [activeTab, setActiveTab] = useState<ComprasTab | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [createdCompra, setCreatedCompra] = useState<CompraCafeDetalle | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);
  const [formOpen, setFormOpen] = useState(false);

  const [filtros, setFiltros] = useState<FiltrosCompraUnificados>(() =>
    filtrosVacios(),
  );
  const [selectedCompraId, setSelectedCompraId] = useState<number | null>(null);
  const [detailOpen, setDetailOpen] = useState(false);

  const { filas, loading, errors, reload } = useComprasCafeUnificadas({
    canViewCompras,
  });

  const availableTabs = useMemo<ComprasTab[]>(() => {
    const tabs: ComprasTab[] = [];
    if (canViewCompras) tabs.push('compras');
    if (canViewCaficultores) tabs.push('caficultores');
    if (canViewVariedades) tabs.push('variedades');
    if (canViewTipos) tabs.push('tipos');
    return tabs;
  }, [
    canViewCompras,
    canViewCaficultores,
    canViewVariedades,
    canViewTipos,
  ]);

  const effectiveTab =
    activeTab && availableTabs.includes(activeTab)
      ? activeTab
      : (availableTabs[0] ?? 'compras');

  const caficultorOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const fila of filas) {
      const fuente = fila.compra ?? fila.inventario;
      if (!fuente) continue;
      map.set(fuente.caficultorId, fuente.caficultorNombreAplicado);
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [filas]);

  const tipoOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const fila of filas) {
      const fuente = fila.compra ?? fila.inventario;
      if (!fuente) continue;
      map.set(fuente.tipoCompraCafeId, fuente.tipoCompraNombreAplicado);
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [filas]);

  const variedadOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const fila of filas) {
      const fuente = fila.compra ?? fila.inventario;
      if (fuente?.variedadCafeId) {
        map.set(
          fuente.variedadCafeId,
          fuente.variedadNombreAplicado ?? tco('notSpecified'),
        );
      }
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [filas, tco]);

  const filteredFilas = useMemo(() => filtrarFilas(filas, filtros), [filas, filtros]);

  const { sortedRows: sortedFilas, sortProps: sortProps } = useTableSort<
    FilaCompraUnificada,
    string
  >(
    filteredFilas,
    {
      numero: (item) =>
        item.compra?.numeroCompra ?? item.inventario?.numeroCompra ?? 0,
      fecha: (item) =>
        item.compra?.fechaCompra ?? item.inventario?.fechaCompra ?? '',
      caficultor: (item) => {
        const fuente = item.compra ?? item.inventario;
        return `${fuente?.caficultorNombreAplicado ?? ''} ${fuente?.caficultorIdentificacionAplicada ?? ''}`;
      },
      tipo: (item) => {
        const fuente = item.compra ?? item.inventario;
        return fuente?.tipoCompraNombreAplicado ?? '';
      },
      variedad: (item) => {
        const fuente = item.compra ?? item.inventario;
        return fuente?.variedadNombreAplicado ?? '';
      },
      pesoInicial: (item) =>
        item.compra?.pesoInicialKg ?? item.inventario?.pesoInicialKg ?? 0,
      pesoFinal: (item) => item.compra?.pesoFinalKg ?? 0,
      valorBase: (item) => item.compra?.valorBase ?? 0,
      incentivos: (item) => item.compra?.valorIncentivos ?? 0,
      total: (item) => item.compra?.totalPagar ?? 0,
      estado: (item) => {
        if (!item.inventario) return '';
        const estado = derivarEstadoUnificadoCompra(item.inventario.estado);
        return estado ? tco(estadoUnificadoKey(estado)) : '';
      },
      consumido: (item) => item.inventario?.pesoConsumidoKg ?? 0,
      ajustado: (item) => item.inventario?.pesoAjustadoKg ?? 0,
      disponible: (item) => item.inventario?.pesoDisponibleKg ?? 0,
    },
    { key: 'fecha', direction: 'desc' },
  );

  const totales = useMemo(() => {
    let pesoInicialKg = 0;
    let pesoFinalKg = 0;
    let valorBase = 0;
    let valorIncentivos = 0;
    let totalPagar = 0;
    let pesoDisponibleKg = 0;
    let pesoConsumidoKg = 0;

    for (const item of sortedFilas) {
      const { compra, inventario } = item;
      const base = compra ?? inventario;
      pesoInicialKg += base?.pesoInicialKg ?? 0;
      pesoFinalKg += compra?.pesoFinalKg ?? 0;
      valorBase += compra?.valorBase ?? 0;
      valorIncentivos += compra?.valorIncentivos ?? 0;
      totalPagar += compra?.totalPagar ?? 0;
      pesoDisponibleKg += inventario?.pesoDisponibleKg ?? 0;
      pesoConsumidoKg += inventario?.pesoConsumidoKg ?? 0;
    }

    return {
      pesoInicialKg,
      pesoFinalKg,
      valorBase,
      valorIncentivos,
      totalPagar,
      pesoDisponibleKg,
      pesoConsumidoKg,
    };
  }, [sortedFilas]);

  const errorCompras =
    canViewCompras && errors.compras !== null
      ? resolveInventoryError(errors.compras, tco('errorLoadingCompras'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        })
      : null;
  const errorInventario =
    canViewCompras && errors.inventario !== null
      ? resolveInventoryError(errors.inventario, tco('errorLoadingInventory'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        })
      : null;

  const filtrosActivos =
    Boolean(filtros.numero.trim()) ||
    filtros.caficultorId !== 'all' ||
    filtros.tipoCompraCafeId !== 'all' ||
    filtros.variedadCafeId !== 'all' ||
    filtros.estado !== 'all' ||
    Boolean(filtros.fechaDesde) ||
    Boolean(filtros.fechaHasta) ||
    filtros.soloDisponibles;

  async function onRefresh() {
    setSuccess(null);
    setCreatedCompra(null);

    if (effectiveTab === 'compras') {
      const ok = await reload();
      if (ok) setSuccess(tco('refreshSuccess'));
      return;
    }

    invalidateApiCache();
    setRefreshToken((value) => value + 1);
    setSuccess(tco('refreshSuccess'));
  }

  function clearFilters() {
    setFiltros(filtrosVacios());
  }

  function onCompraCreated(compra: CompraCafeDetalle) {
    setFormOpen(false);
    setSuccess(null);
    setCreatedCompra(compra);
    setActiveTab('compras');
    setSelectedCompraId(compra.compraCafeId);
    reload();
  }

  function onSecadoRegistered() {
    setSuccess(null);
    setRefreshToken((value) => value + 1);
    reload();
  }

  function onCompraUpdated() {
    setCreatedCompra(null);
    setRefreshToken((value) => value + 1);
    reload();
  }

  function onCompraDeleted(compra: CompraCafeDetalle) {
    setDetailOpen(false);
    setSelectedCompraId(null);
    setCreatedCompra(null);
    setSuccess(tco('compraDeleted', { numero: compra.numeroCompra }));
    setRefreshToken((value) => value + 1);
    reload();
  }

  if (!canAccessCompras) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('comprasCafe')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tp('noPermission')}
        </Typography>
      </Stack>
    );
  }

  return (
    <Stack spacing={2}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        alignItems={{ xs: 'flex-start', sm: 'center' }}
        justifyContent="space-between"
        spacing={2}
      >
        <Box>
          <Typography variant="h4">{nav('comprasCafe')}</Typography>
          <Typography variant="body2" color="text.secondary">
            {tco('subtitle')}
          </Typography>
        </Box>

        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
          <Button
            variant="outlined"
            onClick={() => void onRefresh()}
            disabled={loading}
          >
            {tc('refresh')}
          </Button>
          {effectiveTab === 'compras' && canRegisterCompra && canViewCompras ? (
            <Button
              variant="contained"
              onClick={() => {
                setSuccess(null);
                setCreatedCompra(null);
                setFormOpen(true);
              }}
            >
              {tco('newCompra')}
            </Button>
          ) : null}
        </Stack>
      </Stack>

      {availableTabs.length > 1 ? (
        <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
          <Tabs
            value={effectiveTab}
            onChange={(_event, value: ComprasTab) => setActiveTab(value)}
            variant="scrollable"
            allowScrollButtonsMobile
          >
            {canViewCompras ? (
              <Tab value="compras" label={tco('tabComprasMateriaPrima')} />
            ) : null}
            {canViewCaficultores ? (
              <Tab value="caficultores" label={tco('tabCaficultores')} />
            ) : null}
            {canViewVariedades ? (
              <Tab value="variedades" label={tco('tabVariedades')} />
            ) : null}
            {canViewTipos ? <Tab value="tipos" label={tco('tabTipos')} /> : null}
          </Tabs>
        </Box>
      ) : null}

      {success ? (
        <Alert severity="success" onClose={() => setSuccess(null)}>
          {success}
        </Alert>
      ) : null}

      {createdCompra ? (
        <Alert severity="success" onClose={() => setCreatedCompra(null)}>
          <Typography variant="subtitle2">
            {tco('compraCreated', { numero: createdCompra.numeroCompra })}
          </Typography>
          <Typography variant="body2">
            {tco('compraCreatedSummary', {
              base: formatCop(locale, createdCompra.valorBase),
              incentives: formatCop(locale, createdCompra.valorIncentivos),
              total: formatCop(locale, createdCompra.totalPagar),
            })}
          </Typography>
        </Alert>
      ) : null}

      {effectiveTab === 'compras' ? (
        <>
          <Card variant="outlined">
            <CardHeader title={tco('filtersTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Stack
                direction={{ xs: 'column', md: 'row' }}
                spacing={2}
                alignItems={{ xs: 'stretch', md: 'center' }}
                useFlexGap
                flexWrap="wrap"
              >
                <TextField
                  size="small"
                  label={tco('filterNumero')}
                  placeholder={tco('filterNumeroPlaceholder')}
                  value={filtros.numero}
                  onChange={(event) =>
                    setFiltros((previous) => ({
                      ...previous,
                      numero: event.target.value,
                    }))
                  }
                  sx={{ minWidth: { xs: '100%', md: 180 } }}
                  slotProps={{
                    input: {
                      startAdornment: (
                        <InputAdornment position="start">
                          <IconSearch size={18} stroke={1.5} />
                        </InputAdornment>
                      ),
                    },
                  }}
                />

                <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
                  <InputLabel id="compras-caficultor-filter-label">
                    {tco('caficultor')}
                  </InputLabel>
                  <Select
                    labelId="compras-caficultor-filter-label"
                    label={tco('caficultor')}
                    value={filtros.caficultorId}
                    onChange={(event: SelectChangeEvent) =>
                      setFiltros((previous) => ({
                        ...previous,
                        caficultorId: event.target.value,
                      }))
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
                  <InputLabel id="compras-tipo-filter-label">
                    {tco('tipoCompra')}
                  </InputLabel>
                  <Select
                    labelId="compras-tipo-filter-label"
                    label={tco('tipoCompra')}
                    value={filtros.tipoCompraCafeId}
                    onChange={(event: SelectChangeEvent) =>
                      setFiltros((previous) => ({
                        ...previous,
                        tipoCompraCafeId: event.target.value,
                      }))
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

                <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 200 } }}>
                  <InputLabel id="compras-variedad-filter-label">
                    {tco('variedad')}
                  </InputLabel>
                  <Select
                    labelId="compras-variedad-filter-label"
                    label={tco('variedad')}
                    value={filtros.variedadCafeId}
                    onChange={(event: SelectChangeEvent) =>
                      setFiltros((previous) => ({
                        ...previous,
                        variedadCafeId: event.target.value,
                      }))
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

                <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 200 } }}>
                  <InputLabel id="compras-estado-filter-label">
                    {tf('status')}
                  </InputLabel>
                  <Select
                    labelId="compras-estado-filter-label"
                    label={tf('status')}
                    value={filtros.estado}
                    onChange={(event: SelectChangeEvent) =>
                      setFiltros((previous) => ({
                        ...previous,
                        estado: event.target
                          .value as FiltrosCompraUnificados['estado'],
                      }))
                    }
                  >
                    <MenuItem value="all">{tco('allStatuses')}</MenuItem>
                    {ESTADOS_UNIFICADOS.map((estado) => (
                      <MenuItem key={estado} value={estado}>
                        {tco(estadoUnificadoKey(estado))}
                      </MenuItem>
                    ))}
                  </Select>
                </FormControl>

                <TextField
                  size="small"
                  type="date"
                  label={tco('fechaDesde')}
                  value={filtros.fechaDesde}
                  onChange={(event) =>
                    setFiltros((previous) => ({
                      ...previous,
                      fechaDesde: event.target.value,
                    }))
                  }
                  sx={{ minWidth: { xs: '100%', md: 190 } }}
                  slotProps={{ inputLabel: { shrink: true } }}
                />
                <TextField
                  size="small"
                  type="date"
                  label={tco('fechaHasta')}
                  value={filtros.fechaHasta}
                  onChange={(event) =>
                    setFiltros((previous) => ({
                      ...previous,
                      fechaHasta: event.target.value,
                    }))
                  }
                  sx={{ minWidth: { xs: '100%', md: 190 } }}
                  slotProps={{ inputLabel: { shrink: true } }}
                />

                <Button
                  variant={filtros.soloDisponibles ? 'contained' : 'outlined'}
                  onClick={() =>
                    setFiltros((previous) => ({
                      ...previous,
                      soloDisponibles: !previous.soloDisponibles,
                    }))
                  }
                >
                  {tco('inventoryOnlyAvailable')}
                </Button>

                <Button
                  variant="text"
                  onClick={clearFilters}
                  disabled={!filtrosActivos}
                >
                  {tco('clearFilters')}
                </Button>
              </Stack>
            </CardContent>
          </Card>

          {errorCompras ? <Alert severity="error">{errorCompras}</Alert> : null}
          {errorInventario ? <Alert severity="error">{errorInventario}</Alert> : null}

          <Card variant="outlined">
            <CardHeader
              title={tco('unifiedTitle')}
              subheader={tco('unifiedCount', { count: filteredFilas.length })}
            />
            <CardContent sx={{ pt: 0 }}>
              {loading ? (
                <Typography variant="body2" color="text.secondary">
                  {tc('loading')}
                </Typography>
              ) : filteredFilas.length === 0 ? (
                <Alert severity="info">
                  {filas.length === 0
                    ? tco('noComprasMateriaPrima')
                    : tco('noFilteredComprasMateriaPrima')}
                </Alert>
              ) : (
                <TableContainer sx={{ maxHeight: '70vh' }}>
                  <Table
                    stickyHeader
                    size="small"
                    sx={{
                      minWidth: 1320,
                      '& .MuiTableCell-root': {
                        px: 1.25,
                        py: 0.75,
                      },
                    }}
                  >
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...sortProps('numero')}>
                          {tco('tableNumero')}
                        </SortableTableCell>
                        <SortableTableCell {...sortProps('fecha')}>
                          {tco('tableFecha')}
                        </SortableTableCell>
                        <SortableTableCell {...sortProps('caficultor')}>
                          {tco('tableCaficultor')}
                        </SortableTableCell>
                        <SortableTableCell {...sortProps('tipo')}>
                          {tco('tableTipo')}
                        </SortableTableCell>
                        <SortableTableCell {...sortProps('variedad')}>
                          {tco('tableVariedad')}
                        </SortableTableCell>
                        <GroupedSortableTableCell
                          align="right"
                          activeKey={sortProps('pesoInicial').activeKey}
                          direction={sortProps('pesoInicial').direction}
                          onSort={sortProps('pesoInicial').onSort}
                          columns={[
                            {
                              columnKey: 'pesoInicial',
                              label: tco('tablePesoInicialComprado'),
                            },
                            {
                              columnKey: 'pesoFinal',
                              label: tco('tablePesoFinalCompra'),
                            },
                          ]}
                        />
                        <GroupedSortableTableCell
                          align="right"
                          activeKey={sortProps('valorBase').activeKey}
                          direction={sortProps('valorBase').direction}
                          onSort={sortProps('valorBase').onSort}
                          columns={[
                            {
                              columnKey: 'valorBase',
                              label: tco('tableValorBase'),
                            },
                            {
                              columnKey: 'incentivos',
                              label: tco('tableIncentivos'),
                            },
                          ]}
                        />
                        <SortableTableCell align="right" {...sortProps('total')}>
                          {tco('tableTotal')}
                        </SortableTableCell>
                        <SortableTableCell {...sortProps('estado')}>
                          {tf('status')}
                        </SortableTableCell>
                        <GroupedSortableTableCell
                          align="right"
                          activeKey={sortProps('disponible').activeKey}
                          direction={sortProps('disponible').direction}
                          onSort={sortProps('disponible').onSort}
                          columns={[
                            {
                              columnKey: 'disponible',
                              label: tco('inventoryAvailableKg'),
                            },
                            {
                              columnKey: 'consumido',
                              label: tco('inventoryConsumedKg'),
                            },
                          ]}
                        />
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedFilas.map((item) => {
                        const compra = item.compra;
                        const inventario = item.inventario;
                        const base = compra ?? inventario;
                        if (!base) return null;
                        const estadoUnificado = inventario
                          ? derivarEstadoUnificadoCompra(inventario.estado)
                          : null;
                        const selected = item.compraCafeId === selectedCompraId;

                        return (
                          <TableRow key={item.compraCafeId} hover selected={selected}>
                            <TableCell>
                              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                #{base.numeroCompra}
                              </Typography>
                            </TableCell>
                            <TableCell>{formatFecha(locale, base.fechaCompra)}</TableCell>
                            <TableCell>
                              <Stack spacing={0.25}>
                                <Typography variant="body2">
                                  {base.caficultorNombreAplicado}
                                </Typography>
                                <Typography variant="caption" color="text.secondary">
                                  {base.caficultorIdentificacionAplicada}
                                </Typography>
                              </Stack>
                            </TableCell>
                            <TableCell>
                              <Stack spacing={0.25}>
                                <Typography variant="body2">
                                  {base.tipoCompraNombreAplicado}
                                </Typography>
                                <Typography variant="caption" color="text.secondary">
                                  {base.tipoCompraCodigoAplicado}
                                </Typography>
                              </Stack>
                            </TableCell>
                            <TableCell>
                              <Stack spacing={0.25}>
                                <Typography variant="body2">
                                  {base.variedadNombreAplicado ?? tco('notSpecified')}
                                </Typography>
                                {base.variedadCodigoAplicado ? (
                                  <Typography variant="caption" color="text.secondary">
                                    {base.variedadCodigoAplicado}
                                  </Typography>
                                ) : null}
                              </Stack>
                            </TableCell>
                            <TableCell align="right">
                              <Stack
                                spacing={0.25}
                                sx={{ '& .MuiTypography-body2': { lineHeight: 1.25 } }}
                              >
                                <Typography variant="body2">
                                  {formatKg(locale, base.pesoInicialKg)}
                                </Typography>
                                <Typography variant="body2">
                                  {compra ? formatKg(locale, compra.pesoFinalKg) : '—'}
                                </Typography>
                              </Stack>
                            </TableCell>
                            <TableCell align="right">
                              <Stack
                                spacing={0.25}
                                sx={{ '& .MuiTypography-body2': { lineHeight: 1.25 } }}
                              >
                                <Typography variant="body2">
                                  {compra ? formatCop(locale, compra.valorBase) : '—'}
                                </Typography>
                                <Typography variant="body2">
                                  {compra
                                    ? formatCop(locale, compra.valorIncentivos)
                                    : '—'}
                                </Typography>
                              </Stack>
                            </TableCell>
                            <TableCell align="right">
                              {compra ? (
                                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                  {formatCop(locale, compra.totalPagar)}
                                </Typography>
                              ) : (
                                '—'
                              )}
                            </TableCell>
                            <TableCell>
                              {estadoUnificado ? (
                                <Chip
                                  size="small"
                                  color={estadoUnificadoColor(estadoUnificado)}
                                  label={tco(estadoUnificadoKey(estadoUnificado))}
                                />
                              ) : (
                                '—'
                              )}
                            </TableCell>
                            <TableCell align="right">
                              <Stack
                                spacing={0.25}
                                sx={{ '& .MuiTypography-body2': { lineHeight: 1.25 } }}
                              >
                                {inventario ? (
                                  <Typography
                                    variant="body2"
                                    sx={{ fontWeight: 600 }}
                                  >
                                    {formatKg(locale, inventario.pesoDisponibleKg)}
                                  </Typography>
                                ) : (
                                  <Typography variant="body2">—</Typography>
                                )}
                                <Typography variant="body2">
                                  {inventario
                                    ? formatKg(locale, inventario.pesoConsumidoKg)
                                    : '—'}
                                </Typography>
                              </Stack>
                            </TableCell>
                            <TableCell align="right">
                              <Button
                                size="small"
                                variant={selected ? 'contained' : 'outlined'}
                                onClick={() => {
                                  setSelectedCompraId(item.compraCafeId);
                                  setDetailOpen(true);
                                }}
                              >
                                {tco('viewDetail')}
                              </Button>
                            </TableCell>
                          </TableRow>
                        );
                      })}
                    </TableBody>
                    <TableFooter>
                      <TableRow
                        sx={{
                          '& .MuiTableCell-root': {
                            fontWeight: 700,
                            bgcolor: 'action.hover',
                          },
                        }}
                      >
                        <TableCell colSpan={5} align="right">
                          {tco('tableTotals')}
                        </TableCell>
                        <TableCell align="right">
                          <Stack
                            spacing={0.25}
                            sx={{ '& .MuiTypography-body2': { lineHeight: 1.25 } }}
                          >
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {formatKg(locale, totales.pesoInicialKg)}
                            </Typography>
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {formatKg(locale, totales.pesoFinalKg)}
                            </Typography>
                          </Stack>
                        </TableCell>
                        <TableCell align="right">
                          <Stack
                            spacing={0.25}
                            sx={{ '& .MuiTypography-body2': { lineHeight: 1.25 } }}
                          >
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {formatCop(locale, totales.valorBase)}
                            </Typography>
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {formatCop(locale, totales.valorIncentivos)}
                            </Typography>
                          </Stack>
                        </TableCell>
                        <TableCell align="right">
                          <Typography variant="body2" sx={{ fontWeight: 700 }}>
                            {formatCop(locale, totales.totalPagar)}
                          </Typography>
                        </TableCell>
                        <TableCell />
                        <TableCell align="right">
                          <Stack
                            spacing={0.25}
                            sx={{ '& .MuiTypography-body2': { lineHeight: 1.25 } }}
                          >
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {formatKg(locale, totales.pesoDisponibleKg)}
                            </Typography>
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {formatKg(locale, totales.pesoConsumidoKg)}
                            </Typography>
                          </Stack>
                        </TableCell>
                        <TableCell />
                      </TableRow>
                    </TableFooter>
                  </Table>
                </TableContainer>
              )}
            </CardContent>
          </Card>
        </>
      ) : null}

      {effectiveTab === 'caficultores' ? (
        <CaficultoresPanel
          canView={canViewCaficultores}
          canCreate={canCreateCaficultores}
          canEdit={canEditCaficultores}
          canDelete={canDeleteCaficultores}
          refreshToken={refreshToken}
        />
      ) : null}

      {effectiveTab === 'variedades' ? (
        <CompraCatalogoPanel
          kind="variedad"
          canView={canViewVariedades}
          canCreate={canCreateVariedades}
          canEdit={canEditVariedades}
          canDelete={canDeleteVariedades}
          refreshToken={refreshToken}
        />
      ) : null}

      {effectiveTab === 'tipos' ? (
        <CompraCatalogoPanel
          kind="tipoCompra"
          canView={canViewTipos}
          canCreate={canCreateTipos}
          canEdit={canEditTipos}
          canDelete={canDeleteTipos}
          refreshToken={refreshToken}
        />
      ) : null}

      <CompraCafeFormDialog
        open={formOpen}
        onClose={() => setFormOpen(false)}
        onCreated={onCompraCreated}
        canLoadCaficultores={canViewCaficultores}
        canLoadTipos={canViewTipos}
        canLoadVariedades={canViewVariedades}
      />

      <CompraCafeDetalleUnificadoDialog
        open={detailOpen}
        compraCafeId={selectedCompraId}
        canViewCompras={canViewCompras}
        canRegisterSecado={canRegisterSecado}
        canEditCompra={canEditCompras}
        canAdjustInventory={canEditCompras}
        canDeleteCompra={canDeleteCompras}
        canLoadCaficultores={canViewCaficultores}
        canLoadTipos={canViewTipos}
        canLoadVariedades={canViewVariedades}
        initialTab="summary"
        onClose={() => setDetailOpen(false)}
        onSecadoRegistered={onSecadoRegistered}
        onCompraUpdated={onCompraUpdated}
        onInventarioAdjusted={onCompraUpdated}
        onDeleted={onCompraDeleted}
      />
    </Stack>
  );
}
