'use client';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';

import { IconPackage } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { buildAvailablePresentationBars } from '@/lib/dashboard/chart-data';
import { formatInteger, formatPercent } from '@/lib/dashboard/format';
import type { ExistenciaPresentacionDashboard } from '@/lib/dashboard/types';
import { softAccentSx } from '@/theme/berry/soft-accent';

import { SectionCard } from './section-card';

export type InventoryByPresentationChartProps = {
  rows: readonly ExistenciaPresentacionDashboard[];
};

export function InventoryByPresentationChart({ rows }: InventoryByPresentationChartProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const availableBars = buildAvailablePresentationBars(rows);
  const maxPackages = availableBars.reduce((max, row) => Math.max(max, row.paquetes), 0);

  return (
    <SectionCard
      title={t('presentationTitle')}
      subtitle={t('presentationSubtitle')}
      icon={<IconPackage size={20} />}
      iconColor="secondary.main"
      tooltip={t('inventoryTooltip')}
      tooltipLabel={t('formulaLabel')}
      minHeight={220}
    >
      {availableBars.length === 0 ? (
        <Stack
          alignItems="center"
          justifyContent="center"
          spacing={1}
          sx={{ flex: 1, minHeight: 120, textAlign: 'center', color: 'text.secondary' }}
        >
          <Box aria-hidden="true" sx={{ display: 'flex' }}>
            <IconPackage size={32} />
          </Box>
          <Typography variant="body2">{t('noPresentations')}</Typography>
        </Stack>
      ) : (
        <Box
          role="list"
          aria-label={t('presentationTitle')}
          sx={{
            display: 'grid',
            gap: 1.5,
            gridTemplateColumns: {
              xs: 'minmax(0, 1fr)',
              sm: 'repeat(auto-fit, minmax(190px, 1fr))',
            },
            minWidth: 0,
          }}
        >
          {availableBars.map((row, index) => {
            const label = row.label || t('noData');
            const packages = formatInteger(locale, row.paquetes);
            const isTop = index === 0 && row.paquetes === maxPackages;
            const cardAria = t('presentationCardAria', {
              presentation: label,
              packages,
            });

            return (
              <Box
                key={row.key}
                role="listitem"
                aria-label={cardAria}
                sx={{
                  minWidth: 0,
                  display: 'flex',
                  flexDirection: 'column',
                  gap: 1.5,
                  border: 1,
                  borderColor: isTop ? 'secondary.main' : 'divider',
                  borderRadius: 2,
                  p: 1.75,
                  bgcolor: 'background.paper',
                  boxShadow: isTop ? 1 : 0,
                  transition: 'border-color 150ms ease, box-shadow 150ms ease',
                  '&:hover': {
                    borderColor: 'secondary.main',
                    boxShadow: 1,
                  },
                }}
              >
                <Stack
                  direction="row"
                  spacing={1}
                  alignItems="center"
                  justifyContent="space-between"
                  sx={{ minWidth: 0 }}
                >
                  <Stack
                    direction="row"
                    spacing={1}
                    alignItems="center"
                    sx={{ minWidth: 0 }}
                  >
                    <Box
                      aria-hidden="true"
                      sx={(theme) => ({
                        width: 32,
                        height: 32,
                        borderRadius: '50%',
                        display: 'grid',
                        placeItems: 'center',
                        flex: '0 0 auto',
                        ...softAccentSx(theme, 'secondary', false),
                      })}
                    >
                      <IconPackage size={18} />
                    </Box>
                    <Typography
                      variant="subtitle1"
                      component="h3"
                      sx={{
                        fontWeight: 700,
                        lineHeight: 1.2,
                        minWidth: 0,
                        overflowWrap: 'anywhere',
                      }}
                    >
                      {label}
                    </Typography>
                  </Stack>

                  <Typography
                    variant="caption"
                    color="text.secondary"
                    sx={{
                      flex: '0 0 auto',
                      whiteSpace: 'nowrap',
                      border: 1,
                      borderColor: 'divider',
                      borderRadius: 99,
                      bgcolor: 'background.default',
                      px: 1,
                      py: 0.25,
                      fontWeight: 600,
                    }}
                  >
                    {t('presentationShare', {
                      percent: formatPercent(locale, row.sharePercent, 0),
                    })}
                  </Typography>
                </Stack>

                <Stack
                  direction="row"
                  spacing={0.75}
                  alignItems="baseline"
                  sx={{ minWidth: 0 }}
                >
                  <Typography
                    component="p"
                    sx={{
                      fontFamily: 'var(--font-brand-display)',
                      fontSize: { xs: '2.1rem', sm: '2.5rem' },
                      fontWeight: 700,
                      lineHeight: 1,
                      fontVariantNumeric: 'tabular-nums',
                      overflowWrap: 'anywhere',
                    }}
                  >
                    {packages}
                  </Typography>
                  <Typography variant="body2" color="text.secondary">
                    {t('packagesUnit')}
                  </Typography>
                </Stack>

                <Box
                  aria-hidden="true"
                  sx={{
                    mt: 'auto',
                    height: 6,
                    borderRadius: 3,
                    bgcolor: 'action.hover',
                    overflow: 'hidden',
                  }}
                >
                  <Box
                    sx={{
                      width: `${row.relativePercent}%`,
                      height: '100%',
                      borderRadius: 3,
                      bgcolor: 'secondary.main',
                    }}
                  />
                </Box>
              </Box>
            );
          })}
        </Box>
      )}
    </SectionCard>
  );
}
