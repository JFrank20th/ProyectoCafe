'use client';

import { Fragment, useState } from 'react';

import ExpandLessIcon from '@mui/icons-material/ExpandLess';
import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Collapse from '@mui/material/Collapse';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatCop, formatNumber, formatPercent } from '@/lib/costos/format';
import {
  esCostoAjustable,
  esCostoAnulable,
  esCostoEditable,
  estadoCostoColor,
  estadoCostoKey,
  origenCostoKey,
  tipoCosteoKey,
  type CostoLoteFila,
  type CostoLoteRegistro,
} from '@/lib/costos/lote';
import { baseCalculoKey, etapaCostoKey } from '@/lib/costos/types';

export type TablaCostosLoteProps = {
  filas: readonly CostoLoteFila[];
  esLoteHistorico: boolean;
  loteTieneVentas: boolean;
  canEdit: boolean;
  canAnnull: boolean;
  canAdjust: boolean;
  onEdit: (costo: CostoLoteRegistro) => void;
  onAnnull: (costo: CostoLoteRegistro) => void;
  onAdjust: (costo: CostoLoteRegistro) => void;
};

export function TablaCostosLote({
  filas,
  esLoteHistorico,
  loteTieneVentas,
  canEdit,
  canAnnull,
  canAdjust,
  onEdit,
  onAnnull,
  onAdjust,
}: TablaCostosLoteProps) {
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const locale = useLocale();
  const [expanded, setExpanded] = useState<Set<string>>(new Set());

  function toggle(key: string) {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(key)) next.delete(key);
      else next.add(key);
      return next;
    });
  }

  function actionsFor(fila: CostoLoteFila) {
    const options = { loteTieneVentas, esLoteHistorico };
    return {
      editables: fila.filas.filter((costo) => esCostoEditable(costo, options)),
      annullables: fila.filas.filter((costo) => esCostoAnulable(costo, options)),
      adjustables: fila.filas.filter((costo) => esCostoAjustable(costo, options)),
    };
  }

  function baseLabel(fila: CostoLoteFila): string {
    return fila.baseCalculo ? t(baseCalculoKey(fila.baseCalculo)) : '-';
  }

  function tarifaLabel(fila: CostoLoteFila): string {
    if (fila.tarifaAplicada == null) return '-';
    if (fila.baseCalculo === 5 || fila.baseCalculo === 6) {
      return formatPercent(locale, fila.tarifaAplicada);
    }
    return formatNumber(locale, fila.tarifaAplicada);
  }

  function activeChip(fila: CostoLoteFila) {
    const active = fila.filas.filter((costo) => costo.estadoCosto === 1);
    return active.length > 0 ? 1 : 2;
  }

  function originLabel(fila: CostoLoteFila): string {
    const origins = [...new Set(fila.filas.map((costo) => costo.origenCosto))];
    if (origins.length === 0) return '-';
    return origins.length === 1 ? t(origenCostoKey(origins[0])) : t('mixedOrigin');
  }

  return (
    <Card variant="outlined">
      <CardHeader title={t('costDetailTitle')} subheader={t('costDetailSubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <TableContainer>
          <Table size="small" sx={{ minWidth: 1450 }}>
            <TableHead>
              <TableRow>
                <TableCell>{t('costConcept')}</TableCell>
                <TableCell>{t('stage')}</TableCell>
                <TableCell>{t('baseCalculation')}</TableCell>
                <TableCell align="right">{tf('quantity')}</TableCell>
                <TableCell align="right">{t('tariff')}</TableCell>
                <TableCell align="right">{t('estimated')}</TableCell>
                <TableCell align="right">{t('realCost')}</TableCell>
                <TableCell align="right">{t('adjustment')}</TableCell>
                <TableCell align="right">{t('current')}</TableCell>
                <TableCell align="right">{t('difference')}</TableCell>
                <TableCell>{tf('status')}</TableCell>
                <TableCell>{t('origin')}</TableCell>
                <TableCell align="right">{tf('actions')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {filas.map((fila) => {
                const { editables, annullables, adjustables } = actionsFor(fila);
                const isOpen = expanded.has(fila.key);
                const canShowEdit = canEdit && editables.length === 1;
                const canShowAnnull = canAnnull && annullables.length === 1;
                const canShowAdjust = canAdjust && adjustables.length === 1;
                const hasActions = canShowEdit || canShowAnnull || canShowAdjust;
                const state = activeChip(fila);

                return (
                  <Fragment key={fila.key}>
                    <TableRow hover>
                      <TableCell>
                        <Stack spacing={0.25}>
                          <Typography variant="body2" sx={{ fontWeight: 600 }}>
                            {fila.conceptoNombre}
                          </Typography>
                          <Typography variant="caption" color="text.secondary">
                            {[fila.presentacionNombre, fila.tipoCafeNombre]
                              .filter(Boolean)
                              .join(' / ') || t('sharedCost')}
                          </Typography>
                          {fila.advertencia ? (
                            <Typography variant="caption" color="warning.main">
                              {fila.advertencia}
                            </Typography>
                          ) : null}
                        </Stack>
                      </TableCell>
                      <TableCell>{t(etapaCostoKey(fila.etapa))}</TableCell>
                      <TableCell>{baseLabel(fila)}</TableCell>
                      <TableCell align="right">
                        {fila.baseCantidad == null
                          ? '-'
                          : formatNumber(locale, fila.baseCantidad)}
                      </TableCell>
                      <TableCell align="right">{tarifaLabel(fila)}</TableCell>
                      <TableCell align="right">{formatCop(locale, fila.estimado)}</TableCell>
                      <TableCell align="right">{formatCop(locale, fila.real)}</TableCell>
                      <TableCell align="right">{formatCop(locale, fila.ajuste)}</TableCell>
                      <TableCell align="right">{formatCop(locale, fila.vigente)}</TableCell>
                      <TableCell align="right">{formatCop(locale, fila.diferencia)}</TableCell>
                      <TableCell>
                        {fila.filas.length === 0 ? (
                          '—'
                        ) : (
                          <Chip
                            size="small"
                            color={estadoCostoColor(state)}
                            label={t(estadoCostoKey(state))}
                          />
                        )}
                      </TableCell>
                      <TableCell>{originLabel(fila)}</TableCell>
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
                          {canShowAdjust ? (
                            <Button
                              size="small"
                              color="warning"
                              onClick={() => onAdjust(adjustables[0])}
                            >
                              {t('adjustCost')}
                            </Button>
                          ) : null}
                          {!hasActions && fila.filas.length > 0 ? (
                            <Tooltip title={t('relatedRows', { count: fila.filas.length })}>
                              <IconButton
                                size="small"
                                onClick={() => toggle(fila.key)}
                                aria-label={t('relatedRows', { count: fila.filas.length })}
                              >
                                {isOpen ? <ExpandLessIcon /> : <ExpandMoreIcon />}
                              </IconButton>
                            </Tooltip>
                          ) : fila.filas.length > 1 ? (
                            <IconButton
                              size="small"
                              onClick={() => toggle(fila.key)}
                              aria-label={t('relatedRows', { count: fila.filas.length })}
                            >
                              {isOpen ? <ExpandLessIcon /> : <ExpandMoreIcon />}
                            </IconButton>
                          ) : null}
                        </Stack>
                      </TableCell>
                    </TableRow>
                    <TableRow>
                      <TableCell colSpan={13} sx={{ py: 0, borderBottom: isOpen ? undefined : 0 }}>
                        <Collapse in={isOpen} timeout="auto" unmountOnExit>
                          <Box sx={{ py: 1.5 }}>
                            <Typography variant="caption" color="text.secondary">
                              {t('relatedRows', { count: fila.filas.length })}
                            </Typography>
                            <Table size="small">
                              <TableHead>
                                <TableRow>
                                  <TableCell>{t('type')}</TableCell>
                                  <TableCell>{t('origin')}</TableCell>
                                  <TableCell align="right">{t('amount')}</TableCell>
                                  <TableCell>{t('costDate')}</TableCell>
                                  <TableCell>{tf('status')}</TableCell>
                                  <TableCell>{t('reference')}</TableCell>
                                  <TableCell align="right">{tf('actions')}</TableCell>
                                </TableRow>
                              </TableHead>
                              <TableBody>
                                {fila.filas.map((costo) => {
                                  const options = { loteTieneVentas, esLoteHistorico };
                                  return (
                                    <TableRow key={costo.costoLoteId}>
                                      <TableCell>{t(tipoCosteoKey(costo.tipoCosteo))}</TableCell>
                                      <TableCell>{t(origenCostoKey(costo.origenCosto))}</TableCell>
                                      <TableCell align="right">
                                        {formatCop(locale, costo.monto)}
                                      </TableCell>
                                      <TableCell>{costo.fechaCosto.slice(0, 10)}</TableCell>
                                      <TableCell>
                                        <Chip
                                          size="small"
                                          color={estadoCostoColor(costo.estadoCosto)}
                                          label={t(estadoCostoKey(costo.estadoCosto))}
                                        />
                                      </TableCell>
                                      <TableCell>
                                        {costo.referenciaDocumento ||
                                          costo.proveedorNombre ||
                                          costo.observacion ||
                                          '-'}
                                      </TableCell>
                                      <TableCell align="right">
                                        <Stack
                                          direction="row"
                                          spacing={0.5}
                                          justifyContent="flex-end"
                                        >
                                          {canEdit && esCostoEditable(costo, options) ? (
                                            <Button size="small" onClick={() => onEdit(costo)}>
                                              {t('editCost')}
                                            </Button>
                                          ) : null}
                                          {canAnnull && esCostoAnulable(costo, options) ? (
                                            <Button
                                              size="small"
                                              color="error"
                                              onClick={() => onAnnull(costo)}
                                            >
                                              {t('annulCost')}
                                            </Button>
                                          ) : null}
                                          {canAdjust && esCostoAjustable(costo, options) ? (
                                            <Button
                                              size="small"
                                              color="warning"
                                              onClick={() => onAdjust(costo)}
                                            >
                                              {t('adjustCost')}
                                            </Button>
                                          ) : null}
                                        </Stack>
                                      </TableCell>
                                    </TableRow>
                                  );
                                })}
                              </TableBody>
                            </Table>
                          </Box>
                        </Collapse>
                      </TableCell>
                    </TableRow>
                  </Fragment>
                );
              })}
            </TableBody>
          </Table>
        </TableContainer>
      </CardContent>
    </Card>
  );
}
