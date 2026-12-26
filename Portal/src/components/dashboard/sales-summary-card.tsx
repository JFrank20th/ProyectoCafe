'use client';

import Box from '@mui/material/Box';
import Chip from '@mui/material/Chip';
import LinearProgress from '@mui/material/LinearProgress';
import Stack from '@mui/material/Stack';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';
import { useTheme } from '@mui/material/styles';
import useMediaQuery from '@mui/material/useMediaQuery';
import type { Theme } from '@mui/material/styles';

import { IconCash } from '@tabler/icons-react';

import { PieChart } from '@mui/x-charts/PieChart';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import {
  calculateCollectionPercentage,
  orderPaymentStatuses,
} from '@/lib/dashboard/chart-data';
import {
  formatCop,
  formatInteger,
  formatPercent,
} from '@/lib/dashboard/format';
import type { VentaEstadoPagoDashboard, VentasDashboard } from '@/lib/dashboard/types';

import { SectionCard } from './section-card';

export type SalesSummaryCardProps = {
  data: VentasDashboard;
};

function statusLabelKey(estado: number): string {
  if (estado === 2) return 'paymentPartial';
  if (estado === 3) return 'paymentPaid';
  return 'paymentPending';
}

function statusColor(estado: number, palette: Theme['palette']): string {
  if (estado === 1) return palette.warning.main;
  if (estado === 2) return palette.info.main;
  if (estado === 3) return palette.success.main;
  return palette.text.disabled;
}

type StatBlockProps = {
  label: string;
  value: string;
  fullValue: string;
  hint?: string;
};

function StatBlock({ label, value, fullValue, hint }: StatBlockProps) {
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
      <Tooltip title={fullValue} arrow>
        <Typography
          component="p"
          aria-label={`${label}: ${fullValue}`}
          sx={{
            fontFamily: 'var(--font-brand-display)',
            fontSize: '1.3rem',
            fontWeight: 600,
            lineHeight: 1.2,
            mt: 0.25,
            overflowWrap: 'anywhere',
          }}
        >
          {value}
        </Typography>
      </Tooltip>
      {hint ? (
        <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.25 }}>
          {hint}
        </Typography>
      ) : null}
    </Box>
  );
}

function PaymentStatusDonut({
  rows,
}: {
  rows: readonly VentaEstadoPagoDashboard[];
}) {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const theme = useTheme();
  const reduceMotion = useMediaQuery('(prefers-reduced-motion: reduce)', { noSsr: true });

  const statuses = orderPaymentStatuses(rows);
  const totalVentas = statuses.reduce((total, row) => total + row.cantidad, 0);

  const pieData = statuses.map((row) => ({
    id: `estado-${row.estado}`,
    value: Math.max(0, row.cantidad),
    label: t(statusLabelKey(row.estado)),
    color: statusColor(row.estado, theme.palette),
  }));

  if (statuses.length === 0 || totalVentas === 0) {
    return (
      <Typography variant="body2" color="text.secondary">
        {t('noPaymentStatus')}
      </Typography>
    );
  }

  const ariaLabel = `${t('paymentStatusAriaLabel')}: ${statuses
    .map((row) => `${t(statusLabelKey(row.estado))} ${formatInteger(locale, row.cantidad)}`)
    .join(', ')}`;

  return (
    <Stack spacing={1} sx={{ minWidth: 0 }}>
      <Box
        role="img"
        aria-label={ariaLabel}
        sx={{ position: 'relative', width: '100%', maxWidth: 260, alignSelf: 'center' }}
      >
        <PieChart
          height={180}
          hideLegend
          skipAnimation={reduceMotion}
          margin={{ top: 4, bottom: 4, left: 4, right: 4 }}
          series={[
            {
              id: 'estados-pago',
              data: pieData,
              innerRadius: '58%',
              outerRadius: '92%',
              paddingAngle: 2,
              cornerRadius: 3,
              valueFormatter: (item) =>
                `${formatInteger(locale, item.value)} ${t('salesShort')}`,
            },
          ]}
          slotProps={{ tooltip: { trigger: 'item' } }}
          sx={{ width: '100%' }}
        />
        <Box
          aria-hidden="true"
          sx={{
            position: 'absolute',
            inset: 0,
            display: 'flex',
            flexDirection: 'column',
            alignItems: 'center',
            justifyContent: 'center',
            pointerEvents: 'none',
          }}
        >
          <Typography variant="h6" component="p" sx={{ fontWeight: 700, lineHeight: 1.1 }}>
            {formatInteger(locale, totalVentas)}
          </Typography>
          <Typography variant="caption" color="text.secondary">
            {t('salesShort')}
          </Typography>
        </Box>
      </Box>

      <Stack spacing={0.5}>
        {statuses.map((row) => (
          <Stack
            key={row.estado}
            direction="row"
            spacing={1}
            alignItems="center"
            justifyContent="space-between"
            sx={{ minWidth: 0 }}
          >
            <Stack direction="row" spacing={0.75} alignItems="center" sx={{ minWidth: 0 }}>
              <Box
                aria-hidden="true"
                sx={{
                  width: 9,
                  height: 9,
                  borderRadius: '50%',
                  bgcolor: statusColor(row.estado, theme.palette),
                  flex: '0 0 auto',
                }}
              />
              <Typography variant="body2" sx={{ overflowWrap: 'anywhere' }}>
                {t(statusLabelKey(row.estado))}
              </Typography>
            </Stack>
            <Stack direction="row" spacing={1} alignItems="baseline" sx={{ flex: '0 0 auto' }}>
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {formatInteger(locale, row.cantidad)}
              </Typography>
              <Typography variant="caption" color="text.secondary">
                {formatCop(locale, row.monto)}
              </Typography>
            </Stack>
          </Stack>
        ))}
      </Stack>
    </Stack>
  );
}

export function SalesSummaryCard({ data }: SalesSummaryCardProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  const facturado = data.montoVendido.actual;
  const ticket = data.ticketPromedio.actual;
  const cobros = data.cobrosPeriodo;
  const unidadesObsequiadas = data.unidadesObsequiadas ?? 0;
  const valorListaObsequiado = data.valorListaObsequiado ?? 0;
  const collectionPercentage = calculateCollectionPercentage(
    data.cobradoAcumuladoPeriodo,
    facturado,
  );
  const barValue =
    collectionPercentage === null ? 0 : Math.min(100, Math.max(0, collectionPercentage));
  const collectionLabel = `${t('collectionProgress')}: ${formatCop(
    locale,
    data.cobradoAcumuladoPeriodo,
  )} / ${formatCop(locale, facturado)}`;

  return (
    <SectionCard
      title={t('salesSummaryTitle')}
      subtitle={t('salesSummarySubtitle')}
      icon={<IconCash size={20} />}
      iconColor="primary.main"
      minHeight={300}
    >
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: {
            xs: 'minmax(0, 1fr)',
            md: 'minmax(0, 3fr) minmax(240px, 2fr)',
          },
          alignItems: 'start',
          minWidth: 0,
        }}
      >
        <Stack spacing={2} sx={{ minWidth: 0 }}>
          <Box
            sx={{
              display: 'grid',
              gap: 1.25,
              gridTemplateColumns: {
                xs: 'minmax(0, 1fr)',
                sm: 'repeat(3, minmax(0, 1fr))',
                md: 'repeat(2, minmax(0, 1fr))',
                lg: 'repeat(3, minmax(0, 1fr))',
              },
            }}
          >
            <StatBlock
              label={t('billedAmount')}
              value={formatCop(locale, facturado)}
              fullValue={formatCop(locale, facturado)}
              hint={`${formatInteger(locale, data.cantidadVentas.actual)} ${t('salesShort')}`}
            />
            <StatBlock
              label={t('averageTicket')}
              value={formatCop(locale, ticket)}
              fullValue={formatCop(locale, ticket)}
              hint={t('averageTicketHint')}
            />
            <StatBlock
              label={t('collectionsPeriod')}
              value={formatCop(locale, cobros)}
              fullValue={formatCop(locale, cobros)}
              hint={t('collectionsPeriodHint')}
            />
            <StatBlock
              label={t('giftUnits')}
              value={formatInteger(locale, unidadesObsequiadas)}
              fullValue={formatInteger(locale, unidadesObsequiadas)}
            />
            <StatBlock
              label={t('giftListValue')}
              value={formatCop(locale, valorListaObsequiado)}
              fullValue={formatCop(locale, valorListaObsequiado)}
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
              sx={{ mb: 0.75 }}
            >
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('collectedOfPeriod')}
              </Typography>
              {collectionPercentage !== null ? (
                <Chip
                  size="small"
                  color="success"
                  variant="outlined"
                  label={formatPercent(locale, barValue, 1)}
                />
              ) : null}
            </Stack>

            {collectionPercentage === null ? (
              <Typography variant="body2" color="text.secondary">
                {t('noBillingProgress')}
              </Typography>
            ) : (
              <>
                <LinearProgress
                  variant="determinate"
                  value={barValue}
                  aria-label={collectionLabel}
                  aria-valuetext={collectionLabel}
                  sx={{
                    height: 8,
                    borderRadius: 1,
                    bgcolor: 'action.hover',
                    '& .MuiLinearProgress-bar': {
                      borderRadius: 1,
                      bgcolor: 'success.main',
                    },
                  }}
                />
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{ display: 'block', mt: 0.75, overflowWrap: 'anywhere' }}
                >
                  {t('collectedOfPeriodDetail', {
                    collected: formatCop(locale, data.cobradoAcumuladoPeriodo),
                    billed: formatCop(locale, facturado),
                  })}
                </Typography>
              </>
            )}
          </Box>
        </Stack>

        <Box
          sx={{
            minWidth: 0,
            borderTop: { xs: 1, md: 0 },
            borderLeft: { md: 1 },
            borderColor: 'divider',
            pt: { xs: 2, md: 0 },
            pl: { md: 2 },
          }}
        >
          <Typography variant="subtitle2" component="h3" sx={{ fontWeight: 600, mb: 0.5 }}>
            {t('paymentStatusTitle')}
          </Typography>
          <PaymentStatusDonut rows={data.ventasPorEstadoPago} />
        </Box>
      </Box>
    </SectionCard>
  );
}
