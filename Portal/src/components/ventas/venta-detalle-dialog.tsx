'use client';

import { useEffect, useState } from 'react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatBusinessDate, formatInstant } from '@/lib/fechas';
import { apiFetch } from '@/lib/api/client';
import { type LoteCafeResumen } from '@/lib/inventario/cafe';
import {
  anularPagoVenta,
  anulateVenta,
  calculateVentaPaymentSummary,
  cancelVenta,
  esVentaRegistrada,
  esVentaSinCobro,
  estadoEntregaTranslationKey,
  estadoPagoVentaTranslationKey,
  getDescuentoMontoDetalle,
  getSubtotalNetoDetalle,
  registerPagoVenta,
  updateEstadoEntregaVenta,
  validateMotivoAnulacionPago,
  type CreatePagoVentaPayload,
  type MovimientoAsociado,
  type PagoVentaHistorial,
  type VentaHistorial,
  type VentaHistorialItem,
} from '@/lib/ventas/ventas';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Tabs from '@mui/material/Tabs';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import CancelIcon from '@mui/icons-material/Cancel';
import CloseIcon from '@mui/icons-material/Close';
import DeleteForeverIcon from '@mui/icons-material/DeleteForever';
import PaymentIcon from '@mui/icons-material/Payment';
import ReceiptLongIcon from '@mui/icons-material/ReceiptLong';
import SaveIcon from '@mui/icons-material/Save';
import SettingsIcon from '@mui/icons-material/Settings';

import { EstadoEntregaSelect } from './estado-entrega-select';
import { VentaPagoForm } from './venta-pago-form';
import { VentaPagosTable } from './venta-pagos-table';

export type VentaDetalleDialogProps = {
  open: boolean;
  venta: VentaHistorial | VentaHistorialItem | null;
  canQueryMovements: boolean;
  canRegisterPayments?: boolean;
  canUpdateDelivery?: boolean;
  canCancelSale?: boolean;
  canAnulateSale?: boolean;
  canAnularPayments?: boolean;
  onUpdated?: () => void;
  onClose: () => void;
};

export function VentaDetalleDialog({
  open,
  venta,
  canQueryMovements,
  canRegisterPayments = false,
  canUpdateDelivery = false,
  canCancelSale = false,
  canAnulateSale = false,
  canAnularPayments = false,
  onUpdated,
  onClose,
}: VentaDetalleDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');
  const locale = useLocale();

  const ventaId = venta?.ventaId;
  const [ventaActual, setVentaActual] = useState<VentaHistorial | null>(null);
  const [loadingVenta, setLoadingVenta] = useState(false);
  const [errorVenta, setErrorVenta] = useState<string | null>(null);
  const [reloadVentaToken, setReloadVentaToken] = useState(0);
  const [activeTab, setActiveTab] = useState<'summary' | 'payments' | 'management'>('summary');
  const [movimientos, setMovimientos] = useState<MovimientoAsociado[]>([]);
  const [loadingMovimientos, setLoadingMovimientos] = useState(false);
  const [movimientosError, setMovimientosError] = useState<string | null>(null);

  const [estadoEntrega, setEstadoEntrega] = useState<number>(venta?.estadoEntrega ?? 1);
  const [savingDelivery, setSavingDelivery] = useState(false);
  const [deliveryError, setDeliveryError] = useState<string | null>(null);
  const [deliverySuccess, setDeliverySuccess] = useState<string | null>(null);

  const [cancelMotivo, setCancelMotivo] = useState('');
  const [anulateMotivo, setAnulateMotivo] = useState('');
  const [savingCancel, setSavingCancel] = useState(false);
  const [savingAnulate, setSavingAnulate] = useState(false);
  const [cancelError, setCancelError] = useState<string | null>(null);
  const [cancelSuccess, setCancelSuccess] = useState<string | null>(null);
  const [anulateError, setAnulateError] = useState<string | null>(null);
  const [anulateSuccess, setAnulateSuccess] = useState<string | null>(null);

  const [pagoAnular, setPagoAnular] = useState<PagoVentaHistorial | null>(null);
  const [anularPagoMotivo, setAnularPagoMotivo] = useState('');
  const [savingAnularPago, setSavingAnularPago] = useState(false);
  const [anularPagoError, setAnularPagoError] = useState<string | null>(null);
  const [anularPagoSuccess, setAnularPagoSuccess] = useState<string | null>(null);

  const { sortedRows: sortedDetalles, sortProps: detalleSortProps } = useTableSort(
    ventaActual?.detalles ?? [],
    {
      presentacion: (detalle) => detalle.presentacionNombre,
      tipoCafe: (detalle) => detalle.tipoCafeNombre,
      cantidad: (detalle) => detalle.cantidadPaquetes,
      precioUnitario: (detalle) => detalle.precioUnitario,
      subtotal: (detalle) => getSubtotalNetoDetalle(detalle),
    },
  );

  const { sortedRows: sortedMovimientos, sortProps: movimientoSortProps } =
    useTableSort(movimientos, {
      lote: (movimiento) => movimiento.loteCodigo,
      tipo: (movimiento) => movimiento.tipoMovimiento,
      cantidad: (movimiento) => movimiento.cantidadPaquetes,
      fecha: (movimiento) => movimiento.fechaMovimiento,
      referencia: (movimiento) => movimiento.referencia,
    });

  useEffect(() => {
    setVentaActual(null);
    setErrorVenta(null);
    setActiveTab('summary');
    setEstadoEntrega(venta?.estadoEntrega ?? 1);
    setDeliveryError(null);
    setDeliverySuccess(null);
    setCancelMotivo('');
    setAnulateMotivo('');
    setCancelError(null);
    setCancelSuccess(null);
    setAnulateError(null);
    setAnulateSuccess(null);
    setPagoAnular(null);
    setAnularPagoMotivo('');
    setSavingAnularPago(false);
    setAnularPagoError(null);
    setAnularPagoSuccess(null);
  }, [venta, open]);

  useEffect(() => {
    if (!open || !ventaId) {
      setLoadingVenta(false);
      return;
    }

    let cancelled = false;
    setLoadingVenta(true);
    setErrorVenta(null);

    void (async () => {
      try {
        const completa = await apiFetch<VentaHistorial>(`/api/v1/ventas/ventas/${ventaId}`, {
          cache: 'reload',
        });
        if (cancelled) return;
        setVentaActual(completa);
        setEstadoEntrega(completa.estadoEntrega);
      } catch (requestError) {
        if (cancelled) return;
        setVentaActual(null);
        setErrorVenta(
          requestError instanceof Error ? requestError.message : ts('errorLoadingVentaDetail'),
        );
      } finally {
        if (!cancelled) setLoadingVenta(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [open, ventaId, reloadVentaToken, ts]);

  useEffect(() => {
    if (!open || !ventaActual || !canQueryMovements) {
      setMovimientos([]);
      setMovimientosError(null);
      return;
    }

    let cancelled = false;
    setLoadingMovimientos(true);
    setMovimientosError(null);

    void (async () => {
      try {
        type InventarioMovimientoResponse = {
          movimientoLoteCafeId: number;
          loteCafeId: number;
          tipoMovimiento: number;
          cantidadPaquetes: number;
          fechaMovimiento: string;
          referencia?: string | null;
        };

        const referencia = `VENTA-${ventaActual.numeroVenta}`;
        const [lotes, movimientosVenta] = await Promise.all([
          apiFetch<LoteCafeResumen[]>('/api/v1/inventario/lotes'),
          apiFetch<InventarioMovimientoResponse[]>(
            `/api/v1/inventario/movimientos?referencia=${encodeURIComponent(referencia)}`,
          ),
        ]);

        if (cancelled) return;

        const loteCodigoById = new Map(lotes.map((lote) => [lote.loteCafeId, lote.codigoLote]));
        const asociados = movimientosVenta
          .filter((movimiento) => movimiento.referencia === referencia)
          .map((movimiento) => ({
            movimientoLoteCafeId: movimiento.movimientoLoteCafeId,
            loteCodigo: loteCodigoById.get(movimiento.loteCafeId) ?? String(movimiento.loteCafeId),
            tipoMovimiento: movimiento.tipoMovimiento,
            cantidadPaquetes: movimiento.cantidadPaquetes,
            fechaMovimiento: movimiento.fechaMovimiento,
            referencia: movimiento.referencia,
          }));

        setMovimientos(asociados);
      } catch (requestError) {
        if (!cancelled) {
          setMovimientosError(
            requestError instanceof Error ? requestError.message : ts('errorLoadingMovements'),
          );
        }
      } finally {
        if (!cancelled) setLoadingMovimientos(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [open, ventaActual, canQueryMovements, ts]);

  if (!ventaActual) {
    if (!open) return null;
    return (
      <Dialog
        open={open}
        onClose={onClose}
        fullWidth
        maxWidth="md"
        PaperProps={{ sx: { borderRadius: 2 } }}
      >
        <DialogTitle sx={{ pb: 1 }}>
          <Stack direction="row" alignItems="center" spacing={1}>
            <ReceiptLongIcon color="primary" />
            <Typography variant="h6" component="span">
              {venta ? ts('ventaDetailTitle', { number: venta.numeroVenta }) : ''}
            </Typography>
          </Stack>
        </DialogTitle>
        <DialogContent dividers sx={{ pt: 2 }}>
          {loadingVenta || (!errorVenta && ventaId) ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : errorVenta ? (
            <Alert
              severity="error"
              action={
                <Button
                  color="inherit"
                  size="small"
                  onClick={() => setReloadVentaToken((value) => value + 1)}
                >
                  {ts('retryActionLabel')}
                </Button>
              }
            >
              {errorVenta}
            </Alert>
          ) : (
            <Alert severity="info">{ts('errorLoadingVentaDetail')}</Alert>
          )}
        </DialogContent>
        <DialogActions sx={{ px: 3, py: 2 }}>
          <Button onClick={onClose} startIcon={<CloseIcon />} variant="outlined">
            {ts('closeLabel')}
          </Button>
        </DialogActions>
      </Dialog>
    );
  }

  const isCancelledOrAnnulled = !esVentaRegistrada(ventaActual);
  const isDelivered = ventaActual.estadoEntrega === 4;

  async function refreshVenta() {
    if (!ventaActual) return;
    const updated = await apiFetch<VentaHistorial>(`/api/v1/ventas/ventas/${ventaActual.ventaId}`);
    setVentaActual(updated);
    setEstadoEntrega(updated.estadoEntrega);
  }

  async function handleRegisterPayment(pago: CreatePagoVentaPayload) {
    if (!ventaActual) return;
    await registerPagoVenta(ventaActual.ventaId, pago);
    await refreshVenta();
    onUpdated?.();
  }

  function openAnularPagoDialog(pago: PagoVentaHistorial) {
    setPagoAnular(pago);
    setAnularPagoMotivo('');
    setAnularPagoError(null);
    setAnularPagoSuccess(null);
  }

  function closeAnularPagoDialog() {
    if (savingAnularPago) return;
    setPagoAnular(null);
    setAnularPagoMotivo('');
    setAnularPagoError(null);
  }

  async function submitAnularPago() {
    if (!ventaActual || !pagoAnular || savingAnularPago) return;
    setAnularPagoError(null);
    const validation = validateMotivoAnulacionPago(anularPagoMotivo);
    if (validation === 'required') {
      setAnularPagoError(ts('reasonRequired'));
      return;
    }
    if (validation === 'maxLength') {
      setAnularPagoError(ts('reasonTooLong'));
      return;
    }
    setSavingAnularPago(true);
    try {
      await anularPagoVenta(ventaActual.ventaId, pagoAnular.pagoVentaId, {
        motivo: anularPagoMotivo.trim(),
      });
      setPagoAnular(null);
      setAnularPagoMotivo('');
      setAnularPagoError(null);
      setAnularPagoSuccess(ts('paymentAnnulledSuccess'));
      await refreshVenta();
      onUpdated?.();
    } catch (requestError) {
      setAnularPagoError(
        requestError instanceof Error ? requestError.message : ts('anulatePaymentError'),
      );
    } finally {
      setSavingAnularPago(false);
    }
  }

  async function submitDelivery() {
    if (!ventaActual || savingDelivery) return;
    setDeliveryError(null);
    setDeliverySuccess(null);
    setSavingDelivery(true);
    try {
      await updateEstadoEntregaVenta(ventaActual.ventaId, Number(estadoEntrega));
      setDeliverySuccess(ts('deliveryUpdatedSuccess'));
      await refreshVenta();
      onUpdated?.();
    } catch (requestError) {
      setDeliveryError(requestError instanceof Error ? requestError.message : ts('ventaRegisterError'));
    } finally {
      setSavingDelivery(false);
    }
  }

  async function submitCancel() {
    if (!ventaActual || savingCancel) return;
    setCancelError(null);
    setCancelSuccess(null);
    if (!cancelMotivo.trim()) {
      setCancelError(ts('reasonRequired'));
      return;
    }
    if (cancelMotivo.trim().length > 250) {
      setCancelError(ts('reasonTooLong'));
      return;
    }
    if (!window.confirm(isDelivered ? ts('confirmCancelDeliveredSale') : ts('confirmCancelSale'))) return;
    setSavingCancel(true);
    try {
      await cancelVenta(ventaActual.ventaId, cancelMotivo.trim());
      setCancelSuccess(ts('saleCancelled'));
      setCancelMotivo('');
      await refreshVenta();
      onUpdated?.();
    } catch (requestError) {
      setCancelError(requestError instanceof Error ? requestError.message : ts('cancelSaleError'));
    } finally {
      setSavingCancel(false);
    }
  }

  async function submitAnulate() {
    if (!ventaActual || savingAnulate) return;
    setAnulateError(null);
    setAnulateSuccess(null);
    if (!anulateMotivo.trim()) {
      setAnulateError(ts('reasonRequired'));
      return;
    }
    if (anulateMotivo.trim().length > 250) {
      setAnulateError(ts('reasonTooLong'));
      return;
    }
    if (!window.confirm(isDelivered ? ts('confirmAnulateDeliveredSale') : ts('confirmAnulateSale'))) return;
    setSavingAnulate(true);
    try {
      await anulateVenta(ventaActual.ventaId, anulateMotivo.trim());
      setAnulateSuccess(ts('saleAnnulled'));
      setAnulateMotivo('');
      await refreshVenta();
      onUpdated?.();
    } catch (requestError) {
      setAnulateError(requestError instanceof Error ? requestError.message : ts('anulateSaleError'));
    } finally {
      setSavingAnulate(false);
    }
  }

  function estadoEntregaLabel(value: number) {
    return ts(estadoEntregaTranslationKey(value));
  }

  const estadoLabel =
    ventaActual.estado === 1
      ? ts('statusRegistered')
      : ventaActual.estado === 2
        ? ts('statusCancelled')
        : ts('statusAnnulled');

  const estadoVentaColor =
    ventaActual.estado === 1 ? 'success' : ventaActual.estado === 2 ? 'warning' : 'error';

  const ventaSinCobro = esVentaSinCobro(ventaActual);
  const estadoPagoColor =
    isCancelledOrAnnulled || ventaSinCobro
      ? 'default'
      : ventaActual.estadoPago === 3
        ? 'success'
        : ventaActual.estadoPago === 2
          ? 'info'
          : 'warning';

  const resumenPagos = calculateVentaPaymentSummary(ventaActual.total, ventaActual.pagos);
  const descuentoTotalVenta =
    typeof ventaActual.descuentoTotal === 'number' && Number.isFinite(ventaActual.descuentoTotal)
      ? Math.max(0, ventaActual.descuentoTotal)
      : 0;
  const tieneDescuentoVenta = descuentoTotalVenta > 0;
  const subtotalBrutoVenta = ventaActual.total + descuentoTotalVenta;
  const formatCurrency = (value: number) =>
    new Intl.NumberFormat(locale, {
      style: 'currency',
      currency: 'COP',
      maximumFractionDigits: 0,
    }).format(value);
  const formatPercentage = (value: number) =>
    new Intl.NumberFormat(locale, { maximumFractionDigits: 4 }).format(value);

  const tableHeadSx = {
    '& th': {
      fontWeight: 600,
      backgroundColor: 'action.hover',
      color: 'text.primary',
    },
  };

  return (
    <>
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="md" PaperProps={{ sx: { borderRadius: 2 } }}>
      <DialogTitle sx={{ pb: 1 }}>
        <Stack direction="row" alignItems="center" spacing={1}>
          <ReceiptLongIcon color="primary" />
          <Typography variant="h6" component="span">
            {ts('ventaDetailTitle', { number: ventaActual.numeroVenta })}
          </Typography>
        </Stack>
      </DialogTitle>
      <DialogContent dividers sx={{ pt: 2 }}>
        <Box sx={{ borderBottom: 1, borderColor: 'divider', mb: 2 }}>
          <Tabs
            value={activeTab}
            onChange={(_event, value) => setActiveTab(value)}
            variant="scrollable"
            allowScrollButtonsMobile
            indicatorColor="primary"
            textColor="primary"
          >
            <Tab value="summary" label={ts('tabSummaryLabel')} icon={<ReceiptLongIcon />} iconPosition="start" />
            <Tab value="payments" label={ts('tabPaymentsLabel')} icon={<PaymentIcon />} iconPosition="start" />
            <Tab value="management" label={ts('tabManagementLabel')} icon={<SettingsIcon />} iconPosition="start" />
          </Tabs>
        </Box>

        {activeTab === 'summary' ? (
          <Stack spacing={2.5}>
            <Card variant="outlined" sx={{ borderRadius: 2 }}>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  Información general
                </Typography>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3} useFlexGap flexWrap="wrap">
                  <BoxInfo label={ts('saleNumberLabel')} value={String(ventaActual.numeroVenta)} />
                  <BoxInfo label={tf('date')} value={formatInstant(locale, ventaActual.fechaVenta)} />
                  <BoxInfo label={ts('clientLabel')} value={ventaActual.clienteNombre || ts('noCliente')} />
                  <Box sx={{ minWidth: 140 }}>
                    <Typography variant="caption" color="text.secondary">
                      {tf('status')}
                    </Typography>
                    <Box sx={{ mt: 0.5 }}>
                      <Chip label={estadoLabel} color={estadoVentaColor} size="small" variant="outlined" />
                    </Box>
                  </Box>
                  {tieneDescuentoVenta ? (
                    <>
                      <BoxInfo
                        label={ts('subtotalLabel')}
                        value={formatCurrency(subtotalBrutoVenta)}
                      />
                      <BoxInfo
                        label={ts('discountLabel')}
                        value={formatCurrency(-descuentoTotalVenta)}
                      />
                    </>
                  ) : null}
                  <BoxInfo
                    label={tieneDescuentoVenta ? ts('finalTotalLabel') : ts('totalLabel')}
                    value={formatCurrency(ventaActual.total)}
                    hint={isCancelledOrAnnulled ? ts('historicalAmountLabel') : undefined}
                    bold
                  />
                </Stack>
                {ventaActual.observacion ? (
                  <Alert severity="info" sx={{ mt: 2 }}>
                    {ventaActual.observacion}
                  </Alert>
                ) : null}
              </CardContent>
            </Card>

            <Card variant="outlined" sx={{ borderRadius: 2 }}>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  {ts('financialSummaryTitle')}
                </Typography>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3} useFlexGap flexWrap="wrap">
                  <BoxInfo
                    label={ts('totalPaidLabel')}
                    value={
                      isCancelledOrAnnulled
                        ? '—'
                        : new Intl.NumberFormat(locale, {
                            style: 'currency',
                            currency: 'COP',
                            maximumFractionDigits: 0,
                          }).format(ventaActual.montoPagado)
                    }
                  />
                  <BoxInfo
                    label={ts('pendingBalanceLabel')}
                    value={
                      isCancelledOrAnnulled
                        ? '—'
                        : new Intl.NumberFormat(locale, {
                            style: 'currency',
                            currency: 'COP',
                            maximumFractionDigits: 0,
                          }).format(ventaActual.saldoPendiente)
                    }
                  />
                  <Box sx={{ minWidth: 140 }}>
                    <Typography variant="caption" color="text.secondary">
                      {ts('paymentStatusLabel')}
                    </Typography>
                    <Box sx={{ mt: 0.5 }}>
                      <Chip
                        label={ts(
                          isCancelledOrAnnulled
                            ? 'paymentStatusNotApplicable'
                            : estadoPagoVentaTranslationKey(ventaActual),
                        )}
                        color={estadoPagoColor}
                        size="small"
                        variant="outlined"
                      />
                    </Box>
                  </Box>
                  <Box sx={{ minWidth: 140 }}>
                    <Typography variant="caption" color="text.secondary">
                      {ts('deliveryStatusLabel')}
                    </Typography>
                    <Box sx={{ mt: 0.5 }}>
                      <Chip
                        label={
                          isCancelledOrAnnulled
                            ? ts('paymentStatusNotApplicable')
                            : estadoEntregaLabel(ventaActual.estadoEntrega)
                        }
                        color="default"
                        size="small"
                        variant="outlined"
                      />
                    </Box>
                  </Box>
                </Stack>
              </CardContent>
            </Card>

            {ventaActual.estado === 2 && ventaActual.motivoCancelacion ? (
              <Alert severity="warning">
                {`${ts('statusCancelled')}${ventaActual.canceladoEn ? ` ${formatInstant(locale, ventaActual.canceladoEn)}` : ''}: ${ventaActual.motivoCancelacion}`}
              </Alert>
            ) : null}
            {ventaActual.estado === 3 && ventaActual.motivoAnulacion ? (
              <Alert severity="error">
                {`${ts('statusAnnulled')}${ventaActual.anuladoEn ? ` ${formatInstant(locale, ventaActual.anuladoEn)}` : ''}: ${ventaActual.motivoAnulacion}`}
              </Alert>
            ) : null}

            <Card variant="outlined" sx={{ borderRadius: 2 }}>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  {ts('productsTitle')}
                </Typography>
                <TableContainer>
                  <Table size="small" sx={{ minWidth: 720, ...tableHeadSx }}>
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...detalleSortProps('presentacion')}>{tf('presentation')}</SortableTableCell>
                        <SortableTableCell {...detalleSortProps('tipoCafe')}>{tf('coffeeType')}</SortableTableCell>
                        <SortableTableCell align="right" {...detalleSortProps('cantidad')}>{ts('quantityLabel')}</SortableTableCell>
                        <SortableTableCell align="right" {...detalleSortProps('precioUnitario')}>{ts('unitPriceLabel')}</SortableTableCell>
                        <SortableTableCell align="right" {...detalleSortProps('subtotal')}>{ts('subtotalLabel')}</SortableTableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedDetalles.map((detalle) => {
                        const subtotalNeto = getSubtotalNetoDetalle(detalle);
                        const descuentoMonto = getDescuentoMontoDetalle(detalle);
                        return (
                        <TableRow key={detalle.ventaDetalleId} hover>
                          <TableCell>
                            <Stack spacing={0.25}>
                              <Stack direction="row" spacing={1} alignItems="center" useFlexGap flexWrap="wrap">
                                <Typography variant="body2" fontWeight={500}>{detalle.presentacionNombre}</Typography>
                                {detalle.esObsequio ? (
                                  <Chip
                                    size="small"
                                    color="warning"
                                    variant="outlined"
                                    label={ts('giftLabel')}
                                    sx={{ fontWeight: 600 }}
                                  />
                                ) : null}
                              </Stack>
                              <Typography variant="caption" color="text.secondary">
                                {detalle.presentacionCodigo}
                              </Typography>
                              {detalle.esObsequio && detalle.motivoObsequio ? (
                                <Typography variant="caption" color="text.secondary">
                                  {`${ts('giftReasonLabel')}: ${detalle.motivoObsequio}`}
                                </Typography>
                              ) : null}
                            </Stack>
                          </TableCell>
                          <TableCell>
                            <Stack spacing={0.25}>
                              <Typography variant="body2">{detalle.tipoCafeNombre}</Typography>
                              <Typography variant="caption" color="text.secondary">
                                {detalle.tipoCafeCodigo}
                              </Typography>
                            </Stack>
                          </TableCell>
                          <TableCell align="right">{detalle.cantidadPaquetes}</TableCell>
                          <TableCell align="right">
                            {new Intl.NumberFormat(locale, {
                              style: 'currency',
                              currency: 'COP',
                              maximumFractionDigits: 0,
                            }).format(detalle.esObsequio ? 0 : detalle.precioUnitario)}
                            {detalle.esObsequio && detalle.precioReferenciaUnitario != null ? (
                              <Typography variant="caption" color="text.secondary" display="block">
                                {`${ts('giftReferencePriceLabel')}: ${new Intl.NumberFormat(locale, {
                                  style: 'currency',
                                  currency: 'COP',
                                  maximumFractionDigits: 0,
                                }).format(detalle.precioReferenciaUnitario)}`}
                              </Typography>
                            ) : null}
                          </TableCell>
                          <TableCell align="right" sx={{ fontWeight: 600 }}>
                            <Typography component="span" variant="body2" sx={{ fontWeight: 600 }}>
                              {formatCurrency(detalle.esObsequio ? 0 : subtotalNeto)}
                            </Typography>
                            {descuentoMonto > 0 ? (
                              <Typography
                                variant="caption"
                                color="text.secondary"
                                display="block"
                                sx={{ whiteSpace: 'nowrap' }}
                              >
                                {detalle.descuentoPorcentaje != null &&
                                Number.isFinite(detalle.descuentoPorcentaje)
                                  ? ts('discountLineLegendWithPercentage', {
                                      subtotal: formatCurrency(detalle.subtotal),
                                      discount: formatCurrency(descuentoMonto),
                                      percentage: formatPercentage(detalle.descuentoPorcentaje),
                                    })
                                  : ts('discountLineLegend', {
                                      subtotal: formatCurrency(detalle.subtotal),
                                      discount: formatCurrency(descuentoMonto),
                                    })}
                              </Typography>
                            ) : null}
                          </TableCell>
                        </TableRow>
                        );
                      })}
                    </TableBody>
                  </Table>
                </TableContainer>
              </CardContent>
            </Card>

            {canUpdateDelivery ? (
              <Card variant="outlined" sx={{ borderRadius: 2 }}>
                <CardContent>
                  <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                    {ts('deliveryStatusLabel')}
                  </Typography>
                  {deliveryError ? <Alert severity="error" sx={{ mb: 1 }}>{deliveryError}</Alert> : null}
                  {deliverySuccess ? <Alert severity="success" sx={{ mb: 1 }}>{deliverySuccess}</Alert> : null}
                  <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} useFlexGap flexWrap="wrap" alignItems="center">
                    <EstadoEntregaSelect
                      id="estado-entrega"
                      value={estadoEntrega}
                      onChange={setEstadoEntrega}
                      disabled={savingDelivery || isCancelledOrAnnulled}
                      sx={{ minWidth: 240 }}
                    />
                    <Button
                      variant="contained"
                      startIcon={<SaveIcon />}
                      onClick={() => void submitDelivery()}
                      disabled={savingDelivery || isCancelledOrAnnulled}
                    >
                      {savingDelivery ? tc('saving') : ts('saveDeliveryButton')}
                    </Button>
                  </Stack>
                </CardContent>
              </Card>
            ) : null}
          </Stack>
        ) : null}

        {activeTab === 'payments' ? (
          <Stack spacing={2.5}>
            <Card variant="outlined" sx={{ borderRadius: 2 }}>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  {ts('financialSummaryTitle')}
                </Typography>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3} useFlexGap flexWrap="wrap">
                  <BoxInfo
                    label={ts('saleTotalLabel')}
                    value={new Intl.NumberFormat(locale, {
                      style: 'currency',
                      currency: 'COP',
                      maximumFractionDigits: 0,
                    }).format(resumenPagos.totalVenta)}
                    hint={isCancelledOrAnnulled ? ts('historicalAmountLabel') : undefined}
                    bold
                  />
                  <BoxInfo
                    label={ts('pendingBalanceLabel')}
                    value={
                      isCancelledOrAnnulled
                        ? '—'
                        : new Intl.NumberFormat(locale, {
                            style: 'currency',
                            currency: 'COP',
                            maximumFractionDigits: 0,
                          }).format(resumenPagos.saldoPendiente)
                    }
                    bold
                  />
                </Stack>
              </CardContent>
            </Card>

            {anularPagoSuccess ? <Alert severity="success">{anularPagoSuccess}</Alert> : null}
            {canRegisterPayments && !isCancelledOrAnnulled && !ventaSinCobro ? (
              <Card variant="outlined" sx={{ borderRadius: 2 }}>
                <CardContent>
                  <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                    {ts('registerPayment')}
                  </Typography>
                  <VentaPagoForm
                    resetKey={`${ventaActual.ventaId}-${open ? 'open' : 'closed'}`}
                    saldoPendiente={Math.max(resumenPagos.saldoPendiente, 0)}
                    onRegister={handleRegisterPayment}
                  />
                </CardContent>
              </Card>
            ) : null}
            {isCancelledOrAnnulled ? (
              <Alert severity="info">{ts('paymentNonCollectibleHint')}</Alert>
            ) : ventaSinCobro ? (
              <Alert severity="info">{ts('paymentNoChargeHint')}</Alert>
            ) : null}

            <Card variant="outlined" sx={{ borderRadius: 2 }}>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  {ts('paymentHistoryTitle')}
                </Typography>
                <VentaPagosTable
                  pagos={ventaActual.pagos.map((pago) => ({
                    id: pago.pagoVentaId,
                    fechaPago: pago.fechaPago,
                    metodoPago: pago.metodoPago,
                    referencia: pago.referencia,
                    monto: pago.monto,
                    anuladoEn: pago.anuladoEn,
                    anuladoPorUsuarioId: pago.anuladoPorUsuarioId,
                    motivoAnulacion: pago.motivoAnulacion,
                  }))}
                  onRemove={
                    canAnularPayments && ventaActual.estado === 1 && !ventaSinCobro
                      ? (id) => {
                          const pago = ventaActual.pagos.find(
                            (item) => item.pagoVentaId === Number(id),
                          );
                          if (pago) openAnularPagoDialog(pago);
                        }
                      : undefined
                  }
                  removeAriaLabel={ts('annulPaymentAction')}
                />
              </CardContent>
            </Card>
          </Stack>
        ) : null}

        {activeTab === 'management' ? (
          <Stack spacing={2.5}>
            {canCancelSale || canAnulateSale ? (
              ventaActual.estado === 1 ? (
                <Card variant="outlined" sx={{ borderRadius: 2 }}>
                  <CardContent>
                    <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                      {ts('administrativeAction')}
                    </Typography>
                    {isDelivered ? (
                      <Alert severity="warning" sx={{ mb: 1.5 }}>
                        <Typography variant="body2" fontWeight={600} gutterBottom>
                          {ts('deliveredSaleActionWarningTitle')}
                        </Typography>
                        <Box component="ul" sx={{ m: 0, pl: 2.5 }}>
                          <li>{ts('deliveredSaleActionWarningInventory')}</li>
                          <li>{ts('deliveredSaleActionWarningPayments')}</li>
                          <li>{ts('deliveredSaleActionWarningReturned')}</li>
                        </Box>
                      </Alert>
                    ) : null}
                    {cancelError ? <Alert severity="error" sx={{ mb: 1 }}>{cancelError}</Alert> : null}
                    {cancelSuccess ? <Alert severity="success" sx={{ mb: 1 }}>{cancelSuccess}</Alert> : null}
                    {anulateError ? <Alert severity="error" sx={{ mb: 1 }}>{anulateError}</Alert> : null}
                    {anulateSuccess ? <Alert severity="success" sx={{ mb: 1 }}>{anulateSuccess}</Alert> : null}
                    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} useFlexGap flexWrap="wrap">
                      {canCancelSale ? (
                        <Stack spacing={1} sx={{ minWidth: 280, flex: 1 }}>
                          <Typography variant="caption" color="text.secondary">
                            {ts('cancelSaleHint')}
                          </Typography>
                          <TextField
                            size="small"
                            label={ts('cancelReason')}
                            value={cancelMotivo}
                            onChange={(event) => setCancelMotivo(event.target.value)}
                            disabled={savingCancel || savingAnulate}
                            inputProps={{ maxLength: 250 }}
                            helperText={`${cancelMotivo.length}/250`}
                          />
                          <Button
                            color="warning"
                            variant="outlined"
                            startIcon={<CancelIcon />}
                            onClick={() => void submitCancel()}
                            disabled={savingCancel || savingAnulate}
                          >
                            {savingCancel ? tc('saving') : ts('cancelSale')}
                          </Button>
                        </Stack>
                      ) : null}
                      {canAnulateSale ? (
                        <Stack spacing={1} sx={{ minWidth: 280, flex: 1 }}>
                          <Typography variant="caption" color="text.secondary">
                            {ts('anulateSaleHint')}
                          </Typography>
                          <TextField
                            size="small"
                            label={ts('anulateReason')}
                            value={anulateMotivo}
                            onChange={(event) => setAnulateMotivo(event.target.value)}
                            disabled={savingCancel || savingAnulate}
                            inputProps={{ maxLength: 250 }}
                            helperText={`${anulateMotivo.length}/250`}
                          />
                          <Button
                            color="error"
                            variant="outlined"
                            startIcon={<DeleteForeverIcon />}
                            onClick={() => void submitAnulate()}
                            disabled={savingCancel || savingAnulate}
                          >
                            {savingAnulate ? tc('saving') : ts('anulateSale')}
                          </Button>
                        </Stack>
                      ) : null}
                    </Stack>
                  </CardContent>
                </Card>
              ) : null
            ) : null}

            <Card variant="outlined" sx={{ borderRadius: 2 }}>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  {ts('associatedMovementsTitle')}
                </Typography>
                {!canQueryMovements ? (
                  <Alert severity="info">{ts('movementsNoPermission')}</Alert>
                ) : loadingMovimientos ? (
                  <Typography variant="body2" color="text.secondary">
                    {tc('loading')}
                  </Typography>
                ) : movimientosError ? (
                  <Alert severity="error">{movimientosError}</Alert>
                ) : movimientos.length === 0 ? (
                  <Alert severity="info">{ts('noAssociatedMovements')}</Alert>
                ) : (
                  <TableContainer>
                    <Table size="small" sx={{ minWidth: 640, ...tableHeadSx }}>
                      <TableHead>
                        <TableRow>
                          <SortableTableCell {...movimientoSortProps('lote')}>{tf('lotCode')}</SortableTableCell>
                          <SortableTableCell {...movimientoSortProps('tipo')}>{ts('movementTypeLabel')}</SortableTableCell>
                          <SortableTableCell align="right" {...movimientoSortProps('cantidad')}>{ts('quantityLabel')}</SortableTableCell>
                          <SortableTableCell {...movimientoSortProps('fecha')}>{tf('date')}</SortableTableCell>
                          <SortableTableCell {...movimientoSortProps('referencia')}>{ts('referenceLabel')}</SortableTableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedMovimientos.map((movimiento) => (
                          <TableRow key={movimiento.movimientoLoteCafeId} hover>
                            <TableCell>{movimiento.loteCodigo}</TableCell>
                            <TableCell>
                              {movimiento.tipoMovimiento === 2 ? ts('movementOut') : movimiento.tipoMovimiento}
                            </TableCell>
                            <TableCell align="right">{movimiento.cantidadPaquetes}</TableCell>
                            <TableCell>{formatInstant(locale, movimiento.fechaMovimiento)}</TableCell>
                            <TableCell>{movimiento.referencia || '-'}</TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                )}
              </CardContent>
            </Card>
          </Stack>
        ) : null}
      </DialogContent>
      <DialogActions sx={{ px: 3, py: 2 }}>
        <Button onClick={onClose} startIcon={<CloseIcon />} variant="outlined">
          {ts('closeLabel')}
        </Button>
      </DialogActions>
    </Dialog>

    <Dialog
      open={pagoAnular !== null}
      onClose={closeAnularPagoDialog}
      fullWidth
      maxWidth="sm"
      PaperProps={{ sx: { borderRadius: 2 } }}
    >
      <DialogTitle>{ts('annulPaymentTitle')}</DialogTitle>
      <DialogContent dividers>
        {pagoAnular ? (
          <Stack spacing={2}>
            <Card variant="outlined" sx={{ borderRadius: 2 }}>
              <CardContent>
                <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                  {ts('annulPaymentSummaryTitle')}
                </Typography>
                <Stack
                  direction={{ xs: 'column', sm: 'row' }}
                  spacing={2}
                  useFlexGap
                  flexWrap="wrap"
                >
                  <BoxInfo
                    label={tf('date')}
                    value={formatBusinessDate(locale, pagoAnular.fechaPago) || '—'}
                  />
                  <BoxInfo label={ts('paymentMethodLabel')} value={pagoAnular.metodoPago} />
                  <BoxInfo label={tf('reference')} value={pagoAnular.referencia || '—'} />
                  <BoxInfo
                    label={ts('amountLabel')}
                    value={new Intl.NumberFormat(locale, {
                      style: 'currency',
                      currency: 'COP',
                      maximumFractionDigits: 0,
                    }).format(pagoAnular.monto)}
                    bold
                  />
                </Stack>
              </CardContent>
            </Card>
            {isDelivered ? (
              <Alert severity="warning">{ts('annulPaymentDeliveredWarning')}</Alert>
            ) : null}
            <Alert severity="info">{ts('annulPaymentNoRefundHint')}</Alert>
            {anularPagoError ? <Alert severity="error">{anularPagoError}</Alert> : null}
            <TextField
              autoFocus
              required
              fullWidth
              size="small"
              label={ts('annulPaymentReason')}
              value={anularPagoMotivo}
              onChange={(event) => {
                setAnularPagoMotivo(event.target.value);
                if (anularPagoError) setAnularPagoError(null);
              }}
              disabled={savingAnularPago}
              inputProps={{ maxLength: 250 }}
              helperText={`${anularPagoMotivo.length}/250`}
            />
          </Stack>
        ) : null}
      </DialogContent>
      <DialogActions sx={{ px: 3, py: 2 }}>
        <Button onClick={closeAnularPagoDialog} disabled={savingAnularPago}>
          {tc('cancel')}
        </Button>
        <Button
          color="error"
          variant="contained"
          onClick={() => void submitAnularPago()}
          disabled={savingAnularPago || !pagoAnular}
        >
          {savingAnularPago ? tc('saving') : ts('annulPaymentConfirmAction')}
        </Button>
      </DialogActions>
    </Dialog>
    </>
  );
}

function BoxInfo({
  label,
  value,
  hint,
  bold = false,
}: {
  label: string;
  value: string;
  hint?: string;
  bold?: boolean;
}) {
  return (
    <Box sx={{ minWidth: 140 }}>
      <Typography variant="caption" color="text.secondary" sx={{ textTransform: 'uppercase', letterSpacing: 0.4 }}>
        {label}
      </Typography>
      <Typography
        variant="body2"
        sx={{
          mt: 0.5,
          fontWeight: bold ? 700 : 500,
          ...(hint ? { color: 'text.secondary', fontStyle: 'italic' } : {}),
        }}
      >
        {value}
      </Typography>
      {hint ? (
        <Typography variant="caption" color="text.secondary" display="block">
          {hint}
        </Typography>
      ) : null}
    </Box>
  );
}
