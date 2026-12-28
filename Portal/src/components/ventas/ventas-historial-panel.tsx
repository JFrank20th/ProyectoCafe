'use client';

import { useEffect, useState } from 'react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import { type Cliente } from '@/lib/ventas/clientes';
import {
  calcularTotalesHistorial,
  esVentaRegistrada,
  esVentaSinCobro,
  estadoEntregaTranslationKey,
  estadoPagoVentaTranslationKey,
  getCodigosLoteVenta,
  type LoteVentaOpcion,
  type VentaHistorial,
} from '@/lib/ventas/ventas';
import { formatDate } from '@/lib/dashboard/format';
import { formatInstant } from '@/lib/fechas';
import { TABLE_CONTAINER_SX, tableSx } from '@/lib/ui/table-styles';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import Chip from '@mui/material/Chip';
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
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { IconCircleCheck, IconCircleHalf2, IconClockHour4, IconHelpCircle } from '@tabler/icons-react';

import { VentaDetalleDialog } from './venta-detalle-dialog';

type EstadoPagoChipColor = 'warning' | 'info' | 'success' | 'default';

function estadoPagoChipColor(
  estado: number,
  sinCobro = false,
  noAplicable = false,
): EstadoPagoChipColor {
  if (noAplicable) return 'default';
  if (sinCobro) return 'default';
  if (estado === 3) return 'success';
  if (estado === 2) return 'info';
  if (estado === 1) return 'warning';
  return 'default';
}

function estadoPagoChipIcon(estado: number, sinCobro = false, noAplicable = false) {
  if (noAplicable) return <IconHelpCircle size={14} aria-hidden="true" />;
  if (sinCobro) return <IconCircleCheck size={14} aria-hidden="true" />;
  if (estado === 3) return <IconCircleCheck size={14} aria-hidden="true" />;
  if (estado === 2) return <IconCircleHalf2 size={14} aria-hidden="true" />;
  if (estado === 1) return <IconClockHour4 size={14} aria-hidden="true" />;
  return <IconHelpCircle size={14} aria-hidden="true" />;
}

function estadoEntregaChipColor(estado: number): 'warning' | 'info' | 'success' {
  if (estado === 4) return 'success';
  if (estado === 3) return 'info';
  return 'warning';
}

export type VentasHistorialPanelProps = {
  canView: boolean;
  canQueryMovements: boolean;
  canRegisterPayments?: boolean;
  canUpdateDelivery?: boolean;
  canCancelSale?: boolean;
  canAnulateSale?: boolean;
  refreshToken?: number;
};

export function VentasHistorialPanel({
  canView,
  canQueryMovements,
  canRegisterPayments = false,
  canUpdateDelivery = false,
  canCancelSale = false,
  canAnulateSale = false,
  refreshToken = 0,
}: VentasHistorialPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');
  const locale = useLocale();

  const [items, setItems] = useState<VentaHistorial[]>([]);
  const [clientes, setClientes] = useState<Cliente[]>([]);
  const [lotes, setLotes] = useState<LoteVentaOpcion[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [numeroFiltro, setNumeroFiltro] = useState('');
  const [clienteFiltro, setClienteFiltro] = useState<string>('all');
  const [loteFiltro, setLoteFiltro] = useState<string>('all');
  const [estadoFiltro, setEstadoFiltro] = useState<string>('all');
  const [estadoPagoFiltro, setEstadoPagoFiltro] = useState<string>('all');
  const [estadoEntregaFiltro, setEstadoEntregaFiltro] = useState<string>('all');
  const [fechaDesde, setFechaDesde] = useState('');
  const [fechaHasta, setFechaHasta] = useState('');

  const [selectedVenta, setSelectedVenta] = useState<VentaHistorial | null>(null);
  const [detailOpen, setDetailOpen] = useState(false);

  async function loadVentas() {
    if (!canView) return;
    setLoading(true);
    setError(null);
    try {
      const params = new URLSearchParams();
      if (numeroFiltro.trim()) params.set('numeroVenta', numeroFiltro.trim());
      if (clienteFiltro !== 'all') params.set('clienteId', clienteFiltro);
      if (loteFiltro !== 'all') params.set('loteCafeId', loteFiltro);
      if (estadoFiltro !== 'all') params.set('estado', estadoFiltro);
      if (estadoPagoFiltro !== 'all' && estadoPagoFiltro !== 'noCharge') {
        params.set('estadoPago', estadoPagoFiltro);
      }
      if (estadoEntregaFiltro !== 'all') params.set('estadoEntrega', estadoEntregaFiltro);
      if (fechaDesde) params.set('fechaDesde', fechaDesde);
      if (fechaHasta) params.set('fechaHasta', fechaHasta);
      const query = params.toString();
      const url = query ? `/api/v1/ventas/ventas?${query}` : '/api/v1/ventas/ventas';
      const list = await apiFetch<VentaHistorial[]>(url);
      setItems(list);
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : ts('errorLoadingVentas'));
    } finally {
      setLoading(false);
    }
  }

  async function loadClientes() {
    try {
      const list = await apiFetch<Cliente[]>('/api/v1/ventas/clientes');
      setClientes(list);
    } catch {
      // Opcional para el filtro.
    }
  }

  async function loadLotes() {
    try {
      const list = await apiFetch<LoteVentaOpcion[]>('/api/v1/ventas/ventas/lotes');
      setLotes(list);
    } catch {
      // Opcional para el filtro; el historial sigue disponible.
    }
  }

  useEffect(() => {
    void loadVentas();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView, numeroFiltro, clienteFiltro, loteFiltro, estadoFiltro, estadoPagoFiltro, estadoEntregaFiltro, fechaDesde, fechaHasta, refreshToken]);

  useEffect(() => {
    void loadClientes();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView]);

  useEffect(() => {
    void loadLotes();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView]);

  const filteredItems =
    estadoPagoFiltro === 'noCharge'
      ? items.filter((venta) => esVentaSinCobro(venta))
      : items;

  const totalesHistorial = calcularTotalesHistorial(filteredItems);
  const hasOnlyNonComputableSales =
    filteredItems.length > 0 && !filteredItems.some((venta) => esVentaRegistrada(venta));

  const { sortedRows: sortedItems, sortProps: ventaSortProps } = useTableSort(
    filteredItems,
    {
      numero: (venta) => venta.numeroVenta,
      fecha: (venta) => venta.fechaVenta,
      cliente: (venta) => venta.clienteNombre,
      lote: (venta) => getCodigosLoteVenta(venta.detalles).join(', '),
      productos: (venta) => venta.detalles.length,
      total: (venta) => venta.total,
      pagado: (venta) => venta.montoPagado,
      saldo: (venta) => (esVentaRegistrada(venta) ? venta.saldoPendiente : 0),
      estado: (venta) => venta.estado,
      estadoPago: (venta) => venta.estadoPago,
      estadoEntrega: (venta) => venta.estadoEntrega,
    },
  );

  function estadoLabel(estado: number) {
    if (estado === 1) return ts('statusRegistered');
    if (estado === 2) return ts('statusCancelled');
    return ts('statusAnnulled');
  }

  function estadoPagoLabel(venta: VentaHistorial) {
    if (!esVentaRegistrada(venta)) return ts('paymentStatusNotApplicable');
    return ts(estadoPagoVentaTranslationKey(venta));
  }

  function estadoEntregaLabel(estado: number) {
    return ts(estadoEntregaTranslationKey(estado));
  }

  function openDetail(venta: VentaHistorial) {
    setSelectedVenta(venta);
    setDetailOpen(true);
  }

  if (!canView) {
    return <Alert severity="info">{ts('ventasHistoryNoPermission')}</Alert>;
  }

  return (
    <Card variant="outlined">
      <CardHeader
        title={ts('salesHistoryTitle')}
        subheader={ts('salesHistoryCount', { count: filteredItems.length })}
        action={
          <Button
            variant="outlined"
            size="small"
            onClick={() => {
              invalidateApiCache();
              void loadVentas();
            }}
            disabled={loading}
          >
            {tc('refresh')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {error ? <Alert severity="error">{error}</Alert> : null}
          {hasOnlyNonComputableSales ? (
            <Alert severity="info">{ts('salesHistoryNonComputableNotice')}</Alert>
          ) : null}

          <Stack
            direction={{ xs: 'column', md: 'row' }}
            spacing={2}
            alignItems={{ xs: 'stretch', md: 'center' }}
            useFlexGap
            flexWrap="wrap"
          >
            <TextField
              size="small"
              label={ts('saleNumberFilter')}
              value={numeroFiltro}
              onChange={(event) => setNumeroFiltro(event.target.value)}
              sx={{ minWidth: { xs: '100%', md: 160 } }}
            />

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 200 } }}>
              <InputLabel id="historial-cliente-label">{ts('clientLabel')}</InputLabel>
              <Select
                labelId="historial-cliente-label"
                label={ts('clientLabel')}
                value={clienteFiltro}
                onChange={(event: SelectChangeEvent) => setClienteFiltro(event.target.value)}
              >
                <MenuItem value="all">{ts('allClients')}</MenuItem>
                {clientes.map((cliente) => (
                  <MenuItem key={cliente.clienteId} value={String(cliente.clienteId)}>
                    {cliente.nombre}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
              <InputLabel id="historial-lote-label">{ts('filterByLot')}</InputLabel>
              <Select
                labelId="historial-lote-label"
                label={ts('filterByLot')}
                value={loteFiltro}
                onChange={(event: SelectChangeEvent) => setLoteFiltro(event.target.value)}
              >
                <MenuItem value="all">{ts('allLots')}</MenuItem>
                {lotes.map((lote) => (
                  <MenuItem key={lote.loteCafeId} value={String(lote.loteCafeId)}>
                    {`${lote.codigoLote} · ${formatDate(locale, lote.fechaProduccion) || ts('inventoryRoastDateMissing')}`}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 160 } }}>
              <InputLabel id="historial-estado-label">{tf('status')}</InputLabel>
              <Select
                labelId="historial-estado-label"
                label={tf('status')}
                value={estadoFiltro}
                onChange={(event: SelectChangeEvent) => setEstadoFiltro(event.target.value)}
              >
                <MenuItem value="all">{ts('allStatuses')}</MenuItem>
                <MenuItem value="1">{ts('statusRegistered')}</MenuItem>
                <MenuItem value="2">{ts('statusCancelled')}</MenuItem>
                <MenuItem value="3">{ts('statusAnnulled')}</MenuItem>
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 180 } }}>
              <InputLabel id="historial-estado-pago-label">{ts('paymentStatusLabel')}</InputLabel>
              <Select
                labelId="historial-estado-pago-label"
                label={ts('paymentStatusLabel')}
                value={estadoPagoFiltro}
                onChange={(event: SelectChangeEvent) => setEstadoPagoFiltro(event.target.value)}
              >
                <MenuItem value="all">{ts('allOption')}</MenuItem>
                <MenuItem value="1">{ts('paymentStatusPending')}</MenuItem>
                <MenuItem value="2">{ts('paymentStatusPartial')}</MenuItem>
                <MenuItem value="3">{ts('paymentStatusPaid')}</MenuItem>
                <MenuItem value="noCharge">{ts('paymentStatusNoCharge')}</MenuItem>
              </Select>
            </FormControl>

            <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 200 } }}>
              <InputLabel id="historial-estado-entrega-label">{ts('deliveryStatusLabel')}</InputLabel>
              <Select
                labelId="historial-estado-entrega-label"
                label={ts('deliveryStatusLabel')}
                value={estadoEntregaFiltro}
                onChange={(event: SelectChangeEvent) => setEstadoEntregaFiltro(event.target.value)}
              >
                <MenuItem value="all">{ts('allOption')}</MenuItem>
                <MenuItem value="1">{ts('deliveryStatusPendingPreparation')}</MenuItem>
                <MenuItem value="3">{ts('deliveryStatusReadyToDeliver')}</MenuItem>
                <MenuItem value="4">{ts('deliveryStatusDelivered')}</MenuItem>
              </Select>
            </FormControl>

            <TextField
              size="small"
              type="date"
              label={ts('dateFrom')}
              value={fechaDesde}
              onChange={(event) => setFechaDesde(event.target.value)}
              slotProps={{ inputLabel: { shrink: true } }}
              sx={{ minWidth: { xs: '100%', md: 170 } }}
            />

            <TextField
              size="small"
              type="date"
              label={ts('dateTo')}
              value={fechaHasta}
              onChange={(event) => setFechaHasta(event.target.value)}
              slotProps={{ inputLabel: { shrink: true } }}
              sx={{ minWidth: { xs: '100%', md: 170 } }}
            />

            <Button
              variant="text"
              onClick={() => {
                setNumeroFiltro('');
                setClienteFiltro('all');
                setLoteFiltro('all');
                setEstadoFiltro('all');
                setEstadoPagoFiltro('all');
                setEstadoEntregaFiltro('all');
                setFechaDesde('');
                setFechaHasta('');
              }}
            >
              {ts('clearFiltersLabel')}
            </Button>
          </Stack>

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : filteredItems.length === 0 ? (
            <Alert severity="info">{ts('noSalesHistory')}</Alert>
          ) : (
            <TableContainer sx={TABLE_CONTAINER_SX}>
              <Table stickyHeader size="small" sx={tableSx(1340)}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...ventaSortProps('numero')}>{ts('saleNumberColumnLabel')}</SortableTableCell>
                    <SortableTableCell {...ventaSortProps('fecha')}>{tf('date')}</SortableTableCell>
                    <SortableTableCell {...ventaSortProps('cliente')}>{ts('clientLabel')}</SortableTableCell>
                    <SortableTableCell {...ventaSortProps('lote')}>{ts('lotNumberLabel')}</SortableTableCell>
                    <SortableTableCell align="right" {...ventaSortProps('productos')}>{ts('productsCountLabel')}</SortableTableCell>
                    <SortableTableCell align="right" {...ventaSortProps('total')}>{ts('totalLabel')}</SortableTableCell>
                    <SortableTableCell align="right" {...ventaSortProps('pagado')}>{ts('paidLabel')}</SortableTableCell>
                    <SortableTableCell align="right" {...ventaSortProps('saldo')}>{ts('balanceLabel')}</SortableTableCell>
                    <SortableTableCell {...ventaSortProps('estado')}>{tf('status')}</SortableTableCell>
                    <SortableTableCell {...ventaSortProps('estadoPago')}>{ts('paymentStatusLabel')}</SortableTableCell>
                    <SortableTableCell {...ventaSortProps('estadoEntrega')}>{ts('deliveryStatusLabel')}</SortableTableCell>
                    <TableCell align="right">{tf('actions')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedItems.map((venta) => {
                    const registrada = esVentaRegistrada(venta);
                    return (
                      <TableRow
                        key={venta.ventaId}
                        hover
                        sx={
                          registrada
                            ? undefined
                            : {
                                backgroundColor:
                                  venta.estado === 2
                                    ? 'rgba(237, 108, 2, 0.08)'
                                    : 'rgba(211, 47, 47, 0.08)',
                                '&:hover': {
                                  backgroundColor:
                                    venta.estado === 2
                                      ? 'rgba(237, 108, 2, 0.14)'
                                      : 'rgba(211, 47, 47, 0.14)',
                                },
                                '& td:first-of-type': {
                                  borderLeft: '3px solid',
                                  borderLeftColor:
                                    venta.estado === 2 ? 'warning.main' : 'error.main',
                                },
                              }
                        }
                      >
                        <TableCell>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {venta.numeroVenta}
                          </Typography>
                        </TableCell>
                        <TableCell>{formatInstant(locale, venta.fechaVenta)}</TableCell>
                        <TableCell>{venta.clienteNombre || ts('noCliente')}</TableCell>
                        <TableCell>
                          {(() => {
                            const codigosLote = getCodigosLoteVenta(venta.detalles);
                            if (codigosLote.length === 0) return '—';
                            return (
                              <Stack direction="row" spacing={0.5} useFlexGap flexWrap="wrap">
                                {codigosLote.map((codigoLote) => (
                                  <Chip
                                    key={codigoLote}
                                    size="small"
                                    variant="outlined"
                                    label={codigoLote}
                                  />
                                ))}
                              </Stack>
                            );
                          })()}
                        </TableCell>
                        <TableCell align="right">{venta.detalles.length}</TableCell>
                        <TableCell align="right">
                          <Typography
                            variant="body2"
                            color={registrada ? undefined : 'text.secondary'}
                            sx={registrada ? undefined : { fontStyle: 'italic' }}
                          >
                            {new Intl.NumberFormat(locale, {
                              style: 'currency',
                              currency: 'COP',
                              maximumFractionDigits: 0,
                            }).format(venta.total)}
                          </Typography>
                          {!registrada ? (
                            <Typography variant="caption" color="text.secondary" display="block">
                              {ts('historicalAmountLabel')}
                            </Typography>
                          ) : null}
                        </TableCell>
                        <TableCell align="right">
                          {registrada
                            ? new Intl.NumberFormat(locale, {
                                style: 'currency',
                                currency: 'COP',
                                maximumFractionDigits: 0,
                              }).format(venta.montoPagado)
                            : '—'}
                        </TableCell>
                        <TableCell align="right">
                          {registrada
                            ? new Intl.NumberFormat(locale, {
                                style: 'currency',
                                currency: 'COP',
                                maximumFractionDigits: 0,
                              }).format(venta.saldoPendiente)
                            : '—'}
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={venta.estado === 1 ? 'success' : 'default'}
                            label={estadoLabel(venta.estado)}
                          />
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={estadoPagoChipColor(
                              venta.estadoPago,
                              esVentaSinCobro(venta),
                              !registrada,
                            )}
                            icon={estadoPagoChipIcon(
                              venta.estadoPago,
                              esVentaSinCobro(venta),
                              !registrada,
                            )}
                            label={estadoPagoLabel(venta)}
                            sx={{ fontWeight: 600 }}
                          />
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={
                              registrada ? estadoEntregaChipColor(venta.estadoEntrega) : 'default'
                            }
                            label={
                              registrada
                                ? estadoEntregaLabel(venta.estadoEntrega)
                                : ts('paymentStatusNotApplicable')
                            }
                          />
                        </TableCell>
                        <TableCell align="right">
                          <Button size="small" variant="outlined" onClick={() => openDetail(venta)}>
                            {ts('viewDetailLabel')}
                          </Button>
                        </TableCell>
                      </TableRow>
                    );
                  })}
                  <TableRow
                    sx={{
                      backgroundColor: 'action.hover',
                      '& td': { fontWeight: 700 },
                    }}
                  >
                    <TableCell colSpan={4}>
                      <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>
                        {ts('totalLabel')}
                      </Typography>
                    </TableCell>
                    <TableCell align="right">{totalesHistorial.productos}</TableCell>
                    <TableCell align="right">
                      {new Intl.NumberFormat(locale, {
                        style: 'currency',
                        currency: 'COP',
                        maximumFractionDigits: 0,
                      }).format(totalesHistorial.total)}
                    </TableCell>
                    <TableCell align="right">
                      {new Intl.NumberFormat(locale, {
                        style: 'currency',
                        currency: 'COP',
                        maximumFractionDigits: 0,
                      }).format(totalesHistorial.pagado)}
                    </TableCell>
                    <TableCell align="right">
                      {new Intl.NumberFormat(locale, {
                        style: 'currency',
                        currency: 'COP',
                        maximumFractionDigits: 0,
                      }).format(totalesHistorial.saldo)}
                    </TableCell>
                    <TableCell>—</TableCell>
                    <TableCell>—</TableCell>
                    <TableCell>—</TableCell>
                    <TableCell>—</TableCell>
                  </TableRow>
                </TableBody>
              </Table>
            </TableContainer>
          )}
        </Stack>
      </CardContent>

      <VentaDetalleDialog
        open={detailOpen}
        venta={selectedVenta}
        canQueryMovements={canQueryMovements}
        canRegisterPayments={canRegisterPayments}
        canUpdateDelivery={canUpdateDelivery}
        canCancelSale={canCancelSale}
        canAnulateSale={canAnulateSale}
        onUpdated={() => void loadVentas()}
        onClose={() => setDetailOpen(false)}
      />
    </Card>
  );
}