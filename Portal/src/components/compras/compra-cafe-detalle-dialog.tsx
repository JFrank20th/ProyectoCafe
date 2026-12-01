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
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tabs from '@mui/material/Tabs';
import Typography from '@mui/material/Typography';

import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined';
import Inventory2Icon from '@mui/icons-material/Inventory2';
import TimelineIcon from '@mui/icons-material/Timeline';
import WaterDropIcon from '@mui/icons-material/WaterDrop';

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
  movimientoInventarioEsEntrada,
  movimientoInventarioKey,
  ordenarEventosCompra,
  tipoEventoCompraKey,
  type ChipColor,
  type CompraCafeDetalle,
} from '@/lib/compras/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

import { SecadoDialog } from './secado-dialog';

export type CompraCafeDetalleDialogProps = {
  open: boolean;
  compraId: number | null;
  canRegisterSecado: boolean;
  onClose: () => void;
  onSecadoRegistered?: () => void;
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
  onClose,
  onSecadoRegistered,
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

  const eventos = detalle ? ordenarEventosCompra(detalle.eventos) : [];
  const secadoActual = detalle?.secados[0] ?? null;
  const secadoCompleto = secadoActual?.completo ?? false;
  const pendienteSecado = detalle?.inventario?.pesoPendienteSecadoKg ?? 0;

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
                          <TableContainer>
                            <Table size="small" sx={{ minWidth: 440 }}>
                              <TableHead>
                                <TableRow>
                                  <TableCell>{tco('modalidad')}</TableCell>
                                  <TableCell align="right">
                                    {tco('detailIncentiveAppliedValue')}
                                  </TableCell>
                                  <TableCell align="right">
                                    {tco('detailIncentiveAmount')}
                                  </TableCell>
                                </TableRow>
                              </TableHead>
                              <TableBody>
                                {detalle.incentivos.map((incentivo) => (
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
                          </TableContainer>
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
                        <TableContainer>
                          <Table size="small" sx={{ minWidth: 760 }}>
                            <TableHead>
                              <TableRow>
                                <TableCell>{tco('detailMovementType')}</TableCell>
                                <TableCell>{tco('detailMovementDate')}</TableCell>
                                <TableCell align="right">{tco('detailMovementKg')}</TableCell>
                                <TableCell>{tco('detailMovementReference')}</TableCell>
                                <TableCell>{tco('detailMovementUser')}</TableCell>
                                <TableCell>{tf('observation')}</TableCell>
                              </TableRow>
                            </TableHead>
                            <TableBody>
                              {detalle.movimientosInventario.map((movimiento) => (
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
                        </TableContainer>
                      )}
                    </CardContent>
                  </Card>
                </Stack>
              ) : null}

              {activeTab === 'drying' ? (
                <Stack spacing={2.5}>
                  <Card variant="outlined">
                    <CardContent>
                      <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                        {tco('detailDryingTitle')}
                      </Typography>

                      {detalle.secados.length > 0 ? (
                        <Stack spacing={2}>
                          <TableContainer>
                            <Table size="small" sx={{ minWidth: 760 }}>
                              <TableHead>
                                <TableRow>
                                  <TableCell>{tco('fechaRecoleccion')}</TableCell>
                                  <TableCell>{tco('fechaPesajeFinal')}</TableCell>
                                  <TableCell align="right">{tco('dryingKgDried')}</TableCell>
                                  <TableCell align="right">
                                    {tco('dryingReductionKg')}
                                  </TableCell>
                                  <TableCell align="right">
                                    {tco('dryingReductionPercentage')}
                                  </TableCell>
                                  <TableCell>{tco('dryingStatus')}</TableCell>
                                  <TableCell>{tco('detailDryingRegisteredBy')}</TableCell>
                                </TableRow>
                              </TableHead>
                              <TableBody>
                                {detalle.secados.map((secado) => (
                                  <TableRow key={secado.secadoCompraCafeId} hover>
                                    <TableCell>
                                      {formatFecha(locale, secado.fechaRecoleccion)}
                                    </TableCell>
                                    <TableCell>
                                      {formatFecha(locale, secado.fechaPesajeFinal)}
                                    </TableCell>
                                    <TableCell align="right">
                                      {formatKg(locale, secado.pesoFinalKg)}
                                    </TableCell>
                                    <TableCell align="right">
                                      {formatKg(locale, secado.reduccionKg)}
                                    </TableCell>
                                    <TableCell align="right">
                                      {formatPorcentaje(locale, secado.reduccionPorcentaje)}
                                    </TableCell>
                                    <TableCell>
                                      <Chip
                                        size="small"
                                        color={secado.completo ? 'success' : 'info'}
                                        label={tco(
                                          secado.completo
                                            ? 'dryingCompleted'
                                            : 'dryingInProgress',
                                        )}
                                      />
                                    </TableCell>
                                    <TableCell>
                                      {usuarioLabel(secado.registradoPorUsuarioId)}
                                    </TableCell>
                                  </TableRow>
                                ))}
                              </TableBody>
                            </Table>
                          </TableContainer>

                          {!secadoCompleto ? (
                            <Stack spacing={1} alignItems="flex-start">
                              {pendienteSecado > 0.001 ? (
                                <Alert severity="info">
                                  {tco('detailDryingPendingKg', {
                                    kg: formatKg(locale, pendienteSecado),
                                  })}
                                </Alert>
                              ) : null}
                              {canRegisterSecado ? (
                                <Button
                                  variant="contained"
                                  onClick={() => setSecadoOpen(true)}
                                >
                                  {tco('editDrying')}
                                </Button>
                              ) : (
                                <Typography variant="caption" color="text.secondary">
                                  {tco('dryingUnavailableNoPermission')}
                                </Typography>
                              )}
                            </Stack>
                          ) : (
                            <Typography variant="caption" color="text.secondary">
                              {tco('dryingLocked')}
                            </Typography>
                          )}

                          <Typography variant="caption" color="text.secondary">
                            {tco('paymentFrozenNote')}
                          </Typography>
                        </Stack>
                      ) : !detalle.requiereSecadoAplicado ? (
                        <Alert severity="info">{tco('detailNoDryingRequired')}</Alert>
                      ) : (
                        <Stack spacing={1.5} alignItems="flex-start">
                          <Alert severity="warning">{tco('detailDryingPending')}</Alert>
                          {canRegisterSecado ? (
                            <Button
                              variant="contained"
                              onClick={() => setSecadoOpen(true)}
                            >
                              {tco('registerDrying')}
                            </Button>
                          ) : (
                            <Typography variant="caption" color="text.secondary">
                              {tco('dryingUnavailableNoPermission')}
                            </Typography>
                          )}
                        </Stack>
                      )}
                    </CardContent>
                  </Card>
                </Stack>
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
                        <TableContainer>
                          <Table size="small" sx={{ minWidth: 640 }}>
                            <TableHead>
                              <TableRow>
                                <TableCell>{tco('detailLotCode')}</TableCell>
                                <TableCell align="right">{tco('detailMovementKg')}</TableCell>
                                <TableCell>{tco('detailLotMix')}</TableCell>
                                <TableCell>{tco('detailMovementDate')}</TableCell>
                              </TableRow>
                            </TableHead>
                            <TableBody>
                              {(detalle.consumosLote ?? []).map((consumo) => (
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
