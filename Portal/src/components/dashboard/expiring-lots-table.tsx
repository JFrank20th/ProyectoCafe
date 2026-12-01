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

import { IconCalendarEvent } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatDate, formatInteger, formatKg } from '@/lib/dashboard/format';
import type { LoteVencimientoDashboard } from '@/lib/dashboard/types';
import {
  estadoLoteColor,
  estadoLoteKey,
  type EstadoLoteCafe,
} from '@/lib/inventario/cafe';
import { INVENTARIO_CAFE_ROUTE } from '@/lib/routes';

import { SectionCard } from './section-card';

export type ExpiringLotsTableProps = {
  vencidos: readonly LoteVencimientoDashboard[];
  porVencer: readonly LoteVencimientoDashboard[];
};

/** Máximo de filas del Dashboard; el módulo muestra el listado completo. */
const MAX_EXPIRING_ROWS = 8;

export function ExpiringLotsTable({ vencidos, porVencer }: ExpiringLotsTableProps) {
  const t = useTranslations('dashboard');
  const ti = useTranslations('inventory');
  const locale = useLocale();

  const rows = [...vencidos, ...porVencer].slice(0, MAX_EXPIRING_ROWS);
  const total = vencidos.length + porVencer.length;

  return (
    <SectionCard
      title={t('expiringTitle')}
      subtitle={t('expiringSubtitle')}
      icon={<IconCalendarEvent size={20} />}
      iconColor="error.main"
      tooltip={t('expiringTooltip')}
      tooltipLabel={t('formulaLabel')}
      minHeight={280}
      action={
        <Link href={INVENTARIO_CAFE_ROUTE} style={{ textDecoration: 'none' }}>
          <Button size="small" variant="outlined" aria-label={t('expiringViewAllAria')}>
            {t('expiringViewAll')}
          </Button>
        </Link>
      }
    >
      {rows.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 170, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconCalendarEvent size={32} />
          </Box>
          <Typography variant="body2">{t('noExpiringLots')}</Typography>
        </Stack>
      ) : (
        <>
          <TableContainer
            tabIndex={0}
            role="region"
            aria-label={t('expiringTableAria')}
            sx={{ overflowX: 'auto', minWidth: 0 }}
          >
            <Table size="small" aria-label={t('expiringTableAria')} sx={{ minWidth: 760 }}>
              <TableHead>
                <TableRow>
                  <TableCell scope="col">{t('lotCodeColumn')}</TableCell>
                  <TableCell scope="col">{t('productionDateColumn')}</TableCell>
                  <TableCell scope="col">{t('expirationDateColumn')}</TableCell>
                  <TableCell scope="col">{t('daysRemainingColumn')}</TableCell>
                  <TableCell scope="col" align="right">
                    {t('packages')}
                  </TableCell>
                  <TableCell scope="col" align="right">
                    {t('kgColumn')}
                  </TableCell>
                  <TableCell scope="col">{t('stateColumn')}</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {rows.map((row) => {
                  const daysText =
                    row.dias < 0
                      ? Math.abs(row.dias) === 1
                        ? t('expiredDaysAgoOne')
                        : t('expiredDaysAgo', {
                            days: formatInteger(locale, Math.abs(row.dias)),
                          })
                      : row.dias === 0
                        ? t('expiresToday')
                        : row.dias === 1
                          ? t('daysLeftOne')
                          : t('daysLeft', { days: formatInteger(locale, row.dias) });

                  return (
                    <TableRow key={row.loteId} hover>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>{row.codigo}</TableCell>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>
                        {formatDate(locale, row.fechaProduccion)}
                      </TableCell>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>
                        {formatDate(locale, row.fechaVencimiento)}
                      </TableCell>
                      <TableCell sx={{ minWidth: 150 }}>
                        <Typography
                          variant="body2"
                          color={row.dias < 0 ? 'error.main' : 'text.secondary'}
                        >
                          {daysText}
                        </Typography>
                      </TableCell>
                      <TableCell align="right">{formatInteger(locale, row.paquetes)}</TableCell>
                      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                        {formatKg(locale, row.kg)}
                      </TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          color={estadoLoteColor(row.estado as EstadoLoteCafe)}
                          label={ti(estadoLoteKey(row.estado as EstadoLoteCafe))}
                        />
                      </TableCell>
                    </TableRow>
                  );
                })}
              </TableBody>
            </Table>
          </TableContainer>

          {total > rows.length ? (
            <Typography variant="caption" color="text.secondary" sx={{ mt: 1 }}>
              {t('expiringShowingFirst', {
                shown: formatInteger(locale, rows.length),
                total: formatInteger(locale, total),
              })}
            </Typography>
          ) : null}
        </>
      )}
    </SectionCard>
  );
}
