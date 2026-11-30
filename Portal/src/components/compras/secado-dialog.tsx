'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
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
  COMPRAS_CAFE_PATH,
  OBSERVACION_MAX_LENGTH,
  calcularReduccionSecado,
  formatKg,
  formatPorcentaje,
  parseDecimalInput,
  type CompraCafeDetalle,
} from '@/lib/compras/cafe';
import {
  buildSecadoCafePayload,
  todayIsoUtc,
  validateSecadoCafeInput,
  type SecadoCafeFieldError,
  type SecadoCafeFormValues,
} from '@/lib/compras/operations';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type SecadoDialogProps = {
  open: boolean;
  compra: CompraCafeDetalle | null;
  onClose: () => void;
  onRegistered: (compra: CompraCafeDetalle) => void;
};

export function SecadoDialog({
  open,
  compra,
  onClose,
  onRegistered,
}: SecadoDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [fechaRecoleccion, setFechaRecoleccion] = useState('');
  const [fechaPesajeFinal, setFechaPesajeFinal] = useState(todayIsoUtc());
  const [pesoFinalKg, setPesoFinalKg] = useState('');
  const [observacion, setObservacion] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const values: SecadoCafeFormValues = {
    fechaRecoleccion,
    pesoFinalKg,
    fechaPesajeFinal,
    observacion,
  };
  const errors = submitted
    ? validateSecadoCafeInput(values, {
        pesoInicialKg: compra?.pesoInicialKg ?? 0,
      })
    : {};

  useEffect(() => {
    if (!open) return;

    setFechaRecoleccion('');
    setFechaPesajeFinal(todayIsoUtc());
    setPesoFinalKg('');
    setObservacion('');
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [open, compra?.compraCafeId]);

  const pesoFinal = parseDecimalInput(pesoFinalKg);
  const preview =
    compra && pesoFinal !== null && pesoFinal > 0 && pesoFinal <= compra.pesoInicialKg
      ? calcularReduccionSecado(compra.pesoInicialKg, pesoFinal)
      : null;

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  function fieldErrorText(
    field: keyof SecadoCafeFormValues,
    error?: SecadoCafeFieldError,
  ): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'required':
        if (field === 'fechaRecoleccion') return tco('dryingDateRequired');
        if (field === 'pesoFinalKg') return tco('dryingWeightRequired');
        return tco('validationErrorSummary');
      case 'invalidDate':
        return tco('invalidDate');
      case 'futureDate':
        return field === 'fechaRecoleccion'
          ? tco('dryingDateFuture')
          : tco('dryingWeighingFuture');
      case 'invalidWeight':
        return tco('dryingWeightInvalid');
      case 'tooManyDecimals':
        return tco('dryingWeightTooManyDecimals');
      case 'greaterThanInitial':
        return tco('dryingWeightGreaterThanInitial');
      case 'beforeRecoleccion':
        return tco('dryingWeighingBeforeHarvest');
      case 'maxLength':
        return tco('fieldTooLong', { max: OBSERVACION_MAX_LENGTH });
      default:
        return tco('validationErrorSummary');
    }
  }

  async function submit() {
    if (saving || !compra) return;

    setSubmitted(true);
    setDialogError(null);

    if (!compra.requiereSecadoAplicado) {
      setDialogError(tco('dryingNotAvailable'));
      return;
    }

    if (compra.secado) {
      setDialogError(tco('dryingAlreadyRegistered'));
      return;
    }

    const currentErrors = validateSecadoCafeInput(values, {
      pesoInicialKg: compra.pesoInicialKg,
    });
    if (Object.keys(currentErrors).length > 0) {
      setDialogError(tco('validationErrorSummary'));
      return;
    }

    setSaving(true);

    try {
      const updated = await apiFetch<CompraCafeDetalle>(
        `${COMPRAS_CAFE_PATH}/${compra.compraCafeId}/secado`,
        {
          method: 'POST',
          body: JSON.stringify(buildSecadoCafePayload(values)),
        },
      );

      onRegistered(updated);
      onClose();
    } catch (requestError) {
      setDialogError(
        resolveInventoryError(requestError, tco('errorRegisteringDrying'), {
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
      <DialogTitle>{tco('dryingFormTitle')}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          {compra ? (
            <Box>
              <Typography variant="caption" color="text.secondary">
                {tco('pesoInicialKg')}
              </Typography>
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {formatKg(locale, compra.pesoInicialKg)}
              </Typography>
            </Box>
          ) : null}

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              required
              type="date"
              label={tco('fechaRecoleccion')}
              value={fechaRecoleccion}
              onChange={(event) => setFechaRecoleccion(event.target.value)}
              error={Boolean(errors.fechaRecoleccion)}
              helperText={fieldErrorText('fechaRecoleccion', errors.fechaRecoleccion)}
              disabled={saving}
              fullWidth
              slotProps={{ inputLabel: { shrink: true } }}
            />
            <TextField
              type="date"
              label={tco('fechaPesajeFinal')}
              value={fechaPesajeFinal}
              onChange={(event) => setFechaPesajeFinal(event.target.value)}
              error={Boolean(errors.fechaPesajeFinal)}
              helperText={fieldErrorText('fechaPesajeFinal', errors.fechaPesajeFinal)}
              disabled={saving}
              fullWidth
              slotProps={{ inputLabel: { shrink: true } }}
            />
          </Stack>

          <TextField
            required
            type="number"
            label={tco('pesoFinalKg')}
            value={pesoFinalKg}
            onChange={(event) => setPesoFinalKg(event.target.value)}
            error={Boolean(errors.pesoFinalKg)}
            helperText={
              fieldErrorText('pesoFinalKg', errors.pesoFinalKg) ??
              tco('pesoFinalHelp')
            }
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { min: 0, step: '0.001' } }}
          />

          {preview ? (
            <Card variant="outlined">
              <CardContent>
                <Typography variant="subtitle2" gutterBottom>
                  {tco('dryingReductionPreview')}
                </Typography>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={{ xs: 1, sm: 3 }}>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {tco('dryingReductionKg')}
                    </Typography>
                    <Typography variant="body2" sx={{ fontWeight: 600 }}>
                      {formatKg(locale, preview.kg)}
                    </Typography>
                  </Box>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {tco('dryingReductionPercentage')}
                    </Typography>
                    <Typography variant="body2" sx={{ fontWeight: 600 }}>
                      {formatPorcentaje(locale, preview.porcentaje)}
                    </Typography>
                  </Box>
                </Stack>
              </CardContent>
            </Card>
          ) : null}

          <TextField
            label={tf('observation')}
            value={observacion}
            onChange={(event) => setObservacion(event.target.value)}
            error={Boolean(errors.observacion)}
            helperText={fieldErrorText('observacion', errors.observacion)}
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
          {saving ? tco('registeringDrying') : tco('registerDryingAction')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
