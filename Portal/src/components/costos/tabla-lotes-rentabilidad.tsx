'use client';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Chip from '@mui/material/Chip';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatCop, formatKg, formatNumber, formatPercent } from '@/lib/costos/format';
import { estadoCosteoColor, estadoCosteoKey } from '@/lib/costos/lote';
import type { RentabilidadLoteResumen } from '@/lib/costos/rentabilidad';
import { costosLotePath } from '@/lib/routes';

export type LoteRentabilidadFila = RentabilidadLoteResumen & {
  variedad?: string | null;
};

type SortKey =
  | 'codigo'
  | 'fecha'
  | 'kg'
  | 'costoKg'
  | 'vendidas'
  | 'obsequiadas'
  | 'valorObsequiado'
  | 'disponibles'
  | 'ingresos'
  | 'utilidad'
  | 'margen'
  | 'estado'
  | 'variedad';

type SortDirection = 'asc' | 'desc';

export type TablaLotesRentabilidadProps = {
  rows: readonly LoteRentabilidadFila[];
  canOpenCostSheet: boolean;
  showVariety?: boolean;
  initialSortKey?: SortKey;
  initialSortDirection?: SortDirection;
};

export function TablaLotesRentabilidad({
  rows,
  canOpenCostSheet,
  showVariety = false,
  initialSortKey = 'utilidad',
  initialSortDirection = 'desc',
}: TablaLotesRentabilidadProps) {
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const locale = useLocale();

  const { sortedRows: sorted, sortProps } = useTableSort(
    rows,
    {
      codigo: (row) => row.codigoLote,
      fecha: (row) => row.fechaProduccion,
      kg: (row) => row.kgProducidos,
      costoKg: (row) => row.costoPorKg,
      vendidas: (row) => row.unidadesVendidas,
      obsequiadas: (row) => row.unidadesObsequiadas ?? 0,
      valorObsequiado: (row) => row.valorListaObsequiado ?? 0,
      disponibles: (row) => row.unidadesDisponibles,
      ingresos: (row) => row.ingresos,
      utilidad: (row) => row.utilidadNeta,
      margen: (row) => row.margenNeto,
      estado: (row) => row.estadoCosteo,
      variedad: (row) => row.variedad,
    },
    { key: initialSortKey, direction: initialSortDirection },
    locale,
  );

  return (
    <TableContainer>
      <Table size="small" sx={{ minWidth: showVariety ? 1320 : 1180 }}>
        <TableHead>
          <TableRow>
            <SortableTableCell {...sortProps('codigo')}>{tf('lotCode')}</SortableTableCell>
            <SortableTableCell {...sortProps('fecha')}>{tf('productionDate')}</SortableTableCell>
            {showVariety ? (
              <SortableTableCell {...sortProps('variedad')}>{t('variety')}</SortableTableCell>
            ) : null}
            <SortableTableCell align="right" {...sortProps('kg')}>{t('kgProducidos')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('costoKg')}>{t('costPerKg')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('vendidas')}>{t('sold')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('obsequiadas')}>{t('giftedUnits')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('valorObsequiado')}>{t('giftListValue')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('disponibles')}>{t('available')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('ingresos')}>{t('revenue')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('utilidad')}>{t('netProfit')}</SortableTableCell>
            <SortableTableCell align="right" {...sortProps('margen')}>{t('netMargin')}</SortableTableCell>
            <SortableTableCell {...sortProps('estado')}>{t('costingState')}</SortableTableCell>
            <TableCell align="right">{tf('actions')}</TableCell>
          </TableRow>
        </TableHead>
        <TableBody>
          {sorted.map((row) => {
            const margin = row.margenNeto ?? null;
            const marginColor =
              margin !== null && margin < 0 ? 'error.main' : 'text.primary';

            return (
              <TableRow key={row.loteCafeId} hover>
                <TableCell>
                  <Typography variant="body2" sx={{ fontWeight: 600 }}>
                    {row.codigoLote}
                  </Typography>
                </TableCell>
                <TableCell>{formatDateOnly(locale, row.fechaProduccion)}</TableCell>
                {showVariety ? (
                  <TableCell sx={{ maxWidth: 180 }}>
                    <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>
                      {row.variedad || '-'}
                    </Typography>
                  </TableCell>
                ) : null}
                <TableCell align="right">{formatKg(locale, row.kgProducidos)}</TableCell>
                <TableCell align="right">{formatCop(locale, row.costoPorKg, 2)}</TableCell>
                <TableCell align="right">
                  {formatNumber(locale, row.unidadesVendidas)}
                </TableCell>
                <TableCell align="right">
                  {formatNumber(locale, row.unidadesObsequiadas ?? 0)}
                </TableCell>
                <TableCell align="right">
                  {formatCop(locale, row.valorListaObsequiado ?? 0, 0)}
                </TableCell>
                <TableCell align="right">
                  {formatNumber(locale, row.unidadesDisponibles)}
                </TableCell>
                <TableCell align="right">{formatCop(locale, row.ingresos, 0)}</TableCell>
                <TableCell align="right">{formatCop(locale, row.utilidadNeta, 0)}</TableCell>
                <TableCell align="right">
                  <Box component="span" sx={{ color: marginColor, fontWeight: 600 }}>
                    {margin === null ? '-' : formatPercent(locale, margin)}
                  </Box>
                </TableCell>
                <TableCell>
                  <Chip
                    size="small"
                    color={estadoCosteoColor(row.estadoCosteo)}
                    label={t(estadoCosteoKey(row.estadoCosteo))}
                  />
                </TableCell>
                <TableCell align="right">
                  {canOpenCostSheet ? (
                    <Button
                      component={Link}
                      href={costosLotePath(row.loteCafeId)}
                      size="small"
                      variant="outlined"
                    >
                      {t('openCostSheet')}
                    </Button>
                  ) : (
                    '-'
                  )}
                </TableCell>
              </TableRow>
            );
          })}
        </TableBody>
      </Table>
    </TableContainer>
  );
}

/**
 * Fecha `DateOnly` (YYYY-MM-DD) interpretada en UTC para no desplazar el día.
 * Las marcas de tiempo completas se muestran en la zona local.
 */
export function formatDateOnly(locale: string, value: string | null | undefined): string {
  if (!value) return '-';
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
  if (!match) {
    const fallback = new Date(value);
    return Number.isNaN(fallback.getTime())
      ? '-'
      : new Intl.DateTimeFormat(locale, { dateStyle: 'medium' }).format(fallback);
  }

  const date = new Date(Date.UTC(Number(match[1]), Number(match[2]) - 1, Number(match[3])));
  return new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(date);
}
