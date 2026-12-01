'use client';

import { useEffect, useMemo, useState } from 'react';

import Alert from '@mui/material/Alert';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Checkbox from '@mui/material/Checkbox';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControl from '@mui/material/FormControl';
import FormHelperText from '@mui/material/FormHelperText';
import InputLabel from '@mui/material/InputLabel';
import ListItemText from '@mui/material/ListItemText';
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
  type IncentivoCompraCafe,
  type TipoCompraCafe,
  type VariedadCafe,
} from '@/lib/compras/cafe';
import {
  CAFICULTORES_PATH,
  INCENTIVOS_COMPRA_CAFE_PATH,
  TIPOS_COMPRA_CAFE_PATH,
  VARIEDADES_CAFE_PATH,
} from '@/lib/compras/catalogos';
import {
  buildCompraCafePayload as buildPayload,
  todayIsoUtc,
  validateCompraCafeInput,
  type CompraCafeFieldError,
  type CompraCafeFormValues,
} from '@/lib/compras/operations';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type CompraCafeFormDialogProps = {
  open: boolean;
  onClose: () => void;
  onCreated: (compra: CompraCafeDetalle) => void;
  canLoadCaficultores: boolean;
  canLoadTipos: boolean;
  canLoadVariedades: boolean;
  canLoadIncentivos: boolean;
};

export function CompraCafeFormDialog({
  open,
  onClose,
  onCreated,
  canLoadCaficultores,
  canLoadTipos,
  canLoadVariedades,
  canLoadIncentivos,
}: CompraCafeFormDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [caficultores, setCaficultores] = useState<Caficultor[]>([]);
  const [tipos, setTipos] = useState<TipoCompraCafe[]>([]);
  const [variedades, setVariedades] = useState<VariedadCafe[]>([]);
  const [incentivos, setIncentivos] = useState<IncentivoCompraCafe[]>([]);
  const [catalogLoading, setCatalogLoading] = useState(false);
  const [catalogError, setCatalogError] = useState<string | null>(null);

  const [caficultorId, setCaficultorId] = useState('');
  const [fechaCompra, setFechaCompra] = useState(todayIsoUtc());
  const [tipoCompraCafeId, setTipoCompraCafeId] = useState('');
  const [variedadCafeId, setVariedadCafeId] = useState('');
  const [pesoInicialKg, setPesoInicialKg] = useState('');
  const [precioCarga, setPrecioCarga] = useState('');
  const [incentivoIds, setIncentivoIds] = useState<string[]>([]);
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
    incentivoIds,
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
  const activeIncentivos = useMemo(
    () => incentivos.filter((item) => item.estado === 1),
    [incentivos],
  );
  const selectedIncentivos = useMemo(
    () =>
      activeIncentivos.filter((item) =>
        incentivoIds.includes(String(item.incentivoCompraCafeId)),
      ),
    [activeIncentivos, incentivoIds],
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
  const liquidacion = useMemo(() => {
    if (!selectedTipo || pesoNumerico <= 0 || precioNumerico <= 0) return null;

    return calcularLiquidacionCompra({
      pesoKg: pesoNumerico,
      precioCarga: precioNumerico,
      porcentajePrecioCarga: selectedTipo.porcentajePrecioCarga,
      valorAdicionalPorKg: selectedTipo.valorAdicionalPorKg,
      incentivos: selectedIncentivos.map((item) => ({
        incentivoCompraCafeId: item.incentivoCompraCafeId,
        codigo: item.codigo,
        nombre: item.nombre,
        modalidad: item.modalidad,
        valor: item.valor,
      })),
    });
  }, [pesoNumerico, precioNumerico, selectedTipo, selectedIncentivos]);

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
      if (canLoadIncentivos) {
        tasks.push(
          apiFetch<IncentivoCompraCafe[]>(INCENTIVOS_COMPRA_CAFE_PATH).then(
            setIncentivos,
          ),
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

    setCaficultorId('');
    setFechaCompra(todayIsoUtc());
    setTipoCompraCafeId('');
    setVariedadCafeId('');
    setPesoInicialKg('');
    setPrecioCarga('');
    setIncentivoIds([]);
    setObservacion('');
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
    void loadCatalogos();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open]);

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
        return tco('incentivoInvalid');
      case 'duplicate':
        return tco('incentivoDuplicate');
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
      const payload = buildPayload(values);
      const created = await apiFetch<CompraCafeDetalle>(COMPRAS_CAFE_PATH, {
        method: 'POST',
        body: JSON.stringify(payload),
      });

      onCreated(created);
      onClose();
    } catch (requestError) {
      setDialogError(
        resolveInventoryError(requestError, tco('errorCreatingCompra'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        }),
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
      <DialogTitle>{tco('newCompraTitle')}</DialogTitle>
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

          {canLoadIncentivos ? (
            <FormControl fullWidth error={Boolean(errors.incentivoIds)} disabled={saving}>
              <InputLabel id="compra-incentivos-label">{tco('incentivos')}</InputLabel>
              <Select<string[]>
                multiple
                labelId="compra-incentivos-label"
                label={tco('incentivos')}
                value={incentivoIds}
                onChange={(event: SelectChangeEvent<string[]>) => {
                  const value = event.target.value;
                  setIncentivoIds(typeof value === 'string' ? value.split(',') : value);
                }}
                renderValue={(selected) =>
                  selected.length === 0
                    ? tco('noIncentivosSeleccionados')
                    : selected
                        .map((id) => {
                          const item = activeIncentivos.find(
                            (incentivo) =>
                              String(incentivo.incentivoCompraCafeId) === id,
                          );
                          return item ? item.nombre : id;
                        })
                        .join(', ')
                }
              >
                {activeIncentivos.map((item) => (
                  <MenuItem
                    key={item.incentivoCompraCafeId}
                    value={String(item.incentivoCompraCafeId)}
                  >
                    <Checkbox
                      checked={incentivoIds.includes(
                        String(item.incentivoCompraCafeId),
                      )}
                    />
                    <ListItemText
                      primary={`${item.codigo} — ${item.nombre}`}
                      secondary={`${tco(modalidadIncentivoKey(item.modalidad))} · ${
                        item.modalidad === 2
                          ? formatPorcentaje(locale, item.valor)
                          : formatCop(locale, item.valor)
                      }`}
                    />
                  </MenuItem>
                ))}
              </Select>
              <FormHelperText>
                {fieldErrorText('incentivoIds', errors.incentivoIds) ??
                  (activeIncentivos.length === 0
                    ? tco('noActiveIncentivos')
                    : tco('incentivosHelp'))}
              </FormHelperText>
            </FormControl>
          ) : null}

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
                        valor: formatCop(locale, selectedTipo.valorAdicionalPorKg),
                      })}
                    </Typography>
                  ) : null}

                  {liquidacion.incentivos.map((item) => (
                    <Stack
                      key={item.incentivoCompraCafeId ?? item.codigo ?? item.nombre}
                      direction="row"
                      justifyContent="space-between"
                      spacing={2}
                    >
                      <Typography variant="body2" color="text.secondary">
                        {item.nombre ?? item.codigo} (
                        {tco(modalidadIncentivoKey(item.modalidad))})
                      </Typography>
                      <Typography variant="body2">
                        {formatCop(locale, item.montoCalculado)}
                      </Typography>
                    </Stack>
                  ))}

                  <Stack direction="row" justifyContent="space-between" spacing={2}>
                    <Typography variant="subtitle2">{tco('valorIncentivos')}</Typography>
                    <Typography variant="subtitle2">
                      {formatCop(locale, liquidacion.valorIncentivos)}
                    </Typography>
                  </Stack>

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
          {saving ? tco('creatingCompra') : tco('createCompraAction')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
