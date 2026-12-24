'use client';

import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatCop } from '@/lib/costos/format';
import type { ResumenCostosLote } from '@/lib/costos/lote';

export type ResumenCostosLoteProps = {
  resumen: ResumenCostosLote;
};

export function ResumenCostosLote({ resumen }: ResumenCostosLoteProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  const filas = [
    { key: 'materiaPrima', label: t('rawMaterialAutomatic'), monto: resumen.materiaPrima },
    { key: 'gastosAdicionales', label: t('additionalExpenses'), monto: resumen.gastosAdicionales },
    { key: 'ajustes', label: t('adjustments'), monto: resumen.ajustes },
  ];

  const { sortedRows: sortedFilas, sortProps: filaSortProps } = useTableSort(filas, {
    concepto: (fila) => fila.label,
    monto: (fila) => fila.monto,
  });

  return (
    <Card variant="outlined">
      <CardHeader title={t('costSummaryTitle')} subheader={t('costSummarySubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <ResponsiveTable summaryColumns={[0, 1]}>
          <Table size="small" sx={{ minWidth: 420 }}>
            <TableHead>
              <TableRow>
                <SortableTableCell {...filaSortProps('concepto')}>{t('costConcept')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('monto')}>{t('expenseValue')}</SortableTableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sortedFilas.map((fila) => (
                <TableRow key={fila.key} hover>
                  <TableCell>{fila.label}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.monto)}</TableCell>
                </TableRow>
              ))}
              <TableRow>
                <TableCell>
                  <Typography variant="subtitle2">{t('costTotalLot')}</Typography>
                </TableCell>
                <TableCell align="right">
                  <Typography variant="subtitle2">
                    {formatCop(locale, resumen.total)}
                  </Typography>
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </ResponsiveTable>
      </CardContent>
    </Card>
  );
}
