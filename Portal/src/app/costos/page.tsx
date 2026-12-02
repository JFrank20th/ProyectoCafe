'use client';

import { useMemo, useState } from 'react';

import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Tabs from '@mui/material/Tabs';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';

import { ComisionesPanel } from '@/components/costos/comisiones-panel';
import { ConceptosCostoPanel } from '@/components/costos/conceptos-costo-panel';
import { LotesRentabilidadPanel } from '@/components/costos/lotes-rentabilidad-panel';
import { ParametrosCosteoPanel } from '@/components/costos/parametros-costeo-panel';
import { ReglasComisionPanel } from '@/components/costos/reglas-comision-panel';
import { ResumenRentabilidadPanel } from '@/components/costos/resumen-rentabilidad-panel';
import { SimuladorRentabilidadPanel } from '@/components/costos/simulador-rentabilidad-panel';
import { TarifasCostoPanel } from '@/components/costos/tarifas-costo-panel';
import { VendedoresPanel } from '@/components/costos/vendedores-panel';

type CostosTab = 'resumen' | 'lotes' | 'conceptos' | 'comisiones' | 'simulador';
type ComisionesTab = 'vendedores' | 'reglas' | 'comisiones';

export default function CostosPage() {
  const nav = useTranslations('navigation');
  const tp = useTranslations('pages');
  const t = useTranslations('costos');
  const { has } = useAuth();

  const canViewRentabilidad = has('Costos.Rentabilidad', 'Ver');
  const canViewConceptos = has('Costos.Conceptos', 'Ver');
  const canViewLotes = has('Costos.Lotes', 'Ver');
  const canViewVendedores = has('Ventas.Vendedores', 'Ver');
  const canViewComisiones = has('Ventas.Comisiones', 'Ver');

  const canCreateConceptos = has('Costos.Conceptos', 'Crear');
  const canEditConceptos = has('Costos.Conceptos', 'Editar');
  const canDeleteConceptos = has('Costos.Conceptos', 'Eliminar');

  const canCreateVendedores = has('Ventas.Vendedores', 'Crear');
  const canEditVendedores = has('Ventas.Vendedores', 'Editar');
  const canDeleteVendedores = has('Ventas.Vendedores', 'Eliminar');

  const canManageReglas = has('Ventas.Comisiones', 'Editar');
  const canPayComisiones = has('Ventas.Comisiones', 'Editar');
  const canAnnullComisiones = has('Ventas.Comisiones', 'Anular');

  const canLoadPresentaciones = has('Inventario.Presentaciones', 'Ver');
  const canLoadReglas = canViewComisiones;
  const canLoadInventarioLotes = has('Inventario.Lotes', 'Ver');

  const canAccessCostos = canViewRentabilidad || canViewConceptos;

  const [activeTab, setActiveTab] = useState<CostosTab | null>(null);
  const [activeComisionesTab, setActiveComisionesTab] = useState<ComisionesTab | null>(null);

  const availableTabs = useMemo<CostosTab[]>(() => {
    const tabs: CostosTab[] = [];
    if (canViewRentabilidad) {
      tabs.push('resumen');
      tabs.push('lotes');
      tabs.push('simulador');
    }
    if (canViewConceptos) tabs.push('conceptos');
    if (canViewVendedores || canViewComisiones) tabs.push('comisiones');
    return tabs;
  }, [canViewRentabilidad, canViewConceptos, canViewVendedores, canViewComisiones]);

  const availableComisionesTabs = useMemo<ComisionesTab[]>(() => {
    const tabs: ComisionesTab[] = [];
    if (canViewVendedores) tabs.push('vendedores');
    if (canViewComisiones) {
      tabs.push('reglas');
      tabs.push('comisiones');
    }
    return tabs;
  }, [canViewVendedores, canViewComisiones]);

  const effectiveTab =
    activeTab && availableTabs.includes(activeTab)
      ? activeTab
      : (availableTabs[0] ?? 'conceptos');

  const effectiveComisionesTab =
    activeComisionesTab && availableComisionesTabs.includes(activeComisionesTab)
      ? activeComisionesTab
      : (availableComisionesTabs[0] ?? 'comisiones');

  if (!canAccessCostos) {
    return (
      <Stack spacing={1}>
        <Typography variant="h4">{nav('costos')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {tp('noPermission')}
        </Typography>
      </Stack>
    );
  }

  return (
    <Stack spacing={2}>
      <Box>
        <Typography variant="h4">{nav('costos')}</Typography>
        <Typography variant="body2" color="text.secondary">
          {t('subtitle')}
        </Typography>
      </Box>

      {availableTabs.length > 1 ? (
        <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
          <Tabs
            value={effectiveTab}
            onChange={(_event, value: CostosTab) => setActiveTab(value)}
            variant="scrollable"
            allowScrollButtonsMobile
          >
            {canViewRentabilidad ? <Tab value="resumen" label={t('tabResumen')} /> : null}
            {canViewRentabilidad ? <Tab value="lotes" label={t('tabLotes')} /> : null}
            {canViewConceptos ? <Tab value="conceptos" label={t('tabConceptos')} /> : null}
            {canViewVendedores || canViewComisiones ? (
              <Tab value="comisiones" label={t('tabComisiones')} />
            ) : null}
            {canViewRentabilidad ? (
              <Tab value="simulador" label={t('tabSimulador')} />
            ) : null}
          </Tabs>
        </Box>
      ) : null}

      {effectiveTab === 'resumen' ? (
        <ResumenRentabilidadPanel canOpenCostSheet={canViewLotes || canViewRentabilidad} />
      ) : null}

      {effectiveTab === 'lotes' ? (
        <LotesRentabilidadPanel
          canLoadInventoryLotes={canLoadInventarioLotes}
          canOpenCostSheet={canViewLotes || canViewRentabilidad}
        />
      ) : null}

      {effectiveTab === 'conceptos' ? (
        <Stack spacing={2}>
          <ConceptosCostoPanel
            canView={canViewConceptos}
            canCreate={canCreateConceptos}
            canEdit={canEditConceptos}
            canDelete={canDeleteConceptos}
          />
          <TarifasCostoPanel
            canView={canViewConceptos}
            canCreate={canCreateConceptos}
            canLoadPresentaciones={canLoadPresentaciones}
          />
          <ParametrosCosteoPanel
            canView={canViewConceptos}
            canEdit={canEditConceptos}
          />
        </Stack>
      ) : null}

      {effectiveTab === 'comisiones' ? (
        <Stack spacing={2}>
          {availableComisionesTabs.length > 1 ? (
            <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
              <Tabs
                value={effectiveComisionesTab}
                onChange={(_event, value: ComisionesTab) => setActiveComisionesTab(value)}
                variant="scrollable"
                allowScrollButtonsMobile
              >
                {canViewVendedores ? (
                  <Tab value="vendedores" label={t('subTabVendedores')} />
                ) : null}
                {canViewComisiones ? (
                  <Tab value="reglas" label={t('subTabReglas')} />
                ) : null}
                {canViewComisiones ? (
                  <Tab value="comisiones" label={t('subTabComisiones')} />
                ) : null}
              </Tabs>
            </Box>
          ) : null}

          {effectiveComisionesTab === 'vendedores' ? (
            <VendedoresPanel
              canView={canViewVendedores}
              canCreate={canCreateVendedores}
              canEdit={canEditVendedores}
              canDelete={canDeleteVendedores}
              canLoadReglas={canLoadReglas}
            />
          ) : null}

          {effectiveComisionesTab === 'reglas' ? (
            <ReglasComisionPanel
              canView={canViewComisiones}
              canManage={canManageReglas}
            />
          ) : null}

          {effectiveComisionesTab === 'comisiones' ? (
            <ComisionesPanel
              canView={canViewComisiones}
              canPay={canPayComisiones}
              canAnnull={canAnnullComisiones}
            />
          ) : null}
        </Stack>
      ) : null}

      {effectiveTab === 'simulador' ? (
        <SimuladorRentabilidadPanel canOpenCostSheet={canViewLotes || canViewRentabilidad} />
      ) : null}
    </Stack>
  );
}
