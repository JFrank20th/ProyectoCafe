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
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  COMPRAS_CAFE_PATH,
  estadoCompraColor,
  estadoCompraKey,
  formatCop,
  formatFecha,
  formatFechaHora,
  formatKg,
  formatPorcentaje,
  modalidadIncentivoKey,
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

    if (!compraId) {
      setLoading(false);
      return;
    }

    void loadDetalle();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, compraId]);

  function handleSecadoRegistered(updated: CompraCafeDetalle) {
    setSecadoOpen(false);
    setDetalle(updated);
    setSuccess(tco('dryingRegisteredSuccess'));
    onSecadoRegistered?.();
    // El POST devuelve el detalle actualizado, pero se confirma contra el GET.
    void loadDetalle(false);
  }

  const eventos = detalle ? ordenarEventosCompra(detalle.eventos) : [];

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
                      label={tco('detailAppliedAdditionalValuePerKg')}
                      value={formatCop(locale, detalle.valorAdicionalPorKgAplicado)}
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
                        <Table size="small" sx={{ minWidth: 560 }}>
                          <TableHead>
                            <TableRow>
                              <TableCell>{tco('detailIncentiveName')}</TableCell>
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
                                  <Stack spacing={0.25}>
                                    <Typography variant="body2">
                                      {incentivo.nombreAplicado}
                                    </Typography>
                                    <Typography variant="caption" color="text.secondary">
                                      {incentivo.codigoAplicado}
                                    </Typography>
                                  </Stack>
                                </TableCell>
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

              <Card variant="outlined">
                <CardContent>
                  <Typography variant="subtitle1" sx={{ fontWeight: 600 }} gutterBottom>
                    {tco('detailDryingTitle')}
                  </Typography>

                  {detalle.secado ? (
                    <Stack spacing={2}>
                      <Stack
                        direction={{ xs: 'column', sm: 'row' }}
                        spacing={3}
                        useFlexGap
                        flexWrap="wrap"
                      >
                        <BoxInfo
                          label={tco('fechaRecoleccion')}
                          value={formatFecha(locale, detalle.secado.fechaRecoleccion)}
                        />
                        <BoxInfo
                          label={tco('fechaPesajeFinal')}
                          value={formatFecha(locale, detalle.secado.fechaPesajeFinal)}
                        />
                        <BoxInfo
                          label={tco('pesoFinalKg')}
                          value={formatKg(locale, detalle.secado.pesoFinalKg)}
                        />
                        <BoxInfo
                          label={tco('dryingReductionKg')}
                          value={formatKg(locale, detalle.secado.reduccionKg)}
                        />
                        <BoxInfo
                          label={tco('dryingReductionPercentage')}
                          value={formatPorcentaje(
                            locale,
                            detalle.secado.reduccionPorcentaje,
                          )}
                        />
                        <BoxInfo
                          label={tco('detailDryingRegisteredBy')}
                          value={usuarioLabel(detalle.secado.registradoPorUsuarioId)}
                        />
                      </Stack>
                      {detalle.secado.observacion ? (
                        <Alert severity="info">{detalle.secado.observacion}</Alert>
                      ) : null}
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
