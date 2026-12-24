'use client';

import { useEffect, useMemo, useState } from 'react';

import AddIcon from '@mui/icons-material/Add';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import FormControl from '@mui/material/FormControl';
import FormHelperText from '@mui/material/FormHelperText';
import IconButton from '@mui/material/IconButton';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  formatFecha,
  type InventarioCompraCafeResumen,
} from '@/lib/compras/cafe';
import {
  formatGrams,
  formatKg,
  formatNumber,
  isCatalogoActivo,
  type PresentacionCafe,
  type TipoCafe,
  type TipoTuesteCafe,
} from '@/lib/inventario/cafe';
import {
  buildCreateLotePayload,
  calcularFechaVencimiento,
  INVENTARIO_COMPRA_CAFE_TOLERANCIA_KG,
  LOTE_CODE_MAX_LENGTH,
  OBSERVACION_MAX_LENGTH,
  resolveConsumoLineas,
  resolveIngresoLineas,
  resolveInventoryError,
  tieneMateriaPrimaDisponible,
  todayIsoUtc,
  validateCreateLoteInput,
  type ConsumoLineaFieldError,
  type ConsumoLineaInput,
  type CreateLoteOperationResult,
  type IngresoLineaFieldError,
  type IngresoLineaInput,
  type IngresoLineaResult,
  type LoteFieldError,
  type LoteFormValues,
} from '@/lib/inventario/operations';

let nextLineId = 1;
let nextConsumoLineId = 1;

function createEmptyLine(): IngresoLineaInput {
  const id = `ingreso-${nextLineId}`;
  nextLineId += 1;

  return {
    id,
    presentacionCafeId: '',
    tipoCafeId: '',
    cantidad: '',
  };
}

function createEmptyConsumoLine(): ConsumoLineaInput {
  const id = `consumo-${nextConsumoLineId}`;
  nextConsumoLineId += 1;

  return {
    id,
    compraCafeId: '',
    pesoKg: '',
  };
}

export type CreateLoteDialogProps = {
  open: boolean;
  onClose: () => void;
  onCreated: (result: CreateLoteOperationResult) => void;
  canLoadCatalogos: boolean;
  canLoadTipoTueste: boolean;
  canLoadInventario: boolean;
  presentaciones: readonly PresentacionCafe[];
  tiposCafe: readonly TipoCafe[];
  tiposTueste: readonly TipoTuesteCafe[];
  inventarioCompras: readonly InventarioCompraCafeResumen[];
  catalogsLoading: boolean;
  catalogsError: string | null;
};

export function CreateLoteDialog({
  open,
  onClose,
  onCreated,
  canLoadCatalogos,
  canLoadTipoTueste,
  canLoadInventario,
  presentaciones,
  tiposCafe,
  tiposTueste,
  inventarioCompras,
  catalogsLoading,
  catalogsError,
}: CreateLoteDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ti = useTranslations('inventory');
  const locale = useLocale();

  const [codigoLote, setCodigoLote] = useState('');
  const [fechaProduccion, setFechaProduccion] = useState('');
  // Fecha de envasado se conserva internamente por compatibilidad, pero no se captura en la UI.
  const fechaEnvasado = '';
  const fechaVencimiento = calcularFechaVencimiento(fechaProduccion);
  const [observacion, setObservacion] = useState('');
  const [tipoTuesteCafeId, setTipoTuesteCafeId] = useState('');
  const [consumoLineas, setConsumoLineas] = useState<ConsumoLineaInput[]>([]);
  const [lineas, setLineas] = useState<IngresoLineaInput[]>([]);
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const todayIso = todayIsoUtc();

  const activePresentaciones = useMemo(
    () => presentaciones.filter((presentacion) => isCatalogoActivo(presentacion.estado)),
    [presentaciones],
  );
  const activeTiposCafe = useMemo(
    () => tiposCafe.filter((tipoCafe) => isCatalogoActivo(tipoCafe.estado)),
    [tiposCafe],
  );
  const activeTiposTueste = useMemo(
    () => tiposTueste.filter((tipoTueste) => isCatalogoActivo(tipoTueste.estado)),
    [tiposTueste],
  );
  const activeCompras = useMemo(
    () =>
      inventarioCompras.filter(
        (compra) =>
          compra.pesoDisponibleKg > INVENTARIO_COMPRA_CAFE_TOLERANCIA_KG,
      ),
    [inventarioCompras],
  );
  const hasMateriaPrima = useMemo(
    () => tieneMateriaPrimaDisponible(inventarioCompras),
    [inventarioCompras],
  );
  const hasInactiveCatalogs =
    activePresentaciones.length !== presentaciones.length ||
    activeTiposCafe.length !== tiposCafe.length;
  const catalogsReady =
    canLoadCatalogos &&
    canLoadTipoTueste &&
    !catalogsLoading &&
    !catalogsError &&
    activePresentaciones.length > 0 &&
    activeTiposCafe.length > 0 &&
    activeTiposTueste.length > 0;
  const values: LoteFormValues = {
    codigoLote,
    fechaProduccion,
    fechaEnvasado,
    fechaVencimiento,
    observacion,
    tipoTuesteCafeId,
  };
  const lotErrors = submitted ? validateCreateLoteInput(values, todayIso) : {};
  const consumoResolution = useMemo(
    () =>
      resolveConsumoLineas(
        canLoadInventario ? consumoLineas : [],
        inventarioCompras,
      ),
    [canLoadInventario, consumoLineas, inventarioCompras],
  );
  const lineResolution = useMemo(
    () => resolveIngresoLineas(catalogsReady ? lineas : [], presentaciones, tiposCafe),
    [catalogsReady, lineas, presentaciones, tiposCafe],
  );

  const { sortedRows: sortedConsumoLineas, sortProps: consumoSortProps } = useTableSort(
    consumoLineas,
    {
      compra: (linea) => {
        const compra = activeCompras.find(
          (item) => item.compraCafeId === Number(linea.compraCafeId),
        );
        return compra
          ? `#${compra.numeroCompra} ${compra.caficultorNombreAplicado} ${compra.variedadNombreAplicado ?? ''} ${compra.tipoCompraNombreAplicado}`
          : null;
      },
      fechaCompra: (linea) =>
        activeCompras.find((item) => item.compraCafeId === Number(linea.compraCafeId))
          ?.fechaCompra,
      disponible: (linea) =>
        activeCompras.find((item) => item.compraCafeId === Number(linea.compraCafeId))
          ?.pesoDisponibleKg,
      tipoCafe: (linea) => {
        const compra = activeCompras.find(
          (item) => item.compraCafeId === Number(linea.compraCafeId),
        );
        return compra
          ? `${compra.variedadNombreAplicado ?? ti('notSpecified')} / ${compra.tipoCompraNombreAplicado}`
          : null;
      },
      consumoKg: (linea) => (linea.pesoKg === '' ? null : Number(linea.pesoKg)),
    },
  );

  const { sortedRows: sortedLineas, sortProps: lineaSortProps } = useTableSort(lineas, {
    presentacion: (linea) =>
      activePresentaciones.find(
        (item) => item.presentacionCafeId === Number(linea.presentacionCafeId),
      )?.nombre,
    tipoCafe: (linea) =>
      activeTiposCafe.find((item) => item.tipoCafeId === Number(linea.tipoCafeId))
        ?.nombre,
    cantidad: (linea) => (linea.cantidad === '' ? null : Number(linea.cantidad)),
    pesoUnitario: (linea) =>
      activePresentaciones.find(
        (item) => item.presentacionCafeId === Number(linea.presentacionCafeId),
      )?.pesoUnitarioGramos,
    pesoNeto: (linea) =>
      lineResolution.lines.find((line) => line.id === linea.id)?.pesoNetoKg,
  });

  useEffect(() => {
    if (!open) return;

    setCodigoLote('');
    setFechaProduccion(todayIsoUtc());
    // setFechaEnvasado('');
    // fechaVencimiento se calcula automáticamente.
    setObservacion('');
    setTipoTuesteCafeId('');
    setConsumoLineas(canLoadInventario ? [createEmptyConsumoLine()] : []);
    setLineas([createEmptyLine()]);
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open]);

  useEffect(() => {
    if (!open || !catalogsReady) return;

    setLineas((current) => (current.length > 0 ? current : [createEmptyLine()]));
  }, [open, catalogsReady]);

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  function updateConsumoLine(id: string, patch: Partial<ConsumoLineaInput>) {
    setConsumoLineas((current) =>
      current.map((linea) => (linea.id === id ? { ...linea, ...patch } : linea)),
    );
  }

  function addConsumoLine() {
    if (!canLoadInventario) return;
    setConsumoLineas((current) => [...current, createEmptyConsumoLine()]);
  }

  function removeConsumoLine(id: string) {
    setConsumoLineas((current) => current.filter((linea) => linea.id !== id));
  }

  function updateLine(id: string, patch: Partial<IngresoLineaInput>) {
    setLineas((current) =>
      current.map((linea) => (linea.id === id ? { ...linea, ...patch } : linea)),
    );
  }

  function addLine() {
    if (!catalogsReady) return;
    setLineas((current) => [...current, createEmptyLine()]);
  }

  function removeLine(id: string) {
    setLineas((current) => current.filter((linea) => linea.id !== id));
  }

  function lotHelperText(field: keyof LoteFormValues, error?: LoteFieldError): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'required':
        if (field === 'codigoLote') return ti('lotCodeRequired');
        if (field === 'fechaProduccion') return ti('productionDateRequired');
        if (field === 'observacion') return ti('observationRequired');
        if (field === 'tipoTuesteCafeId') return ti('tipoTuesteRequired');
        return undefined;
      case 'maxLength':
        return field === 'observacion'
          ? ti('observationTooLong', { max: OBSERVACION_MAX_LENGTH })
          : ti('lotCodeTooLong', { max: LOTE_CODE_MAX_LENGTH });
      case 'futureDate':
        return ti('productionDateFuture');
      case 'beforeProduction':
        return field === 'fechaEnvasado'
          ? ti('packagingBeforeProduction')
          : ti('expirationBeforeProduction');
      case 'beforePackaging':
        return ti('expirationBeforePackaging');
      default:
        return ti('invalidDate');
    }
  }

  function lineHelperText(error?: IngresoLineaFieldError): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'presentationRequired':
        return ti('presentationRequired');
      case 'coffeeTypeRequired':
        return ti('coffeeTypeRequired');
      case 'catalogUnavailable':
        return ti('catalogUnavailable');
      case 'qtyRequired':
        return ti('quantityRequired');
      case 'qtyTooLarge':
        return ti('quantityTooLarge');
      default:
        return ti('quantityInvalid');
    }
  }

  function consumoHelperText(error?: ConsumoLineaFieldError): string | undefined {
    if (!error) return undefined;

    switch (error) {
      case 'purchaseRequired':
        return ti('purchaseRequired');
      case 'purchaseUnavailable':
        return ti('purchaseUnavailable');
      case 'duplicate':
        return ti('purchaseDuplicate');
      case 'weightRequired':
        return ti('consumptionWeightRequired');
      case 'insufficient':
        return ti('insufficientPurchaseBalance');
      default:
        return ti('consumptionWeightInvalid');
    }
  }

  async function submit() {
    if (saving) return;

    setSubmitted(true);
    setDialogError(null);

    if (!hasMateriaPrima) {
      setDialogError(ti('noInventoryAvailable'));
      return;
    }

    const currentLotErrors = validateCreateLoteInput(values, todayIso);
    const currentConsumoResolution = resolveConsumoLineas(
      canLoadInventario ? consumoLineas : [],
      inventarioCompras,
    );
    const currentLineResolution = resolveIngresoLineas(
      catalogsReady ? lineas : [],
      presentaciones,
      tiposCafe,
    );

    const missingEntryLines = currentLineResolution.lines.length === 0;

    if (
      Object.keys(currentLotErrors).length > 0 ||
      Object.keys(currentConsumoResolution.errors).length > 0 ||
      currentConsumoResolution.lines.length === 0 ||
      Object.keys(currentLineResolution.errors).length > 0 ||
      missingEntryLines
    ) {
      const hasMateriaPrimaError = Object.values(
        currentConsumoResolution.errors,
      ).some(
        (lineErrors) =>
          lineErrors.compraCafeId === 'purchaseUnavailable' ||
          lineErrors.pesoKg === 'insufficient',
      );
      setDialogError(
        hasMateriaPrimaError
          ? ti('noInventoryAvailable')
          : missingEntryLines
            ? ti('entryLinesRequired')
            : ti('validationErrorSummary'),
      );
      return;
    }

    setSaving(true);

    const payload = buildCreateLotePayload(
      values,
      currentConsumoResolution.lines,
      currentLineResolution.lines,
    );
    const conflictMessage = ti('conflictError');
    const forbiddenMessage = ti('forbiddenError');
    const notFoundMessage = ti('notFoundError');

    try {
      const created = await apiFetch<{ loteCafeId: number }>('/api/v1/inventario/lotes', {
        method: 'POST',
        body: JSON.stringify(payload),
      });

      const lineResults: IngresoLineaResult[] = currentLineResolution.lines.map((line) => ({
        id: line.id,
        presentacionNombre: line.presentacion.nombre,
        tipoCafeNombre: line.tipoCafe.nombre,
        cantidadPaquetes: line.cantidadPaquetes,
        success: true,
      }));

      onCreated({
        loteCafeId: created.loteCafeId,
        codigoLote: payload.codigoLote,
        lineResults,
      });
      onClose();
    } catch (error) {
      setDialogError(
        resolveInventoryError(error, ti('errorCreatingLote'), {
          conflict: conflictMessage,
          forbidden: forbiddenMessage,
          notFound: notFoundMessage,
        }),
      );
    } finally {
      setSaving(false);
    }
  }

  const canSubmit =
    !saving &&
    !catalogsLoading &&
    canLoadInventario &&
    canLoadCatalogos &&
    canLoadTipoTueste &&
    hasMateriaPrima;

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="lg">
      <DialogTitle>{ti('newLoteTitle')}</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              label={tf('lotCode')}
              value={codigoLote}
              onChange={(event) => setCodigoLote(event.target.value)}
              error={Boolean(lotErrors.codigoLote)}
              helperText={lotHelperText('codigoLote', lotErrors.codigoLote)}
              fullWidth
              autoFocus
              slotProps={{ htmlInput: { maxLength: LOTE_CODE_MAX_LENGTH } }}
            />

            <TextField
              label={tf('productionDate')}
              type="date"
              value={fechaProduccion}
              onChange={(event) => setFechaProduccion(event.target.value)}
              error={Boolean(lotErrors.fechaProduccion)}
              helperText={lotHelperText('fechaProduccion', lotErrors.fechaProduccion)}
              fullWidth
              slotProps={{
                inputLabel: { shrink: true },
                htmlInput: { max: todayIso },
              }}
            />
          </Stack>

          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
            <TextField
              label={tf('expirationDate')}
              type="date"
              value={fechaVencimiento}
              fullWidth
              slotProps={{ inputLabel: { shrink: true } }}
              inputProps={{ readOnly: true }}
            />

            <FormControl size="small" fullWidth error={Boolean(lotErrors.tipoTuesteCafeId)}>
              <InputLabel id="tipo-tueste-lote-label">{ti('tipoTuesteLabel')}</InputLabel>
              <Select
                labelId="tipo-tueste-lote-label"
                label={ti('tipoTuesteLabel')}
                value={tipoTuesteCafeId}
                onChange={(event: SelectChangeEvent) => setTipoTuesteCafeId(event.target.value)}
              >
                <MenuItem value="">{tc('noneOption')}</MenuItem>
                {activeTiposTueste.map((tipoTueste) => (
                  <MenuItem key={tipoTueste.tipoTuesteCafeId} value={String(tipoTueste.tipoTuesteCafeId)}>
                    {tipoTueste.nombre}
                  </MenuItem>
                ))}
              </Select>
              {lotErrors.tipoTuesteCafeId ? (
                <FormHelperText>{lotHelperText('tipoTuesteCafeId', lotErrors.tipoTuesteCafeId)}</FormHelperText>
              ) : null}
            </FormControl>
          </Stack>

          <TextField
            label={tf('observation')}
            value={observacion}
            onChange={(event) => setObservacion(event.target.value)}
            error={Boolean(lotErrors.observacion)}
            helperText={
              lotHelperText('observacion', lotErrors.observacion) ??
              `${observacion.length}/${OBSERVACION_MAX_LENGTH}`
            }
            fullWidth
            multiline
            minRows={2}
            slotProps={{ htmlInput: { maxLength: OBSERVACION_MAX_LENGTH } }}
          />

          <Typography variant="subtitle2">{ti('materialTitle')}</Typography>

          {!canLoadInventario ? (
            <Alert severity="info">{ti('noInventoryPermission')}</Alert>
          ) : catalogsLoading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : catalogsError ? (
            <Alert severity="error">{catalogsError}</Alert>
          ) : !hasMateriaPrima ? (
            <Alert severity="error">{ti('noInventoryAvailable')}</Alert>
          ) : (
            <Stack spacing={2}>
              {consumoLineas.length === 0 ? (
                <Alert severity="info">{ti('noConsumptionLines')}</Alert>
              ) : (
                <Card variant="outlined">
                  <ResponsiveTable summaryColumns={[1, 3]}>
                    <Table size="small" sx={{ minWidth: 1000 }}>
                      <TableHead>
                        <TableRow>
                          <SortableTableCell {...consumoSortProps('compra')}>{ti('purchaseLabel')}</SortableTableCell>
                          <SortableTableCell {...consumoSortProps('fechaCompra')}>{ti('purchaseDate')}</SortableTableCell>
                          <SortableTableCell align="right" {...consumoSortProps('disponible')}>{ti('availableKg')}</SortableTableCell>
                          <SortableTableCell {...consumoSortProps('tipoCafe')}>{tf('coffeeType')}</SortableTableCell>
                          <SortableTableCell align="right" {...consumoSortProps('consumoKg')}>{ti('consumeKg')}</SortableTableCell>
                          <TableCell align="right">{tf('actions')}</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedConsumoLineas.map((linea) => {
                          const lineErrors = submitted
                            ? consumoResolution.errors[linea.id]
                            : undefined;
                          const selected = activeCompras.find(
                            (compra) =>
                              compra.compraCafeId === Number(linea.compraCafeId),
                          );

                          return (
                            <TableRow key={linea.id}>
                              <TableCell sx={{ minWidth: 320 }}>
                                <FormControl
                                  size="small"
                                  fullWidth
                                  error={Boolean(lineErrors?.compraCafeId)}
                                >
                                  <InputLabel id={`compra-${linea.id}`}>
                                    {ti('purchaseLabel')}
                                  </InputLabel>
                                  <Select
                                    labelId={`compra-${linea.id}`}
                                    label={ti('purchaseLabel')}
                                    value={linea.compraCafeId}
                                    onChange={(event: SelectChangeEvent) =>
                                      updateConsumoLine(linea.id, {
                                        compraCafeId: event.target.value,
                                      })
                                    }
                                  >
                                    {activeCompras.map((compra) => (
                                      <MenuItem
                                        key={compra.compraCafeId}
                                        value={String(compra.compraCafeId)}
                                      >
                                        #{compra.numeroCompra} · {compra.caficultorNombreAplicado} ·{' '}
                                        {compra.variedadNombreAplicado ?? ti('notSpecified')} ·{' '}
                                        {compra.tipoCompraNombreAplicado}
                                      </MenuItem>
                                    ))}
                                  </Select>
                                  {lineErrors?.compraCafeId ? (
                                    <FormHelperText>
                                      {consumoHelperText(lineErrors.compraCafeId)}
                                    </FormHelperText>
                                  ) : null}
                                </FormControl>
                              </TableCell>
                              <TableCell>
                                {selected ? formatFecha(locale, selected.fechaCompra) : '—'}
                              </TableCell>
                              <TableCell align="right">
                                {selected ? formatKg(locale, selected.pesoDisponibleKg) : '—'}
                              </TableCell>
                              <TableCell>
                                {selected
                                  ? `${selected.variedadNombreAplicado ?? ti('notSpecified')} / ${selected.tipoCompraNombreAplicado}`
                                  : '—'}
                              </TableCell>
                              <TableCell sx={{ minWidth: 150 }}>
                                <TextField
                                  size="small"
                                  type="number"
                                  label={ti('consumeKg')}
                                  value={linea.pesoKg}
                                  onChange={(event) =>
                                    updateConsumoLine(linea.id, { pesoKg: event.target.value })
                                  }
                                  error={Boolean(lineErrors?.pesoKg)}
                                  helperText={consumoHelperText(lineErrors?.pesoKg)}
                                  fullWidth
                                  slotProps={{ htmlInput: { min: 0.001, step: 0.001 } }}
                                />
                              </TableCell>
                              <TableCell align="right">
                                <IconButton
                                  size="small"
                                  aria-label={ti('removeConsumption')}
                                  onClick={() => removeConsumoLine(linea.id)}
                                >
                                  <DeleteOutlineIcon fontSize="small" />
                                </IconButton>
                              </TableCell>
                            </TableRow>
                          );
                        })}
                      </TableBody>
                    </Table>
                  </ResponsiveTable>
                </Card>
              )}

              <Box>
                <Button
                  size="small"
                  variant="outlined"
                  startIcon={<AddIcon />}
                  onClick={addConsumoLine}
                  disabled={saving}
                >
                  {ti('addConsumption')}
                </Button>
              </Box>

              <Alert severity="info" icon={false}>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3}>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {ti('totalConsumedKgPreview')}
                    </Typography>
                    <Typography variant="h6">
                      {formatKg(locale, consumoResolution.totalPesoKg)}
                    </Typography>
                  </Box>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {ti('totalNetWeightPreview')}
                    </Typography>
                    <Typography variant="h6">
                      {formatKg(locale, lineResolution.totalPesoNetoKg)}
                    </Typography>
                  </Box>
                </Stack>
              </Alert>
            </Stack>
          )}

          <Typography variant="subtitle2">{ti('entryLinesTitle')}</Typography>

          {!canLoadCatalogos ? (
            <Alert severity="info">{ti('noCatalogPermission')}</Alert>
          ) : catalogsLoading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : catalogsError ? (
            <Alert severity="error">{catalogsError}</Alert>
          ) : activePresentaciones.length === 0 || activeTiposCafe.length === 0 ? (
            <Alert severity="warning">{ti('noActiveCatalogs')}</Alert>
          ) : (
            <Stack spacing={2}>
              {hasInactiveCatalogs ? (
                <Alert severity="warning">{ti('inactiveCatalogsWarning')}</Alert>
              ) : null}

              {submitted && lineResolution.lines.length === 0 ? (
                <Alert severity="error">{ti('entryLinesRequired')}</Alert>
              ) : lineas.length === 0 ? (
                <Alert severity="info">{ti('noEntryLines')}</Alert>
              ) : (
                <Card variant="outlined">
                  <ResponsiveTable summaryColumns={[3, 4]}>
                    <Table size="small" sx={{ minWidth: 920 }}>
                      <TableHead>
                        <TableRow>
                          <SortableTableCell {...lineaSortProps('presentacion')}>{tf('presentation')}</SortableTableCell>
                          <SortableTableCell {...lineaSortProps('tipoCafe')}>{tf('coffeeType')}</SortableTableCell>
                          <SortableTableCell {...lineaSortProps('cantidad')}>{tf('quantity')}</SortableTableCell>
                          <SortableTableCell align="right" {...lineaSortProps('pesoUnitario')}>{tf('unitWeight')}</SortableTableCell>
                          <SortableTableCell align="right" {...lineaSortProps('pesoNeto')}>{tf('netWeight')}</SortableTableCell>
                          <TableCell align="right">{tf('actions')}</TableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedLineas.map((linea) => {
                          const lineErrors = submitted
                            ? lineResolution.errors[linea.id]
                            : undefined;
                          const resolvedLine = lineResolution.lines.find(
                            (line) => line.id === linea.id,
                          );
                          const selectedPresentacion = activePresentaciones.find(
                            (presentacion) =>
                              presentacion.presentacionCafeId ===
                              Number(linea.presentacionCafeId),
                          );

                          return (
                            <TableRow key={linea.id}>
                              <TableCell sx={{ minWidth: 220 }}>
                                <FormControl
                                  size="small"
                                  fullWidth
                                  error={Boolean(lineErrors?.presentacionCafeId)}
                                >
                                  <InputLabel id={`presentacion-${linea.id}`}>
                                    {tf('presentation')}
                                  </InputLabel>
                                  <Select
                                    labelId={`presentacion-${linea.id}`}
                                    label={tf('presentation')}
                                    value={linea.presentacionCafeId}
                                    onChange={(event: SelectChangeEvent) =>
                                      updateLine(linea.id, {
                                        presentacionCafeId: event.target.value,
                                      })
                                    }
                                  >
                                    {activePresentaciones.map((presentacion) => (
                                      <MenuItem
                                        key={presentacion.presentacionCafeId}
                                        value={String(presentacion.presentacionCafeId)}
                                      >
                                        {presentacion.nombre} (
                                        {formatGrams(
                                          locale,
                                          presentacion.pesoUnitarioGramos,
                                        )}
                                        )
                                      </MenuItem>
                                    ))}
                                  </Select>
                                  {lineErrors?.presentacionCafeId ? (
                                    <FormHelperText>
                                      {lineHelperText(lineErrors.presentacionCafeId)}
                                    </FormHelperText>
                                  ) : null}
                                </FormControl>
                              </TableCell>

                              <TableCell sx={{ minWidth: 200 }}>
                                <FormControl
                                  size="small"
                                  fullWidth
                                  error={Boolean(lineErrors?.tipoCafeId)}
                                >
                                  <InputLabel id={`tipo-cafe-${linea.id}`}>
                                    {tf('coffeeType')}
                                  </InputLabel>
                                  <Select
                                    labelId={`tipo-cafe-${linea.id}`}
                                    label={tf('coffeeType')}
                                    value={linea.tipoCafeId}
                                    onChange={(event: SelectChangeEvent) =>
                                      updateLine(linea.id, {
                                        tipoCafeId: event.target.value,
                                      })
                                    }
                                  >
                                    {activeTiposCafe.map((tipoCafe) => (
                                      <MenuItem
                                        key={tipoCafe.tipoCafeId}
                                        value={String(tipoCafe.tipoCafeId)}
                                      >
                                        {tipoCafe.nombre}
                                      </MenuItem>
                                    ))}
                                  </Select>
                                  {lineErrors?.tipoCafeId ? (
                                    <FormHelperText>
                                      {lineHelperText(lineErrors.tipoCafeId)}
                                    </FormHelperText>
                                  ) : null}
                                </FormControl>
                              </TableCell>

                              <TableCell sx={{ minWidth: 150 }}>
                                <TextField
                                  size="small"
                                  type="number"
                                  label={tf('quantity')}
                                  value={linea.cantidad}
                                  onChange={(event) =>
                                    updateLine(linea.id, { cantidad: event.target.value })
                                  }
                                  error={Boolean(lineErrors?.cantidad)}
                                  helperText={lineHelperText(lineErrors?.cantidad)}
                                  fullWidth
                                  slotProps={{ htmlInput: { min: 1, step: 1 } }}
                                />
                              </TableCell>

                              <TableCell align="right">
                                {selectedPresentacion
                                  ? formatGrams(locale, selectedPresentacion.pesoUnitarioGramos)
                                  : '—'}
                              </TableCell>

                              <TableCell align="right">
                                {resolvedLine ? formatKg(locale, resolvedLine.pesoNetoKg) : '—'}
                              </TableCell>

                              <TableCell align="right">
                                <IconButton
                                  size="small"
                                  aria-label={ti('removeLine')}
                                  onClick={() => removeLine(linea.id)}
                                >
                                  <DeleteOutlineIcon fontSize="small" />
                                </IconButton>
                              </TableCell>
                            </TableRow>
                          );
                        })}
                      </TableBody>
                    </Table>
                  </ResponsiveTable>
                </Card>
              )}

              <Box>
                <Button
                  size="small"
                  variant="outlined"
                  startIcon={<AddIcon />}
                  onClick={addLine}
                  disabled={!catalogsReady || saving}
                >
                  {ti('addLine')}
                </Button>
              </Box>

              <Alert severity="info" icon={false}>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3}>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {ti('totalPackagesPreview')}
                    </Typography>
                    <Typography variant="h6">
                      {formatNumber(locale, lineResolution.totalPaquetes)}
                    </Typography>
                  </Box>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {ti('totalNetWeightPreview')}
                    </Typography>
                    <Typography variant="h6">
                      {formatKg(locale, lineResolution.totalPesoNetoKg)}
                    </Typography>
                  </Box>
                </Stack>
              </Alert>
            </Stack>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button
          onClick={() => void submit()}
          variant="contained"
          disabled={!canSubmit}
        >
          {saving ? ti('creatingLote') : ti('createLoteAction')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
