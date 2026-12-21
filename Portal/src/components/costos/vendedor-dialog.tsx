'use client';

import { useEffect, useState } from 'react';

import ExpandMoreIcon from '@mui/icons-material/ExpandMore';

import Accordion from '@mui/material/Accordion';
import AccordionDetails from '@mui/material/AccordionDetails';
import AccordionSummary from '@mui/material/AccordionSummary';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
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
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import {
  createReglaComision,
  createVendedor,
  updateVendedor,
} from '@/lib/costos/api';
import { estadoCatalogoKey } from '@/lib/costos/operations';
import type { EstadoCatalogoCafe } from '@/lib/costos/types';
import {
  MODALIDAD_COMISION_OPTIONS,
  modalidadComisionKey,
  reglaComisionToFormValues,
  validateReglaComisionInput,
  validateVendedorInput,
  type ModalidadComision,
  type ReglaComision,
  type ReglaComisionFormValues,
  type ReglaComisionPayload,
  type Vendedor,
  type VendedorFormValues,
  type VendedorPayload,
} from '@/lib/ventas/comisiones';

const NEW_RULE_VALUE = '__new__';

export type VendedorSavedResult = {
  id: number;
  nombre: string;
  created: boolean;
};

export type VendedorDialogProps = {
  open: boolean;
  item: Vendedor | null;
  reglas: readonly ReglaComision[];
  canManageReglas?: boolean;
  onClose: () => void;
  onSaved: (result: VendedorSavedResult) => void;
  onRuleCreated?: () => void;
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
  canManageReglas = false,
  onClose,
  onSaved,
  onRuleCreated,
}: VendedorDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');

  const [values, setValues] = useState<VendedorFormValues>(emptyValues());
  const [nuevaRegla, setNuevaRegla] = useState<ReglaComisionFormValues>(() =>
    reglaComisionToFormValues(null),
  );
  const [createdRuleId, setCreatedRuleId] = useState<number | null>(null);
  const [advancedOpen, setAdvancedOpen] = useState(false);
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const creatingRule = values.reglaComisionId === NEW_RULE_VALUE;
  const vendedorErrors = submitted ? validateVendedorInput(values) : {};
  const reglaErrors =
    submitted && creatingRule && createdRuleId === null
      ? validateReglaComisionInput(nuevaRegla)
      : {};
  const reglaOptions = reglas.filter(
    (regla) => regla.estado === 1 || regla.reglaComisionId === item?.reglaComisionId,
  );
  const missingCurrentRule =
    item?.reglaComisionId &&
    !reglaOptions.some((regla) => regla.reglaComisionId === item.reglaComisionId);
  const modalidadNumero = Number(nuevaRegla.modalidad) as ModalidadComision;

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
    setNuevaRegla(reglaComisionToFormValues(null));
    setCreatedRuleId(null);
    setAdvancedOpen(false);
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

  function updateNuevaRegla<K extends keyof ReglaComisionFormValues>(
    key: K,
    value: ReglaComisionFormValues[K],
  ) {
    setNuevaRegla((current) => ({ ...current, [key]: value }));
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

    const sellerErrors = validateVendedorInput(values);
    const shouldCreateRule = creatingRule && createdRuleId === null;
    const ruleErrors = shouldCreateRule
      ? validateReglaComisionInput(nuevaRegla)
      : {};

    if (
      Object.keys(sellerErrors).length > 0 ||
      Object.keys(ruleErrors).length > 0
    ) {
      setDialogError(t('fieldRequired'));
      return;
    }

    setSaving(true);
    try {
      let reglaComisionId: number | null = null;
      if (creatingRule) {
        if (createdRuleId !== null) {
          reglaComisionId = createdRuleId;
        } else {
          const payload: ReglaComisionPayload = {
            nombre: nuevaRegla.nombre.trim(),
            modalidad: Number(nuevaRegla.modalidad) as ModalidadComision,
            valor: Number(nuevaRegla.valor.trim().replace(',', '.')),
            vigenteDesde: nuevaRegla.vigenteDesde,
            vigenteHasta: nuevaRegla.vigenteHasta || null,
            estado: 1,
            observacion: nuevaRegla.observacion.trim() || null,
          };
          const created = await createReglaComision(payload);
          reglaComisionId = created.reglaComisionId;
          setCreatedRuleId(reglaComisionId);
          onRuleCreated?.();
        }
      } else if (values.reglaComisionId) {
        reglaComisionId = Number(values.reglaComisionId);
      }

      const payload: VendedorPayload = {
        nombre: values.nombre.trim(),
        documento: values.documento.trim() || null,
        usuarioId: item?.usuarioId ?? null,
        reglaComisionId,
        estado: values.estado as EstadoCatalogoCafe,
      };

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

  const valueHelp =
    modalidadNumero === 1
      ? t('ruleValuePercentHelp')
      : modalidadNumero === 2
        ? t('ruleValueFixedHelp')
        : modalidadNumero === 3
          ? t('ruleValueUnitHelp')
          : t('ruleValueProfitHelp');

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
            error={Boolean(vendedorErrors.nombre)}
            helperText={fieldError(vendedorErrors.nombre)}
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { maxLength: 150 } }}
          />

          <FormControl
            fullWidth
            error={Boolean(vendedorErrors.reglaComisionId)}
            disabled={saving}
          >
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
              {missingCurrentRule && item?.reglaComisionId ? (
                <MenuItem value={String(item.reglaComisionId)}>
                  {item.reglaComisionNombre ?? String(item.reglaComisionId)}
                </MenuItem>
              ) : null}
              {reglaOptions.map((regla) => (
                <MenuItem key={regla.reglaComisionId} value={String(regla.reglaComisionId)}>
                  {regla.nombre}
                  {regla.estado !== 1 ? ` · ${t(estadoCatalogoKey(regla.estado))}` : ''}
                </MenuItem>
              ))}
              {canManageReglas ? (
                <MenuItem value={NEW_RULE_VALUE}>{t('createRuleInline')}</MenuItem>
              ) : null}
            </Select>
            <FormHelperText>
              {fieldError(vendedorErrors.reglaComisionId) ??
                (!canManageReglas && reglaOptions.length === 0
                  ? t('noActiveRules')
                  : undefined)}
            </FormHelperText>
          </FormControl>

          {creatingRule ? (
            <Box
              sx={{
                border: 1,
                borderColor: 'divider',
                borderRadius: 1,
                p: 1.5,
              }}
            >
              <Stack spacing={2}>
                <Typography variant="subtitle2">{t('newReglaTitle')}</Typography>

                <TextField
                  required
                  label={t('ruleName')}
                  value={nuevaRegla.nombre}
                  onChange={(event) => updateNuevaRegla('nombre', event.target.value)}
                  error={Boolean(reglaErrors.nombre)}
                  helperText={fieldError(reglaErrors.nombre)}
                  disabled={saving || createdRuleId !== null}
                  fullWidth
                  slotProps={{ htmlInput: { maxLength: 150 } }}
                />

                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                  <FormControl
                    fullWidth
                    error={Boolean(reglaErrors.modalidad)}
                    disabled={saving || createdRuleId !== null}
                  >
                    <InputLabel id="vendedor-nueva-regla-modalidad-label">
                      {t('ruleModality')}
                    </InputLabel>
                    <Select
                      labelId="vendedor-nueva-regla-modalidad-label"
                      label={t('ruleModality')}
                      value={String(nuevaRegla.modalidad)}
                      onChange={(event: SelectChangeEvent) =>
                        updateNuevaRegla('modalidad', Number(event.target.value))
                      }
                    >
                      {MODALIDAD_COMISION_OPTIONS.map((option) => (
                        <MenuItem key={option} value={String(option)}>
                          {t(modalidadComisionKey(option))}
                        </MenuItem>
                      ))}
                    </Select>
                    <FormHelperText>{fieldError(reglaErrors.modalidad)}</FormHelperText>
                  </FormControl>

                  <TextField
                    required
                    type="number"
                    label={t('ruleValue')}
                    value={nuevaRegla.valor}
                    onChange={(event) => updateNuevaRegla('valor', event.target.value)}
                    error={Boolean(reglaErrors.valor)}
                    helperText={fieldError(reglaErrors.valor) ?? valueHelp}
                    disabled={saving || createdRuleId !== null}
                    fullWidth
                    slotProps={{ htmlInput: { min: 0, step: '0.0001' } }}
                  />
                </Stack>
              </Stack>
            </Box>
          ) : null}

          <FormControl fullWidth error={Boolean(vendedorErrors.estado)} disabled={saving}>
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
            <FormHelperText>{fieldError(vendedorErrors.estado)}</FormHelperText>
          </FormControl>

          <Accordion
            variant="outlined"
            expanded={advancedOpen}
            onChange={(_event, expanded) => setAdvancedOpen(expanded)}
            sx={{ '&:before': { display: 'none' } }}
          >
            <AccordionSummary
              expandIcon={<ExpandMoreIcon />}
              aria-controls="vendedor-avanzado-content"
              id="vendedor-avanzado-header"
            >
              <Typography variant="subtitle2">{t('advancedOptionsShort')}</Typography>
            </AccordionSummary>
            <AccordionDetails>
              <Stack spacing={2}>
                <TextField
                  label={t('sellerDocument')}
                  value={values.documento}
                  onChange={(event) => update('documento', event.target.value)}
                  error={Boolean(vendedorErrors.documento)}
                  helperText={fieldError(vendedorErrors.documento)}
                  disabled={saving}
                  fullWidth
                  slotProps={{ htmlInput: { maxLength: 30 } }}
                />

                {creatingRule ? (
                  <>
                    <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                      <TextField
                        required
                        type="date"
                        label={t('ruleFrom')}
                        value={nuevaRegla.vigenteDesde}
                        onChange={(event) =>
                          updateNuevaRegla('vigenteDesde', event.target.value)
                        }
                        error={Boolean(reglaErrors.vigenteDesde)}
                        helperText={fieldError(reglaErrors.vigenteDesde)}
                        disabled={saving || createdRuleId !== null}
                        fullWidth
                        slotProps={{ inputLabel: { shrink: true } }}
                      />
                      <TextField
                        type="date"
                        label={t('ruleTo')}
                        value={nuevaRegla.vigenteHasta}
                        onChange={(event) =>
                          updateNuevaRegla('vigenteHasta', event.target.value)
                        }
                        error={Boolean(reglaErrors.vigenteHasta)}
                        helperText={fieldError(reglaErrors.vigenteHasta)}
                        disabled={saving || createdRuleId !== null}
                        fullWidth
                        slotProps={{ inputLabel: { shrink: true } }}
                      />
                    </Stack>

                    <TextField
                      label={t('ruleObservation')}
                      value={nuevaRegla.observacion}
                      onChange={(event) =>
                        updateNuevaRegla('observacion', event.target.value)
                      }
                      error={Boolean(reglaErrors.observacion)}
                      helperText={fieldError(reglaErrors.observacion)}
                      disabled={saving || createdRuleId !== null}
                      fullWidth
                      multiline
                      minRows={2}
                      slotProps={{ htmlInput: { maxLength: 250 } }}
                    />
                  </>
                ) : null}
              </Stack>
            </AccordionDetails>
          </Accordion>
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
