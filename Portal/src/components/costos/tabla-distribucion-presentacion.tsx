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

  return (
    <Card variant="outlined">
      <CardHeader title={t('distributionTitle')} subheader={t('distributionSubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <TableContainer>
          <Table size="small" sx={{ minWidth: 1500 }}>
            <TableHead>
              <TableRow>
                <TableCell>{tf('presentation')}</TableCell>
                <TableCell align="right">{t('produced')}</TableCell>
                <TableCell align="right">{t('sold')}</TableCell>
                <TableCell align="right">{t('available')}</TableCell>
                <TableCell align="right">{t('kg')}</TableCell>
                <TableCell align="right">{t('directCost')}</TableCell>
                <TableCell align="right">{t('sharedCost')}</TableCell>
                <TableCell align="right">{t('unitCost')}</TableCell>
                <TableCell align="right">{t('averagePrice')}</TableCell>
                <TableCell align="right">{t('revenue')}</TableCell>
                <TableCell align="right">{t('soldCost')}</TableCell>
                <TableCell align="right">{t('assignedCommission')}</TableCell>
                <TableCell align="right">{t('profit')}</TableCell>
                <TableCell align="right">{t('margin')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filas.map((fila) => (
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
                  <TableCell align="right">{formatNumber(locale, fila.disponibles)}</TableCell>
                  <TableCell align="right">{formatKg(locale, fila.kgProducidos)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.costoDirecto)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.costoCompartido)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.costoUnitario)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.precioPromedio)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.ingresos)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.costoVendido)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.comisionAsignada)}</TableCell>
                  <TableCell align="right">{formatCop(locale, fila.utilidad)}</TableCell>
                  <TableCell align="right">
                    {mostrarMargen ? formatPercent(locale, fila.margen) : '—'}
                  </TableCell>
                </TableRow>
              ))}
              <TableRow>
                <TableCell>
                  <Typography variant="subtitle2">{t('total')}</Typography>
                </TableCell>
                <TableCell align="right">{formatNumber(locale, total.producidas)}</TableCell>
                <TableCell align="right">{formatNumber(locale, total.vendidas)}</TableCell>
                <TableCell align="right">{formatNumber(locale, total.disponibles)}</TableCell>
                <TableCell align="right">{formatKg(locale, total.kgProducidos)}</TableCell>
                <TableCell align="right">{formatCop(locale, total.costoDirecto)}</TableCell>
                <TableCell align="right">{formatCop(locale, total.costoCompartido)}</TableCell>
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
