'use client';

import Alert from '@mui/material/Alert';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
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
import { formatCop, formatCostDate, formatNumber, formatPercent } from '@/lib/costos/format';
import {
  calcularTotalesVentas,
  type VentaLote,
} from '@/lib/costos/lote';

export type TablaVentasLoteProps = {
  ventas: readonly VentaLote[];
  mostrarMargen: boolean;
};

export function TablaVentasLote({ ventas, mostrarMargen }: TablaVentasLoteProps) {
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const locale = useLocale();
  const total = calcularTotalesVentas(ventas);

  const { sortedRows: sortedVentas, sortProps: ventaSortProps } = useTableSort(
    ventas,
    {
      venta: (venta) => venta.numeroVenta,
      fecha: (venta) => venta.fechaVenta,
      cliente: (venta) => venta.clienteNombre,
      presentacion: (venta) => venta.presentacionNombre,
      cantidad: (venta) => venta.cantidadPaquetes,
      precio: (venta) => venta.precioUnitario,
      costoAplicado: (venta) => venta.costoAplicadoActualizado ?? venta.costoAplicado,
      costoAjustes: (venta) => venta.costoAjustes ?? 0,
      costoActual: (venta) => venta.costoActual,
      comision: (venta) => venta.comisionAsignada,
      utilidad: (venta) => venta.utilidad,
      margen: (venta) => venta.margen,
    },
  );

  return (
    <Card variant="outlined">
      <CardHeader title={t('salesTitle')} subheader={t('salesSubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        {ventas.length === 0 ? (
          <Alert severity="info">{t('noSales')}</Alert>
        ) : (
          <TableContainer>
            <Table size="small" sx={{ minWidth: 1180 }}>
              <TableHead>
                <TableRow>
                  <SortableTableCell {...ventaSortProps('venta')}>{t('sale')}</SortableTableCell>
                  <SortableTableCell {...ventaSortProps('fecha')}>{tf('date')}</SortableTableCell>
                  <SortableTableCell {...ventaSortProps('cliente')}>{t('client')}</SortableTableCell>
                  <SortableTableCell {...ventaSortProps('presentacion')}>{tf('presentation')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('cantidad')}>{tf('quantity')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('precio')}>{t('price')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('costoAplicado')}>{t('appliedCost')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('costoAjustes')}>{t('costAdjustments')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('costoActual')}>{t('currentCost')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('comision')}>{t('assignedCommission')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('utilidad')}>{t('profit')}</SortableTableCell>
                  <SortableTableCell align="right" {...ventaSortProps('margen')}>{t('margin')}</SortableTableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {sortedVentas.map((venta) => (
                  <TableRow key={venta.ventaDetalleId} hover>
                    <TableCell>#{venta.numeroVenta}</TableCell>
                    <TableCell>{formatCostDate(locale, venta.fechaVenta)}</TableCell>
                    <TableCell>{venta.clienteNombre || '-'}</TableCell>
                    <TableCell>
                      <Typography variant="body2">{venta.presentacionNombre}</Typography>
                      <Typography variant="caption" color="text.secondary" display="block">
                        {venta.tipoCafeNombre}
                      </Typography>
                      {venta.esObsequio ? (
                        <Stack direction="row" spacing={0.75} alignItems="center" useFlexGap flexWrap="wrap" sx={{ mt: 0.5 }}>
                          <Chip
                            size="small"
                            color="warning"
                            variant="outlined"
                            label={t('giftLabel')}
                            sx={{ fontWeight: 600 }}
                          />
                          {venta.motivoObsequio ? (
                            <Typography variant="caption" color="text.secondary">
                              {`${t('giftReasonLabel')}: ${venta.motivoObsequio}`}
                            </Typography>
                          ) : null}
                        </Stack>
                      ) : null}
                    </TableCell>
                    <TableCell align="right">
                      {formatNumber(locale, venta.cantidadPaquetes)}
                    </TableCell>
                    <TableCell align="right">
                      {formatCop(locale, venta.esObsequio ? 0 : venta.precioUnitario)}
                      {venta.esObsequio && venta.precioReferenciaUnitario != null ? (
                        <Typography variant="caption" color="text.secondary" display="block">
                          {`${t('giftListPriceLabel')}: ${formatCop(locale, venta.precioReferenciaUnitario)}`}
                        </Typography>
                      ) : null}
                    </TableCell>
                    <TableCell align="right">
                      {(venta.costoAplicadoActualizado ?? venta.costoAplicado) == null
                        ? t('noCost')
                        : formatCop(
                            locale,
                            venta.costoAplicadoActualizado ?? venta.costoAplicado,
                          )}
                    </TableCell>
                    <TableCell align="right">
                      {formatCop(locale, venta.costoAjustes ?? 0)}
                    </TableCell>
                    <TableCell align="right">
                      {venta.costoActual == null ? '-' : formatCop(locale, venta.costoActual)}
                    </TableCell>
                    <TableCell align="right">
                      {formatCop(locale, venta.comisionAsignada)}
                    </TableCell>
                    <TableCell align="right">
                      {venta.utilidad == null ? '-' : formatCop(locale, venta.utilidad)}
                    </TableCell>
                    <TableCell align="right">
                      {mostrarMargen
                        ? venta.esObsequio && venta.margen == null
                          ? t('giftMarginNotApplicable')
                          : formatPercent(locale, venta.margen)
                        : '-'}
                    </TableCell>
                  </TableRow>
                ))}
                <TableRow>
                  <TableCell colSpan={4}>
                    <Typography variant="subtitle2">{t('total')}</Typography>
                  </TableCell>
                  <TableCell align="right">
                    {formatNumber(locale, total.cantidadPaquetes)}
                    {total.unidadesObsequiadas > 0 ? (
                      <Typography variant="caption" color="text.secondary" display="block">
                        {`${t('giftedUnits')}: ${formatNumber(locale, total.unidadesObsequiadas)}`}
                      </Typography>
                    ) : null}
                  </TableCell>
                  <TableCell align="right">
                    {formatCop(locale, total.ingresos)}
                    {total.valorListaObsequiado > 0 ? (
                      <Typography variant="caption" color="text.secondary" display="block">
                        {`${t('giftListValue')}: ${formatCop(locale, total.valorListaObsequiado, 0)}`}
                      </Typography>
                    ) : null}
                  </TableCell>
                  <TableCell align="right">{formatCop(locale, total.costoAplicadoActualizado)}</TableCell>
                  <TableCell align="right">{formatCop(locale, total.costoAjustes)}</TableCell>
                  <TableCell align="right">{formatCop(locale, total.costoActual)}</TableCell>
                  <TableCell align="right">
                    {formatCop(locale, total.comisionAsignada)}
                  </TableCell>
                  <TableCell align="right">{formatCop(locale, total.utilidad)}</TableCell>
                  <TableCell align="right">
                    {mostrarMargen ? formatPercent(locale, total.margen) : '—'}
                  </TableCell>
                </TableRow>
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </CardContent>
    </Card>
  );
}
