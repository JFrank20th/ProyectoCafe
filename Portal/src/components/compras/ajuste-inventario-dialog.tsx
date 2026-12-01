'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  INVENTARIO_CAFE_PATH,
  OBSERVACION_MAX_LENGTH,
  formatKg,
  type InventarioCompraCafeDetalle,
  type InventarioCompraCafeResumen,
} from '@/lib/compras/cafe';
import {
  buildAjusteInventarioPayload,
  validateAjusteInventarioInput,
  type AjusteInventarioFieldError,
  type AjusteInventarioFormValues,
} from '@/lib/compras/operations';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type AjusteInventarioTarget = {
  compraCafeId: number;
  numeroCompra: number;
  inventario: InventarioCompraCafeResumen | null;
};

export type AjusteInventarioDialogProps = {
  open: boolean;
  compra: AjusteInventarioTarget | null;
  onClose: () => void;
  onAdjusted: (inventario: InventarioCompraCafeDetalle) => void;
};

export function AjusteInventarioDialog({
  open,
  compra,
  onClose,
  onAdjusted,
}: AjusteInventarioDialogProps) {
  const tc = useTranslations('common');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [tipoMovimiento, setTipoMovimiento] = useState('5');
  const [pesoKg, setPesoKg] = useState('');
  const [observacion, setObservacion] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const disponible = compra?.inventario?.pesoDisponibleKg ?? 0;
  const values: AjusteInventarioFormValues = {
    tipoMovimiento,
    pesoKg,
    observacion,
  };
  const errors = submitted
    ? validateAjusteInventarioInput(values, { pesoDisponibleKg: disponible })
    : {};

  useEffect(() => {
    if (!open) return;

    setTipoMovimiento('5');
    setPesoKg('');
    setObservacion('');
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [open, compra?.compraCafeId]);

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  function fieldErrorText(
    field: keyof AjusteInventarioFormValues,
    error?: AjusteInventarioFieldError,
  ): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'required':
        if (field === 'observacion') return tco('inventoryAdjustmentReasonRequired');
        if (field === 'pesoKg') return tco('inventoryAdjustmentWeightRequired');
        return tco('validationErrorSummary');
      case 'invalidType':
        return tco('inventoryAdjustmentTypeInvalid');
      case 'invalidWeight':
        return tco('inventoryAdjustmentWeightInvalid');
      case 'tooManyDecimals':
        return tco('inventoryAdjustmentWeightTooManyDecimals');
      case 'greaterThanAvailable':
        return tco('inventoryAdjustmentGreaterThanAvailable');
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

    const currentErrors = validateAjusteInventarioInput(values, {
      pesoDisponibleKg: disponible,
    });
    if (Object.keys(currentErrors).length > 0) {
      setDialogError(tco('validationErrorSummary'));
      return;
    }

    setSaving(true);

    try {
      const updated = await apiFetch<InventarioCompraCafeDetalle>(
        `${INVENTARIO_CAFE_PATH}/${compra.compraCafeId}/ajustes`,
        {
          method: 'POST',
          body: JSON.stringify(buildAjusteInventarioPayload(values)),
        },
      );

      onAdjusted(updated);
      onClose();
    } catch (requestError) {
      setDialogError(
        resolveInventoryError(requestError, tco('errorSavingInventoryAdjustment'), {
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
      <DialogTitle>{tco('inventoryAdjustmentTitle')}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          {compra ? (
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3}>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  {tco('detailPurchaseNumber')}
                </Typography>
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  #{compra.numeroCompra}
                </Typography>
              </Box>
              <Box>
                <Typography variant="caption" color="text.secondary">
                  {tco('inventoryAvailableKg')}
                </Typography>
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  {formatKg(locale, disponible)}
                </Typography>
              </Box>
            </Stack>
          ) : null}

          <FormControl fullWidth error={Boolean(errors.tipoMovimiento)}>
            <InputLabel id="ajuste-inventario-tipo-label">
              {tco('inventoryAdjustmentType')}
            </InputLabel>
            <Select
              labelId="ajuste-inventario-tipo-label"
              label={tco('inventoryAdjustmentType')}
              value={tipoMovimiento}
              onChange={(event: SelectChangeEvent) =>
                setTipoMovimiento(event.target.value)
              }
              disabled={saving}
            >
              <MenuItem value="5">{tco('movementPositiveAdjustment')}</MenuItem>
              <MenuItem value="6">{tco('movementNegativeAdjustment')}</MenuItem>
            </Select>
          </FormControl>
          {errors.tipoMovimiento ? (
            <Typography variant="caption" color="error">
              {fieldErrorText('tipoMovimiento', errors.tipoMovimiento)}
            </Typography>
          ) : null}

          <TextField
            required
            type="number"
            label={tco('inventoryAdjustmentWeightKg')}
            value={pesoKg}
            onChange={(event) => setPesoKg(event.target.value)}
            error={Boolean(errors.pesoKg)}
            helperText={fieldErrorText('pesoKg', errors.pesoKg)}
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { min: 0, step: '0.001' } }}
          />

          <TextField
            required
            label={tco('inventoryAdjustmentReason')}
            value={observacion}
            onChange={(event) => setObservacion(event.target.value)}
            error={Boolean(errors.observacion)}
            helperText={
              fieldErrorText('observacion', errors.observacion) ??
              tco('inventoryAdjustmentReasonHelp')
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
          {saving ? tco('saving') : tco('inventoryAdjustmentSave')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
