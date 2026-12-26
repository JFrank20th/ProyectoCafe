'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactElement } from 'react';

import Link from 'next/link';

import ExpandMoreIcon from '@mui/icons-material/ExpandMore';
import RefreshIcon from '@mui/icons-material/Refresh';

import Accordion from '@mui/material/Accordion';
import AccordionDetails from '@mui/material/AccordionDetails';
import AccordionSummary from '@mui/material/AccordionSummary';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import IconButton from '@mui/material/IconButton';
import MenuItem from '@mui/material/MenuItem';
import Skeleton from '@mui/material/Skeleton';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import {
  IconAlertTriangle,
  IconCash,
  IconChartLine,
  IconChartPie,
  IconCoin,
  IconInfoCircle,
  IconListCheck,
  IconPackage,
  IconPercentage,
  IconReceipt,
  IconTrendingUp,
  IconX,
} from '@tabler/icons-react';

import { EmptyState } from '@/components/dashboard/empty-state';
import { KpiCard, type KpiTone } from '@/components/dashboard/kpi-card';
import { SectionCard } from '@/components/dashboard/section-card';
import { MargenLotesChart } from '@/components/costos/margen-lotes-chart';
import { MargenSeriesChart } from '@/components/costos/margen-series-chart';
import { ParetoCostosChart } from '@/components/costos/pareto-costos-chart';
import { TablaLotesRentabilidad } from '@/components/costos/tabla-lotes-rentabilidad';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { invalidateApiCache } from '@/lib/api/client';
import { getResumenRentabilidad } from '@/lib/costos/api';
import {
  buildPeriodoRentabilidad,
  buildKpisResumen,
  buildPrimerosPasosRutas,
  coberturaBaja,
  debeMostrarPrimerosPasos,
  partitionKpisResumen,
  PERIODO_RENTABILIDAD_LABEL_KEYS,
  PERIODO_RENTABILIDAD_OPCIONES,
  type KpiResumenItem,
  type PeriodoRentabilidadOpcion,
  type PrimerosPasosClave,
  type RentabilidadResumen,
} from '@/lib/costos/rentabilidad';
import {
  formatCop,
  formatCopCompact,
  formatInteger,
  formatPercent,
} from '@/lib/dashboard/format';

export type ResumenRentabilidadPanelProps = {
  canOpenCostSheet: boolean;
  canViewConfiguracion?: boolean;
  canViewLotes?: boolean;
  canViewVentas?: boolean;
};

const KPI_ICONS: Record<KpiResumenItem['key'], ReactElement> = {
  ingresos: <IconCash size={20} />,
  costoVendido: <IconReceipt size={20} />,
  comision: <IconCoin size={20} />,
  utilidadBruta: <IconTrendingUp size={20} />,
  utilidadNeta: <IconChartPie size={20} />,
  margenBruto: <IconPercentage size={20} />,
  margenNeto: <IconChartLine size={20} />,
  lotesPendientes: <IconPackage size={20} />,
};

const KPI_TONES: Record<KpiResumenItem['key'], KpiTone> = {
  ingresos: 'primary',
  costoVendido: 'warning',
  comision: 'warning',
  utilidadBruta: 'success',
  utilidadNeta: 'success',
  margenBruto: 'info',
  margenNeto: 'info',
  lotesPendientes: 'secondary',
};

const KPI_LABEL_KEYS: Record<KpiResumenItem['key'], string> = {
  ingresos: 'kpiIngresos',
  costoVendido: 'kpiCostoVendido',
  comision: 'kpiComision',
  utilidadBruta: 'kpiUtilidadBruta',
  utilidadNeta: 'kpiUtilidadNeta',
  margenBruto: 'kpiMargenBruto',
  margenNeto: 'kpiMargenNeto',
  lotesPendientes: 'kpiLotesPendientes',
};

const PRIMEROS_PASOS_META: Record<
  PrimerosPasosClave,
  { titleKey: string; descriptionKey: string; actionKey: string }
> = {
  configuracion: {
    titleKey: 'firstStepConfigTitle',
    descriptionKey: 'firstStepConfigDescription',
    actionKey: 'firstStepConfigAction',
  },
  lotes: {
    titleKey: 'firstStepLotesTitle',
    descriptionKey: 'firstStepLotesDescription',
    actionKey: 'firstStepLotesAction',
  },
  ventas: {
    titleKey: 'firstStepVentasTitle',
    descriptionKey: 'firstStepVentasDescription',
    actionKey: 'firstStepVentasAction',
  },
};

function kpiValue(item: KpiResumenItem, locale: string): { value: string; label: string } {
  if (item.value === null) {
    return { value: '-', label: '-' };
  }

  if (item.kind === 'percent') {
    const formatted = formatPercent(locale, item.value, 1);
    return { value: formatted, label: formatted };
  }

  if (item.kind === 'integer') {
    const formatted = formatInteger(locale, item.value);
    return { value: formatted, label: formatted };
  }

  return {
    value: formatCopCompact(locale, item.value),
    label: formatCop(locale, item.value),
  };
}

export function ResumenRentabilidadPanel({
  canOpenCostSheet,
  canViewConfiguracion = false,
  canViewLotes = false,
  canViewVentas = false,
}: ResumenRentabilidadPanelProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  const [periodoOpcion, setPeriodoOpcion] =
    useState<PeriodoRentabilidadOpcion>('historico');
  const [resumen, setResumen] = useState<RentabilidadResumen | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);
  const [primerosPasosCerrado, setPrimerosPasosCerrado] = useState(false);

  const periodoQuery = useMemo(
    () => buildPeriodoRentabilidad(periodoOpcion),
    [periodoOpcion],
  );

  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    async function load() {
      setLoading(true);
      setError(null);

      try {
        const resumenResult = await getResumenRentabilidad(
          periodoQuery,
          controller.signal,
        );
        if (!active) return;
        setResumen(resumenResult);
      } catch (loadError) {
        if (!active || controller.signal.aborted) return;
        setResumen(null);
        setError(
          loadError instanceof Error
            ? loadError.message
            : t('errorLoadingResumen'),
        );
      } finally {
        if (active) setLoading(false);
      }
    }

    void load();
    return () => {
      active = false;
      controller.abort();
    };
  }, [periodoQuery, refreshToken, t]);

  const kpis = useMemo(
    () => partitionKpisResumen(buildKpisResumen(resumen?.kpis)),
    [resumen?.kpis],
  );
  const hayVentas = (resumen?.lineasVenta ?? 0) > 0;
  const coverageWarning = resumen
    ? coberturaBaja(resumen.coberturaPorcentaje, resumen.lineasVenta)
    : false;
  const primerosPasosRutas = useMemo(
    () =>
      buildPrimerosPasosRutas({
        canViewConfiguracion,
        canViewLotes,
        canViewVentas,
      }),
    [canViewConfiguracion, canViewLotes, canViewVentas],
  );
  const mostrarPrimerosPasos =
    !loading &&
    primerosPasosRutas.length > 0 &&
    debeMostrarPrimerosPasos(resumen, { cerrado: primerosPasosCerrado });

  const refresh = useCallback(() => {
    invalidateApiCache();
    setRefreshToken((value) => value + 1);
  }, []);

  function renderKpi(item: KpiResumenItem) {
    const formatted = kpiValue(item, locale);
    return (
      <KpiCard
        key={item.key}
        title={t(KPI_LABEL_KEYS[item.key])}
        value={formatted.value}
        valueLabel={`${t(KPI_LABEL_KEYS[item.key])}: ${formatted.label}`}
        icon={KPI_ICONS[item.key]}
        tone={KPI_TONES[item.key]}
        formula={t('kpiFormula')}
      />
    );
  }

  return (
    <Stack spacing={2} sx={{ minWidth: 0 }}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        spacing={1.5}
        alignItems={{ xs: 'stretch', sm: 'center' }}
        justifyContent="space-between"
      >
        <Box sx={{ minWidth: 0 }}>
          <Typography variant="h6" component="h2" sx={{ fontWeight: 600 }}>
            {t('resumenTitle')}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            {t('resumenSubtitle')}
          </Typography>
        </Box>

        <Stack direction="row" spacing={1} alignItems="center" useFlexGap flexWrap="wrap">
          <TextField
            select
            size="small"
            label={t('periodLabel')}
            value={periodoOpcion}
            onChange={(event) =>
              setPeriodoOpcion(event.target.value as PeriodoRentabilidadOpcion)
            }
            sx={{ minWidth: 180 }}
          >
            {PERIODO_RENTABILIDAD_OPCIONES.map((opcion) => (
              <MenuItem key={opcion} value={opcion}>
                {t(PERIODO_RENTABILIDAD_LABEL_KEYS[opcion])}
              </MenuItem>
            ))}
          </TextField>
          <Button
            size="small"
            variant="outlined"
            startIcon={<RefreshIcon />}
            onClick={refresh}
            disabled={loading}
          >
            {t('refresh')}
          </Button>
        </Stack>
      </Stack>

      {error ? (
        <Alert
          severity="error"
          action={
            <Button color="inherit" size="small" onClick={refresh}>
              {t('retry')}
            </Button>
          }
        >
          {error}
        </Alert>
      ) : null}

      {resumen && !hayVentas && !loading ? (
        <EmptyState
          title={t('resumenSinVentasTitle')}
          description={t('resumenSinVentasDescription')}
          icon={<IconChartPie size={40} />}
          compact={false}
        />
      ) : null}

      {mostrarPrimerosPasos ? (
        <SectionCard
          title={t('firstStepsTitle')}
          subtitle={t('firstStepsSubtitle')}
          icon={<IconListCheck size={20} />}
          iconColor="primary.main"
          minHeight={0}
          action={
            <IconButton
              size="small"
              aria-label={t('firstStepsDismiss')}
              onClick={() => setPrimerosPasosCerrado(true)}
            >
              <IconX size={18} />
            </IconButton>
          }
        >
          <Stack
            component="ol"
            spacing={1.5}
            sx={{ listStyle: 'none', m: 0, p: 0, minWidth: 0 }}
          >
            {primerosPasosRutas.map((paso) => {
              const meta = PRIMEROS_PASOS_META[paso.key];
              return (
                <Box
                  component="li"
                  key={paso.key}
                  sx={{
                    display: 'flex',
                    alignItems: 'center',
                    gap: 1.25,
                    flexWrap: { xs: 'wrap', sm: 'nowrap' },
                    minWidth: 0,
                  }}
                >
                  <Box
                    aria-hidden="true"
                    sx={{
                      width: 28,
                      height: 28,
                      borderRadius: '50%',
                      display: 'grid',
                      placeItems: 'center',
                      bgcolor: 'action.hover',
                      color: 'primary.main',
                      fontWeight: 700,
                      flex: '0 0 auto',
                    }}
                  >
                    {paso.number}
                  </Box>
                  <Stack spacing={0.25} sx={{ flex: 1, minWidth: 0 }}>
                    <Typography variant="body2" sx={{ fontWeight: 600 }}>
                      {t(meta.titleKey)}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                      {t(meta.descriptionKey)}
                    </Typography>
                  </Stack>
                  <Link
                    href={paso.href}
                    style={{ textDecoration: 'none', flex: '0 0 auto' }}
                  >
                    <Button size="small" variant="outlined">
                      {t(meta.actionKey)}
                    </Button>
                  </Link>
                </Box>
              );
            })}
          </Stack>
        </SectionCard>
      ) : null}

      {loading && !resumen ? (
        <Box
          sx={{
            display: 'grid',
            gap: 2,
            gridTemplateColumns: {
              xs: 'minmax(0, 1fr)',
              sm: 'repeat(2, minmax(0, 1fr))',
              lg: 'repeat(4, minmax(0, 1fr))',
            },
          }}
          aria-busy="true"
        >
          {Array.from({ length: 4 }).map((_, index) => (
            <Skeleton key={index} variant="rounded" height={190} />
          ))}
        </Box>
      ) : (
        <>
          <Box
            sx={{
              display: 'grid',
              gap: 2,
              gridTemplateColumns: {
                xs: 'minmax(0, 1fr)',
                sm: 'repeat(2, minmax(0, 1fr))',
                lg: 'repeat(4, minmax(0, 1fr))',
              },
              '& > *': { minWidth: 0 },
            }}
          >
            {kpis.principales.map(renderKpi)}
          </Box>

          {resumen ? (
            <Box
              sx={{
                display: 'grid',
                gap: 2,
                gridTemplateColumns: {
                  xs: 'minmax(0, 1fr)',
                  sm: 'repeat(2, minmax(0, 1fr))',
                },
                '& > *': { minWidth: 0 },
              }}
            >
              <KpiCard
                title={t('giftUnits')}
                value={formatInteger(locale, resumen.unidadesObsequiadas ?? 0)}
                valueLabel={`${t('giftUnits')}: ${formatInteger(
                  locale,
                  resumen.unidadesObsequiadas ?? 0,
                )}`}
                icon={<IconPackage size={20} />}
                tone="secondary"
                formula={t('kpiFormula')}
              />
              <KpiCard
                title={t('giftListValue')}
                value={formatCopCompact(locale, resumen.valorListaObsequiado ?? 0)}
                valueLabel={`${t('giftListValue')}: ${formatCop(
                  locale,
                  resumen.valorListaObsequiado ?? 0,
                )}`}
                icon={<IconCoin size={20} />}
                tone="info"
                formula={t('kpiFormula')}
              />
            </Box>
          ) : null}

          <Accordion
            defaultExpanded={false}
            disableGutters
            variant="outlined"
            sx={{ '&:before': { display: 'none' } }}
          >
            <AccordionSummary
              expandIcon={<ExpandMoreIcon />}
              aria-controls="mas-indicadores-resumen-content"
              id="mas-indicadores-resumen-header"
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
                    xs: 'minmax(0, 1fr)',
                    sm: 'repeat(2, minmax(0, 1fr))',
                    lg: 'repeat(4, minmax(0, 1fr))',
                  },
                  '& > *': { minWidth: 0 },
                }}
              >
                {kpis.secundarios.map(renderKpi)}
              </Box>
            </AccordionDetails>
          </Accordion>
        </>
      )}

      {coverageWarning ? (
        <Alert severity="warning" icon={<IconAlertTriangle size={20} />}>
          {t('coverageWarning', {
            coverage: formatPercent(locale, resumen?.coberturaPorcentaje ?? 0, 1),
            pending: formatInteger(
              locale,
              Math.max(
                0,
                (resumen?.lineasVenta ?? 0) - (resumen?.lineasConCosto ?? 0),
              ),
            ),
          })}
        </Alert>
      ) : null}

      {(resumen?.advertencias ?? [])
        .filter((advertencia) => !(coverageWarning && /cobertura/i.test(advertencia)))
        .map((advertencia) => (
          <Alert key={advertencia} severity="info">
            {advertencia}
          </Alert>
        ))}

      <MargenSeriesChart series={resumen?.series ?? []} loading={loading} />

      <SectionCard
        title={t('tablaLotesTitle')}
        subtitle={t('tablaLotesSubtitle')}
        icon={<IconPackage size={20} />}
        iconColor="secondary.main"
        minHeight={240}
        contentSx={{ pt: 1 }}
      >
        {(resumen?.topLotes ?? []).length === 0 ? (
          <Alert severity="info">{t('noLotesPeriodo')}</Alert>
        ) : (
          <TablaLotesRentabilidad
            rows={resumen?.topLotes ?? []}
            canOpenCostSheet={canOpenCostSheet}
          />
        )}
      </SectionCard>

      <Accordion
        defaultExpanded={false}
        disableGutters
        variant="outlined"
        sx={{ '&:before': { display: 'none' } }}
      >
        <AccordionSummary
          expandIcon={<ExpandMoreIcon />}
          aria-controls="ver-analisis-rentabilidad-content"
          id="ver-analisis-rentabilidad-header"
          sx={{ '& .MuiAccordionSummary-content': { alignItems: 'center', minWidth: 0 } }}
        >
          <Stack spacing={0.25} sx={{ minWidth: 0 }}>
            <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
              {t('analysisAccordionTitle')}
            </Typography>
            <Typography variant="body2" color="text.secondary">
              {t('analysisAccordionSubtitle')}
            </Typography>
          </Stack>
        </AccordionSummary>
        <AccordionDetails>
          <Stack spacing={2} sx={{ minWidth: 0 }}>
            <Alert severity="info" icon={<IconInfoCircle size={20} />}>
              {t('analysisIntro')}
            </Alert>
            <Box
              sx={{
                display: 'grid',
                gap: 2,
                gridTemplateColumns: {
                  xs: 'minmax(0, 1fr)',
                  lg: 'repeat(2, minmax(0, 1fr))',
                },
                '& > *': { minWidth: 0 },
              }}
            >
              <ParetoCostosChart rows={resumen?.pareto ?? []} loading={loading} />
              <MargenLotesChart rows={resumen?.topLotes ?? []} loading={loading} />
            </Box>
          </Stack>
        </AccordionDetails>
      </Accordion>
    </Stack>
  );
}
