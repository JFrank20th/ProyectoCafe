'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Autocomplete from '@mui/material/Autocomplete';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import {
  actualizarCostoLote,
  registrarCostoLote,
} from '@/lib/costos/api';
import {
  buildCostoLotePayload,
  defaultCostoLoteValues,
  normalizarMontoInput,
  validateCostoLoteInput,
  type CostoLoteFieldError,
  type CostoLoteFormErrors,
  type CostoLoteFormValues,
  type CostoLoteRegistro,
} from '@/lib/costos/lote';

export type CostoLoteDialogProps = {
  open: boolean;
  loteId: number;
  sugerencias: readonly string[];
  editing: CostoLoteRegistro | null;
  postSale?: boolean;
  onClose: () => void;
  onSaved: () => void;
};

export function CostoLoteDialog({
  open,
  loteId,
  sugerencias,
  editing,
  postSale = false,
  onClose,
  onSaved,
}: CostoLoteDialogProps) {
  const tc = useTranslations('common');
  const t = useTranslations('costos');

  const [values, setValues] = useState<CostoLoteFormValues>(() =>
    defaultCostoLoteValues({ editing }),
  );
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const errors: CostoLoteFormErrors = submitted
    ? validateCostoLoteInput(values)
    : {};

  useEffect(() => {
    if (!open) return;
    setValues(defaultCostoLoteValues({ editing }));
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [editing, open]);

  function errorText(code: CostoLoteFieldError | undefined): string | undefined {
    if (!code) return undefined;
    const keyByCode: Record<CostoLoteFieldError, string> = {
      required: 'errorRequired',
      invalid: 'errorInvalid',
      maxLength: 'errorMaxLength',
      maxDecimals: 'errorAmountMaxDecimals',
      amountRequired: 'errorAmountRequired',
      amountInvalid: 'errorAmountInvalid',
      dateBeforeProduction: 'errorDateBeforeProduction',
      futureDate: 'errorFutureDate',
    };
    return t(keyByCode[code]);
  }

  function update<K extends keyof CostoLoteFormValues>(
    key: K,
    value: CostoLoteFormValues[K],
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

    const currentErrors = validateCostoLoteInput(values);
    if (Object.keys(currentErrors).length > 0) {
      setDialogError(t('validationErrorSummary'));
      return;
    }

    setSaving(true);
    try {
      const payload = buildCostoLotePayload(values);
      if (editing) {
        await actualizarCostoLote(loteId, editing.costoLoteId, payload);
      } else {
        await registrarCostoLote(loteId, payload);
      }
      onSaved();
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorSavingCosto'),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>
        {editing
          ? t('costDialogEditTitle')
          : postSale
            ? t('postSaleCostDialogTitle')
            : t('costDialogCreateTitle')}
      </DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Typography variant="body2" color="text.secondary">
            {postSale && !editing
              ? t('postSaleCostDialogSubtitle')
              : t('costDialogSubtitle')}
          </Typography>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <Autocomplete
            freeSolo
            fullWidth
            options={sugerencias}
            value={values.concepto}
            inputValue={values.concepto}
            onChange={(_event, newValue) => {
              update('concepto', typeof newValue === 'string' ? newValue : '');
            }}
            onInputChange={(_event, newInputValue) => {
              update('concepto', newInputValue);
            }}
            renderInput={(params) => (
              <TextField
                {...params}
                required
                label={t('costConcept')}
                placeholder={t('conceptPlaceholder')}
                error={Boolean(errors.concepto)}
                helperText={errorText(errors.concepto)}
              />
            )}
          />

          <TextField
            fullWidth
            required
            label={t('costAmount')}
            value={values.monto}
            onChange={(event) => update('monto', normalizarMontoInput(event.target.value))}
            error={Boolean(errors.monto)}
            helperText={errorText(errors.monto)}
            inputProps={{ inputMode: 'decimal' }}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button variant="contained" onClick={() => void submit()} disabled={saving}>
          {saving
            ? t('saving')
            : editing
              ? t('save')
              : postSale
                ? t('registerPostSaleExpense')
                : t('registerCost')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
