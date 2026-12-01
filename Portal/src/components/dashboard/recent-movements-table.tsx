'use client';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { IconArrowsExchange } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatDate, formatInteger, formatKg } from '@/lib/dashboard/format';
import type { MovimientoRecienteDashboard } from '@/lib/dashboard/types';
import { tipoMovimientoKey, type TipoMovimientoLoteCafe } from '@/lib/inventario/cafe';
import { INVENTARIO_CAFE_ROUTE } from '@/lib/routes';

import { SectionCard } from './section-card';

export type RecentMovementsTableProps = {
  rows: readonly MovimientoRecienteDashboard[];
};

export function RecentMovementsTable({ rows }: RecentMovementsTableProps) {
  const t = useTranslations('dashboard');
  const ti = useTranslations('inventory');
  const locale = useLocale();

  return (
    <SectionCard
      title={t('recentMovementsTitle')}
      subtitle={t('recentMovementsSubtitle')}
      icon={<IconArrowsExchange size={20} />}
      iconColor="info.main"
      minHeight={240}
      action={
        <Link href={INVENTARIO_CAFE_ROUTE} style={{ textDecoration: 'none' }}>
          <Button size="small" variant="outlined" aria-label={t('recentMovementsViewAllAria')}>
            {t('recentMovementsViewAll')}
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
            <IconArrowsExchange size={32} />
          </Box>
          <Typography variant="body2">{t('noRecentMovements')}</Typography>
        </Stack>
      ) : (
        <TableContainer
          tabIndex={0}
          role="region"
          aria-label={t('recentMovementsTableAria')}
          sx={{ overflowX: 'auto', minWidth: 0 }}
        >
          <Table size="small" aria-label={t('recentMovementsTableAria')} sx={{ minWidth: 860 }}>
            <TableHead>
              <TableRow>
                <TableCell scope="col">{t('dateColumn')}</TableCell>
                <TableCell scope="col">{t('lotCodeColumn')}</TableCell>
                <TableCell scope="col">{t('presentationColumn')}</TableCell>
                <TableCell scope="col">{t('movementTypeColumn')}</TableCell>
                <TableCell scope="col" align="right">
                  {t('packages')}
                </TableCell>
                <TableCell scope="col" align="right">
                  {t('kgColumn')}
                </TableCell>
                <TableCell scope="col">{t('referenceColumn')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.map((row, index) => (
                <TableRow key={`${row.fecha}-${row.lote}-${index}`} hover>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>
                    {formatDate(locale, row.fecha, { dateStyle: 'short', timeStyle: 'short' })}
                  </TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>{row.lote}</TableCell>
                  <TableCell sx={{ maxWidth: 200, overflowWrap: 'anywhere' }}>
                    {row.tipoCafe ? `${row.presentacion} · ${row.tipoCafe}` : row.presentacion}
                  </TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>
                    {ti(tipoMovimientoKey(row.tipoMovimiento as TipoMovimientoLoteCafe))}
                  </TableCell>
                  <TableCell align="right">{formatInteger(locale, row.paquetes)}</TableCell>
                  <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                    {formatKg(locale, row.kg)}
                  </TableCell>
                  <TableCell sx={{ maxWidth: 160, overflowWrap: 'anywhere' }}>
                    {row.referencia ?? '—'}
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
