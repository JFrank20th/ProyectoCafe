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

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { estadoCompraColor, estadoCompraKey, type EstadoCompraCafe } from '@/lib/compras/cafe';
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

  return (
    <SectionCard
      title={t('recentPurchasesTitle')}
      subtitle={t('recentPurchasesSubtitle')}
      icon={<IconTruckDelivery size={20} />}
      iconColor="warning.main"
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
                <TableCell scope="col">{t('purchaseNumberColumn')}</TableCell>
                <TableCell scope="col">{t('dateColumn')}</TableCell>
                <TableCell scope="col">{t('farmerColumn')}</TableCell>
                <TableCell scope="col" align="right">
                  {t('kgColumn')}
                </TableCell>
                <TableCell scope="col" align="right">
                  {t('totalColumn')}
                </TableCell>
                <TableCell scope="col">{t('stateColumn')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.map((row) => (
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
                      color={estadoCompraColor(row.estado as EstadoCompraCafe)}
                      label={tc(estadoCompraKey(row.estado as EstadoCompraCafe))}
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
