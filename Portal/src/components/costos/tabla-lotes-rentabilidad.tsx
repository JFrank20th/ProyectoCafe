'use client';

import { useMemo, useState } from 'react';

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
import TableSortLabel from '@mui/material/TableSortLabel';
import Typography from '@mui/material/Typography';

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

function compareNullableNumber(a: number | null | undefined, b: number | null | undefined): number {
  const valueA = a ?? Number.NEGATIVE_INFINITY;
  const valueB = b ?? Number.NEGATIVE_INFINITY;
  return valueA - valueB;
}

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

  const [sortKey, setSortKey] = useState<SortKey>(initialSortKey);
  const [sortDirection, setSortDirection] = useState<SortDirection>(initialSortDirection);

  const sorted = useMemo(() => {
    const copy = [...rows];
    copy.sort((a, b) => {
      let result = 0;
      switch (sortKey) {
        case 'codigo':
          result = a.codigoLote.localeCompare(b.codigoLote);
          break;
        case 'fecha':
          result = a.fechaProduccion.localeCompare(b.fechaProduccion);
          break;
        case 'kg':
          result = a.kgProducidos - b.kgProducidos;
          break;
        case 'costoKg':
          result = a.costoPorKg - b.costoPorKg;
          break;
        case 'vendidas':
          result = a.unidadesVendidas - b.unidadesVendidas;
          break;
        case 'disponibles':
          result = a.unidadesDisponibles - b.unidadesDisponibles;
          break;
        case 'ingresos':
          result = a.ingresos - b.ingresos;
          break;
        case 'utilidad':
          result = a.utilidadNeta - b.utilidadNeta;
          break;
        case 'margen':
          result = compareNullableNumber(a.margenNeto, b.margenNeto);
          break;
        case 'estado':
          result = a.estadoCosteo - b.estadoCosteo;
          break;
        case 'variedad':
          result = (a.variedad ?? '').localeCompare(b.variedad ?? '');
          break;
        default:
          result = 0;
      }

      return sortDirection === 'asc' ? result : -result;
    });
    return copy;
  }, [rows, sortDirection, sortKey]);

  function requestSort(key: SortKey) {
    if (sortKey === key) {
      setSortDirection((current) => (current === 'asc' ? 'desc' : 'asc'));
      return;
    }
    setSortKey(key);
    setSortDirection(key === 'codigo' || key === 'fecha' || key === 'variedad' ? 'asc' : 'desc');
  }

  function sortLabel(key: SortKey, label: string) {
    return (
      <TableSortLabel
        active={sortKey === key}
        direction={sortKey === key ? sortDirection : 'asc'}
        onClick={() => requestSort(key)}
      >
        {label}
      </TableSortLabel>
    );
  }

  return (
    <TableContainer>
      <Table size="small" sx={{ minWidth: showVariety ? 1120 : 980 }}>
        <TableHead>
          <TableRow>
            <TableCell>{sortLabel('codigo', tf('lotCode'))}</TableCell>
            <TableCell>{sortLabel('fecha', tf('productionDate'))}</TableCell>
            {showVariety ? <TableCell>{sortLabel('variedad', t('variety'))}</TableCell> : null}
            <TableCell align="right">{sortLabel('kg', t('kgProducidos'))}</TableCell>
            <TableCell align="right">{sortLabel('costoKg', t('costPerKg'))}</TableCell>
            <TableCell align="right">{sortLabel('vendidas', t('sold'))}</TableCell>
            <TableCell align="right">{sortLabel('disponibles', t('available'))}</TableCell>
            <TableCell align="right">{sortLabel('ingresos', t('revenue'))}</TableCell>
            <TableCell align="right">{sortLabel('utilidad', t('netProfit'))}</TableCell>
            <TableCell align="right">{sortLabel('margen', t('netMargin'))}</TableCell>
            <TableCell>{sortLabel('estado', t('costingState'))}</TableCell>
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
