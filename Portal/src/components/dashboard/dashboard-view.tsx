'use client';

import type { ReactNode } from 'react';
import { useState } from 'react';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Tabs from '@mui/material/Tabs';
import Typography from '@mui/material/Typography';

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
import { buildAvailablePresentationBars } from '@/lib/dashboard/chart-data';
import { formatCop, formatInteger, formatKg } from '@/lib/dashboard/format';
import {
  COMPRAS_CAFE_ROUTE,
  HOME_ROUTE,
  INVENTARIO_CAFE_ROUTE,
  VENTAS_ROUTE,
} from '@/lib/routes';
import {
  DEFAULT_DASHBOARD_FILTER,
  getDefaultCustomRange,
  isCustomRangeValid,
  isDashboardPeriod,
  type DashboardFilterOption,
} from '@/lib/dashboard/period';
import {
  DASHBOARD_TAB_DESCRIPTION_KEYS,
  DASHBOARD_TAB_LABEL_KEYS,
  getAvailableDashboardTabs,
  resolveDashboardTab,
  type DashboardTab,
} from '@/lib/dashboard/tabs';
import type { DashboardFilter } from '@/lib/dashboard/types';

import { ClientsSummaryCard } from './clients-summary-card';
import { DashboardAlerts } from './dashboard-alerts';
import { DashboardHeader, type DashboardCustomRange } from './dashboard-header';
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

  const [filter, setFilter] = useState<DashboardFilter>(DEFAULT_DASHBOARD_FILTER);
  const [customRange, setCustomRange] = useState<DashboardCustomRange>(() =>
    getDefaultCustomRange(),
  );
  const [activeTab, setActiveTab] = useState<DashboardTab>('resumen');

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
  } = useDashboardData(filter);

  const periodo =
    ventas.data?.periodo ??
    compras.data?.periodo ??
    inventario.data?.periodo ??
    movimientos.data?.periodo ??
    clientes.data?.periodo ??
    null;

  function handleFilterOptionChange(option: DashboardFilterOption) {
    if (isDashboardPeriod(option)) {
      setFilter({ mode: 'preset', period: option });
      return;
    }

    if (option === 'todo') {
      setFilter({ mode: 'all' });
      return;
    }

    let nextRange = customRange;
    if (filter.mode === 'preset' && periodo) {
      nextRange = { desde: periodo.desde, hasta: periodo.hasta };
      setCustomRange(nextRange);
    }

    if (!isCustomRangeValid(nextRange.desde, nextRange.hasta)) {
      nextRange = getDefaultCustomRange();
      setCustomRange(nextRange);
    }

    setFilter({ mode: 'custom', desde: nextRange.desde, hasta: nextRange.hasta });
  }

  function handleCustomRangeChange(nextRange: DashboardCustomRange) {
    setCustomRange(nextRange);
    if (isCustomRangeValid(nextRange.desde, nextRange.hasta)) {
      setFilter({ mode: 'custom', desde: nextRange.desde, hasta: nextRange.hasta });
    }
  }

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
            value={formatCop(locale, data.montoVendido.actual)}
            valueLabel={`${t('ventasTitle')}: ${formatCop(locale, data.montoVendido.actual)}`}
            rows={[
              {
                label: t('salesCount'),
                value: formatInteger(locale, data.cantidadVentas.actual),
              },
              {
                label: t('ticketPromedio'),
                value: formatCop(locale, data.ticketPromedio.actual),
              },
              {
                label: t('giftUnits'),
                value: formatInteger(locale, data.unidadesObsequiadas ?? 0),
              },
              {
                label: t('giftListValue'),
                value: formatCop(locale, data.valorListaObsequiado ?? 0),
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
            value={formatCop(locale, data.cartera.monto)}
            valueLabel={`${t('carteraTitle')}: ${formatCop(locale, data.cartera.monto)}`}
            rows={[
              {
                label: t('salesWithBalance'),
                value: formatInteger(locale, data.cartera.ventasConSaldo),
              },
              {
                label: t('amountOver30'),
                value: formatCop(locale, data.cartera.montoMayor30Dias),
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
            tone="accent"
            value={formatCop(locale, data.totalComprado.actual)}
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
        const presentationRows = buildAvailablePresentationBars(
          data.existenciasPorPresentacion,
        ).map((row) => ({
          label: row.label || t('noData'),
          value: `${formatInteger(locale, row.paquetes)} ${t('packagesShort')}`,
        }));

        cards.push(
          <KpiCard
            key="inventario"
            title={t('inventarioTitle')}
            icon={<IconPackage size={20} />}
            tone="secondary"
            value={formatInteger(locale, data.totalPaquetes)}
            valueSuffix={t('packagesUnit')}
            valueLabel={`${t('inventarioTitle')}: ${formatInteger(
              locale,
              data.totalPaquetes,
            )} ${t('packagesUnit')}`}
            rows={[
              ...presentationRows,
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

  const availableTabs = getAvailableDashboardTabs(sections);
  const displayTabs: readonly DashboardTab[] =
    authLoading && availableTabs.length === 0 ? ['resumen'] : availableTabs;
  const effectiveTab = resolveDashboardTab(activeTab, displayTabs);

  const showTrend = !authLoading && (sections.ventas || sections.compras);
  const trendLoading =
    (sections.ventas && ventas.loading) || (sections.compras && compras.loading);
  const ventasFailed = sections.ventas && !ventas.loading && ventas.error !== null;
  const comprasFailed = sections.compras && !compras.loading && compras.error !== null;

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

  const pendingAlertsCount = alerts.filter((alert) => alert.severity !== 'success').length;

  return (
    <Stack spacing={2.5} sx={{ width: '100%', minWidth: 0 }}>
      <DashboardHeader
        filter={filter}
        onFilterOptionChange={handleFilterOptionChange}
        customRange={customRange}
        onCustomRangeChange={handleCustomRangeChange}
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
          <Box sx={{ borderBottom: 1, borderColor: 'divider', minWidth: 0 }}>
            <Tabs
              value={effectiveTab}
              onChange={(_event, value: DashboardTab) => setActiveTab(value)}
              variant="scrollable"
              allowScrollButtonsMobile
              aria-label={t('tabsAria')}
              sx={{ minWidth: 0 }}
            >
              {displayTabs.map((tab) => (
                <Tab
                  key={tab}
                  id={`dashboard-tab-${tab}`}
                  aria-controls={`dashboard-panel-${tab}`}
                  value={tab}
                  label={
                    tab === 'resumen' && pendingAlertsCount > 0 ? (
                      <Stack direction="row" spacing={0.75} alignItems="center">
                        <span>{t(DASHBOARD_TAB_LABEL_KEYS[tab])}</span>
                        <Box
                          component="span"
                          role="status"
                          aria-label={t('alertsTabBadgeAria', { count: pendingAlertsCount })}
                          sx={{
                            display: 'inline-flex',
                            alignItems: 'center',
                            justifyContent: 'center',
                            minWidth: 18,
                            height: 18,
                            px: 0.5,
                            borderRadius: 9,
                            bgcolor: 'warning.main',
                            color: 'warning.contrastText',
                            fontSize: 11,
                            fontWeight: 700,
                            lineHeight: 1,
                          }}
                        >
                          {pendingAlertsCount}
                        </Box>
                      </Stack>
                    ) : (
                      t(DASHBOARD_TAB_LABEL_KEYS[tab])
                    )
                  }
                  sx={{
                    '&.Mui-focusVisible': {
                      outline: '2px solid',
                      outlineColor: 'primary.main',
                      outlineOffset: 2,
                    },
                  }}
                />
              ))}
            </Tabs>
          </Box>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{ minWidth: 0, overflowWrap: 'anywhere' }}
          >
            {t(DASHBOARD_TAB_DESCRIPTION_KEYS[effectiveTab])}
          </Typography>

          <Box
            role="tabpanel"
            id={`dashboard-panel-${effectiveTab}`}
            aria-labelledby={`dashboard-tab-${effectiveTab}`}
            sx={{ minWidth: 0 }}
          >
            {effectiveTab === 'resumen' ? (
              <Stack spacing={2.5} sx={{ minWidth: 0 }}>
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
                      gridTemplateColumns: {
                        xs: 'minmax(0, 1fr)',
                        lg: 'repeat(2, minmax(0, 1fr))',
                      },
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
                  </Box>
                ) : null}

                {alerts.length > 0 ? <DashboardAlerts alerts={alerts} /> : null}
              </Stack>
            ) : null}

            {effectiveTab === 'ventas' ? (
              <Stack spacing={2} sx={{ minWidth: 0 }}>
                {ventas.loading ? <DashboardSectionSkeleton height={320} rows={4} /> : null}

                {!ventas.loading && ventas.error ? (
                  <SectionError
                    title={t('salesSummaryTitle')}
                    message={t('errorLoading')}
                    retryLabel={t('retry')}
                    onRetry={refresh}
                  />
                ) : null}

                {!ventas.loading && !ventas.error && ventas.forbidden ? (
                  <EmptyState
                    title={t('forbidden')}
                    description={t('forbiddenDescription')}
                    icon={<IconLock size={36} />}
                  />
                ) : null}

                {!ventas.loading && !ventas.error && !ventas.forbidden && ventas.data ? (
                  <Box
                    sx={{
                      display: 'grid',
                      gap: 2,
                      gridTemplateColumns: {
                        xs: 'minmax(0, 1fr)',
                        lg: 'repeat(2, minmax(0, 1fr))',
                      },
                      '& > *': { minWidth: 0 },
                    }}
                  >
                    <Box sx={{ gridColumn: '1 / -1' }}>
                      <SalesSummaryCard data={ventas.data} />
                    </Box>
                    <TopClientsTable rows={ventas.data.topClientes} />
                    <TopProductsChart rows={ventas.data.topProductos} />
                    <Box sx={{ gridColumn: '1 / -1' }}>
                      <RecentSalesTable rows={ventas.data.ventasRecientes} />
                    </Box>
                  </Box>
                ) : null}
              </Stack>
            ) : null}

            {effectiveTab === 'compras' ? (
              <Stack spacing={2} sx={{ minWidth: 0 }}>
                {purchasesLoading ? <DashboardSectionSkeleton height={320} rows={4} /> : null}

                {!compras.loading && compras.error ? (
                  <SectionError
                    title={t('purchasesSummaryTitle')}
                    message={t('errorLoading')}
                    retryLabel={t('retry')}
                    onRetry={refresh}
                  />
                ) : null}

                {!compras.loading && !compras.error && compras.forbidden ? (
                  <EmptyState
                    title={t('forbidden')}
                    description={t('forbiddenDescription')}
                    icon={<IconLock size={36} />}
                  />
                ) : null}

                {purchasesData ? (
                  <>
                    <PurchasesSummaryCard data={purchasesData} />
                    <PurchasesByTypeChart rows={purchasesData.comprasPorTipo} />
                    <RecentPurchasesTable rows={purchasesData.comprasRecientes} />
                  </>
                ) : null}
              </Stack>
            ) : null}

            {effectiveTab === 'inventario' ? (
              <Stack spacing={2} sx={{ minWidth: 0 }}>
                {inventoryLoading ? <DashboardSectionSkeleton height={320} rows={4} /> : null}

                {!inventario.loading && inventario.error ? (
                  <SectionError
                    title={t('inventorySummaryTitle')}
                    message={t('errorLoading')}
                    retryLabel={t('retry')}
                    onRetry={refresh}
                  />
                ) : null}

                {!inventario.loading && !inventario.error && inventario.forbidden ? (
                  <EmptyState
                    title={t('forbidden')}
                    description={t('forbiddenDescription')}
                    icon={<IconLock size={36} />}
                  />
                ) : null}

                {inventoryData ? (
                  <>
                    <InventoryByPresentationChart
                      rows={inventoryData.existenciasPorPresentacion}
                    />
                    <Box
                      sx={{
                        display: 'grid',
                        gap: 2,
                        gridTemplateColumns: {
                          xs: 'minmax(0, 1fr)',
                          lg: 'minmax(0, 5fr) minmax(0, 7fr)',
                        },
                        '& > *': { minWidth: 0 },
                      }}
                    >
                      <InventorySummaryCard data={inventoryData} />
                      <ExpiringLotsTable
                        vencidos={inventoryData.lotesVencidos}
                        porVencer={inventoryData.lotesPorVencer}
                      />
                    </Box>
                  </>
                ) : null}

                {movementsLoading && !inventoryLoading ? (
                  <DashboardSectionSkeleton height={260} rows={3} />
                ) : null}

                {movementsData ? (
                  <RecentMovementsTable rows={movementsData.movimientosRecientes} />
                ) : null}
              </Stack>
            ) : null}

            {effectiveTab === 'clientes' ? (
              <Stack spacing={2} sx={{ minWidth: 0 }}>
                {clientes.loading ? <DashboardSectionSkeleton height={260} rows={3} /> : null}

                {!clientes.loading && clientes.error ? (
                  <SectionError
                    title={t('clientesTitle')}
                    message={t('errorLoading')}
                    retryLabel={t('retry')}
                    onRetry={refresh}
                  />
                ) : null}

                {!clientes.loading && !clientes.error && clientes.forbidden ? (
                  <EmptyState
                    title={t('forbidden')}
                    description={t('forbiddenDescription')}
                    icon={<IconLock size={36} />}
                  />
                ) : null}

                {clientsData ? <ClientsSummaryCard data={clientsData} /> : null}
              </Stack>
            ) : null}
          </Box>
        </>
      )}
    </Stack>
  );
}
