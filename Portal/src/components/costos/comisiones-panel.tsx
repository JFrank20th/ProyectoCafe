'use client';

import { useEffect, useMemo, useState } from 'react';

import ExpandMoreIcon from '@mui/icons-material/ExpandMore';

import Accordion from '@mui/material/Accordion';
import AccordionDetails from '@mui/material/AccordionDetails';
import AccordionSummary from '@mui/material/AccordionSummary';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import CardHeader from '@mui/material/CardHeader';
import Chip from '@mui/material/Chip';
import FormControl from '@mui/material/FormControl';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Tab from '@mui/material/Tab';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import Tabs from '@mui/material/Tabs';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { getComisiones } from '@/lib/costos/api';
import {
  formatCop,
  formatFecha,
  formatPorcentaje,
} from '@/lib/costos/format';
import {
  esModalidadPorcentual,
  estadoComisionColor,
  estadoComisionKey,
  modalidadComisionKey,
} from '@/lib/costos/operations';
import {
  COMISIONES_TABS,
  DEFAULT_COMISIONES_TAB,
  estadoComisionDeTab,
  type ComisionVenta,
  type ComisionesTab,
} from '@/lib/ventas/comisiones';

import { ComisionAnularDialog } from './comision-anular-dialog';
import { ComisionPagoDialog } from './comision-pago-dialog';

const TAB_LABEL_KEYS: Record<ComisionesTab, string> = {
  pending: 'commissionTabPending',
  paid: 'commissionTabPaid',
  all: 'commissionTabAll',
};

export type ComisionesPanelProps = {
  canView: boolean;
  canPay: boolean;
  canAnnull: boolean;
};

export function ComisionesPanel({
  canView,
  canPay,
  canAnnull,
}: ComisionesPanelProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const t = useTranslations('costos');
  const locale = useLocale();

  const [items, setItems] = useState<ComisionVenta[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  const [statusTab, setStatusTab] = useState<ComisionesTab>(DEFAULT_COMISIONES_TAB);
  const [filtersOpen, setFiltersOpen] = useState(false);

  const [draftVendedorId, setDraftVendedorId] = useState('all');
  const [draftFechaDesde, setDraftFechaDesde] = useState('');
  const [draftFechaHasta, setDraftFechaHasta] = useState('');

  const [appliedVendedorId, setAppliedVendedorId] = useState('all');
  const [appliedFechaDesde, setAppliedFechaDesde] = useState('');
  const [appliedFechaHasta, setAppliedFechaHasta] = useState('');

  const [sellerNames, setSellerNames] = useState<Map<number, string>>(() => new Map());

  const [payingItem, setPayingItem] = useState<ComisionVenta | null>(null);
  const [annullingItem, setAnnullingItem] = useState<ComisionVenta | null>(null);

  useEffect(() => {
    if (!canView) return;

    let cancelled = false;

    async function loadComisiones() {
      setLoading(true);
      setError(null);
      try {
        const list = await getComisiones({
          vendedorId:
            appliedVendedorId === 'all' ? undefined : Number(appliedVendedorId),
          estadoComision: estadoComisionDeTab(statusTab),
          fechaDesde: appliedFechaDesde || undefined,
          fechaHasta: appliedFechaHasta || undefined,
        });
        if (cancelled) return;
        setItems(list);
        setSellerNames((current) => {
          const next = new Map(current);
          for (const item of list) {
            next.set(
              item.vendedorId,
              item.vendedorNombreAplicado || item.vendedorNombre,
            );
          }
          return next;
        });
      } catch (requestError) {
        if (cancelled) return;
        setError(
          requestError instanceof Error ? requestError.message : t('errorLoadingComisiones'),
        );
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    void loadComisiones();

    return () => {
      cancelled = true;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [
    canView,
    statusTab,
    appliedVendedorId,
    appliedFechaDesde,
    appliedFechaHasta,
    reloadKey,
  ]);

  const sellerOptions = useMemo(
    () => [...sellerNames.entries()].sort((a, b) => a[1].localeCompare(b[1])),
    [sellerNames],
  );

  const { sortedRows: sortedItems, sortProps: comisionSortProps } = useTableSort(
    items,
    {
      venta: (item) => item.numeroVenta ?? item.ventaId,
      vendedor: (item) => item.vendedorNombreAplicado || item.vendedorNombre,
      modalidad: (item) => item.modalidadAplicada,
      valorAplicado: (item) => item.valorAplicado,
      baseCalculo: (item) => item.baseCalculo,
      monto: (item) => item.monto,
      estado: (item) => item.estadoComision,
      fechaCalculo: (item) => item.fechaCalculo,
      fechaPago: (item) => item.fechaPago,
    },
  );

  const hasActiveFilters =
    appliedVendedorId !== 'all' ||
    Boolean(appliedFechaDesde) ||
    Boolean(appliedFechaHasta);
  const activeFilterCount = [
    appliedVendedorId !== 'all',
    Boolean(appliedFechaDesde),
    Boolean(appliedFechaHasta),
  ].filter(Boolean).length;

  function applyFilters() {
    setAppliedVendedorId(draftVendedorId);
    setAppliedFechaDesde(draftFechaDesde);
    setAppliedFechaHasta(draftFechaHasta);
    setSuccess(null);
    setReloadKey((value) => value + 1);
  }

  function clearFilters() {
    setDraftVendedorId('all');
    setDraftFechaDesde('');
    setDraftFechaHasta('');
    setAppliedVendedorId('all');
    setAppliedFechaDesde('');
    setAppliedFechaHasta('');
    setSuccess(null);
    setReloadKey((value) => value + 1);
  }

  function onPaid() {
    setSuccess(t('comisionPaid'));
    setReloadKey((value) => value + 1);
  }

  function onAnnulled() {
    setSuccess(t('comisionAnnulled'));
    setReloadKey((value) => value + 1);
  }

  if (!canView) {
    return <Alert severity="info">{t('noComisionesPermission')}</Alert>;
  }

  const hasActions = canPay || canAnnull;

  const emptyMessage = hasActiveFilters
    ? t('noComisionesFiltered')
    : statusTab === 'pending'
      ? t('noComisionesPending')
      : statusTab === 'paid'
        ? t('noComisionesPaid')
        : t('noComisiones');

  return (
    <Card variant="outlined">
      <CardHeader title={t('comisionesTitle')} subheader={t('comisionesSubtitle')} />
      <CardContent sx={{ pt: 0 }}>
        <Stack spacing={2}>
          {success ? (
            <Alert severity="success" onClose={() => setSuccess(null)}>
              {success}
            </Alert>
          ) : null}
          {error ? <Alert severity="error">{error}</Alert> : null}

          <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
            <Tabs
              value={statusTab}
              onChange={(_event, value: ComisionesTab) => {
                setStatusTab(value);
                setSuccess(null);
              }}
              variant="scrollable"
              allowScrollButtonsMobile
              aria-label={t('commissionStatus')}
            >
              {COMISIONES_TABS.map((tab) => (
                <Tab key={tab} value={tab} label={t(TAB_LABEL_KEYS[tab])} />
              ))}
            </Tabs>
          </Box>

          <Accordion
            variant="outlined"
            expanded={filtersOpen}
            onChange={(_event, expanded) => setFiltersOpen(expanded)}
            sx={{ '&:before': { display: 'none' } }}
          >
            <AccordionSummary
              expandIcon={<ExpandMoreIcon />}
              aria-controls="comisiones-filtros-content"
              id="comisiones-filtros-header"
            >
              <Stack direction="row" spacing={1} alignItems="center">
                <Typography variant="subtitle2">{t('filtersTitle')}</Typography>
                {activeFilterCount > 0 ? (
                  <Chip size="small" label={activeFilterCount} />
                ) : null}
              </Stack>
            </AccordionSummary>
            <AccordionDetails>
              <Stack
                direction={{ xs: 'column', md: 'row' }}
                spacing={2}
                alignItems={{ xs: 'stretch', md: 'center' }}
                useFlexGap
                flexWrap="wrap"
              >
                <FormControl size="small" sx={{ minWidth: { xs: '100%', md: 220 } }}>
                  <InputLabel id="comisiones-vendedor-label">{t('filterVendedor')}</InputLabel>
                  <Select
                    labelId="comisiones-vendedor-label"
                    label={t('filterVendedor')}
                    value={draftVendedorId}
                    onChange={(event: SelectChangeEvent) =>
                      setDraftVendedorId(event.target.value)
                    }
                  >
                    <MenuItem value="all">{t('allSellers')}</MenuItem>
                    {sellerOptions.map(([id, nombre]) => (
                      <MenuItem key={id} value={String(id)}>
                        {nombre}
                      </MenuItem>
                    ))}
                  </Select>
                </FormControl>

                <TextField
                  size="small"
                  type="date"
                  label={t('filterDesde')}
                  value={draftFechaDesde}
                  onChange={(event) => setDraftFechaDesde(event.target.value)}
                  sx={{ minWidth: { xs: '100%', md: 180 } }}
                  slotProps={{ inputLabel: { shrink: true } }}
                />
                <TextField
                  size="small"
                  type="date"
                  label={t('filterHasta')}
                  value={draftFechaHasta}
                  onChange={(event) => setDraftFechaHasta(event.target.value)}
                  sx={{ minWidth: { xs: '100%', md: 180 } }}
                  slotProps={{ inputLabel: { shrink: true } }}
                />
                <Button variant="outlined" onClick={applyFilters} disabled={loading}>
                  {t('applyFilters')}
                </Button>
                <Button
                  variant="text"
                  onClick={clearFilters}
                  disabled={
                    loading ||
                    (draftVendedorId === 'all' &&
                      !draftFechaDesde &&
                      !draftFechaHasta &&
                      !hasActiveFilters)
                  }
                >
                  {t('clearFilters')}
                </Button>
              </Stack>
            </AccordionDetails>
          </Accordion>

          <Typography variant="body2" color="text.secondary">
            {t('comisionesCount', { count: items.length })}
          </Typography>

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : items.length === 0 ? (
            <Alert severity="info">{emptyMessage}</Alert>
          ) : (
            <ResponsiveTable summaryColumns={[0, 1, 6]}>
              <Table size="small" sx={{ minWidth: 1250 }}>
                <TableHead>
                  <TableRow>
                    <SortableTableCell {...comisionSortProps('venta')}>{t('commissionSale')}</SortableTableCell>
                    <SortableTableCell {...comisionSortProps('vendedor')}>{t('commissionSeller')}</SortableTableCell>
                    <SortableTableCell {...comisionSortProps('modalidad')}>{t('commissionModality')}</SortableTableCell>
                    <SortableTableCell align="right" {...comisionSortProps('valorAplicado')}>{t('commissionValueApplied')}</SortableTableCell>
                    <SortableTableCell align="right" {...comisionSortProps('baseCalculo')}>{t('commissionBase')}</SortableTableCell>
                    <SortableTableCell align="right" {...comisionSortProps('monto')}>{t('commissionAmount')}</SortableTableCell>
                    <SortableTableCell {...comisionSortProps('estado')}>{t('commissionStatus')}</SortableTableCell>
                    <SortableTableCell {...comisionSortProps('fechaCalculo')}>{t('commissionCalculatedAt')}</SortableTableCell>
                    <SortableTableCell {...comisionSortProps('fechaPago')}>{t('commissionPaidAt')}</SortableTableCell>
                    {hasActions ? <TableCell align="right">{tf('actions')}</TableCell> : null}
                  </TableRow>
                </TableHead>
                <TableBody>
                  {sortedItems.map((item) => (
                    <TableRow key={item.comisionVentaId} hover>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          #{item.numeroVenta ?? item.ventaId}
                        </Typography>
                      </TableCell>
                      <TableCell>{item.vendedorNombreAplicado}</TableCell>
                      <TableCell>{t(modalidadComisionKey(item.modalidadAplicada))}</TableCell>
                      <TableCell align="right">
                        {esModalidadPorcentual(item.modalidadAplicada)
                          ? formatPorcentaje(locale, item.valorAplicado)
                          : formatCop(locale, item.valorAplicado, 2)}
                      </TableCell>
                      <TableCell align="right">
                        {formatCop(locale, item.baseCalculo, 2)}
                      </TableCell>
                      <TableCell align="right">
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {formatCop(locale, item.monto, 2)}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Chip
                          size="small"
                          color={estadoComisionColor(item.estadoComision)}
                          label={t(estadoComisionKey(item.estadoComision))}
                        />
                      </TableCell>
                      <TableCell>{formatFecha(locale, item.fechaCalculo)}</TableCell>
                      <TableCell>{formatFecha(locale, item.fechaPago)}</TableCell>
                      {hasActions ? (
                        <TableCell align="right">
                          <Stack
                            direction="row"
                            spacing={1}
                            justifyContent="flex-end"
                            useFlexGap
                            flexWrap="wrap"
                          >
                            {canPay && item.estadoComision === 1 ? (
                              <Button
                                size="small"
                                variant="outlined"
                                onClick={() => setPayingItem(item)}
                              >
                                {t('markPaid')}
                              </Button>
                            ) : null}
                            {canAnnull && item.estadoComision !== 3 ? (
                              <Button
                                size="small"
                                color="error"
                                variant="outlined"
                                onClick={() => setAnnullingItem(item)}
                              >
                                {t('annull')}
                              </Button>
                            ) : null}
                          </Stack>
                        </TableCell>
                      ) : null}
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </ResponsiveTable>
          )}
        </Stack>
      </CardContent>

      <ComisionPagoDialog
        open={payingItem !== null}
        comision={payingItem}
        onClose={() => setPayingItem(null)}
        onPaid={onPaid}
      />

      <ComisionAnularDialog
        open={annullingItem !== null}
        comision={annullingItem}
        onClose={() => setAnnullingItem(null)}
        onAnnulled={onAnnulled}
      />
    </Card>
  );
}
