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
import { createTarifa } from '@/lib/costos/api';
import { todayIsoDate } from '@/lib/costos/format';
import {
  validateTarifaConceptoInput,
} from '@/lib/costos/operations';
import type {
  ConceptoCosto,
  EstadoCatalogoCafe,
  TarifaConceptoFormValues,
  TarifaConceptoPayload,
} from '@/lib/costos/types';
import type { PresentacionCafe } from '@/lib/inventario/cafe';

export type TarifaSavedResult = {
  conceptoCostoId: number;
  vigenteDesde: string;
};

export type TarifaCostoDialogProps = {
  open: boolean;
  concepto: ConceptoCosto | null;
  presentaciones: readonly PresentacionCafe[];
  canLoadPresentaciones: boolean;
  onClose: () => void;
  onSaved: (result: TarifaSavedResult) => void;
};

function initialValues(): TarifaConceptoFormValues {
  return {
    presentacionCafeId: '',
    valor: '',
    porcentajeDesperdicio: '0',
    vigenteDesde: todayIsoDate(),
    vigenteHasta: '',
    estado: 1,
    observacion: '',
  };
}

export function TarifaCostoDialog({
  open,
  concepto,
  presentaciones,
  canLoadPresentaciones,
  onClose,
  onSaved,
}: TarifaCostoDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');

  const [values, setValues] = useState<TarifaConceptoFormValues>(initialValues());
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const requiresPresentation = Boolean(concepto?.requierePresentacion);
  const errors = submitted && concepto
    ? validateTarifaConceptoInput(values, {
        requierePresentacion: requiresPresentation,
        baseCalculo: concepto.baseCalculo,
      })
    : {};

  useEffect(() => {
    if (!open) return;
    setValues(initialValues());
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [open, concepto?.conceptoCostoId]);

  function update<K extends keyof TarifaConceptoFormValues>(
    key: K,
    value: TarifaConceptoFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  function fieldError(code: string | undefined) {
    if (!code) return undefined;
    const keyByCode: Record<string, string> = {
      required: 'errorRequired',
      maxLength: 'errorMaxLength',
      invalid: 'errorInvalid',
      percentagePositive: 'errorPercentagePositive',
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
    if (saving || !concepto) return;

    setSubmitted(true);
    setDialogError(null);

    const currentErrors = validateTarifaConceptoInput(values, {
      requierePresentacion: requiresPresentation,
      baseCalculo: concepto.baseCalculo,
    });
    if (Object.keys(currentErrors).length > 0) {
      setDialogError(t('fieldRequired'));
      return;
    }

    const payload: TarifaConceptoPayload = {
      presentacionCafeId: values.presentacionCafeId
        ? Number(values.presentacionCafeId)
        : null,
      valor: Number(values.valor.trim().replace(',', '.')),
      porcentajeDesperdicio: Number(values.porcentajeDesperdicio.trim().replace(',', '.')),
      vigenteDesde: values.vigenteDesde,
      vigenteHasta: values.vigenteHasta || null,
      estado: values.estado as EstadoCatalogoCafe,
      observacion: values.observacion.trim() || null,
    };

    setSaving(true);
    try {
      await createTarifa(concepto.conceptoCostoId, payload);
      onSaved({
        conceptoCostoId: concepto.conceptoCostoId,
        vigenteDesde: payload.vigenteDesde,
      });
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorSavingTarifa'),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>{t('newTarifaTitle')}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}
          {requiresPresentation && !canLoadPresentaciones ? (
            <Alert severity="warning">{t('presentationPermissionMissing')}</Alert>
          ) : null}

          {concepto ? (
            <Alert severity="info">
              {concepto.codigo} · {concepto.nombre}
            </Alert>
          ) : null}

          <FormControl fullWidth error={Boolean(errors.presentacionCafeId)} disabled={saving}>
            <InputLabel id="tarifa-presentacion-label">{t('tarifaPresentation')}</InputLabel>
            <Select
              labelId="tarifa-presentacion-label"
              label={t('tarifaPresentation')}
              value={values.presentacionCafeId}
              onChange={(event: SelectChangeEvent) =>
                update('presentacionCafeId', event.target.value)
              }
            >
              {!requiresPresentation ? (
                <MenuItem value="">{t('presentationNotRequired')}</MenuItem>
              ) : null}
              {presentaciones.map((presentacion) => (
                <MenuItem
                  key={presentacion.presentacionCafeId}
                  value={String(presentacion.presentacionCafeId)}
                >
                  {presentacion.nombre} ({presentacion.codigo})
                </MenuItem>
              ))}
            </Select>
            <FormHelperText>
              {fieldError(errors.presentacionCafeId) ??
                (requiresPresentation ? t('presentationRequired') : undefined)}
            </FormHelperText>
          </FormControl>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              required
              autoFocus
              type="number"
              label={t('tarifaValue')}
              value={values.valor}
              onChange={(event) => update('valor', event.target.value)}
              error={Boolean(errors.valor)}
              helperText={fieldError(errors.valor)}
              disabled={saving}
              fullWidth
              slotProps={{ htmlInput: { min: 0, step: '0.0001' } }}
            />
            <TextField
              required
              type="number"
              label={t('tarifaWaste')}
              value={values.porcentajeDesperdicio}
              onChange={(event) =>
                update('porcentajeDesperdicio', event.target.value)
              }
              error={Boolean(errors.porcentajeDesperdicio)}
              helperText={fieldError(errors.porcentajeDesperdicio)}
              disabled={saving}
              fullWidth
              slotProps={{ htmlInput: { min: 0, max: 100, step: '0.0001' } }}
            />
          </Stack>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              required
              type="date"
              label={t('tarifaFrom')}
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
              label={t('tarifaTo')}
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
            label={t('tarifaObservation')}
            value={values.observacion}
            onChange={(event) => update('observacion', event.target.value)}
            disabled={saving}
            fullWidth
            multiline
            minRows={2}
            slotProps={{ htmlInput: { maxLength: 250 } }}
          />

          <FormControl fullWidth disabled={saving}>
            <InputLabel id="tarifa-estado-label">{tf('status')}</InputLabel>
            <Select
              labelId="tarifa-estado-label"
              label={tf('status')}
              value={String(values.estado)}
              onChange={(event: SelectChangeEvent) =>
                update('estado', Number(event.target.value) as EstadoCatalogoCafe)
              }
            >
              <MenuItem value="1">{t('statusActive')}</MenuItem>
              <MenuItem value="2">{t('statusInactive')}</MenuItem>
            </Select>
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
