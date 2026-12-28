'use client';

import { useEffect, useMemo, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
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

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  COMPRAS_CAFE_PATH,
  PESO_CARGA_CAFE_KG,
  calcularLiquidacionCompra,
  calcularPrecioFinalPorKg,
  decimalPlaces,
  formatCop,
  formatPorcentaje,
  modalidadIncentivoKey,
  parseDecimalInput,
  type Caficultor,
  type CompraCafeDetalle,
  type ModalidadIncentivoCompraCafe,
  type TipoCompraCafe,
  type VariedadCafe,
} from '@/lib/compras/cafe';
import {
  CAFICULTORES_PATH,
  TIPOS_COMPRA_CAFE_PATH,
  VARIEDADES_CAFE_PATH,
} from '@/lib/compras/catalogos';
import {
  buildCompraCafePayload as buildPayload,
  buildUpdateCompraCafePayload as buildUpdatePayload,
  compraCafeFormValuesFromDetalle,
  validateCompraCafeInput,
  type CompraCafeFieldError,
  type CompraCafeFormValues,
} from '@/lib/compras/operations';
import { todayBusinessDate } from '@/lib/fechas';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type CompraCafeFormDialogProps = {
  open: boolean;
  onClose: () => void;
  onCreated: (compra: CompraCafeDetalle) => void;
  compra?: CompraCafeDetalle | null;
  onUpdated?: (compra: CompraCafeDetalle | null) => void;
  canLoadCaficultores: boolean;
  canLoadTipos: boolean;
  canLoadVariedades: boolean;
};

export function CompraCafeFormDialog({
  open,
  onClose,
  onCreated,
  compra = null,
  onUpdated,
  canLoadCaficultores,
  canLoadTipos,
  canLoadVariedades,
}: CompraCafeFormDialogProps) {
  const isEditing = Boolean(compra);
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [caficultores, setCaficultores] = useState<Caficultor[]>([]);
  const [tipos, setTipos] = useState<TipoCompraCafe[]>([]);
  const [variedades, setVariedades] = useState<VariedadCafe[]>([]);
  const [catalogLoading, setCatalogLoading] = useState(false);
  const [catalogError, setCatalogError] = useState<string | null>(null);

  const [caficultorId, setCaficultorId] = useState('');
  const [fechaCompra, setFechaCompra] = useState(todayBusinessDate());
  const [tipoCompraCafeId, setTipoCompraCafeId] = useState('');
  const [variedadCafeId, setVariedadCafeId] = useState('');
  const [pesoInicialKg, setPesoInicialKg] = useState('');
  const [precioCarga, setPrecioCarga] = useState('');
  const [incentivoModalidad, setIncentivoModalidad] = useState<
    '' | '1' | '2'
  >('');
  const [incentivoValor, setIncentivoValor] = useState('');
  const [observacion, setObservacion] = useState('');

  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const values: CompraCafeFormValues = {
    caficultorId,
    fechaCompra,
    tipoCompraCafeId,
    variedadCafeId,
    pesoInicialKg,
    precioCarga,
    incentivoModalidad,
    incentivoValor,
    observacion,
  };
  const errors = submitted ? validateCompraCafeInput(values) : {};

  const activeCaficultores = useMemo(
    () => caficultores.filter((item) => item.estado === 1),
    [caficultores],
  );
  const activeTipos = useMemo(
    () => tipos.filter((item) => item.estado === 1),
    [tipos],
  );
  const activeVariedades = useMemo(
    () => variedades.filter((item) => item.estado === 1),
    [variedades],
  );
  const selectedTipo = useMemo(
    () =>
      activeTipos.find(
        (item) => String(item.tipoCompraCafeId) === tipoCompraCafeId,
      ) ?? null,
    [activeTipos, tipoCompraCafeId],
  );
  const pesoNumerico = parseDecimalInput(pesoInicialKg) ?? 0;
  const precioNumerico = parseDecimalInput(precioCarga) ?? 0;
  const precioCargaValido =
    precioNumerico > 0 && decimalPlaces(precioCarga) <= 2;
  const precioPorKg =
    precioNumerico > 0 ? precioNumerico / PESO_CARGA_CAFE_KG : null;
  const incentivoPreview = useMemo(() => {
    if (incentivoModalidad !== '1' && incentivoModalidad !== '2') return null;

    const valorNumerico = parseDecimalInput(incentivoValor);
    if (valorNumerico === null || valorNumerico <= 0) return null;
    if (decimalPlaces(incentivoValor) > 4) return null;
    if (incentivoModalidad === '2' && valorNumerico > 100) return null;

    return {
      modalidad: Number(incentivoModalidad) as ModalidadIncentivoCompraCafe,
      valor: valorNumerico,
    };
  }, [incentivoModalidad, incentivoValor]);
  const liquidacion = useMemo(() => {
    if (!selectedTipo || pesoNumerico <= 0 || precioNumerico <= 0) return null;

    return calcularLiquidacionCompra({
      pesoKg: pesoNumerico,
      precioCarga: precioNumerico,
      porcentajePrecioCarga: selectedTipo.porcentajePrecioCarga,
      incentivo: incentivoPreview,
    });
  }, [pesoNumerico, precioNumerico, selectedTipo, incentivoPreview]);

  async function loadCatalogos() {
    if (!open) return;

    setCatalogLoading(true);
    setCatalogError(null);

    try {
      const tasks: Promise<void>[] = [];

      if (canLoadCaficultores) {
        tasks.push(
          apiFetch<Caficultor[]>(CAFICULTORES_PATH).then(setCaficultores),
        );
      }
      if (canLoadTipos) {
        tasks.push(
          apiFetch<TipoCompraCafe[]>(TIPOS_COMPRA_CAFE_PATH).then(setTipos),
        );
      }
      if (canLoadVariedades) {
        tasks.push(
          apiFetch<VariedadCafe[]>(VARIEDADES_CAFE_PATH).then(setVariedades),
        );
      }

      await Promise.all(tasks);
    } catch (requestError) {
      setCatalogError(
        resolveInventoryError(requestError, tco('errorLoadingCatalogs'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        }),
      );
    } finally {
      setCatalogLoading(false);
    }
  }

  useEffect(() => {
    if (!open) return;

    const initial = compra
      ? compraCafeFormValuesFromDetalle(compra)
      : {
          caficultorId: '',
          fechaCompra: todayBusinessDate(),
          tipoCompraCafeId: '',
          variedadCafeId: '',
          pesoInicialKg: '',
          precioCarga: '',
          incentivoModalidad: '' as const,
          incentivoValor: '',
          observacion: '',
        };

    setCaficultorId(initial.caficultorId);
    setFechaCompra(initial.fechaCompra);
    setTipoCompraCafeId(initial.tipoCompraCafeId);
    setVariedadCafeId(initial.variedadCafeId);
    setPesoInicialKg(initial.pesoInicialKg);
    setPrecioCarga(initial.precioCarga);
    setIncentivoModalidad(initial.incentivoModalidad);
    setIncentivoValor(initial.incentivoValor);
    setObservacion(initial.observacion);
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
    void loadCatalogos();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, compra?.compraCafeId]);

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  function fieldErrorText(
    field: keyof CompraCafeFormValues,
    error?: CompraCafeFieldError,
  ): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'required':
        if (field === 'caficultorId') return tco('caficultorRequired');
        if (field === 'tipoCompraCafeId') return tco('tipoCompraRequired');
        if (field === 'variedadCafeId') return tco('variedadRequired');
        if (field === 'fechaCompra') return tco('fechaCompraRequired');
        if (field === 'pesoInicialKg') return tco('pesoRequired');
        if (field === 'precioCarga') return tco('priceRequired');
        if (field === 'incentivoModalidad') return tco('incentiveModalityRequired');
        if (field === 'incentivoValor') return tco('incentiveValueRequired');
        return tco('validationErrorSummary');
      case 'futureDate':
        return tco('fechaCompraFuture');
      case 'invalidDate':
        return tco('invalidDate');
      case 'invalidWeight':
        return tco('pesoInvalid');
      case 'tooManyDecimals':
        return tco('pesoTooManyDecimals');
      case 'invalidPrice':
        return tco('priceInvalid');
      case 'priceTooManyDecimals':
        return tco('priceTooManyDecimals');
      case 'invalidIncentive':
        return tco('incentiveValueInvalid');
      case 'incentiveTooManyDecimals':
        return tco('incentiveValueTooManyDecimals');
      case 'percentageTooHigh':
        return tco('percentageTooHigh');
      case 'maxLength':
        return tco('fieldTooLong', { max: 250 });
      default:
        return tco('validationErrorSummary');
    }
  }

  async function submit() {
    if (saving) return;

    setSubmitted(true);
    setDialogError(null);

    const currentErrors = validateCompraCafeInput(values);
    if (Object.keys(currentErrors).length > 0) {
      setDialogError(tco('validationErrorSummary'));
      return;
    }

    setSaving(true);

    try {
      if (compra) {
        await apiFetch<void>(`${COMPRAS_CAFE_PATH}/${compra.compraCafeId}`, {
          method: 'PUT',
          body: JSON.stringify(buildUpdatePayload(values)),
        });

        let updated: CompraCafeDetalle | null = null;
        try {
          updated = await apiFetch<CompraCafeDetalle>(
            `${COMPRAS_CAFE_PATH}/${compra.compraCafeId}`,
          );
        } catch {
          updated = null;
        }

        onUpdated?.(updated);
        onClose();
        return;
      }

      const payload = buildPayload(values);
      const created = await apiFetch<CompraCafeDetalle>(COMPRAS_CAFE_PATH, {
        method: 'POST',
        body: JSON.stringify(payload),
      });

      onCreated(created);
      onClose();
    } catch (requestError) {
      setDialogError(
        resolveInventoryError(
          requestError,
          tco(isEditing ? 'errorUpdatingCompra' : 'errorCreatingCompra'),
          {
            conflict: tco('conflictError'),
            forbidden: tco('forbiddenError'),
            notFound: tco('notFoundError'),
          },
        ),
      );
    } finally {
      setSaving(false);
    }
  }

  const submitDisabled =
    saving ||
    catalogLoading ||
    !precioCargaValido ||
    activeCaficultores.length === 0 ||
    activeTipos.length === 0 ||
    activeVariedades.length === 0;

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="md">
      <DialogTitle>{tco(isEditing ? 'editCompraTitle' : 'newCompraTitle')}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}
          {catalogError ? <Alert severity="error">{catalogError}</Alert> : null}
          {catalogLoading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : null}

          <FormControl fullWidth error={Boolean(errors.caficultorId)} disabled={saving}>
            <InputLabel id="compra-caficultor-label">{tco('caficultor')}</InputLabel>
            <Select
              labelId="compra-caficultor-label"
              label={tco('caficultor')}
              value={caficultorId}
              onChange={(event: SelectChangeEvent) => setCaficultorId(event.target.value)}
            >
              {activeCaficultores.map((item) => (
                <MenuItem key={item.caficultorId} value={String(item.caficultorId)}>
                  {item.nombre} — {item.numeroIdentificacion}
                </MenuItem>
              ))}
            </Select>
            <FormHelperText>
              {fieldErrorText('caficultorId', errors.caficultorId) ??
                (activeCaficultores.length === 0 ? tco('noActiveCaficultores') : undefined)}
            </FormHelperText>
          </FormControl>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              required
              type="date"
              label={tco('fechaCompra')}
              value={fechaCompra}
              onChange={(event) => setFechaCompra(event.target.value)}
              error={Boolean(errors.fechaCompra)}
              helperText={fieldErrorText('fechaCompra', errors.fechaCompra)}
              disabled={saving}
              fullWidth
              slotProps={{ inputLabel: { shrink: true } }}
            />

            <TextField
              required
              type="number"
              label={tco('pesoInicialKg')}
              value={pesoInicialKg}
              onChange={(event) => setPesoInicialKg(event.target.value)}
              error={Boolean(errors.pesoInicialKg)}
              helperText={
                fieldErrorText('pesoInicialKg', errors.pesoInicialKg) ??
                tco('pesoInicialHelp')
              }
              disabled={saving}
              fullWidth
              slotProps={{ htmlInput: { min: 0, step: '0.001' } }}
            />
          </Stack>

          <FormControl fullWidth error={Boolean(errors.tipoCompraCafeId)} disabled={saving}>
            <InputLabel id="compra-tipo-label">{tco('tipoCompra')}</InputLabel>
            <Select
              labelId="compra-tipo-label"
              label={tco('tipoCompra')}
              value={tipoCompraCafeId}
              onChange={(event: SelectChangeEvent) => setTipoCompraCafeId(event.target.value)}
            >
              {activeTipos.map((item) => (
                <MenuItem key={item.tipoCompraCafeId} value={String(item.tipoCompraCafeId)}>
                  {item.nombre} ({item.codigo})
                  {item.requiereSecado ? ` — ${tco('requiresDryingShort')}` : ''}
                </MenuItem>
              ))}
            </Select>
            <FormHelperText>
              {fieldErrorText('tipoCompraCafeId', errors.tipoCompraCafeId) ??
                (activeTipos.length === 0 ? tco('noActiveTipos') : undefined)}
            </FormHelperText>
          </FormControl>

          <FormControl fullWidth error={Boolean(errors.variedadCafeId)} disabled={saving}>
            <InputLabel id="compra-variedad-label">{tco('variedad')}</InputLabel>
            <Select
              labelId="compra-variedad-label"
              label={tco('variedad')}
              value={variedadCafeId}
              onChange={(event: SelectChangeEvent) => setVariedadCafeId(event.target.value)}
            >
              {activeVariedades.map((item) => (
                <MenuItem key={item.variedadCafeId} value={String(item.variedadCafeId)}>
                  {item.nombre} ({item.codigo})
                </MenuItem>
              ))}
            </Select>
            <FormHelperText>
              {fieldErrorText('variedadCafeId', errors.variedadCafeId) ??
                (activeVariedades.length === 0 ? tco('noActiveVariedades') : undefined)}
            </FormHelperText>
          </FormControl>

          <TextField
            required
            type="number"
            label={tco('precioCarga')}
            value={precioCarga}
            onChange={(event) => setPrecioCarga(event.target.value)}
            error={Boolean(errors.precioCarga)}
            helperText={
              fieldErrorText('precioCarga', errors.precioCarga) ??
              (precioPorKg != null
                ? tco('precioCargaEquivalent', {
                    value: formatCop(locale, precioPorKg),
                  })
                : tco('precioCargaCompraHelp'))
            }
            disabled={saving}
            fullWidth
            slotProps={{ htmlInput: { min: 0, step: '0.01' } }}
          />

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <FormControl
              fullWidth
              error={Boolean(errors.incentivoModalidad)}
              disabled={saving}
            >
              <InputLabel id="compra-incentivo-modalidad-label">
                {tco('incentiveOptional')}
              </InputLabel>
              <Select
                labelId="compra-incentivo-modalidad-label"
                label={tco('incentiveOptional')}
                value={incentivoModalidad}
                onChange={(event: SelectChangeEvent) =>
                  setIncentivoModalidad(
                    event.target.value === '1' || event.target.value === '2'
                      ? event.target.value
                      : '',
                  )
                }
              >
                <MenuItem value="">{tco('incentiveNone')}</MenuItem>
                <MenuItem value="1">{tco('incentiveFixedPerKg')}</MenuItem>
                <MenuItem value="2">{tco('incentivePercentage')}</MenuItem>
              </Select>
              <FormHelperText>
                {fieldErrorText(
                  'incentivoModalidad',
                  errors.incentivoModalidad,
                ) ?? tco('incentiveHelp')}
              </FormHelperText>
            </FormControl>

            {incentivoModalidad ? (
              <TextField
                type="number"
                label={tco('valor')}
                value={incentivoValor}
                onChange={(event) => setIncentivoValor(event.target.value)}
                error={Boolean(errors.incentivoValor)}
                helperText={
                  fieldErrorText('incentivoValor', errors.incentivoValor) ??
                  (incentivoModalidad === '2'
                    ? tco('incentiveValuePercentageHelp')
                    : tco('incentiveValueFixedHelp'))
                }
                disabled={saving}
                fullWidth
                slotProps={{
                  htmlInput: {
                    min: 0,
                    step: incentivoModalidad === '2' ? '0.01' : '0.0001',
                  },
                }}
              />
            ) : null}
          </Stack>

          <TextField
            label={tf('observation')}
            value={observacion}
            onChange={(event) => setObservacion(event.target.value)}
            error={Boolean(errors.observacion)}
            helperText={fieldErrorText('observacion', errors.observacion)}
            disabled={saving}
            fullWidth
            multiline
            minRows={2}
          />

          {liquidacion ? (
            <Card variant="outlined">
              <CardContent>
                <Stack spacing={1}>
                  <Typography variant="subtitle2">{tco('liquidationPreview')}</Typography>

                  <Stack direction="row" justifyContent="space-between" spacing={2}>
                    <Typography variant="body2">{tco('valorBase')}</Typography>
                    <Typography variant="body2">
                      {formatCop(locale, liquidacion.valorBase)}
                    </Typography>
                  </Stack>

                  {selectedTipo ? (
                    <Typography variant="caption" color="text.secondary">
                      {tco('tipoCondicionPreview', {
                        porcentaje: formatPorcentaje(
                          locale,
                          selectedTipo.porcentajePrecioCarga,
                        ),
                      })}
                    </Typography>
                  ) : null}

                  {liquidacion.incentivo ? (
                    <Stack
                      direction="row"
                      justifyContent="space-between"
                      spacing={2}
                    >
                      <Typography variant="body2" color="text.secondary">
                        {tco(
                          modalidadIncentivoKey(liquidacion.incentivo.modalidad),
                        )}{' '}
                        ·{' '}
                        {liquidacion.incentivo.modalidad === 2
                          ? formatPorcentaje(
                              locale,
                              liquidacion.incentivo.valor,
                            )
                          : formatCop(locale, liquidacion.incentivo.valor)}
                      </Typography>
                      <Typography variant="body2">
                        {formatCop(locale, liquidacion.incentivo.montoCalculado)}
                      </Typography>
                    </Stack>
                  ) : null}

                  <Stack direction="row" justifyContent="space-between" spacing={2}>
                    <Typography variant="subtitle1">
                      {tco('precioFinalPorKg')}
                    </Typography>
                    <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                      {formatCop(
                        locale,
                        calcularPrecioFinalPorKg(
                          liquidacion.totalPagar,
                          pesoNumerico,
                        ),
                      )}
                    </Typography>
                  </Stack>

                  <Stack direction="row" justifyContent="space-between" spacing={2}>
                    <Typography variant="h5" sx={{ fontWeight: 700 }}>
                      {tco('totalPagar')}
                    </Typography>
                    <Typography variant="h5" sx={{ fontWeight: 700 }}>
                      {formatCop(locale, liquidacion.totalPagar)}
                    </Typography>
                  </Stack>

                  <Typography variant="caption" color="text.secondary">
                    {tco('serverValidatesNote')}
                  </Typography>
                </Stack>
              </CardContent>
            </Card>
          ) : null}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button
          variant="contained"
          onClick={() => void submit()}
          disabled={submitDisabled}
        >
          {saving
            ? tco(isEditing ? 'updatingCompra' : 'creatingCompra')
            : tco(isEditing ? 'saveCompraChanges' : 'createCompraAction')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
