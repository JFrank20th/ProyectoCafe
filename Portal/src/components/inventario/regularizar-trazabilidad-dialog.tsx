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
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import type { InventarioCompraCafeResumen } from '@/lib/compras/cafe';
import { formatKg, type LoteCafeDetalle } from '@/lib/inventario/cafe';
import {
  buildRegularizarTrazabilidadPayload,
  resolveConsumoLineas,
  resolveInventoryError,
  type ConsumoLineaFieldError,
  type ConsumoLineaInput,
} from '@/lib/inventario/operations';

let nextLineId = 1;

function createEmptyLine(): ConsumoLineaInput {
  const id = `regularizacion-${nextLineId}`;
  nextLineId += 1;
  return { id, compraCafeId: '', pesoKg: '' };
}

export type RegularizarTrazabilidadDialogProps = {
  open: boolean;
  onClose: () => void;
  lote: LoteCafeDetalle | null;
  inventarioCompras: readonly InventarioCompraCafeResumen[];
  canLoadInventario: boolean;
  loading: boolean;
  error: string | null;
  onRegularized: (lote: LoteCafeDetalle) => void;
};

export function RegularizarTrazabilidadDialog({
  open,
  onClose,
  lote,
  inventarioCompras,
  canLoadInventario,
  loading,
  error,
  onRegularized,
}: RegularizarTrazabilidadDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ti = useTranslations('inventory');
  const locale = useLocale();

  const [lineas, setLineas] = useState<ConsumoLineaInput[]>([]);
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [dialogError, setDialogError] = useState<string | null>(null);

  const activeCompras = useMemo(
    () => inventarioCompras.filter((compra) => compra.pesoDisponibleKg > 0),
    [inventarioCompras],
  );
  const resolution = useMemo(
    () => resolveConsumoLineas(lineas, inventarioCompras),
    [lineas, inventarioCompras],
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

  useEffect(() => {
    if (!open) return;
    setLineas([createEmptyLine()]);
    setSubmitted(false);
    setSaving(false);
    setDialogError(null);
  }, [open]);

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

  function helperText(error?: ConsumoLineaFieldError): string | undefined {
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
    if (!lote || saving) return;

    setSubmitted(true);
    setDialogError(null);

    const currentResolution = resolveConsumoLineas(lineas, inventarioCompras);
    if (
      Object.keys(currentResolution.errors).length > 0 ||
      currentResolution.lines.length === 0
    ) {
      setDialogError(ti('regularizeValidationSummary'));
      return;
    }

    setSaving(true);

    try {
      const updated = await apiFetch<LoteCafeDetalle>(
        `/api/v1/inventario/lotes/${lote.loteCafeId}/regularizar-trazabilidad`,
        {
          method: 'POST',
          body: JSON.stringify(
            buildRegularizarTrazabilidadPayload(currentResolution.lines),
          ),
        },
      );

      onRegularized(updated);
      onClose();
    } catch (requestError) {
      setDialogError(
        resolveInventoryError(requestError, ti('regularizeError'), {
          conflict: ti('conflictError'),
          forbidden: ti('forbiddenError'),
          notFound: ti('notFoundError'),
        }),
      );
    } finally {
      setSaving(false);
    }
  }

  const canSubmit = !saving && !loading && canLoadInventario;

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="md">
      <DialogTitle>
        {ti('regularizeTitle', { code: lote?.codigoLote ?? '' })}
      </DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          <Alert severity="warning">{ti('regularizeDescription')}</Alert>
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
            <Alert severity="warning">{ti('regularizeNoPurchases')}</Alert>
          ) : (
            <Stack spacing={2}>
              <ResponsiveTable summaryColumns={[1, 2]}>
                <Table size="small" sx={{ minWidth: 780 }}>
                  <TableHead>
                    <TableRow>
                      <SortableTableCell {...lineaSortProps('compra')}>{ti('purchaseLabel')}</SortableTableCell>
                      <SortableTableCell align="right" {...lineaSortProps('disponible')}>{ti('availableKg')}</SortableTableCell>
                      <SortableTableCell {...lineaSortProps('tipoCafe')}>{tf('coffeeType')}</SortableTableCell>
                      <SortableTableCell align="right" {...lineaSortProps('consumoKg')}>{ti('consumeKg')}</SortableTableCell>
                      <TableCell align="right">{tf('actions')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {sortedLineas.map((linea) => {
                      const lineErrors = submitted
                        ? resolution.errors[linea.id]
                        : undefined;
                      const selected = activeCompras.find(
                        (compra) => compra.compraCafeId === Number(linea.compraCafeId),
                      );

                      return (
                        <TableRow key={linea.id}>
                          <TableCell sx={{ minWidth: 300 }}>
                            <FormControl
                              size="small"
                              fullWidth
                              error={Boolean(lineErrors?.compraCafeId)}
                            >
                              <InputLabel id={`regularizar-compra-${linea.id}`}>
                                {ti('purchaseLabel')}
                              </InputLabel>
                              <Select
                                labelId={`regularizar-compra-${linea.id}`}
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
                                  {helperText(lineErrors.compraCafeId)}
                                </FormHelperText>
                              ) : null}
                            </FormControl>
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
                                updateLine(linea.id, { pesoKg: event.target.value })
                              }
                              error={Boolean(lineErrors?.pesoKg)}
                              helperText={helperText(lineErrors?.pesoKg)}
                              fullWidth
                              slotProps={{ htmlInput: { min: 0.001, step: 0.001 } }}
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
              </ResponsiveTable>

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
                <Typography variant="caption" color="text.secondary">
                  {ti('totalConsumedKgPreview')}
                </Typography>
                <Typography variant="h6">
                  {formatKg(locale, resolution.totalPesoKg)}
                </Typography>
              </Alert>
            </Stack>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={saving}>
          {tc('cancel')}
        </Button>
        <Button onClick={() => void submit()} variant="contained" disabled={!canSubmit}>
          {saving ? ti('regularizing') : ti('regularizeAction')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
