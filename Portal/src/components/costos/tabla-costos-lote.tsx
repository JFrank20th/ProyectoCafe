'use client';

import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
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
import { formatCop, formatCostDate } from '@/lib/costos/format';
import {
  esCostoAnulable,
  esCostoEditable,
  tipoCosteoKey,
  tiposCosteoFila,
  tiposCosteoVisibles,
  type ClaseCostoLote,
  type CostoLoteFila,
  type CostoLoteRegistro,
  type TipoCosteo,
} from '@/lib/costos/lote';

export type TablaCostosLoteProps = {
  filas: readonly CostoLoteFila[];
  esLoteHistorico: boolean;
  loteTieneVentas: boolean;
  canEdit: boolean;
  canAnnull: boolean;
  costoTotal?: number | null;
  onEdit: (costo: CostoLoteRegistro) => void;
  onAnnull: (costo: CostoLoteRegistro) => void;
};

type FilaVisible = {
  key: string;
  claseCostoLote: ClaseCostoLote;
  conceptoNombre: string;
  detalle: string;
  advertencia?: string | null;
  tipos: readonly TipoCosteo[];
  vigente: number;
  registros: readonly CostoLoteRegistro[];
};

function colorTipo(tipo: TipoCosteo): 'info' | 'success' | 'warning' {
  if (tipo === 1) return 'info';
  if (tipo === 2) return 'success';
  return 'warning';
}

export function TablaCostosLote({
  filas,
  esLoteHistorico,
  loteTieneVentas,
  canEdit,
  canAnnull,
  costoTotal,
  onEdit,
  onAnnull,
}: TablaCostosLoteProps) {
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const locale = useLocale();

  function claseLabel(clase: ClaseCostoLote): string {
    if (clase === 1) return t('rawMaterialAutomatic');
    if (clase === 3) return t('typeAjuste');
    return t('additionalExpense');
  }

  function claseColor(clase: ClaseCostoLote): 'info' | 'success' | 'warning' {
    if (clase === 1) return 'info';
    if (clase === 3) return 'warning';
    return 'success';
  }

  function actionsFor(registros: readonly CostoLoteRegistro[]) {
    const options = { loteTieneVentas, esLoteHistorico };
    const active = registros.filter((costo) => costo.estadoCosto === 1);
    return {
      editables: active.filter((costo) => esCostoEditable(costo, options)),
      annullables: active.filter((costo) => esCostoAnulable(costo, options)),
    };
  }

  function detalleFila(fila: CostoLoteFila): string {
    if (fila.claseCostoLote === 1) return t('rawMaterialAutomaticHint');
    return (
      [fila.presentacionNombre, fila.tipoCafeNombre]
        .filter(Boolean)
        .join(' / ') || t('sharedCost')
    );
  }

  const filasVisibles = filas.flatMap<FilaVisible>((fila) => {
    const active = fila.filas.filter((costo) => costo.estadoCosto === 1);
    if (active.length <= 1) {
      return [
        {
          key: fila.key,
          claseCostoLote: fila.claseCostoLote,
          conceptoNombre: fila.conceptoNombre,
          detalle: detalleFila(fila),
          advertencia: fila.advertencia,
          tipos: tiposCosteoFila(fila),
          vigente: fila.vigente,
          registros: active,
        },
      ];
    }

    return active.map((costo) => ({
      key: `${fila.key}:${costo.costoLoteId}`,
      claseCostoLote: fila.claseCostoLote,
      conceptoNombre: fila.conceptoNombre,
      detalle:
        [detalleFila(fila), formatCostDate(locale, costo.fechaCosto)]
          .filter(Boolean)
          .join(' · '),
      advertencia: null,
      tipos: [costo.tipoCosteo],
      vigente: costo.monto,
      registros: [costo],
    }));
  });

  const { sortedRows: sortedFilas, sortProps: filaSortProps } = useTableSort(
    filasVisibles,
    {
      concepto: (fila) => fila.conceptoNombre,
      tipo: (fila) => fila.claseCostoLote,
      monto: (fila) => fila.vigente,
    },
  );

  const total =
    costoTotal ??
    filas.reduce((sum, fila) => sum + fila.vigente, 0);

  return (
    <Card variant="outlined">
      <CardHeader title={t('costDetailTitle')} subheader={t('costDetailSubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <ResponsiveTable summaryColumns={[0, 2]}>
          <Table size="small" sx={{ minWidth: 720 }}>
            <TableHead>
              <TableRow>
                <SortableTableCell {...filaSortProps('concepto')}>{t('costConcept')}</SortableTableCell>
                <SortableTableCell {...filaSortProps('tipo')}>{t('type')}</SortableTableCell>
                <SortableTableCell align="right" {...filaSortProps('monto')}>{t('currentAmount')}</SortableTableCell>
                <TableCell align="right">{tf('actions')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {sortedFilas.map((fila) => {
                const { editables, annullables } = actionsFor(fila.registros);
                const canShowEdit = canEdit && editables.length === 1;
                const canShowAnnull = canAnnull && annullables.length === 1;
                const tipos = tiposCosteoVisibles(fila.claseCostoLote, fila.tipos);

                return (
                  <TableRow key={fila.key} hover>
                    <TableCell>
                      <Stack spacing={0.25}>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {fila.conceptoNombre}
                        </Typography>
                        <Typography variant="caption" color="text.secondary">
                          {fila.detalle}
                        </Typography>
                        {fila.advertencia ? (
                          <Typography variant="caption" color="warning.main">
                            {fila.advertencia}
                          </Typography>
                        ) : null}
                      </Stack>
                    </TableCell>
                    <TableCell>
                      <Stack
                        direction="row"
                        spacing={0.5}
                        useFlexGap
                        flexWrap="wrap"
                      >
                        <Chip
                          size="small"
                          color={claseColor(fila.claseCostoLote)}
                          label={claseLabel(fila.claseCostoLote)}
                        />
                        {tipos.length > 0
                          ? tipos.map((tipo) => (
                              <Chip
                                key={tipo}
                                size="small"
                                variant="outlined"
                                color={colorTipo(tipo)}
                                label={t(tipoCosteoKey(tipo))}
                              />
                            ))
                          : null}
                      </Stack>
                    </TableCell>
                    <TableCell align="right">
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>
                        {formatCop(locale, fila.vigente)}
                      </Typography>
                    </TableCell>
                    <TableCell align="right">
                      <Stack
                        direction="row"
                        spacing={0.5}
                        justifyContent="flex-end"
                        alignItems="center"
                      >
                        {canShowEdit ? (
                          <Button size="small" onClick={() => onEdit(editables[0])}>
                            {t('editCost')}
                          </Button>
                        ) : null}
                        {canShowAnnull ? (
                          <Button
                            size="small"
                            color="error"
                            onClick={() => onAnnull(annullables[0])}
                          >
                            {t('annulCost')}
                          </Button>
                        ) : null}
                      </Stack>
                    </TableCell>
                  </TableRow>
                );
              })}
              <TableRow>
                <TableCell colSpan={2}>
                  <Typography variant="subtitle2">{t('costTotalLot')}</Typography>
                </TableCell>
                <TableCell align="right">
                  <Typography variant="subtitle2">
                    {formatCop(locale, total)}
                  </Typography>
                </TableCell>
                <TableCell />
              </TableRow>
            </TableBody>
          </Table>
        </ResponsiveTable>
      </CardContent>
    </Card>
  );
}
