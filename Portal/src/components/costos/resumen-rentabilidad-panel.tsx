'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import type { ReactElement } from 'react';

import RefreshIcon from '@mui/icons-material/Refresh';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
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
  IconPackage,
  IconPercentage,
  IconReceipt,
  IconTrendingUp,
} from '@tabler/icons-react';

import { EmptyState } from '@/components/dashboard/empty-state';
import { KpiCard, type KpiTone } from '@/components/dashboard/kpi-card';
import { SectionCard } from '@/components/dashboard/section-card';
import { AlertasRentabilidad } from '@/components/costos/alertas-rentabilidad';
import { MargenLotesChart } from '@/components/costos/margen-lotes-chart';
import { MargenSeriesChart } from '@/components/costos/margen-series-chart';
import { ParetoCostosChart } from '@/components/costos/pareto-costos-chart';
import { TablaLotesRentabilidad } from '@/components/costos/tabla-lotes-rentabilidad';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  getAlertasRentabilidad,
  getResumenRentabilidad,
} from '@/lib/costos/api';
import {
  buildPeriodoRentabilidad,
  buildKpisResumen,
  coberturaBaja,
  PERIODO_RENTABILIDAD_LABEL_KEYS,
  PERIODO_RENTABILIDAD_OPCIONES,
  type AlertaCosto,
  type KpiResumenItem,
  type PeriodoRentabilidadOpcion,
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

export function ResumenRentabilidadPanel({ canOpenCostSheet }: ResumenRentabilidadPanelProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  const [periodoOpcion, setPeriodoOpcion] =
    useState<PeriodoRentabilidadOpcion>('historico');
  const [resumen, setResumen] = useState<RentabilidadResumen | null>(null);
  const [alertas, setAlertas] = useState<AlertaCosto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [alertError, setAlertError] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);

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
      setAlertError(null);

      try {
        const data = await getResumenRentabilidad(periodoQuery, controller.signal);
        if (active) setResumen(data);
      } catch (requestError) {
        if (active && !controller.signal.aborted) {
          setResumen(null);
          setError(
            requestError instanceof Error ? requestError.message : t('errorLoadingResumen'),
          );
        }
      }

      try {
        const list = await getAlertasRentabilidad(controller.signal);
        if (active) setAlertas(list);
      } catch (requestError) {
        if (active && !controller.signal.aborted) {
          setAlertas([]);
          setAlertError(
            requestError instanceof Error ? requestError.message : t('errorLoadingAlertas'),
          );
        }
      }

      if (active) setLoading(false);
    }

    void load();
    return () => {
      active = false;
      controller.abort();
    };
  }, [periodoQuery, refreshToken, t]);

  const kpis = useMemo(() => buildKpisResumen(resumen?.kpis), [resumen?.kpis]);
  const hayVentas = (resumen?.lineasVenta ?? 0) > 0;
  const coverageWarning = resumen
    ? coberturaBaja(resumen.coberturaPorcentaje, resumen.lineasVenta)
    : false;

  const refresh = useCallback(() => setRefreshToken((value) => value + 1), []);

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

      {alertError ? <Alert severity="warning">{alertError}</Alert> : null}

      {resumen && !hayVentas && !loading ? (
        <EmptyState
          title={t('resumenSinVentasTitle')}
          description={t('resumenSinVentasDescription')}
          icon={<IconChartPie size={40} />}
          compact={false}
        />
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
          {Array.from({ length: 8 }).map((_, index) => (
            <Skeleton key={index} variant="rounded" height={190} />
          ))}
        </Box>
      ) : (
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
          {kpis.map((item) => {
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
          })}
        </Box>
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

      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: { xs: 'minmax(0, 1fr)', lg: 'repeat(2, minmax(0, 1fr))' },
          '& > *': { minWidth: 0 },
        }}
      >
        <ParetoCostosChart rows={resumen?.pareto ?? []} loading={loading} />
        <MargenLotesChart rows={resumen?.topLotes ?? []} loading={loading} />
      </Box>

      <AlertasRentabilidad alertas={alertas} />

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
    </Stack>
  );
}
