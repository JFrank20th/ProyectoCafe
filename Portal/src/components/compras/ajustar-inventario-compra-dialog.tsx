'use client';

import { useEffect, useMemo, useState } from 'react';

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
import { apiFetch } from '@/lib/api/client';
import {
  INVENTARIO_CAFE_PATH,
  formatKg,
  type CompraCafeDetalle,
} from '@/lib/compras/cafe';
import {
  OBSERVACION_MAX_LENGTH,
  buildAjusteInventarioPayload,
  validateAjusteInventarioInput,
  type AjusteInventarioFieldError,
  type AjusteInventarioFormValues,
} from '@/lib/compras/operations';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type AjustarInventarioCompraDialogProps = {
  open: boolean;
  compra: CompraCafeDetalle | null;
  onClose: () => void;
  onAdjusted: (compra: CompraCafeDetalle) => void;
};

export function AjustarInventarioCompraDialog({
  open,
  compra,
  onClose,
  onAdjusted,
}: AjustarInventarioCompraDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [pesoDisponibleObjetivoKg, setPesoDisponibleObjetivoKg] = useState('');
  const [observacion, setObservacion] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const values: AjusteInventarioFormValues = useMemo(
    () => ({ pesoDisponibleObjetivoKg, observacion }),
    [pesoDisponibleObjetivoKg, observacion],
  );
  const errors = submitted ? validateAjusteInventarioInput(values) : {};

  useEffect(() => {
    if (!open) return;

    setPesoDisponibleObjetivoKg(
      compra?.inventario
        ? String(compra.inventario.pesoDisponibleKg)
        : '',
    );
    setObservacion('');
    setSubmitted(false);
    setSaving(false);
    setError(null);
  }, [open, compra?.compraCafeId, compra?.inventario]);

  function fieldErrorText(
    field: keyof AjusteInventarioFormValues,
    fieldError?: AjusteInventarioFieldError,
  ): string | undefined {
    if (!fieldError) return undefined;

    switch (fieldError) {
      case 'required':
        return field === 'observacion'
          ? tco('adjustObservationRequired')
          : tco('adjustWeightRequired');
      case 'invalidWeight':
        return tco('adjustWeightInvalid');
      case 'tooManyDecimals':
        return tco('adjustWeightTooManyDecimals');
      case 'maxLength':
        return tco('fieldTooLong', { max: OBSERVACION_MAX_LENGTH });
      default:
        return tco('validationErrorSummary');
    }
  }

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  async function submit() {
    if (!compra || saving) return;

    setSubmitted(true);
    setError(null);

    const currentErrors = validateAjusteInventarioInput(values);
    if (Object.keys(currentErrors).length > 0) {
      setError(tco('validationErrorSummary'));
      return;
    }

    setSaving(true);
    try {
      const updated = await apiFetch<CompraCafeDetalle>(
        `${INVENTARIO_CAFE_PATH}/${compra.compraCafeId}/ajustes`,
        {
          method: 'POST',
          body: JSON.stringify(buildAjusteInventarioPayload(values)),
        },
      );
      onAdjusted(updated);
      onClose();
    } catch (requestError) {
      setError(
        resolveInventoryError(requestError, tco('errorAdjustingRawMaterial'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        }),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>{tco('adjustRawMaterialTitle')}</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 0.5 }}>
          <Typography variant="body2" color="text.secondary">
            {tco('adjustRawMaterialHelp')}
          </Typography>

          {compra?.inventario ? (
            <Typography variant="body2" fontWeight={600}>
              {tco('adjustRawMaterialCurrentBalance', {
                kg: formatKg(locale, compra.inventario.pesoDisponibleKg),
              })}
            </Typography>
          ) : null}

          {error ? <Alert severity="error">{error}</Alert> : null}

          <TextField
            required
            type="number"
            label={tco('adjustWeightLabel')}
            value={pesoDisponibleObjetivoKg}
            onChange={(event) =>
              setPesoDisponibleObjetivoKg(event.target.value)
            }
            error={Boolean(errors.pesoDisponibleObjetivoKg)}
            helperText={fieldErrorText(
              'pesoDisponibleObjetivoKg',
              errors.pesoDisponibleObjetivoKg,
            )}
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { min: 0, step: '0.001' } }}
          />

          <TextField
            required
            label={tf('observation')}
            value={observacion}
            onChange={(event) => setObservacion(event.target.value)}
            error={Boolean(errors.observacion)}
            helperText={
              fieldErrorText('observacion', errors.observacion) ??
              tco('maxHelp', { max: OBSERVACION_MAX_LENGTH })
            }
            disabled={saving}
            fullWidth
            multiline
            minRows={2}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button
          variant="contained"
          onClick={() => void submit()}
          disabled={saving || !compra}
        >
          {saving
            ? tco('adjustingRawMaterial')
            : tco('adjustRawMaterialSubmit')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
