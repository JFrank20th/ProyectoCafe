'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControl from '@mui/material/FormControl';
import FormHelperText from '@mui/material/FormHelperText';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';

import { useTranslations } from '@/hooks/useTranslations';
import { createReglaComision, updateReglaComision } from '@/lib/costos/api';
import { modalidadComisionKey } from '@/lib/costos/operations';
import type { EstadoCatalogoCafe } from '@/lib/costos/types';
import {
  MODALIDAD_COMISION_OPTIONS,
  esModalidadPorcentual,
  reglaComisionToFormValues,
  validateReglaComisionInput,
  type ModalidadComision,
  type ReglaComision,
  type ReglaComisionFormValues,
  type ReglaComisionPayload,
} from '@/lib/ventas/comisiones';

export type ReglaSavedResult = {
  id: number;
  nombre: string;
  created: boolean;
};

export type ReglaComisionDialogProps = {
  open: boolean;
  item: ReglaComision | null;
  onClose: () => void;
  onSaved: (result: ReglaSavedResult) => void;
};

export function ReglaComisionDialog({
  open,
  item,
  onClose,
  onSaved,
}: ReglaComisionDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');

  const [values, setValues] = useState<ReglaComisionFormValues>(() =>
    reglaComisionToFormValues(null),
  );
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const errors = submitted ? validateReglaComisionInput(values) : {};
  const modalidadNumero = Number(values.modalidad) as ModalidadComision;
  const percentage = esModalidadPorcentual(modalidadNumero);

  useEffect(() => {
    if (!open) return;
    setValues(reglaComisionToFormValues(item));
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [item, open]);

  function update<K extends keyof ReglaComisionFormValues>(
    key: K,
    value: ReglaComisionFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  function fieldError(code: string | undefined) {
    if (!code) return undefined;
    const keyByCode: Record<string, string> = {
      required: 'errorRequired',
      maxLength: 'errorMaxLength',
      invalid: 'errorInvalid',
      percentageRange: 'errorPercentageRange',
      maxDecimals: 'errorMaxDecimals',
      dateRange: 'errorDateRange',
    };
    return t(keyByCode[code] ?? 'errorInvalid');
  }

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  async function submit() {
    if (saving) return;

    setSubmitted(true);
    setDialogError(null);

    if (Object.keys(validateReglaComisionInput(values)).length > 0) {
      setDialogError(t('fieldRequired'));
      return;
    }

    const payload: ReglaComisionPayload = {
      nombre: values.nombre.trim(),
      modalidad: Number(values.modalidad) as ModalidadComision,
      valor: Number(values.valor.trim().replace(',', '.')),
      vigenteDesde: values.vigenteDesde,
      vigenteHasta: values.vigenteHasta || null,
      estado: values.estado as EstadoCatalogoCafe,
      observacion: values.observacion.trim() || null,
    };

    setSaving(true);
    try {
      if (item) {
        await updateReglaComision(item.reglaComisionId, payload);
        onSaved({ id: item.reglaComisionId, nombre: payload.nombre, created: false });
      } else {
        const created = await createReglaComision(payload);
        onSaved({ id: created.reglaComisionId, nombre: payload.nombre, created: true });
      }
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorSavingRegla'),
      );
    } finally {
      setSaving(false);
    }
  }

  const valueHelp = percentage
    ? t('ruleValuePercentHelp')
    : modalidadNumero === 2
      ? t('ruleValueFixedHelp')
      : modalidadNumero === 3
        ? t('ruleValueUnitHelp')
        : t('ruleValueProfitHelp');

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>{item ? t('editReglaTitle') : t('newReglaTitle')}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <TextField
            autoFocus
            required
            label={t('ruleName')}
            value={values.nombre}
            onChange={(event) => update('nombre', event.target.value)}
            error={Boolean(errors.nombre)}
            helperText={fieldError(errors.nombre)}
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { maxLength: 150 } }}
          />

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <FormControl fullWidth error={Boolean(errors.modalidad)} disabled={saving}>
              <InputLabel id="regla-modalidad-label">{t('ruleModality')}</InputLabel>
              <Select
                labelId="regla-modalidad-label"
                label={t('ruleModality')}
                value={String(values.modalidad)}
                onChange={(event: SelectChangeEvent) =>
                  update('modalidad', Number(event.target.value))
                }
              >
                {MODALIDAD_COMISION_OPTIONS.map((option) => (
                  <MenuItem key={option} value={String(option)}>
                    {t(modalidadComisionKey(option))}
                  </MenuItem>
                ))}
              </Select>
              <FormHelperText>{fieldError(errors.modalidad)}</FormHelperText>
            </FormControl>

            <TextField
              required
              type="number"
              label={t('ruleValue')}
              value={values.valor}
              onChange={(event) => update('valor', event.target.value)}
              error={Boolean(errors.valor)}
              helperText={fieldError(errors.valor) ?? valueHelp}
              disabled={saving}
              fullWidth
              slotProps={{ htmlInput: { min: 0, step: '0.0001' } }}
            />
          </Stack>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              required
              type="date"
              label={t('ruleFrom')}
              value={values.vigenteDesde}
              onChange={(event) => update('vigenteDesde', event.target.value)}
              error={Boolean(errors.vigenteDesde)}
              helperText={fieldError(errors.vigenteDesde)}
              disabled={saving}
              fullWidth
              slotProps={{ inputLabel: { shrink: true } }}
            />
            <TextField
              type="date"
              label={t('ruleTo')}
              value={values.vigenteHasta}
              onChange={(event) => update('vigenteHasta', event.target.value)}
              error={Boolean(errors.vigenteHasta)}
              helperText={fieldError(errors.vigenteHasta)}
              disabled={saving}
              fullWidth
              slotProps={{ inputLabel: { shrink: true } }}
            />
          </Stack>

          <TextField
            label={t('ruleObservation')}
            value={values.observacion}
            onChange={(event) => update('observacion', event.target.value)}
            error={Boolean(errors.observacion)}
            helperText={fieldError(errors.observacion)}
            disabled={saving}
            fullWidth
            multiline
            minRows={2}
            slotProps={{ htmlInput: { maxLength: 250 } }}
          />

          <FormControl fullWidth error={Boolean(errors.estado)} disabled={saving}>
            <InputLabel id="regla-estado-label">{tf('status')}</InputLabel>
            <Select
              labelId="regla-estado-label"
              label={tf('status')}
              value={String(values.estado)}
              onChange={(event: SelectChangeEvent) =>
                update('estado', Number(event.target.value) as EstadoCatalogoCafe)
              }
            >
              <MenuItem value="1">{t('statusActive')}</MenuItem>
              <MenuItem value="2">{t('statusInactive')}</MenuItem>
            </Select>
            <FormHelperText>{fieldError(errors.estado)}</FormHelperText>
          </FormControl>
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button variant="contained" onClick={() => void submit()} disabled={saving}>
          {saving ? t('saving') : tc('save')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
