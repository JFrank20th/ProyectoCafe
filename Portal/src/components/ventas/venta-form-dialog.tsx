'use client';

import { Fragment, useEffect, useMemo, useState } from 'react';

import AddIcon from '@mui/icons-material/Add';
import CloseIcon from '@mui/icons-material/Close';
import DeleteOutlineIcon from '@mui/icons-material/DeleteOutline';
import Alert from '@mui/material/Alert';
import Box from '@mui/material/Box';
import Button from '@mui/material/Button';
import Card from '@mui/material/Card';
import CardContent from '@mui/material/CardContent';
import Checkbox from '@mui/material/Checkbox';
import Dialog from '@mui/material/Dialog';
import DialogActions from '@mui/material/DialogActions';
import DialogContent from '@mui/material/DialogContent';
import DialogTitle from '@mui/material/DialogTitle';
import Divider from '@mui/material/Divider';
import FormControl from '@mui/material/FormControl';
import FormHelperText from '@mui/material/FormHelperText';
import IconButton from '@mui/material/IconButton';
import InputLabel from '@mui/material/InputLabel';
import MenuItem from '@mui/material/MenuItem';
import Select, { type SelectChangeEvent } from '@mui/material/Select';
import Stack from '@mui/material/Stack';
import Table from '@mui/material/Table';
import TableBody from '@mui/material/TableBody';
import TableCell from '@mui/material/TableCell';
import TableContainer from '@mui/material/TableContainer';
import TableHead from '@mui/material/TableHead';
import TableRow from '@mui/material/TableRow';
import TextField from '@mui/material/TextField';
import Tooltip from '@mui/material/Tooltip';
import Typography from '@mui/material/Typography';

import { SortableTableCell } from '@/components/ui/sortable-table-cell';
import { useTableSort } from '@/hooks/useTableSort';
import { useLocale, useTranslations } from '@/hooks/useTranslations';
import { apiFetch } from '@/lib/api/client';
import { todayBusinessDate } from '@/lib/fechas';
import {
  type ExistenciaCafe,
  type LoteCafeResumen,
  type PresentacionCafe,
  type TipoCafe,
} from '@/lib/inventario/cafe';
import { type Cliente } from '@/lib/ventas/clientes';
import { type PrecioVenta } from '@/lib/ventas/precios';
import {
  calcularComisionVenta,
  findReglaVigente,
  modalidadComisionKey,
  vendedoresSeleccionables,
  type ReglaComision,
  type Vendedor,
} from '@/lib/ventas/comisiones';
import { formatCop } from '@/lib/costos/format';
import {
  getPrevisualizacionVenta,
  tieneCostoPrevisualizacion,
  type PrevisualizacionVenta,
} from '@/lib/ventas/previsualizacion';
import {
  buildFechaVentaPayload,
  calcularDescuentoLinea,
  calcularSubtotalBruto,
  calcularSubtotalNeto,
  calcularTotalesVenta,
  createVenta,
  ESTADO_ENTREGA_PENDIENTE_PREPARACION,
  estadoPagoBorradorTranslationKey,
  MOTIVO_OBSEQUIO_MAX_LENGTH,
  validateFechaVentaInput,
  validateMotivoObsequio,
  validatePagoVentaInput,
  validarDescuentoLinea,
  type CreatePagoVentaPayload,
  type CreateVentaDetallePayload,
  type CreateVentaPayload,
  type DescuentoVentaModalidad,
  type FechaVentaValidationResult,
  type VentaDescuento,
} from '@/lib/ventas/ventas';

import { EstadoEntregaSelect } from './estado-entrega-select';
import {
  VentaPagoForm,
  VENTA_PAGO_DRAFT_VACIO,
  type VentaPagoDraft,
} from './venta-pago-form';
import { VentaPagosTable } from './venta-pagos-table';

type LineaForm = {
  id: string;
  presentacionCafeId: string;
  tipoCafeId: string;
  loteCafeId: string;
  cantidad: string;
  precioVentaId: string;
  aplicarDescuento: boolean;
  descuentoModalidad: DescuentoVentaModalidad;
  descuentoValor: string;
  esObsequio: boolean;
  motivoObsequio: string;
};

type PagoLocal = CreatePagoVentaPayload & {
  id: string;
  fechaMostrada: string;
};

type LineaPreviewState = {
  loading: boolean;
  data: PrevisualizacionVenta | null;
  error: string | null;
};

let nextLineId = 1;
let nextPagoId = 1;

function createEmptyLine(): LineaForm {
  const id = `venta-linea-${nextLineId}`;
  nextLineId += 1;
  return {
    id,
    presentacionCafeId: '',
    tipoCafeId: '',
    loteCafeId: '',
    cantidad: '',
    precioVentaId: '',
    aplicarDescuento: false,
    descuentoModalidad: 1,
    descuentoValor: '',
    esObsequio: false,
    motivoObsequio: '',
  };
}

const LIMPIAR_DESCUENTO = {
  aplicarDescuento: false,
  descuentoModalidad: 1 as DescuentoVentaModalidad,
  descuentoValor: '',
} satisfies Partial<LineaForm>;

function descuentoLineaPayload(linea: LineaForm): VentaDescuento | null {
  if (!linea.aplicarDescuento) return null;
  const texto = linea.descuentoValor.trim();
  if (!texto) return null;
  const valor = Number(texto);
  if (!Number.isFinite(valor)) return null;
  return { modalidad: linea.descuentoModalidad, valor };
}

function createPagoLocal(pago: CreatePagoVentaPayload): PagoLocal {
  const id = `venta-pago-${nextPagoId}`;
  nextPagoId += 1;
  return {
    ...pago,
    id,
    fechaMostrada: pago.fechaPago,
  };
}

export type VentaFormDialogProps = {
  open: boolean;
  onClose: () => void;
  canQueryInventory: boolean;
  canLoadCatalogs: boolean;
  canLoadClientes: boolean;
  canLoadPrecios: boolean;
  canLoadVendedores: boolean;
  canLoadReglasComision: boolean;
  canMarkObsequio?: boolean;
  onCreated?: () => void;
};

export function VentaFormDialog({
  open,
  onClose,
  canQueryInventory,
  canLoadCatalogs,
  canLoadClientes,
  canLoadPrecios,
  canLoadVendedores,
  canLoadReglasComision,
  canMarkObsequio = false,
  onCreated,
}: VentaFormDialogProps) {
  const tc = useTranslations('common');
  const tf = useTranslations('fields');
  const ts = useTranslations('sales');
  const locale = useLocale();

  const [clientes, setClientes] = useState<Cliente[]>([]);
  const [presentaciones, setPresentaciones] = useState<PresentacionCafe[]>([]);
  const [tiposCafe, setTiposCafe] = useState<TipoCafe[]>([]);
  const [precios, setPrecios] = useState<PrecioVenta[]>([]);
  const [existencias, setExistencias] = useState<ExistenciaCafe[]>([]);
  const [lotes, setLotes] = useState<LoteCafeResumen[]>([]);
  const [vendedores, setVendedores] = useState<Vendedor[]>([]);
  const [reglasComision, setReglasComision] = useState<ReglaComision[]>([]);

  const [clienteId, setClienteId] = useState<string>('');
  const [vendedorId, setVendedorId] = useState<string>('');
  const [fechaVenta, setFechaVenta] = useState<string>(() => todayBusinessDate());
  const [estadoEntrega, setEstadoEntrega] = useState<number>(ESTADO_ENTREGA_PENDIENTE_PREPARACION);
  const [pagos, setPagos] = useState<PagoLocal[]>([]);
  const [paymentDraft, setPaymentDraft] = useState<VentaPagoDraft>(VENTA_PAGO_DRAFT_VACIO);
  const [lineas, setLineas] = useState<LineaForm[]>([createEmptyLine()]);
  const [submitted, setSubmitted] = useState(false);
  const [loading, setLoading] = useState(false);
  const [inventoryLoaded, setInventoryLoaded] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [dialogError, setDialogError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [previews, setPreviews] = useState<Record<string, LineaPreviewState>>({});

  const stockByLotSku = useMemo(() => {
    const map = new Map<string, number>();
    for (const existencia of existencias) {
      if (existencia.cantidadPaquetes <= 0) continue;
      const key = `${existencia.loteCafeId}-${existencia.presentacionCafeId}-${existencia.tipoCafeId}`;
      map.set(key, (map.get(key) ?? 0) + existencia.cantidadPaquetes);
    }
    return map;
  }, [existencias]);

  const requestedByLot = useMemo(() => {
    const map = new Map<string, number>();
    for (const linea of lineas) {
      const cantidad = Number(linea.cantidad.trim());
      if (!linea.presentacionCafeId || !linea.tipoCafeId || !linea.loteCafeId) continue;
      if (!Number.isInteger(cantidad) || cantidad <= 0) continue;
      const key = `${linea.loteCafeId}-${linea.presentacionCafeId}-${linea.tipoCafeId}`;
      map.set(key, (map.get(key) ?? 0) + cantidad);
    }
    return map;
  }, [lineas]);

  const lotesById = useMemo(
    () => new Map(lotes.map((lote) => [lote.loteCafeId, lote.codigoLote])),
    [lotes],
  );

  const blockedLoteIds = useMemo(
    () =>
      new Set(
        lotes
          .filter((lote) => lote.trazabilidadCompleta === false)
          .map((lote) => lote.loteCafeId),
      ),
    [lotes],
  );

  const hasAvailableInventory = useMemo(
    () =>
      existencias.some(
        (existencia) =>
          existencia.cantidadPaquetes > 0 &&
          !blockedLoteIds.has(existencia.loteCafeId),
      ),
    [existencias, blockedLoteIds],
  );

  const noInventoryAvailable =
    open &&
    inventoryLoaded &&
    !loading &&
    !loadError &&
    canQueryInventory &&
    !hasAvailableInventory;

  function lotesForLine(presentacionId: string, tipoId: string) {
    const ids = new Set(
      existencias
        .filter(
          (existencia) =>
            existencia.cantidadPaquetes > 0 &&
            !blockedLoteIds.has(existencia.loteCafeId) &&
            String(existencia.presentacionCafeId) === presentacionId &&
            String(existencia.tipoCafeId) === tipoId,
        )
        .map((existencia) => existencia.loteCafeId),
    );

    return [...ids]
      .map((loteCafeId) => {
        const existencia = existencias.find(
          (item) =>
            item.loteCafeId === loteCafeId &&
            String(item.presentacionCafeId) === presentacionId &&
            String(item.tipoCafeId) === tipoId,
        );
        return {
          loteCafeId,
          codigo: lotesById.get(loteCafeId) ?? String(loteCafeId),
          cantidad: existencia?.cantidadPaquetes ?? 0,
        };
      })
      .sort((a, b) => a.codigo.localeCompare(b.codigo));
  }

  const activePrecios = useMemo(
    () => precios.filter((precio) => precio.estado === 1),
    [precios],
  );

  async function loadData() {
    if (!open) return;

    setLoading(true);
    setLoadError(null);

    try {
      const tasks: Promise<void>[] = [];

      if (canLoadClientes) {
        tasks.push(
          apiFetch<Cliente[]>('/api/v1/ventas/clientes').then((list) => {
            setClientes(list);
          }),
        );
      }

      if (canLoadCatalogs) {
        tasks.push(
          apiFetch<PresentacionCafe[]>('/api/v1/inventario/presentaciones').then((list) => {
            setPresentaciones(list);
          }),
        );
        tasks.push(
          apiFetch<TipoCafe[]>('/api/v1/inventario/tipos-cafe').then((list) => {
            setTiposCafe(list);
          }),
        );
      }

      if (canLoadPrecios) {
        tasks.push(
          apiFetch<PrecioVenta[]>('/api/v1/ventas/precios').then((list) => {
            setPrecios(list);
          }),
        );
      }

      if (canLoadVendedores) {
        tasks.push(
          apiFetch<Vendedor[]>('/api/v1/ventas/vendedores').then((list) => {
            setVendedores(list);
          }),
        );
      }

      if (canLoadReglasComision) {
        tasks.push(
          apiFetch<ReglaComision[]>('/api/v1/ventas/reglas-comision').then((list) => {
            setReglasComision(list);
          }),
        );
      }

      if (canQueryInventory) {
        tasks.push(
          (async () => {
            const [lotesList, existenciasList] = await Promise.all([
              apiFetch<LoteCafeResumen[]>('/api/v1/inventario/lotes'),
              apiFetch<ExistenciaCafe[]>('/api/v1/inventario/existencias'),
            ]);
            setLotes(lotesList);
            setExistencias(existenciasList);
          })(),
        );
      }

      await Promise.all(tasks);
    } catch (requestError) {
      setLoadError(requestError instanceof Error ? requestError.message : ts('inventoryLoadError'));
    } finally {
      if (canQueryInventory) setInventoryLoaded(true);
      setLoading(false);
    }
  }

  useEffect(() => {
    if (!open) return;
    setClienteId('');
    setVendedorId('');
    setFechaVenta(todayBusinessDate());
    setEstadoEntrega(ESTADO_ENTREGA_PENDIENTE_PREPARACION);
    setPagos([]);
    setPaymentDraft(VENTA_PAGO_DRAFT_VACIO);
    setLineas([createEmptyLine()]);
    setSubmitted(false);
    setInventoryLoaded(false);
    setDialogError(null);
    setSuccess(null);
    setPreviews({});
    void loadData();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open]);

  useEffect(() => {
    if (!open) return;

    const validLines = lineas.filter((linea) => {
      const cantidad = Number(linea.cantidad.trim());
      return (
        Boolean(linea.presentacionCafeId) &&
        Boolean(linea.tipoCafeId) &&
        Boolean(linea.loteCafeId) &&
        Number.isInteger(cantidad) &&
        cantidad > 0
      );
    });
    const validIds = new Set(validLines.map((linea) => linea.id));

    setPreviews((current) => {
      const next: Record<string, LineaPreviewState> = {};
      for (const [id, value] of Object.entries(current)) {
        if (validIds.has(id)) next[id] = value;
      }
      for (const linea of validLines) {
        next[linea.id] = {
          loading: true,
          data: next[linea.id]?.data ?? null,
          error: null,
        };
      }
      return next;
    });

    const controller = new AbortController();
    let active = true;

    const timeout = window.setTimeout(() => {
      void Promise.all(
        validLines.map(async (linea) => {
          try {
            const data = await getPrevisualizacionVenta(
              {
                loteCafeId: Number(linea.loteCafeId),
                presentacionCafeId: Number(linea.presentacionCafeId),
                tipoCafeId: Number(linea.tipoCafeId),
                cantidad: Number(linea.cantidad.trim()),
                precioVentaId: linea.precioVentaId
                  ? Number(linea.precioVentaId)
                  : null,
                esObsequio: canMarkObsequio && linea.esObsequio,
              },
              controller.signal,
            );

            if (active) {
              setPreviews((current) => ({
                ...current,
                [linea.id]: { loading: false, data, error: null },
              }));
            }
          } catch (requestError) {
            if (active && !controller.signal.aborted) {
              setPreviews((current) => ({
                ...current,
                [linea.id]: {
                  loading: false,
                  data: null,
                  error:
                    requestError instanceof Error
                      ? requestError.message
                      : ts('lineCostError'),
                },
              }));
            }
          }
        }),
      );
    }, 400);

    return () => {
      active = false;
      window.clearTimeout(timeout);
      controller.abort();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, lineas]);

  function esLineaObsequio(linea: LineaForm): boolean {
    return canMarkObsequio && linea.esObsequio;
  }

  function updateLine(id: string, patch: Partial<LineaForm>) {
    setLineas((current) =>
      current.map((linea) => (linea.id === id ? { ...linea, ...patch } : linea)),
    );
  }

  function addLine() {
    setLineas((current) => [...current, createEmptyLine()]);
  }

  function removeLine(id: string) {
    setLineas((current) => (current.length > 1 ? current.filter((linea) => linea.id !== id) : current));
  }

  const lineErrors = useMemo(() => {
    const errors: Record<
      string,
      {
        presentacion?: string;
        tipo?: string;
        lote?: string;
        cantidad?: string;
        precio?: string;
        descuento?: string;
        motivoObsequio?: string;
      }
    > = {};

    for (const linea of lineas) {
      const lineError: {
        presentacion?: string;
        tipo?: string;
        lote?: string;
        cantidad?: string;
        precio?: string;
        descuento?: string;
        motivoObsequio?: string;
      } = {};

      if (!linea.presentacionCafeId) {
        lineError.presentacion = 'required';
      }
      if (!linea.tipoCafeId) {
        lineError.tipo = 'required';
      }

      const loteValido =
        !!linea.presentacionCafeId &&
        !!linea.tipoCafeId &&
        !!linea.loteCafeId &&
        !blockedLoteIds.has(Number(linea.loteCafeId)) &&
        existencias.some(
          (existencia) =>
            existencia.loteCafeId === Number(linea.loteCafeId) &&
            String(existencia.presentacionCafeId) === linea.presentacionCafeId &&
            String(existencia.tipoCafeId) === linea.tipoCafeId &&
            existencia.cantidadPaquetes > 0,
        );

      if (!linea.loteCafeId) {
        lineError.lote = 'required';
      } else if (!loteValido) {
        lineError.lote = 'required';
      }

      const cantidad = Number(linea.cantidad.trim());
      if (!linea.cantidad.trim()) {
        lineError.cantidad = 'required';
      } else if (!Number.isInteger(cantidad) || cantidad <= 0) {
        lineError.cantidad = 'invalid';
      } else if (linea.loteCafeId && loteValido) {
        const key = `${linea.loteCafeId}-${linea.presentacionCafeId}-${linea.tipoCafeId}`;
        const disponible = stockByLotSku.get(key) ?? 0;
        const solicitado = requestedByLot.get(key) ?? 0;
        if (solicitado > disponible) {
          lineError.cantidad = 'insufficient';
        }
      }

      if (!linea.precioVentaId) {
        lineError.precio = 'required';
      } else {
        const precio = activePrecios.find((item) => String(item.precioVentaId) === linea.precioVentaId);
        if (!precio || precio.estado !== 1) {
          lineError.precio = 'inactive';
        }
        if (precio && linea.presentacionCafeId && precio.presentacionCafeId !== Number(linea.presentacionCafeId)) {
          lineError.precio = 'mismatch';
        }
      }

      if (canMarkObsequio && linea.esObsequio) {
        const motivoError = validateMotivoObsequio(linea.motivoObsequio);
        if (motivoError) lineError.motivoObsequio = motivoError;
      }

      const lineaObsequio = canMarkObsequio && linea.esObsequio;
      if (linea.aplicarDescuento && !lineaObsequio) {
        const valorTexto = linea.descuentoValor.trim();
        if (!valorTexto) {
          lineError.descuento = 'required';
        } else {
          const valor = Number(valorTexto);
          if (!Number.isFinite(valor)) {
            lineError.descuento = 'invalid';
          } else {
            const precio = activePrecios.find(
              (item) => String(item.precioVentaId) === linea.precioVentaId,
            );
            const cantidad = Number(linea.cantidad.trim());
            const subtotalBruto =
              precio && Number.isFinite(cantidad)
                ? calcularSubtotalBruto(cantidad, precio.precio)
                : 0;
            const descuentoError = validarDescuentoLinea(
              subtotalBruto,
              { modalidad: linea.descuentoModalidad, valor },
              false,
            );
            if (descuentoError) lineError.descuento = descuentoError;
          }
        }
      }

      if (Object.keys(lineError).length > 0) {
        errors[linea.id] = lineError;
      }
    }

    return errors;
  }, [lineas, existencias, stockByLotSku, requestedByLot, activePrecios, blockedLoteIds, canMarkObsequio]);

  const hasErrors = Object.keys(lineErrors).length > 0 || lineas.length === 0;

  const lineaCalculos = useMemo(() => {
    const calculos: Record<
      string,
      { subtotalBruto: number; descuento: number; subtotalNeto: number }
    > = {};

    for (const linea of lineas) {
      const obsequio = canMarkObsequio && linea.esObsequio;
      const precio = activePrecios.find(
        (item) => String(item.precioVentaId) === linea.precioVentaId,
      );
      const cantidad = Number(linea.cantidad.trim());
      const subtotalBruto =
        !obsequio && precio && Number.isFinite(cantidad)
          ? calcularSubtotalBruto(cantidad, precio.precio)
          : 0;
      const descuentoPayload = obsequio ? null : descuentoLineaPayload(linea);
      const descuento = obsequio
        ? 0
        : calcularDescuentoLinea(subtotalBruto, descuentoPayload);
      const subtotalNeto = obsequio
        ? 0
        : calcularSubtotalNeto(subtotalBruto, descuentoPayload);
      calculos[linea.id] = { subtotalBruto, descuento, subtotalNeto };
    }

    return calculos;
  }, [lineas, activePrecios, canMarkObsequio]);

  const totalesVenta = useMemo(() => {
    return calcularTotalesVenta(
      lineas.map((linea) => {
        const obsequio = canMarkObsequio && linea.esObsequio;
        const precio = activePrecios.find(
          (item) => String(item.precioVentaId) === linea.precioVentaId,
        );
        const cantidad = Number(linea.cantidad.trim());
        return {
          cantidad,
          precioUnitario: precio?.precio ?? 0,
          descuento: obsequio ? null : descuentoLineaPayload(linea),
          esObsequio: obsequio,
        };
      }),
    );
  }, [lineas, activePrecios, canMarkObsequio]);

  const subtotalVenta = totalesVenta.subtotalBruto;
  const descuentoVenta = totalesVenta.descuentoTotal;
  const total = totalesVenta.total;
  const hayDescuento = descuentoVenta > 0;

  const sinCobro = total <= 0;

  const totalPagado = useMemo(
    () => pagos.reduce((sum, pago) => sum + pago.monto, 0),
    [pagos],
  );

  const saldoPendiente = total - totalPagado;
  const pagosExcedenTotal = !sinCobro && saldoPendiente < 0;
  const estadoPagoBorradorKey = estadoPagoBorradorTranslationKey(total, totalPagado);

  const vendedoresDisponibles = useMemo(
    () =>
      vendedoresSeleccionables(
        vendedores,
        canLoadReglasComision ? reglasComision : undefined,
      ),
    [vendedores, reglasComision, canLoadReglasComision],
  );

  const vendedorSeleccionado = useMemo(
    () =>
      vendedoresDisponibles.find(
        (vendedor) => String(vendedor.vendedorId) === vendedorId,
      ) ?? null,
    [vendedoresDisponibles, vendedorId],
  );

  const reglaSeleccionada = useMemo(
    () =>
      vendedorSeleccionado
        ? findReglaVigente(vendedorSeleccionado.reglaComisionId, reglasComision)
        : null,
    [vendedorSeleccionado, reglasComision],
  );

  const unidadesVendidas = useMemo(
    () =>
      lineas.reduce((sum, linea) => {
        if (canMarkObsequio && linea.esObsequio) return sum;
        const cantidad = Number(linea.cantidad.trim());
        return Number.isInteger(cantidad) && cantidad > 0 ? sum + cantidad : sum;
      }, 0),
    [lineas, canMarkObsequio],
  );

  const costoPrevisualizado = useMemo(() => {
    const lineasPagadas = lineas.filter(
      (linea) => !(canMarkObsequio && linea.esObsequio),
    );
    if (lineasPagadas.length === 0) return null;

    let totalCosto = 0;
    for (const linea of lineasPagadas) {
      const data = previews[linea.id]?.data;
      if (!data || !tieneCostoPrevisualizacion(data)) return null;
      totalCosto += data.costoProduccionTotal ?? 0;
    }

    return totalCosto;
  }, [lineas, previews, canMarkObsequio]);

  const calculoComision = useMemo(() => {
    if (!reglaSeleccionada) return null;
    return calcularComisionVenta({
      modalidad: reglaSeleccionada.modalidad,
      valor: reglaSeleccionada.valor,
      totalVenta: total,
      unidadesVendidas,
      costoProduccionAplicado: costoPrevisualizado,
    });
  }, [reglaSeleccionada, total, unidadesVendidas, costoPrevisualizado]);

  function closeDialog() {
    if (loading) return;
    onClose();
  }

  function handleAddPago(pago: CreatePagoVentaPayload) {
    setPagos((current) => [...current, createPagoLocal(pago)]);
  }

  function handleRemovePago(id: string | number) {
    setPagos((current) => current.filter((pago) => pago.id !== id));
  }

  function fechaVentaErrorMessage(error: FechaVentaValidationResult): string {
    switch (error) {
      case 'required':
        return ts('fechaVentaRequired');
      case 'invalid':
        return ts('fechaVentaInvalid');
      case 'future':
        return ts('fechaVentaFuture');
      default:
        return ts('fechaVentaInvalid');
    }
  }

  async function submit() {
    if (saving) return;

    setSubmitted(true);
    setDialogError(null);
    setSuccess(null);

    const today = todayBusinessDate();
    const fechaVentaValidation = validateFechaVentaInput(fechaVenta, today);
    if (fechaVentaValidation) {
      setDialogError(fechaVentaErrorMessage(fechaVentaValidation));
      return;
    }

    if (hasErrors) {
      setDialogError(ts('validationErrorSummary') ?? 'Revise los campos obligatorios.');
      return;
    }

    if (pagosExcedenTotal) {
      setDialogError(ts('paymentExceedsBalance'));
      return;
    }

    const pagosPayload = sinCobro
      ? []
      : pagos.map((pago) => ({
          monto: pago.monto,
          fechaPago: pago.fechaPago,
          metodoPago: pago.metodoPago,
          referencia: pago.referencia,
        }));

    if (!sinCobro && paymentDraft.monto.trim()) {
      const paymentValidation = validatePagoVentaInput(
        paymentDraft.monto,
        saldoPendiente,
        paymentDraft.fecha,
      );
      if (paymentValidation === 'invalid') {
        setDialogError(ts('paymentAmountInvalid'));
        return;
      }
      if (paymentValidation === 'exceeds') {
        setDialogError(ts('paymentExceedsBalance'));
        return;
      }
      if (paymentValidation === 'dateRequired') {
        setDialogError(ts('paymentDateRequired'));
        return;
      }
      if (paymentValidation === 'dateInvalid') {
        setDialogError(ts('paymentDateFuture'));
        return;
      }

      pagosPayload.push({
        monto: Number(paymentDraft.monto.trim()),
        fechaPago: paymentDraft.fecha.trim(),
        metodoPago: paymentDraft.metodo,
        referencia: paymentDraft.referencia.trim() || null,
      });
    }

    setSaving(true);

    const payload: CreateVentaPayload = {
      clienteId: clienteId ? Number(clienteId) : null,
      vendedorId: vendedorId ? Number(vendedorId) : null,
      fechaVenta: buildFechaVentaPayload(fechaVenta, today),
      observacion: null,
      estadoEntrega: Number(estadoEntrega),
      pagos: pagosPayload,
      detalles: lineas.map((linea): CreateVentaDetallePayload => {
        const obsequio = esLineaObsequio(linea);
        return {
          loteCafeId: Number(linea.loteCafeId),
          presentacionCafeId: Number(linea.presentacionCafeId),
          tipoCafeId: Number(linea.tipoCafeId),
          precioVentaId: Number(linea.precioVentaId),
          cantidadPaquetes: Number(linea.cantidad.trim()),
          esObsequio: obsequio,
          motivoObsequio: obsequio ? linea.motivoObsequio.trim() : null,
          ...(obsequio ? {} : { descuento: descuentoLineaPayload(linea) }),
        };
      }),
    };

    try {
      await createVenta(payload);

      setSuccess(ts('ventaRegistered'));
      setLineas([createEmptyLine()]);
      setClienteId('');
      setVendedorId('');
      setFechaVenta(todayBusinessDate());
      setEstadoEntrega(ESTADO_ENTREGA_PENDIENTE_PREPARACION);
      setPagos([]);
      setPaymentDraft(VENTA_PAGO_DRAFT_VACIO);
      setSubmitted(false);
      onCreated?.();
      onClose();
    } catch (requestError) {
      setDialogError(
        requestError instanceof Error ? requestError.message : ts('ventaRegisterError'),
      );
    } finally {
      setSaving(false);
    }
  }

  const activePresentaciones = useMemo(() => {
    const ids = new Set(
      existencias
        .filter(
          (existencia) =>
            existencia.cantidadPaquetes > 0 &&
            !blockedLoteIds.has(existencia.loteCafeId),
        )
        .map((existencia) => existencia.presentacionCafeId),
    );
    return presentaciones.filter((presentacion) => ids.has(presentacion.presentacionCafeId));
  }, [existencias, presentaciones, blockedLoteIds]);

  const { sortedRows: sortedLineas, sortProps: lineaSortProps } = useTableSort(
    lineas,
    {
      presentacion: (linea) =>
        presentaciones.find(
          (item) => String(item.presentacionCafeId) === linea.presentacionCafeId,
        )?.nombre,
      tipoCafe: (linea) =>
        tiposCafe.find((item) => String(item.tipoCafeId) === linea.tipoCafeId)?.nombre,
      lote: (linea) =>
        linea.loteCafeId ? (lotesById.get(Number(linea.loteCafeId)) ?? null) : null,
      cantidad: (linea) => (linea.cantidad.trim() === '' ? null : Number(linea.cantidad)),
      precio: (linea) =>
        activePrecios.find((item) => String(item.precioVentaId) === linea.precioVentaId)
          ?.nombre,
      subtotal: (linea) => {
        const precio = activePrecios.find(
          (item) => String(item.precioVentaId) === linea.precioVentaId,
        );
        const cantidad = Number(linea.cantidad.trim());
        if (!precio || !Number.isFinite(cantidad)) return null;
        return lineaCalculos[linea.id]?.subtotalNeto ?? null;
      },
    },
  );

  function tiposForPresentacion(presentacionId: string) {
    const ids = new Set(
      existencias
        .filter(
          (existencia) =>
            existencia.cantidadPaquetes > 0 &&
            !blockedLoteIds.has(existencia.loteCafeId) &&
            String(existencia.presentacionCafeId) === presentacionId,
        )
        .map((existencia) => existencia.tipoCafeId),
    );
    return tiposCafe.filter((tipo) => ids.has(tipo.tipoCafeId));
  }

  function preciosForPresentacion(presentacionId: string) {
    return activePrecios.filter((precio) => String(precio.presentacionCafeId) === presentacionId);
  }

  const tableColumnWidths = canMarkObsequio
    ? ['12%', '9%', '14%', '8%', '15%', '17%', '8%', '11%', '6%']
    : ['13%', '10%', '15%', '8%', '17%', '17%', '12%', '8%'];
  const tableColumnCount = tableColumnWidths.length;
  const fechaVentaValidation = validateFechaVentaInput(fechaVenta, todayBusinessDate());

  function descuentoErrorMessage(error: string): string {
    switch (error) {
      case 'required':
        return ts('discountRequired');
      case 'percentageRange':
        return ts('discountPercentageRange');
      case 'exceedsSubtotal':
        return ts('discountExceedsSubtotal');
      case 'giftNotAllowed':
        return ts('discountGiftNotAllowed');
      default:
        return ts('discountInvalid');
    }
  }

  return (
    <Dialog open={open} onClose={closeDialog} fullWidth maxWidth="xl">
      <DialogTitle>{ts('newVentaTitle')}</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {loadError ? <Alert severity="error">{loadError}</Alert> : null}
          {blockedLoteIds.size > 0 ? (
            <Alert severity="warning">
              {ts('blockedLotsWarning', { count: blockedLoteIds.size })}
            </Alert>
          ) : null}
          {noInventoryAvailable ? (
            <Alert severity="warning">{ts('noInventoryForSale')}</Alert>
          ) : null}
          {dialogError ? <Alert severity="error">{dialogError}</Alert> : null}
          {success ? <Alert severity="success">{success}</Alert> : null}

          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))' },
              gap: 2,
              alignItems: 'start',
            }}
          >
            <FormControl
              fullWidth
              disabled={loading || !canLoadClientes || noInventoryAvailable}
            >
              <InputLabel id="venta-cliente-label">{ts('clienteOptional')}</InputLabel>
              <Select
                labelId="venta-cliente-label"
                label={ts('clienteOptional')}
                value={clienteId}
                onChange={(event: SelectChangeEvent) => setClienteId(event.target.value)}
              >
                <MenuItem value="">{ts('noCliente')}</MenuItem>
                {clientes.map((cliente) => (
                  <MenuItem key={cliente.clienteId} value={String(cliente.clienteId)}>
                    {cliente.nombre} ({cliente.numeroIdentificacion})
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <FormControl
              fullWidth
              disabled={loading || !canLoadVendedores || noInventoryAvailable}
            >
              <InputLabel id="venta-vendedor-label">{ts('vendedorOptional')}</InputLabel>
              <Select
                labelId="venta-vendedor-label"
                label={ts('vendedorOptional')}
                value={vendedorId}
                onChange={(event: SelectChangeEvent) => setVendedorId(event.target.value)}
              >
                <MenuItem value="">{ts('noVendedor')}</MenuItem>
                {vendedoresDisponibles.map((vendedor) => (
                  <MenuItem key={vendedor.vendedorId} value={String(vendedor.vendedorId)}>
                    {vendedor.nombre}
                  </MenuItem>
                ))}
              </Select>
            </FormControl>

            <EstadoEntregaSelect
              id="venta-estado-entrega"
              value={estadoEntrega}
              onChange={setEstadoEntrega}
              disabled={loading || saving || noInventoryAvailable}
              size="medium"
              fullWidth
            />

            <TextField
              id="venta-fecha-venta"
              required
              fullWidth
              size="medium"
              type="date"
              label={ts('fechaVentaLabel')}
              value={fechaVenta}
              onChange={(event) => setFechaVenta(event.target.value)}
              disabled={loading || saving || noInventoryAvailable}
              error={submitted && Boolean(fechaVentaValidation)}
              helperText={
                submitted && fechaVentaValidation
                  ? fechaVentaErrorMessage(fechaVentaValidation)
                  : ts('fechaVentaHelp')
              }
              slotProps={{
                inputLabel: { shrink: true },
                htmlInput: { max: todayBusinessDate() },
              }}
            />
          </Box>

          {vendedorSeleccionado ? (
            <Alert severity={calculoComision ? 'info' : 'warning'}>
              <Stack spacing={0.5}>
                <Typography variant="body2" sx={{ fontWeight: 600 }}>
                  {ts('commissionPreviewTitle')}
                </Typography>
                {reglaSeleccionada ? (
                  <Typography variant="body2">
                    {ts('commissionPreviewRule', {
                      rule: reglaSeleccionada.nombre,
                      modality: ts(
                        modalidadComisionKey(reglaSeleccionada.modalidad),
                      ),
                    })}
                  </Typography>
                ) : (
                  <Typography variant="body2">{ts('commissionPreviewNoRule')}</Typography>
                )}
                {calculoComision ? (
                  <>
                    <Typography variant="body2">
                      {ts('commissionPreviewBase')}: {formatCop(locale, calculoComision.base)}
                    </Typography>
                    <Typography variant="body2" sx={{ fontWeight: 600 }}>
                      {ts('commissionPreviewAmount')}: {formatCop(locale, calculoComision.monto)}
                    </Typography>
                  </>
                ) : reglaSeleccionada ? (
                  <Typography variant="body2">
                    {ts('commissionPreviewRequiresCost')}
                  </Typography>
                ) : null}
              </Stack>
            </Alert>
          ) : null}

          {loading ? (
            <Typography variant="body2" color="text.secondary">
              {tc('loading')}
            </Typography>
          ) : noInventoryAvailable ? null : (
            <Stack spacing={2}>
              <TableContainer>
                <Table
                  size="small"
                  sx={{
                    width: '100%',
                    minWidth: canMarkObsequio
                      ? { xs: 1180, lg: 0 }
                      : { xs: 1080, lg: 0 },
                    tableLayout: { xs: 'auto', lg: 'fixed' },
                    '& .MuiTableCell-root': {
                      px: 1,
                      py: 0.75,
                      verticalAlign: 'top',
                    },
                    '& .MuiTableCell-head': {
                      py: 0.75,
                    },
                  }}
                >
                  <colgroup>
                    {tableColumnWidths.map((width, index) => (
                      <col key={index} style={{ width }} />
                    ))}
                  </colgroup>
                  <TableHead>
                    <TableRow>
                      <SortableTableCell {...lineaSortProps('presentacion')}>{tf('presentation')}</SortableTableCell>
                      <SortableTableCell {...lineaSortProps('tipoCafe')}>{tf('coffeeType')}</SortableTableCell>
                      <SortableTableCell {...lineaSortProps('lote')}>{tf('lotCode')}</SortableTableCell>
                      <SortableTableCell {...lineaSortProps('cantidad')}>{ts('quantityLabel')}</SortableTableCell>
                      <SortableTableCell {...lineaSortProps('precio')}>{ts('priceLabel')}</SortableTableCell>
                      <TableCell align="center">{ts('discountLabel')}</TableCell>
                      {canMarkObsequio ? (
                        <TableCell align="center">{ts('giftLabel')}</TableCell>
                      ) : null}
                      <SortableTableCell align="right" {...lineaSortProps('subtotal')}>{ts('subtotalLabel')}</SortableTableCell>
                      <TableCell align="right">{tf('actions')}</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {sortedLineas.map((linea) => {
                      const errors = submitted ? lineErrors[linea.id] : undefined;
                      const selectedPrecio = activePrecios.find(
                        (precio) => String(precio.precioVentaId) === linea.precioVentaId,
                      );
                      const cantidad = Number(linea.cantidad.trim());
                      const lineaEsObsequio = esLineaObsequio(linea);
                      const motivoObsequioError = submitted
                        ? lineErrors[linea.id]?.motivoObsequio
                        : undefined;
                      const descuentoErrorRaw = lineErrors[linea.id]?.descuento;
                      const descuentoError =
                        !lineaEsObsequio &&
                        linea.aplicarDescuento &&
                        descuentoErrorRaw &&
                        (submitted || linea.descuentoValor.trim() !== '')
                          ? descuentoErrorRaw
                          : undefined;
                      const calculoLinea = lineaCalculos[linea.id];
                      const subtotalNeto = lineaEsObsequio
                        ? 0
                        : (calculoLinea?.subtotalNeto ?? 0);
                      const descuentoLinea = lineaEsObsequio
                        ? 0
                        : (calculoLinea?.descuento ?? 0);
                      const preview = previews[linea.id];
                      const previewData = preview?.data ?? null;

                      return (
                        <Fragment key={linea.id}>
                          <TableRow>
                            <TableCell>
                              <FormControl
                                size="small"
                                fullWidth
                                error={Boolean(errors?.presentacion)}
                              >
                              <InputLabel id={`presentacion-${linea.id}`}>
                                {tf('presentation')}
                              </InputLabel>
                              <Select
                                labelId={`presentacion-${linea.id}`}
                                label={tf('presentation')}
                                value={linea.presentacionCafeId}
                                onChange={(event: SelectChangeEvent) =>
                                  updateLine(linea.id, {
                                    presentacionCafeId: event.target.value,
                                    tipoCafeId: '',
                                    loteCafeId: '',
                                    precioVentaId: '',
                                    ...LIMPIAR_DESCUENTO,
                                  })
                                }
                              >
                                {activePresentaciones.map((presentacion) => (
                                  <MenuItem
                                    key={presentacion.presentacionCafeId}
                                    value={String(presentacion.presentacionCafeId)}
                                  >
                                    {presentacion.nombre}
                                  </MenuItem>
                                ))}
                              </Select>
                              {errors?.presentacion ? (
                                <FormHelperText>{ts('presentationRequired')}</FormHelperText>
                              ) : null}
                            </FormControl>
                          </TableCell>

                          <TableCell>
                            <FormControl
                              size="small"
                              fullWidth
                              error={Boolean(errors?.tipo)}
                              disabled={!linea.presentacionCafeId}
                            >
                              <InputLabel id={`tipo-${linea.id}`}>{tf('coffeeType')}</InputLabel>
                              <Select
                                labelId={`tipo-${linea.id}`}
                                label={tf('coffeeType')}
                                value={linea.tipoCafeId}
                                onChange={(event: SelectChangeEvent) =>
                                  updateLine(linea.id, { tipoCafeId: event.target.value, loteCafeId: '' })
                                }
                              >
                                {tiposForPresentacion(linea.presentacionCafeId).map((tipo) => (
                                  <MenuItem key={tipo.tipoCafeId} value={String(tipo.tipoCafeId)}>
                                    {tipo.nombre}
                                  </MenuItem>
                                ))}
                              </Select>
                              {errors?.tipo ? (
                                <FormHelperText>{ts('coffeeTypeRequired')}</FormHelperText>
                              ) : null}
                            </FormControl>
                          </TableCell>

                          <TableCell>
                            <FormControl
                              size="small"
                              fullWidth
                              error={Boolean(errors?.lote)}
                              disabled={!linea.presentacionCafeId || !linea.tipoCafeId}
                            >
                              <InputLabel id={`lote-${linea.id}`}>{tf('lotCode')}</InputLabel>
                              <Select
                                labelId={`lote-${linea.id}`}
                                label={tf('lotCode')}
                                value={linea.loteCafeId}
                                onChange={(event: SelectChangeEvent) =>
                                  updateLine(linea.id, { loteCafeId: event.target.value })
                                }
                              >
                                {lotesForLine(linea.presentacionCafeId, linea.tipoCafeId).map((lote) => (
                                  <MenuItem key={lote.loteCafeId} value={String(lote.loteCafeId)}>
                                    {lote.codigo} ({lote.cantidad})
                                  </MenuItem>
                                ))}
                              </Select>
                              {linea.loteCafeId && linea.presentacionCafeId && linea.tipoCafeId ? (
                                (() => {
                                  const stockKey = `${linea.loteCafeId}-${linea.presentacionCafeId}-${linea.tipoCafeId}`;
                                  const disponible = stockByLotSku.get(stockKey) ?? 0;
                                  const solicitado = requestedByLot.get(stockKey) ?? 0;
                                  const restante = disponible - solicitado;
                                  const cantidad = Number(linea.cantidad.trim());
                                  const excede = Number.isInteger(cantidad) && cantidad > 0 && solicitado > disponible;
                                  return (
                                    <Stack
                                      direction="row"
                                      columnGap={1}
                                      useFlexGap
                                      flexWrap="wrap"
                                      sx={{ mt: 0.5 }}
                                    >
                                      <Typography variant="caption" color="text.secondary">
                                        {ts('availableLabel')}:{' '}
                                        <Box component="span" sx={{ fontWeight: 600, color: 'text.primary' }}>
                                          {disponible}
                                        </Box>
                                      </Typography>
                                      <Typography
                                        variant="caption"
                                        sx={{ color: excede ? 'error.main' : 'success.main' }}
                                      >
                                        {ts('remainingLabel')}:{' '}
                                        <Box component="span" sx={{ fontWeight: 700 }}>
                                          {restante}
                                        </Box>
                                      </Typography>
                                    </Stack>
                                  );
                                })()
                              ) : null}
                              {errors?.lote ? (
                                <FormHelperText>{ts('lotRequired')}</FormHelperText>
                              ) : null}
                            </FormControl>
                          </TableCell>

                          <TableCell>
                            <TextField
                              size="small"
                              type="number"
                              label={ts('quantityLabel')}
                              value={linea.cantidad}
                              onChange={(event) =>
                                updateLine(linea.id, { cantidad: event.target.value })
                              }
                              error={Boolean(errors?.cantidad)}
                              helperText={
                                errors?.cantidad === 'required'
                                  ? ts('quantityRequired')
                                  : errors?.cantidad === 'invalid'
                                    ? ts('quantityInvalid')
                                    : errors?.cantidad === 'insufficient'
                                      ? ts('quantityInsufficient')
                                      : undefined
                              }
                              fullWidth
                              slotProps={{ htmlInput: { min: 1, step: 1 } }}
                            />
                          </TableCell>

                          <TableCell>
                            <FormControl
                              size="small"
                              fullWidth
                              error={Boolean(errors?.precio)}
                              disabled={!linea.presentacionCafeId}
                            >
                              <InputLabel id={`precio-${linea.id}`}>{ts('priceLabel')}</InputLabel>
                              <Select
                                labelId={`precio-${linea.id}`}
                                label={ts('priceLabel')}
                                value={linea.precioVentaId}
                                onChange={(event: SelectChangeEvent) =>
                                  updateLine(linea.id, { precioVentaId: event.target.value })
                                }
                              >
                                {preciosForPresentacion(linea.presentacionCafeId).map((precio) => (
                                  <MenuItem
                                    key={precio.precioVentaId}
                                    value={String(precio.precioVentaId)}
                                  >
                                    {precio.nombre} - {formatCop(locale, precio.precio, 0)}
                                  </MenuItem>
                                ))}
                              </Select>
                              {errors?.precio ? (
                                <FormHelperText>
                                  {errors.precio === 'required'
                                    ? ts('priceRequired')
                                    : errors.precio === 'inactive'
                                      ? ts('priceInactive')
                                      : ts('priceMismatch')}
                                </FormHelperText>
                              ) : null}
                            </FormControl>
                            {selectedPrecio ? (
                              <Stack spacing={0} sx={{ mt: 0.25 }}>
                                <Typography variant="caption" color="text.secondary" noWrap>
                                  {`${ts('unitPriceLabel')}: ${formatCop(
                                    locale,
                                    lineaEsObsequio ? 0 : selectedPrecio.precio,
                                    0,
                                  )}`}
                                </Typography>
                                {lineaEsObsequio ? (
                                  <Typography variant="caption" color="text.secondary" noWrap>
                                    {`${ts('giftReferencePriceLabel')}: ${formatCop(
                                      locale,
                                      previewData?.precioReferenciaUnitario ??
                                        selectedPrecio.precio,
                                      0,
                                    )}`}
                                  </Typography>
                                ) : null}
                              </Stack>
                            ) : null}
                          </TableCell>

                          <TableCell align="center">
                            {lineaEsObsequio ? (
                              <Button
                                size="small"
                                variant="outlined"
                                disabled
                                sx={{
                                  minHeight: 40,
                                  whiteSpace: 'nowrap',
                                  px: 1,
                                  fontSize: '0.75rem',
                                }}
                              >
                                {ts('discountApply')}
                              </Button>
                            ) : !linea.aplicarDescuento ? (
                              <Button
                                size="small"
                                variant="outlined"
                                onClick={() =>
                                  updateLine(linea.id, {
                                    ...LIMPIAR_DESCUENTO,
                                    aplicarDescuento: true,
                                  })
                                }
                                sx={{
                                  minHeight: 40,
                                  whiteSpace: 'nowrap',
                                  px: 1,
                                  fontSize: '0.75rem',
                                }}
                              >
                                {ts('discountApply')}
                              </Button>
                            ) : (
                              <Stack spacing={0.5}>
                                <Stack
                                  direction="row"
                                  spacing={0.5}
                                  alignItems="center"
                                  useFlexGap
                                  sx={{ flexWrap: 'nowrap' }}
                                >
                                  <Tooltip
                                    title={
                                      linea.descuentoModalidad === 1
                                        ? ts('discountModalityPercentage')
                                        : ts('discountModalityFixed')
                                    }
                                  >
                                    <FormControl
                                      size="small"
                                      sx={{ width: 62, flexShrink: 0 }}
                                      aria-label={ts('discountModalityLabel')}
                                    >
                                      <Select
                                        value={String(linea.descuentoModalidad)}
                                        onChange={(event: SelectChangeEvent) =>
                                          updateLine(linea.id, {
                                            descuentoModalidad: Number(
                                              event.target.value,
                                            ) as DescuentoVentaModalidad,
                                          })
                                        }
                                        sx={{
                                          fontSize: '0.85rem',
                                          '& .MuiSelect-select': {
                                            pl: 1,
                                            pr: '24px !important',
                                          },
                                          '& .MuiSelect-icon': {
                                            right: 4,
                                            fontSize: 18,
                                          },
                                        }}
                                      >
                                        <MenuItem value="1" sx={{ fontSize: '0.85rem' }}>
                                          %
                                        </MenuItem>
                                        <MenuItem value="2" sx={{ fontSize: '0.85rem' }}>
                                          $
                                        </MenuItem>
                                      </Select>
                                    </FormControl>
                                  </Tooltip>
                                  <TextField
                                    size="small"
                                    type="number"
                                    value={linea.descuentoValor}
                                    onChange={(event) =>
                                      updateLine(linea.id, {
                                        descuentoValor: event.target.value,
                                      })
                                    }
                                    error={Boolean(descuentoError)}
                                    placeholder={
                                      linea.descuentoModalidad === 1 ? '%' : '$'
                                    }
                                    sx={{ flex: 1, minWidth: 64 }}
                                    slotProps={{
                                      htmlInput: {
                                        min: 0,
                                        step:
                                          linea.descuentoModalidad === 1 ? 0.01 : 1,
                                        max:
                                          linea.descuentoModalidad === 1
                                            ? 99.99
                                            : undefined,
                                        'aria-label': ts('discountLabel'),
                                      },
                                    }}
                                  />
                                  <Tooltip title={ts('discountRemove')}>
                                    <IconButton
                                      size="small"
                                      aria-label={ts('discountRemove')}
                                      sx={{ flexShrink: 0 }}
                                      onClick={() =>
                                        updateLine(linea.id, LIMPIAR_DESCUENTO)
                                      }
                                    >
                                      <CloseIcon fontSize="small" />
                                    </IconButton>
                                  </Tooltip>
                                </Stack>
                                {descuentoError ? (
                                  <FormHelperText error sx={{ m: 0 }}>
                                    {descuentoErrorMessage(descuentoError)}
                                  </FormHelperText>
                                ) : null}
                              </Stack>
                            )}
                          </TableCell>

                          {canMarkObsequio ? (
                            <TableCell align="center">
                              <Tooltip title={ts('giftLabel')}>
                                <Checkbox
                                  size="small"
                                  checked={linea.esObsequio}
                                  onChange={(event) => {
                                    const checked = event.target.checked;
                                    updateLine(linea.id, {
                                      esObsequio: checked,
                                      motivoObsequio: checked
                                        ? linea.motivoObsequio
                                        : '',
                                      ...(checked ? LIMPIAR_DESCUENTO : {}),
                                    });
                                  }}
                                  inputProps={{ 'aria-label': ts('giftLabel') }}
                                />
                              </Tooltip>
                            </TableCell>
                          ) : null}

                          <TableCell align="right" sx={{ whiteSpace: 'nowrap' }}>
                            {(selectedPrecio && Number.isFinite(cantidad)) || lineaEsObsequio ? (
                              <Stack spacing={0} sx={{ alignItems: 'flex-end' }}>
                                <Typography variant="body2">
                                  {formatCop(
                                    locale,
                                    subtotalNeto,
                                    descuentoLinea > 0 ? 2 : 0,
                                  )}
                                </Typography>
                                {descuentoLinea > 0 ? (
                                  <Typography variant="caption" color="text.secondary">
                                    {`${ts('discountLabel')}: -${formatCop(
                                      locale,
                                      descuentoLinea,
                                      2,
                                    )}`}
                                  </Typography>
                                ) : null}
                              </Stack>
                            ) : (
                              '-'
                            )}
                          </TableCell>

                          <TableCell align="right">
                            <Tooltip title={tf('removeLine')}>
                              <span>
                                <IconButton
                                  size="small"
                                  color="error"
                                  aria-label={tf('removeLine')}
                                  onClick={() => removeLine(linea.id)}
                                  disabled={lineas.length <= 1}
                                >
                                  <DeleteOutlineIcon fontSize="small" />
                                </IconButton>
                              </span>
                            </Tooltip>
                          </TableCell>
                        </TableRow>

                        {lineaEsObsequio ? (
                          <TableRow>
                            <TableCell colSpan={tableColumnCount} sx={{ pt: 0, pb: 1 }}>
                              <TextField
                                size="small"
                                label={ts('giftReasonLabel')}
                                value={linea.motivoObsequio}
                                onChange={(event) =>
                                  updateLine(linea.id, {
                                    motivoObsequio: event.target.value,
                                  })
                                }
                                error={
                                  motivoObsequioError === 'required' ||
                                  motivoObsequioError === 'maxLength'
                                }
                                helperText={
                                  motivoObsequioError === 'required'
                                    ? ts('giftReasonRequired')
                                    : motivoObsequioError === 'maxLength'
                                      ? ts('giftReasonTooLong')
                                      : `${linea.motivoObsequio.trim().length}/${MOTIVO_OBSEQUIO_MAX_LENGTH}`
                                }
                                fullWidth
                                sx={{ maxWidth: 560 }}
                                slotProps={{
                                  htmlInput: { maxLength: MOTIVO_OBSEQUIO_MAX_LENGTH },
                                }}
                              />
                            </TableCell>
                          </TableRow>
                        ) : null}
                        </Fragment>
                      );
                    })}
                  </TableBody>
                </Table>
              </TableContainer>

              <Stack direction="row" justifyContent="space-between" alignItems="center">
                <Button
                  size="small"
                  variant="outlined"
                  startIcon={<AddIcon />}
                  onClick={addLine}
                  disabled={loading}
                >
                  {ts('addProduct')}
                </Button>

                <Stack direction="row" spacing={2} alignItems="center">
                  {hayDescuento ? (
                    <>
                      <Box>
                        <Typography variant="caption" color="text.secondary">
                          {ts('subtotalLabel')}
                        </Typography>
                        <Typography variant="body2" fontWeight={600}>
                          {formatCop(locale, subtotalVenta)}
                        </Typography>
                      </Box>
                      <Box>
                        <Typography variant="caption" color="text.secondary">
                          {ts('discountLabel')}
                        </Typography>
                        <Typography variant="body2" fontWeight={600} color="success.main">
                          {`-${formatCop(locale, descuentoVenta)}`}
                        </Typography>
                      </Box>
                    </>
                  ) : null}
                  <Typography variant="h6">
                    {ts('totalLabel')}:{' '}
                    {formatCop(locale, total, hayDescuento ? 2 : 0)}
                  </Typography>
                </Stack>
              </Stack>

              <Card variant="outlined" sx={{ borderRadius: 2 }}>
                <CardContent>
                  <Typography variant="subtitle1" fontWeight={600} gutterBottom>
                    {ts('paymentManagementTitle')}
                  </Typography>
                  <Stack
                    direction={{ xs: 'column', sm: 'row' }}
                    spacing={3}
                    useFlexGap
                    flexWrap="wrap"
                    sx={{ mb: 2 }}
                  >
                    <Box>
                      <Typography variant="caption" color="text.secondary">
                        {ts('totalPaidLabel')}
                      </Typography>
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>
                        {new Intl.NumberFormat(locale, {
                          style: 'currency',
                          currency: 'COP',
                          maximumFractionDigits: 0,
                        }).format(sinCobro ? 0 : totalPagado)}
                      </Typography>
                    </Box>
                    <Box>
                      <Typography variant="caption" color="text.secondary">
                        {ts('pendingBalanceLabel')}
                      </Typography>
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>
                        {new Intl.NumberFormat(locale, {
                          style: 'currency',
                          currency: 'COP',
                          maximumFractionDigits: 0,
                        }).format(sinCobro ? 0 : saldoPendiente)}
                      </Typography>
                    </Box>
                    <Box>
                      <Typography variant="caption" color="text.secondary">
                        {ts('paymentStatusLabel')}
                      </Typography>
                      <Typography variant="body2" sx={{ fontWeight: 600 }}>
                        {ts(estadoPagoBorradorKey)}
                      </Typography>
                    </Box>
                  </Stack>
                  {pagosExcedenTotal ? (
                    <Alert severity="warning" sx={{ mb: 1 }}>
                      {ts('paymentExceedsBalance')}
                    </Alert>
                  ) : null}
                  {sinCobro ? (
                    <Alert severity="info">{ts('paymentNoChargeHint')}</Alert>
                  ) : (
                    <>
                      <VentaPagoForm
                        resetKey={open ? 'open' : 'closed'}
                        saldoPendiente={Math.max(saldoPendiente, 0)}
                        onRegister={handleAddPago}
                        onDraftChange={setPaymentDraft}
                        disabled={loading || saving}
                        successMessage={ts('paymentAddedSuccess')}
                        noBalanceMessage={ts('paymentAlreadyPaid')}
                      />
                      <Divider sx={{ my: 2 }} />
                      <Typography variant="subtitle2" fontWeight={600} gutterBottom>
                        {ts('paymentHistoryTitle')}
                      </Typography>
                      <VentaPagosTable
                        pagos={pagos.map((pago) => ({
                          id: pago.id,
                          fechaPago: pago.fechaMostrada,
                          metodoPago: pago.metodoPago,
                          referencia: pago.referencia,
                          monto: pago.monto,
                        }))}
                        onRemove={handleRemovePago}
                      />
                    </>
                  )}
                </CardContent>
              </Card>
            </Stack>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={closeDialog} disabled={loading}>
          {tc('cancel')}
        </Button>
        <Button
          variant="contained"
          onClick={() => void submit()}
          disabled={loading || saving || hasErrors || noInventoryAvailable || pagosExcedenTotal}
        >
          {saving ? ts('savingVenta') : ts('registerSale')}
        </Button>
      </DialogActions>
    </Dialog>
  );
}