'use client';

import Box from '@mui/material/Box';
import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { IconChartBar } from '@tabler/icons-react';

import { SectionCard } from '@/components/dashboard/section-card';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatCop, formatPercent } from '@/lib/costos/format';
import { buildParetoFilas, type ParetoConcepto } from '@/lib/costos/rentabilidad';

export type ParetoCostosChartProps = {
  rows: readonly ParetoConcepto[] | null | undefined;
  loading?: boolean;
};

export function ParetoCostosChart({ rows, loading = false }: ParetoCostosChartProps) {
  const t = useTranslations('costos');
  const locale = useLocale();
  const filas = buildParetoFilas(rows);
  const max = filas.reduce((current, row) => Math.max(current, row.monto), 0);

  return (
    <SectionCard
      title={t('paretoTitle')}
      subtitle={t('paretoSubtitle')}
      icon={<IconChartBar size={20} />}
      iconColor="accent.main"
      minHeight={320}
    >
      {loading ? (
        <Typography variant="body2" color="text.secondary">
          {t('loading')}
        </Typography>
      ) : filas.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 220, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconChartBar size={32} />
          </Box>
          <Typography variant="body2">{t('noParetoData')}</Typography>
        </Stack>
      ) : (
        <Stack spacing={1.5} sx={{ flex: 1, minWidth: 0 }}>
          <Typography variant="caption" color="text.secondary">
            {t('paretoExplanation')}
          </Typography>
          {filas.map((row) => {
            const width = max > 0 ? Math.max(1, (row.monto / max) * 100) : 0;

            return (
              <Box key={row.key} sx={{ minWidth: 0 }}>
                <Stack
                  direction="row"
                  spacing={1}
                  justifyContent="space-between"
                  alignItems="baseline"
                  useFlexGap
                  flexWrap="wrap"
                  sx={{ minWidth: 0 }}
                >
                  <Typography
                    variant="body2"
                    sx={{ fontWeight: 600, minWidth: 0, overflowWrap: 'anywhere' }}
                  >
                    {row.conceptoNombre}
                  </Typography>
                  <Typography
                    variant="body2"
                    sx={{ fontWeight: 600, whiteSpace: 'nowrap' }}
                  >
                    {formatCop(locale, row.monto, 0)}
                  </Typography>
                </Stack>
                <Box
                  aria-hidden="true"
                  sx={{
                    mt: 0.5,
                    height: 10,
                    borderRadius: 1,
                    bgcolor: 'action.hover',
                    overflow: 'hidden',
                  }}
                >
                  <Box
                    sx={{
                      width: `${width}%`,
                      height: '100%',
                      borderRadius: 1,
                      bgcolor: 'accent.main',
                    }}
                  />
                </Box>
                <Stack
                  direction="row"
                  spacing={1}
                  justifyContent="space-between"
                  alignItems="center"
                  useFlexGap
                  flexWrap="wrap"
                  sx={{ mt: 0.5, minWidth: 0 }}
                >
                  <Typography variant="caption" color="text.secondary">
                    {t('paretoShareOfTotal', {
                      percent: formatPercent(locale, row.porcentaje),
                    })}
                  </Typography>
                  <Chip
                    size="small"
                    variant="outlined"
                    label={`${t('paretoCumulative')}: ${formatPercent(
                      locale,
                      row.acumuladoPorcentaje,
                    )}`}
                  />
                </Stack>
              </Box>
            );
          })}
        </Stack>
      )}
    </SectionCard>
  );
}
