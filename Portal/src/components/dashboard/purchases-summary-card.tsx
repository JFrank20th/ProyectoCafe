'use client';

import Link from 'next/link';

import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Chip from '@mui/material/Chip';
import LinearProgress from '@mui/material/LinearProgress';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';

import { IconCoffee, IconDroplet, IconTruckDelivery, IconUsers } from '@tabler/icons-react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { accentForegroundSx } from '@/theme/berry/soft-accent';
import { buildDryingProgress } from '@/lib/dashboard/chart-data';
import {
  formatCop,
  formatDate,
  formatInteger,
  formatKg,
  formatPercent,
} from '@/lib/dashboard/format';
import type { ComprasDashboard } from '@/lib/dashboard/types';
import { COMPRAS_CAFE_ROUTE } from '@/lib/routes';

import { SectionCard } from './section-card';

export type PurchasesSummaryCardProps = {
  data: ComprasDashboard;
};

type StatBlockProps = {
  label: string;
  value: string;
  fullValue: string;
  hint?: string;
  highlighted?: boolean;
};

function StatBlock({ label, value, fullValue, hint, highlighted = false }: StatBlockProps) {
  return (
    <Box
      sx={{
        minWidth: 0,
        border: highlighted ? 2 : 1,
        borderColor: highlighted ? 'accent.main' : 'divider',
        borderRadius: 1,
        px: 1.5,
        py: 1.25,
        bgcolor: 'background.default',
      }}
    >
      <Typography
        variant="caption"
        color={highlighted ? 'text.primary' : 'text.secondary'}
        sx={{ display: 'block', fontWeight: highlighted ? 600 : 400 }}
      >
        {label}
      </Typography>
      <Tooltip title={fullValue} arrow>
        <Typography
          component="p"
          aria-label={`${label}: ${fullValue}`}
          sx={{
            fontFamily: 'var(--font-brand-display)',
            fontSize: highlighted ? '1.5rem' : '1.2rem',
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

export function PurchasesSummaryCard({ data }: PurchasesSummaryCardProps) {
  const t = useTranslations('dashboard');
  const locale = useLocale();

  const drying = buildDryingProgress(data.secado.completadas, data.secado.pendientes);
  const dryingLabel = `${t('dryingProgress')}: ${formatInteger(
    locale,
    drying.completadas,
  )} / ${formatInteger(locale, drying.total)}`;
  const pendingItems = data.secado.items;

  const { sortedRows: sortedTopCaficultores, sortProps: farmerSortProps } =
    useTableSort(data.topCaficultores, {
      caficultor: (row) => row.nombre,
      compras: (row) => row.compras,
      kg: (row) => row.kg,
      total: (row) => row.total,
    });

  return (
    <SectionCard
      title={t('purchasesSummaryTitle')}
      subtitle={t('purchasesSummarySubtitle')}
      icon={<IconTruckDelivery size={20} />}
      iconColor="accent.main"
      tooltip={t('purchasesTooltip')}
      tooltipLabel={t('formulaLabel')}
      action={
        <Link href={COMPRAS_CAFE_ROUTE} style={{ textDecoration: 'none' }}>
          <Button size="small" variant="outlined" aria-label={t('recentPurchasesViewAllAria')}>
            {t('recentPurchasesViewAll')}
          </Button>
        </Link>
      }
      minHeight={360}
    >
      <Box
        sx={{
          display: 'grid',
          gap: 2,
          gridTemplateColumns: {
            xs: 'minmax(0, 1fr)',
            lg: 'minmax(0, 3fr) minmax(260px, 2fr)',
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
                sm: 'repeat(2, minmax(0, 1fr))',
              },
            }}
          >
            <StatBlock
              label={t('totalPurchased')}
              value={formatCop(locale, data.totalComprado.actual)}
              fullValue={formatCop(locale, data.totalComprado.actual)}
            />
            <StatBlock
              label={t('purchasesCount')}
              value={formatInteger(locale, data.cantidadCompras.actual)}
              fullValue={formatInteger(locale, data.cantidadCompras.actual)}
            />
            <StatBlock
              label={t('kgPurchased')}
              value={formatKg(locale, data.kgComprados.actual)}
              fullValue={formatKg(locale, data.kgComprados.actual)}
            />
            <StatBlock
              label={t('averagePricePerKg')}
              value={formatCop(locale, data.precioPromedioKg)}
              fullValue={`${formatCop(locale, data.precioPromedioKg)} ${t('perKg')}`}
              hint={t('averagePricePerKgHint')}
            />
            <StatBlock
              label={t('farmersWithPurchases')}
              value={formatInteger(locale, data.caficultoresConComprasPeriodo)}
              fullValue={formatInteger(locale, data.caficultoresConComprasPeriodo)}
            />
          </Box>

          <Box
            sx={{
              borderTop: 1,
              borderColor: 'divider',
              pt: 2,
              minWidth: 0,
            }}
          >
            <Stack direction="row" spacing={0.75} alignItems="center" sx={{ mb: 1 }}>
              <Box aria-hidden="true" sx={(theme) => ({ ...accentForegroundSx(theme), display: 'flex' })}>
                <IconCoffee size={18} />
              </Box>
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('receivedByProcessTitle')}
              </Typography>
            </Stack>

            {data.kgRecibidosPorProceso.length === 0 ? (
              <Typography variant="body2" color="text.secondary" sx={{ mb: 1.25 }}>
                {t('receivedByProcessEmpty')}
              </Typography>
            ) : (
              <Box
                sx={{
                  display: 'grid',
                  gap: 1.25,
                  gridTemplateColumns: {
                    xs: 'minmax(0, 1fr)',
                    sm: 'repeat(3, minmax(0, 1fr))',
                  },
                  mb: 1.25,
                }}
              >
                {data.kgRecibidosPorProceso.map((row) => (
                  <StatBlock
                    key={row.proceso}
                    label={row.proceso}
                    value={formatKg(locale, row.kg)}
                    fullValue={formatKg(locale, row.kg)}
                  />
                ))}
              </Box>
            )}

            <StatBlock
              label={t('totalDryKg')}
              value={formatKg(locale, data.totalKgSecos)}
              fullValue={formatKg(locale, data.totalKgSecos)}
              hint={t('totalDryKgHint')}
              highlighted
            />
          </Box>

          <Box
            sx={{
              borderTop: 1,
              borderColor: 'divider',
              pt: 2,
              minWidth: 0,
            }}
          >
            <Stack direction="row" spacing={0.75} alignItems="center" sx={{ mb: 1 }}>
              <Box aria-hidden="true" sx={(theme) => ({ ...accentForegroundSx(theme), display: 'flex' })}>
                <IconCoffee size={18} />
              </Box>
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('rawMaterialTitle')}
              </Typography>
            </Stack>

            <Box
              sx={{
                display: 'grid',
                gap: 1.25,
                gridTemplateColumns: {
                  xs: 'minmax(0, 1fr)',
                  sm: 'repeat(2, minmax(0, 1fr))',
                  lg: 'repeat(3, minmax(0, 1fr))',
                },
              }}
            >
              <StatBlock
                label={t('rawMaterialAvailable')}
                value={formatKg(locale, data.kgMateriaPrimaDisponible)}
                fullValue={formatKg(locale, data.kgMateriaPrimaDisponible)}
                hint={t('rawMaterialAvailableHint')}
              />
              <StatBlock
                label={t('rawMaterialConsumed')}
                value={formatKg(locale, data.kgMateriaPrimaConsumidaPeriodo)}
                fullValue={formatKg(locale, data.kgMateriaPrimaConsumidaPeriodo)}
                hint={t('rawMaterialConsumedHint')}
              />
              <StatBlock
                label={t('rawMaterialDriedPeriod')}
                value={formatKg(locale, data.kgSecadosPeriodo)}
                fullValue={formatKg(locale, data.kgSecadosPeriodo)}
                hint={t('rawMaterialDriedPeriodHint')}
              />
              <StatBlock
                label={t('pendingDryingPurchases')}
                value={formatInteger(locale, data.comprasPendientesSecado)}
                fullValue={formatInteger(locale, data.comprasPendientesSecado)}
                hint={t('pendingDryingPurchasesHint')}
              />
              <StatBlock
                label={t('pendingDryingKg')}
                value={formatKg(locale, data.kgPendientesSecado)}
                fullValue={formatKg(locale, data.kgPendientesSecado)}
                hint={t('pendingDryingKgHint')}
              />
            </Box>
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
              <Stack direction="row" spacing={0.75} alignItems="center">
                <Box aria-hidden="true" sx={(theme) => ({ ...accentForegroundSx(theme), display: 'flex' })}>
                  <IconDroplet size={18} />
                </Box>
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  {t('dryingProgress')}
                </Typography>
              </Stack>
              {drying.percentage !== null ? (
                <Chip
                  size="small"
                  color="warning"
                  variant="outlined"
                  label={formatPercent(locale, drying.percentage, 1)}
                />
              ) : null}
            </Stack>

            {drying.percentage === null ? (
              <Typography variant="body2" color="text.secondary">
                {t('dryingNoData')}
              </Typography>
            ) : (
              <>
                <LinearProgress
                  variant="determinate"
                  value={Math.min(100, Math.max(0, drying.percentage))}
                  aria-label={dryingLabel}
                  aria-valuetext={dryingLabel}
                  sx={{
                    height: 8,
                    borderRadius: 1,
                    bgcolor: 'action.hover',
                    '& .MuiLinearProgress-bar': {
                      borderRadius: 1,
                      bgcolor: 'accent.main',
                    },
                  }}
                />
                <Typography
                  variant="caption"
                  color="text.secondary"
                  sx={{ display: 'block', mt: 0.75 }}
                >
                  {t('dryingProgressDetail', {
                    completed: formatInteger(locale, drying.completadas),
                    total: formatInteger(locale, drying.total),
                  })}
                </Typography>
              </>
            )}

            <Stack direction="row" spacing={1} alignItems="baseline" sx={{ mt: 1.5, mb: 0.5 }}>
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('dryingPendingTitle')}
              </Typography>
              {data.secado.pendientes > 0 ? (
                <Typography variant="caption" color="text.secondary">
                  {`${formatInteger(locale, data.secado.pendientes)} · ${t(
                    'dryingPendingKg',
                  )}: ${formatKg(locale, data.secado.kgPendientes)}`}
                </Typography>
              ) : null}
            </Stack>

            {pendingItems.length === 0 ? (
              <Typography variant="body2" color="text.secondary">
                {t('dryingPendingEmpty')}
              </Typography>
            ) : (
              <Stack spacing={0.75}>
                {pendingItems.map((item) => (
                  <Stack
                    key={item.compraId}
                    direction={{ xs: 'column', sm: 'row' }}
                    spacing={{ xs: 0.25, sm: 1 }}
                    justifyContent="space-between"
                    alignItems={{ xs: 'flex-start', sm: 'baseline' }}
                    sx={{ minWidth: 0 }}
                  >
                    <Typography
                      variant="body2"
                      sx={{ minWidth: 0, overflowWrap: 'anywhere' }}
                    >
                      {`#${item.numero} · ${item.caficultor}`}
                    </Typography>
                    <Typography
                      variant="caption"
                      color="text.secondary"
                      sx={{ flex: '0 0 auto', whiteSpace: 'nowrap' }}
                    >
                      {`${formatKg(locale, item.kg)} · ${formatDate(locale, item.fecha)}`}
                    </Typography>
                  </Stack>
                ))}
              </Stack>
            )}
          </Box>

          <Typography variant="caption" color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>
            {t('rawMaterialNote')}
          </Typography>
        </Stack>

        <Box
          sx={{
            minWidth: 0,
            borderTop: { xs: 1, lg: 0 },
            borderLeft: { lg: 1 },
            borderColor: 'divider',
            pt: { xs: 2, lg: 0 },
            pl: { lg: 2 },
          }}
        >
          <Stack direction="row" spacing={0.75} alignItems="center" sx={{ mb: 0.75 }}>
            <Box aria-hidden="true" sx={(theme) => ({ ...accentForegroundSx(theme), display: 'flex' })}>
              <IconUsers size={18} />
            </Box>
            <Typography variant="body2" sx={{ fontWeight: 600 }}>
              {t('topFarmersTitle')}
            </Typography>
          </Stack>
          <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1 }}>
            {t('topFarmersSubtitle')}
          </Typography>

          {data.topCaficultores.length === 0 ? (
            <Typography variant="body2" color="text.secondary">
              {t('noTopFarmers')}
            </Typography>
          ) : (
            <TableContainer
              tabIndex={0}
              role="region"
              aria-label={t('topFarmersTitle')}
              sx={{ overflowX: 'auto', minWidth: 0 }}
            >
              <Table size="small" aria-label={t('topFarmersTitle')} sx={{ minWidth: 340 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell scope="col" {...farmerSortProps('caficultor')}>{t('farmerColumn')}</SortableTableCell>
                    <SortableTableCell scope="col" align="right" {...farmerSortProps('compras')}>
                      {t('purchasesColumn')}
                    </SortableTableCell>
                    <SortableTableCell scope="col" align="right" {...farmerSortProps('kg')}>
                      {t('kgColumn')}
                    </SortableTableCell>
                    <SortableTableCell scope="col" align="right" {...farmerSortProps('total')}>
                      {t('totalColumn')}
                    </SortableTableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedTopCaficultores.map((row) => (
                    <TableRow key={row.caficultorId} hover>
                      <TableCell sx={{ maxWidth: 160, overflowWrap: 'anywhere' }}>
                        {row.nombre}
                      </TableCell>
                      <TableCell align="right">{formatInteger(locale, row.compras)}</TableCell>
                      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                        {formatKg(locale, row.kg)}
                      </TableCell>
                      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                        {formatCop(locale, row.total)}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </TableContainer>
          )}
        </Box>
      </Box>
    </SectionCard>
  );
}
