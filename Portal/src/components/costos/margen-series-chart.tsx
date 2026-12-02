'use client';

import { useMemo } from 'react';

import Box from '@mui/material/Box';
import Skeleton from '@mui/material/Skeleton';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import { useTheme } from '@mui/material/styles';
import useMediaQuery from '@mui/material/useMediaQuery';

import { IconChartLine } from '@tabler/icons-react';

import { LineChart, type LineSeries } from '@mui/x-charts/LineChart';

import { SectionCard } from '@/components/dashboard/section-card';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  formatCop,
  formatCopCompact,
  formatDate,
  formatPercent,
} from '@/lib/dashboard/format';
import {
  buildSerieMargen,
  type SerieRentabilidad,
} from '@/lib/costos/rentabilidad';

export type MargenSeriesChartProps = {
  series: readonly SerieRentabilidad[] | null | undefined;
  loading: boolean;
};

export function MargenSeriesChart({ series, loading }: MargenSeriesChartProps) {
  const t = useTranslations('costos');
  const locale = useLocale();
  const theme = useTheme();
  const reduceMotion = useMediaQuery('(prefers-reduced-motion: reduce)', { noSsr: true });
  const compact = useMediaQuery('(max-width:599px)', { noSsr: true });

  const puntos = useMemo(() => buildSerieMargen(series), [series]);

  const lineSeries = useMemo<LineSeries[]>(() => {
    if (puntos.length === 0) return [];

    return [
      {
        id: 'ingresos',
        label: t('seriesIngresos'),
        data: puntos.map((punto) => punto.ingresos),
        color: theme.palette.primary.main,
        curve: 'monotoneX',
        showMark: puntos.length <= 18,
        valueFormatter: (value) => (value === null ? '' : formatCop(locale, value)),
      },
      {
        id: 'utilidad',
        label: t('seriesUtilidad'),
        data: puntos.map((punto) => punto.utilidadNeta),
        color: theme.palette.success.main,
        curve: 'monotoneX',
        showMark: puntos.length <= 18,
        valueFormatter: (value) => (value === null ? '' : formatCop(locale, value)),
      },
      {
        id: 'margen',
        label: t('seriesMargen'),
        data: puntos.map((punto) => punto.margenNeto),
        color: theme.palette.warning.main,
        curve: 'monotoneX',
        showMark: puntos.length <= 18,
        yAxisId: 'porcentaje',
        valueFormatter: (value) => (value === null ? '' : formatPercent(locale, value, 1)),
      },
    ];
  }, [locale, puntos, t, theme.palette.primary.main, theme.palette.success.main, theme.palette.warning.main]);

  const tickStride = Math.max(1, Math.ceil(puntos.length / (compact ? 4 : 8)));

  return (
    <SectionCard
      title={t('seriesTitle')}
      subtitle={t('seriesSubtitle')}
      icon={<IconChartLine size={20} />}
      iconColor="primary.main"
      minHeight={360}
    >
      {loading ? (
        <Stack spacing={1.5} sx={{ flex: 1, minHeight: 290 }} aria-busy="true">
          <Skeleton variant="text" width="45%" />
          <Skeleton variant="rounded" sx={{ flex: 1, minHeight: 250 }} />
        </Stack>
      ) : puntos.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 280, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconChartLine size={36} />
          </Box>
          <Typography variant="body2">{t('noSeriesData')}</Typography>
        </Stack>
      ) : (
        <Box
          role="img"
          aria-label={t('seriesTitle')}
          sx={{ width: '100%', minWidth: 0 }}
        >
          <LineChart
            height={300}
            series={lineSeries}
            xAxis={[
              {
                id: 'mes',
                data: puntos.map((punto) => `${punto.key}-01`),
                scaleType: 'point',
                tickLabelInterval: (_value, index) => index % tickStride === 0,
                tickLabelStyle: { fontSize: 11 },
                valueFormatter: (value) =>
                  formatDate(locale, String(value), { month: 'short', year: '2-digit' }),
              },
            ]}
            yAxis={[
              {
                id: 'dinero',
                width: 62,
                tickLabelStyle: { fontSize: 11 },
                valueFormatter: (value: number) => formatCopCompact(locale, value),
              },
              {
                id: 'porcentaje',
                position: 'right',
                width: 52,
                tickLabelStyle: { fontSize: 11 },
                valueFormatter: (value: number) => formatPercent(locale, value, 0),
              },
            ]}
            margin={{ left: 0, right: 8, top: 4, bottom: 0 }}
            grid={{ horizontal: true }}
            skipAnimation={reduceMotion}
            slotProps={{
              legend: {
                position: { vertical: 'top', horizontal: 'start' },
                direction: 'horizontal',
              },
            }}
            sx={{ width: '100%' }}
          />
        </Box>
      )}
    </SectionCard>
  );
}
