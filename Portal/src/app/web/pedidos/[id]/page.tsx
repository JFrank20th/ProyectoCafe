'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';

import Link from 'next/link';
import { useParams } from 'next/navigation';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Divider from '@mui/material/Divider';
import MenuItem from '@mui/material/MenuItem';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { invalidateApiCache } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import { WEB_PEDIDOS_ROUTE } from '@/lib/routes';
import {
  addAdminOrderNote,
  changeAdminOrderState,
  convertAdminOrderToSale,
  getAdminOrder,
  markAdminOrderPayment,
  resolveWebError,
} from '@/lib/web/api';
import { formatCop, moliendaKey } from '@/lib/web/content';
import {
  allowedOrderTransitions,
  canConvertOrderToSale,
  estadoPagoColor,
  estadoPagoKey,
  estadoPedidoColor,
  estadoPedidoKey,
  eventoPedidoKey,
  formatWebDateTime,
  metodoEntregaKey,
  metodoPagoKey,
  parseSaleId,
  sortOrderEvents,
  validateInternalNote,
  validateOptionalNote,
} from '@/lib/web/orders';
import type {
  AdminOrderDetailDto,
  AdminOrderEventDto,
  EstadoPagoPedidoPublico,
  EstadoPedidoPublico,
} from '@/lib/web/types';
import { ESTADOS_PAGO } from '@/lib/web/types';

function eventDetail(
  event: AdminOrderEventDto,
  t: (key: string, params?: Record<string, string | number>) => string,
): string | null {
  if (event.tipoEvento === 'CambioEstado') {
    const from = event.estadoAnterior ? t(estadoPedidoKey(event.estadoAnterior)) : '—';
    const to = event.estadoNuevo ? t(estadoPedidoKey(event.estadoNuevo)) : '—';
    return `${from} → ${to}`;
  }
  if (event.tipoEvento === 'CambioPago') {
    const from = event.estadoPagoAnterior ? t(estadoPagoKey(event.estadoPagoAnterior)) : '—';
    const to = event.estadoPagoNuevo ? t(estadoPagoKey(event.estadoPagoNuevo)) : '—';
    return `${from} → ${to}`;
  }
  if (event.tipoEvento === 'ConversionVenta' && event.ventaId) {
    return t('saleLinked', { id: event.ventaId });
  }
  return null;
}

export default function WebPedidoDetallePage() {
  const params = useParams<{ id: string }>();
  const orderId = Number(params.id);
  const tw = useTranslations('web');
  const tc = useTranslations('common');
  const locale = useLocale();
  const { has } = useAuth();

  const canView = has('Web.Pedidos', 'Ver');
  const canEdit = has('Web.Pedidos', 'Editar');

  const [detail, setDetail] = useState<AdminOrderDetailDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [busyAction, setBusyAction] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);

  const [transitionTarget, setTransitionTarget] = useState('');
  const [transitionNote, setTransitionNote] = useState('');
  const [paymentTarget, setPaymentTarget] = useState('');
  const [paymentNote, setPaymentNote] = useState('');
  const [internalNote, setInternalNote] = useState('');
  const [saleIdInput, setSaleIdInput] = useState('');
  const [convertDialogOpen, setConvertDialogOpen] = useState(false);
  const [convertError, setConvertError] = useState<string | null>(null);

  const errorMessages = useMemo(
    () => ({
      conflict: tw('conflictError'),
      forbidden: tw('forbiddenError'),
      notFound: tw('notFoundError'),
    }),
    [tw],
  );

  const reload = useCallback(() => {
    invalidateApiCache();
    setRefreshToken((value) => value + 1);
  }, []);

  useEffect(() => {
    if (!canView) {
      setDetail(null);
      setLoading(false);
      return;
    }

    if (!Number.isInteger(orderId) || orderId <= 0) {
      setError(tw('notFoundError'));
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);

    void (async () => {
      try {
        const data = await getAdminOrder(orderId);
        if (!cancelled) setDetail(data);
      } catch (loadFailure) {
        if (!cancelled) {
          setDetail(null);
          setError(resolveWebError(loadFailure, tw('loadError'), errorMessages));
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [canView, errorMessages, orderId, refreshToken, tw]);

  const transitions = useMemo(
    () => (detail ? allowedOrderTransitions(detail.estado) : []),
    [detail],
  );

  const paymentOptions = useMemo(
    () => (detail ? ESTADOS_PAGO.filter((item) => item !== detail.estadoPago) : []),
    [detail],
  );

  const sortedEvents = useMemo(
    () => sortOrderEvents(detail?.eventos ?? []),
    [detail?.eventos],
  );

  const { sortedRows: sortedItems, sortProps: itemSortProps } = useTableSort(
    detail?.items ?? [],
    {
      producto: (item) => item.nombreProducto,
      variante: (item) => `${item.presentacionGramos} ${item.molienda}`,
      precioUnitario: (item) => item.precioUnitario,
      cantidad: (item) => item.cantidad,
      subtotal: (item) => item.subtotal,
    },
  );

  async function runAction(actionKey: string, task: () => Promise<void>, successKey: string) {
    if (!canEdit || busyAction) return false;
    setSuccess(null);
    setActionError(null);
    setBusyAction(actionKey);
    try {
      await task();
      setSuccess(tw(successKey));
      reload();
      return true;
    } catch (failure) {
      setActionError(resolveWebError(failure, tw('actionError'), errorMessages));
      return false;
    } finally {
      setBusyAction(null);
    }
  }

  async function applyTransition() {
    if (!detail || !transitionTarget) return;
    const noteError = validateOptionalNote(transitionNote);
    if (noteError) {
      setActionError(tw(noteError));
      return;
    }
    const ok = await runAction(
      'state',
      () => changeAdminOrderState(detail.pedidoPublicoId, transitionTarget as EstadoPedidoPublico, transitionNote),
      'stateChangeSuccess',
    );
    if (ok) {
      setTransitionTarget('');
      setTransitionNote('');
    }
  }

  async function applyPayment(target?: EstadoPagoPedidoPublico) {
    if (!detail) return;
    const estadoPago = target ?? (paymentTarget as EstadoPagoPedidoPublico);
    if (!estadoPago) return;
    const noteError = validateOptionalNote(paymentNote);
    if (noteError) {
      setActionError(tw(noteError));
      return;
    }
    const ok = await runAction(
      'payment',
      () => markAdminOrderPayment(detail.pedidoPublicoId, estadoPago, paymentNote),
      'paymentChangeSuccess',
    );
    if (ok) {
      setPaymentTarget('');
      setPaymentNote('');
    }
  }

  async function submitInternalNote() {
    if (!detail) return;
    const noteError = validateInternalNote(internalNote);
    if (noteError) {
      setActionError(tw(noteError));
      return;
    }
    const ok = await runAction(
      'note',
      () => addAdminOrderNote(detail.pedidoPublicoId, internalNote),
      'noteSuccess',
    );
    if (ok) setInternalNote('');
  }

  function openConvertDialog() {
    if (!detail) return;
    const parsed = parseSaleId(saleIdInput);
    if (parsed == null) {
      setActionError(tw('validationSaleId'));
      return;
    }
    setActionError(null);
    setConvertError(null);
    setConvertDialogOpen(true);
  }

  async function confirmConvert() {
    if (!detail) return;
    const parsed = parseSaleId(saleIdInput);
    if (parsed == null) {
      setConvertError(tw('validationSaleId'));
      return;
    }
    setConvertError(null);
    setBusyAction('convert');
    try {
      await convertAdminOrderToSale(detail.pedidoPublicoId, parsed);
      setConvertDialogOpen(false);
      setSaleIdInput('');
      setSuccess(tw('convertSuccess', { id: parsed }));
      reload();
    } catch (failure) {
      setConvertError(resolveWebError(failure, tw('actionError'), errorMessages));
    } finally {
      setBusyAction(null);
    }
  }

  async function shareOrder() {
    if (!detail) return;
    const summary = `${detail.codigoPublico} · ${tw(estadoPedidoKey(detail.estado))} · ${formatCop(
      locale,
      detail.total,
    )}`;
    const shareUrl = typeof window !== 'undefined' ? window.location.href : undefined;

    try {
      if (typeof navigator !== 'undefined' && typeof navigator.share === 'function') {
        await navigator.share({
          title: tw('shareTitle', { code: detail.codigoPublico }),
          text: summary,
          url: shareUrl,
        });
        setSuccess(tw('shareSuccess'));
        return;
      }

      if (typeof navigator !== 'undefined' && navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(shareUrl ? `${summary}\n${shareUrl}` : summary);
        setSuccess(tw('shareCopied'));
        return;
      }

      setActionError(tw('shareError'));
    } catch (shareFailure) {
      if (shareFailure instanceof DOMException && shareFailure.name === 'AbortError') return;
      setActionError(tw('shareError'));
    }
  }

  if (!canView) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{tw('orderDetailTitle')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tw('noPermission')}
        </Typography>
      </Stack>
    );
  }

  if (loading && !detail) {
    return (
      <Typography variant="body2" color="text.secondary">
        {tw('loading')}
      </Typography>
    );
  }

  if (error || !detail) {
    return (
      <Stack spacing={2}>
        <Alert severity="error">{error ?? tw('notFoundError')}</Alert>
        <Box>
          <Button component={Link} href={WEB_PEDIDOS_ROUTE} variant="outlined">
            {tw('backToOrders')}
          </Button>
        </Box>
      </Stack>
    );
  }

  const eventUserLabel = (event: AdminOrderEventDto) =>
    event.usuarioId ? tw('eventUser', { id: event.usuarioId }) : null;

  return (
    <Stack spacing={2}>
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        justifyContent="space-between"
        alignItems={{ xs: 'flex-start', md: 'center' }}
        spacing={2}
      >
        <Box>
          <Button component={Link} href={WEB_PEDIDOS_ROUTE} size="small" sx={{ mb: 1 }}>
            ← {tw('backToOrders')}
          </Button>
          <Typography variant="h4">{detail.codigoPublico}</Typography>
          <Stack direction="row" spacing={1} sx={{ mt: 1 }} useFlexGap flexWrap="wrap">
            <Chip
              size="small"
              color={estadoPedidoColor(detail.estado)}
              label={tw(estadoPedidoKey(detail.estado))}
            />
            <Chip
              size="small"
              color={estadoPagoColor(detail.estadoPago)}
              label={tw(estadoPagoKey(detail.estadoPago))}
            />
            {detail.ventaId ? (
              <Chip
                size="small"
                variant="outlined"
                label={tw('saleLinked', { id: detail.ventaId })}
              />
            ) : null}
          </Stack>
          <Typography variant="body2" color="text.secondary" sx={{ mt: 1 }}>
            {tw('createdAtLabel')}: {formatWebDateTime(locale, detail.creadoEn)}
          </Typography>
        </Box>
        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" sx={{ '@media print': { display: 'none' } }}>
          <Button variant="outlined" onClick={reload} disabled={loading || busyAction != null}>
            {tw('refresh')}
          </Button>
          <Button variant="outlined" onClick={() => window.print()}>
            {tw('print')}
          </Button>
          <Button variant="outlined" onClick={() => void shareOrder()}>
            {tw('share')}
          </Button>
        </Stack>
      </Stack>

      {success ? (
        <Alert severity="success" onClose={() => setSuccess(null)}>
          {success}
        </Alert>
      ) : null}
      {actionError ? (
        <Alert severity="error" onClose={() => setActionError(null)}>
          {actionError}
        </Alert>
      ) : null}

      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: { xs: '1fr', lg: 'minmax(0, 2fr) minmax(0, 1fr)' },
          gap: 2,
        }}
      >
        <Stack spacing={2}>
          <Card variant="outlined">
            <CardHeader title={tw('orderItemsTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <ResponsiveTable summaryColumns={[0, 3]}>
                <Table size="small" sx={{ minWidth: 620 }}>
                  <TableHead>
                    <TableRow>
                      <SortableTableCell {...itemSortProps('producto')}>{tw('itemProduct')}</SortableTableCell>
                      <SortableTableCell {...itemSortProps('variante')}>{tw('itemVariant')}</SortableTableCell>
                      <SortableTableCell align="right" {...itemSortProps('precioUnitario')}>{tw('itemUnitPrice')}</SortableTableCell>
                      <SortableTableCell align="right" {...itemSortProps('cantidad')}>{tw('itemQuantity')}</SortableTableCell>
                      <SortableTableCell align="right" {...itemSortProps('subtotal')}>{tw('itemSubtotal')}</SortableTableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {sortedItems.map((item) => (
                      <TableRow key={item.pedidoPublicoItemId}>
                        <TableCell>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {item.nombreProducto}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            /{item.slugProducto}
                            {item.loteCafeId ? ` · ${tw('itemLot', { id: item.loteCafeId })}` : ''}
                          </Typography>
                        </TableCell>
                        <TableCell>
                          {item.presentacionGramos} g · {tw(moliendaKey(item.molienda))}
                        </TableCell>
                        <TableCell align="right">{formatCop(locale, item.precioUnitario)}</TableCell>
                        <TableCell align="right">{item.cantidad}</TableCell>
                        <TableCell align="right">{formatCop(locale, item.subtotal)}</TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </ResponsiveTable>
            </CardContent>
          </Card>

          <Card variant="outlined">
            <CardHeader title={tw('clientTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Box
                sx={{
                  display: 'grid',
                  gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' },
                  gap: 1.5,
                }}
              >
                <InfoRow label={tw('clientName')} value={detail.clienteNombre} />
                <InfoRow label={tw('clientEmail')} value={detail.clienteEmail} />
                <InfoRow label={tw('clientPhone')} value={detail.clienteTelefono} />
                <InfoRow label={tw('clientDocument')} value={detail.clienteDocumento} />
                <InfoRow label={tw('deliveryMethod')} value={tw(metodoEntregaKey(detail.metodoEntrega))} />
                <InfoRow label={tw('paymentMethod')} value={tw(metodoPagoKey(detail.metodoPago))} />
                {detail.metodoEntrega === 'Envio' ? (
                  <>
                    <InfoRow label={tw('deliveryAddress')} value={detail.direccionEntrega} />
                    <InfoRow label={tw('city')} value={detail.ciudad} />
                    <InfoRow label={tw('department')} value={detail.departamento} />
                    <InfoRow label={tw('postalCode')} value={detail.codigoPostal} />
                  </>
                ) : null}
                <InfoRow label={tw('clientNotes')} value={detail.notas} />
                <InfoRow
                  label={tw('habeasDataLabel')}
                  value={detail.aceptaHabeasData ? tw('habeasDataAccepted') : tw('habeasDataNotAccepted')}
                />
              </Box>
              {detail.utmSource || detail.utmMedium || detail.utmCampaign ? (
                <Box sx={{ mt: 2 }}>
                  <Typography variant="caption" color="text.secondary">
                    {tw('utmTitle')}:{' '}
                    {[
                      detail.utmSource ? `${tw('utmSource')}: ${detail.utmSource}` : null,
                      detail.utmMedium ? `${tw('utmMedium')}: ${detail.utmMedium}` : null,
                      detail.utmCampaign ? `${tw('utmCampaign')}: ${detail.utmCampaign}` : null,
                    ]
                      .filter(Boolean)
                      .join(' · ')}
                  </Typography>
                </Box>
              ) : null}
            </CardContent>
          </Card>
        </Stack>

        <Stack spacing={2}>
          <Card variant="outlined">
            <CardHeader title={tw('totalsTitle')} />
            <CardContent sx={{ pt: 0 }}>
              <Stack spacing={1}>
                <Stack direction="row" justifyContent="space-between">
                  <Typography variant="body2">{tw('subtotal')}</Typography>
                  <Typography variant="body2">{formatCop(locale, detail.subtotal)}</Typography>
                </Stack>
                <Stack direction="row" justifyContent="space-between">
                  <Typography variant="body2">{tw('shipping')}</Typography>
                  <Typography variant="body2">{formatCop(locale, detail.envio)}</Typography>
                </Stack>
                <Divider />
                <Stack direction="row" justifyContent="space-between">
                  <Typography variant="subtitle2">{tw('total')}</Typography>
                  <Typography variant="subtitle2">{formatCop(locale, detail.total)}</Typography>
                </Stack>
              </Stack>
            </CardContent>
          </Card>

          <Box sx={{ '@media print': { display: 'none' } }}>
            <Stack spacing={2}>
              {!canEdit ? <Alert severity="info">{tw('readOnlyNotice')}</Alert> : null}

              {canEdit ? (
                <>
                  <Card variant="outlined">
                    <CardHeader title={tw('stateActionsTitle')} />
                    <CardContent sx={{ pt: 0 }}>
                      {transitions.length === 0 ? (
                        <Alert severity="info">{tw('noTransitions')}</Alert>
                      ) : (
                        <Stack spacing={1.5}>
                          <TextField
                            select
                            size="small"
                            label={tw('changeStateLabel')}
                            value={transitionTarget}
                            onChange={(event) => setTransitionTarget(event.target.value)}
                          >
                            {transitions.map((item) => (
                              <MenuItem key={item} value={item}>
                                {tw(estadoPedidoKey(item))}
                              </MenuItem>
                            ))}
                          </TextField>
                          <TextField
                            size="small"
                            label={tw('transitionNoteLabel')}
                            value={transitionNote}
                            onChange={(event) => setTransitionNote(event.target.value)}
                            multiline
                            minRows={2}
                            inputProps={{ maxLength: 1000 }}
                          />
                          <Button
                            variant="contained"
                            onClick={() => void applyTransition()}
                            disabled={!transitionTarget || busyAction != null}
                          >
                            {busyAction === 'state' ? tw('saving') : tw('applyState')}
                          </Button>
                        </Stack>
                      )}
                    </CardContent>
                  </Card>

                  <Card variant="outlined">
                    <CardHeader title={tw('paymentActionsTitle')} />
                    <CardContent sx={{ pt: 0 }}>
                      <Stack spacing={1.5}>
                        <TextField
                          size="small"
                          label={tw('paymentNoteLabel')}
                          value={paymentNote}
                          onChange={(event) => setPaymentNote(event.target.value)}
                          multiline
                          minRows={2}
                          inputProps={{ maxLength: 1000 }}
                        />
                        {detail.estadoPago !== 'Pagado' ? (
                          <Button
                            variant="contained"
                            color="success"
                            onClick={() => void applyPayment('Pagado')}
                            disabled={busyAction != null}
                          >
                            {busyAction === 'payment' ? tw('saving') : tw('markAsPaid')}
                          </Button>
                        ) : null}
                        <TextField
                          select
                          size="small"
                          label={tw('changePaymentLabel')}
                          value={paymentTarget}
                          onChange={(event) => setPaymentTarget(event.target.value)}
                        >
                          {paymentOptions.map((item) => (
                            <MenuItem key={item} value={item}>
                              {tw(estadoPagoKey(item))}
                            </MenuItem>
                          ))}
                        </TextField>
                        <Button
                          variant="outlined"
                          onClick={() => void applyPayment()}
                          disabled={!paymentTarget || busyAction != null}
                        >
                          {tw('applyPayment')}
                        </Button>
                      </Stack>
                    </CardContent>
                  </Card>

                  <Card variant="outlined">
                    <CardHeader title={tw('internalNoteTitle')} />
                    <CardContent sx={{ pt: 0 }}>
                      <Stack spacing={1.5}>
                        <TextField
                          size="small"
                          label={tw('internalNoteLabel')}
                          value={internalNote}
                          onChange={(event) => setInternalNote(event.target.value)}
                          multiline
                          minRows={3}
                          inputProps={{ maxLength: 1000 }}
                        />
                        <Button
                          variant="outlined"
                          onClick={() => void submitInternalNote()}
                          disabled={busyAction != null}
                        >
                          {busyAction === 'note' ? tw('saving') : tw('addNote')}
                        </Button>
                      </Stack>
                    </CardContent>
                  </Card>

                  <Card variant="outlined">
                    <CardHeader title={tw('convertToSaleTitle')} />
                    <CardContent sx={{ pt: 0 }}>
                      {detail.ventaId ? (
                        <Alert severity="success">
                          {tw('saleAlreadyLinked', { id: detail.ventaId })}
                        </Alert>
                      ) : canConvertOrderToSale(detail) ? (
                        <Stack spacing={1.5}>
                          <Alert severity="info">{tw('convertToSaleHelp')}</Alert>
                          <TextField
                            size="small"
                            type="number"
                            label={tw('saleIdLabel')}
                            value={saleIdInput}
                            onChange={(event) => setSaleIdInput(event.target.value)}
                            inputProps={{ min: 1, step: 1 }}
                          />
                          <Button
                            variant="contained"
                            color="secondary"
                            onClick={openConvertDialog}
                            disabled={busyAction != null}
                          >
                            {tw('convertToSaleAction')}
                          </Button>
                        </Stack>
                      ) : (
                        <Alert severity="warning">{tw('cannotConvertCancelled')}</Alert>
                      )}
                    </CardContent>
                  </Card>
                </>
              ) : null}
            </Stack>
          </Box>
        </Stack>
      </Box>

      <Card variant="outlined">
        <CardHeader title={tw('timelineTitle')} />
        <CardContent sx={{ pt: 0 }}>
          {sortedEvents.length === 0 ? (
            <Alert severity="info">{tw('timelineEmpty')}</Alert>
          ) : (
            <Stack spacing={1.5} divider={<Divider flexItem />}>
              {sortedEvents.map((event) => {
                const detailText = eventDetail(event, tw);
                const userLabel = eventUserLabel(event);
                return (
                  <Box key={event.pedidoPublicoEventoId}>
                    <Stack
                      direction={{ xs: 'column', sm: 'row' }}
                      justifyContent="space-between"
                      spacing={0.5}
                    >
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>
                        {tw(eventoPedidoKey(event.tipoEvento))}
                      </Typography>
                      <Typography variant="caption" color="text.secondary">
                        {formatWebDateTime(locale, event.fechaEvento)}
                      </Typography>
                    </Stack>
                    {detailText ? (
                      <Typography variant="body2" color="text.secondary">
                        {detailText}
                      </Typography>
                    ) : null}
                    {event.nota ? (
                      <Typography variant="body2" sx={{ mt: 0.5 }}>
                        {event.nota}
                      </Typography>
                    ) : null}
                    {userLabel ? (
                      <Typography variant="caption" color="text.secondary">
                        {userLabel}
                      </Typography>
                    ) : null}
                  </Box>
                );
              })}
            </Stack>
          )}
        </CardContent>
      </Card>

      <Dialog
        open={convertDialogOpen}
        onClose={() => (busyAction === 'convert' ? undefined : setConvertDialogOpen(false))}
        fullWidth
        maxWidth="xs"
      >
        <DialogTitle>{tw('convertToSaleConfirmTitle')}</DialogTitle>
        <DialogContent>
          <Stack spacing={1.5} sx={{ pt: 1 }}>
            {convertError ? <Alert severity="error">{convertError}</Alert> : null}
            <Typography variant="body2">
              {tw('convertToSaleConfirmBody', {
                code: detail.codigoPublico,
                id: saleIdInput,
              })}
            </Typography>
            <Alert severity="warning">{tw('convertToSaleNoStockNote')}</Alert>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button
            onClick={() => setConvertDialogOpen(false)}
            disabled={busyAction === 'convert'}
          >
            {tc('cancel')}
          </Button>
          <Button
            variant="contained"
            color="secondary"
            onClick={() => void confirmConvert()}
            disabled={busyAction === 'convert'}
          >
            {tw('convertToSaleAction')}
          </Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}

function InfoRow({ label, value }: { label: string; value?: string | null }) {
  return (
    <Box>
      <Typography variant="caption" color="text.secondary" display="block">
        {label}
      </Typography>
      <Typography variant="body2">{value && value.trim() ? value : '—'}</Typography>
    </Box>
  );
}
