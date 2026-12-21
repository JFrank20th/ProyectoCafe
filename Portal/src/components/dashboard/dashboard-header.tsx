'use client';

import type { MouseEvent } from 'react';

import RefreshIcon from '@mui/icons-material/Refresh';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import ToggleButton from '@mui/material/ToggleButton';
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatTime } from '@/lib/dashboard/format';
import {
  DASHBOARD_PERIODS,
  DASHBOARD_PERIOD_LABEL_KEYS,
  formatPeriodRange,
} from '@/lib/dashboard/period';
import type { DashboardPeriod, DashboardPeriodo } from '@/lib/dashboard/types';

export type DashboardHeaderProps = {
  period: DashboardPeriod;
  onPeriodChange: (period: DashboardPeriod) => void;
  periodo: DashboardPeriodo | null;
  lastUpdated: Date | null;
  isRefreshing: boolean;
  onRefresh: () => void;
  refreshDisabled?: boolean;
};

export function DashboardHeader({
  period,
  onPeriodChange,
  periodo,
  lastUpdated,
  isRefreshing,
  onRefresh,
  refreshDisabled = false,
}: DashboardHeaderProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  const range = periodo ? formatPeriodRange(periodo, locale) : '';
  const subtitle = range
    ? t('subtitle', { range })
    : isRefreshing
      ? t('subtitleLoading')
      : t('subtitleUnavailable');
  const updatedLabel = lastUpdated
    ? t('lastUpdated', { time: formatTime(locale, lastUpdated) })
    : t('neverUpdated');

  function handlePeriodChange(_event: MouseEvent<HTMLElement>, value: DashboardPeriod | null) {
    if (value) onPeriodChange(value);
  }

  return (
    <Stack spacing={1.5} sx={{ minWidth: 0 }}>
      <Stack
        direction={{ xs: 'column', md: 'row' }}
        justifyContent="space-between"
        alignItems={{ xs: 'stretch', md: 'flex-start' }}
        spacing={2}
        sx={{ minWidth: 0 }}
      >
        <Box sx={{ minWidth: 0 }}>
          <Typography variant="h4" component="h1">
            {t('title')}
          </Typography>
          <Typography
            variant="body2"
            color="text.secondary"
            sx={{ mt: 0.5, overflowWrap: 'anywhere' }}
          >
            {subtitle}
          </Typography>
          <Typography
            variant="caption"
            color="text.secondary"
            sx={{ display: 'block', mt: 0.5, overflowWrap: 'anywhere' }}
          >
            {t('scopeNote')}
          </Typography>
        </Box>

        <Stack
          spacing={1}
          alignItems={{ xs: 'flex-start', md: 'flex-end' }}
          sx={{ minWidth: 0 }}
        >
          <ToggleButtonGroup
            value={period}
            exclusive
            size="small"
            onChange={handlePeriodChange}
            aria-label={t('periodAriaLabel')}
            sx={{ flexWrap: 'wrap', maxWidth: '100%' }}
          >
            {DASHBOARD_PERIODS.map((option) => (
              <ToggleButton
                key={option}
                value={option}
                sx={{
                  px: { xs: 1.25, sm: 1.75 },
                  py: 0.5,
                  color: 'text.secondary',
                  '&.Mui-focusVisible': {
                    outline: '2px solid',
                    outlineColor: 'primary.main',
                    outlineOffset: 2,
                  },
                }}
              >
                {t(DASHBOARD_PERIOD_LABEL_KEYS[option])}
              </ToggleButton>
            ))}
          </ToggleButtonGroup>

          <Stack
            direction="row"
            spacing={1}
            alignItems="center"
            useFlexGap
            flexWrap="wrap"
            sx={{ minWidth: 0 }}
          >
            <Button
              size="small"
              variant="outlined"
              startIcon={<RefreshIcon />}
              onClick={onRefresh}
              disabled={refreshDisabled || isRefreshing}
              aria-busy={isRefreshing}
            >
              {t('refresh')}
            </Button>
            <Typography variant="caption" color="text.secondary">
              {updatedLabel}
            </Typography>
          </Stack>
        </Stack>
      </Stack>

      <Box
        aria-hidden="true"
        sx={{ width: 64, height: 3, borderRadius: 1, bgcolor: 'accent.main' }}
      />
    </Stack>
  );
}
