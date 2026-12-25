'use client';

import { useEffect, useMemo, useRef, useState } from 'react';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Chip from '@mui/material/Chip';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tabs from '@mui/material/Tabs';
import Typography from '@mui/material/Typography';

import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined';
import Inventory2Icon from '@mui/icons-material/Inventory2';
import TimelineIcon from '@mui/icons-material/Timeline';
import WaterDropIcon from '@mui/icons-material/WaterDrop';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  COMPRAS_CAFE_PATH,
  derivarEstadoUnificadoCompra,
  estadoUnificadoColor,
  estadoUnificadoKey,
  formatCop,
  formatFecha,
  formatFechaHora,
  formatKg,
  formatPorcentaje,
  modalidadIncentivoKey,
  motivoBloqueoAjusteKey,
  motivoBloqueoEdicionKey,
  motivoBloqueoEliminacionKey,
  movimientoInventarioEsEntrada,
  movimientoInventarioKey,
  ordenarEventosCompra,
  tipoEventoCompraKey,
  type ChipColor,
  type CompraCafeDetalle,
} from '@/lib/compras/cafe';
import {
  normalizarDetalleCompraUnificado,
  type DetalleCompraUnificado,
} from '@/lib/compras/detalle-unificado';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { AjustarInventarioCompraDialog } from './ajustar-inventario-compra-dialog';
import { CompraCafeFormDialog } from './compra-cafe-form-dialog';
import { EliminarCompraDialog } from './eliminar-compra-dialog';
import { SecadoDialog, type SecadoDialogCompra } from './secado-dialog';
import { SecadoTab } from './secado-tab';

export type CompraCafeDetalleUnificadoTab =
  | 'summary'
  | 'inventory'
  | 'drying'
  | 'traceability';

export type CompraCafeDetalleUnificadoDialogProps = {
  open: boolean;
  compraCafeId: number | null;
  canViewCompras: boolean;
  canRegisterSecado: boolean;
  canEditCompra: boolean;
  canAdjustInventory?: boolean;
  canDeleteCompra: boolean;
  canLoadCaficultores?: boolean;
  canLoadTipos?: boolean;
  canLoadVariedades?: boolean;
  initialTab?: CompraCafeDetalleUnificadoTab;
  onClose: () => void;
  onSecadoRegistered?: () => void;
  onCompraUpdated?: () => void;
  onInventarioAdjusted?: () => void;
  onDeleted?: (compra: CompraCafeDetalle) => void;
};

export function CompraCafeDetalleUnificadoDialog({
  open,
  compraCafeId,
  canViewCompras,
  canRegisterSecado,
  canEditCompra,
  canAdjustInventory = false,
  canDeleteCompra,
  canLoadCaficultores = false,
  canLoadTipos = false,
  canLoadVariedades = false,
  initialTab = 'summary',
  onClose,
  onSecadoRegistered,
  onCompraUpdated,
  onInventarioAdjusted,
  onDeleted,
}: CompraCafeDetalleUnificadoDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [detalle, setDetalle] = useState<DetalleCompraUnificado | null>(null);
  const [compraOriginal, setCompraOriginal] =
    useState<CompraCafeDetalle | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [secadoOpen, setSecadoOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [editOpen, setEditOpen] = useState(false);
  const [adjustOpen, setAdjustOpen] = useState(false);
  const [activeTab, setActiveTab] =
    useState<CompraCafeDetalleUnificadoTab>(initialTab);
  const requestIdRef = useRef(0);

  async function loadDetalle(showLoading = true): Promise<void> {
    if (!compraCafeId) return;

    const requestId = ++requestIdRef.current;
    if (showLoading) setLoading(true);
    setError(null);

    try {
      if (canViewCompras) {
        const value = await apiFetch<CompraCafeDetalle>(
          `${COMPRAS_CAFE_PATH}/${compraCafeId}`,
        );
        if (requestId === requestIdRef.current) {
          setCompraOriginal(value);
          setDetalle(normalizarDetalleCompraUnificado(value));
        }
      } else if (requestId === requestIdRef.current) {
        setCompraOriginal(null);
        setDetalle(null);
      }
    } catch (requestError) {
      if (requestId === requestIdRef.current) {
        setError(
          resolveInventoryError(requestError, tco('errorLoadingDetail'), {
            conflict: tco('conflictError'),
            forbidden: tco('forbiddenError'),
            notFound: tco('notFoundError'),
          }),
        );
      }
    } finally {
      if (showLoading && requestId === requestIdRef.current) {
        setLoading(false);
      }
    }
  }

  useEffect(() => {
    if (!open) return;

    setDetalle(null);
    setCompraOriginal(null);
    setError(null);
    setSuccess(null);
    setSecadoOpen(false);
    setDeleteOpen(false);
    setEditOpen(false);
    setAdjustOpen(false);
    setActiveTab(initialTab);

    if (!compraCafeId || !canViewCompras) {
      setLoading(false);
      return;
    }

    void loadDetalle();

    return () => {
      requestIdRef.current += 1;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [
    open,
    compraCafeId,
    initialTab,
    canViewCompras,
  ]);

  function handleSecadoRegistered(
    updated: CompraCafeDetalle,
    wasUpdate: boolean,
  ) {
    setSecadoOpen(false);
    if (detalle?.origen === 'compras') {
      setCompraOriginal(updated);
      setDetalle(normalizarDetalleCompraUnificado(updated));
    }
    setSuccess(
      tco(wasUpdate ? 'dryingUpdatedSuccess' : 'dryingRegisteredSuccess'),
    );
    onSecadoRegistered?.();
    // El POST/PUT actualiza el secado, pero se confirma contra el GET.
    void loadDetalle(false);
  }

  function handleDeleted(compra: CompraCafeDetalle) {
    setDeleteOpen(false);
    onDeleted?.(compra);
  }

  function handleCompraUpdated(updated: CompraCafeDetalle | null) {
    setEditOpen(false);
    if (updated) {
      setCompraOriginal(updated);
      setDetalle(normalizarDetalleCompraUnificado(updated));
    }
    const numero = updated?.numeroCompra ?? detalle?.general.numeroCompra ?? '';
    setSuccess(tco('compraUpdated', { numero }));
    onCompraUpdated?.();
    void loadDetalle(false);
  }

  function handleInventarioAdjusted(updated: CompraCafeDetalle) {
    setAdjustOpen(false);
    setCompraOriginal(updated);
    setDetalle(normalizarDetalleCompraUnificado(updated));
    setSuccess(tco('adjustRawMaterialSuccess'));
    onInventarioAdjusted?.();
    void loadDetalle(false);
  }

  const eventos = detalle ? ordenarEventosCompra(detalle.eventos) : [];
  const estadoUnificado = detalle
    ? derivarEstadoUnificadoCompra(detalle.inventario?.estado)
    : null;

  const compraSecado = useMemo<SecadoDialogCompra | null>(() => {
    if (!detalle) return null;

    return {
      compraCafeId: detalle.general.compraCafeId,
      pesoInicialKg: detalle.general.pesoInicialKg,
      requiereSecadoAplicado: detalle.general.requiereSecadoAplicado,
      secados: detalle.secados,
    };
  }, [detalle]);

  const { sortedRows: sortedIncentivos, sortProps: incentivoSortProps } =
    useTableSort(detalle?.liquidacion?.incentivos ?? [], {
      modalidad: (incentivo) => incentivo.modalidadAplicada,
      valor: (incentivo) => incentivo.valorAplicado,
      monto: (incentivo) => incentivo.montoCalculado,
    });

  const { sortedRows: sortedMovimientos, sortProps: movimientoSortProps } =
    useTableSort(detalle?.movimientos ?? [], {
      tipo: (movimiento) => movimiento.tipoMovimiento,
      fecha: (movimiento) => movimiento.fechaMovimiento,
      kg: (movimiento) => movimiento.pesoKg,
      referencia: (movimiento) => movimiento.referencia,
      usuario: (movimiento) => movimiento.usuarioId,
      observacion: (movimiento) => movimiento.observacion,
    });

  const { sortedRows: sortedConsumos, sortProps: consumoSortProps } = useTableSort(
    detalle?.consumosLote ?? [],
    {
      lote: (consumo) => consumo.codigoLote || `#${consumo.loteCafeId}`,
      kg: (consumo) => consumo.pesoKg,
      mezcla: (consumo) => consumo.esMezcla,
      fecha: (consumo) => consumo.fechaMovimiento,
    },
  );

  function eventColor(tipo: number): ChipColor {
    return tipo === 2 ? 'success' : 'info';
  }

  function usuarioLabel(usuarioId?: number | null): string {
    return usuarioId ? tco('detailUserReference', { id: usuarioId }) : '—';
  }

  function renderMovimientosTable(includeObservation: boolean) {
    return (
      <TableContainer>
        <Table size="small" sx={{ minWidth: includeObservation ? 760 : 720 }}>
          <TableHead>
            <TableRow>
              <SortableTableCell {...movimientoSortProps('tipo')}>
                {tco('detailMovementType')}
              </SortableTableCell>
              <SortableTableCell {...movimientoSortProps('fecha')}>
                {tco('detailMovementDate')}
              </SortableTableCell>
              <SortableTableCell align="right" {...movimientoSortProps('kg')}>
                {tco('detailMovementKg')}
              </SortableTableCell>
              <SortableTableCell {...movimientoSortProps('referencia')}>
                {tco('detailMovementReference')}
              </SortableTableCell>
              <SortableTableCell {...movimientoSortProps('usuario')}>
                {tco('detailMovementUser')}
              </SortableTableCell>
              {includeObservation ? (
                <SortableTableCell {...movimientoSortProps('observacion')}>
                  {tf('observation')}
                </SortableTableCell>
              ) : null}
            </TableRow>
          </TableHead>
          <TableBody>
            {sortedMovimientos.map((movimiento) => (
              <TableRow
                key={movimiento.movimientoInventarioCompraCafeId}
                hover
              >
                <TableCell>
                  {tco(movimientoInventarioKey(movimiento.tipoMovimiento))}
                </TableCell>
                <TableCell>
                  {formatFechaHora(locale, movimiento.fechaMovimiento)}
                </TableCell>
                <TableCell align="right">
                  {movimientoInventarioEsEntrada(movimiento.tipoMovimiento)
                    ? '+'
                    : '−'}
                  {formatKg(locale, movimiento.pesoKg)}
                </TableCell>
                <TableCell>{movimiento.referencia ?? '—'}</TableCell>
                <TableCell>{usuarioLabel(movimiento.usuarioId)}</TableCell>
                {includeObservation ? (
                  <TableCell>{movimiento.observacion ?? '—'}</TableCell>
                ) : null}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    );
  }

  return (
    <>
      <Dialog open={open} onClose={onClose} fullWidth maxWidth="md">
        <DialogTitle>
          {detalle
            ? tco('detailTitle', { numero: detalle.general.numeroCompra })
            : tco('detailTitleFallback')}
        </DialogTitle>
        <DialogContent dividers>
          {loading && !detalle ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : null}

          {error ? <Alert severity="error">{error}</Alert> : null}

          {success ? (
            <Alert severity="success" onClose={() => setSuccess(null)} sx={{ mb: 2 }}>
              {success}
            </Alert>
          ) : null}

          {detalle ? (
            <>
              <Box sx={{ borderBottom: 1, borderColor: 'divider', mb: 2 }}>
                <Tabs
                  value={activeTab}
                  onChange={(_event, value: CompraCafeDetalleUnificadoTab) =>
                    setActiveTab(value)
                  }
                  variant="scrollable"
                  allowScrollButtonsMobile
                  indicatorColor="primary"
                  textColor="primary"
                  aria-label={tco('detailTitle', {
                    numero: detalle.general.numeroCompra,
                  })}
                >
                  <Tab
                    value="summary"
                    label={tco('detailTabSummary')}
                    icon={<InfoOutlinedIcon />}
                    iconPosition="start"
                  />
                  <Tab
                    value="inventory"
                    label={tco('detailTabInventory')}
                    icon={<Inventory2Icon />}
                    iconPosition="start"
                  />
                  <Tab
                    value="drying"
                    label={tco('detailTabDrying')}
                    icon={<WaterDropIcon />}
                    iconPosition="start"
                  />
                  <Tab
                    value="traceability"
                    label={tco('detailTabTraceability')}
                    icon={<TimelineIcon />}
                    iconPosition="start"
                  />
                </Tabs>
              </Box>

              {activeTab === 'summary' ? (
                <Stack spacing={2.5}>
                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                        {tco('detailGeneralTitle')}
                      </Typography>
                      <Stack
                        direction={{ xs: 'column', sm: 'row' }}
                        spacing={3}
                        useFlexGap
                        flexWrap="wrap"
                      >
                        <BoxInfo
                          label={tco('detailPurchaseNumber')}
                          value={`#${detalle.general.numeroCompra}`}
                          bold
                        />
                        <BoxInfo
                          label={tf('date')}
                          value={formatFecha(locale, detalle.general.fechaCompra)}
                        />
                        {estadoUnificado ? (
                          <Box sx={{ minWidth: 140 }}>
                            <Typography variant="caption" color="text.secondary">
                              {tf('status')}
                            </Typography>
                            <Box sx={{ mt: 0.5 }}>
                              <Chip
                                size="small"
                                color={estadoUnificadoColor(estadoUnificado)}
                                label={tco(estadoUnificadoKey(estadoUnificado))}
                              />
                            </Box>
                          </Box>
                        ) : null}
                        <BoxInfo
                          label={tco('caficultor')}
                          value={`${detalle.general.caficultorNombreAplicado} — ${detalle.general.caficultorIdentificacionAplicada}`}
                        />
                        <BoxInfo
                          label={tco('tipoCompra')}
                          value={
                            detalle.origen === 'compras'
                              ? `${detalle.general.tipoCompraNombreAplicado}${
                                  detalle.general.tipoCompraCodigoAplicado
                                    ? ` (${detalle.general.tipoCompraCodigoAplicado})`
                                    : ''
                                }`
                              : detalle.general.tipoCompraNombreAplicado
                          }
                        />
                        <BoxInfo
                          label={tco('variedad')}
                          value={
                            detalle.general.variedadNombreAplicado
                              ? `${detalle.general.variedadNombreAplicado}${
                                  detalle.origen === 'compras' &&
                                  detalle.general.variedadCodigoAplicado
                                    ? ` (${detalle.general.variedadCodigoAplicado})`
                                    : ''
                                }`
                              : tco('notSpecified')
                          }
                        />
                        {detalle.origen === 'compras' ? (
                          <BoxInfo
                            label={tco('requiresDrying')}
                            value={
                              detalle.general.requiereSecadoAplicado
                                ? tco('requiresDryingYes')
                                : tco('requiresDryingNo')
                            }
                          />
                        ) : null}
                      </Stack>
                      {detalle.origen === 'compras' && detalle.general.observacion ? (
                        <Alert severity="info" sx={{ mt: 2 }}>
                          {detalle.general.observacion}
                        </Alert>
                      ) : null}
                    </CardContent>
                  </Card>

                  {detalle.origen === 'compras' && canEditCompra ? (
                    <Card variant="outlined">
                      <CardContent>
                        <Typography
                          variant="subtitle1"
                          sx={{ fontWeight: 600 }}
                          gutterBottom
                        >
                          {tco('editCompraSectionTitle')}
                        </Typography>
                        <Stack spacing={1.5} alignItems="flex-start">
                          {detalle.edicion?.puedeEditarse ? (
                            <>
                              <Button
                                variant="outlined"
                                onClick={() => setEditOpen(true)}
                                disabled={!compraOriginal}
                              >
                                {tco('editCompraAction')}
                              </Button>
                              <Typography variant="body2" color="text.secondary">
                                {tco('editCompraAvailableHint')}
                              </Typography>
                            </>
                          ) : (
                            <Alert severity="warning" sx={{ width: '100%' }}>
                              {tco(
                                motivoBloqueoEdicionKey(
                                  detalle.edicion?.motivoBloqueoEdicion,
                                ),
                              )}
                            </Alert>
                          )}
                        </Stack>
                      </CardContent>
                    </Card>
                  ) : null}

                  {detalle.liquidacion ? (
                    <Card variant="outlined">
                      <CardContent>
                        <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                          {tco('detailLiquidationTitle')}
                        </Typography>
                        <Stack
                          direction={{ xs: 'column', sm: 'row' }}
                          spacing={3}
                          useFlexGap
                          flexWrap="wrap"
                        >
                          <BoxInfo
                            label={tco('pesoInicialKg')}
                            value={formatKg(locale, detalle.general.pesoInicialKg)}
                          />
                          <BoxInfo
                            label={tco('detailAppliedLoadPrice')}
                            value={formatCop(
                              locale,
                              detalle.liquidacion.precioCargaAplicado,
                            )}
                          />
                          <BoxInfo
                            label={tco('detailAppliedLoadWeight')}
                            value={formatKg(
                              locale,
                              detalle.liquidacion.pesoCargaKgAplicado,
                            )}
                          />
                          <BoxInfo
                            label={tco('detailAppliedPercentage')}
                            value={formatPorcentaje(
                              locale,
                              detalle.liquidacion.porcentajePrecioCargaAplicado,
                            )}
                          />
                          <BoxInfo
                            label={tco('valorBase')}
                            value={formatCop(locale, detalle.liquidacion.valorBase)}
                            bold
                          />
                        </Stack>

                        <Typography
                          variant="caption"
                          color="text.secondary"
                          sx={{ mt: 1.5, display: 'block' }}
                        >
                          {tco('detailConditionsFrozenNote')}
                        </Typography>

                        <Box sx={{ mt: 2 }}>
                          {detalle.liquidacion.incentivos.length === 0 ? (
                            <Alert severity="info">{tco('detailNoIncentives')}</Alert>
                          ) : (
                            <TableContainer>
                              <Table size="small" sx={{ minWidth: 440 }}>
                                <TableHead>
                                  <TableRow>
                                    <SortableTableCell {...incentivoSortProps('modalidad')}>
                                      {tco('modalidad')}
                                    </SortableTableCell>
                                    <SortableTableCell
                                      align="right"
                                      {...incentivoSortProps('valor')}
                                    >
                                      {tco('detailIncentiveAppliedValue')}
                                    </SortableTableCell>
                                    <SortableTableCell
                                      align="right"
                                      {...incentivoSortProps('monto')}
                                    >
                                      {tco('detailIncentiveAmount')}
                                    </SortableTableCell>
                                  </TableRow>
                                </TableHead>
                                <TableBody>
                                  {sortedIncentivos.map((incentivo) => (
                                    <TableRow
                                      key={incentivo.compraCafeIncentivoId}
                                      hover
                                    >
                                      <TableCell>
                                        {tco(
                                          modalidadIncentivoKey(
                                            incentivo.modalidadAplicada,
                                          ),
                                        )}
                                      </TableCell>
                                      <TableCell align="right">
                                        {incentivo.modalidadAplicada === 2
                                          ? formatPorcentaje(
                                              locale,
                                              incentivo.valorAplicado,
                                            )
                                          : formatCop(locale, incentivo.valorAplicado)}
                                      </TableCell>
                                      <TableCell align="right">
                                        {formatCop(locale, incentivo.montoCalculado)}
                                      </TableCell>
                                    </TableRow>
                                  ))}
                                </TableBody>
                              </Table>
                            </TableContainer>
                          )}
                        </Box>

                        <Stack spacing={1} sx={{ mt: 2 }}>
                          <SummaryRow
                            label={tco('valorIncentivos')}
                            value={formatCop(
                              locale,
                              detalle.liquidacion.valorIncentivos,
                            )}
                          />
                          <SummaryRow
                            label={tco('totalPagar')}
                            value={formatCop(locale, detalle.liquidacion.totalPagar)}
                            bold
                          />
                        </Stack>
                      </CardContent>
                    </Card>
                  ) : null}

                  {detalle.origen === 'compras' &&
                  detalle.eliminacion &&
                  canDeleteCompra ? (
                    <Card variant="outlined" sx={{ borderColor: 'error.light' }}>
                      <CardContent>
                        <Typography
                          variant="subtitle1"
                          sx={{ fontWeight: 600 }}
                          gutterBottom
                        >
                          {tco('deleteCompraSectionTitle')}
                        </Typography>
                        <Stack spacing={1.5} alignItems="flex-start">
                          <Button
                            color="error"
                            variant="outlined"
                            disabled={!detalle.eliminacion.puedeEliminarse}
                            onClick={() => setDeleteOpen(true)}
                          >
                            {tco('deleteCompraAction')}
                          </Button>
                          {detalle.eliminacion.puedeEliminarse ? (
                            <Typography variant="body2" color="text.secondary">
                              {tco('deleteCompraAvailableHint')}
                            </Typography>
                          ) : (
                            <Alert severity="warning" sx={{ width: '100%' }}>
                              {tco(
                                motivoBloqueoEliminacionKey(
                                  detalle.eliminacion.motivoBloqueoEliminacion,
                                ),
                              )}
                            </Alert>
                          )}
                        </Stack>
                      </CardContent>
                    </Card>
                  ) : null}
                </Stack>
              ) : null}

              {activeTab === 'inventory' ? (
                <Stack spacing={2.5}>
                  <Card variant="outlined">
                    <CardContent>
                      <Stack
                        direction="row"
                        alignItems="center"
                        justifyContent="space-between"
                        spacing={1}
                        sx={{ mb: 1 }}
                      >
                        <Stack direction="row" alignItems="center" spacing={1}>
                          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                            {tco('detailInventoryTitle')}
                          </Typography>
                          {estadoUnificado ? (
                            <Chip
                              size="small"
                              color={estadoUnificadoColor(estadoUnificado)}
                              label={tco(estadoUnificadoKey(estadoUnificado))}
                            />
                          ) : null}
                        </Stack>
                        {detalle.origen === 'compras' &&
                        canAdjustInventory &&
                        detalle.ajusteInventario?.puedeAjustarInventario &&
                        detalle.inventario ? (
                          <Button
                            size="small"
                            variant="outlined"
                            onClick={() => setAdjustOpen(true)}
                            disabled={!compraOriginal}
                          >
                            {tco('adjustRawMaterialAction')}
                          </Button>
                        ) : null}
                      </Stack>

                      {detalle.origen === 'compras' &&
                      canAdjustInventory &&
                      detalle.ajusteInventario &&
                      !detalle.ajusteInventario.puedeAjustarInventario ? (
                        <Alert severity="warning" sx={{ mb: 2 }}>
                          {tco(
                            motivoBloqueoAjusteKey(
                              detalle.ajusteInventario
                                .motivoBloqueoAjusteInventario,
                            ),
                          )}
                        </Alert>
                      ) : null}

                      {detalle.inventario ? (
                        <Stack
                          direction={{ xs: 'column', sm: 'row' }}
                          spacing={3}
                          useFlexGap
                          flexWrap="wrap"
                        >
                          <BoxInfo
                            label={tco('inventoryPurchasedKg')}
                            value={formatKg(locale, detalle.inventario.pesoInicialKg)}
                          />
                          <BoxInfo
                            label={tco('inventoryDriedKg')}
                            value={formatKg(
                              locale,
                              detalle.inventario.pesoFinalSecadoKg,
                            )}
                          />
                          <BoxInfo
                            label={tco('inventoryPendingDrying')}
                            value={formatKg(
                              locale,
                              detalle.inventario.pesoPendienteSecadoKg,
                            )}
                          />
                          <BoxInfo
                            label={tco('inventoryConsumedKg')}
                            value={formatKg(locale, detalle.inventario.pesoConsumidoKg)}
                          />
                          <BoxInfo
                            label={tco('inventoryAdjustedKg')}
                            value={formatKg(locale, detalle.inventario.pesoAjustadoKg)}
                          />
                          <BoxInfo
                            label={tco('inventoryAvailableKg')}
                            value={formatKg(locale, detalle.inventario.pesoDisponibleKg)}
                            bold
                          />
                        </Stack>
                      ) : (
                        <Alert severity="info">{tco('inventoryNotAvailable')}</Alert>
                      )}
                    </CardContent>
                  </Card>

                  {detalle.movimientos.length > 0 ||
                  detalle.origen === 'compras' ? (
                    <Card variant="outlined">
                      <CardContent>
                        <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                          {tco('detailInventoryMovementsTitle')}
                        </Typography>

                        {detalle.movimientos.length === 0 ? (
                          <Alert severity="info">{tco('inventoryNoMovements')}</Alert>
                        ) : (
                          renderMovimientosTable(detalle.origen === 'compras')
                        )}
                      </CardContent>
                    </Card>
                  ) : null}
                </Stack>
              ) : null}

              {activeTab === 'drying' ? (
                <SecadoTab
                  secados={detalle.secados}
                  requiereSecado={detalle.general.requiereSecadoAplicado}
                  pesoPendienteSecadoKg={
                    detalle.inventario?.pesoPendienteSecadoKg ?? 0
                  }
                  canRegisterSecado={canRegisterSecado}
                  onOpenSecado={() => setSecadoOpen(true)}
                />
              ) : null}

              {activeTab === 'traceability' ? (
                detalle.origen === 'compras' ? (
                  <Stack spacing={2.5}>
                    <Card variant="outlined">
                      <CardContent>
                        <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                          {tco('detailAssociatedLotsTitle')}
                        </Typography>

                        {detalle.consumosLote.length === 0 ? (
                          <Alert severity="info">{tco('detailNoAssociatedLots')}</Alert>
                        ) : (
                          <TableContainer>
                            <Table size="small" sx={{ minWidth: 640 }}>
                              <TableHead>
                                <TableRow>
                                  <SortableTableCell {...consumoSortProps('lote')}>
                                    {tco('detailLotCode')}
                                  </SortableTableCell>
                                  <SortableTableCell
                                    align="right"
                                    {...consumoSortProps('kg')}
                                  >
                                    {tco('detailMovementKg')}
                                  </SortableTableCell>
                                  <SortableTableCell {...consumoSortProps('mezcla')}>
                                    {tco('detailLotMix')}
                                  </SortableTableCell>
                                  <SortableTableCell {...consumoSortProps('fecha')}>
                                    {tco('detailMovementDate')}
                                  </SortableTableCell>
                                </TableRow>
                              </TableHead>
                              <TableBody>
                                {sortedConsumos.map((consumo) => (
                                  <TableRow
                                    key={consumo.movimientoInventarioCompraCafeId}
                                    hover
                                  >
                                    <TableCell>
                                      {consumo.codigoLote || `#${consumo.loteCafeId}`}
                                    </TableCell>
                                    <TableCell align="right">
                                      {formatKg(locale, consumo.pesoKg)}
                                    </TableCell>
                                    <TableCell>
                                      {consumo.esMezcla ? (
                                        <Chip
                                          size="small"
                                          color="info"
                                          label={tco('detailLotMixYes')}
                                        />
                                      ) : (
                                        tco('detailLotMixNo')
                                      )}
                                    </TableCell>
                                    <TableCell>
                                      {formatFechaHora(locale, consumo.fechaMovimiento)}
                                    </TableCell>
                                  </TableRow>
                                ))}
                              </TableBody>
                            </Table>
                          </TableContainer>
                        )}
                      </CardContent>
                    </Card>

                    <Card variant="outlined">
                      <CardContent>
                        <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                          {tco('detailTraceabilityTitle')}
                        </Typography>

                        {eventos.length === 0 ? (
                          <Alert severity="info">{tco('detailNoEvents')}</Alert>
                        ) : (
                          <Stack spacing={1.5} sx={{ mt: 1 }}>
                            {eventos.map((evento) => (
                              <Box
                                key={evento.compraCafeEventoId}
                                sx={{ display: 'flex', gap: 1.5 }}
                              >
                                <Box
                                  sx={{
                                    width: 10,
                                    height: 10,
                                    borderRadius: '50%',
                                    mt: 0.75,
                                    flexShrink: 0,
                                    bgcolor:
                                      eventColor(evento.tipoEvento) === 'success'
                                        ? 'success.main'
                                        : 'info.main',
                                  }}
                                />
                                <Stack spacing={0.25} sx={{ flex: 1 }}>
                                  <Stack
                                    direction="row"
                                    spacing={1}
                                    alignItems="center"
                                    useFlexGap
                                    flexWrap="wrap"
                                  >
                                    <Chip
                                      size="small"
                                      color={eventColor(evento.tipoEvento)}
                                      label={tco(tipoEventoCompraKey(evento.tipoEvento))}
                                    />
                                    <Typography variant="caption" color="text.secondary">
                                      {formatFechaHora(locale, evento.fechaEvento)}
                                    </Typography>
                                  </Stack>
                                  {evento.descripcion ? (
                                    <Typography variant="body2">
                                      {evento.descripcion}
                                    </Typography>
                                  ) : null}
                                  <Typography variant="caption" color="text.secondary">
                                    {tf('user')}: {usuarioLabel(evento.usuarioId)}
                                  </Typography>
                                </Stack>
                              </Box>
                            ))}
                          </Stack>
                        )}
                      </CardContent>
                    </Card>
                  </Stack>
                ) : (
                  <Stack spacing={2.5}>
                    <Card variant="outlined">
                      <CardContent>
                        <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                          {tco('detailInventoryMovementsTitle')}
                        </Typography>
                        {detalle.movimientos.length === 0 ? (
                          <Alert severity="info">{tco('inventoryNoMovements')}</Alert>
                        ) : (
                          renderMovimientosTable(false)
                        )}
                      </CardContent>
                    </Card>
                  </Stack>
                )
              ) : null}
            </>
          ) : null}
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>{tc('close')}</Button>
        </DialogActions>
      </Dialog>

      <SecadoDialog
        open={secadoOpen}
        compra={compraSecado}
        onClose={() => setSecadoOpen(false)}
        onRegistered={handleSecadoRegistered}
      />

      {detalle?.origen === 'compras' && canDeleteCompra ? (
        <EliminarCompraDialog
          open={deleteOpen}
          compra={compraOriginal}
          onClose={() => setDeleteOpen(false)}
          onDeleted={handleDeleted}
        />
      ) : null}

      {detalle?.origen === 'compras' && canEditCompra ? (
        <CompraCafeFormDialog
          open={editOpen}
          compra={compraOriginal}
          onClose={() => setEditOpen(false)}
          onCreated={() => undefined}
          onUpdated={handleCompraUpdated}
          canLoadCaficultores={canLoadCaficultores}
          canLoadTipos={canLoadTipos}
          canLoadVariedades={canLoadVariedades}
        />
      ) : null}

      {detalle?.origen === 'compras' &&
      canAdjustInventory &&
      detalle.ajusteInventario?.puedeAjustarInventario ? (
        <AjustarInventarioCompraDialog
          open={adjustOpen}
          compra={compraOriginal}
          onClose={() => setAdjustOpen(false)}
          onAdjusted={handleInventarioAdjusted}
        />
      ) : null}
    </>
  );
}

function BoxInfo({
  label,
  value,
  bold = false,
}: {
  label: string;
  value: string;
  bold?: boolean;
}) {
  return (
    <Box sx={{ minWidth: 140 }}>
      <Typography variant="caption" color="text.secondary">
        {label}
      </Typography>
      <Typography
        variant="body2"
        sx={{ mt: 0.5, fontWeight: bold ? 700 : 500 }}
      >
        {value}
      </Typography>
    </Box>
  );
}

function SummaryRow({
  label,
  value,
  bold = false,
}: {
  label: string;
  value: string;
  bold?: boolean;
}) {
  return (
    <Stack direction="row" justifyContent="space-between" spacing={2}>
      <Typography variant={bold ? 'subtitle2' : 'body2'}>{label}</Typography>
      <Typography variant={bold ? 'subtitle2' : 'body2'}>{value}</Typography>
    </Stack>
  );
}
