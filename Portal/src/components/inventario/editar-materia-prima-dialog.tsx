'use client';

import { useEffect, useMemo, useState } from 'react';

import AddIcon from '@mui/icons-material/Add';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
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
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import type { InventarioCompraCafeResumen } from '@/lib/compras/cafe';
import {
  formatKg,
  loteTieneVentasActivas,
  type LoteCafeDetalle,
} from '@/lib/inventario/cafe';
import {
  INVENTARIO_COMPRA_CAFE_TOLERANCIA_KG,
  OBSERVACION_MAX_LENGTH,
  buildActualizarConsumosLotePayload,
  calcularDisponibleEfectivoKg,
  consumosActualesDesdeLote,
  crearLineasConsumoEdicion,
  resolveEdicionMateriaPrimaError,
  validateEdicionMateriaPrima,
  type ConsumoLineaFieldError,
  type ConsumoLineaInput,
} from '@/lib/inventario/operations';

let nextLineId = 1;

function createEmptyLine(): ConsumoLineaInput {
  const id = `edicion-nueva-${nextLineId}`;
  nextLineId += 1;
  return { id, compraCafeId: '', pesoKg: '' };
}

export type EditarMateriaPrimaDialogProps = {
  open: boolean;
  onClose: () => void;
  lote: LoteCafeDetalle | null;
  inventarioCompras: readonly InventarioCompraCafeResumen[];
  canLoadInventario: boolean;
  loading: boolean;
  error: string | null;
  onUpdated: (lote: LoteCafeDetalle) => void;
};

export function EditarMateriaPrimaDialog({
  open,
  onClose,
  lote,
  inventarioCompras,
  canLoadInventario,
  loading,
  error,
  onUpdated,
}: EditarMateriaPrimaDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ti = useTranslations('inventory');
  const locale = useLocale();

  const [lineas, setLineas] = useState<ConsumoLineaInput[]>([]);
  const [observacion, setObservacion] = useState('');
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const consumosActuales = useMemo(
    () => consumosActualesDesdeLote(lote?.consumos ?? []),
    [lote?.consumos],
  );
  const initialTotalKg = useMemo(
    () =>
      Math.round(
        consumosActuales.reduce((total, consumo) => total + consumo.pesoKg, 0) *
          1000,
      ) / 1000,
    [consumosActuales],
  );

  const activeCompras = useMemo(
    () =>
      inventarioCompras.filter(
        (compra) =>
          calcularDisponibleEfectivoKg(compra, consumosActuales) >
          INVENTARIO_COMPRA_CAFE_TOLERANCIA_KG,
      ),
    [consumosActuales, inventarioCompras],
  );

  const validation = useMemo(
    () =>
      validateEdicionMateriaPrima(
        { observacion },
        lineas,
        inventarioCompras,
        consumosActuales,
      ),
    [consumosActuales, inventarioCompras, lineas, observacion],
  );

  const { sortedRows: sortedLineas, sortProps: lineaSortProps } = useTableSort(
    lineas,
    {
      compra: (linea) => {
        const compra = activeCompras.find(
          (item) => item.compraCafeId === Number(linea.compraCafeId),
        );
        return compra
          ? `#${compra.numeroCompra} ${compra.caficultorNombreAplicado} ${compra.variedadNombreAplicado ?? ''} ${compra.tipoCompraNombreAplicado}`
          : null;
      },
      disponible: (linea) => {
        const compra = activeCompras.find(
          (item) => item.compraCafeId === Number(linea.compraCafeId),
        );
        return compra
          ? calcularDisponibleEfectivoKg(compra, consumosActuales)
          : null;
      },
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

  useEffect(() => {
    if (!open) return;

    setLineas(crearLineasConsumoEdicion(lote?.consumos ?? [], 'edicion'));
    setObservacion('');
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
    // Solo se reinicia al abrir o cambiar de lote; refrescar inventario no debe pisar la edición.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, lote?.loteCafeId]);

  function closeDialog() {
    if (saving) return;
    onClose();
  }

  function updateLine(id: string, patch: Partial<ConsumoLineaInput>) {
    setLineas((current) =>
      current.map((linea) => (linea.id === id ? { ...linea, ...patch } : linea)),
    );
  }

  function addLine() {
    setLineas((current) => [...current, createEmptyLine()]);
  }

  function removeLine(id: string) {
    setLineas((current) => current.filter((linea) => linea.id !== id));
  }

  function lineHelperText(errorValue?: ConsumoLineaFieldError): string | undefined {
    if (!errorValue) return undefined;

    switch (errorValue) {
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

  function observationHelperText(): string | undefined {
    if (submitted && validation.fieldErrors.observacion === 'required') {
      return ti('observationRequired');
    }
    if (submitted && validation.fieldErrors.observacion === 'maxLength') {
      return ti('observationTooLong', { max: OBSERVACION_MAX_LENGTH });
    }
    return ti('editRawMaterialObservationHelp');
  }

  async function submit() {
    if (!lote || saving) return;

    setSubmitted(true);
    setDialogError(null);

    const currentValidation = validateEdicionMateriaPrima(
      { observacion },
      lineas,
      inventarioCompras,
      consumosActuales,
    );
    const hasLineErrors = Object.keys(currentValidation.errors).length > 0;
    const hasInsufficientRawMaterial =
      Object.values(currentValidation.errors).some(
        (lineErrors) =>
          lineErrors.compraCafeId === 'purchaseUnavailable' ||
          lineErrors.pesoKg === 'insufficient',
      );

    if (
      hasLineErrors ||
      currentValidation.lines.length === 0 ||
      Boolean(currentValidation.fieldErrors.consumos) ||
      Boolean(currentValidation.fieldErrors.observacion)
    ) {
      setDialogError(
        hasInsufficientRawMaterial
          ? ti('noInventoryAvailable')
          : ti('editRawMaterialValidationSummary'),
      );
      return;
    }

    setSaving(true);

    try {
      const updated = await apiFetch<LoteCafeDetalle>(
        `/api/v1/inventario/lotes/${lote.loteCafeId}/consumos`,
        {
          method: 'PUT',
          body: JSON.stringify(
            buildActualizarConsumosLotePayload(
              { observacion },
              currentValidation.lines,
            ),
          ),
        },
      );

      onUpdated(updated);
      onClose();
    } catch (requestError) {
      setDialogError(
        resolveEdicionMateriaPrimaError(requestError, ti('editRawMaterialError'), {
          conflict: ti('conflictError'),
          forbidden: ti('forbiddenError'),
          notFound: ti('notFoundError'),
          insufficientRawMaterial: ti('noInventoryAvailable'),
          validation: ti('editRawMaterialValidationSummary'),
        }),
      );
    } finally {
      setSaving(false);
    }
  }

  const deltaKg =
    Math.round((validation.totalPesoKg - initialTotalKg) * 1000) / 1000;
  const deltaLabel = `${deltaKg > 0 ? '+' : ''}${formatKg(locale, deltaKg)}`;
  const canSubmit = !saving && !loading && canLoadInventario;
  const tieneVentasActivas = lote ? loteTieneVentasActivas(lote) : false;

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="lg">
      <DialogTitle>
        {ti('editRawMaterialTitle', { code: lote?.codigoLote ?? '' })}
      </DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Alert severity="warning">
            <Stack spacing={0.5}>
              <Typography variant="subtitle2">
                {ti('editRawMaterialImpactTitle')}
              </Typography>
              <Typography variant="body2">
                {ti('editRawMaterialImpactInventory')}
              </Typography>
              <Typography variant="body2">
                {ti('editRawMaterialImpactCost')}
              </Typography>
            </Stack>
          </Alert>

          {tieneVentasActivas ? (
            <Alert severity="warning">
              {ti('editRawMaterialActiveSalesWarning')}
            </Alert>
          ) : null}

          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}

          {!canLoadInventario ? (
            <Alert severity="info">{ti('noInventoryPermission')}</Alert>
          ) : loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : error ? (
            <Alert severity="error">{error}</Alert>
          ) : activeCompras.length === 0 ? (
            <Alert severity="warning">{ti('editRawMaterialNoPurchases')}</Alert>
          ) : (
            <Stack spacing={2}>
              {lineas.length === 0 ? (
                <Alert severity="info">{ti('noConsumptionLines')}</Alert>
              ) : (
                <TableContainer>
                  <Table size="small" sx={{ minWidth: 900 }}>
                    <TableHead>
                      <TableRow>
                        <SortableTableCell {...lineaSortProps('compra')}>
                          {ti('purchaseLabel')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...lineaSortProps('disponible')}>
                          {ti('effectiveAvailableKg')}
                        </SortableTableCell>
                        <SortableTableCell {...lineaSortProps('tipoCafe')}>
                          {tf('coffeeType')}
                        </SortableTableCell>
                        <SortableTableCell align="right" {...lineaSortProps('consumoKg')}>
                          {ti('consumeKg')}
                        </SortableTableCell>
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedLineas.map((linea) => {
                        const lineErrors = submitted
                          ? validation.errors[linea.id]
                          : undefined;
                        const selected = activeCompras.find(
                          (compra) =>
                            compra.compraCafeId === Number(linea.compraCafeId),
                        );
                        const disponibleEfectivo = selected
                          ? calcularDisponibleEfectivoKg(selected, consumosActuales)
                          : null;
                        const consumoActualCompra = selected
                          ? consumosActuales
                              .filter(
                                (consumo) =>
                                  consumo.compraCafeId === selected.compraCafeId,
                              )
                              .reduce((total, consumo) => total + consumo.pesoKg, 0)
                          : 0;

                        return (
                          <TableRow key={linea.id}>
                            <TableCell sx={{ minWidth: 320 }}>
                              <FormControl
                                size="small"
                                fullWidth
                                error={Boolean(lineErrors?.compraCafeId)}
                              >
                                <InputLabel id={`editar-compra-${linea.id}`}>
                                  {ti('purchaseLabel')}
                                </InputLabel>
                                <Select
                                  labelId={`editar-compra-${linea.id}`}
                                  label={ti('purchaseLabel')}
                                  value={linea.compraCafeId}
                                  onChange={(event: SelectChangeEvent) =>
                                    updateLine(linea.id, {
                                      compraCafeId: event.target.value,
                                    })
                                  }
                                >
                                  {activeCompras.map((compra) => (
                                    <MenuItem
                                      key={compra.compraCafeId}
                                      value={String(compra.compraCafeId)}
                                    >
                                      #{compra.numeroCompra} ·{' '}
                                      {compra.caficultorNombreAplicado} ·{' '}
                                      {compra.variedadNombreAplicado ??
                                        ti('notSpecified')}{' '}
                                      · {compra.tipoCompraNombreAplicado}
                                    </MenuItem>
                                  ))}
                                </Select>
                                {lineErrors?.compraCafeId ? (
                                  <FormHelperText>
                                    {lineHelperText(lineErrors.compraCafeId)}
                                  </FormHelperText>
                                ) : null}
                              </FormControl>
                            </TableCell>
                            <TableCell align="right">
                              {selected && disponibleEfectivo !== null ? (
                                <Stack spacing={0} alignItems="flex-end">
                                  <Typography variant="body2">
                                    {formatKg(locale, disponibleEfectivo)}
                                  </Typography>
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    {ti('editRawMaterialEffectiveBreakdown', {
                                      balance: formatKg(
                                        locale,
                                        selected.pesoDisponibleKg,
                                      ),
                                      current: formatKg(locale, consumoActualCompra),
                                    })}
                                  </Typography>
                                </Stack>
                              ) : (
                                '—'
                              )}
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
                                  updateLine(linea.id, { pesoKg: event.target.value })
                                }
                                error={Boolean(lineErrors?.pesoKg)}
                                helperText={lineHelperText(lineErrors?.pesoKg)}
                                fullWidth
                                slotProps={{
                                  htmlInput: { min: 0.001, step: 0.001 },
                                }}
                              />
                            </TableCell>
                            <TableCell align="right">
                              <IconButton
                                size="small"
                                aria-label={ti('removeConsumption')}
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
                </TableContainer>
              )}

              {submitted && validation.fieldErrors.consumos === 'required' ? (
                <FormHelperText error>
                  {ti('editRawMaterialConsumptionsRequired')}
                </FormHelperText>
              ) : null}

              <Box>
                <Button
                  size="small"
                  variant="outlined"
                  startIcon={<AddIcon />}
                  onClick={addLine}
                  disabled={saving}
                >
                  {ti('addConsumption')}
                </Button>
              </Box>

              <Alert severity="info" icon={false}>
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={3}>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {ti('editRawMaterialInitialKg')}
                    </Typography>
                    <Typography variant="h6">
                      {formatKg(locale, initialTotalKg)}
                    </Typography>
                  </Box>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {ti('editRawMaterialNewKg')}
                    </Typography>
                    <Typography variant="h6">
                      {formatKg(locale, validation.totalPesoKg)}
                    </Typography>
                  </Box>
                  <Box>
                    <Typography variant="caption" color="text.secondary">
                      {ti('editRawMaterialDeltaKg')}
                    </Typography>
                    <Typography variant="h6">{deltaLabel}</Typography>
                  </Box>
                </Stack>
              </Alert>

              <TextField
                required
                label={tf('observation')}
                value={observacion}
                onChange={(event) => setObservacion(event.target.value)}
                error={Boolean(submitted && validation.fieldErrors.observacion)}
                helperText={observationHelperText()}
                disabled={saving}
                fullWidth
                multiline
                minRows={2}
              />
            </Stack>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button
          variant="contained"
          onClick={() => void submit()}
          disabled={!canSubmit || !lote}
        >
          {saving ? ti('editRawMaterialSaving') : ti('editRawMaterialSubmit')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
