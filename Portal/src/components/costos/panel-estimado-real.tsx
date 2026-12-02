'use client';

import Alert from '@mui/material/Alert';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatCop, formatPercent } from '@/lib/costos/format';
import type { EstimadoRealResumen } from '@/lib/costos/lote';

export type PanelEstimadoRealProps = {
  resumen: EstimadoRealResumen;
  umbralPorcentaje: number;
};

export function PanelEstimadoReal({
  resumen,
  umbralPorcentaje,
}: PanelEstimadoRealProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  return (
    <Card variant="outlined">
      <CardHeader
        title={t('estimateVsActualTitle')}
        subheader={t('estimateVsActualSubtitle', { threshold: umbralPorcentaje })}
      />
      <CardContent sx={{ pt: 0 }}>
        {resumen.filas.length === 0 ? (
          <Alert severity="info">{t('noEstimateComparison')}</Alert>
        ) : (
          <TableContainer>
            <Table size="small" sx={{ minWidth: 760 }}>
              <TableHead>
                <TableRow>
                  <TableCell>{t('costConcept')}</TableCell>
                  <TableCell align="right">{t('estimated')}</TableCell>
                  <TableCell align="right">{t('realCost')}</TableCell>
                  <TableCell align="right">{t('adjustment')}</TableCell>
                  <TableCell align="right">{t('difference')}</TableCell>
                  <TableCell align="right">{t('variation')}</TableCell>
                  <TableCell>{t('alert')}</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {resumen.filas.map((fila) => (
                  <TableRow key={fila.conceptoCostoId} hover>
                    <TableCell>
                      <Typography variant="body2">{fila.conceptoNombre}</Typography>
                      <Typography variant="caption" color="text.secondary">
                        {fila.conceptoCodigo}
                      </Typography>
                    </TableCell>
                    <TableCell align="right">{formatCop(locale, fila.estimado)}</TableCell>
                    <TableCell align="right">{formatCop(locale, fila.real)}</TableCell>
                    <TableCell align="right">{formatCop(locale, fila.ajuste)}</TableCell>
                    <TableCell align="right">{formatCop(locale, fila.diferencia)}</TableCell>
                    <TableCell align="right">
                      {formatPercent(locale, fila.variacionPorcentaje)}
                    </TableCell>
                    <TableCell>
                      {fila.superaUmbral ? (
                        <Chip
                          size="small"
                          color="warning"
                          label={t('exceedsThreshold')}
                        />
                      ) : (
                        <Chip
                          size="small"
                          color="success"
                          variant="outlined"
                          label={t('withinThreshold')}
                        />
                      )}
                    </TableCell>
                  </TableRow>
                ))}
                <TableRow>
                  <TableCell>
                    <Typography variant="subtitle2">{t('total')}</Typography>
                  </TableCell>
                  <TableCell align="right">
                    {formatCop(locale, resumen.totalEstimado)}
                  </TableCell>
                  <TableCell align="right">{formatCop(locale, resumen.totalReal)}</TableCell>
                  <TableCell align="right">{formatCop(locale, resumen.totalAjuste)}</TableCell>
                  <TableCell align="right">
                    {formatCop(locale, resumen.totalDiferencia)}
                  </TableCell>
                  <TableCell align="right">
                    {formatPercent(locale, resumen.totalVariacionPorcentaje)}
                  </TableCell>
                  <TableCell />
                </TableRow>
              </TableBody>
            </Table>
          </TableContainer>
        )}
      </CardContent>
    </Card>
  );
}
