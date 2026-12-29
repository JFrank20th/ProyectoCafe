'use client';

import { type ReactNode, useEffect, useMemo, useState } from 'react';

import {
  IconFilter,
  IconPackage,
  IconPackages,
  IconScale,
  IconStack2,
} from '@tabler/icons-react';

import { LoteInventarioCard } from '@/components/ventas/lote-inventario-card';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import {
  formatGrams,
  formatNumber,
  type ExistenciaCafe,
  type LoteCafeResumen,
  type PresentacionCafe,
  type TipoCafe,
} from '@/lib/inventario/cafe';
import {
  agruparExistenciasPorLote,
  contarPaquetesDisponibles,
  contarPaquetesPorPresentacion,
  filtrarExistenciasDisponibles,
  type FiltrosInventarioDisponible,
  listarLotesConStock,
  listarTiposTuesteDisponibles,
  normalizarTipoTueste,
} from '@/lib/ventas/inventario-disponible';
import {
  countLotesSinTrazabilidad,
  filterLotesVendibles,
} from '@/lib/ventas/ventas';
import { withAlpha } from '@/theme/berry/color-utils';
import { softAccentSx } from '@/theme/berry/soft-accent';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Checkbox from '@mui/material/Checkbox';
import Chip from '@mui/material/Chip';
import Collapse from '@mui/material/Collapse';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Skeleton from '@mui/material/Skeleton';
import Stack from '@mui/material/Stack';
import Typography from '@mui/material/Typography';
import useMediaQuery from '@mui/material/useMediaQuery';

export type InventarioDisponiblePanelProps = {
  canQuery: boolean;
  canLoadCatalogs: boolean;
  refreshToken?: number;
};

type InventoryStatTone = 'primary' | 'secondary' | 'accent' | 'info';

type InventoryStatProps = {
  label: string;
  value: string;
  tone: InventoryStatTone;
  icon: ReactNode;
};

function InventoryStat({ label, value, tone, icon }: InventoryStatProps) {
  return (
    <Box
      sx={(theme) => {
        const palette = theme.vars?.palette ?? theme.palette;
        const tonePalette = palette[tone] ?? theme.palette[tone];

        return {
          minWidth: 0,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          gap: 1,
          border: 1,
          borderColor: withAlpha(tonePalette.main, 0.22),
          borderRadius: 2,
          px: 1.5,
          py: 1.25,
          ...softAccentSx(theme, tone, false),
        };
      }}
    >
      <Box sx={{ minWidth: 0 }}>
        <Typography
          variant="caption"
          component="span"
          sx={{ display: 'block', fontWeight: 600, lineHeight: 1.3, opacity: 0.85 }}
        >
          {label}
        </Typography>
        <Typography
          component="p"
          sx={{
            fontFamily: 'var(--font-brand-display)',
            fontSize: { xs: '1.25rem', sm: '1.5rem' },
            fontWeight: 700,
            lineHeight: 1.1,
            fontVariantNumeric: 'tabular-nums',
            mt: 0.25,
            overflowWrap: 'anywhere',
          }}
        >
          {value}
        </Typography>
      </Box>
      <Box
        aria-hidden="true"
        sx={{ display: 'flex', flex: '0 0 auto', opacity: 0.7 }}
      >
        {icon}
      </Box>
    </Box>
  );
}

const ALL_OPTION_VALUE = '__all__';

const multipleValueSx = {
  display: 'block',
  overflow: 'hidden',
  textOverflow: 'ellipsis',
  whiteSpace: 'nowrap',
} as const;

function renderMultipleValue(
  selected: readonly (string | number)[],
  getLabel: (value: string | number) => string,
  allLabel: string,
  moreLabel: (count: number) => string,
): ReactNode {
  if (selected.length === 0) {
    return <Box component="span" sx={multipleValueSx}>{allLabel}</Box>;
  }

  const firstLabel = getLabel(selected[0]);
  const extra = selected.length - 1;
  const text = extra > 0 ? `${firstLabel} ${moreLabel(extra)}` : firstLabel;

  return <Box component="span" sx={multipleValueSx}>{text}</Box>;
}

function InventoryCardSkeleton() {
  return (
    <Card
      variant="outlined"
      aria-hidden="true"
      sx={{ p: 2, borderRadius: 2, minWidth: 0 }}
    >
      <Stack spacing={1.5} sx={{ minWidth: 0 }}>
        <Stack
          direction="row"
          spacing={1.25}
          alignItems="flex-start"
          justifyContent="space-between"
        >
          <Stack direction="row" spacing={1.25} alignItems="center">
            <Skeleton variant="circular" width={36} height={36} />
            <Stack spacing={0.5}>
              <Skeleton variant="text" width={52} height={14} />
              <Skeleton variant="text" width={120} height={24} />
            </Stack>
          </Stack>
          <Skeleton variant="text" width={64} height={30} />
        </Stack>
        <Skeleton variant="rectangular" height={1} />
        <Skeleton variant="text" width="35%" height={18} />
        <Skeleton variant="text" width="100%" height={28} />
        <Skeleton variant="text" width="100%" height={28} />
      </Stack>
    </Card>
  );
}

export function InventarioDisponiblePanel({
  canQuery,
  canLoadCatalogs,
  refreshToken = 0,
}: InventarioDisponiblePanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');
  const ti = useTranslations('inventory');
  const locale = useLocale();
  const isDesktop = useMediaQuery('(min-width:900px)', { noSsr: true });

  const [lotes, setLotes] = useState<LoteCafeResumen[]>([]);
  const [presentaciones, setPresentaciones] = useState<PresentacionCafe[]>([]);
  const [tiposCafe, setTiposCafe] = useState<TipoCafe[]>([]);
  const [existencias, setExistencias] = useState<ExistenciaCafe[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [lotesFiltro, setLotesFiltro] = useState<number[]>([]);
  const [presentacionesFiltro, setPresentacionesFiltro] = useState<number[]>([]);
  const [tiposCafeFiltro, setTiposCafeFiltro] = useState<number[]>([]);
  const [tiposTuesteFiltro, setTiposTuesteFiltro] = useState<string[]>([]);
  const [filtersOpen, setFiltersOpen] = useState(false);

  async function loadAll(force = false) {
    if (!canQuery) {
      setLotes([]);
      setExistencias([]);
      setError(null);
      setLoading(false);
      return;
    }

    setLoading(true);
    setError(null);

    const requestInit: RequestInit | undefined = force ? { cache: 'reload' } : undefined;

    try {
      // Una sola lectura de existencias para todos los lotes; el filtro por
      // lote se resuelve en memoria y no vuelve a consultar la API.
      const [lotesList, existenciasList] = await Promise.all([
        apiFetch<LoteCafeResumen[]>('/api/v1/inventario/lotes', requestInit),
        apiFetch<ExistenciaCafe[]>('/api/v1/inventario/existencias', requestInit),
      ]);

      setLotes(lotesList);
      setExistencias(existenciasList);
    } catch (requestError) {
      setError(
        requestError instanceof Error ? requestError.message : ts('inventoryLoadError'),
      );
    } finally {
      setLoading(false);
    }
  }

  async function loadCatalogs() {
    if (!canLoadCatalogs) return;

    try {
      const [presentacionesList, tiposList] = await Promise.all([
        apiFetch<PresentacionCafe[]>('/api/v1/inventario/presentaciones'),
        apiFetch<TipoCafe[]>('/api/v1/inventario/tipos-cafe'),
      ]);
      setPresentaciones(presentacionesList);
      setTiposCafe(tiposList);
    } catch {
      // Los filtros de catálogo son opcionales; no bloquean la consulta principal.
    }
  }

  useEffect(() => {
    void loadAll(refreshToken > 0);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canQuery, refreshToken]);

  useEffect(() => {
    void loadCatalogs();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canLoadCatalogs]);

  const blockedLotes = useMemo(
    () => lotes.filter((lote) => lote.trazabilidadCompleta === false),
    [lotes],
  );

  const traceableLotes = useMemo(
    () => filterLotesVendibles(lotes),
    [lotes],
  );

  const lotesConStock = useMemo(
    () => listarLotesConStock(traceableLotes, existencias),
    [traceableLotes, existencias],
  );

  const lotesPermitidosIds = useMemo(
    () => new Set(traceableLotes.map((lote) => lote.loteCafeId)),
    [traceableLotes],
  );

  const lotesConStockIds = useMemo(
    () => new Set(lotesConStock.map((lote) => lote.loteCafeId)),
    [lotesConStock],
  );

  const presentacionesIds = useMemo(
    () => new Set(presentaciones.map((presentacion) => presentacion.presentacionCafeId)),
    [presentaciones],
  );

  const tiposCafeIds = useMemo(
    () => new Set(tiposCafe.map((tipoCafe) => tipoCafe.tipoCafeId)),
    [tiposCafe],
  );

  const blockedLotesCount = useMemo(
    () => countLotesSinTrazabilidad(lotes),
    [lotes],
  );

  const tiposTuesteDisponibles = useMemo(
    () => listarTiposTuesteDisponibles(traceableLotes),
    [traceableLotes],
  );

  const tiposTuesteDisponiblesIds = useMemo(
    () => new Set(tiposTuesteDisponibles),
    [tiposTuesteDisponibles],
  );

  const tipoTuestePorLoteId = useMemo(
    () =>
      new Map(
        lotes.map((lote) => [
          lote.loteCafeId,
          normalizarTipoTueste(lote.tipoTuesteCafeNombre),
        ]),
      ),
    [lotes],
  );

  const totalLotesDisponibles = useMemo(() => {
    const blockedIds = new Set(blockedLotes.map((lote) => lote.loteCafeId));
    const loteIds = new Set<number>();

    for (const existencia of existencias) {
      if (
        existencia.cantidadPaquetes > 0 &&
        !blockedIds.has(existencia.loteCafeId)
      ) {
        loteIds.add(existencia.loteCafeId);
      }
    }

    return loteIds.size;
  }, [existencias, blockedLotes]);

  const filtrosInventario = useMemo<FiltrosInventarioDisponible>(
    () => ({
      lotes: lotesFiltro,
      presentaciones: presentacionesFiltro,
      tiposCafe: tiposCafeFiltro,
      tiposTueste: tiposTuesteFiltro,
    }),
    [lotesFiltro, presentacionesFiltro, tiposCafeFiltro, tiposTuesteFiltro],
  );

  const filteredExistencias = useMemo<ExistenciaCafe[]>(
    () =>
      filtrarExistenciasDisponibles(
        existencias,
        lotesPermitidosIds,
        filtrosInventario,
        tipoTuestePorLoteId,
      ),
    [
      existencias,
      lotesPermitidosIds,
      filtrosInventario,
      tipoTuestePorLoteId,
    ],
  );

  useEffect(() => {
    setLotesFiltro((current) => {
      const next = current.filter((id) => lotesConStockIds.has(id));
      return next.length === current.length ? current : next;
    });
  }, [lotesConStockIds]);

  useEffect(() => {
    setPresentacionesFiltro((current) => {
      const next = current.filter((id) => presentacionesIds.has(id));
      return next.length === current.length ? current : next;
    });
  }, [presentacionesIds]);

  useEffect(() => {
    setTiposCafeFiltro((current) => {
      const next = current.filter((id) => tiposCafeIds.has(id));
      return next.length === current.length ? current : next;
    });
  }, [tiposCafeIds]);

  useEffect(() => {
    setTiposTuesteFiltro((current) => {
      const next = current.filter((value) => tiposTuesteDisponiblesIds.has(value));
      return next.length === current.length ? current : next;
    });
  }, [tiposTuesteDisponiblesIds]);

  const lotesDisponibles = useMemo(
    () => agruparExistenciasPorLote(filteredExistencias, lotes),
    [filteredExistencias, lotes],
  );

  const totalPaquetesDisponibles = useMemo(
    () => contarPaquetesDisponibles(lotesDisponibles),
    [lotesDisponibles],
  );

  const paquetesPorPresentacion = useMemo(
    () => contarPaquetesPorPresentacion(lotesDisponibles),
    [lotesDisponibles],
  );

  const activeFilters = useMemo(() => {
    const filters: Array<{
      key: string;
      label: string;
      onDelete: () => void;
    }> = [];

    for (const loteId of lotesFiltro) {
      const lote = lotesConStock.find((item) => item.loteCafeId === loteId);
      filters.push({
        key: `lote-${loteId}`,
        label: `${ts('inventoryLotLabel')}: ${lote?.codigoLote ?? loteId}`,
        onDelete: () =>
          setLotesFiltro((current) => current.filter((id) => id !== loteId)),
      });
    }

    for (const presentacionId of presentacionesFiltro) {
      const presentacion = presentaciones.find(
        (item) => item.presentacionCafeId === presentacionId,
      );
      filters.push({
        key: `presentacion-${presentacionId}`,
        label: `${tf('presentation')}: ${presentacion?.nombre ?? presentacionId}`,
        onDelete: () =>
          setPresentacionesFiltro((current) =>
            current.filter((id) => id !== presentacionId),
          ),
      });
    }

    for (const tipoCafeId of tiposCafeFiltro) {
      const tipoCafe = tiposCafe.find(
        (item) => item.tipoCafeId === tipoCafeId,
      );
      filters.push({
        key: `tipoCafe-${tipoCafeId}`,
        label: `${ts('filterByCoffeeType')}: ${tipoCafe?.nombre ?? tipoCafeId}`,
        onDelete: () =>
          setTiposCafeFiltro((current) =>
            current.filter((id) => id !== tipoCafeId),
          ),
      });
    }

    for (const tipoTueste of tiposTuesteFiltro) {
      filters.push({
        key: `tipoTueste-${tipoTueste}`,
        label: `${ti('tipoTuesteLabel')}: ${tipoTueste}`,
        onDelete: () =>
          setTiposTuesteFiltro((current) =>
            current.filter((value) => value !== tipoTueste),
          ),
      });
    }

    return filters;
  }, [
    lotesFiltro,
    presentacionesFiltro,
    tiposCafeFiltro,
    tiposTuesteFiltro,
    lotesConStock,
    presentaciones,
    tiposCafe,
    ts,
    tf,
    ti,
  ]);

  const activeFiltersCount = activeFilters.length;
  const filtersVisible = isDesktop || filtersOpen;
  const initialLoading = loading && lotes.length === 0;

  function clearFilters() {
    setLotesFiltro([]);
    setPresentacionesFiltro([]);
    setTiposCafeFiltro([]);
    setTiposTuesteFiltro([]);
  }

  function handleLotesChange(event: SelectChangeEvent<number[]>) {
    const values = Array.isArray(event.target.value)
      ? event.target.value
      : [event.target.value];
    if (values.some((value) => String(value) === ALL_OPTION_VALUE)) {
      setLotesFiltro([]);
      return;
    }
    setLotesFiltro(
      values
        .map((value) => Number(value))
        .filter((value) => Number.isFinite(value)),
    );
  }

  function handlePresentacionesChange(event: SelectChangeEvent<number[]>) {
    const values = Array.isArray(event.target.value)
      ? event.target.value
      : [event.target.value];
    if (values.some((value) => String(value) === ALL_OPTION_VALUE)) {
      setPresentacionesFiltro([]);
      return;
    }
    setPresentacionesFiltro(
      values
        .map((value) => Number(value))
        .filter((value) => Number.isFinite(value)),
    );
  }

  function handleTiposCafeChange(event: SelectChangeEvent<number[]>) {
    const values = Array.isArray(event.target.value)
      ? event.target.value
      : [event.target.value];
    if (values.some((value) => String(value) === ALL_OPTION_VALUE)) {
      setTiposCafeFiltro([]);
      return;
    }
    setTiposCafeFiltro(
      values
        .map((value) => Number(value))
        .filter((value) => Number.isFinite(value)),
    );
  }

  function handleTiposTuesteChange(event: SelectChangeEvent<string[]>) {
    const values = Array.isArray(event.target.value)
      ? event.target.value
      : [event.target.value];
    if (values.some((value) => value === ALL_OPTION_VALUE)) {
      setTiposTuesteFiltro([]);
      return;
    }
    setTiposTuesteFiltro(values.map((value) => String(value)));
  }

  if (!canQuery) {
    return (
      <Alert severity="info">{ts('inventoryNoPermission')}</Alert>
    );
  }

  return (
    <Card variant="outlined">
      <CardHeader
        avatar={
          <Box
            aria-hidden="true"
            sx={(theme) => ({
              width: 40,
              height: 40,
              borderRadius: '50%',
              display: 'grid',
              placeItems: 'center',
              flex: '0 0 auto',
              ...softAccentSx(theme, 'secondary', false),
            })}
          >
            <IconPackage size={22} />
          </Box>
        }
        title={ts('inventoryTitle')}
        action={
          <Button
            variant="outlined"
            size="small"
            onClick={() => void loadAll(true)}
            disabled={loading}
          >
            {tc('refresh')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {error ? <Alert severity="error">{error}</Alert> : null}
          {blockedLotesCount > 0 ? (
            <Alert severity="warning">
              {ts('inventoryBlockedLotsWarning', { count: blockedLotesCount })}
            </Alert>
          ) : null}

          <Box
            sx={{
              display: 'grid',
              gap: 1.5,
              gridTemplateColumns: {
                xs: 'repeat(2, minmax(0, 1fr))',
                md: 'minmax(0, 1fr) minmax(0, 1fr) minmax(0, 2fr)',
              },
              minWidth: 0,
            }}
          >
            {initialLoading ? (
              <>
                <Skeleton variant="rounded" height={76} />
                <Skeleton variant="rounded" height={76} />
                <Skeleton
                  variant="rounded"
                  height={76}
                  sx={{ gridColumn: { xs: '1 / -1', md: 'auto' } }}
                />
              </>
            ) : (
              <>
                <InventoryStat
                  tone="secondary"
                  icon={<IconStack2 size={26} />}
                  label={ts('inventorySummaryLots')}
                  value={formatNumber(locale, lotesDisponibles.length)}
                />
                <InventoryStat
                  tone="primary"
                  icon={<IconPackages size={26} />}
                  label={ts('inventorySummaryPackages')}
                  value={formatNumber(locale, totalPaquetesDisponibles)}
                />
                <Box
                  sx={(theme) => {
                    const palette = theme.vars?.palette ?? theme.palette;

                    return {
                      gridColumn: { xs: '1 / -1', md: 'auto' },
                      minWidth: 0,
                      display: 'flex',
                      flexDirection: 'column',
                      justifyContent: 'center',
                      gap: 0.75,
                      border: 1,
                      borderColor: withAlpha(palette.accent.main, 0.24),
                      borderRadius: 2,
                      px: 1.5,
                      py: 1.25,
                      ...softAccentSx(theme, 'accent', false),
                    };
                  }}
                >
                  <Stack direction="row" spacing={0.75} alignItems="center">
                    <Box aria-hidden="true" sx={{ display: 'inline-flex' }}>
                      <IconScale size={16} />
                    </Box>
                    <Typography
                      variant="caption"
                      component="span"
                      sx={{ fontWeight: 600, lineHeight: 1.3, opacity: 0.85 }}
                    >
                      {ts('inventoryByPresentation')}
                    </Typography>
                  </Stack>

                  {paquetesPorPresentacion.length > 0 ? (
                    <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap">
                      {paquetesPorPresentacion.map((item) => {
                        const presentationLabel =
                          item.presentacionNombre.trim() ||
                          formatGrams(locale, item.pesoUnitarioGramos);
                        const packagesUnit =
                          item.cantidadPaquetes === 1
                            ? ts('inventoryPackagesUnitOne')
                            : ts('inventoryPackagesUnitOther');

                        return (
                          <Box
                            key={item.presentacionCafeId}
                            sx={{
                              display: 'inline-flex',
                              alignItems: 'baseline',
                              gap: 0.5,
                              minWidth: 0,
                              border: 1,
                              borderColor: 'divider',
                              borderRadius: 1.5,
                              bgcolor: 'background.paper',
                              px: 1,
                              py: 0.45,
                            }}
                          >
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {presentationLabel}
                            </Typography>
                            <Typography
                              component="span"
                              variant="body2"
                              sx={{
                                fontWeight: 700,
                                fontVariantNumeric: 'tabular-nums',
                                ml: 0.5,
                              }}
                            >
                              {formatNumber(locale, item.cantidadPaquetes)}
                            </Typography>
                            <Typography
                              component="span"
                              variant="caption"
                              color="text.secondary"
                              sx={{ fontWeight: 600 }}
                            >
                              {packagesUnit}
                            </Typography>
                          </Box>
                        );
                      })}
                    </Stack>
                  ) : (
                    <Typography variant="body2" color="text.secondary">
                      —
                    </Typography>
                  )}
                </Box>
              </>
            )}
          </Box>

          <Box
            sx={(theme) => {
              const palette = theme.vars?.palette ?? theme.palette;

              return {
                border: 1,
                borderColor: withAlpha(palette.secondary.main, 0.2),
                borderRadius: 2,
                background: `linear-gradient(135deg, ${withAlpha(
                  palette.primary.main,
                  0.07,
                )} 0%, ${withAlpha(palette.secondary.main, 0.10)} 100%)`,
                ...theme.applyStyles('dark', {
                  borderColor: withAlpha(palette.secondary.main, 0.3),
                  background: `linear-gradient(135deg, ${withAlpha(
                    palette.primary.main,
                    0.12,
                  )} 0%, ${withAlpha(palette.secondary.main, 0.16)} 100%)`,
                }),
                p: { xs: 1.5, md: 1.75 },
                minWidth: 0,
              };
            }}
          >
            <Stack
              direction="row"
              spacing={1}
              alignItems="center"
              justifyContent="space-between"
              useFlexGap
              flexWrap="wrap"
              sx={{ minWidth: 0 }}
            >
              <Stack
                direction="row"
                spacing={1}
                alignItems="center"
                useFlexGap
                flexWrap="wrap"
                sx={{ minWidth: 0 }}
              >
                <Button
                  type="button"
                  variant="outlined"
                  color="secondary"
                  size="small"
                  startIcon={<IconFilter size={16} />}
                  onClick={() => setFiltersOpen((current) => !current)}
                  aria-expanded={filtersOpen}
                  aria-controls="ventas-inventory-filters"
                  sx={{ display: { xs: 'inline-flex', md: 'none' } }}
                >
                  {ts('inventoryFilters')}
                  {activeFiltersCount > 0 ? ` (${activeFiltersCount})` : ''}
                </Button>
                <Typography variant="body2" color="text.secondary" aria-live="polite">
                  {ts('inventoryShowingLots', {
                    shown: lotesDisponibles.length,
                    total: totalLotesDisponibles,
                  })}
                </Typography>
              </Stack>

              <Button
                variant="text"
                color="secondary"
                size="small"
                onClick={clearFilters}
                disabled={activeFiltersCount === 0}
              >
                {ti('clearFilters')}
              </Button>
            </Stack>

            <Collapse in={filtersVisible} timeout="auto">
              <Box
                id="ventas-inventory-filters"
                sx={{
                  display: 'grid',
                  gap: 1.5,
                  gridTemplateColumns: {
                    xs: 'minmax(0, 1fr)',
                    sm: 'repeat(2, minmax(0, 1fr))',
                    lg: 'repeat(4, minmax(0, 1fr))',
                  },
                  pt: 1.5,
                  minWidth: 0,
                }}
              >
                <FormControl fullWidth size="small">
                  <InputLabel id="ventas-lote-filter-label">{ts('filterByLot')}</InputLabel>
                  <Select
                    multiple
                    labelId="ventas-lote-filter-label"
                    label={ts('filterByLot')}
                    value={lotesFiltro}
                    onChange={handleLotesChange}
                    renderValue={(selected) =>
                      renderMultipleValue(
                        selected,
                        (value) =>
                          lotesConStock.find(
                            (lote) => lote.loteCafeId === Number(value),
                          )?.codigoLote ?? String(value),
                        ts('allLots'),
                        (count) => ts('inventoryMoreSelected', { count }),
                      )
                    }
                    sx={{ '& .MuiSelect-select': { overflow: 'hidden' } }}
                  >
                    <MenuItem value={ALL_OPTION_VALUE}>
                      <Checkbox
                        size="small"
                        checked={lotesFiltro.length === 0}
                        sx={{ mr: 1, p: 0.5 }}
                      />
                      {ts('allLots')}
                    </MenuItem>
                    {lotesConStock.map((lote) => (
                      <MenuItem key={lote.loteCafeId} value={lote.loteCafeId}>
                        <Checkbox
                          size="small"
                          checked={lotesFiltro.includes(lote.loteCafeId)}
                          sx={{ mr: 1, p: 0.5 }}
                        />
                        {lote.codigoLote}
                      </MenuItem>
                    ))}
                  </Select>
                </FormControl>

                <FormControl fullWidth size="small">
                  <InputLabel id="ventas-presentacion-filter-label">{tf('presentation')}</InputLabel>
                  <Select
                    multiple
                    labelId="ventas-presentacion-filter-label"
                    label={tf('presentation')}
                    value={presentacionesFiltro}
                    onChange={handlePresentacionesChange}
                    renderValue={(selected) =>
                      renderMultipleValue(
                        selected,
                        (value) =>
                          presentaciones.find(
                            (presentacion) =>
                              presentacion.presentacionCafeId === Number(value),
                          )?.nombre ?? String(value),
                        ts('allPresentations'),
                        (count) => ts('inventoryMoreSelected', { count }),
                      )
                    }
                    disabled={!canLoadCatalogs}
                    sx={{ '& .MuiSelect-select': { overflow: 'hidden' } }}
                  >
                    <MenuItem value={ALL_OPTION_VALUE}>
                      <Checkbox
                        size="small"
                        checked={presentacionesFiltro.length === 0}
                        sx={{ mr: 1, p: 0.5 }}
                      />
                      {ts('allPresentations')}
                    </MenuItem>
                    {presentaciones.map((presentacion) => (
                      <MenuItem
                        key={presentacion.presentacionCafeId}
                        value={presentacion.presentacionCafeId}
                      >
                        <Checkbox
                          size="small"
                          checked={presentacionesFiltro.includes(
                            presentacion.presentacionCafeId,
                          )}
                          sx={{ mr: 1, p: 0.5 }}
                        />
                        {presentacion.nombre}
                      </MenuItem>
                    ))}
                  </Select>
                </FormControl>

                <FormControl fullWidth size="small">
                  <InputLabel id="ventas-tipo-cafe-filter-label">
                    {ts('filterByCoffeeType')}
                  </InputLabel>
                  <Select
                    multiple
                    labelId="ventas-tipo-cafe-filter-label"
                    label={ts('filterByCoffeeType')}
                    value={tiposCafeFiltro}
                    onChange={handleTiposCafeChange}
                    renderValue={(selected) =>
                      renderMultipleValue(
                        selected,
                        (value) =>
                          tiposCafe.find(
                            (tipoCafe) => tipoCafe.tipoCafeId === Number(value),
                          )?.nombre ?? String(value),
                        ts('allCoffeeTypes'),
                        (count) => ts('inventoryMoreSelected', { count }),
                      )
                    }
                    disabled={!canLoadCatalogs}
                    sx={{ '& .MuiSelect-select': { overflow: 'hidden' } }}
                  >
                    <MenuItem value={ALL_OPTION_VALUE}>
                      <Checkbox
                        size="small"
                        checked={tiposCafeFiltro.length === 0}
                        sx={{ mr: 1, p: 0.5 }}
                      />
                      {ts('allCoffeeTypes')}
                    </MenuItem>
                    {tiposCafe.map((tipoCafe) => (
                      <MenuItem key={tipoCafe.tipoCafeId} value={tipoCafe.tipoCafeId}>
                        <Checkbox
                          size="small"
                          checked={tiposCafeFiltro.includes(tipoCafe.tipoCafeId)}
                          sx={{ mr: 1, p: 0.5 }}
                        />
                        {tipoCafe.nombre}
                      </MenuItem>
                    ))}
                  </Select>
                </FormControl>

                <FormControl fullWidth size="small">
                  <InputLabel id="ventas-tipo-tueste-filter-label">
                    {ti('tipoTuesteLabel')}
                  </InputLabel>
                  <Select
                    multiple
                    labelId="ventas-tipo-tueste-filter-label"
                    label={ti('tipoTuesteLabel')}
                    value={tiposTuesteFiltro}
                    onChange={handleTiposTuesteChange}
                    renderValue={(selected) =>
                      renderMultipleValue(
                        selected,
                        (value) => String(value),
                        ts('allRoastTypes'),
                        (count) => ts('inventoryMoreSelected', { count }),
                      )
                    }
                    sx={{ '& .MuiSelect-select': { overflow: 'hidden' } }}
                  >
                    <MenuItem value={ALL_OPTION_VALUE}>
                      <Checkbox
                        size="small"
                        checked={tiposTuesteFiltro.length === 0}
                        sx={{ mr: 1, p: 0.5 }}
                      />
                      {ts('allRoastTypes')}
                    </MenuItem>
                    {tiposTuesteDisponibles.map((tipoTueste) => (
                      <MenuItem key={tipoTueste} value={tipoTueste}>
                        <Checkbox
                          size="small"
                          checked={tiposTuesteFiltro.includes(tipoTueste)}
                          sx={{ mr: 1, p: 0.5 }}
                        />
                        {tipoTueste}
                      </MenuItem>
                    ))}
                  </Select>
                </FormControl>
              </Box>
            </Collapse>

            {activeFilters.length > 0 ? (
              <Stack
                direction="row"
                spacing={1}
                useFlexGap
                flexWrap="wrap"
                sx={{ mt: 1.5 }}
              >
                {activeFilters.map((filter) => (
                  <Chip
                    key={filter.key}
                    label={filter.label}
                    size="small"
                    variant="outlined"
                    color="secondary"
                    onDelete={filter.onDelete}
                    sx={{ bgcolor: 'background.paper' }}
                  />
                ))}
              </Stack>
            ) : null}
          </Box>

          {loading ? (
            <Box role="status" aria-busy="true">
              <Typography
                component="span"
                sx={{
                  position: 'absolute',
                  width: '1px',
                  height: '1px',
                  overflow: 'hidden',
                  clip: 'rect(0 0 0 0)',
                  whiteSpace: 'nowrap',
                }}
              >
                {tc('loading')}
              </Typography>
              <Box
                sx={{
                  display: 'grid',
                  gap: 2,
                  alignItems: 'stretch',
                  gridTemplateColumns: {
                    xs: 'minmax(0, 1fr)',
                    md: 'repeat(2, minmax(0, 1fr))',
                    lg: 'repeat(3, minmax(0, 1fr))',
                  },
                  minWidth: 0,
                }}
              >
                {[0, 1, 2].map((item) => (
                  <InventoryCardSkeleton key={item} />
                ))}
              </Box>
            </Box>
          ) : lotesDisponibles.length === 0 ? (
            <Alert
              severity="info"
              action={
                activeFiltersCount > 0 ? (
                  <Button color="inherit" size="small" onClick={clearFilters}>
                    {ti('clearFilters')}
                  </Button>
                ) : undefined
              }
            >
              {ts('noAvailableInventory')}
            </Alert>
          ) : (
            <Box
              role="list"
              aria-label={ts('inventoryTitle')}
              sx={{
                display: 'grid',
                gap: 2,
                alignItems: 'stretch',
                gridTemplateColumns: {
                  xs: 'minmax(0, 1fr)',
                  md: 'repeat(2, minmax(0, 1fr))',
                  lg: 'repeat(3, minmax(0, 1fr))',
                },
                minWidth: 0,
              }}
            >
              {lotesDisponibles.map((lote) => (
                <LoteInventarioCard key={lote.loteCafeId} lote={lote} />
              ))}
            </Box>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}
