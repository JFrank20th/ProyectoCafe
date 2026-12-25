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
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tabs from '@mui/material/Tabs';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { invalidateApiCache } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import { useComprasCafeUnificadas } from '@/hooks/useComprasCafeUnificadas';
import {
  estadoCompraColor,
  estadoCompraKey,
  estadoInventarioColor,
  estadoInventarioKey,
  formatCop,
  formatFecha,
  formatKg,
  type CompraCafeDetalle,
} from '@/lib/compras/cafe';
import {
  filtrarFilas,
  filtrosVacios,
  type FiltrosCompraUnificados,
} from '@/lib/compras/unificacion';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { CaficultoresPanel } from '@/components/compras/caficultores-panel';
import { CompraCafeDetalleUnificadoDialog } from '@/components/compras/compra-cafe-detalle-unificado-dialog';
import { CompraCafeFormDialog } from '@/components/compras/compra-cafe-form-dialog';
import { CompraCatalogoPanel } from '@/components/compras/compra-catalogo-panel';

type ComprasTab = 'compras' | 'caficultores' | 'variedades' | 'tipos';

type VistaUnificada = 'compras' | 'inventario';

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
  const canDeleteCompras = has('Compras.Compras', 'Eliminar');
  const canViewInventario = has('Compras.Inventario', 'Ver');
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
    canViewInventario ||
    canViewCaficultores ||
    canViewVariedades ||
    canViewTipos;
  const canRegisterCompra =
    canCreateCompras && canViewCaficultores && canViewTipos && canViewVariedades;

  const [activeTab, setActiveTab] = useState<ComprasTab | null>(null);
  const [vista, setVista] = useState<VistaUnificada | null>(null);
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
    canViewInventario,
  });

  const availableTabs = useMemo<ComprasTab[]>(() => {
    const tabs: ComprasTab[] = [];
    if (canViewCompras || canViewInventario) tabs.push('compras');
    if (canViewCaficultores) tabs.push('caficultores');
    if (canViewVariedades) tabs.push('variedades');
    if (canViewTipos) tabs.push('tipos');
    return tabs;
  }, [
    canViewCompras,
    canViewInventario,
    canViewCaficultores,
    canViewVariedades,
    canViewTipos,
  ]);

  const effectiveTab =
    activeTab && availableTabs.includes(activeTab)
      ? activeTab
      : (availableTabs[0] ?? 'compras');

  const vistaEfectiva: VistaUnificada = !canViewCompras
    ? 'inventario'
    : !canViewInventario
      ? 'compras'
      : (vista ?? 'compras');
  const mostrarSelectorVista = canViewCompras && canViewInventario;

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

  const { sortedRows: sortedCompras, sortProps: compraSortProps } = useTableSort(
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
      estado: (item) => item.compra?.estado ?? 0,
    },
  );

  const { sortedRows: sortedInventario, sortProps: inventarioSortProps } =
    useTableSort(filteredFilas, {
      numero: (item) =>
        item.inventario?.numeroCompra ?? item.compra?.numeroCompra ?? 0,
      fecha: (item) =>
        item.inventario?.fechaCompra ?? item.compra?.fechaCompra ?? '',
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
      comprado: (item) =>
        item.inventario?.pesoInicialKg ?? item.compra?.pesoInicialKg ?? 0,
      secado: (item) => item.inventario?.pesoFinalSecadoKg ?? 0,
      consumido: (item) => item.inventario?.pesoConsumidoKg ?? 0,
      ajustado: (item) => item.inventario?.pesoAjustadoKg ?? 0,
      disponible: (item) => item.inventario?.pesoDisponibleKg ?? 0,
      estado: (item) => item.inventario?.estado ?? 0,
    });

  const errorCompras =
    canViewCompras && errors.compras !== null
      ? resolveInventoryError(errors.compras, tco('errorLoadingCompras'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        })
      : null;
  const errorInventario =
    canViewInventario && errors.inventario !== null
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
    filtros.estadoCompra !== 'all' ||
    filtros.estadoInventario !== 'all' ||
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
    setVista('compras');
    setSelectedCompraId(compra.compraCafeId);
    reload();
  }

  function onSecadoRegistered() {
    setSuccess(null);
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
            {canViewCompras || canViewInventario ? (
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
          {mostrarSelectorVista ? (
            <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
              <Tabs
                value={vistaEfectiva}
                onChange={(_event, value: VistaUnificada) => setVista(value)}
                variant="scrollable"
                allowScrollButtonsMobile
              >
                <Tab value="compras" label={tco('tabCompras')} />
                <Tab value="inventario" label={tco('tabInventario')} />
              </Tabs>
            </Box>
          ) : null}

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

                {canViewCompras ? (
                  <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 180 } }}>
                    <InputLabel id="compras-estado-filter-label">
                      {tco('filterEstadoCompra')}
                    </InputLabel>
                    <Select
                      labelId="compras-estado-filter-label"
                      label={tco('filterEstadoCompra')}
                      value={filtros.estadoCompra}
                      onChange={(event: SelectChangeEvent) =>
                        setFiltros((previous) => ({
                          ...previous,
                          estadoCompra: event.target
                            .value as FiltrosCompraUnificados['estadoCompra'],
                        }))
                      }
                    >
                      <MenuItem value="all">{tco('allStatuses')}</MenuItem>
                      <MenuItem value="1">{tco('purchaseStateRegistered')}</MenuItem>
                      <MenuItem value="2">{tco('purchaseStateDried')}</MenuItem>
                    </Select>
                  </FormControl>
                ) : null}

                {canViewInventario ? (
                  <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 190 } }}>
                    <InputLabel id="inventario-estado-filter-label">
                      {tco('filterEstadoInventario')}
                    </InputLabel>
                    <Select
                      labelId="inventario-estado-filter-label"
                      label={tco('filterEstadoInventario')}
                      value={filtros.estadoInventario}
                      onChange={(event: SelectChangeEvent) =>
                        setFiltros((previous) => ({
                          ...previous,
                          estadoInventario: event.target
                            .value as FiltrosCompraUnificados['estadoInventario'],
                        }))
                      }
                    >
                      <MenuItem value="all">{tco('allStatuses')}</MenuItem>
                      {([1, 2, 3, 4, 5] as const).map((estado) => (
                        <MenuItem key={estado} value={String(estado)}>
                          {tco(estadoInventarioKey(estado))}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                ) : null}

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

                {canViewInventario ? (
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
                ) : null}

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
              title={
                vistaEfectiva === 'compras'
                  ? tco('comprasTitle')
                  : tco('inventoryTitle')
              }
              subheader={
                vistaEfectiva === 'compras'
                  ? tco('comprasCount', { count: filteredFilas.length })
                  : tco('inventoryCount', { count: filteredFilas.length })
              }
            />
            <CardContent sx={{ pt: 0 }}>
              {loading ? (
                <Typography variant="body2" color="text.secondary">
                  {tc('loading')}
                </Typography>
              ) : filteredFilas.length === 0 ? (
                <Alert severity="info">
                  {vistaEfectiva === 'compras'
                    ? filas.length === 0
                      ? tco('noCompras')
                      : tco('noFilteredCompras')
                    : filas.length === 0
                      ? tco('noInventory')
                      : tco('noFilteredInventory')}
                </Alert>
              ) : vistaEfectiva === 'compras' ? (
                <TableContainer>
                  <Table size="small" sx={{ minWidth: 1440 }}>
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...compraSortProps('numero')}>
                          {tco('tableNumero')}
                        </SortableTableCell>
                        <SortableTableCell {...compraSortProps('fecha')}>
                          {tco('tableFecha')}
                        </SortableTableCell>
                        <SortableTableCell {...compraSortProps('caficultor')}>
                          {tco('tableCaficultor')}
                        </SortableTableCell>
                        <SortableTableCell {...compraSortProps('tipo')}>
                          {tco('tableTipo')}
                        </SortableTableCell>
                        <SortableTableCell {...compraSortProps('variedad')}>
                          {tco('tableVariedad')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('pesoInicial')}>
                          {tco('tablePesoInicial')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('pesoFinal')}>
                          {tco('pesoFinalKg')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('valorBase')}>
                          {tco('tableValorBase')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('incentivos')}>
                          {tco('tableIncentivos')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('total')}>
                          {tco('tableTotal')}
                        </SortableTableCell>
                        <SortableTableCell {...compraSortProps('estado')}>
                          {tf('status')}
                        </SortableTableCell>
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedCompras.map((item) => {
                        const compra = item.compra;
                        const base = compra ?? item.inventario;
                        if (!base) return null;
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
                              {formatKg(locale, base.pesoInicialKg)}
                            </TableCell>
                            <TableCell align="right">
                              {compra ? formatKg(locale, compra.pesoFinalKg) : '—'}
                            </TableCell>
                            <TableCell align="right">
                              {compra ? formatCop(locale, compra.valorBase) : '—'}
                            </TableCell>
                            <TableCell align="right">
                              {compra ? formatCop(locale, compra.valorIncentivos) : '—'}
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
                              {compra ? (
                                <Chip
                                  size="small"
                                  color={estadoCompraColor(compra.estado)}
                                  label={tco(estadoCompraKey(compra.estado))}
                                />
                              ) : (
                                '—'
                              )}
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
                  </Table>
                </TableContainer>
              ) : (
                <TableContainer>
                  <Table size="small" sx={{ minWidth: 1500 }}>
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...inventarioSortProps('numero')}>
                          {tco('tableNumero')}
                        </SortableTableCell>
                        <SortableTableCell {...inventarioSortProps('fecha')}>
                          {tco('tableFecha')}
                        </SortableTableCell>
                        <SortableTableCell {...inventarioSortProps('caficultor')}>
                          {tco('tableCaficultor')}
                        </SortableTableCell>
                        <SortableTableCell {...inventarioSortProps('tipo')}>
                          {tco('tableTipo')}
                        </SortableTableCell>
                        <SortableTableCell {...inventarioSortProps('variedad')}>
                          {tco('tableVariedad')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...inventarioSortProps('comprado')}>
                          {tco('inventoryPurchasedKg')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...inventarioSortProps('secado')}>
                          {tco('inventoryDriedKg')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...inventarioSortProps('consumido')}>
                          {tco('inventoryConsumedKg')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...inventarioSortProps('ajustado')}>
                          {tco('inventoryAdjustedKg')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...inventarioSortProps('disponible')}>
                          {tco('inventoryAvailableKg')}
                        </SortableTableCell>
                        <SortableTableCell {...inventarioSortProps('estado')}>
                          {tf('status')}
                        </SortableTableCell>
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedInventario.map((item) => {
                        const inventario = item.inventario;
                        const base = item.compra ?? inventario;
                        if (!base) return null;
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
                            <TableCell>{base.tipoCompraNombreAplicado}</TableCell>
                            <TableCell>
                              {base.variedadNombreAplicado ?? tco('notSpecified')}
                            </TableCell>
                            <TableCell align="right">
                              {formatKg(locale, base.pesoInicialKg)}
                            </TableCell>
                            <TableCell align="right">
                              {inventario ? (
                                <Stack spacing={0.25} alignItems="flex-end">
                                  <Typography variant="body2">
                                    {formatKg(locale, inventario.pesoFinalSecadoKg)}
                                  </Typography>
                                  {inventario.pesoPendienteSecadoKg > 0.001 ? (
                                    <Typography variant="caption" color="warning.main">
                                      {tco('inventoryPendingKg', {
                                        kg: formatKg(
                                          locale,
                                          inventario.pesoPendienteSecadoKg,
                                        ),
                                      })}
                                    </Typography>
                                  ) : null}
                                </Stack>
                              ) : (
                                '—'
                              )}
                            </TableCell>
                            <TableCell align="right">
                              {inventario
                                ? formatKg(locale, inventario.pesoConsumidoKg)
                                : '—'}
                            </TableCell>
                            <TableCell align="right">
                              {inventario
                                ? formatKg(locale, inventario.pesoAjustadoKg)
                                : '—'}
                            </TableCell>
                            <TableCell align="right">
                              {inventario ? (
                                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                  {formatKg(locale, inventario.pesoDisponibleKg)}
                                </Typography>
                              ) : (
                                '—'
                              )}
                            </TableCell>
                            <TableCell>
                              {inventario ? (
                                <Chip
                                  size="small"
                                  color={estadoInventarioColor(inventario.estado)}
                                  label={tco(estadoInventarioKey(inventario.estado))}
                                />
                              ) : (
                                '—'
                              )}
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
        canViewInventario={canViewInventario}
        canRegisterSecado={canRegisterSecado}
        canDeleteCompra={canDeleteCompras}
        initialTab={vistaEfectiva === 'inventario' ? 'inventory' : 'summary'}
        onClose={() => setDetailOpen(false)}
        onSecadoRegistered={onSecadoRegistered}
        onDeleted={onCompraDeleted}
      />
    </Stack>
  );
}
