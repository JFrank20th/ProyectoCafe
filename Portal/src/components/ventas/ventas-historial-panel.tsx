'use client';

import { Fragment, useEffect, useRef, useState } from 'react';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch, invalidateApiCache } from '@/lib/api/client';
import { formatGrams } from '@/lib/inventario/cafe';
import { type Cliente } from '@/lib/ventas/clientes';
import {
  buildVentasHistorialQuery,
  ESTADO_PAGO_SIN_COBRO,
  SIN_CLIENTE_FILTRO,
  type VentasHistorialDireccion,
  type VentasHistorialOrdenPor,
} from '@/lib/ventas/historial';
import {
  desglosarPresentacionesVenta,
  esVentaRegistrada,
  esVentaSinCobro,
  estadoEntregaTranslationKey,
  estadoPagoVentaTranslationKey,
  type LoteVentaOpcion,
  type PresentacionVentaHistorial,
  type VentaHistorialItem,
  type VentaResumenClientesItem,
  type VentasHistorialResponse,
  type VentasResumenClientesResponse,
} from '@/lib/ventas/ventas';
import { formatCop, formatDate } from '@/lib/dashboard/format';
import { formatInstant, isDateOnlyAfter } from '@/lib/fechas';
import { TABLE_CONTAINER_SX, tableSx } from '@/lib/ui/table-styles';
import { withAlpha } from '@/theme/berry/color-utils';

import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import Chip from '@mui/material/Chip';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Collapse from '@mui/material/Collapse';
import IconButton from '@mui/material/IconButton';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TablePagination from '@mui/material/TablePagination';
import TableRow from '@mui/material/TableRow';
import TableSortLabel from '@mui/material/TableSortLabel';
import TextField from '@mui/material/TextField';
import ToggleButton from '@mui/material/ToggleButton';
import ToggleButtonGroup from '@mui/material/ToggleButtonGroup';
import Typography from '@mui/material/Typography';
import useMediaQuery from '@mui/material/useMediaQuery';

import SearchIcon from '@mui/icons-material/Search';
import {
  IconChevronDown,
  IconChevronRight,
  IconCircleCheck,
  IconCircleHalf2,
  IconClockHour4,
  IconFilter,
  IconHelpCircle,
} from '@tabler/icons-react';

import {
  MultiAutocompleteFilter,
  MultiSelectFilter,
  type FilterOption,
} from './multi-select-filter';
import { VentaDetalleDialog } from './venta-detalle-dialog';

type EstadoPagoChipColor = 'warning' | 'info' | 'success' | 'default';

const PAGE_SIZE_OPTIONS = [25, 50, 100] as const;
const DEFAULT_PAGE_SIZE = 25;
const GROUP_SALES_PAGE_SIZE = 5;

type VistaHistorial = 'flat' | 'grouped';

type GrupoOrdenKey = VentasHistorialOrdenPor;

type OrdenGrupos = {
  key: GrupoOrdenKey;
  direction: VentasHistorialDireccion;
};

const ORDEN_GRUPOS_INICIAL: OrdenGrupos = { key: 'total', direction: 'desc' };

type FiltrosVentas = {
  numeroVenta: string;
  clienteIds: string[];
  loteCafeIds: string[];
  estados: string[];
  estadosPago: string[];
  estadosEntrega: string[];
  fechaDesde: string;
  fechaHasta: string;
};

function grupoKey(grupo: Pick<VentaResumenClientesItem, 'clienteId'>) {
  return grupo.clienteId == null ? 'sin-cliente' : `cliente-${grupo.clienteId}`;
}

function sameStringList(a: readonly string[], b: readonly string[]) {
  if (a.length !== b.length) return false;
  const sortedA = [...a].sort();
  const sortedB = [...b].sort();
  return sortedA.every((value, index) => value === sortedB[index]);
}

function sameFilters(a: FiltrosVentas, b: FiltrosVentas) {
  return (
    a.numeroVenta.trim() === b.numeroVenta.trim() &&
    a.fechaDesde.trim() === b.fechaDesde.trim() &&
    a.fechaHasta.trim() === b.fechaHasta.trim() &&
    sameStringList(a.clienteIds, b.clienteIds) &&
    sameStringList(a.loteCafeIds, b.loteCafeIds) &&
    sameStringList(a.estados, b.estados) &&
    sameStringList(a.estadosPago, b.estadosPago) &&
    sameStringList(a.estadosEntrega, b.estadosEntrega)
  );
}

function hasAnyFilter(filtros: FiltrosVentas) {
  return (
    Boolean(filtros.numeroVenta.trim()) ||
    Boolean(filtros.fechaDesde.trim()) ||
    Boolean(filtros.fechaHasta.trim()) ||
    filtros.clienteIds.length > 0 ||
    filtros.loteCafeIds.length > 0 ||
    filtros.estados.length > 0 ||
    filtros.estadosPago.length > 0 ||
    filtros.estadosEntrega.length > 0
  );
}

function estadoPagoChipColor(
  estado: number | null,
  sinCobro = false,
  noAplicable = false,
): EstadoPagoChipColor {
  if (noAplicable) return 'default';
  if (sinCobro) return 'default';
  if (estado === 3) return 'success';
  if (estado === 2) return 'info';
  if (estado === 1) return 'warning';
  return 'default';
}

function estadoPagoChipIcon(estado: number | null, sinCobro = false, noAplicable = false) {
  if (noAplicable) return <IconHelpCircle size={14} aria-hidden="true" />;
  if (sinCobro) return <IconCircleCheck size={14} aria-hidden="true" />;
  if (estado === 3) return <IconCircleCheck size={14} aria-hidden="true" />;
  if (estado === 2) return <IconCircleHalf2 size={14} aria-hidden="true" />;
  if (estado === 1) return <IconClockHour4 size={14} aria-hidden="true" />;
  return <IconHelpCircle size={14} aria-hidden="true" />;
}

function estadoEntregaChipColor(estado: number): 'warning' | 'info' | 'success' {
  if (estado === 4) return 'success';
  if (estado === 3) return 'info';
  return 'warning';
}

function estadoVentaChipColor(estado: number): 'success' | 'warning' | 'error' {
  if (estado === 1) return 'success';
  if (estado === 2) return 'warning';
  return 'error';
}

function DesglosePresentacionesCell({
  presentaciones,
  totalUnidades,
  locale,
  totalLabel,
}: {
  presentaciones: readonly PresentacionVentaHistorial[] | null | undefined;
  totalUnidades: number;
  locale: string;
  totalLabel: string;
}) {
  if (!Array.isArray(presentaciones) || presentaciones.length === 0) {
    return <Typography variant="body2">{totalUnidades}</Typography>;
  }

  const desglose = desglosarPresentacionesVenta(presentaciones).filter(
    (item) => item.cantidadPaquetes > 0,
  );

  return (
    <Stack spacing={0.25} alignItems="flex-end">
      {desglose.length > 0 ? (
        <Stack
          direction="row"
          spacing={1}
          useFlexGap
          flexWrap="wrap"
          justifyContent="flex-end"
          alignItems="flex-end"
        >
          {desglose.map((item) => {
            const label =
              item.presentacionNombre || formatGrams(locale, item.pesoUnitarioGramos);
            return (
              <Box
                key={item.presentacionCafeId ?? `estandar-${item.pesoUnitarioGramos}`}
                sx={{ minWidth: 40, textAlign: 'right' }}
              >
                <Typography
                  variant="caption"
                  color="text.secondary"
                  display="block"
                  sx={{ lineHeight: 1.2, fontSize: '0.68rem', whiteSpace: 'nowrap' }}
                >
                  {label}
                </Typography>
                <Typography
                  variant="body2"
                  sx={{
                    lineHeight: 1.25,
                    fontWeight: 700,
                    color: 'text.primary',
                    fontVariantNumeric: 'tabular-nums',
                  }}
                >
                  {item.cantidadPaquetes}
                </Typography>
              </Box>
            );
          })}
        </Stack>
      ) : null}
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{ lineHeight: 1.1, fontSize: '0.68rem' }}
      >
        {`${totalLabel}: ${totalUnidades}`}
      </Typography>
    </Stack>
  );
}

export type VentasHistorialPanelProps = {
  canView: boolean;
  canQueryMovements: boolean;
  canRegisterPayments?: boolean;
  canUpdateDelivery?: boolean;
  canCancelSale?: boolean;
  canAnulateSale?: boolean;
  canAnularPayments?: boolean;
  refreshToken?: number;
};

export function VentasHistorialPanel({
  canView,
  canQueryMovements,
  canRegisterPayments = false,
  canUpdateDelivery = false,
  canCancelSale = false,
  canAnulateSale = false,
  canAnularPayments = false,
  refreshToken = 0,
}: VentasHistorialPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');
  const locale = useLocale();
  const isDesktop = useMediaQuery('(min-width:900px)', { noSsr: true });

  const [vista, setVista] = useState<VistaHistorial>('flat');
  const [response, setResponse] = useState<VentasHistorialResponse | null>(null);
  const [resumenClientes, setResumenClientes] =
    useState<VentasResumenClientesResponse | null>(null);
  const [ordenGrupos, setOrdenGrupos] = useState<OrdenGrupos>(ORDEN_GRUPOS_INICIAL);
  const [expandedGroupKey, setExpandedGroupKey] = useState<string | null>(null);
  const [groupVentas, setGroupVentas] = useState<VentasHistorialResponse | null>(null);
  const [groupVentasLoading, setGroupVentasLoading] = useState(false);
  const [groupVentasError, setGroupVentasError] = useState<string | null>(null);
  const [groupVentasPagina, setGroupVentasPagina] = useState(1);
  const [clientes, setClientes] = useState<Cliente[]>([]);
  const [lotes, setLotes] = useState<LoteVentaOpcion[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [appliedFilters, setAppliedFilters] = useState<FiltrosVentas | null>(null);
  const [pagina, setPagina] = useState(1);
  const [tamanoPagina, setTamanoPagina] = useState<number>(DEFAULT_PAGE_SIZE);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [dateError, setDateError] = useState<string | null>(null);
  const [numeroError, setNumeroError] = useState<string | null>(null);

  const [numeroFiltro, setNumeroFiltro] = useState('');
  const [clienteFiltro, setClienteFiltro] = useState<string[]>([]);
  const [loteFiltro, setLoteFiltro] = useState<string[]>([]);
  const [estadoFiltro, setEstadoFiltro] = useState<string[]>([]);
  const [estadoPagoFiltro, setEstadoPagoFiltro] = useState<string[]>([]);
  const [estadoEntregaFiltro, setEstadoEntregaFiltro] = useState<string[]>([]);
  const [fechaDesde, setFechaDesde] = useState('');
  const [fechaHasta, setFechaHasta] = useState('');

  const [selectedVenta, setSelectedVenta] = useState<VentaHistorialItem | null>(null);
  const [detailOpen, setDetailOpen] = useState(false);

  const requestIdRef = useRef(0);
  const abortRef = useRef<AbortController | null>(null);
  const clientesRequestedRef = useRef(false);
  const lotesRequestedRef = useRef(false);
  const appliedFiltersRef = useRef<FiltrosVentas | null>(null);
  const paginaRef = useRef(1);
  const tamanoPaginaRef = useRef<number>(DEFAULT_PAGE_SIZE);
  const vistaRef = useRef<VistaHistorial>('flat');
  const ordenGruposRef = useRef<OrdenGrupos>(ORDEN_GRUPOS_INICIAL);
  const expandedGroupRef = useRef<VentaResumenClientesItem | null>(null);
  const expandedGroupKeyRef = useRef<string | null>(null);
  const groupVentasPaginaRef = useRef(1);
  const groupRequestIdRef = useRef(0);
  const groupAbortRef = useRef<AbortController | null>(null);

  appliedFiltersRef.current = appliedFilters;
  paginaRef.current = pagina;
  tamanoPaginaRef.current = tamanoPagina;
  vistaRef.current = vista;
  ordenGruposRef.current = ordenGrupos;
  expandedGroupKeyRef.current = expandedGroupKey;
  groupVentasPaginaRef.current = groupVentasPagina;

  async function loadVentas(
    filtros: FiltrosVentas,
    paginaSolicitada: number,
    tamanoSolicitado: number,
  ) {
    if (!canView) return;
    const requestId = ++requestIdRef.current;
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setLoading(true);
    setError(null);
    setResponse(null);
    try {
      const query = buildVentasHistorialQuery({
        ...filtros,
        pagina: paginaSolicitada,
        tamanoPagina: tamanoSolicitado,
      });
      const url = `/api/v1/ventas/ventas?${query}`;
      const data = await apiFetch<VentasHistorialResponse>(url, {
        signal: controller.signal,
      });
      if (requestId !== requestIdRef.current) return;
      setResponse(data);
      setPagina(data.pagina || paginaSolicitada);
    } catch (requestError) {
      if (requestId !== requestIdRef.current || controller.signal.aborted) return;
      setError(requestError instanceof Error ? requestError.message : ts('errorLoadingVentas'));
    } finally {
      if (requestId === requestIdRef.current) setLoading(false);
    }
  }

  async function loadResumenClientes(
    filtros: FiltrosVentas,
    paginaSolicitada: number,
    tamanoSolicitado: number,
    ordenSolicitado: OrdenGrupos,
  ) {
    if (!canView) return;
    const requestId = ++requestIdRef.current;
    abortRef.current?.abort();
    const controller = new AbortController();
    abortRef.current = controller;
    setLoading(true);
    setError(null);
    setResumenClientes(null);
    try {
      const query = buildVentasHistorialQuery({
        ...filtros,
        pagina: paginaSolicitada,
        tamanoPagina: tamanoSolicitado,
        ordenarPor: ordenSolicitado.key,
        direccion: ordenSolicitado.direction,
      });
      const url = `/api/v1/ventas/ventas/resumen-clientes?${query}`;
      const data = await apiFetch<VentasResumenClientesResponse>(url, {
        signal: controller.signal,
      });
      if (requestId !== requestIdRef.current) return;
      setResumenClientes(data);
      setPagina(data.pagina || paginaSolicitada);
    } catch (requestError) {
      if (requestId !== requestIdRef.current || controller.signal.aborted) return;
      setError(requestError instanceof Error ? requestError.message : ts('errorLoadingVentas'));
    } finally {
      if (requestId === requestIdRef.current) setLoading(false);
    }
  }

  const loadVentasRef = useRef(loadVentas);
  loadVentasRef.current = loadVentas;
  const loadResumenClientesRef = useRef(loadResumenClientes);
  loadResumenClientesRef.current = loadResumenClientes;

  function clearExpandedGroup() {
    groupRequestIdRef.current += 1;
    groupAbortRef.current?.abort();
    groupAbortRef.current = null;
    expandedGroupRef.current = null;
    expandedGroupKeyRef.current = null;
    groupVentasPaginaRef.current = 1;
    setExpandedGroupKey(null);
    setGroupVentas(null);
    setGroupVentasError(null);
    setGroupVentasLoading(false);
    setGroupVentasPagina(1);
  }

  async function loadVentasGrupo(
    grupo: VentaResumenClientesItem,
    paginaSolicitada: number,
  ) {
    const filtros = appliedFiltersRef.current;
    if (!canView || !filtros) return;
    const requestId = ++groupRequestIdRef.current;
    groupAbortRef.current?.abort();
    const controller = new AbortController();
    groupAbortRef.current = controller;
    setGroupVentasLoading(true);
    setGroupVentasError(null);
    setGroupVentas(null);
    try {
      const filtrosGrupo: FiltrosVentas = {
        ...filtros,
        clienteIds:
          grupo.clienteId == null ? [SIN_CLIENTE_FILTRO] : [String(grupo.clienteId)],
      };
      const query = buildVentasHistorialQuery({
        ...filtrosGrupo,
        pagina: paginaSolicitada,
        tamanoPagina: GROUP_SALES_PAGE_SIZE,
      });
      const data = await apiFetch<VentasHistorialResponse>(
        `/api/v1/ventas/ventas?${query}`,
        { signal: controller.signal },
      );
      if (requestId !== groupRequestIdRef.current) return;
      setGroupVentas(data);
      setGroupVentasPagina(data.pagina || paginaSolicitada);
    } catch (requestError) {
      if (requestId !== groupRequestIdRef.current || controller.signal.aborted) return;
      setGroupVentasError(
        requestError instanceof Error ? requestError.message : ts('errorLoadingVentas'),
      );
    } finally {
      if (requestId === groupRequestIdRef.current) setGroupVentasLoading(false);
    }
  }

  const loadVentasGrupoRef = useRef(loadVentasGrupo);
  loadVentasGrupoRef.current = loadVentasGrupo;

  async function loadClientes() {
    try {
      const list = await apiFetch<Cliente[]>('/api/v1/ventas/clientes');
      setClientes(list);
    } catch {
      // Opcional para el filtro.
    }
  }

  async function loadLotes() {
    try {
      const list = await apiFetch<LoteVentaOpcion[]>('/api/v1/ventas/ventas/lotes');
      setLotes(list);
    } catch {
      // Opcional para el filtro; el historial sigue disponible.
    }
  }

  function ensureClientesLoaded() {
    if (!canView || clientesRequestedRef.current) return;
    clientesRequestedRef.current = true;
    void loadClientes();
  }

  function ensureLotesLoaded() {
    if (!canView || lotesRequestedRef.current) return;
    lotesRequestedRef.current = true;
    void loadLotes();
  }

  function snapshotDraft(): FiltrosVentas {
    return {
      numeroVenta: numeroFiltro.trim(),
      clienteIds: [...clienteFiltro],
      loteCafeIds: [...loteFiltro],
      estados: [...estadoFiltro],
      estadosPago: [...estadoPagoFiltro],
      estadosEntrega: [...estadoEntregaFiltro],
      fechaDesde: fechaDesde.trim(),
      fechaHasta: fechaHasta.trim(),
    };
  }

  function handleSearch() {
    const snapshot = snapshotDraft();
    let hasValidationError = false;
    if (
      snapshot.numeroVenta &&
      (!/^\d+$/.test(snapshot.numeroVenta) || Number(snapshot.numeroVenta) < 1)
    ) {
      setNumeroError(ts('saleNumberInvalid'));
      hasValidationError = true;
    } else {
      setNumeroError(null);
    }
    if (
      snapshot.fechaDesde &&
      snapshot.fechaHasta &&
      isDateOnlyAfter(snapshot.fechaDesde, snapshot.fechaHasta)
    ) {
      setDateError(ts('dateRangeInvalid'));
      hasValidationError = true;
    } else {
      setDateError(null);
    }
    if (hasValidationError) return;
    if (snapshot.clienteIds.length > 0) ensureClientesLoaded();
    if (snapshot.loteCafeIds.length > 0) ensureLotesLoaded();
    clearExpandedGroup();
    setAppliedFilters(snapshot);
    setPagina(1);
    if (vista === 'grouped') {
      void loadResumenClientes(snapshot, 1, tamanoPagina, ordenGrupos);
    } else {
      void loadVentas(snapshot, 1, tamanoPagina);
    }
  }

  function handleClear() {
    requestIdRef.current += 1;
    abortRef.current?.abort();
    abortRef.current = null;
    clearExpandedGroup();
    setNumeroFiltro('');
    setClienteFiltro([]);
    setLoteFiltro([]);
    setEstadoFiltro([]);
    setEstadoPagoFiltro([]);
    setEstadoEntregaFiltro([]);
    setFechaDesde('');
    setFechaHasta('');
    setDateError(null);
    setNumeroError(null);
    setAppliedFilters(null);
    setVista('flat');
    setOrdenGrupos(ORDEN_GRUPOS_INICIAL);
    setResponse(null);
    setResumenClientes(null);
    setError(null);
    setLoading(false);
    setPagina(1);
    setTamanoPagina(DEFAULT_PAGE_SIZE);
    setFiltersOpen(false);
  }

  function handleRefresh() {
    if (!appliedFilters || loading) return;
    invalidateApiCache();
    if (vista === 'grouped') {
      void loadResumenClientes(appliedFilters, pagina, tamanoPagina, ordenGrupos);
      const grupoExpandido = expandedGroupRef.current;
      if (grupoExpandido) {
        void loadVentasGrupo(grupoExpandido, groupVentasPaginaRef.current);
      }
    } else {
      void loadVentas(appliedFilters, pagina, tamanoPagina);
    }
  }

  function handleViewChange(nextVista: VistaHistorial | null) {
    if (!nextVista || nextVista === vista) return;
    setVista(nextVista);
    clearExpandedGroup();
    setPagina(1);
    const filtros = appliedFiltersRef.current;
    if (!filtros) {
      setError(null);
      setLoading(false);
      return;
    }
    if (nextVista === 'grouped') {
      setResponse(null);
      void loadResumenClientes(filtros, 1, tamanoPaginaRef.current, ordenGruposRef.current);
    } else {
      setResumenClientes(null);
      void loadVentas(filtros, 1, tamanoPaginaRef.current);
    }
  }

  function handleGroupSort(key: GrupoOrdenKey) {
    const actual = ordenGruposRef.current;
    const next: OrdenGrupos =
      actual.key === key
        ? { key, direction: actual.direction === 'asc' ? 'desc' : 'asc' }
        : { key, direction: 'asc' };
    ordenGruposRef.current = next;
    setOrdenGrupos(next);
    clearExpandedGroup();
    setPagina(1);
    const filtros = appliedFiltersRef.current;
    if (filtros) {
      void loadResumenClientes(filtros, 1, tamanoPaginaRef.current, next);
    }
  }

  function handleRetry() {
    const filtros = appliedFiltersRef.current;
    if (!filtros) return;
    if (vistaRef.current === 'grouped') {
      void loadResumenClientesRef.current(
        filtros,
        paginaRef.current,
        tamanoPaginaRef.current,
        ordenGruposRef.current,
      );
    } else {
      void loadVentasRef.current(filtros, paginaRef.current, tamanoPaginaRef.current);
    }
  }

  function handlePageChange(_event: unknown, nextPage: number) {
    const filtros = appliedFiltersRef.current;
    if (!filtros) return;
    const nextPagina = nextPage + 1;
    setPagina(nextPagina);
    if (vistaRef.current === 'grouped') {
      clearExpandedGroup();
      void loadResumenClientes(
        filtros,
        nextPagina,
        tamanoPaginaRef.current,
        ordenGruposRef.current,
      );
    } else {
      void loadVentas(filtros, nextPagina, tamanoPaginaRef.current);
    }
  }

  function handleRowsPerPageChange(nextSize: number) {
    setTamanoPagina(nextSize);
    setPagina(1);
    const filtros = appliedFiltersRef.current;
    if (!filtros) return;
    if (vistaRef.current === 'grouped') {
      clearExpandedGroup();
      void loadResumenClientes(filtros, 1, nextSize, ordenGruposRef.current);
    } else {
      void loadVentas(filtros, 1, nextSize);
    }
  }

  function handleToggleGroup(grupo: VentaResumenClientesItem) {
    const key = grupoKey(grupo);
    if (expandedGroupKeyRef.current === key) {
      clearExpandedGroup();
      return;
    }
    groupRequestIdRef.current += 1;
    groupAbortRef.current?.abort();
    groupAbortRef.current = null;
    expandedGroupKeyRef.current = key;
    expandedGroupRef.current = grupo;
    groupVentasPaginaRef.current = 1;
    setExpandedGroupKey(key);
    setGroupVentas(null);
    setGroupVentasError(null);
    setGroupVentasPagina(1);
    void loadVentasGrupo(grupo, 1);
  }

  function handleGroupPageChange(_event: unknown, nextPage: number) {
    const grupo = expandedGroupRef.current;
    if (!grupo) return;
    const nextPagina = nextPage + 1;
    groupVentasPaginaRef.current = nextPagina;
    setGroupVentasPagina(nextPagina);
    void loadVentasGrupo(grupo, nextPagina);
  }

  function handleToggleFilters() {
    const next = !filtersOpen;
    setFiltersOpen(next);
    if (next) {
      ensureClientesLoaded();
      ensureLotesLoaded();
    }
  }

  function handleFieldKeyDown(event: React.KeyboardEvent<HTMLElement>) {
    const target = event.target as HTMLElement | null;
    if (
      event.key === 'Enter' &&
      target?.tagName === 'INPUT' &&
      target.getAttribute('role') !== 'combobox'
    ) {
      event.preventDefault();
      handleSearch();
    }
  }

  useEffect(() => {
    ensureClientesLoaded();
    ensureLotesLoaded();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [canView]);

  useEffect(() => {
    const filtros = appliedFiltersRef.current;
    if (!filtros) return;
    invalidateApiCache();
    if (vistaRef.current === 'grouped') {
      void loadResumenClientesRef.current(
        filtros,
        paginaRef.current,
        tamanoPaginaRef.current,
        ordenGruposRef.current,
      );
      const grupoExpandido = expandedGroupRef.current;
      if (grupoExpandido) {
        void loadVentasGrupoRef.current(grupoExpandido, groupVentasPaginaRef.current);
      }
    } else {
      void loadVentasRef.current(
        filtros,
        paginaRef.current,
        tamanoPaginaRef.current,
      );
    }
  }, [refreshToken]);

  useEffect(
    () => () => {
      requestIdRef.current += 1;
      abortRef.current?.abort();
      groupRequestIdRef.current += 1;
      groupAbortRef.current?.abort();
    },
    [],
  );

  const draftSnapshot = snapshotDraft();
  const hasUnappliedChanges = appliedFilters
    ? !sameFilters(draftSnapshot, appliedFilters)
    : hasAnyFilter(draftSnapshot);

  const items = response?.items ?? [];
  const totalesResumen = response?.resumen ?? { productos: 0, total: 0, pagado: 0, saldo: 0 };
  const hasOnlyNonComputableSales =
    items.length > 0 && !items.some((venta) => esVentaRegistrada(venta));
  const groupedItems = resumenClientes?.items ?? [];
  const groupedResumen = resumenClientes?.resumen ?? {
    productos: 0,
    total: 0,
    pagado: 0,
    saldo: 0,
  };
  const hasNonComputableGroups = (resumenClientes?.totalVentasNoComputables ?? 0) > 0;

  const clienteOptions: FilterOption[] = [
    { value: SIN_CLIENTE_FILTRO, label: ts('noCliente') },
    ...clientes.map((cliente) => ({
      value: String(cliente.clienteId),
      label: cliente.nombre,
    })),
  ];
  const loteOptions: FilterOption[] = lotes.map((lote) => ({
    value: String(lote.loteCafeId),
    label: `${lote.codigoLote} · ${formatDate(locale, lote.fechaProduccion) || ts('inventoryRoastDateMissing')}`,
  }));
  const estadoOptions: FilterOption[] = [
    { value: '1', label: ts('statusRegistered') },
    { value: '2', label: ts('statusCancelled') },
    { value: '3', label: ts('statusAnnulled') },
  ];
  const estadoPagoOptions: FilterOption[] = [
    { value: '1', label: ts('paymentStatusPending') },
    { value: '2', label: ts('paymentStatusPartial') },
    { value: '3', label: ts('paymentStatusPaid') },
    { value: ESTADO_PAGO_SIN_COBRO, label: ts('paymentStatusNoCharge') },
  ];
  const estadoEntregaOptions: FilterOption[] = [
    { value: '1', label: ts('deliveryStatusPendingPreparation') },
    { value: '3', label: ts('deliveryStatusReadyToDeliver') },
    { value: '4', label: ts('deliveryStatusDelivered') },
  ];

  function optionLabel(options: readonly FilterOption[], value: string) {
    return options.find((option) => option.value === value)?.label ?? value;
  }

  function buildAppliedFilterLabels(filtros: FiltrosVentas): string[] {
    const labels: string[] = [];
    if (filtros.numeroVenta.trim()) {
      labels.push(`${ts('saleNumberFilter')}: ${filtros.numeroVenta.trim()}`);
    }
    if (filtros.fechaDesde) labels.push(`${ts('dateFrom')}: ${filtros.fechaDesde}`);
    if (filtros.fechaHasta) labels.push(`${ts('dateTo')}: ${filtros.fechaHasta}`);
    if (filtros.clienteIds.length > 0) {
      const names = filtros.clienteIds.map((id) => optionLabel(clienteOptions, id));
      labels.push(`${ts('clientLabel')}: ${names.join(', ')}`);
    }
    if (filtros.loteCafeIds.length > 0) {
      const lotNames = filtros.loteCafeIds.map((id) => {
        const lote = lotes.find((item) => String(item.loteCafeId) === id);
        return lote?.codigoLote ?? id;
      });
      labels.push(`${ts('filterByLot')}: ${lotNames.join(', ')}`);
    }
    if (filtros.estados.length > 0) {
      const values = filtros.estados.map((value) => optionLabel(estadoOptions, value));
      labels.push(`${tf('status')}: ${values.join(', ')}`);
    }
    if (filtros.estadosPago.length > 0) {
      const values = filtros.estadosPago.map((value) => optionLabel(estadoPagoOptions, value));
      labels.push(`${ts('paymentStatusLabel')}: ${values.join(', ')}`);
    }
    if (filtros.estadosEntrega.length > 0) {
      const values = filtros.estadosEntrega.map((value) =>
        optionLabel(estadoEntregaOptions, value),
      );
      labels.push(`${ts('deliveryStatusLabel')}: ${values.join(', ')}`);
    }
    return labels;
  }

  const appliedFilterLabels = appliedFilters ? buildAppliedFilterLabels(appliedFilters) : [];

  function buildActiveFilters() {
    const filters: Array<{ key: string; label: string; onDelete: () => void }> = [];

    if (numeroFiltro.trim()) {
      filters.push({
        key: 'numeroVenta',
        label: `${ts('saleNumberFilter')}: ${numeroFiltro.trim()}`,
        onDelete: () => {
          setNumeroFiltro('');
          setNumeroError(null);
        },
      });
    }

    if (fechaDesde) {
      filters.push({
        key: 'fechaDesde',
        label: `${ts('dateFrom')}: ${fechaDesde}`,
        onDelete: () => {
          setFechaDesde('');
          setDateError(null);
        },
      });
    }

    if (fechaHasta) {
      filters.push({
        key: 'fechaHasta',
        label: `${ts('dateTo')}: ${fechaHasta}`,
        onDelete: () => {
          setFechaHasta('');
          setDateError(null);
        },
      });
    }

    for (const clienteId of clienteFiltro) {
      filters.push({
        key: `cliente-${clienteId}`,
        label: `${ts('clientLabel')}: ${optionLabel(clienteOptions, clienteId)}`,
        onDelete: () =>
          setClienteFiltro((current) => current.filter((id) => id !== clienteId)),
      });
    }

    for (const loteId of loteFiltro) {
      const lote = lotes.find((item) => String(item.loteCafeId) === loteId);
      filters.push({
        key: `lote-${loteId}`,
        label: `${ts('filterByLot')}: ${lote?.codigoLote ?? loteId}`,
        onDelete: () => setLoteFiltro((current) => current.filter((id) => id !== loteId)),
      });
    }

    for (const estado of estadoFiltro) {
      filters.push({
        key: `estado-${estado}`,
        label: `${tf('status')}: ${optionLabel(estadoOptions, estado)}`,
        onDelete: () =>
          setEstadoFiltro((current) => current.filter((value) => value !== estado)),
      });
    }

    for (const estadoPago of estadoPagoFiltro) {
      filters.push({
        key: `estadoPago-${estadoPago}`,
        label: `${ts('paymentStatusLabel')}: ${optionLabel(estadoPagoOptions, estadoPago)}`,
        onDelete: () =>
          setEstadoPagoFiltro((current) =>
            current.filter((value) => value !== estadoPago),
          ),
      });
    }

    for (const estadoEntrega of estadoEntregaFiltro) {
      filters.push({
        key: `estadoEntrega-${estadoEntrega}`,
        label: `${ts('deliveryStatusLabel')}: ${optionLabel(
          estadoEntregaOptions,
          estadoEntrega,
        )}`,
        onDelete: () =>
          setEstadoEntregaFiltro((current) =>
            current.filter((value) => value !== estadoEntrega),
          ),
      });
    }

    return filters;
  }

  const activeFilters = buildActiveFilters();
  const activeFiltersCount = activeFilters.length;
  const canClearFilters =
    hasAnyFilter(draftSnapshot) ||
    Boolean(appliedFilters) ||
    Boolean(dateError) ||
    Boolean(numeroError) ||
    vista === 'grouped' ||
    ordenGrupos.key !== ORDEN_GRUPOS_INICIAL.key ||
    ordenGrupos.direction !== ORDEN_GRUPOS_INICIAL.direction;
  const filtersVisible = isDesktop || filtersOpen;

  const { sortedRows: sortedItems, sortProps: ventaSortProps } = useTableSort(
    items,
    {
      numero: (venta) => venta.numeroVenta,
      fecha: (venta) => venta.fechaVenta,
      cliente: (venta) => venta.clienteNombre,
      lote: (venta) => venta.codigosLote.join(', '),
      productos: (venta) => venta.unidades,
      total: (venta) => venta.total,
      pagado: (venta) => venta.montoPagado,
      saldo: (venta) => (esVentaRegistrada(venta) ? venta.saldoPendiente : 0),
      estado: (venta) => venta.estado,
      estadoPago: (venta) => venta.estadoPago,
      estadoEntrega: (venta) => venta.estadoEntrega,
    },
  );

  function estadoLabel(estado: number) {
    if (estado === 1) return ts('statusRegistered');
    if (estado === 2) return ts('statusCancelled');
    return ts('statusAnnulled');
  }

  function estadoPagoLabel(venta: VentaHistorialItem) {
    if (!esVentaRegistrada(venta)) return ts('paymentStatusNotApplicable');
    return ts(estadoPagoVentaTranslationKey(venta));
  }

  function estadoEntregaLabel(estado: number) {
    return ts(estadoEntregaTranslationKey(estado));
  }

  function openDetail(venta: VentaHistorialItem) {
    setSelectedVenta(venta);
    setDetailOpen(true);
  }

  function handleDetailUpdated() {
    const filtros = appliedFiltersRef.current;
    if (!filtros) return;
    invalidateApiCache();
    if (vistaRef.current === 'grouped') {
      void loadResumenClientesRef.current(
        filtros,
        paginaRef.current,
        tamanoPaginaRef.current,
        ordenGruposRef.current,
      );
      const grupoExpandido = expandedGroupRef.current;
      if (grupoExpandido) {
        void loadVentasGrupoRef.current(grupoExpandido, groupVentasPaginaRef.current);
      }
    } else {
      void loadVentasRef.current(
        filtros,
        paginaRef.current,
        tamanoPaginaRef.current,
      );
    }
  }

  const cardSubheader =
    vista === 'grouped'
      ? resumenClientes
        ? ts('salesGroupSummaryCount', {
            clients: resumenClientes.totalGrupos,
            sales: resumenClientes.totalVentas,
          })
        : undefined
      : response
        ? ts('salesHistoryCount', { count: response.total })
        : undefined;
  const barStatusText =
    cardSubheader ?? ts('activeFiltersCount', { count: activeFiltersCount });

  function groupSortDirection(key: GrupoOrdenKey): VentasHistorialDireccion {
    return ordenGrupos.key === key ? ordenGrupos.direction : 'asc';
  }

  if (!canView) {
    return <Alert severity="info">{ts('ventasHistoryNoPermission')}</Alert>;
  }

  return (
    <Card variant="outlined">
      <CardHeader
        title={ts('salesHistoryTitle')}
        subheader={cardSubheader}
        action={
          <Button
            variant="outlined"
            size="small"
            onClick={handleRefresh}
            disabled={loading || !appliedFilters}
          >
            {tc('refresh')}
          </Button>
        }
      />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {error ? (
            <Alert
              severity="error"
              action={
                appliedFilters ? (
                  <Button
                    color="inherit"
                    size="small"
                    onClick={handleRetry}
                    disabled={loading}
                  >
                    {ts('retryActionLabel')}
                  </Button>
                ) : undefined
              }
            >
              {error}
            </Alert>
          ) : null}
          {(vista === 'grouped' ? hasNonComputableGroups : hasOnlyNonComputableSales) ? (
            <Alert severity="info">{ts('salesHistoryNonComputableNotice')}</Alert>
          ) : null}

          <Box
            onKeyDown={handleFieldKeyDown}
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
                  onClick={handleToggleFilters}
                  aria-expanded={filtersOpen}
                  aria-controls="ventas-history-filters"
                  sx={{ display: { xs: 'inline-flex', md: 'none' } }}
                >
                  {ts('inventoryFilters')}
                  {activeFiltersCount > 0 ? ` (${activeFiltersCount})` : ''}
                </Button>
                <ToggleButtonGroup
                  value={vista}
                  exclusive
                  size="small"
                  onChange={(_event, value: VistaHistorial | null) => handleViewChange(value)}
                  aria-label={ts('viewModeLabel')}
                  sx={{ flexWrap: 'wrap', maxWidth: '100%' }}
                >
                  <ToggleButton
                    value="flat"
                    sx={{ px: 1.25, py: 0.375, color: 'text.secondary' }}
                  >
                    {ts('viewModeSales')}
                  </ToggleButton>
                  <ToggleButton
                    value="grouped"
                    sx={{ px: 1.25, py: 0.375, color: 'text.secondary' }}
                  >
                    {ts('viewModeByClient')}
                  </ToggleButton>
                </ToggleButtonGroup>
                <Typography variant="body2" color="text.secondary" aria-live="polite">
                  {barStatusText}
                </Typography>
              </Stack>

              <Stack
                direction="row"
                spacing={1}
                alignItems="center"
                useFlexGap
                flexWrap="wrap"
                sx={{ minWidth: 0 }}
              >
                <Button
                  variant="contained"
                  size="small"
                  startIcon={<SearchIcon />}
                  onClick={handleSearch}
                >
                  {ts('searchButtonLabel')}
                </Button>
                <Button
                  variant="text"
                  color="secondary"
                  size="small"
                  onClick={handleClear}
                  disabled={!canClearFilters}
                >
                  {ts('clearFiltersLabel')}
                </Button>
              </Stack>
            </Stack>

            <Collapse in={filtersVisible} timeout="auto">
              <Box
                id="ventas-history-filters"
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
                <TextField
                  fullWidth
                  size="small"
                  label={ts('saleNumberFilter')}
                  value={numeroFiltro}
                  onChange={(event) => {
                    setNumeroFiltro(event.target.value);
                    if (numeroError) setNumeroError(null);
                  }}
                  error={Boolean(numeroError)}
                  helperText={numeroError ?? undefined}
                  slotProps={{ htmlInput: { inputMode: 'numeric' } }}
                  sx={{ minWidth: 0 }}
                />

                <TextField
                  fullWidth
                  size="small"
                  type="date"
                  label={ts('dateFrom')}
                  value={fechaDesde}
                  onChange={(event) => {
                    setFechaDesde(event.target.value);
                    if (dateError) setDateError(null);
                  }}
                  slotProps={{ inputLabel: { shrink: true } }}
                  sx={{ minWidth: 0 }}
                />

                <TextField
                  fullWidth
                  size="small"
                  type="date"
                  label={ts('dateTo')}
                  value={fechaHasta}
                  onChange={(event) => {
                    setFechaHasta(event.target.value);
                    if (dateError) setDateError(null);
                  }}
                  error={Boolean(dateError)}
                  helperText={dateError ?? undefined}
                  slotProps={{ inputLabel: { shrink: true } }}
                  sx={{ minWidth: 0 }}
                />

                <MultiAutocompleteFilter
                  id="historial-cliente-filtro"
                  label={ts('clientLabel')}
                  options={clienteOptions}
                  value={clienteFiltro}
                  onChange={setClienteFiltro}
                  sx={{ minWidth: 0 }}
                />

                <MultiAutocompleteFilter
                  id="historial-lote-filtro"
                  label={ts('filterByLot')}
                  options={loteOptions}
                  value={loteFiltro}
                  onChange={setLoteFiltro}
                  sx={{ minWidth: 0 }}
                />

                <MultiSelectFilter
                  id="historial-estado-filtro"
                  label={tf('status')}
                  options={estadoOptions}
                  value={estadoFiltro}
                  onChange={setEstadoFiltro}
                  emptyLabel={ts('allStatuses')}
                  sx={{ minWidth: 0 }}
                />

                <MultiSelectFilter
                  id="historial-estado-pago-filtro"
                  label={ts('paymentStatusLabel')}
                  options={estadoPagoOptions}
                  value={estadoPagoFiltro}
                  onChange={setEstadoPagoFiltro}
                  emptyLabel={ts('allPaymentStatuses')}
                  sx={{ minWidth: 0 }}
                />

                <MultiSelectFilter
                  id="historial-estado-entrega-filtro"
                  label={ts('deliveryStatusLabel')}
                  options={estadoEntregaOptions}
                  value={estadoEntregaFiltro}
                  onChange={setEstadoEntregaFiltro}
                  emptyLabel={ts('allDeliveryStatuses')}
                  sx={{ minWidth: 0 }}
                />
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

          {appliedFilters ? (
            <Box>
              <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600 }}>
                {ts('appliedFiltersLabel')}
              </Typography>
              <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" sx={{ mt: 0.5 }}>
                {appliedFilterLabels.length === 0 ? (
                  <Chip size="small" variant="outlined" label={ts('appliedFiltersNone')} />
                ) : (
                  appliedFilterLabels.map((label) => (
                    <Chip key={label} size="small" variant="outlined" label={label} />
                  ))
                )}
              </Stack>
            </Box>
          ) : null}

          {hasUnappliedChanges ? (
            <Alert severity="warning">{ts('unappliedChangesNotice')}</Alert>
          ) : null}

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : error ? null : !appliedFilters ? (
            <Alert severity="info">{ts('initialSearchPrompt')}</Alert>
          ) : vista === 'grouped' ? (
            !resumenClientes ? null : groupedItems.length === 0 ? (
              <Alert severity="info">{ts('noClientSummariesForFilters')}</Alert>
            ) : (
              <Box>
                <TableContainer sx={TABLE_CONTAINER_SX}>
                  <Table stickyHeader size="small" sx={tableSx(1120)}>
                    <TableHead>
                      <TableRow>
                        <SortableTableCell
                          columnKey="cliente"
                          activeKey={ordenGrupos.key}
                          direction={groupSortDirection('cliente')}
                          onSort={handleGroupSort}
                        >
                          {ts('clientLabel')}
                        </SortableTableCell>
                        <SortableTableCell
                          align="right"
                          columnKey="ventas"
                          activeKey={ordenGrupos.key}
                          direction={groupSortDirection('ventas')}
                          onSort={handleGroupSort}
                        >
                          {ts('salesCountLabel')}
                        </SortableTableCell>
                        <SortableTableCell
                          align="right"
                          columnKey="unidades"
                          activeKey={ordenGrupos.key}
                          direction={groupSortDirection('unidades')}
                          onSort={handleGroupSort}
                        >
                          {ts('unitsColumnLabel')}
                        </SortableTableCell>
                        <TableCell
                          align="right"
                          sortDirection={
                            ordenGrupos.key === 'total' || ordenGrupos.key === 'pagado'
                              ? ordenGrupos.direction
                              : false
                          }
                          aria-sort={
                            ordenGrupos.key === 'total' || ordenGrupos.key === 'pagado'
                              ? ordenGrupos.direction === 'asc'
                                ? 'ascending'
                                : 'descending'
                              : 'none'
                          }
                        >
                          <Stack
                            direction="row"
                            spacing={0.5}
                            justifyContent="flex-end"
                            alignItems="center"
                          >
                            <TableSortLabel
                              active={ordenGrupos.key === 'total'}
                              direction={groupSortDirection('total')}
                              onClick={() => handleGroupSort('total')}
                            >
                              {ts('totalLabel')}
                            </TableSortLabel>
                            <Typography
                              variant="inherit"
                              component="span"
                              color="text.secondary"
                            >
                              /
                            </Typography>
                            <TableSortLabel
                              active={ordenGrupos.key === 'pagado'}
                              direction={groupSortDirection('pagado')}
                              onClick={() => handleGroupSort('pagado')}
                            >
                              {ts('paidLabel')}
                            </TableSortLabel>
                          </Stack>
                        </TableCell>
                        <SortableTableCell
                          align="right"
                          columnKey="saldo"
                          activeKey={ordenGrupos.key}
                          direction={groupSortDirection('saldo')}
                          onSort={handleGroupSort}
                        >
                          {ts('balanceLabel')}
                        </SortableTableCell>
                        <SortableTableCell
                          columnKey="ultimaVenta"
                          activeKey={ordenGrupos.key}
                          direction={groupSortDirection('ultimaVenta')}
                          onSort={handleGroupSort}
                        >
                          {ts('lastSaleColumnLabel')}
                        </SortableTableCell>
                        <TableCell align="right">{tf('actions')}</TableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                      {groupedItems.map((grupo) => {
                        const key = grupoKey(grupo);
                        const expandido = expandedGroupKey === key;
                        const clienteNombre = grupo.clienteNombre || ts('noCliente');
                        return (
                          <Fragment key={key}>
                            <TableRow
                              hover
                              selected={expandido}
                              sx={expandido ? { '& > td': { borderBottom: 0 } } : undefined}
                            >
                              <TableCell>
                                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                  {clienteNombre}
                                </Typography>
                              </TableCell>
                              <TableCell align="right">
                                <Stack spacing={0.5} alignItems="flex-end">
                                  <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                    {grupo.ventasRegistradas}
                                  </Typography>
                                  {grupo.ventasNoComputables > 0 ? (
                                    <Chip
                                      size="small"
                                      variant="outlined"
                                      color="warning"
                                      label={ts('nonComputableSalesBadge', {
                                        count: grupo.ventasNoComputables,
                                      })}
                                    />
                                  ) : null}
                                </Stack>
                              </TableCell>
                              <TableCell align="right">{grupo.unidades}</TableCell>
                              <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                                <Stack spacing={0.25} alignItems="flex-end">
                                  <Typography variant="body2" sx={{ fontWeight: 600 }}>
                                    {formatCop(locale, grupo.total)}
                                  </Typography>
                                  <Typography
                                    variant="caption"
                                    color="text.secondary"
                                    sx={{ lineHeight: 1.2 }}
                                  >
                                    {`${ts('paidLabel')}: ${formatCop(locale, grupo.pagado)}`}
                                  </Typography>
                                </Stack>
                              </TableCell>
                              <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                                {formatCop(locale, grupo.saldo)}
                              </TableCell>
                              <TableCell sx={{ whiteSpace: 'nowrap' }}>
                                {formatInstant(locale, grupo.ultimaVenta)}
                              </TableCell>
                              <TableCell align="right">
                                <IconButton
                                  size="small"
                                  onClick={() => handleToggleGroup(grupo)}
                                  aria-label={
                                    expandido
                                      ? ts('collapseClientGroup')
                                      : ts('expandClientGroup')
                                  }
                                  aria-expanded={expandido}
                                >
                                  {expandido ? (
                                    <IconChevronDown size={18} aria-hidden="true" />
                                  ) : (
                                    <IconChevronRight size={18} aria-hidden="true" />
                                  )}
                                </IconButton>
                              </TableCell>
                            </TableRow>
                            {expandido ? (
                              <TableRow>
                                <TableCell
                                  colSpan={7}
                                  sx={{ py: 0, px: 0, backgroundColor: 'action.hover' }}
                                >
                                  <Box sx={{ p: 1.5 }}>
                                    {groupVentasLoading ? (
                                      <Typography variant="body2" color="text.secondary">
                                        {tc('loading')}
                                      </Typography>
                                    ) : groupVentasError ? (
                                      <Alert
                                        severity="error"
                                        action={
                                          <Button
                                            color="inherit"
                                            size="small"
                                            onClick={() =>
                                              void loadVentasGrupo(
                                                grupo,
                                                groupVentasPaginaRef.current,
                                              )
                                            }
                                          >
                                            {ts('retryActionLabel')}
                                          </Button>
                                        }
                                      >
                                        {groupVentasError}
                                      </Alert>
                                    ) : !groupVentas ? null : groupVentas.items.length === 0 ? (
                                      <Alert severity="info">{ts('noSalesForGroup')}</Alert>
                                    ) : (
                                      <Box
                                        sx={{
                                          border: 1,
                                          borderColor: 'divider',
                                          borderRadius: 1,
                                          overflow: 'hidden',
                                        }}
                                      >
                                        <TableContainer sx={{ maxHeight: '50vh' }}>
                                          <Table size="small" sx={tableSx(960)}>
                                            <TableHead>
                                              <TableRow>
                                                <TableCell>
                                                  {ts('saleNumberColumnLabel')}
                                                </TableCell>
                                                <TableCell>{tf('date')}</TableCell>
                                                <TableCell>
                                                  {ts('lotNumberLabel')}
                                                </TableCell>
                                                <TableCell align="right">
                                                  {ts('productsCountLabel')}
                                                </TableCell>
                                                <TableCell align="right">
                                                  {`${ts('totalLabel')} / ${ts('paidLabel')}`}
                                                </TableCell>
                                                <TableCell>
                                                  {`${tf('status')} / ${ts('paymentStatusLabel')}`}
                                                </TableCell>
                                                <TableCell>
                                                  {ts('deliveryStatusLabel')}
                                                </TableCell>
                                                <TableCell align="right">
                                                  {tf('actions')}
                                                </TableCell>
                                              </TableRow>
                                            </TableHead>
                                            <TableBody>
                                              {groupVentas.items.map((venta) => {
                                                const registrada = esVentaRegistrada(venta);
                                                const descuentoTotal =
                                                  typeof venta.descuentoTotal === 'number' &&
                                                  Number.isFinite(venta.descuentoTotal)
                                                    ? Math.max(0, venta.descuentoTotal)
                                                    : 0;
                                                return (
                                                  <TableRow key={venta.ventaId} hover>
                                                    <TableCell>
                                                      <Typography
                                                        variant="body2"
                                                        sx={{ fontWeight: 600 }}
                                                      >
                                                        {venta.numeroVenta}
                                                      </Typography>
                                                    </TableCell>
                                                    <TableCell sx={{ whiteSpace: 'nowrap' }}>
                                                      {formatInstant(locale, venta.fechaVenta)}
                                                    </TableCell>
                                                    <TableCell>
                                                      {venta.codigosLote.length === 0
                                                        ? '—'
                                                        : venta.codigosLote.join(', ')}
                                                    </TableCell>
                                                    <TableCell align="right">
                                                      <DesglosePresentacionesCell
                                                        presentaciones={venta.presentaciones}
                                                        totalUnidades={venta.unidades}
                                                        locale={locale}
                                                        totalLabel={ts('totalLabel')}
                                                      />
                                                    </TableCell>
                                                    <TableCell
                                                      align="right"
                                                      sx={{ whiteSpace: 'nowrap' }}
                                                    >
                                                      <Stack spacing={0.25} alignItems="flex-end">
                                                        <Typography
                                                          variant="body2"
                                                          color={
                                                            registrada
                                                              ? undefined
                                                              : 'text.secondary'
                                                          }
                                                          sx={{
                                                            fontWeight: registrada ? 600 : 400,
                                                            fontStyle: registrada
                                                              ? undefined
                                                              : 'italic',
                                                          }}
                                                        >
                                                          {formatCop(locale, venta.total)}
                                                        </Typography>
                                                        {descuentoTotal > 0 ? (
                                                          <Typography
                                                            variant="caption"
                                                            color="warning.main"
                                                            sx={{ lineHeight: 1.1, fontWeight: 600 }}
                                                          >
                                                            {ts('discountAppliedLabel', {
                                                              amount: formatCop(locale, descuentoTotal),
                                                            })}
                                                          </Typography>
                                                        ) : null}
                                                        {!registrada ? (
                                                          <Typography
                                                            variant="caption"
                                                            color="text.secondary"
                                                            sx={{ lineHeight: 1.1 }}
                                                          >
                                                            {ts('historicalAmountLabel')}
                                                          </Typography>
                                                        ) : null}
                                                        <Typography
                                                          variant="caption"
                                                          color="text.secondary"
                                                          sx={{ lineHeight: 1.2 }}
                                                        >
                                                          {`${ts('paidLabel')}: ${
                                                            registrada
                                                              ? formatCop(locale, venta.montoPagado)
                                                              : '—'
                                                          }`}
                                                        </Typography>
                                                      </Stack>
                                                    </TableCell>
                                                    <TableCell>
                                                      <Stack
                                                        spacing={0.5}
                                                        alignItems="flex-start"
                                                      >
                                                        <Chip
                                                          size="small"
                                                          variant="outlined"
                                                          color={estadoVentaChipColor(venta.estado)}
                                                          label={estadoLabel(venta.estado)}
                                                        />
                                                        <Chip
                                                          size="small"
                                                          color={estadoPagoChipColor(
                                                            venta.estadoPago,
                                                            esVentaSinCobro(venta),
                                                            !registrada,
                                                          )}
                                                          icon={estadoPagoChipIcon(
                                                            venta.estadoPago,
                                                            esVentaSinCobro(venta),
                                                            !registrada,
                                                          )}
                                                          label={estadoPagoLabel(venta)}
                                                          sx={{ fontWeight: 600 }}
                                                        />
                                                      </Stack>
                                                    </TableCell>
                                                    <TableCell>
                                                      <Chip
                                                        size="small"
                                                        color={
                                                          registrada
                                                            ? estadoEntregaChipColor(
                                                                venta.estadoEntrega,
                                                              )
                                                            : 'default'
                                                        }
                                                        label={
                                                          registrada
                                                            ? estadoEntregaLabel(
                                                                venta.estadoEntrega,
                                                              )
                                                            : ts('paymentStatusNotApplicable')
                                                        }
                                                      />
                                                    </TableCell>
                                                    <TableCell align="right">
                                                      <Button
                                                        size="small"
                                                        variant="outlined"
                                                        onClick={() => openDetail(venta)}
                                                      >
                                                        {ts('viewDetailLabel')}
                                                      </Button>
                                                    </TableCell>
                                                  </TableRow>
                                                );
                                              })}
                                            </TableBody>
                                          </Table>
                                        </TableContainer>
                                        <TablePagination
                                          component="div"
                                          count={groupVentas.total}
                                          page={Math.max(
                                            (groupVentas.pagina || groupVentasPagina) - 1,
                                            0,
                                          )}
                                          rowsPerPage={GROUP_SALES_PAGE_SIZE}
                                          rowsPerPageOptions={[]}
                                          onPageChange={handleGroupPageChange}
                                          labelRowsPerPage={ts('paginationRowsPerPage')}
                                          labelDisplayedRows={({ from, to, count }) =>
                                            ts('paginationDisplayedRows', {
                                              from,
                                              to,
                                              count,
                                            })
                                          }
                                          disabled={groupVentasLoading}
                                          sx={{
                                            '& .MuiTablePagination-toolbar': {
                                              minHeight: 40,
                                              px: 1,
                                            },
                                          }}
                                        />
                                      </Box>
                                    )}
                                  </Box>
                                </TableCell>
                              </TableRow>
                            ) : null}
                          </Fragment>
                        );
                      })}
                      <TableRow
                        sx={{
                          backgroundColor: 'action.hover',
                          '& td': { fontWeight: 700 },
                        }}
                      >
                        <TableCell>
                          <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>
                            {ts('totalLabel')}
                          </Typography>
                        </TableCell>
                        <TableCell align="right">
                          {resumenClientes?.totalVentasRegistradas ?? 0}
                        </TableCell>
                        <TableCell align="right">{groupedResumen.productos}</TableCell>
                        <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                          <Stack spacing={0} alignItems="flex-end">
                            <Typography variant="body2" sx={{ fontWeight: 700 }}>
                              {formatCop(locale, groupedResumen.total)}
                            </Typography>
                            <Typography
                              variant="caption"
                              color="text.secondary"
                              sx={{ fontWeight: 600 }}
                            >
                              {`${ts('paidLabel')}: ${formatCop(locale, groupedResumen.pagado)}`}
                            </Typography>
                          </Stack>
                        </TableCell>
                        <TableCell align="right">
                          {formatCop(locale, groupedResumen.saldo)}
                        </TableCell>
                        <TableCell>—</TableCell>
                        <TableCell>—</TableCell>
                      </TableRow>
                    </TableBody>
                  </Table>
                </TableContainer>
                <TablePagination
                  component="div"
                  count={resumenClientes.totalGrupos}
                  page={Math.max((resumenClientes.pagina || pagina) - 1, 0)}
                  rowsPerPage={tamanoPagina}
                  rowsPerPageOptions={[...PAGE_SIZE_OPTIONS]}
                  onPageChange={handlePageChange}
                  onRowsPerPageChange={(event) =>
                    handleRowsPerPageChange(Number(event.target.value))
                  }
                  labelRowsPerPage={ts('paginationRowsPerPage')}
                  labelDisplayedRows={({ from, to, count }) =>
                    ts('paginationDisplayedRows', { from, to, count })
                  }
                  disabled={loading}
                />
              </Box>
            )
          ) : !response ? null : items.length === 0 ? (
            <Alert severity="info">{ts('noSalesForFilters')}</Alert>
          ) : (
            <Box>
              <TableContainer sx={TABLE_CONTAINER_SX}>
                <Table stickyHeader size="small" sx={tableSx(1120)}>
                  <TableHead>
                    <TableRow>
                      <SortableTableCell {...ventaSortProps('numero')}>
                        {ts('saleNumberColumnLabel')}
                      </SortableTableCell>
                      <SortableTableCell {...ventaSortProps('fecha')}>{tf('date')}</SortableTableCell>
                      <SortableTableCell {...ventaSortProps('cliente')}>
                        {ts('clientLabel')}
                      </SortableTableCell>
                      <SortableTableCell {...ventaSortProps('lote')}>
                        {ts('lotNumberLabel')}
                      </SortableTableCell>
                      <SortableTableCell align="right" {...ventaSortProps('productos')}>
                        {ts('productsCountLabel')}
                      </SortableTableCell>
                      <SortableTableCell align="right" {...ventaSortProps('total')}>
                        {`${ts('totalLabel')} / ${ts('paidLabel')}`}
                      </SortableTableCell>
                      <SortableTableCell align="right" {...ventaSortProps('saldo')}>
                        {ts('balanceLabel')}
                      </SortableTableCell>
                      <SortableTableCell {...ventaSortProps('estado')}>
                        {`${tf('status')} / ${ts('paymentStatusLabel')}`}
                      </SortableTableCell>
                      <SortableTableCell {...ventaSortProps('estadoEntrega')}>
                        {ts('deliveryStatusLabel')}
                      </SortableTableCell>
                      <TableCell align="right">{tf('actions')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {sortedItems.map((venta) => {
                      const registrada = esVentaRegistrada(venta);
                      const descuentoTotal =
                        typeof venta.descuentoTotal === 'number' &&
                        Number.isFinite(venta.descuentoTotal)
                          ? Math.max(0, venta.descuentoTotal)
                          : 0;
                      return (
                        <TableRow
                          key={venta.ventaId}
                          hover
                          sx={
                            registrada
                              ? undefined
                              : {
                                  backgroundColor:
                                    venta.estado === 2
                                      ? 'rgba(237, 108, 2, 0.08)'
                                      : 'rgba(211, 47, 47, 0.08)',
                                  '&:hover': {
                                    backgroundColor:
                                      venta.estado === 2
                                        ? 'rgba(237, 108, 2, 0.14)'
                                        : 'rgba(211, 47, 47, 0.14)',
                                  },
                                  '& td:first-of-type': {
                                    borderLeft: '3px solid',
                                    borderLeftColor:
                                      venta.estado === 2 ? 'warning.main' : 'error.main',
                                  },
                                }
                          }
                        >
                          <TableCell>
                            <Typography variant="body2" sx={{ fontWeight: 600 }}>
                              {venta.numeroVenta}
                            </Typography>
                          </TableCell>
                          <TableCell>{formatInstant(locale, venta.fechaVenta)}</TableCell>
                          <TableCell>{venta.clienteNombre || ts('noCliente')}</TableCell>
                          <TableCell>
                            {venta.codigosLote.length === 0 ? (
                              '—'
                            ) : (
                              <Stack direction="row" spacing={0.5} useFlexGap flexWrap="wrap">
                                {venta.codigosLote.map((codigoLote) => (
                                  <Chip
                                    key={codigoLote}
                                    size="small"
                                    variant="outlined"
                                    label={codigoLote}
                                  />
                                ))}
                              </Stack>
                            )}
                          </TableCell>
                          <TableCell align="right">
                            <DesglosePresentacionesCell
                              presentaciones={venta.presentaciones}
                              totalUnidades={venta.unidades}
                              locale={locale}
                              totalLabel={ts('totalLabel')}
                            />
                          </TableCell>
                          <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                            <Stack spacing={0.25} alignItems="flex-end">
                              <Typography
                                variant="body2"
                                color={registrada ? undefined : 'text.secondary'}
                                sx={{
                                  fontWeight: registrada ? 600 : 400,
                                  fontStyle: registrada ? undefined : 'italic',
                                }}
                              >
                                {formatCop(locale, venta.total)}
                              </Typography>
                              {descuentoTotal > 0 ? (
                                <Typography
                                  variant="caption"
                                  color="warning.main"
                                  sx={{ lineHeight: 1.1, fontWeight: 600 }}
                                >
                                  {ts('discountAppliedLabel', {
                                    amount: formatCop(locale, descuentoTotal),
                                  })}
                                </Typography>
                              ) : null}
                              {!registrada ? (
                                <Typography
                                  variant="caption"
                                  color="text.secondary"
                                  sx={{ lineHeight: 1.1 }}
                                >
                                  {ts('historicalAmountLabel')}
                                </Typography>
                              ) : null}
                              <Typography
                                variant="caption"
                                color="text.secondary"
                                sx={{ lineHeight: 1.2 }}
                              >
                                {`${ts('paidLabel')}: `}
                                <Box
                                  component="span"
                                  sx={{
                                    fontWeight: 600,
                                    color: registrada ? 'text.primary' : 'text.secondary',
                                  }}
                                >
                                  {registrada ? formatCop(locale, venta.montoPagado) : '—'}
                                </Box>
                              </Typography>
                            </Stack>
                          </TableCell>
                          <TableCell align="right">
                            {registrada ? formatCop(locale, venta.saldoPendiente) : '—'}
                          </TableCell>
                          <TableCell>
                            <Stack spacing={0.5} alignItems="flex-start">
                              <Chip
                                size="small"
                                variant="outlined"
                                color={estadoVentaChipColor(venta.estado)}
                                label={estadoLabel(venta.estado)}
                                aria-label={`${tf('status')}: ${estadoLabel(venta.estado)}`}
                              />
                              <Chip
                                size="small"
                                color={estadoPagoChipColor(
                                  venta.estadoPago,
                                  esVentaSinCobro(venta),
                                  !registrada,
                                )}
                                icon={estadoPagoChipIcon(
                                  venta.estadoPago,
                                  esVentaSinCobro(venta),
                                  !registrada,
                                )}
                                label={estadoPagoLabel(venta)}
                                aria-label={`${ts('paymentStatusLabel')}: ${estadoPagoLabel(venta)}`}
                                sx={{ fontWeight: 600 }}
                              />
                            </Stack>
                          </TableCell>
                          <TableCell>
                            <Chip
                              size="small"
                              color={
                                registrada ? estadoEntregaChipColor(venta.estadoEntrega) : 'default'
                              }
                              label={
                                registrada
                                  ? estadoEntregaLabel(venta.estadoEntrega)
                                  : ts('paymentStatusNotApplicable')
                              }
                            />
                          </TableCell>
                          <TableCell align="right">
                            <Button size="small" variant="outlined" onClick={() => openDetail(venta)}>
                              {ts('viewDetailLabel')}
                            </Button>
                          </TableCell>
                        </TableRow>
                      );
                    })}
                    <TableRow
                      sx={{
                        backgroundColor: 'action.hover',
                        '& td': { fontWeight: 700 },
                      }}
                    >
                      <TableCell colSpan={4}>
                        <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>
                          {ts('totalLabel')}
                        </Typography>
                      </TableCell>
                      <TableCell align="right">{totalesResumen.productos}</TableCell>
                      <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                        <Stack spacing={0} alignItems="flex-end">
                          <Typography variant="body2" sx={{ fontWeight: 700 }}>
                            {formatCop(locale, totalesResumen.total)}
                          </Typography>
                          <Typography
                            variant="caption"
                            color="text.secondary"
                            sx={{ fontWeight: 600 }}
                          >
                            {`${ts('paidLabel')}: ${formatCop(locale, totalesResumen.pagado)}`}
                          </Typography>
                        </Stack>
                      </TableCell>
                      <TableCell align="right">
                        {formatCop(locale, totalesResumen.saldo)}
                      </TableCell>
                      <TableCell>—</TableCell>
                      <TableCell>—</TableCell>
                      <TableCell>—</TableCell>
                    </TableRow>
                  </TableBody>
                </Table>
              </TableContainer>
              <TablePagination
                component="div"
                count={response.total}
                page={Math.max((response.pagina || pagina) - 1, 0)}
                rowsPerPage={tamanoPagina}
                rowsPerPageOptions={[...PAGE_SIZE_OPTIONS]}
                onPageChange={handlePageChange}
                onRowsPerPageChange={(event) =>
                  handleRowsPerPageChange(Number(event.target.value))
                }
                labelRowsPerPage={ts('paginationRowsPerPage')}
                labelDisplayedRows={({ from, to, count }) =>
                  ts('paginationDisplayedRows', { from, to, count })
                }
                disabled={loading}
              />
            </Box>
          )}
        </Stack>
      </CardContent>

      <VentaDetalleDialog
        open={detailOpen}
        venta={selectedVenta}
        canQueryMovements={canQueryMovements}
        canRegisterPayments={canRegisterPayments}
        canUpdateDelivery={canUpdateDelivery}
        canCancelSale={canCancelSale}
        canAnulateSale={canAnulateSale}
        canAnularPayments={canAnularPayments}
        onUpdated={handleDetailUpdated}
        onClose={() => setDetailOpen(false)}
      />
    </Card>
  );
}
