import { apiFetch } from '@/lib/api/client';

export type TipoCosteoAplicado = 1 | 2 | 3 | 4;

/**
 * Vista previa de costo, utilidad y margen de una línea de venta.
 * La API no escribe datos; solo proyecta el costo vigente del SKU.
 */
export type PrevisualizacionVenta = {
  loteCafeId: number;
  codigoLote: string;
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  tipoCafeId: number;
  tipoCafeCodigo: string;
  tipoCafeNombre: string;
  cantidadPaquetes: number;
  precioVentaId?: number | null;
  precioUnitario?: number | null;
  precioReferenciaUnitario?: number | null;
  subtotal?: number | null;
  esObsequio?: boolean;
  costoUnitarioMateriaPrima?: number | null;
  costoMateriaPrimaTotal?: number | null;
  costoUnitarioProduccion?: number | null;
  costoProduccionTotal?: number | null;
  utilidad?: number | null;
  margenPorcentaje?: number | null;
  tipoCosteoAplicado: TipoCosteoAplicado;
  advertencia?: string | null;
};

export type PrevisualizacionVentaInput = {
  loteCafeId: number;
  presentacionCafeId: number;
  tipoCafeId: number;
  cantidad: number;
  precioVentaId?: number | null;
  esObsequio?: boolean;
};

export const PREVISUALIZACION_VENTA_PATH = '/api/v1/ventas/previsualizacion';

export function buildPrevisualizacionVentaQuery(input: PrevisualizacionVentaInput): string {
  const params = new URLSearchParams({
    loteCafeId: String(input.loteCafeId),
    presentacionCafeId: String(input.presentacionCafeId),
    tipoCafeId: String(input.tipoCafeId),
    cantidad: String(input.cantidad),
  });

  if (input.precioVentaId) {
    params.set('precioVentaId', String(input.precioVentaId));
  }

  if (input.esObsequio) {
    params.set('esObsequio', 'true');
  }

  return `${PREVISUALIZACION_VENTA_PATH}?${params.toString()}`;
}

export async function getPrevisualizacionVenta(
  input: PrevisualizacionVentaInput,
  signal?: AbortSignal,
): Promise<PrevisualizacionVenta> {
  return apiFetch<PrevisualizacionVenta>(buildPrevisualizacionVentaQuery(input), { signal });
}

/** El lote está costeado cuando la API devuelve un costo de producción. */
export function tieneCostoPrevisualizacion(
  preview: PrevisualizacionVenta | null | undefined,
): boolean {
  return Boolean(
    preview &&
      preview.tipoCosteoAplicado !== 3 &&
      preview.costoProduccionTotal !== null &&
      preview.costoProduccionTotal !== undefined &&
      Number.isFinite(preview.costoProduccionTotal),
  );
}

export function loteSinCosteoAviso(
  preview: PrevisualizacionVenta | null | undefined,
): string | null {
  if (!preview) return null;
  if (tieneCostoPrevisualizacion(preview)) return null;
  return preview.advertencia ?? 'sin-costeo';
}
