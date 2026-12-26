'use client';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { IconReceipt } from '@tabler/icons-react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatCop, formatDate } from '@/lib/dashboard/format';
import { VENTAS_ROUTE } from '@/lib/routes';
import type { VentaRecienteDashboard } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type RecentSalesTableProps = {
  rows: readonly VentaRecienteDashboard[];
};

function paymentLabelKey(estado: number): string {
  if (estado === 2) return 'paymentPartial';
  if (estado === 3) return 'paymentPaid';
  return 'paymentPending';
}

function paymentChipColor(
  estado: number,
): 'warning' | 'info' | 'success' | 'default' {
  if (estado === 1) return 'warning';
  if (estado === 2) return 'info';
  if (estado === 3) return 'success';
  return 'default';
}

function deliveryLabelKey(estado: number): string {
  if (estado === 3) return 'deliveryReady';
  if (estado === 4) return 'deliveryDelivered';
  return 'deliveryPendingPreparation';
}

export function RecentSalesTable({ rows }: RecentSalesTableProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  const { sortedRows, sortProps: rowSortProps } = useTableSort(rows, {
    numero: (row) => row.numero,
    fecha: (row) => row.fecha,
    cliente: (row) => row.cliente,
    total: (row) => row.total,
    estadoPago: (row) => row.estadoPago,
    estadoEntrega: (row) => row.estadoEntrega,
  });

  return (
    <SectionCard
      title={t('recentSalesTitle')}
      subtitle={t('recentSalesSubtitle')}
      icon={<IconReceipt size={20} />}
      iconColor="primary.main"
      minHeight={240}
      action={
        <Link href={VENTAS_ROUTE} style={{ textDecoration: 'none' }}>
          <Button size="small" variant="outlined" aria-label={t('recentSalesViewAllAria')}>
            {t('recentSalesViewAll')}
          </Button>
        </Link>
      }
    >
      {rows.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 160, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconReceipt size={32} />
          </Box>
          <Typography variant="body2">{t('noRecentSales')}</Typography>
        </Stack>
      ) : (
        <TableContainer
          tabIndex={0}
          role="region"
          aria-label={t('recentSalesTableAria')}
          sx={{ overflowX: 'auto', minWidth: 0 }}
        >
          <Table size="small" aria-label={t('recentSalesTableAria')} sx={{ minWidth: 720 }}>
            <TableHead>
              <TableRow>
                <SortableTableCell scope="col" {...rowSortProps('numero')}>{t('saleNumberColumn')}</SortableTableCell>
                <SortableTableCell scope="col" {...rowSortProps('fecha')}>{t('dateColumn')}</SortableTableCell>
                <SortableTableCell scope="col" {...rowSortProps('cliente')}>{t('clientColumn')}</SortableTableCell>
                <SortableTableCell scope="col" align="right" {...rowSortProps('total')}>
                  {t('totalColumn')}
                </SortableTableCell>
                <SortableTableCell scope="col" {...rowSortProps('estadoPago')}>{t('paymentStatusColumn')}</SortableTableCell>
                <SortableTableCell scope="col" {...rowSortProps('estadoEntrega')}>{t('deliveryStatusColumn')}</SortableTableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sortedRows.map((row) => (
                <TableRow key={row.ventaId} hover>
                  <TableCell>
                    <Stack direction="row" spacing={0.75} alignItems="center" useFlexGap flexWrap="wrap">
                      <Box component="span">#{row.numero}</Box>
                      {row.contieneObsequios ? (
                        <Chip
                          size="small"
                          color="warning"
                          variant="outlined"
                          label={t('giftBadge')}
                        />
                      ) : null}
                    </Stack>
                  </TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>{formatDate(locale, row.fecha)}</TableCell>
                  <TableCell sx={{ maxWidth: 180, overflowWrap: 'anywhere' }}>
                    {row.cliente ?? t('sinCliente')}
                  </TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                    {formatCop(locale, row.total)}
                  </TableCell>
                  <TableCell>
                    <Chip
                      size="small"
                      color={paymentChipColor(row.estadoPago)}
                      label={t(paymentLabelKey(row.estadoPago))}
                    />
                  </TableCell>
                  <TableCell>{t(deliveryLabelKey(row.estadoEntrega))}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </SectionCard>
  );
}
