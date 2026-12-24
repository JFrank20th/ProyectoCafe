'use client';

import type { ChangeEvent, MouseEvent } from 'react';

import RefreshIcon from '@mui/icons-material/Refresh';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Stack from '@mui/material/Stack';
import TextField from '@mui/material/TextField';
import ToggleButton from '@mui/material/ToggleButton';
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup';
import Typography from '@mui/material/Typography';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { formatTime } from '@/lib/dashboard/format';
import {
  DASHBOARD_FILTER_LABEL_KEYS,
  DASHBOARD_FILTER_OPTIONS,
  formatPeriodRange,
  isCustomRangeValid,
  type DashboardFilterOption,
} from '@/lib/dashboard/period';
import type { DashboardFilter, DashboardPeriodo } from '@/lib/dashboard/types';

export type DashboardCustomRange = {
  desde: string;
  hasta: string;
};

export type DashboardHeaderProps = {
  filter: DashboardFilter;
  onFilterOptionChange: (option: DashboardFilterOption) => void;
  customRange: DashboardCustomRange;
  onCustomRangeChange: (range: DashboardCustomRange) => void;
  periodo: DashboardPeriodo | null;
  lastUpdated: Date | null;
  isRefreshing: boolean;
  onRefresh: () => void;
  refreshDisabled?: boolean;
};

function selectedOption(filter: DashboardFilter): DashboardFilterOption {
  if (filter.mode === 'preset') return filter.period;
  if (filter.mode === 'all') return 'todo';
  return 'personalizado';
}

export function DashboardHeader({
  filter,
  onFilterOptionChange,
  customRange,
  onCustomRangeChange,
  periodo,
  lastUpdated,
  isRefreshing,
  onRefresh,
  refreshDisabled = false,
}: DashboardHeaderProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  const range =
    filter.mode === 'all'
      ? t('periodAllRange')
      : periodo
        ? formatPeriodRange(periodo, locale)
        : '';
  const subtitle = range
    ? t('subtitle', { range })
    : isRefreshing
      ? t('subtitleLoading')
      : t('subtitleUnavailable');
  const updatedLabel = lastUpdated
    ? t('lastUpdated', { time: formatTime(locale, lastUpdated) })
    : t('neverUpdated');

  const showCustomRange = filter.mode === 'custom';
  const customRangeValid = isCustomRangeValid(customRange.desde, customRange.hasta);

  function handleOptionChange(_event: MouseEvent<HTMLElement>, value: DashboardFilterOption | null) {
    if (value) onFilterOptionChange(value);
  }

  function handleDateChange(field: keyof DashboardCustomRange) {
    return (event: ChangeEvent<HTMLInputElement>) => {
      onCustomRangeChange({ ...customRange, [field]: event.target.value });
    };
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
            value={selectedOption(filter)}
            exclusive
            size="small"
            onChange={handleOptionChange}
            aria-label={t('periodAriaLabel')}
            sx={{ flexWrap: 'wrap', maxWidth: '100%' }}
          >
            {DASHBOARD_FILTER_OPTIONS.map((option) => (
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
                {t(DASHBOARD_FILTER_LABEL_KEYS[option])}
              </ToggleButton>
            ))}
          </ToggleButtonGroup>

          {showCustomRange ? (
            <Stack spacing={1} alignItems={{ xs: 'flex-start', md: 'flex-end' }}>
              <Stack
                direction="row"
                spacing={1}
                alignItems="center"
                useFlexGap
                flexWrap="wrap"
                sx={{ minWidth: 0 }}
              >
                <TextField
                  type="date"
                  size="small"
                  label={t('dateFrom')}
                  value={customRange.desde}
                  onChange={handleDateChange('desde')}
                  error={!customRangeValid}
                  slotProps={{
                    inputLabel: { shrink: true },
                    htmlInput: { max: customRange.hasta || undefined },
                  }}
                  sx={{ width: 170 }}
                />
                <TextField
                  type="date"
                  size="small"
                  label={t('dateTo')}
                  value={customRange.hasta}
                  onChange={handleDateChange('hasta')}
                  error={!customRangeValid}
                  slotProps={{
                    inputLabel: { shrink: true },
                    htmlInput: { min: customRange.desde || undefined },
                  }}
                  sx={{ width: 170 }}
                />
              </Stack>
              {!customRangeValid ? (
                <Typography variant="caption" color="error" role="alert">
                  {t('customRangeInvalid')}
                </Typography>
              ) : null}
            </Stack>
          ) : null}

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
