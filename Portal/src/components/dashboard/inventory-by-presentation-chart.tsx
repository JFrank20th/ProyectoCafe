'use client';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { IconPackage } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { buildPresentationBars } from '@/lib/dashboard/chart-data';
import { formatInteger, formatKg } from '@/lib/dashboard/format';
import type { ExistenciaPresentacionDashboard } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type InventoryByPresentationChartProps = {
  rows: readonly ExistenciaPresentacionDashboard[];
};

export function InventoryByPresentationChart({ rows }: InventoryByPresentationChartProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const bars = buildPresentationBars(rows);

  return (
    <SectionCard
      title={t('presentationTitle')}
      subtitle={t('presentationSubtitle')}
      icon={<IconPackage size={20} />}
      iconColor="secondary.main"
      minHeight={260}
    >
      {bars.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 160, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconPackage size={32} />
          </Box>
          <Typography variant="body2">{t('noPresentations')}</Typography>
        </Stack>
      ) : (
        <Stack spacing={1.5} sx={{ flex: 1, minWidth: 0 }}>
          {bars.map((row) => {
            const detail = `${formatInteger(locale, row.paquetes)} ${t(
              'packagesShort',
            )} · ${formatKg(locale, row.kg)}`;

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
                    {row.label || t('noData')}
                  </Typography>
                  <Typography
                    variant="caption"
                    color="text.secondary"
                    sx={{ flex: '0 0 auto', whiteSpace: 'nowrap' }}
                  >
                    {detail}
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
                      bgcolor: 'secondary.main',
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
