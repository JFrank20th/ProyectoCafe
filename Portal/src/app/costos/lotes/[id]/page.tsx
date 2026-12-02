'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';

import Link from 'next/link';
import { useParams } from 'next/navigation';

import RefreshIcon from '@mui/icons-material/Refresh';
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

import { AlertasLote } from '@/components/costos/alertas-lote';
import { AjusteCostoDialog } from '@/components/costos/dialogo-ajuste-costo';
import { CostoLoteDialog } from '@/components/costos/dialogo-costo-lote';
import { PanelEstimadoReal } from '@/components/costos/panel-estimado-real';
import { ResumenCostosLote } from '@/components/costos/resumen-costos-lote';
import { TablaCostosLote } from '@/components/costos/tabla-costos-lote';
import { TablaDistribucionPresentacion } from '@/components/costos/tabla-distribucion-presentacion';
import { TablaVentasLote } from '@/components/costos/tabla-ventas-lote';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { useAuth } from '@/lib/auth/AuthProvider';
import {
  anularCostoLote,
  getConceptos,
  getCosteoLote,
  getLoteCostos,
  getParametros,
  getRentabilidadLote,
  getTarifas,
} from '@/lib/costos/api';
import {
  formatCop,
  formatCostDate,
  formatKg,
  formatPercent,
} from '@/lib/costos/format';
import {
  agruparEstimadoReal,
  calcularResumenCostos,
  conceptosSinTarifa,
  construirDistribucionPresentaciones,
  construirFilasCostos,
  estadoCosteoColor,
  estadoCosteoKey,
  type CostoLoteRegistro,
  type CosteoLote,
  type CostosLoteLedger,
  type RentabilidadLote,
} from '@/lib/costos/lote';
import type {
  ConceptoCosto,
  ParametroCosteo,
  TarifaConcepto,
} from '@/lib/costos/types';
import {
  estadoLoteColor,
  estadoLoteKey,
  type LoteCafeDetalle,
  type PresentacionCafe,
  type TipoCafe,
} from '@/lib/inventario/cafe';
import { COSTOS_ROUTE } from '@/lib/routes';

type LoadErrorKey = 'lote' | 'costos' | 'rentabilidad' | 'conceptos' | 'parametros';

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
  const canViewConceptos = has('Costos.Conceptos', 'Ver');
  const canViewInventory = has('Inventario.Lotes', 'Ver');
  const canViewPresentaciones = has('Inventario.Presentaciones', 'Ver');
  const canViewTiposCafe = has('Inventario.TiposCafe', 'Ver');

  const [lote, setLote] = useState<LoteCafeDetalle | null>(null);
  const [ledger, setLedger] = useState<CostosLoteLedger | null>(null);
  const [costeo, setCosteo] = useState<CosteoLote | null>(null);
  const [rentabilidad, setRentabilidad] = useState<RentabilidadLote | null>(null);
  const [conceptos, setConceptos] = useState<ConceptoCosto[]>([]);
  const [tarifas, setTarifas] = useState<TarifaConcepto[]>([]);
  const [parametros, setParametros] = useState<ParametroCosteo | null>(null);
  const [presentaciones, setPresentaciones] = useState<PresentacionCafe[]>([]);
  const [tiposCafe, setTiposCafe] = useState<TipoCafe[]>([]);

  const [loading, setLoading] = useState(true);
  const [errors, setErrors] = useState<Partial<Record<LoadErrorKey, string>>>({});
  const [success, setSuccess] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);

  const [costoDialogOpen, setCostoDialogOpen] = useState(false);
  const [editingCosto, setEditingCosto] = useState<CostoLoteRegistro | null>(null);
  const [initialTipoCosteo, setInitialTipoCosteo] = useState<1 | 2>(1);
  const [ajusteOpen, setAjusteOpen] = useState(false);
  const [ajusteCosto, setAjusteCosto] = useState<CostoLoteRegistro | null>(null);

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
    } else {
      setLedger(null);
      setCosteo(null);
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

    if (canViewConceptos) {
      try {
        const [conceptList, parametrosLote] = await Promise.all([
          getConceptos(),
          getParametros().catch(() => null),
        ]);
        setConceptos(conceptList);
        setParametros(parametrosLote);

        const active = conceptList.filter((item) => item.estado === 1);
        const tarifaGroups = await Promise.all(
          active.map(async (concepto) => {
            try {
              return await getTarifas(concepto.conceptoCostoId);
            } catch {
              return [] as TarifaConcepto[];
            }
          }),
        );
        setTarifas(tarifaGroups.flat());
      } catch (error) {
        nextErrors.conceptos = error instanceof Error ? error.message : t('errorLoadingTarifas');
      }
    } else {
      setConceptos([]);
      setTarifas([]);
      setParametros(null);
    }

    if (canViewPresentaciones) {
      try {
        setPresentaciones(
          await apiFetch<PresentacionCafe[]>('/api/v1/inventario/presentaciones'),
        );
      } catch {
        setPresentaciones([]);
      }
    } else {
      setPresentaciones([]);
    }

    if (canViewTiposCafe) {
      try {
        setTiposCafe(await apiFetch<TipoCafe[]>('/api/v1/inventario/tipos-cafe'));
      } catch {
        setTiposCafe([]);
      }
    } else {
      setTiposCafe([]);
    }

    setErrors(nextErrors);
    setLoading(false);
  }, [
    canViewConceptos,
    canViewInventory,
    canViewLotes,
    canViewPresentaciones,
    canViewRentabilidad,
    canViewTiposCafe,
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

  const resumen = useMemo(() => calcularResumenCostos(costeo), [costeo]);
  const filasCostos = useMemo(
    () => construirFilasCostos(costeo, ledger, conceptos),
    [conceptos, costeo, ledger],
  );
  const distribucion = useMemo(
    () => construirDistribucionPresentaciones(costeo, rentabilidad),
    [costeo, rentabilidad],
  );
  const estimadoReal = useMemo(
    () => agruparEstimadoReal(costeo, parametros?.umbralVariacionPorcentaje ?? 10),
    [costeo, parametros?.umbralVariacionPorcentaje],
  );
  const faltanTarifas = useMemo(
    () => conceptosSinTarifa(conceptos, tarifas, fechaProduccion.slice(0, 10)),
    [conceptos, fechaProduccion, tarifas],
  );
  const ajustes = useMemo(
    () => (ledger?.costos ?? []).filter((costo) => costo.tipoCosteo === 3),
    [ledger],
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

  const canRegister =
    canCreate && canViewConceptos && !esLoteHistorico && !loteTieneVentas;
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
    setInitialTipoCosteo(1);
    setCostoDialogOpen(true);
  }

  function openEdit(costo: CostoLoteRegistro) {
    setEditingCosto(costo);
    setInitialTipoCosteo(costo.tipoCosteo === 2 ? 2 : 1);
    setCostoDialogOpen(true);
  }

  function openAdjust(costo: CostoLoteRegistro) {
    setAjusteCosto(costo);
    setAjusteOpen(true);
  }

  async function onAnnull(costo: CostoLoteRegistro) {
    if (!canAnnull) return;
    if (
      !window.confirm(
        t('annulCostMessage', {
          concept: costo.conceptoNombreAplicado,
          amount: formatCop(locale, costo.monto),
        }),
      )
    ) {
      return;
    }

    try {
      await anularCostoLote(loteId, costo.costoLoteId);
      setSuccess(t('costAnnulled', { concept: costo.conceptoNombreAplicado }));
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
              {t('registerCost')}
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
                label={t(estadoCosteoKey(estadoCosteo))}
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
                  md: 'repeat(4, minmax(0, 1fr))',
                },
              }}
            >
              <HeaderStat label={t('variety')} value={variedadTexto} />
              <HeaderStat
                label={t('lotState')}
                value={ti(estadoLoteKey(estadoLote))}
              />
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
                label={t('costingState')}
                value={t(estadoCosteoKey(estadoCosteo))}
              />
              <HeaderStat
                label={t('totalCost')}
                value={costoTotal == null ? '-' : formatCop(locale, costoTotal)}
              />
              <HeaderStat
                label={t('costPerKg')}
                value={costoPorKg == null ? '-' : formatCop(locale, costoPorKg)}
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
                <>
                  <HeaderStat
                    label={t('revenue')}
                    value={formatCop(locale, rentabilidad.ingresos)}
                  />
                  <HeaderStat
                    label={t('netProfit')}
                    value={formatCop(locale, rentabilidad.utilidadNeta)}
                  />
                  <HeaderStat
                    label={t('netMargin')}
                    value={
                      esLoteHistorico
                        ? '—'
                        : formatPercent(locale, rentabilidad.margenNeto)
                    }
                  />
                </>
              ) : null}
            </Box>
          </Stack>
        </CardContent>
      </Card>

      <AlertasLote
        esLoteHistorico={esLoteHistorico}
        estadoCosteo={estadoCosteo}
        advertencias={[
          ...(costeo?.advertencias ?? []),
          ...(rentabilidad?.advertencias ?? []),
        ]}
        conceptosSinTarifa={faltanTarifas}
        loteTieneVentas={loteTieneVentas}
        lineasVenta={rentabilidad?.lineasVenta ?? 0}
        lineasConCosto={rentabilidad?.lineasConCosto ?? 0}
        margenNeto={rentabilidad?.margenNeto ?? null}
        margenObjetivo={parametros?.margenObjetivoPorcentaje ?? null}
        locale={locale}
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
                {t('registerCost')}
              </Button>
            ) : undefined
          }
        >
          {t('noCosts')}
        </Alert>
      ) : null}

      {canViewLotes ? (
        <>
          <ResumenCostosLote resumen={resumen} />

          <TablaCostosLote
            filas={filasCostos}
            esLoteHistorico={esLoteHistorico}
            loteTieneVentas={loteTieneVentas}
            canEdit={canEdit && !esLoteHistorico}
            canAnnull={canAnnull && !esLoteHistorico}
            canAdjust={canCreate && !esLoteHistorico}
            onEdit={openEdit}
            onAnnull={(costo) => void onAnnull(costo)}
            onAdjust={openAdjust}
          />

          <PanelEstimadoReal
            resumen={estimadoReal}
            umbralPorcentaje={parametros?.umbralVariacionPorcentaje ?? 10}
          />
        </>
      ) : null}

      {canViewRentabilidad ? (
        <>
          {costeo ? (
            <TablaDistribucionPresentacion
              filas={distribucion}
              mostrarMargen={mostrarMargen}
            />
          ) : (
            <Alert severity="info">{t('noPermissionLotes')}</Alert>
          )}

          <TablaVentasLote ventas={rentabilidad?.ventas ?? []} mostrarMargen={mostrarMargen} />
        </>
      ) : null}

      {canViewLotes ? (
        <Card variant="outlined">
          <CardHeader
            title={t('adjustmentsTitle')}
            subheader={t('adjustmentsSubtitle')}
          />
          <CardContent sx={{ pt: 0 }}>
            {ajustes.length === 0 ? (
              <Alert severity="info">{t('noAdjustments')}</Alert>
            ) : (
              <TableContainer>
                <Table size="small" sx={{ minWidth: 760 }}>
                  <TableHead>
                    <TableRow>
                      <TableCell>{tf('date')}</TableCell>
                      <TableCell>{t('costConcept')}</TableCell>
                      <TableCell align="right">{t('adjustmentAmount')}</TableCell>
                      <TableCell>{t('adjustmentMotive')}</TableCell>
                      <TableCell>{t('adjustmentUser')}</TableCell>
                      <TableCell>{tf('status')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {ajustes.map((ajuste) => (
                      <TableRow key={ajuste.costoLoteId} hover>
                        <TableCell>{formatCostDate(locale, ajuste.fechaCosto)}</TableCell>
                        <TableCell>{ajuste.conceptoNombreAplicado}</TableCell>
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
          </CardContent>
        </Card>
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
        fechaProduccion={fechaProduccion}
        loteTieneVentas={loteTieneVentas}
        conceptos={conceptos}
        tarifas={tarifas}
        presentaciones={presentaciones}
        tiposCafe={tiposCafe}
        editing={editingCosto}
        initialTipoCosteo={initialTipoCosteo}
        onClose={() => setCostoDialogOpen(false)}
        onSaved={() => {
          setSuccess(
            editingCosto
              ? t('costUpdated', { concept: editingCosto.conceptoNombreAplicado })
              : t('costSaved'),
          );
          setEditingCosto(null);
          setRefreshToken((value) => value + 1);
        }}
      />

      <AjusteCostoDialog
        open={ajusteOpen}
        loteId={loteId}
        costo={ajusteCosto}
        fechaProduccion={fechaProduccion}
        onClose={() => setAjusteOpen(false)}
        onSaved={() => {
          setSuccess(t('adjustmentSaved'));
          setAjusteCosto(null);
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
