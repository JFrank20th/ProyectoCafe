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

import { IconCalendarEvent, IconCircleCheck } from '@tabler/icons-react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatDate, formatInteger } from '@/lib/dashboard/format';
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

  const { sortedRows: sortedRows, sortProps: rowSortProps } = useTableSort(rows, {
    codigo: (row) => row.codigo,
    vencimiento: (row) => row.fechaVencimiento,
    dias: (row) => row.dias,
    paquetes: (row) => row.paquetes,
    estado: (row) => row.estado,
  });

  return (
    <SectionCard
      title={t('expiringTitle')}
      subtitle={t('expiringSubtitle')}
      icon={<IconCalendarEvent size={20} />}
      iconColor="error.main"
      tooltip={t('expiringTooltip')}
      tooltipLabel={t('formulaLabel')}
      minHeight={220}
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
          direction="row"
          spacing={1.25}
          alignItems="center"
          justifyContent="center"
          sx={{
            flex: 1,
            minHeight: 110,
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
          <Box aria-hidden="true" sx={{ display: 'flex', color: 'success.main', flex: '0 0 auto' }}>
            <IconCircleCheck size={24} />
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
            <Table size="small" aria-label={t('expiringTableAria')} sx={{ minWidth: 520 }}>
              <TableHead>
                <TableRow>
                  <SortableTableCell scope="col" {...rowSortProps('codigo')}>{t('lotCodeColumn')}</SortableTableCell>
                  <SortableTableCell scope="col" {...rowSortProps('vencimiento')}>{t('expirationDateColumn')}</SortableTableCell>
                  <SortableTableCell scope="col" {...rowSortProps('dias')}>{t('daysRemainingColumn')}</SortableTableCell>
                  <SortableTableCell scope="col" align="right" {...rowSortProps('paquetes')}>
                    {t('packages')}
                  </SortableTableCell>
                  <SortableTableCell scope="col" {...rowSortProps('estado')}>{t('stateColumn')}</SortableTableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {sortedRows.map((row) => {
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
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600, whiteSpace: 'nowrap' }}>
                          {row.codigo}
                        </Typography>
                        <Typography
                          variant="caption"
                          color="text.secondary"
                          sx={{ display: 'block', whiteSpace: 'nowrap' }}
                        >
                          {t('productionDateColumn')}: {formatDate(locale, row.fechaProduccion)}
                        </Typography>
                      </TableCell>
                      <TableCell sx={{ whiteSpace: 'nowrap' }}>
                        {formatDate(locale, row.fechaVencimiento)}
                      </TableCell>
                      <TableCell>
                        <Typography
                          variant="body2"
                          color={row.dias < 0 ? 'error.main' : 'text.secondary'}
                          sx={{ fontWeight: row.dias < 0 ? 600 : 400 }}
                        >
                          {daysText}
                        </Typography>
                      </TableCell>
                      <TableCell align="right">
                        <Typography
                          variant="body2"
                          sx={{ fontWeight: 700, fontVariantNumeric: 'tabular-nums' }}
                        >
                          {formatInteger(locale, row.paquetes)}
                        </Typography>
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
