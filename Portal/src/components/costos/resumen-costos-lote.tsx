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
import { formatCop } from '@/lib/costos/format';
import type { ResumenCostosLote } from '@/lib/costos/lote';

export type ResumenCostosLoteProps = {
  resumen: ResumenCostosLote;
};

export function ResumenCostosLote({ resumen }: ResumenCostosLoteProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  return (
    <Card variant="outlined">
      <CardHeader title={t('costSummaryTitle')} subheader={t('costSummarySubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <TableContainer>
          <Table size="small" sx={{ minWidth: 420 }}>
            <TableHead>
              <TableRow>
                <TableCell>{t('costConcept')}</TableCell>
                <TableCell align="right">{t('expenseValue')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              <TableRow hover>
                <TableCell>{t('rawMaterialAutomatic')}</TableCell>
                <TableCell align="right">
                  {formatCop(locale, resumen.materiaPrima)}
                </TableCell>
              </TableRow>
              <TableRow hover>
                <TableCell>{t('additionalExpenses')}</TableCell>
                <TableCell align="right">
                  {formatCop(locale, resumen.gastosAdicionales)}
                </TableCell>
              </TableRow>
              <TableRow hover>
                <TableCell>{t('adjustments')}</TableCell>
                <TableCell align="right">
                  {formatCop(locale, resumen.ajustes)}
                </TableCell>
              </TableRow>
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
        </TableContainer>
      </CardContent>
    </Card>
  );
}
