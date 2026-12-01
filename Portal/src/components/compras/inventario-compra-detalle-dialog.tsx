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
  INVENTARIO_CAFE_PATH,
  estadoInventarioColor,
  estadoInventarioKey,
  formatFecha,
  formatFechaHora,
  formatKg,
  formatPorcentaje,
  movimientoInventarioEsEntrada,
  movimientoInventarioKey,
  type InventarioCompraCafeDetalle,
} from '@/lib/compras/cafe';
import { resolveInventoryError } from '@/lib/inventario/operations';

export type InventarioCompraDetalleDialogProps = {
  open: boolean;
  compraCafeId: number | null;
  onClose: () => void;
};

type InventarioCompraDetalleTab =
  | 'summary'
  | 'inventory'
  | 'drying'
  | 'traceability';

export function InventarioCompraDetalleDialog({
  open,
  compraCafeId,
  onClose,
}: InventarioCompraDetalleDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [detalle, setDetalle] = useState<InventarioCompraCafeDetalle | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [activeTab, setActiveTab] =
    useState<InventarioCompraDetalleTab>('summary');

  useEffect(() => {
    if (!open) return;

    setDetalle(null);
    setError(null);
    setActiveTab('summary');

    if (!compraCafeId) {
      setLoading(false);
      return;
    }

    let active = true;
    setLoading(true);

    apiFetch<InventarioCompraCafeDetalle>(
      `${INVENTARIO_CAFE_PATH}/${compraCafeId}`,
    )
      .then((value) => {
        if (active) setDetalle(value);
      })
      .catch((requestError) => {
        if (active) {
          setError(
            resolveInventoryError(requestError, tco('errorLoadingDetail'), {
              conflict: tco('conflictError'),
              forbidden: tco('forbiddenError'),
              notFound: tco('notFoundError'),
            }),
          );
        }
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, compraCafeId]);

  function usuarioLabel(usuarioId?: number | null): string {
    return usuarioId ? tco('detailUserReference', { id: usuarioId }) : '—';
  }

  return (
    <>
      <Dialog open={open} onClose={onClose} fullWidth maxWidth="md">
        <DialogTitle>
          {detalle
            ? tco('detailTitle', { numero: detalle.inventario.numeroCompra })
            : tco('detailTitleFallback')}
        </DialogTitle>
        <DialogContent dividers>
          {loading && !detalle ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : null}
          {error ? <Alert severity="error">{error}</Alert> : null}

          {detalle ? (
            <>
              <Box sx={{ borderBottom: 1, borderColor: 'divider', mb: 2 }}>
                <Tabs
                  value={activeTab}
                  onChange={(_event, value: InventarioCompraDetalleTab) =>
                    setActiveTab(value)
                  }
                  variant="scrollable"
                  allowScrollButtonsMobile
                  indicatorColor="primary"
                  textColor="primary"
                  aria-label={tco('detailTitle', {
                    numero: detalle.inventario.numeroCompra,
                  })}
                >
                  <Tab
                    id="inventario-detail-tab-summary"
                    aria-controls="inventario-detail-panel-summary"
                    value="summary"
                    label={tco('detailTabSummary')}
                    icon={<InfoOutlinedIcon />}
                    iconPosition="start"
                  />
                  <Tab
                    id="inventario-detail-tab-inventory"
                    aria-controls="inventario-detail-panel-inventory"
                    value="inventory"
                    label={tco('detailTabInventory')}
                    icon={<Inventory2Icon />}
                    iconPosition="start"
                  />
                  <Tab
                    id="inventario-detail-tab-drying"
                    aria-controls="inventario-detail-panel-drying"
                    value="drying"
                    label={tco('detailTabDrying')}
                    icon={<WaterDropIcon />}
                    iconPosition="start"
                  />
                  <Tab
                    id="inventario-detail-tab-traceability"
                    aria-controls="inventario-detail-panel-traceability"
                    value="traceability"
                    label={tco('detailTabTraceability')}
                    icon={<TimelineIcon />}
                    iconPosition="start"
                  />
                </Tabs>
              </Box>

              {activeTab === 'summary' ? (
                <Box
                  role="tabpanel"
                  id="inventario-detail-panel-summary"
                  aria-labelledby="inventario-detail-tab-summary"
                >
                  <Stack spacing={2.5}>
                    <Card variant="outlined">
                      <CardContent>
                        <Typography
                          variant="subtitle1"
                          sx={{ fontWeight: 600 }}
                          gutterBottom
                        >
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
                            value={`#${detalle.inventario.numeroCompra}`}
                            bold
                          />
                          <BoxInfo
                            label={tf('date')}
                            value={formatFecha(locale, detalle.inventario.fechaCompra)}
                          />
                          <BoxInfo
                            label={tco('caficultor')}
                            value={`${detalle.inventario.caficultorNombreAplicado} — ${detalle.inventario.caficultorIdentificacionAplicada}`}
                          />
                          <BoxInfo
                            label={tco('tipoCompra')}
                            value={detalle.inventario.tipoCompraNombreAplicado}
                          />
                          <BoxInfo
                            label={tco('variedad')}
                            value={
                              detalle.inventario.variedadNombreAplicado ??
                              tco('notSpecified')
                            }
                          />
                        </Stack>
                      </CardContent>
                    </Card>
                  </Stack>
                </Box>
              ) : null}

              {activeTab === 'inventory' ? (
                <Box
                  role="tabpanel"
                  id="inventario-detail-panel-inventory"
                  aria-labelledby="inventario-detail-tab-inventory"
                >
                  <Stack spacing={2.5}>
                    <Card variant="outlined">
                      <CardContent>
                        <Stack
                          direction="row"
                          alignItems="center"
                          spacing={1}
                          sx={{ mb: 1 }}
                        >
                          <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                            {tco('detailInventoryTitle')}
                          </Typography>
                          <Chip
                            size="small"
                            color={estadoInventarioColor(detalle.inventario.estado)}
                            label={tco(estadoInventarioKey(detalle.inventario.estado))}
                          />
                        </Stack>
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
                      </CardContent>
                    </Card>
                  </Stack>
                </Box>
              ) : null}

              {activeTab === 'drying' ? (
                <Box
                  role="tabpanel"
                  id="inventario-detail-panel-drying"
                  aria-labelledby="inventario-detail-tab-drying"
                >
                  <Stack spacing={2.5}>
                    <Card variant="outlined">
                      <CardContent>
                        <Typography
                          variant="subtitle1"
                          sx={{ fontWeight: 600 }}
                          gutterBottom
                        >
                          {tco('detailDryingTitle')}
                        </Typography>
                        {detalle.secados.length === 0 ? (
                          detalle.inventario.requiereSecadoAplicado ? (
                            <Alert severity="warning">
                              {tco('detailDryingPending')}
                            </Alert>
                          ) : (
                            <Alert severity="info">
                              {tco('detailNoDryingRequired')}
                            </Alert>
                          )
                        ) : (
                          <TableContainer>
                            <Table size="small" sx={{ minWidth: 760 }}>
                              <TableHead>
                                <TableRow>
                                  <TableCell>{tco('fechaRecoleccion')}</TableCell>
                                  <TableCell>{tco('fechaPesajeFinal')}</TableCell>
                                  <TableCell align="right">
                                    {tco('dryingKgDried')}
                                  </TableCell>
                                  <TableCell align="right">
                                    {tco('dryingReductionPercentage')}
                                  </TableCell>
                                  <TableCell>{tco('dryingStatus')}</TableCell>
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
                                      {formatPorcentaje(
                                        locale,
                                        secado.reduccionPorcentaje,
                                      )}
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
                                  </TableRow>
                                ))}
                              </TableBody>
                            </Table>
                          </TableContainer>
                        )}
                      </CardContent>
                    </Card>
                  </Stack>
                </Box>
              ) : null}

              {activeTab === 'traceability' ? (
                <Box
                  role="tabpanel"
                  id="inventario-detail-panel-traceability"
                  aria-labelledby="inventario-detail-tab-traceability"
                >
                  <Stack spacing={2.5}>
                    <Card variant="outlined">
                      <CardContent>
                        <Typography
                          variant="subtitle1"
                          sx={{ fontWeight: 600 }}
                          gutterBottom
                        >
                          {tco('detailInventoryMovementsTitle')}
                        </Typography>
                        {detalle.movimientos.length === 0 ? (
                          <Alert severity="info">{tco('inventoryNoMovements')}</Alert>
                        ) : (
                          <TableContainer>
                            <Table size="small" sx={{ minWidth: 720 }}>
                              <TableHead>
                                <TableRow>
                                  <TableCell>{tco('detailMovementType')}</TableCell>
                                  <TableCell>{tco('detailMovementDate')}</TableCell>
                                  <TableCell align="right">
                                    {tco('detailMovementKg')}
                                  </TableCell>
                                  <TableCell>
                                    {tco('detailMovementReference')}
                                  </TableCell>
                                  <TableCell>{tco('detailMovementUser')}</TableCell>
                                </TableRow>
                              </TableHead>
                              <TableBody>
                                {detalle.movimientos.map((movimiento) => (
                                  <TableRow
                                    key={movimiento.movimientoInventarioCompraCafeId}
                                    hover
                                  >
                                    <TableCell>
                                      {tco(
                                        movimientoInventarioKey(
                                          movimiento.tipoMovimiento,
                                        ),
                                      )}
                                    </TableCell>
                                    <TableCell>
                                      {formatFechaHora(
                                        locale,
                                        movimiento.fechaMovimiento,
                                      )}
                                    </TableCell>
                                    <TableCell align="right">
                                      {movimientoInventarioEsEntrada(
                                        movimiento.tipoMovimiento,
                                      )
                                        ? '+'
                                        : '−'}
                                      {formatKg(locale, movimiento.pesoKg)}
                                    </TableCell>
                                    <TableCell>{movimiento.referencia ?? '—'}</TableCell>
                                    <TableCell>
                                      {usuarioLabel(movimiento.usuarioId)}
                                    </TableCell>
                                  </TableRow>
                                ))}
                              </TableBody>
                            </Table>
                          </TableContainer>
                        )}
                      </CardContent>
                    </Card>
                  </Stack>
                </Box>
              ) : null}
            </>
          ) : null}
        </DialogContent>
        <DialogActions>
          <Button onClick={onClose}>{tc('close')}</Button>
        </DialogActions>
      </Dialog>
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
