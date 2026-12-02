'use client';

import { useEffect, useMemo, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { getConceptos, getTarifas } from '@/lib/costos/api';
import {
  formatCop,
  formatFecha,
  formatPorcentaje,
  todayIsoDate,
} from '@/lib/costos/format';
import {
  estadoCatalogoColor,
  estadoCatalogoKey,
  sortTarifasPorVigencia,
  toDateInput,
} from '@/lib/costos/operations';
import {
  esBasePorcentual,
  type ConceptoCosto,
  type TarifaConcepto,
} from '@/lib/costos/types';
import type { PresentacionCafe } from '@/lib/inventario/cafe';

import {
  TarifaCostoDialog,
  type TarifaSavedResult,
} from './tarifa-costo-dialog';

export type TarifasCostoPanelProps = {
  canView: boolean;
  canCreate: boolean;
  canLoadPresentaciones: boolean;
};

export function TarifasCostoPanel({
  canView,
  canCreate,
  canLoadPresentaciones,
}: TarifasCostoPanelProps) {
  const tc = useTranslations('common');
  const t = useTranslations('costos');
  const locale = useLocale();

  const [conceptos, setConceptos] = useState<ConceptoCosto[]>([]);
  const [presentaciones, setPresentaciones] = useState<PresentacionCafe[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [tarifas, setTarifas] = useState<TarifaConcepto[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [dialogOpen, setDialogOpen] = useState(false);

  const selectedConcepto = useMemo(
    () => conceptos.find((item) => String(item.conceptoCostoId) === selectedId) ?? null,
    [conceptos, selectedId],
  );

  async function loadConceptos() {
    if (!canView) return;
    try {
      const list = await getConceptos();
      setConceptos(list);
      setSelectedId((current) => {
        if (current && list.some((item) => String(item.conceptoCostoId) === current)) {
          return current;
        }
        return list[0] ? String(list[0].conceptoCostoId) : '';
      });
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorLoadingConceptos'),
      );
    }
  }

  async function loadTarifas(conceptoId: string) {
    if (!canView || !conceptoId) {
      setTarifas([]);
      return;
    }

    setLoading(true);
    setError(null);
    try {
      const list = await getTarifas(Number(conceptoId));
      setTarifas(sortTarifasPorVigencia(list));
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorLoadingTarifas'),
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadConceptos();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView]);

  useEffect(() => {
    void loadTarifas(selectedId);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedId]);

  useEffect(() => {
    if (!canView || !canLoadPresentaciones) return;

    void apiFetch<PresentacionCafe[]>('/api/v1/inventario/presentaciones')
      .then(setPresentaciones)
      .catch(() => {
        // El catálogo es opcional para consultar; el diálogo avisa si falta.
      });
  }, [canView, canLoadPresentaciones]);

  function onSaved(result: TarifaSavedResult) {
    setSuccess(
      t('tarifaCreated', { date: formatFecha(locale, result.vigenteDesde) }),
    );
    void loadTarifas(String(result.conceptoCostoId));
  }

  if (!canView) {
    return <Alert severity="info">{t('noPermission')}</Alert>;
  }

  const today = todayIsoDate();

  return (
    <Card variant="outlined">
      <CardHeader
        title={t('tarifasTitle')}
        subheader={t('tarifasSubtitle')}
        action={
          <Button
            variant="contained"
            size="small"
            onClick={() => setDialogOpen(true)}
            disabled={!canCreate || !selectedConcepto}
          >
            {t('newTarifa')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {success ? (
            <Alert severity="success" onClose={() => setSuccess(null)}>
              {success}
            </Alert>
          ) : null}
          {error ? <Alert severity="error">{error}</Alert> : null}

          <FormControl fullWidth size="small">
            <InputLabel id="tarifas-concepto-label">{t('selectConcepto')}</InputLabel>
            <Select
              labelId="tarifas-concepto-label"
              label={t('selectConcepto')}
              value={selectedId}
              onChange={(event: SelectChangeEvent) => setSelectedId(event.target.value)}
            >
              {conceptos.map((concepto) => (
                <MenuItem key={concepto.conceptoCostoId} value={String(concepto.conceptoCostoId)}>
                  {concepto.codigo} · {concepto.nombre}
                </MenuItem>
              ))}
            </Select>
          </FormControl>

          {!selectedConcepto ? (
            <Alert severity="info">{t('noConceptSelected')}</Alert>
          ) : loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : tarifas.length === 0 ? (
            <Alert severity="info">{t('noTarifas')}</Alert>
          ) : (
            <>
              <Typography variant="body2" color="text.secondary">
                {t('tarifasCount', { count: tarifas.length })}
              </Typography>
              <TableContainer>
                <Table size="small" sx={{ minWidth: 900 }}>
                  <TableHead>
                    <TableRow>
                      <TableCell>{t('tarifaPresentation')}</TableCell>
                      <TableCell align="right">{t('tarifaValue')}</TableCell>
                      <TableCell align="right">{t('tarifaWaste')}</TableCell>
                      <TableCell>{t('tarifaFrom')}</TableCell>
                      <TableCell>{t('tarifaTo')}</TableCell>
                      <TableCell>{t('commissionStatus')}</TableCell>
                      <TableCell>{t('tarifaObservation')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {tarifas.map((tarifa) => {
                      const desde = toDateInput(tarifa.vigenteDesde);
                      const hasta = toDateInput(tarifa.vigenteHasta);
                      const future = desde > today;
                      const expired = Boolean(hasta && hasta < today);
                      const vigenciaKey =
                        tarifa.estado !== 1
                          ? estadoCatalogoKey(tarifa.estado)
                          : future
                            ? 'tarifaFuture'
                            : expired
                              ? 'tarifaExpired'
                              : 'tarifaCurrent';
                      const vigenciaColor =
                        tarifa.estado !== 1
                          ? estadoCatalogoColor(tarifa.estado)
                          : future
                            ? 'info'
                            : expired
                              ? 'default'
                              : 'success';

                      return (
                        <TableRow key={tarifa.tarifaConceptoId} hover>
                          <TableCell>
                            {tarifa.presentacionNombre ?? t('presentationNotRequired')}
                          </TableCell>
                          <TableCell align="right">
                            {esBasePorcentual(selectedConcepto.baseCalculo)
                              ? formatPorcentaje(locale, tarifa.valor, 4)
                              : formatCop(locale, tarifa.valor, 4)}
                          </TableCell>
                          <TableCell align="right">
                            {formatPorcentaje(locale, tarifa.porcentajeDesperdicio)}
                          </TableCell>
                          <TableCell>{formatFecha(locale, tarifa.vigenteDesde)}</TableCell>
                          <TableCell>{formatFecha(locale, tarifa.vigenteHasta)}</TableCell>
                          <TableCell>
                            <Chip
                              size="small"
                              color={vigenciaColor}
                              label={t(vigenciaKey)}
                            />
                          </TableCell>
                          <TableCell>{tarifa.observacion ?? '—'}</TableCell>
                        </TableRow>
                      );
                    })}
                  </TableBody>
                </Table>
              </TableContainer>
            </>
          )}
        </Stack>
      </CardContent>

      <TarifaCostoDialog
        open={dialogOpen}
        concepto={selectedConcepto}
        presentaciones={presentaciones}
        canLoadPresentaciones={canLoadPresentaciones}
        onClose={() => setDialogOpen(false)}
        onSaved={onSaved}
      />
    </Card>
  );
}
