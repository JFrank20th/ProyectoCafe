'use client';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { IconUsers } from '@tabler/icons-react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { buildTopClientBars } from '@/lib/dashboard/chart-data';
import { formatCop, formatInteger, formatPercent } from '@/lib/dashboard/format';
import type { TopClienteDashboard } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type TopClientsTableProps = {
  rows: readonly TopClienteDashboard[];
};

export function TopClientsTable({ rows }: TopClientsTableProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const bars = buildTopClientBars(rows);

  const { sortedRows: sortedBars, sortProps: barSortProps } = useTableSort(bars, {
    cliente: (row) => (row.clienteId === null ? t('sinCliente') : row.nombre),
    ventas: (row) => row.ventas,
    total: (row) => row.total,
    participacion: (row) => row.relativePercent,
  });

  return (
    <SectionCard
      title={t('topClientsTitle')}
      subtitle={t('topClientsSubtitle')}
      icon={<IconUsers size={20} />}
      iconColor="primary.main"
      minHeight={280}
    >
      {bars.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 180, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconUsers size={32} />
          </Box>
          <Typography variant="body2">{t('noTopClients')}</Typography>
        </Stack>
      ) : (
        <TableContainer
          tabIndex={0}
          role="region"
          aria-label={t('topClientsTitle')}
          sx={{ overflowX: 'auto', minWidth: 0 }}
        >
          <Table size="small" aria-label={t('topClientsTitle')} sx={{ minWidth: 420 }}>
            <TableHead>
              <TableRow>
                <SortableTableCell scope="col" {...barSortProps('cliente')}>{t('clientColumn')}</SortableTableCell>
                <SortableTableCell scope="col" align="right" {...barSortProps('ventas')}>
                  {t('salesColumn')}
                </SortableTableCell>
                <SortableTableCell scope="col" align="right" {...barSortProps('total')}>
                  {t('totalColumn')}
                </SortableTableCell>
                <SortableTableCell scope="col" sx={{ minWidth: 150 }} {...barSortProps('participacion')}>
                  {t('shareColumn')}
                </SortableTableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sortedBars.map((row, index) => {
                const name = row.clienteId === null ? t('sinCliente') : row.nombre;
                const percentLabel = formatPercent(locale, row.relativePercent, 0);

                return (
                  <TableRow key={row.clienteId ?? `sin-cliente-${index}`} hover>
                    <TableCell sx={{ maxWidth: 180, overflowWrap: 'anywhere' }}>{name}</TableCell>
                    <TableCell align="right">{formatInteger(locale, row.ventas)}</TableCell>
                    <TableCell align="right">{formatCop(locale, row.total)}</TableCell>
                    <TableCell>
                      <Stack
                        direction="row"
                        spacing={1}
                        alignItems="center"
                        aria-label={t('relativeShareLabel', { percent: percentLabel })}
                      >
                        <Box
                          aria-hidden="true"
                          sx={{
                            flex: 1,
                            minWidth: 60,
                            height: 8,
                            borderRadius: 1,
                            bgcolor: 'action.hover',
                            overflow: 'hidden',
                          }}
                        >
                          <Box
                            sx={{
                              width: `${row.relativePercent}%`,
                              height: '100%',
                              borderRadius: 1,
                              bgcolor: 'primary.main',
                            }}
                          />
                        </Box>
                        <Typography variant="caption" color="text.secondary" sx={{ flex: '0 0 auto' }}>
                          {percentLabel}
                        </Typography>
                      </Stack>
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
