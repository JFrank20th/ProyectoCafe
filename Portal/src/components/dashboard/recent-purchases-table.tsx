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

import { IconTruckDelivery } from '@tabler/icons-react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  estadoInventarioColor,
  estadoInventarioKey,
  type EstadoInventarioCompraCafe,
} from '@/lib/compras/cafe';
import { formatCop, formatDate, formatKg } from '@/lib/dashboard/format';
import type { CompraRecienteDashboard } from '@/lib/dashboard/types';
import { COMPRAS_CAFE_ROUTE } from '@/lib/routes';

import { SectionCard } from './section-card';

export type RecentPurchasesTableProps = {
  rows: readonly CompraRecienteDashboard[];
};

export function RecentPurchasesTable({ rows }: RecentPurchasesTableProps) {
  const t = useTranslations('dashboard');
  const tc = useTranslations('compras');
  const locale = useLocale();

  const { sortedRows, sortProps: rowSortProps } = useTableSort(rows, {
    numero: (row) => row.numero,
    fecha: (row) => row.fecha,
    caficultor: (row) => row.caficultor,
    kg: (row) => row.kg,
    total: (row) => row.total,
    estado: (row) => row.estado,
  });

  return (
    <SectionCard
      title={t('recentPurchasesTitle')}
      subtitle={t('recentPurchasesSubtitle')}
      icon={<IconTruckDelivery size={20} />}
      iconColor="accent.main"
      minHeight={240}
      action={
        <Link href={COMPRAS_CAFE_ROUTE} style={{ textDecoration: 'none' }}>
          <Button size="small" variant="outlined" aria-label={t('recentPurchasesViewAllAria')}>
            {t('recentPurchasesViewAll')}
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
            <IconTruckDelivery size={32} />
          </Box>
          <Typography variant="body2">{t('noRecentPurchases')}</Typography>
        </Stack>
      ) : (
        <TableContainer
          tabIndex={0}
          role="region"
          aria-label={t('recentPurchasesTableAria')}
          sx={{ overflowX: 'auto', minWidth: 0 }}
        >
          <Table size="small" aria-label={t('recentPurchasesTableAria')} sx={{ minWidth: 680 }}>
            <TableHead>
              <TableRow>
                <SortableTableCell scope="col" {...rowSortProps('numero')}>{t('purchaseNumberColumn')}</SortableTableCell>
                <SortableTableCell scope="col" {...rowSortProps('fecha')}>{t('dateColumn')}</SortableTableCell>
                <SortableTableCell scope="col" {...rowSortProps('caficultor')}>{t('farmerColumn')}</SortableTableCell>
                <SortableTableCell scope="col" align="right" {...rowSortProps('kg')}>
                  {t('kgColumn')}
                </SortableTableCell>
                <SortableTableCell scope="col" align="right" {...rowSortProps('total')}>
                  {t('totalColumn')}
                </SortableTableCell>
                <SortableTableCell scope="col" {...rowSortProps('estado')}>{t('stateColumn')}</SortableTableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sortedRows.map((row) => (
                <TableRow key={row.compraId} hover>
                  <TableCell>#{row.numero}</TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>{formatDate(locale, row.fecha)}</TableCell>
                  <TableCell sx={{ maxWidth: 180, overflowWrap: 'anywhere' }}>
                    {row.caficultor}
                  </TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                    {formatKg(locale, row.kg)}
                  </TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                    {formatCop(locale, row.total)}
                  </TableCell>
                  <TableCell>
                    <Chip
                      size="small"
                      color={estadoInventarioColor(row.estado as EstadoInventarioCompraCafe)}
                      label={tc(estadoInventarioKey(row.estado as EstadoInventarioCompraCafe))}
                    />
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </SectionCard>
  );
}
