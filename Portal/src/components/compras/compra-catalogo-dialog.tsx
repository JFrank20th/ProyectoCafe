'use client';

import { useEffect, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Checkbox from '@mui/material/Checkbox';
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
import TextField from '@mui/material/TextField';

import { useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { type ModalidadIncentivoCompraCafe } from '@/lib/compras/cafe';
import {
  CATALOGO_CODIGO_MAX_LENGTH,
  CATALOGO_NOMBRE_MAX_LENGTH,
  buildIncentivoCompraCafePayload,
  buildTipoCompraCafePayload,
  buildVariedadCafePayload,
  catalogoCompraCafePath,
  validateIncentivoCompraCafeInput,
  validateTipoCompraCafeInput,
  validateVariedadCafeInput,
  type CatalogoCompraCafeFieldError,
  type CatalogoCompraCafeKind,
  type CatalogoCompraCafeRow,
  type IncentivoCompraCafeFormValues,
  type TipoCompraCafeFormValues,
  type VariedadCafeFormValues,
} from '@/lib/compras/catalogos';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type CompraCatalogoSaved = {
  id: number;
  nombre: string;
  created: boolean;
};

export type CompraCatalogoDialogProps = {
  kind: Exclude<CatalogoCompraCafeKind, 'caficultor'>;
  open: boolean;
  item: CatalogoCompraCafeRow | null;
  onClose: () => void;
  onSaved: (result: CompraCatalogoSaved) => void;
};

export function CompraCatalogoDialog({
  kind,
  open,
  item,
  onClose,
  onSaved,
}: CompraCatalogoDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');

  const isTipo = kind === 'tipoCompra';
  const isVariedad = kind === 'variedad';
  const isIncentivo = kind === 'incentivo';
  const editing = item !== null;

  const [codigo, setCodigo] = useState('');
  const [nombre, setNombre] = useState('');
  const [requiereSecado, setRequiereSecado] = useState(false);
  const [porcentajePrecioCarga, setPorcentajePrecioCarga] = useState('100');
  const [valorAdicionalPorKg, setValorAdicionalPorKg] = useState('0');
  const [modalidad, setModalidad] = useState<ModalidadIncentivoCompraCafe>(1);
  const [valor, setValor] = useState('');
  const [estado, setEstado] = useState<1 | 2>(1);
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const tipoValues: TipoCompraCafeFormValues = {
    codigo,
    nombre,
    requiereSecado,
    porcentajePrecioCarga,
    valorAdicionalPorKg,
    estado,
  };
  const variedadValues: VariedadCafeFormValues = {
    codigo,
    nombre,
    estado,
  };
  const incentivoValues: IncentivoCompraCafeFormValues = {
    codigo,
    nombre,
    modalidad,
    valor,
    estado,
  };

  const tipoErrors = submitted && isTipo ? validateTipoCompraCafeInput(tipoValues) : {};
  const variedadErrors =
    submitted && isVariedad ? validateVariedadCafeInput(variedadValues) : {};
  const incentivoErrors =
    submitted && isIncentivo ? validateIncentivoCompraCafeInput(incentivoValues) : {};

  useEffect(() => {
    if (!open) return;

    setCodigo(item?.codigo ?? '');
    setNombre(item?.nombre ?? '');
    setRequiereSecado(item?.requiereSecado ?? false);
    setPorcentajePrecioCarga(
      item?.porcentajePrecioCarga != null
        ? String(item.porcentajePrecioCarga)
        : '100',
    );
    setValorAdicionalPorKg(
      item?.valorAdicionalPorKg != null
        ? String(item.valorAdicionalPorKg)
        : '0',
    );
    setModalidad(item?.modalidad === 2 ? 2 : 1);
    setValor(item?.valor != null ? String(item.valor) : '');
    setEstado(item?.estado === 2 ? 2 : 1);
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [item, kind, open]);

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  type CatalogField =
    | 'codigo'
    | 'nombre'
    | 'porcentajePrecioCarga'
    | 'valorAdicionalPorKg'
    | 'valor'
    | 'modalidad'
    | 'estado';

  function fieldErrorText(
    error: CatalogoCompraCafeFieldError | undefined,
    field: CatalogField,
  ): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'required':
        if (field === 'porcentajePrecioCarga') {
          return tco('porcentajePrecioCargaRequired');
        }
        if (field === 'valorAdicionalPorKg') {
          return tco('valorAdicionalPorKgRequired');
        }
        if (field === 'valor') return tco('valueRequired');
        if (field === 'nombre') return tco('nameRequired');
        return tco('codeRequired');
      case 'maxLength':
        return tco('fieldTooLong', {
          max: field === 'codigo' ? CATALOGO_CODIGO_MAX_LENGTH : CATALOGO_NOMBRE_MAX_LENGTH,
        });
      case 'invalidValue':
        return tco('valueInvalid');
      case 'invalidModality':
        return tco('modalityInvalid');
      case 'percentageTooHigh':
        return tco('percentageTooHigh');
      case 'invalidPercentage':
        return tco('porcentajePrecioCargaInvalid');
      case 'percentageTooManyDecimals':
        return tco('porcentajePrecioCargaTooManyDecimals');
      case 'invalidAdditionalValue':
        return tco('valorAdicionalPorKgInvalid');
      case 'additionalValueTooManyDecimals':
        return tco('valorAdicionalPorKgTooManyDecimals');
      case 'invalidState':
        return tco('catalogStateInvalid');
      default:
        return tco('validationErrorSummary');
    }
  }

  function codeErrorText(): string | undefined {
    return tipoErrors.codigo || variedadErrors.codigo || incentivoErrors.codigo
      ? tco('codeRequired')
      : undefined;
  }

  function codeLengthErrorText(): string | undefined {
    return tipoErrors.codigo === 'maxLength' ||
      variedadErrors.codigo === 'maxLength' ||
      incentivoErrors.codigo === 'maxLength'
      ? tco('fieldTooLong', { max: CATALOGO_CODIGO_MAX_LENGTH })
      : undefined;
  }

  async function submit() {
    if (saving) return;

    setSubmitted(true);
    setDialogError(null);

    const currentErrors = isTipo
      ? validateTipoCompraCafeInput(tipoValues)
      : isVariedad
        ? validateVariedadCafeInput(variedadValues)
        : validateIncentivoCompraCafeInput(incentivoValues);

    if (Object.keys(currentErrors).length > 0) {
      setDialogError(tco('validationErrorSummary'));
      return;
    }

    setSaving(true);
    const path = catalogoCompraCafePath(kind);
    const errorMessages = {
      conflict: tco('conflictError'),
      forbidden: tco('forbiddenError'),
      notFound: tco('notFoundError'),
    };

    try {
      if (isTipo) {
        const payload = buildTipoCompraCafePayload(tipoValues);

        if (item) {
          await apiFetch<void>(`${path}/${item.id}`, {
            method: 'PUT',
            body: JSON.stringify(payload),
          });
          onSaved({ id: item.id, nombre: payload.nombre, created: false });
        } else {
          const created = await apiFetch<{ tipoCompraCafeId: number }>(path, {
            method: 'POST',
            body: JSON.stringify(payload),
          });
          onSaved({
            id: created.tipoCompraCafeId,
            nombre: payload.nombre,
            created: true,
          });
        }
      } else if (isVariedad) {
        const payload = buildVariedadCafePayload(variedadValues);

        if (item) {
          await apiFetch<void>(`${path}/${item.id}`, {
            method: 'PUT',
            body: JSON.stringify(payload),
          });
          onSaved({ id: item.id, nombre: payload.nombre, created: false });
        } else {
          const created = await apiFetch<{ variedadCafeId: number }>(path, {
            method: 'POST',
            body: JSON.stringify(payload),
          });
          onSaved({
            id: created.variedadCafeId,
            nombre: payload.nombre,
            created: true,
          });
        }
      } else {
        const payload = buildIncentivoCompraCafePayload(incentivoValues);

        if (item) {
          await apiFetch<void>(`${path}/${item.id}`, {
            method: 'PUT',
            body: JSON.stringify(payload),
          });
          onSaved({ id: item.id, nombre: payload.nombre, created: false });
        } else {
          const created = await apiFetch<{ incentivoCompraCafeId: number }>(path, {
            method: 'POST',
            body: JSON.stringify(payload),
          });
          onSaved({
            id: created.incentivoCompraCafeId,
            nombre: payload.nombre,
            created: true,
          });
        }
      }

      onClose();
    } catch (error) {
      setDialogError(
        resolveInventoryError(
          error,
          tco(
            isTipo
              ? 'errorSavingTipoCompra'
              : isVariedad
                ? 'errorSavingVariedad'
                : 'errorSavingIncentivo',
          ),
          errorMessages,
        ),
      );
    } finally {
      setSaving(false);
    }
  }

  const title = isTipo
    ? editing
      ? tco('editTipoCompraTitle')
      : tco('newTipoCompraTitle')
    : isVariedad
      ? editing
        ? tco('editVariedadTitle')
        : tco('newVariedadTitle')
      : editing
        ? tco('editIncentivoTitle')
        : tco('newIncentivoTitle');

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="sm">
      <DialogTitle>{title}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <TextField
            autoFocus
            required
            label={tf('code')}
            value={codigo}
            onChange={(event) => setCodigo(event.target.value)}
            error={
              Boolean(tipoErrors.codigo) ||
              Boolean(variedadErrors.codigo) ||
              Boolean(incentivoErrors.codigo)
            }
            helperText={
              codeLengthErrorText() ??
              codeErrorText() ??
              tco('codeHelp', { max: CATALOGO_CODIGO_MAX_LENGTH })
            }
            disabled={saving}
            fullWidth
          />

          <TextField
            required
            label={tf('name')}
            value={nombre}
            onChange={(event) => setNombre(event.target.value)}
            error={
              Boolean(tipoErrors.nombre) ||
              Boolean(variedadErrors.nombre) ||
              Boolean(incentivoErrors.nombre)
            }
            helperText={
              fieldErrorText(
                tipoErrors.nombre ?? variedadErrors.nombre ?? incentivoErrors.nombre,
                'nombre',
              ) ?? tco('nameHelp', { max: CATALOGO_NOMBRE_MAX_LENGTH })
            }
            disabled={saving}
            fullWidth
          />

          {isTipo ? (
            <>
              <Alert severity="info">{tco('tipoLiquidationHelp')}</Alert>

              <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField
                  required
                  type="number"
                  label={tco('porcentajePrecioCarga')}
                  value={porcentajePrecioCarga}
                  onChange={(event) =>
                    setPorcentajePrecioCarga(event.target.value)
                  }
                  error={Boolean(tipoErrors.porcentajePrecioCarga)}
                  helperText={
                    fieldErrorText(
                      tipoErrors.porcentajePrecioCarga,
                      'porcentajePrecioCarga',
                    ) ?? tco('porcentajePrecioCargaHelp')
                  }
                  disabled={saving}
                  fullWidth
                  slotProps={{ htmlInput: { min: 0, max: 100, step: '0.0001' } }}
                />

                <TextField
                  required
                  type="number"
                  label={tco('valorAdicionalPorKg')}
                  value={valorAdicionalPorKg}
                  onChange={(event) =>
                    setValorAdicionalPorKg(event.target.value)
                  }
                  error={Boolean(tipoErrors.valorAdicionalPorKg)}
                  helperText={
                    fieldErrorText(
                      tipoErrors.valorAdicionalPorKg,
                      'valorAdicionalPorKg',
                    ) ?? tco('valorAdicionalPorKgHelp')
                  }
                  disabled={saving}
                  fullWidth
                  slotProps={{ htmlInput: { min: 0, step: '0.0001' } }}
                />
              </Stack>

              <FormControlLabel
                control={
                  <Checkbox
                    checked={requiereSecado}
                    onChange={(event) => setRequiereSecado(event.target.checked)}
                    disabled={saving}
                  />
                }
                label={tco('requiresDrying')}
              />
            </>
          ) : null}

          {isIncentivo ? (
            <>
              <FormControl
                fullWidth
                error={Boolean(incentivoErrors.modalidad)}
                disabled={saving}
              >
                <InputLabel id="incentivo-modalidad-label">
                  {tco('modalidad')}
                </InputLabel>
                <Select
                  labelId="incentivo-modalidad-label"
                  label={tco('modalidad')}
                  value={String(modalidad)}
                  onChange={(event: SelectChangeEvent) => {
                    setModalidad(event.target.value === '2' ? 2 : 1);
                  }}
                >
                  <MenuItem value="1">{tco('incentiveFixedPerKg')}</MenuItem>
                  <MenuItem value="2">{tco('incentivePercentage')}</MenuItem>
                </Select>
                <FormHelperText>
                  {fieldErrorText(incentivoErrors.modalidad, 'modalidad') ??
                    tco('modalidadHelp')}
                </FormHelperText>
              </FormControl>

              <TextField
                required
                type="number"
                label={tco('valor')}
                value={valor}
                onChange={(event) => setValor(event.target.value)}
                error={Boolean(incentivoErrors.valor)}
                helperText={
                  fieldErrorText(incentivoErrors.valor, 'valor') ??
                  (modalidad === 2
                    ? tco('incentivePercentageHelp')
                    : tco('incentiveFixedHelp'))
                }
                disabled={saving}
                fullWidth
                slotProps={{
                  htmlInput: {
                    min: 0,
                    step: modalidad === 2 ? '0.01' : '0.0001',
                  },
                }}
              />
            </>
          ) : null}

          <FormControl fullWidth error={Boolean(
            tipoErrors.estado ?? variedadErrors.estado ?? incentivoErrors.estado,
          )} disabled={saving}>
            <InputLabel id={`compra-${kind}-estado-label`}>{tf('status')}</InputLabel>
            <Select
              labelId={`compra-${kind}-estado-label`}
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
              {fieldErrorText(
                tipoErrors.estado ?? variedadErrors.estado ?? incentivoErrors.estado,
                'estado',
              ) ?? tco('catalogStateHelp')}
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
