'use client';

import type { ReactElement, ReactNode } from 'react';

import ArrowDownwardIcon from '@mui/icons-material/ArrowDownward';
import ArrowUpwardIcon from '@mui/icons-material/ArrowUpward';

import Chip from '@mui/material/Chip';
import Stack from '@mui/material/Stack';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';
import type { SxProps, Theme } from '@mui/material/styles';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  formatVariation,
  getVariationDirection,
  type VariationDirection,
} from '@/lib/dashboard/format';
import type { MetricaComparada } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type KpiTone = 'primary' | 'secondary' | 'accent' | 'warning' | 'info' | 'success';

export type KpiRow = {
  label: string;
  value: string;
};

export type KpiCardProps = {
  title: string;
  value: string;
  /** Unidad breve junto al valor, por ejemplo `paquetes`. */
  valueSuffix?: string;
  /** Valor completo para accesibilidad y tooltip del valor compacto. */
  valueLabel: string;
  icon: ReactNode;
  tone?: KpiTone;
  rows?: readonly KpiRow[];
  metric?: MetricaComparada | null;
  /** Compras e inventario no usan colores de bueno/malo. */
  neutralVariation?: boolean;
  formula: string;
  sx?: SxProps<Theme>;
};

function chipColor(
  direction: VariationDirection,
  neutral: boolean,
): 'default' | 'success' | 'error' {
  if (neutral) return 'default';
  if (direction === 'up') return 'success';
  if (direction === 'down') return 'error';
  return 'default';
}

function variationIcon(
  direction: VariationDirection,
  neutral: boolean,
): ReactElement | undefined {
  if (neutral) return undefined;
  if (direction === 'up') return <ArrowUpwardIcon fontSize="small" />;
  if (direction === 'down') return <ArrowDownwardIcon fontSize="small" />;
  return undefined;
}

export function KpiCard({
  title,
  value,
  valueSuffix,
  valueLabel,
  icon,
  tone = 'primary',
  rows = [],
  metric,
  neutralVariation = false,
  formula,
  sx,
}: KpiCardProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  const variation = metric?.variacionPorcentaje ?? null;
  const direction = getVariationDirection(variation);
  const variationText = formatVariation(locale, variation);

  return (
    <SectionCard
      title={title}
      icon={icon}
      iconColor={`${tone}.main`}
      tooltip={formula}
      tooltipLabel={t('formulaLabel')}
      sx={sx}
    >
      <Tooltip title={valueLabel} arrow>
        <Stack
          direction="row"
          spacing={0.75}
          alignItems="baseline"
          useFlexGap
          flexWrap="wrap"
          sx={{ mt: 0.5, minWidth: 0 }}
        >
          <Typography
            variant="h4"
            component="p"
            aria-label={valueLabel}
            sx={{
              fontFamily: 'var(--font-brand-display)',
              fontSize: { xs: '1.75rem', md: '2rem' },
              fontWeight: 600,
              lineHeight: 1.15,
              overflowWrap: 'anywhere',
            }}
          >
            {value}
          </Typography>
          {valueSuffix ? (
            <Typography
              component="span"
              variant="body2"
              color="text.secondary"
              aria-hidden="true"
              sx={{ fontWeight: 500, overflowWrap: 'anywhere' }}
            >
              {valueSuffix}
            </Typography>
          ) : null}
        </Stack>
      </Tooltip>

      {rows.length > 0 ? (
        <Stack spacing={0.5} sx={{ mt: 1.5 }}>
          {rows.map((row) => (
            <Stack
              key={`${row.label}-${row.value}`}
              direction="row"
              spacing={1}
              justifyContent="space-between"
              alignItems="baseline"
              sx={{ minWidth: 0 }}
            >
              <Typography variant="body2" color="text.secondary" sx={{ minWidth: 0 }}>
                {row.label}
              </Typography>
              <Typography
                variant="body2"
                sx={{ fontWeight: 600, textAlign: 'right', overflowWrap: 'anywhere' }}
              >
                {row.value}
              </Typography>
            </Stack>
          ))}
        </Stack>
      ) : null}

      {metric ? (
        <Stack
          direction="row"
          spacing={0.75}
          alignItems="center"
          useFlexGap
          flexWrap="wrap"
          sx={{ mt: 'auto', pt: 1.5 }}
        >
          {variationText ? (
            <Chip
              size="small"
              color={chipColor(direction, neutralVariation)}
              icon={variationIcon(direction, neutralVariation)}
              label={variationText}
              aria-label={`${variationText} ${t('vsPrevious')}`}
            />
          ) : (
            <Chip size="small" variant="outlined" label={t('noComparison')} />
          )}
          {variationText ? (
            <Typography variant="caption" color="text.secondary">
              {t('vsPrevious')}
            </Typography>
          ) : null}
        </Stack>
      ) : null}
    </SectionCard>
  );
}
