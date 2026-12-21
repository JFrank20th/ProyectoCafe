'use client';

import Alert from '@mui/material/Alert';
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
                  <TableCell>{t('sale')}</TableCell>
                  <TableCell>{tf('date')}</TableCell>
                  <TableCell>{t('client')}</TableCell>
                  <TableCell>{tf('presentation')}</TableCell>
                  <TableCell align="right">{tf('quantity')}</TableCell>
                  <TableCell align="right">{t('price')}</TableCell>
                  <TableCell align="right">{t('appliedCost')}</TableCell>
                  <TableCell align="right">{t('costAdjustments')}</TableCell>
                  <TableCell align="right">{t('currentCost')}</TableCell>
                  <TableCell align="right">{t('assignedCommission')}</TableCell>
                  <TableCell align="right">{t('profit')}</TableCell>
                  <TableCell align="right">{t('margin')}</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {ventas.map((venta) => (
                  <TableRow key={venta.ventaDetalleId} hover>
                    <TableCell>#{venta.numeroVenta}</TableCell>
                    <TableCell>{formatCostDate(locale, venta.fechaVenta)}</TableCell>
                    <TableCell>{venta.clienteNombre || '-'}</TableCell>
                    <TableCell>
                      <Typography variant="body2">{venta.presentacionNombre}</Typography>
                      <Typography variant="caption" color="text.secondary">
                        {venta.tipoCafeNombre}
                      </Typography>
                    </TableCell>
                    <TableCell align="right">
                      {formatNumber(locale, venta.cantidadPaquetes)}
                    </TableCell>
                    <TableCell align="right">
                      {formatCop(locale, venta.precioUnitario)}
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
                      {mostrarMargen ? formatPercent(locale, venta.margen) : '—'}
                    </TableCell>
                  </TableRow>
                ))}
                <TableRow>
                  <TableCell colSpan={4}>
                    <Typography variant="subtitle2">{t('total')}</Typography>
                  </TableCell>
                  <TableCell align="right">
                    {formatNumber(locale, total.cantidadPaquetes)}
                  </TableCell>
                  <TableCell align="right">{formatCop(locale, total.ingresos)}</TableCell>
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
