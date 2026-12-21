'use client';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';

import { IconChartBar, IconInfoCircle, IconPackage } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { relativePercentage } from '@/lib/dashboard/chart-data';
import { formatDate, formatInteger } from '@/lib/dashboard/format';
import type { InventarioDashboard } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type InventorySummaryCardProps = {
  data: InventarioDashboard;
};

type StatBlockProps = {
  label: string;
  value: string;
  hint?: string;
  attention?: boolean;
};

function StatBlock({ label, value, hint, attention = false }: StatBlockProps) {
  return (
    <Box
      sx={{
        minWidth: 0,
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'space-between',
        gap: 1,
        border: 1,
        borderColor: attention ? 'warning.main' : 'divider',
        borderRadius: 2,
        px: 1.5,
        py: 1.25,
        bgcolor: 'background.default',
      }}
    >
      <Box sx={{ minWidth: 0 }}>
        <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 500 }}>
          {label}
        </Typography>
        {hint ? (
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.25 }}>
            {hint}
          </Typography>
        ) : null}
      </Box>
      <Typography
        component="p"
        sx={{
          fontFamily: 'var(--font-brand-display)',
          fontSize: '1.5rem',
          fontWeight: 700,
          lineHeight: 1,
          fontVariantNumeric: 'tabular-nums',
          color: attention ? 'warning.main' : 'text.primary',
          flex: '0 0 auto',
        }}
      >
        {value}
      </Typography>
    </Box>
  );
}

export function InventorySummaryCard({ data }: InventorySummaryCardProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  const series = data.serieLotesProducidos;
  const maxLotes = series.reduce((current, row) => Math.max(current, row.lotes), 0);
  const productionTotal = data.lotesProducidosPeriodo;
  const productionLabel = t('productionSeriesAria', {
    total: formatInteger(locale, productionTotal),
  });
  const hasProduction = productionTotal > 0 && series.length > 0;

  return (
    <SectionCard
      title={t('inventorySummaryTitle')}
      subtitle={t('inventorySummarySubtitle')}
      icon={<IconPackage size={20} />}
      iconColor="secondary.main"
      tooltip={t('inventoryTooltip')}
      tooltipLabel={t('formulaLabel')}
      minHeight={220}
    >
      <Stack spacing={1.5} sx={{ minWidth: 0, flex: 1 }}>
        <Box
          sx={{
            display: 'grid',
            gap: 1,
            gridTemplateColumns: {
              xs: 'minmax(0, 1fr)',
              sm: 'repeat(2, minmax(0, 1fr))',
            },
          }}
        >
          <StatBlock label={t('activeLots')} value={formatInteger(locale, data.lotesActivos)} />
          <StatBlock
            label={t('lotsBlocked')}
            value={formatInteger(locale, data.lotesBloqueados)}
            hint={`${t('lotsBlockedWithStock')}: ${formatInteger(
              locale,
              data.lotesBloqueadosConStock,
            )}`}
            attention={data.lotesBloqueadosConStock > 0}
          />
        </Box>

        <Box
          sx={{
            borderTop: 1,
            borderColor: 'divider',
            pt: 1.5,
            mt: 'auto',
            minWidth: 0,
          }}
        >
          <Stack
            direction={{ xs: 'column', sm: 'row' }}
            spacing={1.5}
            alignItems={{ xs: 'stretch', sm: 'center' }}
            justifyContent="space-between"
            sx={{ minWidth: 0 }}
          >
            <Box sx={{ minWidth: 0 }}>
              <Stack direction="row" spacing={0.75} alignItems="center">
                <Box aria-hidden="true" sx={{ color: 'secondary.main', display: 'flex' }}>
                  <IconChartBar size={16} />
                </Box>
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  {t('productionTitle')}
                </Typography>
                <Tooltip title={t('productionDisclaimer')} arrow>
                  <Box
                    component="span"
                    tabIndex={0}
                    aria-label={t('productionDisclaimer')}
                    sx={{
                      display: 'inline-flex',
                      color: 'text.secondary',
                      cursor: 'help',
                      borderRadius: '50%',
                      '&:focus-visible': {
                        outline: '2px solid',
                        outlineColor: 'primary.main',
                        outlineOffset: 2,
                      },
                    }}
                  >
                    <IconInfoCircle size={15} />
                  </Box>
                </Tooltip>
              </Stack>
              <Stack direction="row" spacing={0.75} alignItems="baseline" sx={{ mt: 0.5 }}>
                <Typography
                  component="p"
                  sx={{
                    fontFamily: 'var(--font-brand-display)',
                    fontSize: '1.5rem',
                    fontWeight: 700,
                    lineHeight: 1,
                    fontVariantNumeric: 'tabular-nums',
                  }}
                >
                  {formatInteger(locale, productionTotal)}
                </Typography>
                <Typography variant="caption" color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>
                  {t('productionCountLabel')}
                </Typography>
              </Stack>
            </Box>

            {hasProduction ? (
              <Box
                role="img"
                aria-label={productionLabel}
                sx={{
                  display: 'flex',
                  alignItems: 'flex-end',
                  gap: series.length > 30 ? '1px' : '2px',
                  height: 36,
                  width: { xs: '100%', sm: 170 },
                  flex: { xs: '1 1 auto', sm: '0 0 auto' },
                  borderBottom: 1,
                  borderColor: 'divider',
                  minWidth: 0,
                }}
              >
                {series.map((row) => {
                  const percent = relativePercentage(row.lotes, maxLotes);
                  const tooltip = `${formatDate(locale, row.fecha)}: ${formatInteger(
                    locale,
                    row.lotes,
                  )} ${t('lotsShort')}`;

                  return (
                    <Tooltip key={row.fecha} title={tooltip} arrow describeChild>
                      <Box
                        sx={{
                          flex: '1 1 0',
                          minWidth: 1,
                          height: row.lotes > 0 ? `${Math.max(8, percent)}%` : '2px',
                          bgcolor: row.lotes > 0 ? 'secondary.main' : 'action.hover',
                          borderRadius: '1px 1px 0 0',
                        }}
                      />
                    </Tooltip>
                  );
                })}
              </Box>
            ) : (
              <Typography variant="body2" color="text.secondary">
                {t('noProductionLots')}
              </Typography>
            )}
          </Stack>
        </Box>
      </Stack>
    </SectionCard>
  );
}
