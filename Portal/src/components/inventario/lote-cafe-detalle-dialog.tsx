'use client';

import { useEffect, useId, useMemo, useState } from 'react';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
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

import Inventory2Icon from '@mui/icons-material/Inventory2';
import SwapHorizIcon from '@mui/icons-material/SwapHoriz';
import TimelineIcon from '@mui/icons-material/Timeline';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  estadoLoteColor,
  estadoLoteKey,
  formatDateTime,
  formatGrams,
  formatKg,
  formatNumber,
  isCatalogoActivo,
  motivosNoElegibilidadEdicionLoteKeys,
  motivosNoElegibilidadLoteKeys,
  origenMovimientoColor,
  origenMovimientoKey,
  puedoEditarLote,
  puedoEditarMateriaPrima,
  puedoEliminarLote,
  tipoMovimientoColor,
  tipoMovimientoKey,
  type ExistenciaCafe,
  type LoteCafeResumen,
  type MovimientoCafe,
} from '@/lib/inventario/cafe';

type LoteCafeDetalleDialogTab = 'traceability' | 'existencias' | 'movimientos';

type LoteDetailActionProps = {
  label: string;
  onClick: () => void;
  disabled: boolean;
  reasons: readonly string[];
  color?: 'primary' | 'error';
};

function LoteDetailAction({
  label,
  onClick,
  disabled,
  reasons,
  color = 'primary',
}: LoteDetailActionProps) {
  const reasonId = useId();
  const visibleReasons = disabled ? reasons : [];

  const button = (
    <Button
      size="small"
      variant="outlined"
      color={color}
      onClick={disabled ? undefined : onClick}
      disabled={disabled}
      aria-describedby={
        visibleReasons.length > 0 ? reasonId : undefined
      }
    >
      {label}
    </Button>
  );

  if (visibleReasons.length === 0) {
    return button;
  }

  return (
    <Stack spacing={0.25} alignItems="flex-start">
      {button}
      <Box
        id={reasonId}
        component="div"
        sx={{ maxWidth: 260 }}
      >
        {visibleReasons.map((reason) => (
          <Typography
            key={reason}
            variant="caption"
            color="text.secondary"
            display="block"
          >
            {reason}
          </Typography>
        ))}
      </Box>
    </Stack>
  );
}

function traducirMotivosNoElegibilidad(
  motivos: readonly string[] | undefined,
  t: (key: string) => string,
): string[] {
  const keys = motivosNoElegibilidadLoteKeys(motivos);
  if (keys.length === 0) return [t('ineligibleReasonGeneric')];
  return keys.map((key) => t(key));
}

function traducirMotivosNoEdicion(
  motivos: readonly string[] | undefined,
  t: (key: string) => string,
): string[] {
  const keys = motivosNoElegibilidadEdicionLoteKeys(motivos);
  if (keys.length === 0) return [t('ineligibleReasonGeneric')];
  return keys.map((key) => t(key));
}

export type LoteCafeDetalleDialogProps = {
  open: boolean;
  lote: LoteCafeResumen | null;
  existencias: ExistenciaCafe[];
  movimientos: MovimientoCafe[];
  existenciasLoading: boolean;
  movimientosLoading: boolean;
  existenciasError: string | null;
  movimientosError: string | null;
  canViewExistencias: boolean;
  canViewMovimientos: boolean;
  canCreateMovimientos: boolean;
  canRegularize: boolean;
  canEditMateriaPrima: boolean;
  canEditLotes: boolean;
  canDeleteLotes: boolean;
  onClose: () => void;
  onRegisterMovement: () => void;
  onRegularize: () => void;
  onEditMateriaPrima: () => void;
  onEditLote: () => void;
  onDelete: () => void;
};

export function LoteCafeDetalleDialog({
  open,
  lote,
  existencias,
  movimientos,
  existenciasLoading,
  movimientosLoading,
  existenciasError,
  movimientosError,
  canViewExistencias,
  canViewMovimientos,
  canCreateMovimientos,
  canRegularize,
  canEditMateriaPrima,
  canEditLotes,
  canDeleteLotes,
  onClose,
  onRegisterMovement,
  onRegularize,
  onEditMateriaPrima,
  onEditLote,
  onDelete,
}: LoteCafeDetalleDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ti = useTranslations('inventory');
  const tco = useTranslations('compras');
  const locale = useLocale();

  const [activeTab, setActiveTab] =
    useState<LoteCafeDetalleDialogTab>('traceability');

  useEffect(() => {
    if (open) setActiveTab('traceability');
  }, [open, lote?.loteCafeId]);

  const consumosLote = useMemo(() => lote?.consumos ?? [], [lote]);
  const { sortedRows: sortedConsumos, sortProps: consumoSortProps } = useTableSort(
    consumosLote,
    {
      compra: (consumo) => consumo.numeroCompra,
      caficultor: (consumo) => consumo.caficultorNombreAplicado,
      variedad: (consumo) => consumo.variedadNombreAplicado,
      tipoCompra: (consumo) => consumo.tipoCompraNombreAplicado,
      consumidoKg: (consumo) => consumo.pesoKg,
      fecha: (consumo) => consumo.fechaMovimiento,
    },
  );

  const { sortedRows: sortedExistencias, sortProps: existenciaSortProps } =
    useTableSort(existencias, {
      presentacion: (existencia) => existencia.presentacionNombre,
      tipoCafe: (existencia) => existencia.tipoCafeNombre,
      paquetes: (existencia) => existencia.cantidadPaquetes,
      pesoUnitario: (existencia) => existencia.pesoUnitarioGramos,
      pesoNeto: (existencia) => existencia.pesoNetoKg,
      actualizadoEn: (existencia) => existencia.actualizadoEn,
    });

  const { sortedRows: sortedMovimientos, sortProps: movimientoSortProps } =
    useTableSort(movimientos, {
      fecha: (movimiento) => movimiento.fechaMovimiento,
      tipo: (movimiento) => movimiento.tipoMovimiento,
      origen: (movimiento) => movimiento.origenMovimiento,
      presentacion: (movimiento) => movimiento.presentacionNombre,
      tipoCafe: (movimiento) => movimiento.tipoCafeNombre,
      cantidad: (movimiento) => movimiento.cantidadPaquetes,
      pesoNeto: (movimiento) => movimiento.pesoNetoKg,
      usuario: (movimiento) => movimiento.usuarioId,
      observacion: (movimiento) =>
        `${movimiento.observacion ?? ''} ${movimiento.referencia ?? ''}`.trim(),
    });

  const hasInactiveCatalogs = useMemo(
    () =>
      existencias.some(
        (existencia) =>
          !isCatalogoActivo(existencia.presentacionEstado) ||
          !isCatalogoActivo(existencia.tipoCafeEstado),
      ),
    [existencias],
  );

  if (!lote) return null;

  const puedeEditarMateriaPrimaAhora =
    lote.puedeEditarMateriaPrima === true && puedoEditarMateriaPrima(lote);
  const puedeEditarLoteAhora =
    lote.puedeEditarLote === true && puedoEditarLote(lote);
  const puedeEliminarLoteAhora = puedoEliminarLote(lote);
  const motivosNoEditarMateriaPrima = traducirMotivosNoEdicion(
    lote.motivosNoEditarMateriaPrima,
    ti,
  );
  const motivosNoEditarLote = traducirMotivosNoEdicion(
    lote.motivosNoEditarLote,
    ti,
  );
  const motivosNoEliminarLote = traducirMotivosNoElegibilidad(
    lote.motivosNoEliminarLote,
    ti,
  );

  return (
    <Dialog open={open} onClose={onClose} fullWidth maxWidth="lg">
      <DialogTitle>{ti('lotDetailTitle', { code: lote.codigoLote })}</DialogTitle>
      <DialogContent dividers>
        <Box sx={{ borderBottom: 1, borderColor: 'divider', mb: 2 }}>
          <Tabs
            value={activeTab}
            onChange={(_event, value: LoteCafeDetalleDialogTab) =>
              setActiveTab(value)
            }
            variant="scrollable"
            allowScrollButtonsMobile
            indicatorColor="primary"
            textColor="primary"
            aria-label={ti('lotDetailTitle', { code: lote.codigoLote })}
          >
            <Tab
              value="traceability"
              label={ti('traceabilityTitle')}
              icon={<TimelineIcon />}
              iconPosition="start"
            />
            <Tab
              value="existencias"
              label={ti('existenciasTitle')}
              icon={<Inventory2Icon />}
              iconPosition="start"
            />
            <Tab
              value="movimientos"
              label={ti('movimientosTitle')}
              icon={<SwapHorizIcon />}
              iconPosition="start"
            />
          </Tabs>
        </Box>

        {activeTab === 'traceability' ? (
          <Stack spacing={2}>
            {lote.estado === 3 ? (
              <Alert severity="error">{ti('lotBlockedWarning')}</Alert>
            ) : null}

            {lote.observacion ? (
              <Alert severity="info">{lote.observacion}</Alert>
            ) : null}

            {lote.trazabilidadCompleta === false ? (
              <Alert severity="warning">
                {ti('traceabilityIncompleteWarning')}
              </Alert>
            ) : null}

            <Card variant="outlined">
              <CardHeader
                title={ti('traceabilityTitle')}
                action={
                  <Stack
                    direction="row"
                    spacing={1}
                    alignItems="center"
                    useFlexGap
                    flexWrap="wrap"
                  >
                    {lote.esMezcla ? (
                      <Chip size="small" color="info" label={ti('mixLabel')} />
                    ) : null}
                    {lote.trazabilidadCompleta === false ? (
                      <Chip
                        size="small"
                        color="warning"
                        label={ti('traceabilityIncompleteChip')}
                      />
                    ) : null}
                    {lote.trazabilidadCompleta === false && canRegularize ? (
                      <Button
                        size="small"
                        variant="contained"
                        color="warning"
                        onClick={onRegularize}
                      >
                        {ti('regularizeTraceability')}
                      </Button>
                    ) : null}
                    {canEditMateriaPrima ? (
                      <LoteDetailAction
                        label={ti('editRawMaterialAction')}
                        onClick={onEditMateriaPrima}
                        disabled={!puedeEditarMateriaPrimaAhora}
                        reasons={
                          puedeEditarMateriaPrimaAhora
                            ? []
                            : motivosNoEditarMateriaPrima
                        }
                      />
                    ) : null}
                    {canEditLotes ? (
                      <LoteDetailAction
                        label={ti('editLoteAction')}
                        onClick={onEditLote}
                        disabled={!puedeEditarLoteAhora}
                        reasons={
                          puedeEditarLoteAhora ? [] : motivosNoEditarLote
                        }
                      />
                    ) : null}
                    {canDeleteLotes ? (
                      <LoteDetailAction
                        label={ti('deleteLoteAction')}
                        onClick={onDelete}
                        disabled={!puedeEliminarLoteAhora}
                        reasons={
                          puedeEliminarLoteAhora ? [] : motivosNoEliminarLote
                        }
                        color="error"
                      />
                    ) : null}
                  </Stack>
                }
              />
              <CardContent sx={{ pt: 0 }}>
                <Stack
                  direction={{ xs: 'column', sm: 'row' }}
                  spacing={3}
                  useFlexGap
                  flexWrap="wrap"
                  sx={{ mb: 2 }}
                >
                  <Box sx={{ minWidth: 140 }}>
                    <Typography variant="caption" color="text.secondary">
                      {ti('rawMaterialKg')}
                    </Typography>
                    <Typography variant="h6">
                      {lote.pesoMateriaPrimaKg != null
                        ? formatKg(locale, lote.pesoMateriaPrimaKg)
                        : '—'}
                    </Typography>
                  </Box>
                  <Box sx={{ minWidth: 140 }}>
                    <Typography variant="caption" color="text.secondary">
                      {ti('producedKg')}
                    </Typography>
                    <Typography variant="h6">
                      {lote.pesoProducidoKg != null
                        ? formatKg(locale, lote.pesoProducidoKg)
                        : '—'}
                    </Typography>
                  </Box>
                  <Box sx={{ minWidth: 140 }}>
                    <Typography variant="caption" color="text.secondary">
                      {ti('yieldPercentage')}
                    </Typography>
                    <Typography variant="h6">
                      {lote.rendimientoPorcentaje != null
                        ? `${new Intl.NumberFormat(locale, {
                            minimumFractionDigits: 0,
                            maximumFractionDigits: 2,
                          }).format(lote.rendimientoPorcentaje)} %`
                        : '—'}
                    </Typography>
                  </Box>
                  <Box sx={{ minWidth: 180 }}>
                    <Typography variant="caption" color="text.secondary">
                      {ti('variedadesLabel')}
                    </Typography>
                    <Typography variant="body2">
                      {(lote.variedades ?? [])
                        .map((variedad) => variedad.nombre)
                        .filter(Boolean)
                        .join(', ') || lote.variedadCafeNombre || '—'}
                    </Typography>
                  </Box>
                  <Box sx={{ minWidth: 180 }}>
                    <Typography variant="caption" color="text.secondary">
                      {ti('tiposCompraLabel')}
                    </Typography>
                    <Typography variant="body2">
                      {(lote.tiposCompra ?? [])
                        .map((tipo) => tipo.nombre)
                        .filter(Boolean)
                        .join(', ') || lote.tipoCompraCafeNombre || '—'}
                    </Typography>
                  </Box>
                </Stack>

                {lote.trazabilidadRegularizadaEn ? (
                  <Alert severity="info" sx={{ mb: 2 }}>
                    {ti('traceabilityRegularizedInfo', {
                      date: formatDateTime(locale, lote.trazabilidadRegularizadaEn),
                      user:
                        lote.regularizadoPorUsuarioId != null
                          ? ti('userNumber', {
                              id: lote.regularizadoPorUsuarioId,
                            })
                          : '—',
                    })}
                  </Alert>
                ) : null}

                {(lote.consumos ?? []).length === 0 ? (
                  <Alert severity="info">{ti('noConsumptions')}</Alert>
                ) : (
                  <TableContainer>
                    <Table size="small" sx={{ minWidth: 820 }}>
                      <TableHead>
                        <TableRow>
                          <SortableTableCell {...consumoSortProps('compra')}>
                            {ti('purchaseLabel')}
                          </SortableTableCell>
                          <SortableTableCell {...consumoSortProps('caficultor')}>
                            {tco('caficultor')}
                          </SortableTableCell>
                          <SortableTableCell {...consumoSortProps('variedad')}>
                            {ti('variedadLabel')}
                          </SortableTableCell>
                          <SortableTableCell {...consumoSortProps('tipoCompra')}>
                            {ti('tipoCompraLabel')}
                          </SortableTableCell>
                          <SortableTableCell
                            align="right"
                            {...consumoSortProps('consumidoKg')}
                          >
                            {ti('consumedKg')}
                          </SortableTableCell>
                          <SortableTableCell {...consumoSortProps('fecha')}>
                            {tf('date')}
                          </SortableTableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedConsumos.map((consumo) => (
                          <TableRow
                            key={consumo.movimientoInventarioCompraCafeId}
                            hover
                          >
                            <TableCell>#{consumo.numeroCompra}</TableCell>
                            <TableCell>
                              {consumo.caficultorNombreAplicado}
                            </TableCell>
                            <TableCell>
                              {consumo.variedadNombreAplicado ?? '—'}
                            </TableCell>
                            <TableCell>
                              {consumo.tipoCompraNombreAplicado}
                            </TableCell>
                            <TableCell align="right">
                              {formatKg(locale, consumo.pesoKg)}
                            </TableCell>
                            <TableCell>
                              {formatDateTime(locale, consumo.fechaMovimiento)}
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
        ) : null}

        {activeTab === 'existencias' ? (
          <Card variant="outlined">
            <CardHeader
              title={ti('existenciasTitle')}
              subheader={`${ti('existenciasCount', { count: existencias.length })} · ${[
                (lote.variedades ?? [])
                  .map((variedad) => variedad.nombre)
                  .join(', ') || lote.variedadCafeNombre,
                lote.tipoTuesteCafeNombre,
                (lote.tiposCompra ?? [])
                  .map((tipo) => tipo.nombre)
                  .join(', ') || lote.tipoCompraCafeNombre,
              ]
                .filter(Boolean)
                .join(' / ') || '—'}`}
              action={
                <Stack
                  direction="row"
                  spacing={1}
                  alignItems="center"
                  useFlexGap
                  flexWrap="wrap"
                >
                  <Chip
                    size="small"
                    color={estadoLoteColor(lote.estado)}
                    label={ti(estadoLoteKey(lote.estado))}
                  />
                  <Button
                    size="small"
                    variant="contained"
                    onClick={onRegisterMovement}
                    disabled={
                      !canCreateMovimientos ||
                      lote.estado === 3 ||
                      lote.trazabilidadCompleta === false
                    }
                  >
                    {ti('registerMovement')}
                  </Button>
                </Stack>
              }
            />
            <CardContent sx={{ pt: 0 }}>
              {!canViewExistencias ? (
                <Alert severity="info">{ti('noPermissionExistencias')}</Alert>
              ) : existenciasLoading ? (
                <Typography variant="body2" color="text.secondary">
                  {tc('loading')}
                </Typography>
              ) : existenciasError ? (
                <Alert severity="error">{existenciasError}</Alert>
              ) : existencias.length === 0 ? (
                <Alert severity="info">{ti('noExistencias')}</Alert>
              ) : (
                <Stack spacing={2}>
                  {hasInactiveCatalogs ? (
                    <Alert severity="warning">
                      {ti('inactiveCatalogWarning')}
                    </Alert>
                  ) : null}

                  <TableContainer>
                    <Table size="small" sx={{ minWidth: 780 }}>
                      <TableHead>
                        <TableRow>
                          <SortableTableCell
                            {...existenciaSortProps('presentacion')}
                          >
                            {tf('presentation')}
                          </SortableTableCell>
                          <SortableTableCell {...existenciaSortProps('tipoCafe')}>
                            {tf('coffeeType')}
                          </SortableTableCell>
                          <SortableTableCell
                            align="right"
                            {...existenciaSortProps('paquetes')}
                          >
                            {tf('packages')}
                          </SortableTableCell>
                          <SortableTableCell
                            align="right"
                            {...existenciaSortProps('pesoUnitario')}
                          >
                            {tf('unitWeight')}
                          </SortableTableCell>
                          <SortableTableCell
                            align="right"
                            {...existenciaSortProps('pesoNeto')}
                          >
                            {tf('netWeight')}
                          </SortableTableCell>
                          <SortableTableCell
                            {...existenciaSortProps('actualizadoEn')}
                          >
                            {tf('updatedAt')}
                          </SortableTableCell>
                        </TableRow>
                      </TableHead>
                      <TableBody>
                        {sortedExistencias.map((existencia) => (
                          <TableRow
                            key={existencia.loteCafeExistenciaId}
                            hover
                          >
                            <TableCell>
                              <Stack spacing={0.25}>
                                <Typography variant="body2">
                                  {existencia.presentacionNombre}
                                </Typography>
                                <Stack
                                  direction="row"
                                  spacing={1}
                                  alignItems="center"
                                >
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    {existencia.presentacionCodigo}
                                  </Typography>
                                  {!isCatalogoActivo(
                                    existencia.presentacionEstado,
                                  ) ? (
                                    <Chip
                                      size="small"
                                      color={
                                        existencia.presentacionEstado === 3
                                          ? 'error'
                                          : 'warning'
                                      }
                                      variant="outlined"
                                      label={ti(
                                        existencia.presentacionEstado === 3
                                          ? 'catalogDeleted'
                                          : 'catalogInactive',
                                      )}
                                    />
                                  ) : null}
                                </Stack>
                              </Stack>
                            </TableCell>
                            <TableCell>
                              <Stack spacing={0.25}>
                                <Typography variant="body2">
                                  {existencia.tipoCafeNombre}
                                </Typography>
                                <Stack
                                  direction="row"
                                  spacing={1}
                                  alignItems="center"
                                >
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                  >
                                    {existencia.tipoCafeCodigo}
                                  </Typography>
                                  {!isCatalogoActivo(
                                    existencia.tipoCafeEstado,
                                  ) ? (
                                    <Chip
                                      size="small"
                                      color={
                                        existencia.tipoCafeEstado === 3
                                          ? 'error'
                                          : 'warning'
                                      }
                                      variant="outlined"
                                      label={ti(
                                        existencia.tipoCafeEstado === 3
                                          ? 'catalogDeleted'
                                          : 'catalogInactive',
                                      )}
                                    />
                                  ) : null}
                                </Stack>
                              </Stack>
                            </TableCell>
                            <TableCell align="right">
                              {formatNumber(locale, existencia.cantidadPaquetes)}
                            </TableCell>
                            <TableCell align="right">
                              {formatGrams(locale, existencia.pesoUnitarioGramos)}
                            </TableCell>
                            <TableCell align="right">
                              {formatKg(locale, existencia.pesoNetoKg)}
                            </TableCell>
                            <TableCell>
                              {formatDateTime(locale, existencia.actualizadoEn)}
                            </TableCell>
                          </TableRow>
                        ))}
                      </TableBody>
                    </Table>
                  </TableContainer>
                </Stack>
              )}
            </CardContent>
          </Card>
        ) : null}

        {activeTab === 'movimientos' ? (
          <Card variant="outlined">
            <CardHeader
              title={ti('movimientosTitle')}
              subheader={ti('movementsCount', { count: movimientos.length })}
            />
            <CardContent sx={{ pt: 0 }}>
              {!canViewMovimientos ? (
                <Alert severity="info">{ti('noPermissionMovimientos')}</Alert>
              ) : movimientosLoading ? (
                <Typography variant="body2" color="text.secondary">
                  {tc('loading')}
                </Typography>
              ) : movimientosError ? (
                <Alert severity="error">{movimientosError}</Alert>
              ) : movimientos.length === 0 ? (
                <Alert severity="info">{ti('noMovimientos')}</Alert>
              ) : (
                <TableContainer>
                  <Table
                    size="small"
                    sx={{
                      minWidth: 920,
                      '& .MuiTableCell-root': {
                        py: 0.75,
                        px: 1,
                        verticalAlign: 'middle',
                      },
                      '& .MuiTableCell-root:first-of-type': { pl: 2 },
                      '& .MuiTableCell-root:last-of-type': { pr: 2 },
                      '& .MuiTableCell-head': { py: 1 },
                    }}
                  >
                    <TableHead>
                      <TableRow>
                        <SortableTableCell
                          {...movimientoSortProps('fecha')}
                          sx={{ width: '1%' }}
                        >
                          {tf('date')}
                        </SortableTableCell>
                        <SortableTableCell
                          {...movimientoSortProps('tipo')}
                          sx={{ width: '1%' }}
                        >
                          {tf('movementType')}
                        </SortableTableCell>
                        <SortableTableCell
                          {...movimientoSortProps('origen')}
                          sx={{ width: '1%' }}
                        >
                          {ti('movementOriginLabel')}
                        </SortableTableCell>
                        <SortableTableCell
                          {...movimientoSortProps('presentacion')}
                          sx={{ width: '1%' }}
                        >
                          {tf('presentation')}
                        </SortableTableCell>
                        <SortableTableCell
                          {...movimientoSortProps('tipoCafe')}
                          sx={{ width: '1%' }}
                        >
                          {tf('coffeeType')}
                        </SortableTableCell>
                        <SortableTableCell
                          align="right"
                          {...movimientoSortProps('cantidad')}
                          sx={{ width: '1%' }}
                        >
                          {tf('quantity')}
                        </SortableTableCell>
                        <SortableTableCell
                          align="right"
                          {...movimientoSortProps('pesoNeto')}
                          sx={{ width: '1%' }}
                        >
                          {tf('netWeight')}
                        </SortableTableCell>
                        <SortableTableCell
                          {...movimientoSortProps('usuario')}
                          sx={{ width: '1%' }}
                        >
                          {tf('user')}
                        </SortableTableCell>
                        <SortableTableCell
                          {...movimientoSortProps('observacion')}
                        >
                          {tf('observation')}
                        </SortableTableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {sortedMovimientos.map((movimiento) => (
                        <TableRow
                          key={movimiento.movimientoLoteCafeId}
                          hover
                        >
                          <TableCell>
                            {formatDateTime(locale, movimiento.fechaMovimiento)}
                          </TableCell>
                          <TableCell>
                            <Chip
                              size="small"
                              color={tipoMovimientoColor(movimiento.tipoMovimiento)}
                              label={ti(tipoMovimientoKey(movimiento.tipoMovimiento))}
                              sx={{ height: 22 }}
                            />
                          </TableCell>
                          <TableCell>
                            <Chip
                              size="small"
                              variant="outlined"
                              color={origenMovimientoColor(
                                movimiento.origenMovimiento,
                              )}
                              label={ti(
                                origenMovimientoKey(movimiento.origenMovimiento),
                              )}
                              sx={{ height: 22 }}
                            />
                          </TableCell>
                          <TableCell>
                            <Stack spacing={0.25}>
                              <Typography variant="body2">
                                {movimiento.presentacionNombre}
                              </Typography>
                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {movimiento.presentacionCodigo}
                              </Typography>
                            </Stack>
                          </TableCell>
                          <TableCell>
                            <Stack spacing={0.25}>
                              <Typography variant="body2">
                                {movimiento.tipoCafeNombre}
                              </Typography>
                              <Typography
                                variant="caption"
                                color="text.secondary"
                              >
                                {movimiento.tipoCafeCodigo}
                              </Typography>
                            </Stack>
                          </TableCell>
                          <TableCell align="right">
                            {formatNumber(locale, movimiento.cantidadPaquetes)}
                          </TableCell>
                          <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                            {formatKg(locale, movimiento.pesoNetoKg)}
                          </TableCell>
                          <TableCell sx={{ whiteSpace: 'nowrap' }}>
                            {movimiento.usuarioId
                              ? ti('userNumber', { id: movimiento.usuarioId })
                              : '—'}
                          </TableCell>
                          <TableCell>
                            <Stack spacing={0.25}>
                              <Typography variant="body2">
                                {movimiento.observacion || '—'}
                              </Typography>
                              {movimiento.referencia ? (
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                >
                                  {tf('reference')}: {movimiento.referencia}
                                </Typography>
                              ) : null}
                            </Stack>
                          </TableCell>
                        </TableRow>
                      ))}
                    </TableBody>
                  </Table>
                </TableContainer>
              )}
            </CardContent>
          </Card>
        ) : null}
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>{tc('close')}</Button>
      </DialogActions>
    </Dialog>
  );
}
