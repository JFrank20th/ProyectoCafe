'use client';

import { useMemo } from 'react';

import { useTheme } from '@mui/material/styles';
import useMediaQuery from '@mui/material/useMediaQuery';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Paper from '@mui/material/Paper';
import Skeleton from '@mui/material/Skeleton';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { IconChartLine } from '@tabler/icons-react';

import { LineChart, type LineSeries } from '@mui/x-charts/LineChart';
import {
  ChartsTooltipContainer,
  useAxesTooltip,
} from '@mui/x-charts/ChartsTooltip';
import { legendClasses } from '@mui/x-charts/ChartsLegend';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { buildSalesTrendDataset } from '@/lib/dashboard/chart-data';
import { formatCop, formatCopCompact, formatDate } from '@/lib/dashboard/format';
import type {
  DashboardPeriodo,
  SerieComprasDashboard,
  SerieVentasDashboard,
} from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type SalesTrendChartProps = {
  periodo: DashboardPeriodo | null;
  ventas: readonly SerieVentasDashboard[] | null;
  compras: readonly SerieComprasDashboard[] | null;
  loading: boolean;
  ventasFailed?: boolean;
  comprasFailed?: boolean;
  onRetry?: () => void;
};

function TrendTooltip() {
  const t = useTranslations('dashboard');
  const tooltipData = useAxesTooltip();

  if (!tooltipData || tooltipData.length === 0) return null;

  const data = tooltipData[0];

  return (
    <ChartsTooltipContainer trigger="axis" anchor="chart" position="top">
      <Paper
        elevation={8}
        sx={{
          p: 1.25,
          maxWidth: 280,
          border: 1,
          borderColor: 'divider',
          bgcolor: 'background.paper',
          color: 'text.primary',
        }}
      >
        <Typography variant="caption" sx={{ fontWeight: 600, display: 'block', mb: 0.75 }}>
          {data.axisFormattedValue}
        </Typography>
        <Stack spacing={0.5}>
          {data.seriesItems.map((item) => (
            <Stack
              key={item.seriesId}
              direction="row"
              spacing={1}
              alignItems="center"
              justifyContent="space-between"
            >
              <Stack direction="row" spacing={0.75} alignItems="center" sx={{ minWidth: 0 }}>
                <Box
                  aria-hidden="true"
                  sx={{
                    width: 9,
                    height: 9,
                    borderRadius: '50%',
                    bgcolor: item.color,
                    flex: '0 0 auto',
                  }}
                />
                <Typography variant="caption" sx={{ fontWeight: 600 }}>
                  {item.formattedLabel ?? item.seriesId}
                </Typography>
              </Stack>
              <Typography variant="caption" sx={{ fontWeight: 700, textAlign: 'right' }}>
                {item.formattedValue}
              </Typography>
            </Stack>
          ))}
        </Stack>
        <Typography
          variant="caption"
          color="text.secondary"
          sx={{ display: 'block', mt: 1, lineHeight: 1.35 }}
        >
          {t('trendTooltipNote')}
        </Typography>
      </Paper>
    </ChartsTooltipContainer>
  );
}

export function SalesTrendChart({
  periodo,
  ventas,
  compras,
  loading,
  ventasFailed = false,
  comprasFailed = false,
  onRetry,
}: SalesTrendChartProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const theme = useTheme();
  const reduceMotion = useMediaQuery('(prefers-reduced-motion: reduce)', { noSsr: true });
  const compactChart = useMediaQuery('(max-width:599px)', { noSsr: true });

  const dataset = useMemo(
    () => buildSalesTrendDataset({ periodo, ventas, compras }),
    [periodo, ventas, compras],
  );

  const series = useMemo(() => {
    const result: LineSeries[] = [];

    if (dataset.hasVentas) {
      result.push({
        id: 'ventas',
        label: t('seriesVentas'),
        data: dataset.ventas,
        color: theme.palette.primary.main,
        curve: 'monotoneX',
        showMark: dataset.fechas.length <= 31,
        valueFormatter: (value) => (value === null ? '' : formatCop(locale, value)),
      });
    }

    if (dataset.hasCompras) {
      result.push({
        id: 'compras',
        label: t('seriesCompras'),
        data: dataset.compras,
        color: theme.palette.accent.main,
        curve: 'monotoneX',
        showMark: dataset.fechas.length <= 31,
        valueFormatter: (value) => (value === null ? '' : formatCop(locale, value)),
      });
    }

    return result;
  }, [dataset, locale, t, theme.palette.primary.main, theme.palette.accent.main]);

  const ariaParts: string[] = [];

  if (dataset.totalVentas !== null) {
    ariaParts.push(t('trendAriaVentas', { value: formatCop(locale, dataset.totalVentas) }));
  }
  if (dataset.totalCompras !== null) {
    ariaParts.push(t('trendAriaCompras', { value: formatCop(locale, dataset.totalCompras) }));
  }
  ariaParts.push(t('trendAriaNote'));

  const anyFailed = ventasFailed || comprasFailed;
  const tickStride = Math.max(
    1,
    Math.ceil(dataset.fechas.length / (compactChart ? 4 : 8)),
  );

  return (
    <SectionCard
      title={t('trendTitle')}
      subtitle={t('trendSubtitle')}
      icon={<IconChartLine size={20} />}
      iconColor="primary.main"
      tooltip={t('trendTooltip')}
      tooltipLabel={t('formulaLabel')}
      minHeight={360}
    >
      {loading ? (
        <Stack spacing={1.5} sx={{ flex: 1, minHeight: 300 }} aria-busy="true">
          <Skeleton variant="text" width="40%" />
          <Skeleton variant="rounded" sx={{ flex: 1, minHeight: 260 }} />
        </Stack>
      ) : (
        <Stack spacing={1.25} sx={{ flex: 1, minWidth: 0 }}>
          {anyFailed ? (
            <Alert
              severity="warning"
              action={
                onRetry ? (
                  <Button color="inherit" size="small" onClick={onRetry}>
                    {t('retry')}
                  </Button>
                ) : undefined
              }
              sx={{ py: 0.25 }}
            >
              {t('trendPartialError')}
            </Alert>
          ) : null}

          {series.length === 0 ? (
            <Stack
              alignItems="center"
              justifyContent="center"
              spacing={1}
              sx={{ flex: 1, minHeight: 280, textAlign: 'center', color: 'text.secondary' }}
            >
              <Box aria-hidden="true" sx={{ display: 'flex' }}>
                <IconChartLine size={36} />
              </Box>
              <Typography variant="body2">{t('noTrendData')}</Typography>
            </Stack>
          ) : !dataset.hasData ? (
            <Stack
              alignItems="center"
              justifyContent="center"
              spacing={1}
              sx={{ flex: 1, minHeight: 280, textAlign: 'center', color: 'text.secondary' }}
            >
              <Box aria-hidden="true" sx={{ display: 'flex' }}>
                <IconChartLine size={36} />
              </Box>
              <Typography variant="body2">{t('noTrendData')}</Typography>
            </Stack>
          ) : (
            <>
              <Box role="img" aria-label={ariaParts.join(' ')} sx={{ width: '100%', minWidth: 0 }}>
                <LineChart
                  height={300}
                  series={series}
                  xAxis={[
                    {
                      data: dataset.fechas,
                      scaleType: 'point',
                      tickLabelInterval: (_value, index) => index % tickStride === 0,
                      tickLabelStyle: { fontSize: 11 },
                      valueFormatter: (value, context) =>
                        formatDate(
                          locale,
                          String(value),
                          context.location === 'tick'
                            ? { day: '2-digit', month: 'short' }
                            : { dateStyle: 'medium' },
                        ),
                    },
                  ]}
                  yAxis={[
                    {
                      width: 58,
                      tickLabelStyle: { fontSize: 11 },
                      valueFormatter: (value: number) => formatCopCompact(locale, value),
                    },
                  ]}
                  margin={{ left: 0, right: 12, top: 4, bottom: 0 }}
                  grid={{ horizontal: true }}
                  hideLegend={false}
                  skipAnimation={reduceMotion}
                  slots={{ tooltip: TrendTooltip }}
                  slotProps={{
                    legend: {
                      position: { vertical: 'top', horizontal: 'start' },
                      direction: 'horizontal',
                      sx: {
                        flexWrap: 'wrap',
                        gap: 0.5,
                        mb: 0.5,
                        [`& .${legendClasses.label}`]: { fontSize: 12 },
                      },
                    },
                  }}
                  sx={{ width: '100%' }}
                />
              </Box>
              <Stack
                direction={{ xs: 'column', sm: 'row' }}
                spacing={{ xs: 0.25, sm: 2 }}
                justifyContent="space-between"
                sx={{ minWidth: 0 }}
              >
                <Typography variant="caption" color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>
                  {t('trendDisclaimer')}
                </Typography>
                <Typography variant="caption" color="text.secondary" sx={{ flex: '0 0 auto' }}>
                  {t('trendBothInCop')}
                </Typography>
              </Stack>
            </>
          )}
        </Stack>
      )}
    </SectionCard>
  );
}
