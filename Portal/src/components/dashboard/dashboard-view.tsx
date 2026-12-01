'use client';

import type { ReactNode } from 'react';
import { useState } from 'react';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';

import {
  IconCash,
  IconLock,
  IconPackage,
  IconShoppingCart,
  IconTruckDelivery,
  IconUsers,
} from '@tabler/icons-react';

import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { useDashboardData } from '@/hooks/useDashboardData';
import { useAuth } from '@/lib/auth/AuthProvider';
import { buildDashboardAlerts } from '@/lib/dashboard/alerts';
import {
  formatCop,
  formatCopCompact,
  formatInteger,
  formatKg,
} from '@/lib/dashboard/format';
import {
  COMPRAS_CAFE_ROUTE,
  HOME_ROUTE,
  INVENTARIO_CAFE_ROUTE,
  VENTAS_ROUTE,
} from '@/lib/routes';
import { DEFAULT_DASHBOARD_PERIOD } from '@/lib/dashboard/period';
import type { DashboardPeriod } from '@/lib/dashboard/types';

import { ClientsSummaryCard } from './clients-summary-card';
import { DashboardAlerts } from './dashboard-alerts';
import { DashboardHeader } from './dashboard-header';
import { DashboardKpiSkeleton, DashboardSectionSkeleton } from './dashboard-skeletons';
import { EmptyState } from './empty-state';
import { ExpiringLotsTable } from './expiring-lots-table';
import { InventoryByPresentationChart } from './inventory-by-presentation-chart';
import { InventorySummaryCard } from './inventory-summary-card';
import { KpiCard } from './kpi-card';
import { PurchasesByTypeChart } from './purchases-by-type-chart';
import { PurchasesSummaryCard } from './purchases-summary-card';
import { RecentMovementsTable } from './recent-movements-table';
import { RecentPurchasesTable } from './recent-purchases-table';
import { RecentSalesTable } from './recent-sales-table';
import { SalesSummaryCard } from './sales-summary-card';
import { SalesTrendChart } from './sales-trend-chart';
import { SectionError } from './section-error';
import { TopClientsTable } from './top-clients-table';
import { TopProductsChart } from './top-products-chart';

export function DashboardView() {
  const t = useTranslations('dashboard');
  const locale = useLocale();
  const { isLoading: authLoading } = useAuth();

  const [period, setPeriod] = useState<DashboardPeriod>(DEFAULT_DASHBOARD_PERIOD);

  const {
    ventas,
    compras,
    inventario,
    movimientos,
    clientes,
    sections,
    hasSections,
    isLoading,
    lastUpdated,
    refresh,
  } = useDashboardData(period);

  const periodo =
    ventas.data?.periodo ??
    compras.data?.periodo ??
    inventario.data?.periodo ??
    movimientos.data?.periodo ??
    clientes.data?.periodo ??
    null;

  const cards: ReactNode[] = [];

  if (authLoading) {
    for (let index = 0; index < 4; index += 1) {
      cards.push(<DashboardKpiSkeleton key={`auth-skeleton-${index}`} />);
    }
  }

  if (sections.ventas) {
    if (ventas.loading) {
      cards.push(<DashboardKpiSkeleton key="ventas-skeleton" />);
      cards.push(<DashboardKpiSkeleton key="cartera-skeleton" />);
    } else if (ventas.error) {
      cards.push(
        <SectionError
          key="ventas-error"
          title={t('ventasTitle')}
          message={t('errorLoading')}
          retryLabel={t('retry')}
          onRetry={refresh}
          sx={{ gridColumn: { xs: 'span 1', sm: 'span 2' } }}
        />,
      );
    } else if (ventas.forbidden) {
      cards.push(
        <EmptyState
          key="ventas-forbidden"
          title={t('forbidden')}
          description={t('forbiddenDescription')}
          icon={<IconLock size={36} />}
          sx={{ gridColumn: { xs: 'span 1', sm: 'span 2' } }}
        />,
      );
    } else if (ventas.data) {
      const data = ventas.data;

      if (data.cantidadVentas.actual === 0) {
        cards.push(
          <EmptyState
            key="ventas-empty"
            title={t('ventasTitle')}
            description={t('emptyVentas')}
            actionLabel={t('viewModule')}
            actionHref={VENTAS_ROUTE}
            icon={<IconShoppingCart size={36} />}
          />,
        );
      } else {
        cards.push(
          <KpiCard
            key="ventas"
            title={t('ventasTitle')}
            icon={<IconShoppingCart size={20} />}
            tone="primary"
            value={formatCopCompact(locale, data.montoVendido.actual)}
            valueLabel={`${t('ventasTitle')}: ${formatCop(locale, data.montoVendido.actual)}`}
            rows={[
              {
                label: t('salesCount'),
                value: formatInteger(locale, data.cantidadVentas.actual),
              },
              {
                label: t('ticketPromedio'),
                value: formatCopCompact(locale, data.ticketPromedio.actual),
              },
            ]}
            metric={data.montoVendido}
            formula={t('formulaVentas')}
          />,
        );
      }

      if (data.cartera.monto === 0 && data.cartera.ventasConSaldo === 0) {
        cards.push(
          <EmptyState
            key="cartera-empty"
            title={t('carteraTitle')}
            description={t('emptyCartera')}
            actionLabel={t('viewModule')}
            actionHref={VENTAS_ROUTE}
            icon={<IconCash size={36} />}
          />,
        );
      } else {
        cards.push(
          <KpiCard
            key="cartera"
            title={t('carteraTitle')}
            icon={<IconCash size={20} />}
            tone="warning"
            value={formatCopCompact(locale, data.cartera.monto)}
            valueLabel={`${t('carteraTitle')}: ${formatCop(locale, data.cartera.monto)}`}
            rows={[
              {
                label: t('salesWithBalance'),
                value: formatInteger(locale, data.cartera.ventasConSaldo),
              },
              {
                label: t('amountOver30'),
                value: formatCopCompact(locale, data.cartera.montoMayor30Dias),
              },
            ]}
            formula={t('formulaCartera')}
          />,
        );
      }
    }
  }

  if (sections.compras) {
    if (compras.loading) {
      cards.push(<DashboardKpiSkeleton key="compras-skeleton" />);
    } else if (compras.error) {
      cards.push(
        <SectionError
          key="compras-error"
          title={t('comprasTitle')}
          message={t('errorLoading')}
          retryLabel={t('retry')}
          onRetry={refresh}
        />,
      );
    } else if (compras.forbidden) {
      cards.push(
        <EmptyState
          key="compras-forbidden"
          title={t('forbidden')}
          description={t('forbiddenDescription')}
          icon={<IconLock size={36} />}
        />,
      );
    } else if (compras.data) {
      const data = compras.data;

      if (data.cantidadCompras.actual === 0) {
        cards.push(
          <EmptyState
            key="compras-empty"
            title={t('comprasTitle')}
            description={t('emptyCompras')}
            actionLabel={t('viewModule')}
            actionHref={COMPRAS_CAFE_ROUTE}
            icon={<IconTruckDelivery size={36} />}
          />,
        );
      } else {
        cards.push(
          <KpiCard
            key="compras"
            title={t('comprasTitle')}
            icon={<IconTruckDelivery size={20} />}
            tone="warning"
            value={formatCopCompact(locale, data.totalComprado.actual)}
            valueLabel={`${t('comprasTitle')}: ${formatCop(locale, data.totalComprado.actual)}`}
            rows={[
              {
                label: t('purchasesCount'),
                value: formatInteger(locale, data.cantidadCompras.actual),
              },
              {
                label: t('kgPurchased'),
                value: formatKg(locale, data.kgComprados.actual),
              },
            ]}
            metric={data.totalComprado}
            neutralVariation
            formula={t('formulaCompras')}
          />,
        );
      }
    }
  }

  if (sections.inventario) {
    if (inventario.loading) {
      cards.push(<DashboardKpiSkeleton key="inventario-skeleton" />);
    } else if (inventario.error) {
      cards.push(
        <SectionError
          key="inventario-error"
          title={t('inventarioTitle')}
          message={t('errorLoading')}
          retryLabel={t('retry')}
          onRetry={refresh}
        />,
      );
    } else if (inventario.forbidden) {
      cards.push(
        <EmptyState
          key="inventario-forbidden"
          title={t('forbidden')}
          description={t('forbiddenDescription')}
          icon={<IconLock size={36} />}
        />,
      );
    } else if (inventario.data) {
      const data = inventario.data;

      if (
        data.totalPaquetes === 0 &&
        data.totalPesoNetoKg === 0 &&
        data.lotesActivos === 0
      ) {
        cards.push(
          <EmptyState
            key="inventario-empty"
            title={t('inventarioTitle')}
            description={t('emptyInventario')}
            actionLabel={t('viewModule')}
            actionHref={INVENTARIO_CAFE_ROUTE}
            icon={<IconPackage size={36} />}
          />,
        );
      } else {
        cards.push(
          <KpiCard
            key="inventario"
            title={t('inventarioTitle')}
            icon={<IconPackage size={20} />}
            tone="secondary"
            value={formatKg(locale, data.totalPesoNetoKg)}
            valueLabel={`${t('inventarioTitle')}: ${formatKg(locale, data.totalPesoNetoKg)}`}
            rows={[
              {
                label: t('packages'),
                value: formatInteger(locale, data.totalPaquetes),
              },
              {
                label: t('activeLots'),
                value: formatInteger(locale, data.lotesActivos),
              },
            ]}
            formula={t('formulaInventario')}
          />,
        );
      }
    }
  }

  if (sections.clientes) {
    if (clientes.loading) {
      cards.push(<DashboardKpiSkeleton key="clientes-skeleton" />);
    } else if (clientes.error) {
      cards.push(
        <SectionError
          key="clientes-error"
          title={t('clientesTitle')}
          message={t('errorLoading')}
          retryLabel={t('retry')}
          onRetry={refresh}
        />,
      );
    } else if (clientes.forbidden) {
      cards.push(
        <EmptyState
          key="clientes-forbidden"
          title={t('forbidden')}
          description={t('forbiddenDescription')}
          icon={<IconLock size={36} />}
        />,
      );
    } else if (clientes.data) {
      const data = clientes.data;

      if (data.activos === 0 && data.nuevosPeriodo === 0) {
        cards.push(
          <EmptyState
            key="clientes-empty"
            title={t('clientesTitle')}
            description={t('emptyClientes')}
            actionLabel={t('viewModule')}
            actionHref={VENTAS_ROUTE}
            icon={<IconUsers size={36} />}
          />,
        );
      } else {
        cards.push(
          <KpiCard
            key="clientes"
            title={t('clientesTitle')}
            icon={<IconUsers size={20} />}
            tone="info"
            value={formatInteger(locale, data.activos)}
            valueLabel={`${t('activeClients')}: ${formatInteger(locale, data.activos)}`}
            rows={[
              {
                label: t('newClients'),
                value: formatInteger(locale, data.nuevosPeriodo),
              },
            ]}
            formula={t('formulaClientes')}
          />,
        );
      }
    }
  }

  const showNoModules = !authLoading && !hasSections;

  const showTrend = !authLoading && (sections.ventas || sections.compras);
  const trendLoading =
    (sections.ventas && ventas.loading) || (sections.compras && compras.loading);
  const ventasFailed = sections.ventas && !ventas.loading && ventas.error !== null;
  const comprasFailed = sections.compras && !compras.loading && compras.error !== null;

  const showSalesVisuals =
    !authLoading && sections.ventas && !ventas.loading && !ventas.error && Boolean(ventas.data);
  const salesLoading = !authLoading && sections.ventas && ventas.loading;
  const salesFailed = !authLoading && sections.ventas && !ventas.loading && Boolean(ventas.error);

  const purchasesData =
    !authLoading && sections.compras && !compras.loading && !compras.error && compras.data
      ? compras.data
      : null;
  const purchasesLoading = !authLoading && sections.compras && compras.loading;

  const inventoryData =
    !authLoading && sections.inventario && !inventario.loading && !inventario.error && inventario.data
      ? inventario.data
      : null;
  const inventoryLoading = !authLoading && sections.inventario && inventario.loading;

  const movementsData =
    !authLoading &&
    sections.movimientos &&
    !movimientos.loading &&
    !movimientos.error &&
    movimientos.data
      ? movimientos.data
      : null;
  const movementsLoading = !authLoading && sections.movimientos && movimientos.loading;

  const clientsData =
    !authLoading && sections.clientes && !clientes.loading && !clientes.error && clientes.data
      ? clientes.data
      : null;

  const alerts =
    !authLoading && !isLoading
      ? buildDashboardAlerts({
          locale,
          ventas: sections.ventas && !ventas.error ? ventas.data : null,
          compras: sections.compras && !compras.error ? compras.data : null,
          inventario: sections.inventario && !inventario.error ? inventario.data : null,
        })
      : [];

  return (
    <Stack spacing={2.5} sx={{ width: '100%', minWidth: 0 }}>
      <DashboardHeader
        period={period}
        onPeriodChange={setPeriod}
        periodo={periodo}
        lastUpdated={lastUpdated}
        isRefreshing={isLoading}
        onRefresh={refresh}
        refreshDisabled={authLoading || !hasSections}
      />

      {showNoModules ? (
        <EmptyState
          title={t('noModules')}
          description={t('noModulesDescription')}
          actionLabel={t('backHome')}
          actionHref={HOME_ROUTE}
          icon={<IconLock size={40} />}
          compact={false}
        />
      ) : (
        <>
          <Box
            sx={{
              display: 'grid',
              gap: 2,
              gridTemplateColumns: {
                xs: 'minmax(0, 1fr)',
                sm: 'repeat(2, minmax(0, 1fr))',
                lg: 'repeat(4, minmax(0, 1fr))',
              },
              '& > *': { minWidth: 0 },
            }}
          >
            {cards}
            {!authLoading && cards.length === 0 ? (
              <Box sx={{ gridColumn: '1 / -1' }}>
                <EmptyState
                  title={t('noIndicators')}
                  description={t('noIndicatorsDescription')}
                  icon={<IconLock size={40} />}
                  compact={false}
                />
              </Box>
            ) : null}
          </Box>

          {showTrend || salesLoading || salesFailed ? (
            <Box
              sx={{
                display: 'grid',
                gap: 2,
                gridTemplateColumns: { xs: 'minmax(0, 1fr)', lg: 'repeat(2, minmax(0, 1fr))' },
                '& > *': { minWidth: 0 },
              }}
            >
              {showTrend ? (
                <Box sx={{ gridColumn: '1 / -1' }}>
                  <SalesTrendChart
                    periodo={periodo}
                    ventas={sections.ventas ? (ventas.data?.serie ?? null) : null}
                    compras={sections.compras ? (compras.data?.serie ?? null) : null}
                    loading={Boolean(trendLoading)}
                    ventasFailed={Boolean(ventasFailed)}
                    comprasFailed={Boolean(comprasFailed)}
                    onRetry={refresh}
                  />
                </Box>
              ) : null}

              {salesLoading ? (
                <Box sx={{ gridColumn: '1 / -1' }}>
                  <DashboardSectionSkeleton height={320} rows={4} />
                </Box>
              ) : null}

              {salesFailed ? (
                <Box sx={{ gridColumn: '1 / -1' }}>
                  <SectionError
                    title={t('salesSummaryTitle')}
                    message={t('errorLoading')}
                    retryLabel={t('retry')}
                    onRetry={refresh}
                  />
                </Box>
              ) : null}

              {showSalesVisuals && ventas.data ? (
                <>
                  <Box sx={{ gridColumn: '1 / -1' }}>
                    <SalesSummaryCard data={ventas.data} />
                  </Box>
                  <TopClientsTable rows={ventas.data.topClientes} />
                  <TopProductsChart rows={ventas.data.topProductos} />
                  <Box sx={{ gridColumn: '1 / -1' }}>
                    <RecentSalesTable rows={ventas.data.ventasRecientes} />
                  </Box>
                </>
              ) : null}
            </Box>
          ) : null}

          {alerts.length > 0 ? <DashboardAlerts alerts={alerts} /> : null}

          {purchasesLoading ? <DashboardSectionSkeleton height={320} rows={4} /> : null}

          {purchasesData ? (
            <Stack spacing={2} sx={{ minWidth: 0 }}>
              <PurchasesSummaryCard data={purchasesData} />
              <PurchasesByTypeChart rows={purchasesData.comprasPorTipo} />
              <RecentPurchasesTable rows={purchasesData.comprasRecientes} />
            </Stack>
          ) : null}

          {inventoryLoading ? <DashboardSectionSkeleton height={320} rows={4} /> : null}

          {inventoryData ? (
            <Stack spacing={2} sx={{ minWidth: 0 }}>
              <InventorySummaryCard data={inventoryData} />
              <InventoryByPresentationChart rows={inventoryData.existenciasPorPresentacion} />
              <ExpiringLotsTable
                vencidos={inventoryData.lotesVencidos}
                porVencer={inventoryData.lotesPorVencer}
              />
            </Stack>
          ) : null}

          {movementsLoading && !inventoryLoading ? (
            <DashboardSectionSkeleton height={260} rows={3} />
          ) : null}

          {movementsData ? (
            <RecentMovementsTable rows={movementsData.movimientosRecientes} />
          ) : null}

          {clientsData ? <ClientsSummaryCard data={clientsData} /> : null}
        </>
      )}
    </Stack>
  );
}
