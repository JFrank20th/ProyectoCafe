'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';

import ExpandMoreIcon from '@mui/icons-material/ExpandMore';

import Accordion from '@mui/material/Accordion';
import AccordionDetails from '@mui/material/AccordionDetails';
import AccordionSummary from '@mui/material/AccordionSummary';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import MenuItem from '@mui/material/MenuItem';
import Skeleton from '@mui/material/Skeleton';
import Slider from '@mui/material/Slider';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Typography from '@mui/material/Typography';

import {
  IconAlertTriangle,
  IconChartLine,
  IconInfoCircle,
  IconRefresh,
} from '@tabler/icons-react';

import { ResponsiveTable } from '@/components/ui/responsive-table';
import { SectionCard } from '@/components/dashboard/section-card';
import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { invalidateApiCache } from '@/lib/api/client';
import { getResumenRentabilidad, simularRentabilidad } from '@/lib/costos/api';
import { formatCop, formatPercent } from '@/lib/costos/format';
import {
  buildSimulacionComparativo,
  coberturaBaja,
  type RentabilidadResumen,
  type SimulacionEscenario,
  type SimulacionResponse,
} from '@/lib/costos/rentabilidad';

export type SimuladorRentabilidadPanelProps = {
  canOpenCostSheet: boolean;
};

const DEBOUNCE_MS = 450;

function signedCop(locale: string, value: number): string {
  const formatted = formatCop(locale, Math.abs(value), 0);
  return `${value > 0 ? '+' : value < 0 ? '-' : ''}${formatted}`;
}

function deltaText(locale: string, value: number | null, kind: 'currency' | 'percent'): string {
  if (value === null || !Number.isFinite(value)) return '-';
  if (kind === 'percent') {
    const formatted = formatPercent(locale, Math.abs(value), 2);
    return `${value > 0 ? '+' : value < 0 ? '-' : ''}${formatted}`;
  }
  return signedCop(locale, value);
}

export function SimuladorRentabilidadPanel({
  canOpenCostSheet,
}: SimuladorRentabilidadPanelProps) {
  const t = useTranslations('costos');
  const tf = useTranslations('fields');
  const locale = useLocale();

  const [resumen, setResumen] = useState<RentabilidadResumen | null>(null);
  const [resumenError, setResumenError] = useState<string | null>(null);
  const [resumenLoading, setResumenLoading] = useState(true);

  const [ajustePrecio, setAjustePrecio] = useState(0);
  const [ajusteCosto, setAjusteCosto] = useState(0);
  const [ajusteVolumen, setAjusteVolumen] = useState(0);
  const [loteId, setLoteId] = useState('');

  const [simulacion, setSimulacion] = useState<SimulacionResponse | null>(null);
  const [simLoading, setSimLoading] = useState(false);
  const [simError, setSimError] = useState<string | null>(null);
  const [refreshToken, setRefreshToken] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    async function load() {
      setResumenLoading(true);
      setResumenError(null);
      try {
        const data = await getResumenRentabilidad(undefined, controller.signal);
        if (active) setResumen(data);
      } catch (requestError) {
        if (active && !controller.signal.aborted) {
          setResumen(null);
          setResumenError(
            requestError instanceof Error ? requestError.message : t('errorLoadingResumen'),
          );
        }
      } finally {
        if (active) setResumenLoading(false);
      }
    }

    void load();
    return () => {
      active = false;
      controller.abort();
    };
  }, [refreshToken, t]);

  useEffect(() => {
    const controller = new AbortController();
    let active = true;

    setSimLoading(true);
    setSimError(null);

    const timeout = window.setTimeout(() => {
      void simularRentabilidad(
        {
          ajustePrecioPorcentaje: ajustePrecio,
          ajusteCostoPorcentaje: ajusteCosto,
          ajusteVolumenPorcentaje: ajusteVolumen,
          loteCafeId: loteId ? Number(loteId) : null,
          incluirInventarioDisponible: false,
        },
        controller.signal,
      )
        .then((data) => {
          if (active) setSimulacion(data);
        })
        .catch((requestError: unknown) => {
          if (active && !controller.signal.aborted) {
            setSimulacion(null);
            setSimError(
              requestError instanceof Error
                ? requestError.message
                : t('errorSimulacion'),
            );
          }
        })
        .finally(() => {
          if (active) setSimLoading(false);
        });
    }, DEBOUNCE_MS);

    return () => {
      active = false;
      window.clearTimeout(timeout);
      controller.abort();
    };
  }, [ajusteCosto, ajustePrecio, ajusteVolumen, loteId, refreshToken, t]);

  const comparativo = useMemo(
    () => buildSimulacionComparativo(simulacion),
    [simulacion],
  );

  const { sortedRows: sortedComparativoFilas, sortProps: comparativoSortProps } =
    useTableSort(comparativo.filas, {
      codigo: (fila) => fila.codigoLote,
      ingresosActual: (fila) => fila.actual.ingresos,
      ingresosSimulado: (fila) => fila.simulado.ingresos,
      costoActual: (fila) => fila.actual.costoVendido,
      costoSimulado: (fila) => fila.simulado.costoVendido,
      comisionActual: (fila) => fila.actual.comision,
      comisionSimulado: (fila) => fila.simulado.comision,
      utilidadActual: (fila) => fila.actual.utilidadNeta,
      utilidadSimulado: (fila) => fila.simulado.utilidadNeta,
      margenActual: (fila) => fila.actual.margenNeto,
      margenSimulado: (fila) => fila.simulado.margenNeto,
      delta: (fila) => fila.delta.utilidadNeta,
    });

  const lotesOrdenados = useMemo(
    () =>
      [...(resumen?.topLotes ?? [])].sort((a, b) =>
        a.codigoLote.localeCompare(b.codigoLote),
      ),
    [resumen?.topLotes],
  );

  const coverageWarning = resumen
    ? coberturaBaja(resumen.coberturaPorcentaje, resumen.lineasVenta)
    : false;

  const hasLotes = comparativo.filas.length > 0;

  const reset = useCallback(() => {
    setAjustePrecio(0);
    setAjusteCosto(0);
    setAjusteVolumen(0);
    setLoteId('');
  }, []);

  function scenarioCells(
    actual: SimulacionEscenario,
    simulado: SimulacionEscenario,
    selector: (escenario: SimulacionEscenario) => number | null,
    kind: 'currency' | 'percent' = 'currency',
  ) {
    const actualValue = selector(actual);
    const simuladoValue = selector(simulado);

    return (
      <>
        <TableCell align="right">
          {actualValue === null
            ? '-'
            : kind === 'currency'
              ? formatCop(locale, actualValue, 0)
              : formatPercent(locale, actualValue, 2)}
        </TableCell>
        <TableCell align="right">
          {simuladoValue === null
            ? '-'
            : kind === 'currency'
              ? formatCop(locale, simuladoValue, 0)
              : formatPercent(locale, simuladoValue, 2)}
        </TableCell>
      </>
    );
  }

  return (
    <Stack spacing={2} sx={{ minWidth: 0 }}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        spacing={1.5}
        alignItems={{ xs: 'stretch', sm: 'center' }}
        justifyContent="space-between"
      >
        <Box sx={{ minWidth: 0 }}>
          <Typography variant="h6" component="h2" sx={{ fontWeight: 600 }}>
            {t('simuladorTitle')}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            {t('simuladorSubtitle')}
          </Typography>
        </Box>
        <Button
          size="small"
          variant="outlined"
          startIcon={<IconRefresh />}
          onClick={reset}
        >
          {t('simuladorReset')}
        </Button>
      </Stack>

      <Alert severity="info" icon={<IconInfoCircle size={20} />}>
        {t('simuladorNoWrite')}
      </Alert>

      {coverageWarning ? (
        <Alert severity="warning" icon={<IconAlertTriangle size={20} />}>
          {t('simuladorCoverageWarning', {
            coverage: formatPercent(locale, resumen?.coberturaPorcentaje ?? 0, 2),
          })}
        </Alert>
      ) : null}

      {resumenError ? <Alert severity="warning">{resumenError}</Alert> : null}
      {simError ? (
        <Alert
          severity="error"
          action={
            <Button
              color="inherit"
              size="small"
              onClick={() => {
                invalidateApiCache();
                setRefreshToken((value) => value + 1);
              }}
            >
              {t('retry')}
            </Button>
          }
        >
          {simError}
        </Alert>
      ) : null}

      <SectionCard
        title={t('simuladorControlesTitle')}
        subtitle={t('simuladorControlesSubtitle')}
        icon={<IconChartLine size={20} />}
        iconColor="primary.main"
        minHeight={0}
      >
        <Box
          sx={{
            display: 'grid',
            gap: 3,
            gridTemplateColumns: {
              xs: 'minmax(0, 1fr)',
              lg: 'repeat(3, minmax(0, 1fr))',
            },
            '& > *': { minWidth: 0 },
          }}
        >
          <Stack spacing={1}>
            <Stack direction="row" justifyContent="space-between" alignItems="baseline">
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('simuladorPrice')}
              </Typography>
              <Typography variant="body2" color="primary.main" sx={{ fontWeight: 700 }}>
                {`${ajustePrecio > 0 ? '+' : ''}${ajustePrecio} %`}
              </Typography>
            </Stack>
            <Slider
              value={ajustePrecio}
              onChange={(_event, value) => setAjustePrecio(value as number)}
              min={-100}
              max={100}
              step={1}
              marks={[
                { value: -50, label: '-50 %' },
                { value: 0, label: '0 %' },
                { value: 50, label: '+50 %' },
              ]}
              valueLabelDisplay="auto"
              aria-label={t('simuladorPrice')}
            />
            <Typography variant="caption" color="text.secondary">
              {t('simuladorPriceHelp')}
            </Typography>
          </Stack>

          <Stack spacing={1}>
            <Stack direction="row" justifyContent="space-between" alignItems="baseline">
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('simuladorCost')}
              </Typography>
              <Typography variant="body2" color="warning.main" sx={{ fontWeight: 700 }}>
                {`${ajusteCosto > 0 ? '+' : ''}${ajusteCosto} %`}
              </Typography>
            </Stack>
            <Slider
              value={ajusteCosto}
              onChange={(_event, value) => setAjusteCosto(value as number)}
              min={-100}
              max={100}
              step={1}
              marks={[
                { value: -50, label: '-50 %' },
                { value: 0, label: '0 %' },
                { value: 50, label: '+50 %' },
              ]}
              valueLabelDisplay="auto"
              aria-label={t('simuladorCost')}
              color="warning"
            />
            <Typography variant="caption" color="text.secondary">
              {t('simuladorCostHelp')}
            </Typography>
          </Stack>

          <Stack spacing={1}>
            <Stack direction="row" justifyContent="space-between" alignItems="baseline">
              <Typography variant="body2" sx={{ fontWeight: 600 }}>
                {t('simuladorVolume')}
              </Typography>
              <Typography variant="body2" color="success.main" sx={{ fontWeight: 700 }}>
                {`${ajusteVolumen > 0 ? '+' : ''}${ajusteVolumen} %`}
              </Typography>
            </Stack>
            <Slider
              value={ajusteVolumen}
              onChange={(_event, value) => setAjusteVolumen(value as number)}
              min={-100}
              max={100}
              step={1}
              marks={[
                { value: -50, label: '-50 %' },
                { value: 0, label: '0 %' },
                { value: 50, label: '+50 %' },
              ]}
              valueLabelDisplay="auto"
              aria-label={t('simuladorVolume')}
              color="success"
            />
            <Typography variant="caption" color="text.secondary">
              {t('simuladorVolumeHelp')}
            </Typography>
          </Stack>
        </Box>

        <TextField
          select
          size="small"
          label={t('simuladorScope')}
          value={loteId}
          onChange={(event) => setLoteId(event.target.value)}
          sx={{ mt: 2, maxWidth: 420 }}
          disabled={resumenLoading}
          helperText={t('simuladorScopeHelp')}
          fullWidth
        >
          <MenuItem value="">{t('allLotes')}</MenuItem>
          {lotesOrdenados.map((lote) => (
            <MenuItem key={lote.loteCafeId} value={String(lote.loteCafeId)}>
              {lote.codigoLote}
            </MenuItem>
          ))}
        </TextField>
      </SectionCard>

      {resumenLoading || (simLoading && !simulacion) ? (
        <Stack spacing={1} aria-busy="true">
          <Skeleton variant="rounded" height={120} />
          <Skeleton variant="rounded" height={280} />
        </Stack>
      ) : !hasLotes ? (
        <Alert severity="info">{t('simuladorEmpty')}</Alert>
      ) : (
        <>
          <SectionCard
            title={t('simuladorResultsTitle')}
            subtitle={t('simuladorResultsSubtitle')}
            icon={<IconChartLine size={20} />}
            iconColor="success.main"
            minHeight={0}
            action={
              simLoading ? (
                <Typography variant="caption" color="text.secondary">
                  {t('simuladorCalculating')}
                </Typography>
              ) : undefined
            }
          >
            <Box
              sx={{
                display: 'grid',
                gap: 2,
                gridTemplateColumns: {
                  xs: 'minmax(0, 1fr)',
                  sm: 'repeat(2, minmax(0, 1fr))',
                  lg: 'repeat(5, minmax(0, 1fr))',
                },
              }}
            >
              <SimulacionStat
                label={t('simuladorRevenue')}
                actual={formatCop(locale, comparativo.total.actual.ingresos, 0)}
                simulado={formatCop(locale, comparativo.total.simulado.ingresos, 0)}
                delta={deltaText(locale, comparativo.total.delta.ingresos, 'currency')}
              />
              <SimulacionStat
                label={t('simuladorSoldCost')}
                actual={formatCop(locale, comparativo.total.actual.costoVendido, 0)}
                simulado={formatCop(locale, comparativo.total.simulado.costoVendido, 0)}
                delta={deltaText(locale, comparativo.total.delta.costoVendido, 'currency')}
              />
              <SimulacionStat
                label={t('simuladorCommission')}
                actual={formatCop(locale, comparativo.total.actual.comision, 0)}
                simulado={formatCop(locale, comparativo.total.simulado.comision, 0)}
                delta={deltaText(locale, comparativo.total.delta.comision, 'currency')}
              />
              <SimulacionStat
                label={t('simuladorNetProfit')}
                actual={formatCop(locale, comparativo.total.actual.utilidadNeta, 0)}
                simulado={formatCop(locale, comparativo.total.simulado.utilidadNeta, 0)}
                delta={deltaText(locale, comparativo.total.delta.utilidadNeta, 'currency')}
              />
              <SimulacionStat
                label={t('simuladorNetMargin')}
                actual={
                  comparativo.total.actual.margenNeto === null
                    ? '-'
                    : formatPercent(locale, comparativo.total.actual.margenNeto, 2)
                }
                simulado={
                  comparativo.total.simulado.margenNeto === null
                    ? '-'
                    : formatPercent(locale, comparativo.total.simulado.margenNeto, 2)
                }
                delta={deltaText(locale, comparativo.total.delta.margenNeto, 'percent')}
              />
            </Box>
          </SectionCard>

          <Accordion
            defaultExpanded={false}
            disableGutters
            variant="outlined"
            sx={{ '&:before': { display: 'none' } }}
          >
            <AccordionSummary
              expandIcon={<ExpandMoreIcon />}
              aria-controls="simulador-comparativo-lotes-content"
              id="simulador-comparativo-lotes-header"
            >
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                {t('simuladorDetailTitle')}
              </Typography>
            </AccordionSummary>
            <AccordionDetails>
              <SectionCard
                title={t('simuladorComparativoTitle')}
                subtitle={t('simuladorComparativoSubtitle')}
                minHeight={240}
                contentSx={{ pt: 1 }}
                action={
                  simLoading ? (
                    <Typography variant="caption" color="text.secondary">
                      {t('simuladorCalculating')}
                    </Typography>
                  ) : undefined
                }
              >
                <ResponsiveTable summaryColumns={[0, 11]}>
                  <Table
                    size="small"
                    sx={{ minWidth: 1280 }}
                    aria-busy={simLoading}
                    aria-label={t('simuladorComparativoTitle')}
                  >
                    <TableHead>
                      <TableRow>
                        <SortableTableCell rowSpan={2} {...comparativoSortProps('codigo')}>{tf('lotCode')}</SortableTableCell>
                        <TableCell colSpan={2} align="center">
                          {t('simuladorRevenue')}
                        </TableCell>
                        <TableCell colSpan={2} align="center">
                          {t('simuladorSoldCost')}
                        </TableCell>
                        <TableCell colSpan={2} align="center">
                          {t('simuladorCommission')}
                        </TableCell>
                        <TableCell colSpan={2} align="center">
                          {t('simuladorNetProfit')}
                        </TableCell>
                        <TableCell colSpan={2} align="center">
                          {t('simuladorNetMargin')}
                        </TableCell>
                        <SortableTableCell rowSpan={2} align="right" {...comparativoSortProps('delta')}>
                          {t('simuladorDeltaProfit')}
                        </SortableTableCell>
                      </TableRow>
                      <TableRow>
                        <SortableTableCell align="right" {...comparativoSortProps('ingresosActual')}>{t('simuladorActual')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('ingresosSimulado')}>{t('simuladorSimulado')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('costoActual')}>{t('simuladorActual')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('costoSimulado')}>{t('simuladorSimulado')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('comisionActual')}>{t('simuladorActual')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('comisionSimulado')}>{t('simuladorSimulado')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('utilidadActual')}>{t('simuladorActual')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('utilidadSimulado')}>{t('simuladorSimulado')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('margenActual')}>{t('simuladorActual')}</SortableTableCell>
                        <SortableTableCell align="right" {...comparativoSortProps('margenSimulado')}>{t('simuladorSimulado')}</SortableTableCell>
                      </TableRow>
                    </TableHead>
                    <TableBody>
                  {sortedComparativoFilas.map((fila) => (
                    <TableRow key={fila.key} hover>
                      <TableCell>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {fila.codigoLote}
                        </Typography>
                      </TableCell>
                      {scenarioCells(fila.actual, fila.simulado, (e) => e.ingresos)}
                      {scenarioCells(fila.actual, fila.simulado, (e) => e.costoVendido)}
                      {scenarioCells(fila.actual, fila.simulado, (e) => e.comision)}
                      {scenarioCells(fila.actual, fila.simulado, (e) => e.utilidadNeta)}
                      {scenarioCells(
                        fila.actual,
                        fila.simulado,
                        (e) => e.margenNeto ?? null,
                        'percent',
                      )}
                      <TableCell
                        align="right"
                        sx={{
                          fontWeight: 700,
                          color:
                            fila.delta.utilidadNeta < 0 ? 'error.main' : 'success.main',
                        }}
                      >
                        {deltaText(locale, fila.delta.utilidadNeta, 'currency')}
                      </TableCell>
                    </TableRow>
                  ))}
                  <TableRow sx={{ bgcolor: 'action.hover' }}>
                    <TableCell>
                      <Typography variant="body2" sx={{ fontWeight: 700 }}>
                        {t('total')}
                      </Typography>
                    </TableCell>
                    {scenarioCells(
                      comparativo.total.actual,
                      comparativo.total.simulado,
                      (e) => e.ingresos,
                    )}
                    {scenarioCells(
                      comparativo.total.actual,
                      comparativo.total.simulado,
                      (e) => e.costoVendido,
                    )}
                    {scenarioCells(
                      comparativo.total.actual,
                      comparativo.total.simulado,
                      (e) => e.comision,
                    )}
                    {scenarioCells(
                      comparativo.total.actual,
                      comparativo.total.simulado,
                      (e) => e.utilidadNeta,
                    )}
                    {scenarioCells(
                      comparativo.total.actual,
                      comparativo.total.simulado,
                      (e) => e.margenNeto ?? null,
                      'percent',
                    )}
                    <TableCell
                      align="right"
                      sx={{
                        fontWeight: 700,
                        color:
                          comparativo.total.delta.utilidadNeta < 0
                            ? 'error.main'
                            : 'success.main',
                      }}
                    >
                      {deltaText(
                        locale,
                        comparativo.total.delta.utilidadNeta,
                        'currency',
                      )}
                    </TableCell>
                  </TableRow>
                    </TableBody>
                  </Table>
                </ResponsiveTable>
              </SectionCard>
            </AccordionDetails>
          </Accordion>

          {canOpenCostSheet ? (
            <Typography variant="caption" color="text.secondary">
              {t('simuladorFootNote')}
            </Typography>
          ) : null}
        </>
      )}
    </Stack>
  );
}

function SimulacionStat({
  label,
  actual,
  simulado,
  delta,
}: {
  label: string;
  actual: string;
  simulado: string;
  delta: string;
}) {
  const t = useTranslations('costos');

  return (
    <Box
      sx={{
        border: 1,
        borderColor: 'divider',
        borderRadius: 1,
        px: 1.5,
        py: 1.25,
        minWidth: 0,
        bgcolor: 'background.paper',
      }}
    >
      <Typography variant="caption" color="text.secondary">
        {label}
      </Typography>
      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: 'repeat(2, minmax(0, 1fr))',
          gap: 0.5,
          mt: 0.5,
        }}
      >
        <Box>
          <Typography variant="caption" color="text.secondary">
            {t('simuladorActual')}
          </Typography>
          <Typography variant="body2" sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>
            {actual}
          </Typography>
        </Box>
        <Box>
          <Typography variant="caption" color="text.secondary">
            {t('simuladorSimulado')}
          </Typography>
          <Typography variant="body2" sx={{ fontWeight: 600, overflowWrap: 'anywhere' }}>
            {simulado}
          </Typography>
        </Box>
      </Box>
      <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.75 }}>
        {t('simuladorVariation')}:{' '}
        <Box component="span" sx={{ fontWeight: 700, color: 'text.primary' }}>
          {delta}
        </Box>
      </Typography>
    </Box>
  );
}
