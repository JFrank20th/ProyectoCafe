'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';

import Link from 'next/link';
import { useParams } from 'next/navigation';

import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import RefreshIcon from '@mui/icons-material/Refresh';
import Accordion from '@mui/material/Accordion';
import AccordionDetails from '@mui/material/AccordionDetails';
import AccordionSummary from '@mui/material/AccordionSummary';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Typography from '@mui/material/Typography';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { AlertasLote } from '@/components/costos/alertas-lote';
import { CostoLoteDialog } from '@/components/costos/dialogo-costo-lote';
import { ResumenCostosLote } from '@/components/costos/resumen-costos-lote';
import { TablaCostosLote } from '@/components/costos/tabla-costos-lote';
import { TablaDistribucionPresentacion } from '@/components/costos/tabla-distribucion-presentacion';
import { TablaVentasLote } from '@/components/costos/tabla-ventas-lote';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import {
  anularCostoLote,
  getConceptosSugeridos,
  getCosteoLote,
  getLoteCostos,
  getRentabilidadLote,
} from '@/lib/costos/api';
import {
  formatCop,
  formatCostDate,
  formatKg,
  formatNumber,
  formatPercent,
} from '@/lib/costos/format';
import {
  calcularResumenCostos,
  construirDistribucionPresentaciones,
  construirFilasCostos,
  estadoCosteoColor,
  estadoCosteoKey,
  nombreConceptoRegistro,
  type CostoLoteRegistro,
  type CosteoLote,
  type CostosLoteLedger,
  type RentabilidadLote,
} from '@/lib/costos/lote';
import {
  estadoLoteColor,
  estadoLoteKey,
  type LoteCafeDetalle,
} from '@/lib/inventario/cafe';
import { COSTOS_ROUTE } from '@/lib/routes';

type LoadErrorKey = 'lote' | 'costos' | 'rentabilidad';

export default function CostosLotePage() {
  const params = useParams<{ id: string }>();
  const nav = useTranslations('navigation');
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const ti = useTranslations('inventory');
  const locale = useLocale();
  const { has } = useAuth();

  const loteId = Number(params.id);

  const canViewLotes = has('Costos.Lotes', 'Ver');
  const canViewRentabilidad = has('Costos.Rentabilidad', 'Ver');
  const canCreate = has('Costos.Lotes', 'Crear');
  const canEdit = has('Costos.Lotes', 'Editar');
  const canAnnull = has('Costos.Lotes', 'Eliminar');
  const canViewInventory = has('Inventario.Lotes', 'Ver');

  const [lote, setLote] = useState<LoteCafeDetalle | null>(null);
  const [ledger, setLedger] = useState<CostosLoteLedger | null>(null);
  const [costeo, setCosteo] = useState<CosteoLote | null>(null);
  const [rentabilidad, setRentabilidad] = useState<RentabilidadLote | null>(null);
  const [sugerencias, setSugerencias] = useState<string[]>([]);

  const [loading, setLoading] = useState(true);
  const [errors, setErrors] = useState<Partial<Record<LoadErrorKey, string>>>({});
  const [success, setSuccess] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);

  const [costoDialogOpen, setCostoDialogOpen] = useState(false);
  const [editingCosto, setEditingCosto] = useState<CostoLoteRegistro | null>(null);

  const load = useCallback(async () => {
    if (!Number.isInteger(loteId) || loteId <= 0) {
      setLoading(false);
      setErrors({ lote: t('invalidLotId') });
      return;
    }

    setLoading(true);
    const nextErrors: Partial<Record<LoadErrorKey, string>> = {};

    if (canViewInventory) {
      try {
        setLote(await apiFetch<LoteCafeDetalle>(`/api/v1/inventario/lotes/${loteId}`));
      } catch (error) {
        nextErrors.lote = error instanceof Error ? error.message : t('errorLoadingLote');
      }
    } else {
      setLote(null);
    }

    if (canViewLotes) {
      try {
        const [costosLote, costeoLote] = await Promise.all([
          getLoteCostos(loteId),
          getCosteoLote(loteId),
        ]);
        setLedger(costosLote);
        setCosteo(costeoLote);
      } catch (error) {
        nextErrors.costos = error instanceof Error ? error.message : t('errorLoadingCostos');
      }

      try {
        setSugerencias(await getConceptosSugeridos());
      } catch {
        setSugerencias([]);
      }
    } else {
      setLedger(null);
      setCosteo(null);
      setSugerencias([]);
    }

    if (canViewRentabilidad) {
      try {
        setRentabilidad(await getRentabilidadLote(loteId));
      } catch (error) {
        nextErrors.rentabilidad =
          error instanceof Error ? error.message : t('errorLoadingRentabilidad');
      }
    } else {
      setRentabilidad(null);
    }

    setErrors(nextErrors);
    setLoading(false);
  }, [
    canViewInventory,
    canViewLotes,
    canViewRentabilidad,
    loteId,
    t,
  ]);

  useEffect(() => {
    void load();
  }, [load, refreshToken]);

  const esLoteHistorico =
    costeo?.esLoteHistorico ?? rentabilidad?.esLoteHistorico ?? false;
  const loteTieneVentas =
    ledger?.loteTieneVentas ?? (rentabilidad?.lineasVenta ?? 0) > 0;
  const estadoCosteo = costeo?.estadoCosteo ?? rentabilidad?.estadoCosteo ?? 1;
  const codigoLote =
    lote?.codigoLote ?? costeo?.codigoLote ?? rentabilidad?.codigoLote ?? ledger?.codigoLote;
  const fechaProduccion =
    lote?.fechaProduccion ??
    costeo?.fechaProduccion ??
    rentabilidad?.fechaProduccion ??
    ledger?.fechaProduccion ??
    '';
  const estadoLote = lote?.estado ?? costeo?.estadoLote ?? rentabilidad?.estadoLote ?? 1;

  const resumen = useMemo(() => calcularResumenCostos(costeo, ledger), [costeo, ledger]);
  const filasCostos = useMemo(() => construirFilasCostos(costeo, ledger), [costeo, ledger]);
  const distribucion = useMemo(
    () => construirDistribucionPresentaciones(costeo, rentabilidad),
    [costeo, rentabilidad],
  );
  const ajustes = useMemo(
    () =>
      (ledger?.costos ?? []).filter(
        (costo) => costo.tipoCosteo === 3 || costo.claseCostoLote === 3,
      ),
    [ledger],
  );

  const { sortedRows: sortedAjustes, sortProps: ajusteSortProps } = useTableSort(
    ajustes,
    {
      fecha: (ajuste) => ajuste.fechaCosto,
      concepto: (ajuste) => nombreConceptoRegistro(ajuste),
      monto: (ajuste) => ajuste.monto,
      motivo: (ajuste) => ajuste.observacion,
      usuario: (ajuste) => ajuste.usuarioId,
      estado: (ajuste) => ajuste.estadoCosto,
    },
  );

  const kgMateriaPrima = costeo?.kgMateriaPrima ?? lote?.pesoMateriaPrimaKg ?? null;
  const kgProducidos =
    costeo?.kgProducidos ?? lote?.pesoProducidoKg ?? rentabilidad?.kgProducidos ?? null;
  const rendimiento =
    costeo?.rendimientoPorcentaje ?? lote?.rendimientoPorcentaje ?? null;
  const merma = costeo?.kgMerma ?? null;
  const costoTotal = costeo?.costoTotal ?? rentabilidad?.costoProduccionLote ?? null;
  const costoPorKg = costeo?.costoPorKg ?? rentabilidad?.costoPorKg ?? null;
  const costoUnitarioPromedio = costeo?.costoUnitarioPromedio ?? null;

  const canRegister = canCreate && !esLoteHistorico;
  const mostrarMargen = canViewRentabilidad && !esLoteHistorico;

  const variedadTexto = useMemo(() => {
    if (!lote) return '-';
    const nombres = (lote.variedades ?? [])
      .map((variedad) => variedad.nombre)
      .filter(Boolean)
      .join(', ');
    const base = nombres || lote.variedadCafeNombre || '-';
    return lote.esMezcla ? `${t('mixLabel')}: ${base}` : base;
  }, [lote, t]);

  function refresh(successMessage?: string) {
    if (successMessage) setSuccess(successMessage);
    setRefreshToken((value) => value + 1);
  }

  function openCreate() {
    setEditingCosto(null);
    setCostoDialogOpen(true);
  }

  function openEdit(costo: CostoLoteRegistro) {
    setEditingCosto(costo);
    setCostoDialogOpen(true);
  }

  async function onAnnull(costo: CostoLoteRegistro) {
    if (!canAnnull) return;
    const concepto = nombreConceptoRegistro(costo);
    if (
      !window.confirm(
        t('annulCostMessage', {
          concept: concepto,
          amount: formatCop(locale, costo.monto),
        }),
      )
    ) {
      return;
    }

    try {
      await anularCostoLote(loteId, costo.costoLoteId);
      setSuccess(t('costAnnulled', { concept: concepto }));
      setRefreshToken((value) => value + 1);
    } catch (error) {
      setErrors((current) => ({
        ...current,
        costos: error instanceof Error ? error.message : t('errorAnnullingCosto'),
      }));
    }
  }

  if (!canViewLotes && !canViewRentabilidad) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('costos')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {t('noPermission')}
        </Typography>
      </Stack>
    );
  }

  return (
    <Stack spacing={2}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        alignItems={{ xs: 'flex-start', sm: 'center' }}
        justifyContent="space-between"
        spacing={2}
      >
        <Box>
          <Typography variant="h4">
            {nav('costos')} · {t('loteSheetTitle')}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            {codigoLote ?? `#${params.id}`}
          </Typography>
        </Box>
        <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
          <Button
            component={Link}
            href={COSTOS_ROUTE}
            variant="outlined"
            size="small"
          >
            {t('backToCostos')}
          </Button>
          <Button
            variant="outlined"
            size="small"
            startIcon={<RefreshIcon />}
            onClick={() => refresh()}
            disabled={loading}
          >
            {t('refreshView')}
          </Button>
          {canRegister ? (
            <Button variant="contained" size="small" onClick={openCreate}>
              {t(loteTieneVentas ? 'registerPostSaleExpense' : 'registerCost')}
            </Button>
          ) : null}
        </Stack>
      </Stack>

      {success ? (
        <Alert severity="success" onClose={() => setSuccess(null)}>
          {success}
        </Alert>
      ) : null}

      {Object.entries(errors).map(([key, message]) =>
        message ? (
          <Alert severity="error" key={key}>
            {message}
          </Alert>
        ) : null,
      )}

      {loteTieneVentas ? (
        <Alert severity="info" sx={{ py: 0.5, '& .MuiAlert-message': { py: 0 } }}>
          {t('salesAdjustmentsNotice')}
        </Alert>
      ) : null}

      <Card variant="outlined">
        <CardHeader
          title={codigoLote ?? `#${params.id}`}
          subheader={
            fechaProduccion
              ? `${tf('productionDate')}: ${formatCostDate(locale, fechaProduccion)}`
              : undefined
          }
          action={
            <Chip
              size="small"
              color={estadoLoteColor(estadoLote)}
              label={ti(estadoLoteKey(estadoLote))}
            />
          }
        />
        <CardContent sx={{ pt: 0 }}>
          <Stack spacing={2}>
            <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
              <Chip
                size="small"
                color={estadoCosteoColor(estadoCosteo)}
                label={`${t('costingState')}: ${t(estadoCosteoKey(estadoCosteo))}`}
              />
              {esLoteHistorico ? (
                <Chip size="small" color="warning" label={t('historicalChip')} />
              ) : null}
              {loteTieneVentas ? (
                <Chip size="small" color="info" label={t('salesStartedChip')} />
              ) : null}
            </Stack>

            <Box
              sx={{
                display: 'grid',
                gap: 2,
                gridTemplateColumns: {
                  xs: 'repeat(2, minmax(0, 1fr))',
                  sm: 'repeat(3, minmax(0, 1fr))',
                  lg: 'repeat(6, minmax(0, 1fr))',
                },
              }}
            >
              <HeaderStat
                label={t('totalCost')}
                value={
                  esLoteHistorico || costoTotal == null
                    ? '—'
                    : formatCop(locale, costoTotal)
                }
              />
              <HeaderStat
                label={t('costPerKg')}
                value={
                  esLoteHistorico || costoPorKg == null
                    ? '—'
                    : formatCop(locale, costoPorKg)
                }
              />
              <HeaderStat
                label={t('netProfit')}
                value={
                  esLoteHistorico || rentabilidad?.utilidadNeta == null
                    ? '—'
                    : formatCop(locale, rentabilidad.utilidadNeta)
                }
              />
              <HeaderStat
                label={t('netMargin')}
                value={
                  esLoteHistorico || rentabilidad?.margenNeto == null
                    ? '—'
                    : formatPercent(locale, rentabilidad.margenNeto)
                }
              />
              <HeaderStat
                label={t('giftedUnits')}
                value={
                  rentabilidad
                    ? formatNumber(locale, rentabilidad.unidadesObsequiadas ?? 0)
                    : '—'
                }
              />
              <HeaderStat
                label={t('giftListValue')}
                value={
                  rentabilidad
                    ? formatCop(locale, rentabilidad.valorListaObsequiado ?? 0, 0)
                    : '—'
                }
              />
            </Box>

            <Accordion
              defaultExpanded={false}
              disableGutters
              variant="outlined"
              sx={{ '&:before': { display: 'none' } }}
            >
              <AccordionSummary
                expandIcon={<ExpandMoreIcon />}
                aria-controls="mas-indicadores-content"
                id="mas-indicadores-header"
              >
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  {t('moreIndicatorsTitle')}
                </Typography>
              </AccordionSummary>
              <AccordionDetails>
                <Box
                  sx={{
                    display: 'grid',
                    gap: 2,
                    gridTemplateColumns: {
                      xs: 'repeat(2, minmax(0, 1fr))',
                      md: 'repeat(4, minmax(0, 1fr))',
                    },
                  }}
                >
                  <HeaderStat label={t('variety')} value={variedadTexto} />
                  <HeaderStat
                    label={t('kgMateriaPrima')}
                    value={kgMateriaPrima == null ? '-' : formatKg(locale, kgMateriaPrima)}
                  />
                  <HeaderStat
                    label={t('kgProducidos')}
                    value={kgProducidos == null ? '-' : formatKg(locale, kgProducidos)}
                  />
                  <HeaderStat
                    label={t('performance')}
                    value={rendimiento == null ? '-' : formatPercent(locale, rendimiento)}
                  />
                  <HeaderStat
                    label={t('waste')}
                    value={merma == null ? '-' : formatKg(locale, merma)}
                  />
                  <HeaderStat
                    label={t('averageUnitCost')}
                    value={
                      costoUnitarioPromedio == null
                        ? '-'
                        : formatCop(locale, costoUnitarioPromedio)
                    }
                  />
                  {rentabilidad ? (
                    <HeaderStat
                      label={t('revenue')}
                      value={formatCop(locale, rentabilidad.ingresos)}
                    />
                  ) : null}
                </Box>
              </AccordionDetails>
            </Accordion>
          </Stack>
        </CardContent>
      </Card>

      <AlertasLote
        advertencias={[
          ...(costeo?.advertencias ?? []),
          ...(rentabilidad?.advertencias ?? []),
        ]}
        lineasVenta={rentabilidad?.lineasVenta ?? 0}
        lineasConCosto={rentabilidad?.lineasConCosto ?? 0}
      />

      {!canViewLotes ? (
        <Alert severity="info">{t('noPermissionLotes')}</Alert>
      ) : null}

      {!canViewRentabilidad ? (
        <Alert severity="info">{t('rentabilidadPermissionMissing')}</Alert>
      ) : null}

      {canViewLotes && !esLoteHistorico && filasCostos.length === 0 ? (
        <Alert
          severity="info"
          action={
            canRegister ? (
              <Button color="inherit" size="small" onClick={openCreate}>
                {t(loteTieneVentas ? 'registerPostSaleExpense' : 'registerCost')}
              </Button>
            ) : undefined
          }
        >
          {t('noCosts')}
        </Alert>
      ) : null}

      {canViewLotes ? (
        <>
          <TablaCostosLote
            filas={filasCostos}
            esLoteHistorico={esLoteHistorico}
            loteTieneVentas={loteTieneVentas}
            canEdit={canEdit && !esLoteHistorico}
            canAnnull={canAnnull && !esLoteHistorico}
            costoTotal={costoTotal}
            onEdit={openEdit}
            onAnnull={(costo) => void onAnnull(costo)}
          />
          <ResumenCostosLote resumen={resumen} />
        </>
      ) : null}

      {canViewLotes || canViewRentabilidad ? (
        <>
          {costeo ? (
            <TablaDistribucionPresentacion
              filas={distribucion}
              mostrarMargen={mostrarMargen}
            />
          ) : canViewRentabilidad ? (
            <Alert severity="info">{t('noPermissionLotes')}</Alert>
          ) : null}

          {canViewRentabilidad ? (
            <TablaVentasLote
              ventas={rentabilidad?.ventas ?? []}
              mostrarMargen={mostrarMargen}
            />
          ) : null}
        </>
      ) : null}

      {canViewLotes ? (
        <Accordion
          defaultExpanded={false}
          disableGutters
          variant="outlined"
          sx={{ '&:before': { display: 'none' } }}
        >
          <AccordionSummary
            expandIcon={<ExpandMoreIcon />}
            aria-controls="ajustes-registrados-content"
            id="ajustes-registrados-header"
          >
            <Stack spacing={0.25}>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                {t('adjustmentsTitle')}
              </Typography>
              <Typography variant="body2" color="text.secondary">
                {t('adjustmentsSubtitle')}
              </Typography>
            </Stack>
          </AccordionSummary>
          <AccordionDetails>
            {ajustes.length === 0 ? (
              <Alert severity="info">{t('noAdjustments')}</Alert>
            ) : (
              <TableContainer>
                <Table size="small" sx={{ minWidth: 760 }}>
                  <TableHead>
                    <TableRow>
                      <SortableTableCell {...ajusteSortProps('fecha')}>{tf('date')}</SortableTableCell>
                      <SortableTableCell {...ajusteSortProps('concepto')}>{t('costConcept')}</SortableTableCell>
                      <SortableTableCell align="right" {...ajusteSortProps('monto')}>{t('adjustmentAmount')}</SortableTableCell>
                      <SortableTableCell {...ajusteSortProps('motivo')}>{t('adjustmentMotive')}</SortableTableCell>
                      <SortableTableCell {...ajusteSortProps('usuario')}>{t('adjustmentUser')}</SortableTableCell>
                      <SortableTableCell {...ajusteSortProps('estado')}>{tf('status')}</SortableTableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {sortedAjustes.map((ajuste) => (
                      <TableRow key={ajuste.costoLoteId} hover>
                        <TableCell>{formatCostDate(locale, ajuste.fechaCosto)}</TableCell>
                        <TableCell>{nombreConceptoRegistro(ajuste)}</TableCell>
                        <TableCell align="right">
                          {formatCop(locale, ajuste.monto)}
                        </TableCell>
                        <TableCell>{ajuste.observacion || '-'}</TableCell>
                        <TableCell>
                          {ajuste.usuarioId == null ? '-' : `#${ajuste.usuarioId}`}
                        </TableCell>
                        <TableCell>
                          <Chip
                            size="small"
                            color={ajuste.estadoCosto === 1 ? 'success' : 'default'}
                            label={
                              ajuste.estadoCosto === 1
                                ? t('rowStateActive')
                                : t('rowStateAnnulled')
                            }
                          />
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </AccordionDetails>
        </Accordion>
      ) : null}

      {!loading && canViewLotes ? (
        <Box>
          <Typography variant="body2" color="text.secondary">
            {t('sheetFootNote', { id: loteId })}
          </Typography>
        </Box>
      ) : null}

      <CostoLoteDialog
        open={costoDialogOpen}
        loteId={loteId}
        sugerencias={sugerencias}
        editing={editingCosto}
        postSale={loteTieneVentas}
        onClose={() => setCostoDialogOpen(false)}
        onSaved={() => {
          setSuccess(
            editingCosto
              ? t('costUpdated', { concept: nombreConceptoRegistro(editingCosto) })
              : t('costSaved'),
          );
          setEditingCosto(null);
          setRefreshToken((value) => value + 1);
        }}
      />
    </Stack>
  );
}

function HeaderStat({ label, value }: { label: string; value: string }) {
  return (
    <Box>
      <Typography variant="caption" color="text.secondary">
        {label}
      </Typography>
      <Typography variant="body2" sx={{ fontWeight: 600 }}>
        {value}
      </Typography>
    </Box>
  );
}
