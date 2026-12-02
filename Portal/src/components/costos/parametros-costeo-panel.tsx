'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { getParametros, updateParametros } from '@/lib/costos/api';
import {
  parseDecimalInput,
  toDateInput,
  validateParametroCosteoInput,
} from '@/lib/costos/operations';
import type {
  ParametroCosteoFormValues,
  ParametroCosteoPayload,
} from '@/lib/costos/types';

export type ParametrosCosteoPanelProps = {
  canView: boolean;
  canEdit: boolean;
};

const emptyValues: ParametroCosteoFormValues = {
  margenObjetivoPorcentaje: '',
  diasAlertaCostoPendiente: '',
  umbralVariacionPorcentaje: '',
  fechaInicioCosteo: '',
};

export function ParametrosCosteoPanel({
  canView,
  canEdit,
}: ParametrosCosteoPanelProps) {
  const tc = useTranslations('common');
  const t = useTranslations('costos');

  const [values, setValues] = useState<ParametroCosteoFormValues>(emptyValues);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const errors = submitted ? validateParametroCosteoInput(values) : {};

  async function loadParametros() {
    if (!canView) return;

    setLoading(true);
    setError(null);
    try {
      const parametros = await getParametros();
      setValues({
        margenObjetivoPorcentaje: String(parametros.margenObjetivoPorcentaje),
        diasAlertaCostoPendiente: String(parametros.diasAlertaCostoPendiente),
        umbralVariacionPorcentaje: String(parametros.umbralVariacionPorcentaje),
        fechaInicioCosteo: toDateInput(parametros.fechaInicioCosteo),
      });
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorLoadingParametros'),
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void loadParametros();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView]);

  function update<K extends keyof ParametroCosteoFormValues>(
    key: K,
    value: ParametroCosteoFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  function fieldError(code: string | undefined) {
    if (!code) return undefined;
    const keyByCode: Record<string, string> = {
      required: 'errorRequired',
      invalid: 'errorInvalid',
      percentageRange: 'errorPercentageRange',
      maxDecimals: 'errorMaxDecimals',
    };
    return t(keyByCode[code] ?? 'errorInvalid');
  }

  async function submit() {
    if (!canEdit || saving) return;

    setSubmitted(true);
    setSuccess(null);
    setError(null);

    if (Object.keys(validateParametroCosteoInput(values)).length > 0) {
      setError(t('fieldRequired'));
      return;
    }

    const payload: ParametroCosteoPayload = {
      margenObjetivoPorcentaje: parseDecimalInput(values.margenObjetivoPorcentaje) ?? 0,
      diasAlertaCostoPendiente: Number(values.diasAlertaCostoPendiente),
      umbralVariacionPorcentaje:
        parseDecimalInput(values.umbralVariacionPorcentaje) ?? 0,
      fechaInicioCosteo: values.fechaInicioCosteo,
    };

    setSaving(true);
    try {
      await updateParametros(payload);
      setSuccess(t('parametrosSaved'));
      setSubmitted(false);
      await loadParametros();
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : t('errorSavingParametros'),
      );
    } finally {
      setSaving(false);
    }
  }

  if (!canView) {
    return <Alert severity="info">{t('noPermission')}</Alert>;
  }

  return (
    <Card variant="outlined">
      <CardHeader title={t('parametrosTitle')} subheader={t('parametrosSubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {success ? (
            <Alert severity="success" onClose={() => setSuccess(null)}>
              {success}
            </Alert>
          ) : null}
          {error ? <Alert severity="error">{error}</Alert> : null}

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : (
            <>
              {!canEdit ? (
                <Alert severity="info">{t('parametrosNoPermission')}</Alert>
              ) : null}

              <Stack direction={{ xs: 'column', md: 'row' }} spacing={2}>
                <TextField
                  type="number"
                  label={t('margenObjetivo')}
                  value={values.margenObjetivoPorcentaje}
                  onChange={(event) =>
                    update('margenObjetivoPorcentaje', event.target.value)
                  }
                  error={Boolean(errors.margenObjetivoPorcentaje)}
                  helperText={
                    fieldError(errors.margenObjetivoPorcentaje) ??
                    (errors.margenObjetivoPorcentaje ? t('margenInvalid') : undefined)
                  }
                  disabled={saving || !canEdit}
                  fullWidth
                  slotProps={{ htmlInput: { min: 0, max: 100, step: '0.0001' } }}
                />
                <TextField
                  type="number"
                  label={t('diasAlerta')}
                  value={values.diasAlertaCostoPendiente}
                  onChange={(event) =>
                    update('diasAlertaCostoPendiente', event.target.value)
                  }
                  error={Boolean(errors.diasAlertaCostoPendiente)}
                  helperText={
                    fieldError(errors.diasAlertaCostoPendiente) ??
                    (errors.diasAlertaCostoPendiente ? t('diasInvalid') : undefined)
                  }
                  disabled={saving || !canEdit}
                  fullWidth
                  slotProps={{ htmlInput: { min: 1, max: 365, step: 1 } }}
                />
                <TextField
                  type="number"
                  label={t('umbralVariacion')}
                  value={values.umbralVariacionPorcentaje}
                  onChange={(event) =>
                    update('umbralVariacionPorcentaje', event.target.value)
                  }
                  error={Boolean(errors.umbralVariacionPorcentaje)}
                  helperText={
                    fieldError(errors.umbralVariacionPorcentaje) ??
                    (errors.umbralVariacionPorcentaje ? t('umbralInvalid') : undefined)
                  }
                  disabled={saving || !canEdit}
                  fullWidth
                  slotProps={{ htmlInput: { min: 0, max: 100, step: '0.0001' } }}
                />
                <TextField
                  type="date"
                  label={t('fechaInicioCosteo')}
                  value={values.fechaInicioCosteo}
                  onChange={(event) => update('fechaInicioCosteo', event.target.value)}
                  error={Boolean(errors.fechaInicioCosteo)}
                  helperText={
                    fieldError(errors.fechaInicioCosteo) ??
                    (errors.fechaInicioCosteo ? t('fechaInicioRequired') : undefined)
                  }
                  disabled={saving || !canEdit}
                  fullWidth
                  slotProps={{ inputLabel: { shrink: true } }}
                />
              </Stack>

              <Stack direction="row" justifyContent="flex-end">
                <Button
                  variant="contained"
                  onClick={() => void submit()}
                  disabled={saving || !canEdit}
                >
                  {saving ? t('saving') : t('saveParametros')}
                </Button>
              </Stack>
            </>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}
