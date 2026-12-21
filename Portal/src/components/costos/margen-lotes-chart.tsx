'use client';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { IconChartBar } from '@tabler/icons-react';

import { SectionCard } from '@/components/dashboard/section-card';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatCop, formatPercent } from '@/lib/costos/format';
import type { RentabilidadLoteResumen } from '@/lib/costos/rentabilidad';
import { costosLotePath } from '@/lib/routes';

export type MargenLotesChartProps = {
  rows: readonly RentabilidadLoteResumen[] | null | undefined;
  loading?: boolean;
};

export function MargenLotesChart({ rows, loading = false }: MargenLotesChartProps) {
  const t = useTranslations('costos');
  const locale = useLocale();

  const filas = [...(rows ?? [])]
    .filter((row) => row.ingresos > 0)
    .sort((a, b) => {
      const marginA = a.margenNeto ?? Number.NEGATIVE_INFINITY;
      const marginB = b.margenNeto ?? Number.NEGATIVE_INFINITY;
      return marginB - marginA;
    })
    .slice(0, 12);

  const max = filas.reduce(
    (current, row) => Math.max(current, Math.abs(row.margenNeto ?? 0)),
    0,
  );

  return (
    <SectionCard
      title={t('margenLotesTitle')}
      subtitle={t('margenLotesSubtitle')}
      icon={<IconChartBar size={20} />}
      iconColor="success.main"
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
          <Typography variant="body2">{t('noMargenLotes')}</Typography>
        </Stack>
      ) : (
        <Stack spacing={1.5} sx={{ flex: 1, minWidth: 0 }}>
          <Typography variant="caption" color="text.secondary">
            {t('margenLotesExplanation')}
          </Typography>
          {filas.map((row) => {
            const margin = row.margenNeto ?? null;
            const width = max > 0 ? Math.max(1, (Math.abs(margin ?? 0) / max) * 100) : 0;
            const negative = margin !== null && margin < 0;

            return (
              <Box key={row.loteCafeId} sx={{ minWidth: 0 }}>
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
                    component={Link}
                    href={costosLotePath(row.loteCafeId)}
                    variant="body2"
                    sx={{
                      fontWeight: 600,
                      color: 'text.primary',
                      textDecoration: 'none',
                      minWidth: 0,
                      overflowWrap: 'anywhere',
                      '&:hover': { textDecoration: 'underline' },
                    }}
                  >
                    {row.codigoLote}
                  </Typography>
                  <Typography
                    variant="body2"
                    sx={{
                      fontWeight: 700,
                      whiteSpace: 'nowrap',
                      color: negative ? 'error.main' : 'success.main',
                    }}
                  >
                    {margin === null ? '-' : formatPercent(locale, margin)}
                  </Typography>
                </Stack>
                <Box
                  aria-hidden="true"
                  sx={{
                    mt: 0.5,
                    height: 9,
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
                      bgcolor: negative ? 'error.main' : 'success.main',
                    }}
                  />
                </Box>
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{ display: 'block', mt: 0.5 }}
                >
                  {t('margenLotesProfitLabel')}: {formatCop(locale, row.utilidadNeta, 0)}
                </Typography>
              </Box>
            );
          })}
        </Stack>
      )}
    </SectionCard>
  );
}
