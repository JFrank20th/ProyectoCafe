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
import {
  RESUMEN_CATEGORIAS,
  type ResumenCostosLote,
  type ResumenCostoCategoria,
} from '@/lib/costos/lote';

const CATEGORY_LABEL_KEYS: Record<ResumenCostoCategoria, string> = {
  materiaPrima: 'categoriaMateriaPrima',
  maquila: 'categoriaMaquila',
  empaque: 'categoriaEmpaque',
  etiqueta: 'categoriaEtiqueta',
  transporte: 'categoriaTransporte',
  seleccion: 'categoriaSeleccion',
  otros: 'categoriaOtro',
};

export type ResumenCostosLoteProps = {
  resumen: ResumenCostosLote;
};

export function ResumenCostosLote({ resumen }: ResumenCostosLoteProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  const porCategoria = new Map(resumen.items.map((item) => [item.categoria, item]));

  return (
    <Card variant="outlined">
      <CardHeader title={t('costSummaryTitle')} subheader={t('costSummarySubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <TableContainer>
          <Table size="small" sx={{ minWidth: 760 }}>
            <TableHead>
              <TableRow>
                <TableCell>{t('category')}</TableCell>
                <TableCell align="right">{t('estimated')}</TableCell>
                <TableCell align="right">{t('realCost')}</TableCell>
                <TableCell align="right">{t('adjustment')}</TableCell>
                <TableCell align="right">{t('current')}</TableCell>
                <TableCell align="right">{t('difference')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {RESUMEN_CATEGORIAS.map((categoria) => {
                const item = porCategoria.get(categoria);
                if (!item) return null;
                return (
                  <TableRow key={categoria} hover>
                    <TableCell>{t(CATEGORY_LABEL_KEYS[categoria])}</TableCell>
                    <TableCell align="right">{formatCop(locale, item.estimado)}</TableCell>
                    <TableCell align="right">{formatCop(locale, item.real)}</TableCell>
                    <TableCell align="right">{formatCop(locale, item.ajuste)}</TableCell>
                    <TableCell align="right">{formatCop(locale, item.vigente)}</TableCell>
                    <TableCell align="right">{formatCop(locale, item.diferencia)}</TableCell>
                  </TableRow>
                );
              })}
              <TableRow>
                <TableCell>
                  <Typography variant="subtitle2">{t('total')}</Typography>
                </TableCell>
                <TableCell align="right">
                  <Typography variant="subtitle2">
                    {formatCop(locale, resumen.totalEstimado)}
                  </Typography>
                </TableCell>
                <TableCell align="right">
                  <Typography variant="subtitle2">
                    {formatCop(locale, resumen.totalReal)}
                  </Typography>
                </TableCell>
                <TableCell align="right">
                  <Typography variant="subtitle2">
                    {formatCop(locale, resumen.totalAjuste)}
                  </Typography>
                </TableCell>
                <TableCell align="right">
                  <Typography variant="subtitle2">
                    {formatCop(locale, resumen.totalVigente)}
                  </Typography>
                </TableCell>
                <TableCell align="right">
                  <Typography variant="subtitle2">
                    {formatCop(locale, resumen.diferencia)}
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
