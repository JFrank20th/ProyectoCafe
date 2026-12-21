'use client';

import { Suspense, useMemo, useState } from 'react';

import { usePathname, useRouter, useSearchParams } from 'next/navigation';

import ExpandMoreIcon from '@mui/icons-material/ExpandMore';

import Accordion from '@mui/material/Accordion';
import AccordionDetails from '@mui/material/AccordionDetails';
import AccordionSummary from '@mui/material/AccordionSummary';
import Box from '@mui/material/Box';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Tabs from '@mui/material/Tabs';
import Typography from '@mui/material/Typography';

import { useTranslations } from '@/hooks/useTranslations';
import { useAuth } from '@/lib/auth/AuthProvider';
import {
  buildCostosUrl,
  getAvailableConfigSubsections,
  getAvailableCostosSections,
  parseConfigSubsection,
  parseCostosSection,
  resolveConfigSubsection,
  resolveCostosSection,
  type CostosConfigSubsection,
  type CostosSection,
} from '@/lib/costos/navegacion';

import { ComisionesPanel } from '@/components/costos/comisiones-panel';
import { LotesRentabilidadPanel } from '@/components/costos/lotes-rentabilidad-panel';
import { ReglasComisionPanel } from '@/components/costos/reglas-comision-panel';
import { ResumenRentabilidadPanel } from '@/components/costos/resumen-rentabilidad-panel';
import { SimuladorRentabilidadPanel } from '@/components/costos/simulador-rentabilidad-panel';
import { VendedoresPanel } from '@/components/costos/vendedores-panel';

type ComisionesTab = 'vendedores' | 'comisiones';

function CostosPageContent() {
  const nav = useTranslations('navigation');
  const tp = useTranslations('pages');
  const t = useTranslations('costos');
  const { has } = useAuth();
  const router = useRouter();
  const pathname = usePathname();
  const searchParams = useSearchParams();

  const canViewRentabilidad = has('Costos.Rentabilidad', 'Ver');
  const canViewLotes = has('Costos.Lotes', 'Ver');
  const canViewVendedores = has('Ventas.Vendedores', 'Ver');
  const canViewComisiones = has('Ventas.Comisiones', 'Ver');

  const canCreateVendedores = has('Ventas.Vendedores', 'Crear');
  const canEditVendedores = has('Ventas.Vendedores', 'Editar');
  const canDeleteVendedores = has('Ventas.Vendedores', 'Eliminar');

  const canManageReglas = has('Ventas.Comisiones', 'Editar');
  const canPayComisiones = has('Ventas.Comisiones', 'Editar');
  const canAnnullComisiones = has('Ventas.Comisiones', 'Anular');

  const canLoadReglas = canViewComisiones;
  const canLoadInventarioLotes = has('Inventario.Lotes', 'Ver');
  const canViewVentas = has('Ventas.Ventas', 'Ver');

  const canAccessCostos =
    canViewRentabilidad || canViewVendedores || canViewComisiones;
  const canViewConfiguracion = canViewVendedores || canViewComisiones;

  const [activeComisionesTab, setActiveComisionesTab] = useState<ComisionesTab | null>(null);
  const [reglasComisionOpen, setReglasComisionOpen] = useState(false);
  const [simuladorOpen, setSimuladorOpen] = useState(false);

  const availableSections = useMemo<CostosSection[]>(
    () =>
      getAvailableCostosSections({
        canViewRentabilidad,
        canViewVendedores,
        canViewComisiones,
      }),
    [canViewRentabilidad, canViewVendedores, canViewComisiones],
  );

  const availableConfigSubsections = useMemo<CostosConfigSubsection[]>(
    () =>
      getAvailableConfigSubsections({
        canViewRentabilidad,
        canViewVendedores,
        canViewComisiones,
      }),
    [canViewRentabilidad, canViewVendedores, canViewComisiones],
  );

  const availableComisionesTabs = useMemo<ComisionesTab[]>(() => {
    const tabs: ComisionesTab[] = [];
    if (canViewVendedores) tabs.push('vendedores');
    if (canViewComisiones) tabs.push('comisiones');
    return tabs;
  }, [canViewVendedores, canViewComisiones]);

  const requestedSection = parseCostosSection(searchParams.get('seccion'));
  const requestedConfig = parseConfigSubsection(searchParams.get('config'));

  const effectiveSection = resolveCostosSection(requestedSection, availableSections);
  const effectiveConfig = resolveConfigSubsection(
    requestedConfig,
    availableConfigSubsections,
  );

  const effectiveComisionesTab =
    activeComisionesTab && availableComisionesTabs.includes(activeComisionesTab)
      ? activeComisionesTab
      : (availableComisionesTabs[0] ?? 'comisiones');

  function updateLocation(section: CostosSection, config: CostosConfigSubsection | null) {
    const href = buildCostosUrl(
      pathname,
      searchParams.toString(),
      section,
      config,
    );

    // Las pestañas de Costos son estado de cliente: actualizamos la URL con la
    // History API nativa (integrada en Next) para no disparar un viaje al
    // servidor, middleware y layouts en cada cambio de sección.
    if (typeof window !== 'undefined' && typeof window.history?.replaceState === 'function') {
      window.history.replaceState(null, '', href);
      return;
    }

    router.replace(href, { scroll: false });
  }

  function handleSectionChange(section: CostosSection) {
    if (!availableSections.includes(section)) return;
    setSimuladorOpen(false);
    const config = section === 'configuracion' ? effectiveConfig : null;
    updateLocation(section, config);
  }

  if (!canAccessCostos || !effectiveSection) {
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

      {availableSections.length > 1 ? (
        <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
          <Tabs
            value={effectiveSection}
            onChange={(_event, value: CostosSection) => handleSectionChange(value)}
            variant="scrollable"
            allowScrollButtonsMobile
          >
            {canViewRentabilidad ? <Tab value="resumen" label={t('tabResumen')} /> : null}
            {canViewRentabilidad ? <Tab value="lotes" label={t('tabLotes')} /> : null}
            {availableConfigSubsections.length > 0 ? (
              <Tab value="configuracion" label={t('tabConfiguracion')} />
            ) : null}
          </Tabs>
        </Box>
      ) : null}

      {effectiveSection === 'resumen' && canViewRentabilidad ? (
        <Stack spacing={2}>
          <ResumenRentabilidadPanel
            canOpenCostSheet={canViewLotes || canViewRentabilidad}
            canViewConfiguracion={canViewConfiguracion}
            canViewLotes={canViewRentabilidad}
            canViewVentas={canViewVentas}
          />
          <Accordion
            variant="outlined"
            expanded={simuladorOpen}
            onChange={(_event, expanded) => setSimuladorOpen(expanded)}
            sx={{ '&:before': { display: 'none' } }}
          >
            <AccordionSummary
              expandIcon={<ExpandMoreIcon />}
              aria-controls="simulador-escenario-content"
              id="simulador-escenario-header"
              sx={{ '& .MuiAccordionSummary-content': { alignItems: 'center', minWidth: 0 } }}
            >
              <Stack spacing={0.25} sx={{ minWidth: 0 }}>
                <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                  {t('simuladorAccordionTitle')}
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  {t('simuladorAccordionSubtitle')}
                </Typography>
              </Stack>
            </AccordionSummary>
            <AccordionDetails>
              {simuladorOpen ? (
                <SimuladorRentabilidadPanel
                  canOpenCostSheet={canViewLotes || canViewRentabilidad}
                />
              ) : null}
            </AccordionDetails>
          </Accordion>
        </Stack>
      ) : null}

      {effectiveSection === 'lotes' && canViewRentabilidad ? (
        <LotesRentabilidadPanel
          canLoadInventoryLotes={canLoadInventarioLotes}
          canOpenCostSheet={canViewLotes || canViewRentabilidad}
        />
      ) : null}

      {effectiveSection === 'configuracion' && effectiveConfig === 'comisiones' ? (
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
                  <Tab value="comisiones" label={t('subTabComisiones')} />
                ) : null}
              </Tabs>
            </Box>
          ) : null}

          {effectiveComisionesTab === 'vendedores' ? (
            <Stack spacing={2}>
              <VendedoresPanel
                canView={canViewVendedores}
                canCreate={canCreateVendedores}
                canEdit={canEditVendedores}
                canDelete={canDeleteVendedores}
                canLoadReglas={canLoadReglas}
                canManageReglas={canManageReglas}
              />
              {canViewComisiones ? (
                <Accordion
                  variant="outlined"
                  expanded={reglasComisionOpen}
                  onChange={(_event, expanded) => setReglasComisionOpen(expanded)}
                  sx={{ '&:before': { display: 'none' } }}
                >
                  <AccordionSummary
                    expandIcon={<ExpandMoreIcon />}
                    aria-controls="reglas-comision-content"
                    id="reglas-comision-header"
                  >
                    <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                      {t('reglasTitle')}
                    </Typography>
                  </AccordionSummary>
                  <AccordionDetails>
                    {reglasComisionOpen ? (
                      <ReglasComisionPanel
                        canView={canViewComisiones}
                        canManage={canManageReglas}
                      />
                    ) : null}
                  </AccordionDetails>
                </Accordion>
              ) : null}
            </Stack>
          ) : null}

          {effectiveComisionesTab === 'comisiones' ? (
            <Stack spacing={2}>
              {!canViewVendedores && canViewComisiones ? (
                <Accordion
                  variant="outlined"
                  expanded={reglasComisionOpen}
                  onChange={(_event, expanded) => setReglasComisionOpen(expanded)}
                  sx={{ '&:before': { display: 'none' } }}
                >
                  <AccordionSummary
                    expandIcon={<ExpandMoreIcon />}
                    aria-controls="reglas-comision-content"
                    id="reglas-comision-header"
                  >
                    <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                      {t('reglasTitle')}
                    </Typography>
                  </AccordionSummary>
                  <AccordionDetails>
                    {reglasComisionOpen ? (
                      <ReglasComisionPanel
                        canView={canViewComisiones}
                        canManage={canManageReglas}
                      />
                    ) : null}
                  </AccordionDetails>
                </Accordion>
              ) : null}
              <ComisionesPanel
                canView={canViewComisiones}
                canPay={canPayComisiones}
                canAnnull={canAnnullComisiones}
              />
            </Stack>
          ) : null}
        </Stack>
      ) : null}
    </Stack>
  );
}

export default function CostosPage() {
  return (
    <Suspense fallback={null}>
      <CostosPageContent />
    </Suspense>
  );
}
