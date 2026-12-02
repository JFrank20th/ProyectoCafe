'use client';

import { useEffect, useMemo, useState } from 'react';

import Link from 'next/link';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Divider from '@mui/material/Divider';
import FormControl from '@mui/material/FormControl';
import FormControlLabel from '@mui/material/FormControlLabel';
import FormHelperText from '@mui/material/FormHelperText';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Radio from '@mui/material/Radio';
import RadioGroup from '@mui/material/RadioGroup';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  actualizarCostoLote,
  registrarCostoLote,
} from '@/lib/costos/api';
import { formatCostDate, formatNumber, formatPercent, todayIsoDate } from '@/lib/costos/format';
import {
  buildCostoLotePayload,
  buscarTarifaVigente,
  estaVigenteTarifa,
  validateCostoLoteInput,
  type CostoLoteFieldError,
  type CostoLoteFormErrors,
  type CostoLoteFormValues,
  type CostoLoteRegistro,
  type TipoCosteo,
} from '@/lib/costos/lote';
import type {
  ConceptoCosto,
  TarifaConcepto,
} from '@/lib/costos/types';
import type { PresentacionCafe, TipoCafe } from '@/lib/inventario/cafe';
import { COSTOS_ROUTE } from '@/lib/routes';

export type CostoLoteDialogProps = {
  open: boolean;
  loteId: number;
  fechaProduccion: string;
  loteTieneVentas: boolean;
  conceptos: readonly ConceptoCosto[];
  tarifas: readonly TarifaConcepto[];
  presentaciones: readonly PresentacionCafe[];
  tiposCafe: readonly TipoCafe[];
  editing: CostoLoteRegistro | null;
  initialTipoCosteo?: TipoCosteo;
  onClose: () => void;
  onSaved: () => void;
};

function initialValues(
  editing: CostoLoteRegistro | null,
  initialTipoCosteo: TipoCosteo = 1,
): CostoLoteFormValues {
  return {
    tipoCosteo: editing?.tipoCosteo === 2 ? '2' : initialTipoCosteo === 2 ? '2' : '1',
    conceptoCostoId: editing ? String(editing.conceptoCostoId) : '',
    scope: editing?.presentacionCafeId ? 'direct' : 'shared',
    presentacionCafeId: editing?.presentacionCafeId ? String(editing.presentacionCafeId) : '',
    tipoCafeId: editing?.tipoCafeId ? String(editing.tipoCafeId) : '',
    rateMode: editing ? 'manual' : 'tariff',
    tarifaConceptoId: '',
    monto: editing ? String(editing.monto) : '',
    fechaCosto: editing?.fechaCosto?.slice(0, 10) ?? todayIsoDate(),
    proveedorNombre: editing?.proveedorNombre ?? '',
    referenciaDocumento: editing?.referenciaDocumento ?? '',
    observacion: editing?.observacion ?? '',
  };
}

export function CostoLoteDialog({
  open,
  loteId,
  fechaProduccion,
  loteTieneVentas,
  conceptos,
  tarifas,
  presentaciones,
  tiposCafe,
  editing,
  initialTipoCosteo = 1,
  onClose,
  onSaved,
}: CostoLoteDialogProps) {
  const tc = useTranslations('common');
  const t = useTranslations('costos');
  const locale = useLocale();

  const [values, setValues] = useState<CostoLoteFormValues>(() =>
    initialValues(editing, initialTipoCosteo),
  );
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const hoy = todayIsoDate();
  const concepto = useMemo(
    () => conceptos.find((item) => item.conceptoCostoId === Number(values.conceptoCostoId)) ?? null,
    [conceptos, values.conceptoCostoId],
  );

  const availableTarifas = useMemo(() => {
    if (!concepto) return [];
    const presentationId =
      values.scope === 'direct' && values.presentacionCafeId
        ? Number(values.presentacionCafeId)
        : null;
    return tarifas
      .filter(
        (tarifa) =>
          tarifa.conceptoCostoId === concepto.conceptoCostoId &&
          tarifa.estado === 1 &&
          estaVigenteTarifa(tarifa, values.fechaCosto || hoy) &&
          (tarifa.presentacionCafeId ?? null) === presentationId,
      )
      .sort((a, b) => b.vigenteDesde.localeCompare(a.vigenteDesde));
  }, [concepto, hoy, tarifas, values.fechaCosto, values.presentacionCafeId, values.scope]);

  const errors = submitted
    ? validateCostoLoteInput(values, {
        concepto,
        tarifas,
        fechaProduccion,
        hoy,
        loteTieneVentas,
      })
    : {};

  useEffect(() => {
    if (!open) return;
    const next = initialValues(editing, initialTipoCosteo);
    if (!editing && next.fechaCosto < fechaProduccion.slice(0, 10)) {
      next.fechaCosto = fechaProduccion.slice(0, 10);
    }
    setValues(next);
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [editing, fechaProduccion, initialTipoCosteo, open]);

  function errorText(code: CostoLoteFieldError | undefined): string | undefined {
    if (!code) return undefined;
    const keyByCode: Record<CostoLoteFieldError, string> = {
      required: 'errorRequired',
      invalid: 'errorInvalid',
      maxLength: 'errorMaxLength',
      maxDecimals: 'errorMaxDecimals',
      presentationRequired: 'errorPresentationRequired',
      tariffRequired: 'errorTariffRequired',
      amountRequired: 'errorAmountRequired',
      amountInvalid: 'errorAmountInvalid',
      dateBeforeProduction: 'errorDateBeforeProduction',
      futureDate: 'errorFutureDate',
      salesRequired: 'errorSalesRequired',
    };
    return t(keyByCode[code]);
  }

  function update<K extends keyof CostoLoteFormValues>(
    key: K,
    value: CostoLoteFormValues[K],
  ) {
    setValues((current) => ({ ...current, [key]: value }));
  }

  function selectTarifaFor(
    conceptId: number,
    scope: CostoLoteFormValues['scope'],
    presentationId: string,
  ): string {
    const presentation =
      scope === 'direct' && presentationId ? Number(presentationId) : null;
    const tarifa = buscarTarifaVigente(
      tarifas,
      conceptId,
      presentation,
      values.fechaCosto || hoy,
    );
    return tarifa ? String(tarifa.tarifaConceptoId) : '';
  }

  function onConceptChange(event: SelectChangeEvent) {
    const conceptId = Number(event.target.value);
    const selected = conceptos.find((item) => item.conceptoCostoId === conceptId) ?? null;
    setValues((current) => {
      const scope = selected?.requierePresentacion ? 'direct' : current.scope;
      const tarifaId = selectTarifaFor(conceptId, scope, current.presentacionCafeId);
      return {
        ...current,
        conceptoCostoId: event.target.value,
        scope,
        rateMode: selected?.baseCalculo === 7 || !tarifaId ? 'manual' : 'tariff',
        tarifaConceptoId: tarifaId,
      };
    });
  }

  function onScopeChange(event: React.ChangeEvent<HTMLInputElement>) {
    const scope = event.target.value as CostoLoteFormValues['scope'];
    setValues((current) => ({
      ...current,
      scope,
      presentacionCafeId: scope === 'shared' ? '' : current.presentacionCafeId,
      tipoCafeId: scope === 'shared' ? '' : current.tipoCafeId,
      tarifaConceptoId: concepto
        ? selectTarifaFor(
            concepto.conceptoCostoId,
            scope,
            scope === 'direct' ? current.presentacionCafeId : '',
          )
        : '',
    }));
  }

  function onPresentationChange(event: SelectChangeEvent) {
    const presentationId = event.target.value;
    setValues((current) => {
      const tariffId = concepto
        ? selectTarifaFor(concepto.conceptoCostoId, 'direct', presentationId)
        : '';
      return {
        ...current,
        presentacionCafeId: presentationId,
        tarifaConceptoId: tariffId,
        rateMode: tariffId ? current.rateMode : 'manual',
      };
    });
  }

  function onRateModeChange(event: React.ChangeEvent<HTMLInputElement>) {
    const rateMode = event.target.value as CostoLoteFormValues['rateMode'];
    setValues((current) => ({
      ...current,
      rateMode,
      tarifaConceptoId:
        rateMode === 'tariff' && concepto && !current.tarifaConceptoId
          ? selectTarifaFor(concepto.conceptoCostoId, current.scope, current.presentacionCafeId)
          : current.tarifaConceptoId,
    }));
  }

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  async function submit() {
    if (saving) return;
    if (!concepto) {
      setSubmitted(true);
      setDialogError(t('fieldRequired'));
      return;
    }

    setSubmitted(true);
    setDialogError(null);

    const currentErrors: CostoLoteFormErrors = validateCostoLoteInput(values, {
      concepto,
      tarifas,
      fechaProduccion,
      hoy,
      loteTieneVentas,
    });

    if (Object.keys(currentErrors).length > 0) {
      setDialogError(t('validationErrorSummary'));
      return;
    }

    setSaving(true);
    try {
      const payload = buildCostoLotePayload(values, concepto);
      if (editing) {
        await actualizarCostoLote(loteId, editing.costoLoteId, {
          presentacionCafeId: payload.presentacionCafeId,
          tipoCafeId: payload.tipoCafeId,
          tarifaConceptoId: payload.tarifaConceptoId,
          monto: payload.monto,
          fechaCosto: payload.fechaCosto,
          proveedorNombre: payload.proveedorNombre,
          referenciaDocumento: payload.referenciaDocumento,
          observacion: payload.observacion,
        });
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

  const requiresPresentation = concepto?.requierePresentacion === true;
  const manualBase = concepto?.baseCalculo === 7;

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="md">
      <DialogTitle>
        {editing ? t('costDialogEditTitle') : t('costDialogCreateTitle')}
      </DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Typography variant="body2" color="text.secondary">
            {t('costDialogSubtitle')}
          </Typography>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <FormControl fullWidth disabled={editing !== null}>
              <InputLabel id="costo-tipo-label">{t('costType')}</InputLabel>
              <Select
                labelId="costo-tipo-label"
                label={t('costType')}
                value={values.tipoCosteo}
                onChange={(event) => update('tipoCosteo', event.target.value as '1' | '2')}
              >
                <MenuItem value="1">{t('typeEstimado')}</MenuItem>
                <MenuItem value="2">{t('typeReal')}</MenuItem>
              </Select>
            </FormControl>

            <FormControl fullWidth disabled={editing !== null} error={Boolean(errors.conceptoCostoId)}>
              <InputLabel id="costo-concepto-label">{t('costConcept')}</InputLabel>
              <Select
                labelId="costo-concepto-label"
                label={t('costConcept')}
                value={values.conceptoCostoId}
                onChange={onConceptChange}
              >
                {conceptos
                  .filter((item) => item.estado === 1 && !item.esSistema)
                  .map((item) => (
                    <MenuItem key={item.conceptoCostoId} value={String(item.conceptoCostoId)}>
                      {item.codigo} · {item.nombre}
                    </MenuItem>
                  ))}
              </Select>
              {errors.conceptoCostoId ? (
                <FormHelperText>{errorText(errors.conceptoCostoId)}</FormHelperText>
              ) : null}
            </FormControl>
          </Stack>

          <FormControl>
            <Typography variant="subtitle2" sx={{ mb: 0.5 }}>
              {t('costScope')}
            </Typography>
            <RadioGroup row value={values.scope} onChange={onScopeChange}>
              <FormControlLabel
                value="shared"
                control={<Radio />}
                label={t('costScopeShared')}
                disabled={requiresPresentation || editing !== null}
              />
              <FormControlLabel
                value="direct"
                control={<Radio />}
                label={t('costScopeDirect')}
                disabled={editing !== null}
              />
            </RadioGroup>
          </FormControl>

          {values.scope === 'direct' ? (
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <FormControl
                fullWidth
                error={Boolean(errors.presentacionCafeId)}
                disabled={editing !== null}
              >
                <InputLabel id="costo-presentacion-label">{t('costPresentation')}</InputLabel>
                <Select
                  labelId="costo-presentacion-label"
                  label={t('costPresentation')}
                  value={values.presentacionCafeId}
                  onChange={onPresentationChange}
                >
                  {presentaciones
                    .filter((item) => item.estado === 1)
                    .map((item) => (
                      <MenuItem
                        key={item.presentacionCafeId}
                        value={String(item.presentacionCafeId)}
                      >
                        {item.nombre}
                      </MenuItem>
                    ))}
                </Select>
                {errors.presentacionCafeId ? (
                  <FormHelperText>{errorText(errors.presentacionCafeId)}</FormHelperText>
                ) : null}
              </FormControl>

              <FormControl fullWidth disabled={editing !== null}>
                <InputLabel id="costo-tipo-cafe-label">{t('costCoffeeType')}</InputLabel>
                <Select
                  labelId="costo-tipo-cafe-label"
                  label={t('costCoffeeType')}
                  value={values.tipoCafeId}
                  onChange={(event) => update('tipoCafeId', event.target.value)}
                >
                  <MenuItem value="">{t('costAllTypes')}</MenuItem>
                  {tiposCafe
                    .filter((item) => item.estado === 1)
                    .map((item) => (
                      <MenuItem key={item.tipoCafeId} value={String(item.tipoCafeId)}>
                        {item.nombre}
                      </MenuItem>
                    ))}
                </Select>
              </FormControl>
            </Stack>
          ) : null}

          <Divider />

          <FormControl>
            <Typography variant="subtitle2" sx={{ mb: 0.5 }}>
              {t('costRateMode')}
            </Typography>
            <RadioGroup row value={values.rateMode} onChange={onRateModeChange}>
              <FormControlLabel
                value="tariff"
                control={<Radio />}
                label={t('costRateAutomatic')}
                disabled={manualBase || availableTarifas.length === 0}
              />
              <FormControlLabel
                value="manual"
                control={<Radio />}
                label={t('costRateManual')}
              />
            </RadioGroup>
          </FormControl>

          {values.rateMode === 'tariff' ? (
            <FormControl fullWidth error={Boolean(errors.tarifaConceptoId)}>
              <InputLabel id="costo-tarifa-label">{t('costRate')}</InputLabel>
              <Select
                labelId="costo-tarifa-label"
                label={t('costRate')}
                value={values.tarifaConceptoId}
                onChange={(event) => update('tarifaConceptoId', event.target.value)}
              >
                {availableTarifas.map((tarifa) => (
                  <MenuItem
                    key={tarifa.tarifaConceptoId}
                    value={String(tarifa.tarifaConceptoId)}
                  >
                    {concepto?.baseCalculo === 5 || concepto?.baseCalculo === 6
                      ? formatPercent(locale, tarifa.valor)
                      : formatNumber(locale, tarifa.valor)}
                    {' · '}
                    {formatCostDate(locale, tarifa.vigenteDesde)}
                    {tarifa.porcentajeDesperdicio > 0
                      ? ` · ${t('waste')} ${formatPercent(locale, tarifa.porcentajeDesperdicio)}`
                      : ''}
                  </MenuItem>
                ))}
              </Select>
              {errors.tarifaConceptoId ? (
                <FormHelperText>{errorText(errors.tarifaConceptoId)}</FormHelperText>
              ) : null}
              {availableTarifas.length === 0 ? (
                <Alert severity="warning" sx={{ mt: 1 }}>
                  {t('missingTariffMessage')}{' '}
                  <Link href={COSTOS_ROUTE}>{t('missingTariffAction')}</Link>
                </Alert>
              ) : null}
            </FormControl>
          ) : null}

          {values.rateMode === 'manual' ? (
            <TextField
              fullWidth
              label={t('costAmount')}
              value={values.monto}
              onChange={(event) => update('monto', event.target.value)}
              error={Boolean(errors.monto)}
              helperText={errorText(errors.monto)}
              inputProps={{ inputMode: 'decimal' }}
            />
          ) : null}

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              fullWidth
              type="date"
              label={t('costDate')}
              value={values.fechaCosto}
              onChange={(event) => update('fechaCosto', event.target.value)}
              error={Boolean(errors.fechaCosto)}
              helperText={errorText(errors.fechaCosto)}
              slotProps={{
                inputLabel: { shrink: true },
                htmlInput: {
                  min: fechaProduccion.slice(0, 10),
                  max: hoy,
                },
              }}
            />
            <TextField
              fullWidth
              label={t('costProvider')}
              value={values.proveedorNombre}
              onChange={(event) => update('proveedorNombre', event.target.value)}
              error={Boolean(errors.proveedorNombre)}
              helperText={errorText(errors.proveedorNombre)}
            />
          </Stack>

          <TextField
            fullWidth
            label={t('costReference')}
            value={values.referenciaDocumento}
            onChange={(event) => update('referenciaDocumento', event.target.value)}
            error={Boolean(errors.referenciaDocumento)}
            helperText={errorText(errors.referenciaDocumento)}
          />

          <TextField
            fullWidth
            multiline
            minRows={2}
            label={t('costObservation')}
            value={values.observacion}
            onChange={(event) => update('observacion', event.target.value)}
            error={Boolean(errors.observacion)}
            helperText={errorText(errors.observacion)}
          />

          {availableTarifas.length === 0 && values.rateMode === 'manual' ? (
            <Alert severity="info">
              {t('missingTariffMessage')}{' '}
              <Link href={COSTOS_ROUTE}>{t('missingTariffAction')}</Link>
            </Alert>
          ) : null}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button variant="contained" onClick={() => void submit()} disabled={saving}>
          {saving ? t('saving') : editing ? t('save') : t('registerCost')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
