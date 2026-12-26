'use client';

import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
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
import {
  calcularTotalesDistribucion,
  type DistribucionPresentacionFila,
} from '@/lib/costos/lote';

export type TablaDistribucionPresentacionProps = {
  filas: readonly DistribucionPresentacionFila[];
  mostrarMargen: boolean;
};

export function TablaDistribucionPresentacion({
  filas,
  mostrarMargen,
}: TablaDistribucionPresentacionProps) {
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const locale = useLocale();
  const total = calcularTotalesDistribucion(filas);

  const { sortedRows: sortedFilas, sortProps: filaSortProps } = useTableSort(
    filas,
    {
      presentacion: (fila) => fila.presentacionNombre,
      producidas: (fila) => fila.producidas,
      vendidas: (fila) => fila.vendidas,
      obsequiadas: (fila) => fila.unidadesObsequiadas ?? 0,
      valorObsequiado: (fila) => fila.valorListaObsequiado ?? 0,
      disponibles: (fila) => fila.disponibles,
      kg: (fila) => fila.kgProducidos,
      costoTotal: (fila) => fila.costoTotal,
      costoUnitario: (fila) => fila.costoUnitario,
      precioPromedio: (fila) => fila.precioPromedio,
      ingresos: (fila) => fila.ingresos,
      costoVendido: (fila) => fila.costoVendido,
      comision: (fila) => fila.comisionAsignada,
      utilidad: (fila) => fila.utilidad,
      margen: (fila) => fila.margen,
    },
  );

  return (
    <Card variant="outlined">
      <CardHeader title={t('distributionTitle')} subheader={t('distributionSubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <TableContainer>
          <Table size="small" sx={{ minWidth: 1740 }}>
            <TableHead>
              <TableRow>
                <SortableTableCell {...filaSortProps('presentacion')}>{tf('presentation')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('producidas')}>{t('produced')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('vendidas')}>{t('sold')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('obsequiadas')}>{t('giftedUnits')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('valorObsequiado')}>{t('giftListValue')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('disponibles')}>{t('available')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('kg')}>{t('kg')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('costoTotal')}>{t('assignedCost')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('costoUnitario')}>{t('unitCost')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('precioPromedio')}>{t('averagePrice')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('ingresos')}>{t('revenue')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('costoVendido')}>{t('soldCost')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('comision')}>{t('assignedCommission')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('utilidad')}>{t('profit')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('margen')}>{t('margin')}</SortableTableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sortedFilas.map((fila) => {
                const soloObsequios =
                  fila.vendidas <= 0 && (fila.unidadesObsequiadas ?? 0) > 0;

                return (
                <TableRow key={fila.key} hover>
                  <TableCell>
                    <Typography variant="body2" sx={{ fontWeight: 600 }}>
                      {fila.presentacionNombre}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      {fila.tipoCafeNombre || '-'}
                    </Typography>
                  </TableCell>
                  <TableCell align="right">{formatNumber(locale, fila.producidas)}</TableCell>
                  <TableCell align="right">{formatNumber(locale, fila.vendidas)}</TableCell>
                  <TableCell align="right">{formatNumber(locale, fila.unidadesObsequiadas ?? 0)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.valorListaObsequiado ?? 0, 0)}</TableCell>
                  <TableCell align="right">{formatNumber(locale, fila.disponibles)}</TableCell>
                  <TableCell align="right">{formatKg(locale, fila.kgProducidos)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.costoTotal)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.costoUnitario)}</TableCell>
                  <TableCell align="right">
                    {soloObsequios ? (
                      <Typography variant="body2" color="text.secondary">
                        {t('giftsOnlyPrice')}
                      </Typography>
                    ) : (
                      formatCop(locale, fila.precioPromedio)
                    )}
                  </TableCell>
                  <TableCell align="right">{formatCop(locale, fila.ingresos)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.costoVendido)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.comisionAsignada)}</TableCell>
                  <TableCell align="right">
                    {soloObsequios ? (
                      <Typography variant="body2" color="text.secondary">
                        {`${t('giftsOnlyPrice')}: ${formatCop(locale, fila.utilidad)}`}
                      </Typography>
                    ) : (
                      formatCop(locale, fila.utilidad)
                    )}
                  </TableCell>
                  <TableCell align="right">
                    {mostrarMargen ? formatPercent(locale, fila.margen) : '-'}
                  </TableCell>
                </TableRow>
                );
              })}
              <TableRow>
                <TableCell>
                  <Typography variant="subtitle2">{t('total')}</Typography>
                </TableCell>
                <TableCell align="right">{formatNumber(locale, total.producidas)}</TableCell>
                <TableCell align="right">{formatNumber(locale, total.vendidas)}</TableCell>
                <TableCell align="right">{formatNumber(locale, total.unidadesObsequiadas)}</TableCell>
                <TableCell align="right">{formatCop(locale, total.valorListaObsequiado, 0)}</TableCell>
                <TableCell align="right">{formatNumber(locale, total.disponibles)}</TableCell>
                <TableCell align="right">{formatKg(locale, total.kgProducidos)}</TableCell>
                <TableCell align="right">{formatCop(locale, total.costoTotal)}</TableCell>
                <TableCell align="right">—</TableCell>
                <TableCell align="right">—</TableCell>
                <TableCell align="right">{formatCop(locale, total.ingresos)}</TableCell>
                <TableCell align="right">{formatCop(locale, total.costoVendido)}</TableCell>
                <TableCell align="right">{formatCop(locale, total.comisionAsignada)}</TableCell>
                <TableCell align="right">{formatCop(locale, total.utilidad)}</TableCell>
                <TableCell align="right">
                  {mostrarMargen ? formatPercent(locale, total.margen) : '—'}
                </TableCell>
              </TableRow>
            </TableBody>
          </Table>
        </TableContainer>
      </CardContent>
    </Card>
  );
}
