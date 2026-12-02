'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControl from '@mui/material/FormControl';
import FormControlLabel from '@mui/material/FormControlLabel';
import FormHelperText from '@mui/material/FormHelperText';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Switch from '@mui/material/Switch';
import TextField from '@mui/material/TextField';

import { useTranslations } from '@/hooks/useTranslations';
import {
  createConcepto,
  updateConcepto,
} from '@/lib/costos/api';
import {
  BASE_CALCULO_OPTIONS,
  CATEGORIA_COSTO_OPTIONS,
  ETAPA_COSTO_OPTIONS,
  METODO_DISTRIBUCION_OPTIONS,
  validateConceptoCostoInput,
} from '@/lib/costos/operations';
import {
  baseCalculoKey,
  categoriaCostoKey,
  etapaCostoKey,
  metodoDistribucionKey,
} from '@/lib/costos/types';
import type {
  ConceptoCosto,
  ConceptoCostoFormValues,
  ConceptoCostoPayload,
  EstadoCatalogoCafe,
} from '@/lib/costos/types';

export type ConceptoSavedResult = {
  id: number;
  nombre: string;
  created: boolean;
};

export type ConceptoCostoDialogProps = {
  open: boolean;
  item: ConceptoCosto | null;
  onClose: () => void;
  onSaved: (result: ConceptoSavedResult) => void;
};

function emptyValues(): ConceptoCostoFormValues {
  return {
    codigo: '',
    nombre: '',
    descripcion: '',
    etapa: 1,
    categoria: 1,
    baseCalculo: 2,
    metodoDistribucion: 1,
    requierePresentacion: false,
    generaEstimadoAutomatico: false,
    estado: 1,
    orden: '0',
  };
}

export function ConceptoCostoDialog({
  open,
  item,
  onClose,
  onSaved,
}: ConceptoCostoDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');

  const [values, setValues] = useState<ConceptoCostoFormValues>(emptyValues());
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const editing = item !== null;
  const errors = submitted ? validateConceptoCostoInput(values) : {};

  useEffect(() => {
    if (!open) return;

    if (item) {
      setValues({
        codigo: item.codigo,
        nombre: item.nombre,
        descripcion: item.descripcion ?? '',
        etapa: item.etapa,
        categoria: item.categoria,
        baseCalculo: item.baseCalculo,
        metodoDistribucion: item.metodoDistribucion,
        requierePresentacion: item.requierePresentacion,
        generaEstimadoAutomatico: item.generaEstimadoAutomatico,
        estado: item.estado === 1 ? 1 : 2,
        orden: String(item.orden),
      });
    } else {
      setValues(emptyValues());
    }

    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [item, open]);

  function update<K extends keyof ConceptoCostoFormValues>(
    key: K,
    value: ConceptoCostoFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  function fieldError(code: string | undefined) {
    if (!code) return undefined;
    const keyByCode: Record<string, string> = {
      required: 'errorRequired',
      maxLength: 'errorMaxLength',
      invalid: 'errorInvalid',
      baseRequiresCommercialization: 'errorBaseRequiresCommercialization',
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

    if (Object.keys(validateConceptoCostoInput(values)).length > 0) {
      setDialogError(t('fieldRequired'));
      return;
    }

    const payload: ConceptoCostoPayload = {
      codigo: values.codigo.trim().toUpperCase(),
      nombre: values.nombre.trim(),
      descripcion: values.descripcion.trim() || null,
      etapa: values.etapa,
      categoria: values.categoria,
      baseCalculo: values.baseCalculo,
      metodoDistribucion: values.metodoDistribucion,
      requierePresentacion: values.requierePresentacion,
      generaEstimadoAutomatico: values.generaEstimadoAutomatico,
      estado: values.estado as EstadoCatalogoCafe,
      orden: Number(values.orden),
    };

    setSaving(true);
    try {
      if (item) {
        await updateConcepto(item.conceptoCostoId, payload);
        onSaved({ id: item.conceptoCostoId, nombre: payload.nombre, created: false });
      } else {
        const created = await createConcepto(payload);
        onSaved({ id: created.conceptoCostoId, nombre: payload.nombre, created: true });
      }
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorSavingConcepto'),
      );
    } finally {
      setSaving(false);
    }
  }

  const selectDisabled = saving || Boolean(item?.esSistema);

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="md">
      <DialogTitle>
        {editing ? t('editConceptoTitle') : t('newConceptoTitle')}
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}
          {item?.esSistema ? <Alert severity="info">{t('systemConceptReadonly')}</Alert> : null}

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              required
              autoFocus
              label={t('conceptCode')}
              value={values.codigo}
              onChange={(event) => update('codigo', event.target.value.toUpperCase())}
              error={Boolean(errors.codigo)}
              helperText={fieldError(errors.codigo)}
              disabled={saving}
              fullWidth
              slotProps={{ htmlInput: { maxLength: 50 } }}
            />
            <TextField
              required
              label={t('conceptName')}
              value={values.nombre}
              onChange={(event) => update('nombre', event.target.value)}
              error={Boolean(errors.nombre)}
              helperText={fieldError(errors.nombre)}
              disabled={saving}
              fullWidth
              slotProps={{ htmlInput: { maxLength: 150 } }}
            />
          </Stack>

          <TextField
            label={t('conceptDescription')}
            value={values.descripcion}
            onChange={(event) => update('descripcion', event.target.value)}
            error={Boolean(errors.descripcion)}
            helperText={fieldError(errors.descripcion)}
            disabled={saving}
            fullWidth
            multiline
            minRows={2}
            slotProps={{ htmlInput: { maxLength: 500 } }}
          />

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <FormControl fullWidth error={Boolean(errors.etapa)} disabled={selectDisabled}>
              <InputLabel id="concepto-etapa-label">{t('stage')}</InputLabel>
              <Select
                labelId="concepto-etapa-label"
                label={t('stage')}
                value={String(values.etapa)}
                onChange={(event: SelectChangeEvent) =>
                  update('etapa', Number(event.target.value) as 1 | 2)
                }
              >
                {ETAPA_COSTO_OPTIONS.map((option) => (
                  <MenuItem key={option} value={String(option)}>
                    {t(etapaCostoKey(option))}
                  </MenuItem>
                ))}
              </Select>
              <FormHelperText>{fieldError(errors.etapa)}</FormHelperText>
            </FormControl>

            <FormControl fullWidth error={Boolean(errors.categoria)} disabled={selectDisabled}>
              <InputLabel id="concepto-categoria-label">{t('category')}</InputLabel>
              <Select
                labelId="concepto-categoria-label"
                label={t('category')}
                value={String(values.categoria)}
                onChange={(event: SelectChangeEvent) =>
                  update('categoria', Number(event.target.value) as ConceptoCostoFormValues['categoria'])
                }
              >
                {CATEGORIA_COSTO_OPTIONS.map((option) => (
                  <MenuItem key={option} value={String(option)}>
                    {t(categoriaCostoKey(option))}
                  </MenuItem>
                ))}
              </Select>
              <FormHelperText>{fieldError(errors.categoria)}</FormHelperText>
            </FormControl>
          </Stack>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <FormControl fullWidth error={Boolean(errors.baseCalculo)} disabled={selectDisabled}>
              <InputLabel id="concepto-base-label">{t('baseCalculation')}</InputLabel>
              <Select
                labelId="concepto-base-label"
                label={t('baseCalculation')}
                value={String(values.baseCalculo)}
                onChange={(event: SelectChangeEvent) =>
                  update(
                    'baseCalculo',
                    Number(event.target.value) as ConceptoCostoFormValues['baseCalculo'],
                  )
                }
              >
                {BASE_CALCULO_OPTIONS.map((option) => (
                  <MenuItem key={option} value={String(option)}>
                    {t(baseCalculoKey(option))}
                  </MenuItem>
                ))}
              </Select>
              <FormHelperText>{fieldError(errors.baseCalculo)}</FormHelperText>
            </FormControl>

            <FormControl
              fullWidth
              error={Boolean(errors.metodoDistribucion)}
              disabled={selectDisabled}
            >
              <InputLabel id="concepto-metodo-label">{t('distributionMethod')}</InputLabel>
              <Select
                labelId="concepto-metodo-label"
                label={t('distributionMethod')}
                value={String(values.metodoDistribucion)}
                onChange={(event: SelectChangeEvent) =>
                  update(
                    'metodoDistribucion',
                    Number(event.target.value) as ConceptoCostoFormValues['metodoDistribucion'],
                  )
                }
              >
                {METODO_DISTRIBUCION_OPTIONS.map((option) => (
                  <MenuItem key={option} value={String(option)}>
                    {t(metodoDistribucionKey(option))}
                  </MenuItem>
                ))}
              </Select>
              <FormHelperText>{fieldError(errors.metodoDistribucion)}</FormHelperText>
            </FormControl>
          </Stack>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems="center">
            <FormControl fullWidth error={Boolean(errors.estado)} disabled={saving}>
              <InputLabel id="concepto-estado-label">{tf('status')}</InputLabel>
              <Select
                labelId="concepto-estado-label"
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

            <TextField
              label={t('order')}
              value={values.orden}
              onChange={(event) => update('orden', event.target.value)}
              error={Boolean(errors.orden)}
              helperText={fieldError(errors.orden)}
              type="number"
              disabled={saving}
              fullWidth
              slotProps={{ htmlInput: { min: 0, step: 1 } }}
            />
          </Stack>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <FormControlLabel
              control={
                <Switch
                  checked={values.requierePresentacion}
                  onChange={(event) =>
                    update('requierePresentacion', event.target.checked)
                  }
                  disabled={selectDisabled}
                />
              }
              label={t('requiresPresentation')}
            />
            <FormControlLabel
              control={
                <Switch
                  checked={values.generaEstimadoAutomatico}
                  onChange={(event) =>
                    update('generaEstimadoAutomatico', event.target.checked)
                  }
                  disabled={selectDisabled}
                />
              }
              label={t('generatesEstimate')}
            />
          </Stack>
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
