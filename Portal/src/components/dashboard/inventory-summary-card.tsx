'use client';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';

import { IconChartBar, IconPackage } from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { relativePercentage } from '@/lib/dashboard/chart-data';
import {
  formatDate,
  formatInteger,
  formatKg,
} from '@/lib/dashboard/format';
import type { InventarioDashboard } from '@/lib/dashboard/types';
import { INVENTARIO_CAFE_ROUTE } from '@/lib/routes';

import { SectionCard } from './section-card';

export type InventorySummaryCardProps = {
  data: InventarioDashboard;
};

type StatBlockProps = {
  label: string;
  value: string;
  hint?: string;
};

function StatBlock({ label, value, hint }: StatBlockProps) {
  return (
    <Box
      sx={{
        minWidth: 0,
        border: 1,
        borderColor: 'divider',
        borderRadius: 1,
        px: 1.5,
        py: 1.25,
        bgcolor: 'background.default',
      }}
    >
      <Typography variant="caption" color="text.secondary" sx={{ display: 'block' }}>
        {label}
      </Typography>
      <Typography
        component="p"
        sx={{
          fontFamily: 'var(--font-brand-display)',
          fontSize: '1.2rem',
          fontWeight: 600,
          lineHeight: 1.2,
          mt: 0.25,
          overflowWrap: 'anywhere',
        }}
      >
        {value}
      </Typography>
      {hint ? (
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.25 }}>
          {hint}
        </Typography>
      ) : null}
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

  return (
    <SectionCard
      title={t('inventorySummaryTitle')}
      subtitle={t('inventorySummarySubtitle')}
      icon={<IconPackage size={20} />}
      iconColor="secondary.main"
      tooltip={t('inventoryTooltip')}
      tooltipLabel={t('formulaLabel')}
      action={
        <Link href={INVENTARIO_CAFE_ROUTE} style={{ textDecoration: 'none' }}>
          <Button size="small" variant="outlined" aria-label={t('expiringViewAllAria')}>
            {t('expiringViewAll')}
          </Button>
        </Link>
      }
      minHeight={340}
    >
      <Stack spacing={2} sx={{ minWidth: 0 }}>
        <Box
          sx={{
            display: 'grid',
            gap: 1.25,
            gridTemplateColumns: {
              xs: 'minmax(0, 1fr)',
              sm: 'repeat(2, minmax(0, 1fr))',
              lg: 'repeat(5, minmax(0, 1fr))',
            },
          }}
        >
          <StatBlock
            label={t('inventoryKgAvailable')}
            value={formatKg(locale, data.totalPesoNetoKg)}
          />
          <StatBlock label={t('packages')} value={formatInteger(locale, data.totalPaquetes)} />
          <StatBlock label={t('activeLots')} value={formatInteger(locale, data.lotesActivos)} />
          <StatBlock label={t('lotsExhausted')} value={formatInteger(locale, data.lotesAgotados)} />
          <StatBlock
            label={t('lotsBlocked')}
            value={formatInteger(locale, data.lotesBloqueados)}
            hint={`${t('lotsBlockedWithStock')}: ${formatInteger(
              locale,
              data.lotesBloqueadosConStock,
            )}`}
          />
        </Box>

        <Box
          sx={{
            border: 1,
            borderColor: 'divider',
            borderRadius: 1,
            px: 1.5,
            py: 1.25,
            minWidth: 0,
          }}
        >
          <Stack
            direction={{ xs: 'column', sm: 'row' }}
            spacing={1}
            alignItems={{ xs: 'flex-start', sm: 'center' }}
            justifyContent="space-between"
            sx={{ mb: 1 }}
          >
            <Stack direction="row" spacing={0.75} alignItems="center">
              <Box aria-hidden="true" sx={{ color: 'secondary.main', display: 'flex' }}>
                <IconChartBar size={18} />
              </Box>
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('productionTitle')}
              </Typography>
            </Stack>
            <Typography variant="caption" color="text.secondary">
              {t('productionSubtitle')}
            </Typography>
          </Stack>

          <Stack direction="row" spacing={1.5} alignItems="baseline" sx={{ mb: 1 }}>
            <Typography
              component="p"
              sx={{
                fontFamily: 'var(--font-brand-display)',
                fontSize: '1.5rem',
                fontWeight: 600,
                lineHeight: 1.1,
              }}
            >
              {formatInteger(locale, productionTotal)}
            </Typography>
            <Typography variant="body2" color="text.secondary">
              {t('productionCountLabel')}
            </Typography>
          </Stack>

          {productionTotal === 0 || series.length === 0 ? (
            <Typography variant="body2" color="text.secondary">
              {t('noProductionLots')}
            </Typography>
          ) : (
            <Box
              role="img"
              aria-label={productionLabel}
              sx={{
                display: 'flex',
                alignItems: 'flex-end',
                gap: '2px',
                height: 64,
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
          )}

          <Typography
            variant="caption"
            color="text.secondary"
            sx={{ display: 'block', mt: 1, overflowWrap: 'anywhere' }}
          >
            {t('productionDisclaimer')}
          </Typography>
        </Box>
      </Stack>
    </SectionCard>
  );
}
