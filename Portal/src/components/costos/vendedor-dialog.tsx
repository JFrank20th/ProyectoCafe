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
import { createVendedor, updateVendedor } from '@/lib/costos/api';
import { estadoCatalogoKey } from '@/lib/costos/operations';
import type { EstadoCatalogoCafe } from '@/lib/costos/types';
import {
  validateVendedorInput,
  type ReglaComision,
  type Vendedor,
  type VendedorFormValues,
  type VendedorPayload,
} from '@/lib/ventas/comisiones';

export type VendedorSavedResult = {
  id: number;
  nombre: string;
  created: boolean;
};

export type VendedorDialogProps = {
  open: boolean;
  item: Vendedor | null;
  reglas: readonly ReglaComision[];
  onClose: () => void;
  onSaved: (result: VendedorSavedResult) => void;
};

function emptyValues(): VendedorFormValues {
  return {
    nombre: '',
    documento: '',
    reglaComisionId: '',
    estado: 1,
  };
}

export function VendedorDialog({
  open,
  item,
  reglas,
  onClose,
  onSaved,
}: VendedorDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');

  const [values, setValues] = useState<VendedorFormValues>(emptyValues());
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const errors = submitted ? validateVendedorInput(values) : {};
  const reglaOptions = reglas.filter(
    (regla) => regla.estado === 1 || regla.reglaComisionId === item?.reglaComisionId,
  );

  useEffect(() => {
    if (!open) return;

    setValues(
      item
        ? {
            nombre: item.nombre,
            documento: item.documento ?? '',
            reglaComisionId: item.reglaComisionId ? String(item.reglaComisionId) : '',
            estado: item.estado === 1 ? 1 : 2,
          }
        : emptyValues(),
    );
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [item, open]);

  function update<K extends keyof VendedorFormValues>(
    key: K,
    value: VendedorFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  function fieldError(code: string | undefined) {
    if (!code) return undefined;
    const keyByCode: Record<string, string> = {
      required: 'errorRequired',
      maxLength: 'errorMaxLength',
      invalid: 'errorInvalid',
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

    if (Object.keys(validateVendedorInput(values)).length > 0) {
      setDialogError(t('fieldRequired'));
      return;
    }

    const payload: VendedorPayload = {
      nombre: values.nombre.trim(),
      documento: values.documento.trim() || null,
      usuarioId: item?.usuarioId ?? null,
      reglaComisionId: values.reglaComisionId ? Number(values.reglaComisionId) : null,
      estado: values.estado as EstadoCatalogoCafe,
    };

    setSaving(true);
    try {
      if (item) {
        await updateVendedor(item.vendedorId, payload);
        onSaved({ id: item.vendedorId, nombre: payload.nombre, created: false });
      } else {
        const created = await createVendedor(payload);
        onSaved({ id: created.vendedorId, nombre: payload.nombre, created: true });
      }
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : t('errorSavingVendedor'),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>
        {item ? t('editVendedorTitle') : t('newVendedorTitle')}
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <TextField
            autoFocus
            required
            label={t('sellerName')}
            value={values.nombre}
            onChange={(event) => update('nombre', event.target.value)}
            error={Boolean(errors.nombre)}
            helperText={fieldError(errors.nombre)}
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { maxLength: 150 } }}
          />

          <TextField
            label={t('sellerDocument')}
            value={values.documento}
            onChange={(event) => update('documento', event.target.value)}
            error={Boolean(errors.documento)}
            helperText={fieldError(errors.documento)}
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { maxLength: 30 } }}
          />

          <FormControl fullWidth error={Boolean(errors.reglaComisionId)} disabled={saving}>
            <InputLabel id="vendedor-regla-label">{t('sellerRule')}</InputLabel>
            <Select
              labelId="vendedor-regla-label"
              label={t('sellerRule')}
              value={values.reglaComisionId}
              onChange={(event: SelectChangeEvent) =>
                update('reglaComisionId', event.target.value)
              }
            >
              <MenuItem value="">
                <em>{t('noRuleAssigned')}</em>
              </MenuItem>
              {reglaOptions.map((regla) => (
                <MenuItem key={regla.reglaComisionId} value={String(regla.reglaComisionId)}>
                  {regla.nombre}
                  {regla.estado !== 1 ? ` · ${t(estadoCatalogoKey(regla.estado))}` : ''}
                </MenuItem>
              ))}
            </Select>
            <FormHelperText>
              {fieldError(errors.reglaComisionId) ??
                (reglaOptions.length === 0 ? t('noActiveRules') : undefined)}
            </FormHelperText>
          </FormControl>

          <FormControl fullWidth error={Boolean(errors.estado)} disabled={saving}>
            <InputLabel id="vendedor-estado-label">{tf('status')}</InputLabel>
            <Select
              labelId="vendedor-estado-label"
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
