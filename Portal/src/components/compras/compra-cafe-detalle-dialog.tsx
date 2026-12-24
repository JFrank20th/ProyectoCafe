'use client';

import { useEffect, useState } from 'react';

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
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tabs from '@mui/material/Tabs';
import Typography from '@mui/material/Typography';

import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined';
import Inventory2Icon from '@mui/icons-material/Inventory2';
import TimelineIcon from '@mui/icons-material/Timeline';
import WaterDropIcon from '@mui/icons-material/WaterDrop';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  COMPRAS_CAFE_PATH,
  estadoCompraColor,
  estadoCompraKey,
  estadoInventarioColor,
  estadoInventarioKey,
  formatCop,
  formatFecha,
  formatFechaHora,
  formatKg,
  formatPorcentaje,
  modalidadIncentivoKey,
  motivoBloqueoEliminacionKey,
  movimientoInventarioEsEntrada,
  movimientoInventarioKey,
  ordenarEventosCompra,
  tipoEventoCompraKey,
  type ChipColor,
  type CompraCafeDetalle,
} from '@/lib/compras/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { EliminarCompraDialog } from './eliminar-compra-dialog';
import { SecadoDialog } from './secado-dialog';
import { SecadoTab } from './secado-tab';

export type CompraCafeDetalleDialogProps = {
  open: boolean;
  compraId: number | null;
  canRegisterSecado: boolean;
  canDeleteCompra: boolean;
  onClose: () => void;
  onSecadoRegistered?: () => void;
  onDeleted?: (compra: CompraCafeDetalle) => void;
};

type CompraCafeDetalleTab =
  | 'summary'
  | 'inventory'
  | 'drying'
  | 'traceability';

export function CompraCafeDetalleDialog({
  open,
  compraId,
  canRegisterSecado,
  canDeleteCompra,
  onClose,
  onSecadoRegistered,
  onDeleted,
}: CompraCafeDetalleDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [detalle, setDetalle] = useState<CompraCafeDetalle | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [secadoOpen, setSecadoOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [activeTab, setActiveTab] = useState<CompraCafeDetalleTab>('summary');

  async function loadDetalle(showLoading = true): Promise<CompraCafeDetalle | null> {
    if (!compraId) return null;

    if (showLoading) setLoading(true);
    setError(null);

    try {
      const detail = await apiFetch<CompraCafeDetalle>(
        `${COMPRAS_CAFE_PATH}/${compraId}`,
      );
      setDetalle(detail);
      return detail;
    } catch (requestError) {
      setError(
        resolveInventoryError(requestError, tco('errorLoadingDetail'), {
          conflict: tco('conflictError'),
          forbidden: tco('forbiddenError'),
          notFound: tco('notFoundError'),
        }),
      );
      return null;
    } finally {
      if (showLoading) setLoading(false);
    }
  }

  useEffect(() => {
    if (!open) return;

    setDetalle(null);
    setError(null);
    setSuccess(null);
    setSecadoOpen(false);
    setDeleteOpen(false);
    setActiveTab('summary');

    if (!compraId) {
      setLoading(false);
      return;
    }

    void loadDetalle();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, compraId]);

  function handleSecadoRegistered(updated: CompraCafeDetalle, wasUpdate: boolean) {
    setSecadoOpen(false);
    setDetalle(updated);
    setSuccess(
      tco(wasUpdate ? 'dryingUpdatedSuccess' : 'dryingRegisteredSuccess'),
    );
    onSecadoRegistered?.();
    // El POST/PUT devuelve el detalle actualizado, pero se confirma contra el GET.
    void loadDetalle(false);
  }

  function handleDeleted(compra: CompraCafeDetalle) {
    setDeleteOpen(false);
    onDeleted?.(compra);
  }

  const eventos = detalle ? ordenarEventosCompra(detalle.eventos) : [];

  const { sortedRows: sortedIncentivos, sortProps: incentivoSortProps } =
    useTableSort(detalle?.incentivos ?? [], {
      modalidad: (incentivo) => incentivo.modalidadAplicada,
      valor: (incentivo) => incentivo.valorAplicado,
      monto: (incentivo) => incentivo.montoCalculado,
    });

  const { sortedRows: sortedMovimientos, sortProps: movimientoSortProps } =
    useTableSort(detalle?.movimientosInventario ?? [], {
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

  return (
    <>
      <Dialog open={open} onClose={onClose} fullWidth maxWidth="md">
        <DialogTitle>
          {detalle
            ? tco('detailTitle', { numero: detalle.numeroCompra })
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
                  onChange={(_event, value: CompraCafeDetalleTab) =>
                    setActiveTab(value)
                  }
                  variant="scrollable"
                  allowScrollButtonsMobile
                  indicatorColor="primary"
                  textColor="primary"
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
                          value={`#${detalle.numeroCompra}`}
                          bold
                        />
                        <BoxInfo
                          label={tf('date')}
                          value={formatFecha(locale, detalle.fechaCompra)}
                        />
                        <Box sx={{ minWidth: 140 }}>
                          <Typography variant="caption" color="text.secondary">
                            {tf('status')}
                          </Typography>
                          <Box sx={{ mt: 0.5 }}>
                            <Chip
                              size="small"
                              color={estadoCompraColor(detalle.estado)}
                              label={tco(estadoCompraKey(detalle.estado))}
                            />
                          </Box>
                        </Box>
                        <BoxInfo
                          label={tco('caficultor')}
                          value={`${detalle.caficultorNombreAplicado} — ${detalle.caficultorIdentificacionAplicada}`}
                        />
                        <BoxInfo
                          label={tco('tipoCompra')}
                          value={`${detalle.tipoCompraNombreAplicado} (${detalle.tipoCompraCodigoAplicado})`}
                        />
                        <BoxInfo
                          label={tco('variedad')}
                          value={
                            detalle.variedadNombreAplicado
                              ? `${detalle.variedadNombreAplicado}${
                                  detalle.variedadCodigoAplicado
                                    ? ` (${detalle.variedadCodigoAplicado})`
                                    : ''
                                }`
                              : tco('notSpecified')
                          }
                        />
                        <BoxInfo
                          label={tco('requiresDrying')}
                          value={
                            detalle.requiereSecadoAplicado
                              ? tco('requiresDryingYes')
                              : tco('requiresDryingNo')
                          }
                        />
                      </Stack>
                      {detalle.observacion ? (
                        <Alert severity="info" sx={{ mt: 2 }}>
                          {detalle.observacion}
                        </Alert>
                      ) : null}
                    </CardContent>
                  </Card>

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
                          value={formatKg(locale, detalle.pesoInicialKg)}
                        />
                        <BoxInfo
                          label={tco('detailAppliedLoadPrice')}
                          value={formatCop(locale, detalle.precioCargaAplicado)}
                        />
                        <BoxInfo
                          label={tco('detailAppliedLoadWeight')}
                          value={formatKg(locale, detalle.pesoCargaKgAplicado)}
                        />
                        <BoxInfo
                          label={tco('detailAppliedPercentage')}
                          value={formatPorcentaje(
                            locale,
                            detalle.porcentajePrecioCargaAplicado,
                          )}
                        />
                        <BoxInfo
                          label={tco('valorBase')}
                          value={formatCop(locale, detalle.valorBase)}
                          bold
                        />
                      </Stack>

                      <Typography variant="caption" color="text.secondary" sx={{ mt: 1.5, display: 'block' }}>
                        {tco('detailConditionsFrozenNote')}
                      </Typography>

                      <Box sx={{ mt: 2 }}>
                        {detalle.incentivos.length === 0 ? (
                          <Alert severity="info">{tco('detailNoIncentives')}</Alert>
                        ) : (
                          <ResponsiveTable summaryColumns={[0, 2]}>
                            <Table size="small" sx={{ minWidth: 440 }}>
                              <TableHead>
                                <TableRow>
                                  <SortableTableCell {...incentivoSortProps('modalidad')}>{tco('modalidad')}</SortableTableCell>
                                  <SortableTableCell align="right" {...incentivoSortProps('valor')}>
                                    {tco('detailIncentiveAppliedValue')}
                                  </SortableTableCell>
                                  <SortableTableCell align="right" {...incentivoSortProps('monto')}>
                                    {tco('detailIncentiveAmount')}
                                  </SortableTableCell>
                                </TableRow>
                              </TableHead>
                              <TableBody>
                                {sortedIncentivos.map((incentivo) => (
                                  <TableRow key={incentivo.compraCafeIncentivoId} hover>
                                    <TableCell>
                                      {tco(
                                        modalidadIncentivoKey(incentivo.modalidadAplicada),
                                      )}
                                    </TableCell>
                                    <TableCell align="right">
                                      {incentivo.modalidadAplicada === 2
                                        ? formatPorcentaje(locale, incentivo.valorAplicado)
                                        : formatCop(locale, incentivo.valorAplicado)}
                                    </TableCell>
                                    <TableCell align="right">
                                      {formatCop(locale, incentivo.montoCalculado)}
                                    </TableCell>
                                  </TableRow>
                                ))}
                              </TableBody>
                            </Table>
                          </ResponsiveTable>
                        )}
                      </Box>

                      <Stack spacing={1} sx={{ mt: 2 }}>
                        <SummaryRow
                          label={tco('valorIncentivos')}
                          value={formatCop(locale, detalle.valorIncentivos)}
                        />
                        <SummaryRow
                          label={tco('totalPagar')}
                          value={formatCop(locale, detalle.totalPagar)}
                          bold
                        />
                      </Stack>
                    </CardContent>
                  </Card>

                  {canDeleteCompra ? (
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
                            disabled={!detalle.puedeEliminarse}
                            onClick={() => setDeleteOpen(true)}
                          >
                            {tco('deleteCompraAction')}
                          </Button>
                          {detalle.puedeEliminarse ? (
                            <Typography variant="body2" color="text.secondary">
                              {tco('deleteCompraAvailableHint')}
                            </Typography>
                          ) : (
                            <Alert severity="warning" sx={{ width: '100%' }}>
                              {tco(
                                motivoBloqueoEliminacionKey(
                                  detalle.motivoBloqueoEliminacion,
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
                      <Stack direction="row" alignItems="center" spacing={1} sx={{ mb: 1 }}>
                        <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                          {tco('detailInventoryTitle')}
                        </Typography>
                        {detalle.inventario ? (
                          <Chip
                            size="small"
                            color={estadoInventarioColor(detalle.inventario.estado)}
                            label={tco(estadoInventarioKey(detalle.inventario.estado))}
                          />
                        ) : null}
                      </Stack>

                      {detalle.inventario ? (
                        <>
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
                              value={formatKg(locale, detalle.inventario.pesoFinalSecadoKg)}
                            />
                            <BoxInfo
                              label={tco('inventoryPendingDrying')}
                              value={formatKg(locale, detalle.inventario.pesoPendienteSecadoKg)}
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
                        </>
                      ) : (
                        <Alert severity="info">{tco('inventoryNotAvailable')}</Alert>
                      )}
                    </CardContent>
                  </Card>

                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                        {tco('detailInventoryMovementsTitle')}
                      </Typography>

                      {detalle.movimientosInventario.length === 0 ? (
                        <Alert severity="info">{tco('inventoryNoMovements')}</Alert>
                      ) : (
                        <ResponsiveTable summaryColumns={[0, 1]}>
                          <Table size="small" sx={{ minWidth: 760 }}>
                            <TableHead>
                              <TableRow>
                                <SortableTableCell {...movimientoSortProps('tipo')}>{tco('detailMovementType')}</SortableTableCell>
                                <SortableTableCell {...movimientoSortProps('fecha')}>{tco('detailMovementDate')}</SortableTableCell>
                                <SortableTableCell align="right" {...movimientoSortProps('kg')}>{tco('detailMovementKg')}</SortableTableCell>
                                <SortableTableCell {...movimientoSortProps('referencia')}>{tco('detailMovementReference')}</SortableTableCell>
                                <SortableTableCell {...movimientoSortProps('usuario')}>{tco('detailMovementUser')}</SortableTableCell>
                                <SortableTableCell {...movimientoSortProps('observacion')}>{tf('observation')}</SortableTableCell>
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
                                  <TableCell>{movimiento.observacion ?? '—'}</TableCell>
                                </TableRow>
                              ))}
                            </TableBody>
                          </Table>
                        </ResponsiveTable>
                      )}
                    </CardContent>
                  </Card>
                </Stack>
              ) : null}

              {activeTab === 'drying' ? (
                <SecadoTab
                  secados={detalle.secados}
                  requiereSecado={detalle.requiereSecadoAplicado}
                  pesoPendienteSecadoKg={
                    detalle.inventario?.pesoPendienteSecadoKg ?? 0
                  }
                  canRegisterSecado={canRegisterSecado}
                  onOpenSecado={() => setSecadoOpen(true)}
                />
              ) : null}

              {activeTab === 'traceability' ? (
                <Stack spacing={2.5}>
                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                        {tco('detailAssociatedLotsTitle')}
                      </Typography>

                      {(detalle.consumosLote ?? []).length === 0 ? (
                        <Alert severity="info">{tco('detailNoAssociatedLots')}</Alert>
                      ) : (
                        <ResponsiveTable summaryColumns={[0, 1]}>
                          <Table size="small" sx={{ minWidth: 640 }}>
                            <TableHead>
                              <TableRow>
                                <SortableTableCell {...consumoSortProps('lote')}>{tco('detailLotCode')}</SortableTableCell>
                                <SortableTableCell align="right" {...consumoSortProps('kg')}>{tco('detailMovementKg')}</SortableTableCell>
                                <SortableTableCell {...consumoSortProps('mezcla')}>{tco('detailLotMix')}</SortableTableCell>
                                <SortableTableCell {...consumoSortProps('fecha')}>{tco('detailMovementDate')}</SortableTableCell>
                              </TableRow>
                            </TableHead>
                            <TableBody>
                              {sortedConsumos.map((consumo) => (
                                <TableRow
                                  key={consumo.movimientoInventarioCompraCafeId}
                                  hover
                                >
                                  <TableCell>{consumo.codigoLote || `#${consumo.loteCafeId}`}</TableCell>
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
                        </ResponsiveTable>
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
        compra={detalle}
        onClose={() => setSecadoOpen(false)}
        onRegistered={handleSecadoRegistered}
      />

      <EliminarCompraDialog
        open={deleteOpen}
        compra={detalle}
        onClose={() => setDeleteOpen(false)}
        onDeleted={handleDeleted}
      />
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
