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
import { apiFetch } from '@/lib/api/client';
import {
  CAFICULTOR_NOMBRE_MAX_LENGTH,
  FINCA_MAX_LENGTH,
  NUMERO_IDENTIFICACION_MAX_LENGTH,
  TELEFONO_MAX_LENGTH,
  TIPO_IDENTIFICACION_MAX_LENGTH,
  VEREDA_MAX_LENGTH,
  buildCaficultorPayload,
  catalogoCompraCafePath,
  validateCaficultorInput,
  type CaficultorFormValues,
  type CatalogoCompraCafeFieldError,
} from '@/lib/compras/catalogos';
import { OBSERVACION_MAX_LENGTH, type Caficultor } from '@/lib/compras/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';
import {
  TIPOS_IDENTIFICACION_COLOMBIA,
  TIPO_IDENTIFICACION_PREDETERMINADO,
  formatearTipoIdentificacion,
  obtenerTipoIdentificacion,
} from '@/lib/tipos-identificacion';

export type CaficultorSaved = {
  id: number;
  nombre: string;
  created: boolean;
};

export type CaficultorDialogProps = {
  open: boolean;
  item: Caficultor | null;
  onClose: () => void;
  onSaved: (result: CaficultorSaved) => void;
};

type CaficultorField = keyof CaficultorFormValues;

const MAX_LENGTHS: Partial<Record<CaficultorField, number>> = {
  tipoIdentificacion: TIPO_IDENTIFICACION_MAX_LENGTH,
  numeroIdentificacion: NUMERO_IDENTIFICACION_MAX_LENGTH,
  nombre: CAFICULTOR_NOMBRE_MAX_LENGTH,
  telefono: TELEFONO_MAX_LENGTH,
  vereda: VEREDA_MAX_LENGTH,
  finca: FINCA_MAX_LENGTH,
  observacion: OBSERVACION_MAX_LENGTH,
};

export function CaficultorDialog({
  open,
  item,
  onClose,
  onSaved,
}: CaficultorDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');

  const [tipoIdentificacion, setTipoIdentificacion] = useState(
    TIPO_IDENTIFICACION_PREDETERMINADO,
  );
  const [numeroIdentificacion, setNumeroIdentificacion] = useState('');
  const [nombre, setNombre] = useState('');
  const [telefono, setTelefono] = useState('');
  const [vereda, setVereda] = useState('');
  const [finca, setFinca] = useState('');
  const [observacion, setObservacion] = useState('');
  const [estado, setEstado] = useState<1 | 2>(1);
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const editing = item !== null;
  const values: CaficultorFormValues = {
    tipoIdentificacion,
    numeroIdentificacion,
    nombre,
    telefono,
    vereda,
    finca,
    observacion,
    estado,
  };
  const errors = submitted ? validateCaficultorInput(values) : {};

  const tipoIdentificacionConocido = obtenerTipoIdentificacion(tipoIdentificacion);
  const tipoIdentificacionLegacy =
    tipoIdentificacion.trim().length > 0 && !tipoIdentificacionConocido
      ? tipoIdentificacion.trim()
      : null;

  useEffect(() => {
    if (!open) return;

    const storedTipoIdentificacion = item?.tipoIdentificacion?.trim() ?? '';
    const knownTipoIdentificacion = obtenerTipoIdentificacion(
      storedTipoIdentificacion,
    );

    setTipoIdentificacion(
      knownTipoIdentificacion?.codigo ??
        (storedTipoIdentificacion || TIPO_IDENTIFICACION_PREDETERMINADO),
    );
    setNumeroIdentificacion(item?.numeroIdentificacion ?? '');
    setNombre(item?.nombre ?? '');
    setTelefono(item?.telefono ?? '');
    setVereda(item?.vereda ?? '');
    setFinca(item?.finca ?? '');
    setObservacion(item?.observacion ?? '');
    setEstado(item?.estado === 2 ? 2 : 1);
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [item, open]);

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  function fieldErrorText(
    field: CaficultorField,
    error?: CatalogoCompraCafeFieldError,
  ): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'required':
        if (field === 'tipoIdentificacion') return tco('idTypeRequired');
        if (field === 'numeroIdentificacion') return tco('idNumberRequired');
        return tco('caficultorNameRequired');
      case 'maxLength':
        return tco('fieldTooLong', { max: MAX_LENGTHS[field] ?? 0 });
      case 'invalidState':
        return tco('catalogStateInvalid');
      default:
        return tco('validationErrorSummary');
    }
  }

  async function submit() {
    if (saving) return;

    setSubmitted(true);
    setDialogError(null);

    const currentErrors = validateCaficultorInput(values);
    if (Object.keys(currentErrors).length > 0) {
      setDialogError(tco('validationErrorSummary'));
      return;
    }

    setSaving(true);
    const payload = buildCaficultorPayload(values);
    const path = catalogoCompraCafePath('caficultor');
    const errorMessages = {
      conflict: tco('conflictError'),
      forbidden: tco('forbiddenError'),
      notFound: tco('notFoundError'),
    };

    try {
      if (item) {
        await apiFetch<void>(`${path}/${item.caficultorId}`, {
          method: 'PUT',
          body: JSON.stringify(payload),
        });
        onSaved({
          id: item.caficultorId,
          nombre: payload.nombre,
          created: false,
        });
      } else {
        const created = await apiFetch<{ caficultorId: number }>(path, {
          method: 'POST',
          body: JSON.stringify(payload),
        });
        onSaved({
          id: created.caficultorId,
          nombre: payload.nombre,
          created: true,
        });
      }

      onClose();
    } catch (error) {
      setDialogError(
        resolveInventoryError(error, tco('errorSavingCaficultor'), errorMessages),
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="md">
      <DialogTitle>
        {editing ? tco('editCaficultorTitle') : tco('newCaficultorTitle')}
      </DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <FormControl
              fullWidth
              required
              error={Boolean(errors.tipoIdentificacion)}
              disabled={saving}
            >
              <InputLabel id="caficultor-tipo-identificacion-label">
                {tco('idType')}
              </InputLabel>
              <Select
                autoFocus
                labelId="caficultor-tipo-identificacion-label"
                label={tco('idType')}
                value={tipoIdentificacion}
                onChange={(event: SelectChangeEvent) =>
                  setTipoIdentificacion(event.target.value)
                }
              >
                {TIPOS_IDENTIFICACION_COLOMBIA.map((opcion) => (
                  <MenuItem key={opcion.codigo} value={opcion.codigo}>
                    {formatearTipoIdentificacion(opcion)}
                  </MenuItem>
                ))}
                {tipoIdentificacionLegacy ? (
                  <MenuItem value={tipoIdentificacionLegacy}>
                    {tipoIdentificacionLegacy} — {tco('idTypeLegacyValue')}
                  </MenuItem>
                ) : null}
              </Select>
              <FormHelperText>
                {fieldErrorText('tipoIdentificacion', errors.tipoIdentificacion) ??
                  tco('idTypeHelp')}
              </FormHelperText>
            </FormControl>

            <TextField
              required
              label={tco('idNumber')}
              value={numeroIdentificacion}
              onChange={(event) => setNumeroIdentificacion(event.target.value)}
              error={Boolean(errors.numeroIdentificacion)}
              helperText={
                fieldErrorText('numeroIdentificacion', errors.numeroIdentificacion) ??
                tco('maxHelp', { max: NUMERO_IDENTIFICACION_MAX_LENGTH })
              }
              disabled={saving}
              fullWidth
            />
          </Stack>

          <TextField
            required
            label={tf('name')}
            value={nombre}
            onChange={(event) => setNombre(event.target.value)}
            error={Boolean(errors.nombre)}
            helperText={
              fieldErrorText('nombre', errors.nombre) ??
              tco('maxHelp', { max: CAFICULTOR_NOMBRE_MAX_LENGTH })
            }
            disabled={saving}
            fullWidth
          />

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              label={tco('phone')}
              value={telefono}
              onChange={(event) => setTelefono(event.target.value)}
              error={Boolean(errors.telefono)}
              helperText={
                fieldErrorText('telefono', errors.telefono) ??
                tco('maxHelp', { max: TELEFONO_MAX_LENGTH })
              }
              disabled={saving}
              fullWidth
            />

            <TextField
              label={tco('vereda')}
              value={vereda}
              onChange={(event) => setVereda(event.target.value)}
              error={Boolean(errors.vereda)}
              helperText={
                fieldErrorText('vereda', errors.vereda) ??
                tco('maxHelp', { max: VEREDA_MAX_LENGTH })
              }
              disabled={saving}
              fullWidth
            />
          </Stack>

          <TextField
            label={tco('finca')}
            value={finca}
            onChange={(event) => setFinca(event.target.value)}
            error={Boolean(errors.finca)}
            helperText={
              fieldErrorText('finca', errors.finca) ??
              tco('maxHelp', { max: FINCA_MAX_LENGTH })
            }
            disabled={saving}
            fullWidth
          />

          <TextField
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

          <FormControl fullWidth error={Boolean(errors.estado)} disabled={saving}>
            <InputLabel id="caficultor-estado-label">{tf('status')}</InputLabel>
            <Select
              labelId="caficultor-estado-label"
              label={tf('status')}
              value={String(estado)}
              onChange={(event: SelectChangeEvent) => {
                setEstado(event.target.value === '2' ? 2 : 1);
              }}
            >
              <MenuItem value="1">{tco('catalogStateActive')}</MenuItem>
              <MenuItem value="2">{tco('catalogStateInactive')}</MenuItem>
            </Select>
            <FormHelperText>
              {fieldErrorText('estado', errors.estado) ?? tco('caficultorStateHelp')}
            </FormHelperText>
          </FormControl>
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button variant="contained" onClick={() => void submit()} disabled={saving}>
          {saving ? tco('savingCatalog') : tc('save')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
