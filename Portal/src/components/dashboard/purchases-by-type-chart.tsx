'use client';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { IconChartBar } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { buildPurchaseTypeBars } from '@/lib/dashboard/chart-data';
import { formatCop, formatInteger, formatKg } from '@/lib/dashboard/format';
import type { CompraTipoDashboard } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type PurchasesByTypeChartProps = {
  rows: readonly CompraTipoDashboard[];
};

export function PurchasesByTypeChart({ rows }: PurchasesByTypeChartProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const bars = buildPurchaseTypeBars(rows);

  return (
    <SectionCard
      title={t('purchasesByTypeTitle')}
      subtitle={t('purchasesByTypeSubtitle')}
      icon={<IconChartBar size={20} />}
      iconColor="warning.main"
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
            <IconChartBar size={32} />
          </Box>
          <Typography variant="body2">{t('noPurchasesByType')}</Typography>
        </Stack>
      ) : (
        <Stack spacing={1.5} sx={{ flex: 1, minWidth: 0 }}>
          {bars.map((row) => {
            const detail = `${formatInteger(locale, row.compras)} ${t(
              'purchasesLabel',
            )} · ${formatKg(locale, row.kg)} · ${formatCop(locale, row.total)}`;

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
                    sx={{ flex: '0 0 auto', overflowWrap: 'anywhere' }}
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
