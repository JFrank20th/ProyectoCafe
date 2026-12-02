'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { registrarAjusteCostoLote } from '@/lib/costos/api';
import { formatCop, formatCostDate, todayIsoDate } from '@/lib/costos/format';
import {
  buildAjusteCostoPayload,
  validateAjusteCostoInput,
  type AjusteCostoFieldError,
  type AjusteCostoFormValues,
  type CostoLoteRegistro,
} from '@/lib/costos/lote';

export type AjusteCostoDialogProps = {
  open: boolean;
  loteId: number;
  costo: CostoLoteRegistro | null;
  fechaProduccion: string;
  onClose: () => void;
  onSaved: () => void;
};

function emptyValues(fechaProduccion: string): AjusteCostoFormValues {
  return {
    monto: '',
    motivo: '',
    fechaCosto: todayIsoDate() < fechaProduccion.slice(0, 10) ? fechaProduccion.slice(0, 10) : todayIsoDate(),
    proveedorNombre: '',
    referenciaDocumento: '',
  };
}

export function AjusteCostoDialog({
  open,
  loteId,
  costo,
  fechaProduccion,
  onClose,
  onSaved,
}: AjusteCostoDialogProps) {
  const tc = useTranslations('common');
  const t = useTranslations('costos');
  const locale = useLocale();
  const [values, setValues] = useState<AjusteCostoFormValues>(() =>
    emptyValues(fechaProduccion),
  );
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const hoy = todayIsoDate();
  const errors = submitted
    ? validateAjusteCostoInput(values, { fechaProduccion, hoy })
    : {};

  useEffect(() => {
    if (!open) return;
    setValues(emptyValues(fechaProduccion));
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [fechaProduccion, open]);

  function errorText(code: AjusteCostoFieldError | undefined): string | undefined {
    if (!code) return undefined;
    const keyByCode: Record<AjusteCostoFieldError, string> = {
      required: 'errorRequired',
      invalid: 'errorInvalid',
      maxLength: 'errorMaxLength',
      maxDecimals: 'errorMaxDecimals',
      presentationRequired: 'errorPresentationRequired',
      tariffRequired: 'errorTariffRequired',
      amountRequired: 'errorAmountRequired',
      amountInvalid: 'errorAmountInvalid',
      dateBeforeProduction: 'errorDateBeforeProduction',
      futureDate: 'errorFutureDate',
      salesRequired: 'errorSalesRequired',
    };
    return t(keyByCode[code]);
  }

  function update<K extends keyof AjusteCostoFormValues>(
    key: K,
    value: AjusteCostoFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  async function submit() {
    if (saving) return;

    setSubmitted(true);
    setDialogError(null);

    const currentErrors = validateAjusteCostoInput(values, { fechaProduccion, hoy });
    if (Object.keys(currentErrors).length > 0) {
      setDialogError(t('validationErrorSummary'));
      return;
    }

    if (!costo) return;

    setSaving(true);
    try {
      await registrarAjusteCostoLote(
        loteId,
        buildAjusteCostoPayload(values, costo.costoLoteId),
      );
      onSaved();
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorSavingAjuste'),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>{t('adjustmentDialogTitle')}</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Typography variant="body2" color="text.secondary">
            {t('adjustmentDialogSubtitle')}
          </Typography>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          {costo ? (
            <Alert severity="info" icon={false}>
              <Stack spacing={0.25}>
                <Typography variant="subtitle2">{costo.conceptoNombreAplicado}</Typography>
                <Typography variant="body2">
                  {formatCostDate(locale, costo.fechaCosto)} ·{' '}
                  {formatCop(locale, costo.monto)}
                </Typography>
              </Stack>
            </Alert>
          ) : null}

          <TextField
            fullWidth
            label={t('adjustmentAmountLabel')}
            value={values.monto}
            onChange={(event) => update('monto', event.target.value)}
            error={Boolean(errors.monto)}
            helperText={errorText(errors.monto)}
            inputProps={{ inputMode: 'decimal' }}
          />

          <TextField
            fullWidth
            required
            multiline
            minRows={2}
            label={t('adjustmentMotiveLabel')}
            value={values.motivo}
            onChange={(event) => update('motivo', event.target.value)}
            error={Boolean(errors.motivo)}
            helperText={errorText(errors.motivo)}
          />

          <TextField
            fullWidth
            type="date"
            label={t('costDate')}
            value={values.fechaCosto}
            onChange={(event) => update('fechaCosto', event.target.value)}
            error={Boolean(errors.fechaCosto)}
            helperText={errorText(errors.fechaCosto)}
            slotProps={{
              inputLabel: { shrink: true },
              htmlInput: { min: fechaProduccion.slice(0, 10), max: hoy },
            }}
          />

          <TextField
            fullWidth
            label={t('costProvider')}
            value={values.proveedorNombre}
            onChange={(event) => update('proveedorNombre', event.target.value)}
            error={Boolean(errors.proveedorNombre)}
            helperText={errorText(errors.proveedorNombre)}
          />

          <TextField
            fullWidth
            label={t('costReference')}
            value={values.referenciaDocumento}
            onChange={(event) => update('referenciaDocumento', event.target.value)}
            error={Boolean(errors.referenciaDocumento)}
            helperText={errorText(errors.referenciaDocumento)}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button variant="contained" color="warning" onClick={() => void submit()} disabled={saving}>
          {saving ? t('saving') : t('saveAdjustment')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
