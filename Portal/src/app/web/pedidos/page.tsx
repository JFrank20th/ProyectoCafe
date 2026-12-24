'use client';

import { useEffect, useMemo, useState } from 'react';

import Link from 'next/link';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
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
import { webPedidoPath } from '@/lib/routes';
import { listAdminOrders, resolveWebError } from '@/lib/web/api';
import { formatCop } from '@/lib/web/content';
import {
  EMPTY_ORDER_FILTERS,
  buildOrderQuery,
  estadoPagoColor,
  estadoPagoKey,
  estadoPedidoColor,
  estadoPedidoKey,
  formatWebDateTime,
  hasActiveOrderFilters,
  sumOrdersTotal,
  type OrderFilters,
} from '@/lib/web/orders';
import type { PagedResult, AdminOrderSummaryDto } from '@/lib/web/types';
import { ESTADOS_PAGO, ESTADOS_PEDIDO } from '@/lib/web/types';

const PAGE_SIZE = 25;

const EMPTY_PAGE: PagedResult<AdminOrderSummaryDto> = {
  items: [],
  page: 1,
  pageSize: PAGE_SIZE,
  total: 0,
  totalPages: 0,
};

export default function WebPedidosPage() {
  const tw = useTranslations('web');
  const nav = useTranslations('navigation');
  const locale = useLocale();
  const { has } = useAuth();

  const canView = has('Web.Pedidos', 'Ver');

  const [draftFilters, setDraftFilters] = useState<OrderFilters>({ ...EMPTY_ORDER_FILTERS });
  const [appliedFilters, setAppliedFilters] = useState<OrderFilters>({ ...EMPTY_ORDER_FILTERS });
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<PagedResult<AdminOrderSummaryDto>>(EMPTY_PAGE);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);

  const errorMessages = useMemo(
    () => ({
      conflict: tw('conflictError'),
      forbidden: tw('forbiddenError'),
      notFound: tw('notFoundError'),
    }),
    [tw],
  );

  const { sortedRows: sortedOrders, sortProps: orderSortProps } = useTableSort(
    result.items,
    {
      codigo: (order) => order.codigoPublico,
      fecha: (order) => order.creadoEn,
      cliente: (order) => `${order.clienteNombre} ${order.clienteEmail ?? order.clienteTelefono ?? ''}`,
      estado: (order) => order.estado,
      estadoPago: (order) => order.estadoPago,
      total: (order) => order.total,
      venta: (order) => order.ventaId,
    },
  );

  useEffect(() => {
    if (!canView) {
      setResult(EMPTY_PAGE);
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);

    void (async () => {
      try {
        const data = await listAdminOrders(buildOrderQuery(appliedFilters, page, PAGE_SIZE));
        if (!cancelled) setResult(data);
      } catch (loadFailure) {
        if (!cancelled) setError(resolveWebError(loadFailure, tw('loadError'), errorMessages));
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [appliedFilters, canView, errorMessages, page, refreshToken, tw]);

  function applyFilters() {
    setPage(1);
    setAppliedFilters({ ...draftFilters });
  }

  function clearFilters() {
    setDraftFilters({ ...EMPTY_ORDER_FILTERS });
    setAppliedFilters({ ...EMPTY_ORDER_FILTERS });
    setPage(1);
  }

  function refresh() {
    invalidateApiCache();
    setRefreshToken((value) => value + 1);
  }

  if (!canView) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('pedidosWeb')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tw('noPermission')}
        </Typography>
      </Stack>
    );
  }

  const pageTotal = sumOrdersTotal(result.items);

  return (
    <Stack spacing={2}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        alignItems={{ xs: 'flex-start', sm: 'center' }}
        justifyContent="space-between"
        spacing={2}
      >
        <Box>
          <Typography variant="h4">{nav('pedidosWeb')}</Typography>
          <Typography variant="body2" color="text.secondary">
            {tw('subtitleOrders')}
          </Typography>
        </Box>
        <Button variant="outlined" onClick={refresh} disabled={loading}>
          {tw('refresh')}
        </Button>
      </Stack>

      {error ? <Alert severity="error">{error}</Alert> : null}

      <Card variant="outlined">
        <CardContent>
          <Stack spacing={2}>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems={{ md: 'center' }}>
              <TextField
                select
                size="small"
                label={tw('filterStatus')}
                value={draftFilters.estado}
                onChange={(event) =>
                  setDraftFilters((current) => ({
                    ...current,
                    estado: event.target.value as OrderFilters['estado'],
                  }))
                }
                sx={{ minWidth: { xs: '100%', md: 190 } }}
              >
                <MenuItem value="all">{tw('allStatuses')}</MenuItem>
                {ESTADOS_PEDIDO.map((item) => (
                  <MenuItem key={item} value={item}>
                    {tw(estadoPedidoKey(item))}
                  </MenuItem>
                ))}
              </TextField>
              <TextField
                select
                size="small"
                label={tw('filterPaymentStatus')}
                value={draftFilters.estadoPago}
                onChange={(event) =>
                  setDraftFilters((current) => ({
                    ...current,
                    estadoPago: event.target.value as OrderFilters['estadoPago'],
                  }))
                }
                sx={{ minWidth: { xs: '100%', md: 190 } }}
              >
                <MenuItem value="all">{tw('allPaymentStatuses')}</MenuItem>
                {ESTADOS_PAGO.map((item) => (
                  <MenuItem key={item} value={item}>
                    {tw(estadoPagoKey(item))}
                  </MenuItem>
                ))}
              </TextField>
              <TextField
                size="small"
                type="date"
                label={tw('dateFrom')}
                value={draftFilters.fechaDesde}
                onChange={(event) =>
                  setDraftFilters((current) => ({ ...current, fechaDesde: event.target.value }))
                }
                InputLabelProps={{ shrink: true }}
                sx={{ minWidth: { xs: '100%', md: 170 } }}
              />
              <TextField
                size="small"
                type="date"
                label={tw('dateTo')}
                value={draftFilters.fechaHasta}
                onChange={(event) =>
                  setDraftFilters((current) => ({ ...current, fechaHasta: event.target.value }))
                }
                InputLabelProps={{ shrink: true }}
                sx={{ minWidth: { xs: '100%', md: 170 } }}
              />
            </Stack>
            <Stack direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems={{ md: 'center' }}>
              <TextField
                size="small"
                label={tw('searchOrderCode')}
                value={draftFilters.codigo}
                onChange={(event) =>
                  setDraftFilters((current) => ({ ...current, codigo: event.target.value }))
                }
                sx={{ flex: 1, minWidth: { xs: '100%', md: 260 } }}
              />
              <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                <Button variant="contained" onClick={applyFilters} disabled={loading}>
                  {tw('applyFilters')}
                </Button>
                <Button
                  variant="text"
                  onClick={clearFilters}
                  disabled={!hasActiveOrderFilters(draftFilters) && !hasActiveOrderFilters(appliedFilters)}
                >
                  {tw('clearFilters')}
                </Button>
              </Stack>
            </Stack>
          </Stack>
        </CardContent>
      </Card>

      <Card variant="outlined">
        <CardHeader
          title={tw('ordersTitle')}
          subheader={tw('resultsCount', { count: result.total })}
        />
        <CardContent sx={{ pt: 0 }}>
          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tw('loading')}
            </Typography>
          ) : result.items.length === 0 ? (
            <Alert severity="info">
              {result.total === 0 && !hasActiveOrderFilters(appliedFilters)
                ? tw('noOrders')
                : tw('noFilteredOrders')}
            </Alert>
          ) : (
            <>
              <ResponsiveTable summaryColumns={[0, 2, 3]}>
                <Table size="small" sx={{ minWidth: 980 }}>
                  <TableHead>
                    <TableRow>
                      <SortableTableCell {...orderSortProps('codigo')}>{tw('orderCodeColumn')}</SortableTableCell>
                      <SortableTableCell {...orderSortProps('fecha')}>{tw('dateColumnOrder')}</SortableTableCell>
                      <SortableTableCell {...orderSortProps('cliente')}>{tw('customerColumn')}</SortableTableCell>
                      <SortableTableCell {...orderSortProps('estado')}>{tw('statusColumn')}</SortableTableCell>
                      <SortableTableCell {...orderSortProps('estadoPago')}>{tw('paymentColumn')}</SortableTableCell>
                      <SortableTableCell align="right" {...orderSortProps('total')}>{tw('totalColumn')}</SortableTableCell>
                      <SortableTableCell {...orderSortProps('venta')}>{tw('saleColumn')}</SortableTableCell>
                      <TableCell align="right">{tw('actionsColumn')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {sortedOrders.map((order) => (
                      <TableRow key={order.pedidoPublicoId} hover>
                        <TableCell>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {order.codigoPublico}
                          </Typography>
                        </TableCell>
                        <TableCell>{formatWebDateTime(locale, order.creadoEn)}</TableCell>
                        <TableCell>
                          <Typography variant="body2">{order.clienteNombre}</Typography>
                          <Typography variant="caption" color="text.secondary">
                            {order.clienteEmail || order.clienteTelefono}
                          </Typography>
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={estadoPedidoColor(order.estado)}
                            label={tw(estadoPedidoKey(order.estado))}
                          />
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={estadoPagoColor(order.estadoPago)}
                            label={tw(estadoPagoKey(order.estadoPago))}
                          />
                        </TableCell>
                        <TableCell align="right">{formatCop(locale, order.total)}</TableCell>
                        <TableCell>
                          {order.ventaId ? (
                            <Chip
                              size="small"
                              variant="outlined"
                              label={tw('saleLinked', { id: order.ventaId })}
                            />
                          ) : (
                            <Typography variant="caption" color="text.secondary">
                              {tw('saleNotLinked')}
                            </Typography>
                          )}
                        </TableCell>
                        <TableCell align="right">
                          <Button
                            component={Link}
                            href={webPedidoPath(order.pedidoPublicoId)}
                            size="small"
                            variant="outlined"
                          >
                            {tw('viewDetail')}
                          </Button>
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </ResponsiveTable>
              <Stack
                direction={{ xs: 'column', sm: 'row' }}
                justifyContent="space-between"
                alignItems={{ xs: 'flex-start', sm: 'center' }}
                spacing={1}
                sx={{ mt: 2 }}
              >
                <Typography variant="body2" color="text.secondary">
                  {tw('pageTotal', { total: formatCop(locale, pageTotal) })}
                </Typography>
                <Stack direction="row" spacing={1} alignItems="center">
                  <Button
                    size="small"
                    variant="outlined"
                    onClick={() => setPage((value) => Math.max(1, value - 1))}
                    disabled={page <= 1 || loading}
                  >
                    {tw('previousPage')}
                  </Button>
                  <Typography variant="body2">
                    {tw('pageIndicator', {
                      page: result.page,
                      totalPages: Math.max(1, result.totalPages),
                    })}
                  </Typography>
                  <Button
                    size="small"
                    variant="outlined"
                    onClick={() => setPage((value) => value + 1)}
                    disabled={page >= Math.max(1, result.totalPages) || loading}
                  >
                    {tw('nextPage')}
                  </Button>
                </Stack>
              </Stack>
            </>
          )}
        </CardContent>
      </Card>
    </Stack>
  );
}
