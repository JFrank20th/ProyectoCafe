'use client';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { IconCoffee } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { buildTopProductBars } from '@/lib/dashboard/chart-data';
import { formatCop, formatInteger } from '@/lib/dashboard/format';
import type { TopProductoDashboard } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type TopProductsChartProps = {
  rows: readonly TopProductoDashboard[];
};

export function TopProductsChart({ rows }: TopProductsChartProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const bars = buildTopProductBars(rows);

  return (
    <SectionCard
      title={t('topProductsTitle')}
      subtitle={t('topProductsSubtitle')}
      icon={<IconCoffee size={20} />}
      iconColor="warning.main"
      minHeight={280}
    >
      {bars.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 180, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconCoffee size={32} />
          </Box>
          <Typography variant="body2">{t('noTopProducts')}</Typography>
        </Stack>
      ) : (
        <Stack spacing={1.5} sx={{ flex: 1, minWidth: 0 }}>
          {bars.map((row) => {
            const packages = `${formatInteger(locale, row.paquetes)} ${t('packagesShort')}`;
            const total = formatCop(locale, row.total);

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
                    {row.label}
                  </Typography>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                    sx={{ flex: '0 0 auto', whiteSpace: 'nowrap' }}
                  >
                    {`${packages} · ${total}`}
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
                      width: `${row.relativePercent}%`,
                      height: '100%',
                      borderRadius: 1,
                      bgcolor: 'warning.main',
                    }}
                  />
                </Box>
              </Box>
            );
          })}
        </Stack>
      )}
    </SectionCard>
  );
}
