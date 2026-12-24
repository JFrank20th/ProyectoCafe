'use client';

import { useEffect, useMemo, useState } from 'react';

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
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tabs from '@mui/material/Tabs';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import {
  COMPRAS_CAFE_PATH,
  estadoCompraColor,
  estadoCompraKey,
  formatCop,
  formatFecha,
  formatKg,
  toDateOnly,
  type CompraCafeDetalle,
  type CompraCafeResumen,
} from '@/lib/compras/cafe';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { CaficultoresPanel } from '@/components/compras/caficultores-panel';
import { CompraCafeDetalleDialog } from '@/components/compras/compra-cafe-detalle-dialog';
import { CompraCafeFormDialog } from '@/components/compras/compra-cafe-form-dialog';
import { CompraCatalogoPanel } from '@/components/compras/compra-catalogo-panel';
import { InventarioMateriaPrimaPanel } from '@/components/compras/inventario-materia-prima-panel';

type ComprasTab =
  | 'compras'
  | 'inventario'
  | 'caficultores'
  | 'variedades'
  | 'tipos';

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
  const [items, setItems] = useState<CompraCafeResumen[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [createdCompra, setCreatedCompra] = useState<CompraCafeDetalle | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);
  const [formOpen, setFormOpen] = useState(false);

  const [numeroFiltro, setNumeroFiltro] = useState('');
  const [caficultorFiltro, setCaficultorFiltro] = useState('all');
  const [tipoFiltro, setTipoFiltro] = useState('all');
  const [estadoFiltro, setEstadoFiltro] = useState('all');
  const [fechaDesde, setFechaDesde] = useState('');
  const [fechaHasta, setFechaHasta] = useState('');
  const [selectedCompraId, setSelectedCompraId] = useState<number | null>(null);
  const [detailOpen, setDetailOpen] = useState(false);

  const availableTabs = useMemo<ComprasTab[]>(() => {
    const tabs: ComprasTab[] = [];
    if (canViewCompras) tabs.push('compras');
    if (canViewInventario) tabs.push('inventario');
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

  async function loadCompras(): Promise<boolean> {
    if (!canViewCompras) {
      setItems([]);
      setLoadError(null);
      setLoading(false);
      return false;
    }

    setLoading(true);
    setLoadError(null);

    try {
      const list = await apiFetch<CompraCafeResumen[]>(COMPRAS_CAFE_PATH);
      setItems(list);
      return true;
    } catch (error) {
      setLoadError(error instanceof Error ? error.message : tco('errorLoadingCompras'));
      return false;
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadCompras();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canViewCompras]);

  const caficultorOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const item of items) {
      map.set(item.caficultorId, item.caficultorNombreAplicado);
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [items]);

  const tipoOptions = useMemo(() => {
    const map = new Map<number, string>();
    for (const item of items) {
      map.set(item.tipoCompraCafeId, item.tipoCompraNombreAplicado);
    }
    return [...map.entries()].sort((a, b) => a[1].localeCompare(b[1]));
  }, [items]);

  const filteredCompras = useMemo(() => {
    const numero = numeroFiltro.trim().replace(/^#/, '');

    return items.filter((item) => {
      if (numero && !String(item.numeroCompra).includes(numero)) return false;
      if (caficultorFiltro !== 'all' && String(item.caficultorId) !== caficultorFiltro) {
        return false;
      }
      if (tipoFiltro !== 'all' && String(item.tipoCompraCafeId) !== tipoFiltro) {
        return false;
      }
      if (estadoFiltro !== 'all' && String(item.estado) !== estadoFiltro) {
        return false;
      }

      const fecha = toDateOnly(item.fechaCompra);
      if (fechaDesde && fecha < fechaDesde) return false;
      if (fechaHasta && fecha > fechaHasta) return false;

      return true;
    });
  }, [
    items,
    numeroFiltro,
    caficultorFiltro,
    tipoFiltro,
    estadoFiltro,
    fechaDesde,
    fechaHasta,
  ]);

  const { sortedRows: sortedCompras, sortProps: compraSortProps } = useTableSort(
    filteredCompras,
    {
      numero: (item) => item.numeroCompra,
      fecha: (item) => item.fechaCompra,
      caficultor: (item) =>
        `${item.caficultorNombreAplicado} ${item.caficultorIdentificacionAplicada}`,
      tipo: (item) => item.tipoCompraNombreAplicado,
      variedad: (item) => item.variedadNombreAplicado,
      pesoInicial: (item) => item.pesoInicialKg,
      pesoFinal: (item) => item.pesoFinalKg,
      valorBase: (item) => item.valorBase,
      incentivos: (item) => item.valorIncentivos,
      total: (item) => item.totalPagar,
      estado: (item) => item.estado,
    },
  );

  async function onRefresh() {
    setSuccess(null);
    setCreatedCompra(null);

    if (effectiveTab === 'compras') {
      invalidateApiCache();
      const ok = await loadCompras();
      if (ok) setSuccess(tco('refreshSuccess'));
      return;
    }

    invalidateApiCache();
    setRefreshToken((value) => value + 1);
    setSuccess(tco('refreshSuccess'));
  }

  function clearFilters() {
    setNumeroFiltro('');
    setCaficultorFiltro('all');
    setTipoFiltro('all');
    setEstadoFiltro('all');
    setFechaDesde('');
    setFechaHasta('');
  }

  function onCompraCreated(compra: CompraCafeDetalle) {
    setFormOpen(false);
    setSuccess(null);
    setCreatedCompra(compra);
    setActiveTab('compras');
    setSelectedCompraId(compra.compraCafeId);
    void loadCompras();
  }

  function onSecadoRegistered() {
    setSuccess(tco('dryingRegisteredSuccess'));
    setRefreshToken((value) => value + 1);
    void loadCompras();
  }

  function onCompraDeleted(compra: CompraCafeDetalle) {
    setDetailOpen(false);
    setSelectedCompraId(null);
    setCreatedCompra(null);
    setSuccess(tco('compraDeleted', { numero: compra.numeroCompra }));
    setRefreshToken((value) => value + 1);
    invalidateApiCache();
    void loadCompras();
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
          {effectiveTab === 'compras' ? (
            <Button
              variant="contained"
              onClick={() => {
                setSuccess(null);
                setCreatedCompra(null);
                setFormOpen(true);
              }}
              disabled={!canRegisterCompra}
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
            {canViewCompras ? <Tab value="compras" label={tco('tabCompras')} /> : null}
            {canViewInventario ? (
              <Tab value="inventario" label={tco('tabInventario')} />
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
                  value={numeroFiltro}
                  onChange={(event) => setNumeroFiltro(event.target.value)}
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
                  <InputLabel id="compras-tipo-filter-label">
                    {tco('tipoCompra')}
                  </InputLabel>
                  <Select
                    labelId="compras-tipo-filter-label"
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

                <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 180 } }}>
                  <InputLabel id="compras-estado-filter-label">
                    {tf('status')}
                  </InputLabel>
                  <Select
                    labelId="compras-estado-filter-label"
                    label={tf('status')}
                    value={estadoFiltro}
                    onChange={(event: SelectChangeEvent) =>
                      setEstadoFiltro(event.target.value)
                    }
                  >
                    <MenuItem value="all">{tco('allStatuses')}</MenuItem>
                    <MenuItem value="1">{tco('purchaseStateRegistered')}</MenuItem>
                    <MenuItem value="2">{tco('purchaseStateDried')}</MenuItem>
                  </Select>
                </FormControl>

                <TextField
                  size="small"
                  type="date"
                  label={tco('fechaDesde')}
                  value={fechaDesde}
                  onChange={(event) => setFechaDesde(event.target.value)}
                  sx={{ minWidth: { xs: '100%', md: 190 } }}
                  slotProps={{ inputLabel: { shrink: true } }}
                />
                <TextField
                  size="small"
                  type="date"
                  label={tco('fechaHasta')}
                  value={fechaHasta}
                  onChange={(event) => setFechaHasta(event.target.value)}
                  sx={{ minWidth: { xs: '100%', md: 190 } }}
                  slotProps={{ inputLabel: { shrink: true } }}
                />
                <Button
                  variant="text"
                  onClick={clearFilters}
                  disabled={
                    !numeroFiltro.trim() &&
                    caficultorFiltro === 'all' &&
                    tipoFiltro === 'all' &&
                    estadoFiltro === 'all' &&
                    !fechaDesde &&
                    !fechaHasta
                  }
                >
                  {tco('clearFilters')}
                </Button>
              </Stack>
            </CardContent>
          </Card>

          {loadError ? <Alert severity="error">{loadError}</Alert> : null}

          <Card variant="outlined">
            <CardHeader
              title={tco('comprasTitle')}
              subheader={tco('comprasCount', { count: filteredCompras.length })}
            />
            <CardContent sx={{ pt: 0 }}>
              {loading ? (
                <Typography variant="body2" color="text.secondary">
                  {tc('loading')}
                </Typography>
              ) : filteredCompras.length === 0 ? (
                <Alert severity="info">
                  {items.length === 0 ? tco('noCompras') : tco('noFilteredCompras')}
                </Alert>
              ) : (
                <ResponsiveTable summaryColumns={[0, 2, 10]}>
                  <Table size="small" sx={{ minWidth: 1440 }}>
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...compraSortProps('numero')}>{tco('tableNumero')}</SortableTableCell>
                        <SortableTableCell {...compraSortProps('fecha')}>{tco('tableFecha')}</SortableTableCell>
                        <SortableTableCell {...compraSortProps('caficultor')}>{tco('tableCaficultor')}</SortableTableCell>
                        <SortableTableCell {...compraSortProps('tipo')}>{tco('tableTipo')}</SortableTableCell>
                        <SortableTableCell {...compraSortProps('variedad')}>{tco('tableVariedad')}</SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('pesoInicial')}>{tco('tablePesoInicial')}</SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('pesoFinal')}>{tco('pesoFinalKg')}</SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('valorBase')}>{tco('tableValorBase')}</SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('incentivos')}>{tco('tableIncentivos')}</SortableTableCell>
                        <SortableTableCell align="right" {...compraSortProps('total')}>{tco('tableTotal')}</SortableTableCell>
                        <SortableTableCell {...compraSortProps('estado')}>{tf('status')}</SortableTableCell>
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedCompras.map((item) => {
                        const selected = item.compraCafeId === selectedCompraId;

                        return (
                          <TableRow key={item.compraCafeId} hover selected={selected}>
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
                            <TableCell>
                              <Stack spacing={0.25}>
                                <Typography variant="body2">
                                  {item.tipoCompraNombreAplicado}
                                </Typography>
                                <Typography variant="caption" color="text.secondary">
                                  {item.tipoCompraCodigoAplicado}
                                </Typography>
                              </Stack>
                            </TableCell>
                            <TableCell>
                              <Stack spacing={0.25}>
                                <Typography variant="body2">
                                  {item.variedadNombreAplicado ?? tco('notSpecified')}
                                </Typography>
                                {item.variedadCodigoAplicado ? (
                                  <Typography variant="caption" color="text.secondary">
                                    {item.variedadCodigoAplicado}
                                  </Typography>
                                ) : null}
                              </Stack>
                            </TableCell>
                            <TableCell align="right">
                              {formatKg(locale, item.pesoInicialKg)}
                            </TableCell>
                            <TableCell align="right">
                              {formatKg(locale, item.pesoFinalKg)}
                            </TableCell>
                            <TableCell align="right">
                              {formatCop(locale, item.valorBase)}
                            </TableCell>
                            <TableCell align="right">
                              {formatCop(locale, item.valorIncentivos)}
                            </TableCell>
                            <TableCell align="right">
                              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                {formatCop(locale, item.totalPagar)}
                              </Typography>
                            </TableCell>
                            <TableCell>
                              <Chip
                                size="small"
                                color={estadoCompraColor(item.estado)}
                                label={tco(estadoCompraKey(item.estado))}
                              />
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
                </ResponsiveTable>
              )}
            </CardContent>
          </Card>
        </>
      ) : null}

      {effectiveTab === 'inventario' ? (
        <InventarioMateriaPrimaPanel
          canView={canViewInventario}
          canRegisterSecado={canRegisterSecado}
          refreshToken={refreshToken}
          onSecadoRegistered={onSecadoRegistered}
        />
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

      <CompraCafeDetalleDialog
        open={detailOpen}
        compraId={selectedCompraId}
        canRegisterSecado={canRegisterSecado}
        canDeleteCompra={canDeleteCompras}
        onClose={() => setDetailOpen(false)}
        onSecadoRegistered={onSecadoRegistered}
        onDeleted={onCompraDeleted}
      />
    </Stack>
  );
}
