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

import { IconArrowsExchange } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatDate, formatInteger } from '@/lib/dashboard/format';
import type { MovimientoRecienteDashboard } from '@/lib/dashboard/types';
import {
  tipoMovimientoColor,
  tipoMovimientoKey,
  type TipoMovimientoLoteCafe,
} from '@/lib/inventario/cafe';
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
      minHeight={200}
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
          direction="row"
          spacing={1.25}
          alignItems="center"
          justifyContent="center"
          sx={{
            flex: 1,
            minHeight: 100,
            px: 2,
            py: 2,
            border: 1,
            borderColor: 'divider',
            borderRadius: 2,
            bgcolor: 'background.default',
            color: 'text.secondary',
            textAlign: 'left',
          }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex', color: 'text.secondary', flex: '0 0 auto' }}>
            <IconArrowsExchange size={24} />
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
          <Table size="small" aria-label={t('recentMovementsTableAria')} sx={{ minWidth: 680 }}>
            <TableHead>
              <TableRow>
                <TableCell scope="col">{t('dateColumn')}</TableCell>
                <TableCell scope="col">{t('lotCodeColumn')}</TableCell>
                <TableCell scope="col">{t('presentationColumn')}</TableCell>
                <TableCell scope="col">{t('movementTypeColumn')}</TableCell>
                <TableCell scope="col" align="right">
                  {t('movementPackagesColumn')}
                </TableCell>
                <TableCell scope="col">{t('referenceColumn')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.map((row, index) => {
                const tipo = row.tipoMovimiento as TipoMovimientoLoteCafe;
                const esEntrada = tipo === 1 || tipo === 3;
                const packagesText = `${esEntrada ? '+' : '−'}${formatInteger(
                  locale,
                  row.paquetes,
                )}`;

                return (
                  <TableRow key={`${row.fecha}-${row.lote}-${index}`} hover>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>
                      {formatDate(locale, row.fecha, { dateStyle: 'short', timeStyle: 'short' })}
                    </TableCell>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>
                        {row.lote}
                      </Typography>
                    </TableCell>
                    <TableCell sx={{ maxWidth: 200 }}>
                      <Typography variant="body2">{row.presentacion}</Typography>
                      {row.tipoCafe ? (
                        <Typography
                          variant="caption"
                          color="text.secondary"
                          sx={{ display: 'block', overflowWrap: 'anywhere' }}
                        >
                          {row.tipoCafe}
                        </Typography>
                      ) : null}
                    </TableCell>
                    <TableCell sx={{ whiteSpace: 'nowrap' }}>
                      <Chip
                        size="small"
                        color={tipoMovimientoColor(tipo)}
                        label={ti(tipoMovimientoKey(tipo))}
                      />
                    </TableCell>
                    <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                      <Typography
                        component="span"
                        variant="body2"
                        sx={{
                          fontWeight: 700,
                          fontVariantNumeric: 'tabular-nums',
                          color: esEntrada ? 'success.main' : 'error.main',
                        }}
                      >
                        {packagesText}
                      </Typography>
                    </TableCell>
                    <TableCell sx={{ maxWidth: 160, overflowWrap: 'anywhere' }}>
                      {row.referencia ?? '—'}
                    </TableCell>
                  </TableRow>
                );
              })}
            </TableBody>
          </Table>
        </TableContainer>
      )}
    </SectionCard>
  );
}
