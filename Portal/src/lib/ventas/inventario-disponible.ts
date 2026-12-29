import {
  compareDateOnly,
  isValidDateOnly,
  toBusinessDateString,
} from '@/lib/fechas';
import type { ExistenciaCafe } from '@/lib/inventario/cafe';

export type LoteReferenciaInventario = {
  loteCafeId: number;
  codigoLote: string;
  fechaProduccion?: string | null;
  tipoTuesteCafeNombre?: string | null;
};

export type PresentacionDisponible = {
  loteCafeExistenciaId: number;
  tipoCafeId: number;
  tipoCafeCodigo: string;
  tipoCafeNombre: string;
  cantidadPaquetes: number;
};

export type GramajeDisponible = {
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  pesoUnitarioGramos: number;
  presentaciones: PresentacionDisponible[];
};

export type LoteDisponible = {
  loteCafeId: number;
  loteCodigo: string;
  fechaProduccion: string | null;
  tipoTuesteCafeNombre: string | null;
  gramajes: GramajeDisponible[];
};

export type PaquetesPorPresentacion = {
  presentacionCafeId: number;
  presentacionNombre: string;
  pesoUnitarioGramos: number;
  cantidadPaquetes: number;
};

type GramajeEnConstruccion = {
  presentacionCafeId: number;
  presentacionCodigo: string;
  presentacionNombre: string;
  pesoUnitarioGramos: number;
  presentaciones: Map<number, PresentacionDisponible>;
};

type LoteEnConstruccion = {
  loteCafeId: number;
  loteCodigo: string;
  fechaProduccion: string | null;
  tipoTuesteCafeNombre: string | null;
  fechaOrden: string | null;
  gramajes: Map<number, GramajeEnConstruccion>;
};

type FechaTuesteNormalizada = {
  valor: string | null;
  orden: string | null;
};

function normalizarFechaTueste(value?: string | null): FechaTuesteNormalizada {
  const raw = value?.trim();
  if (!raw) {
    return { valor: null, orden: null };
  }

  if (isValidDateOnly(raw)) {
    return { valor: raw, orden: raw };
  }

  const businessDate = toBusinessDateString(raw);
  return businessDate
    ? { valor: raw, orden: businessDate }
    : { valor: null, orden: null };
}

export function normalizarTipoTueste(value?: string | null): string | null {
  const raw = value?.trim();
  return raw ? raw : null;
}

export function listarTiposTuesteDisponibles(
  lotesReferencia: readonly LoteReferenciaInventario[],
): string[] {
  const nombres = new Set<string>();

  for (const lote of lotesReferencia) {
    const nombre = normalizarTipoTueste(lote.tipoTuesteCafeNombre);
    if (nombre) {
      nombres.add(nombre);
    }
  }

  return Array.from(nombres).sort((a, b) =>
    a.localeCompare(b, 'es', { sensitivity: 'base' }),
  );
}

export function listarLotesConStock<T extends { loteCafeId: number }>(
  lotes: readonly T[],
  existencias: readonly ExistenciaCafe[],
): T[] {
  const lotesConStock = new Set<number>();

  for (const existencia of existencias) {
    if (existencia.cantidadPaquetes > 0) {
      lotesConStock.add(existencia.loteCafeId);
    }
  }

  return lotes.filter((lote) => lotesConStock.has(lote.loteCafeId));
}

export type FiltrosInventarioDisponible = {
  lotes?: readonly number[];
  presentaciones?: readonly number[];
  tiposCafe?: readonly number[];
  tiposTueste?: readonly string[];
  lotesFiltro?: readonly number[];
  presentacionesFiltro?: readonly number[];
  tiposCafeFiltro?: readonly number[];
  tiposTuesteFiltro?: readonly string[];
};

export function filtrarExistenciasDisponibles(
  existencias: readonly ExistenciaCafe[],
  lotesPermitidos: ReadonlySet<number> | readonly number[],
  filtros: FiltrosInventarioDisponible,
  tipoTuestePorLoteId: ReadonlyMap<number, string | null | undefined>,
): ExistenciaCafe[] {
  const permitidos =
    lotesPermitidos instanceof Set
      ? lotesPermitidos
      : new Set<number>(lotesPermitidos);
  const lotes = filtros.lotes ?? filtros.lotesFiltro ?? [];
  const presentaciones =
    filtros.presentaciones ?? filtros.presentacionesFiltro ?? [];
  const tiposCafe = filtros.tiposCafe ?? filtros.tiposCafeFiltro ?? [];
  const tiposTueste = filtros.tiposTueste ?? filtros.tiposTuesteFiltro ?? [];

  return existencias.filter((existencia) => {
    if (existencia.cantidadPaquetes <= 0) return false;
    if (!permitidos.has(existencia.loteCafeId)) return false;
    if (lotes.length > 0 && !lotes.includes(existencia.loteCafeId)) {
      return false;
    }
    if (
      presentaciones.length > 0 &&
      !presentaciones.includes(existencia.presentacionCafeId)
    ) {
      return false;
    }
    if (
      tiposCafe.length > 0 &&
      !tiposCafe.includes(existencia.tipoCafeId)
    ) {
      return false;
    }
    if (tiposTueste.length > 0) {
      const tipoTueste = tipoTuestePorLoteId.get(existencia.loteCafeId);
      if (!tipoTueste || !tiposTueste.includes(tipoTueste)) {
        return false;
      }
    }
    return true;
  });
}

function compararLotesPorTueste(
  a: LoteEnConstruccion,
  b: LoteEnConstruccion,
): number {
  if (a.fechaOrden === null && b.fechaOrden !== null) return 1;
  if (a.fechaOrden !== null && b.fechaOrden === null) return -1;
  if (
    a.fechaOrden !== null &&
    b.fechaOrden !== null &&
    a.fechaOrden !== b.fechaOrden
  ) {
    return compareDateOnly(a.fechaOrden, b.fechaOrden);
  }

  return a.loteCodigo.localeCompare(b.loteCodigo, 'es', {
    numeric: true,
    sensitivity: 'base',
  });
}

/**
 * Agrupa las existencias disponibles en la jerarquía visual de la pestaña
 * Inventario disponible: lote → gramaje → presentación.
 *
 * - Ignora existencias sin paquetes disponibles.
 * - Si llegara a repetirse la combinación lote/gramaje/presentación, suma las
 *   cantidades para no mostrar filas duplicadas.
 * - Ordena gramajes por peso unitario ascendente y no por su nombre.
 * - Ordena lotes por fecha de tueste ascendente (más antiguo primero). Los
 *   lotes sin fecha válida se ubican al final y se desempatan por código.
 */
export function agruparExistenciasPorLote(
  existencias: readonly ExistenciaCafe[],
  lotesReferencia: readonly LoteReferenciaInventario[],
): LoteDisponible[] {
  const loteInfoById = new Map(
    lotesReferencia.map((lote) => [lote.loteCafeId, lote]),
  );
  const lotes = new Map<number, LoteEnConstruccion>();

  for (const existencia of existencias) {
    if (existencia.cantidadPaquetes <= 0) {
      continue;
    }

    let lote = lotes.get(existencia.loteCafeId);
    if (!lote) {
      const loteInfo = loteInfoById.get(existencia.loteCafeId);
      const fechaTueste = normalizarFechaTueste(loteInfo?.fechaProduccion);
      lote = {
        loteCafeId: existencia.loteCafeId,
        loteCodigo: loteInfo?.codigoLote ?? String(existencia.loteCafeId),
        fechaProduccion: fechaTueste.valor,
        tipoTuesteCafeNombre: normalizarTipoTueste(
          loteInfo?.tipoTuesteCafeNombre,
        ),
        fechaOrden: fechaTueste.orden,
        gramajes: new Map<number, GramajeEnConstruccion>(),
      };
      lotes.set(existencia.loteCafeId, lote);
    }

    let gramaje = lote.gramajes.get(existencia.presentacionCafeId);
    if (!gramaje) {
      gramaje = {
        presentacionCafeId: existencia.presentacionCafeId,
        presentacionCodigo: existencia.presentacionCodigo,
        presentacionNombre: existencia.presentacionNombre,
        pesoUnitarioGramos: existencia.pesoUnitarioGramos,
        presentaciones: new Map<number, PresentacionDisponible>(),
      };
      lote.gramajes.set(existencia.presentacionCafeId, gramaje);
    }

    const presentacionExistente = gramaje.presentaciones.get(existencia.tipoCafeId);
    if (presentacionExistente) {
      presentacionExistente.cantidadPaquetes += existencia.cantidadPaquetes;
    } else {
      gramaje.presentaciones.set(existencia.tipoCafeId, {
        loteCafeExistenciaId: existencia.loteCafeExistenciaId,
        tipoCafeId: existencia.tipoCafeId,
        tipoCafeCodigo: existencia.tipoCafeCodigo,
        tipoCafeNombre: existencia.tipoCafeNombre,
        cantidadPaquetes: existencia.cantidadPaquetes,
      });
    }
  }

  return Array.from(lotes.values())
    .sort(compararLotesPorTueste)
    .map<LoteDisponible>((lote) => ({
      loteCafeId: lote.loteCafeId,
      loteCodigo: lote.loteCodigo,
      fechaProduccion: lote.fechaProduccion,
      tipoTuesteCafeNombre: lote.tipoTuesteCafeNombre,
      gramajes: Array.from(lote.gramajes.values())
        .map<GramajeDisponible>((gramaje) => ({
          presentacionCafeId: gramaje.presentacionCafeId,
          presentacionCodigo: gramaje.presentacionCodigo,
          presentacionNombre: gramaje.presentacionNombre,
          pesoUnitarioGramos: gramaje.pesoUnitarioGramos,
          presentaciones: Array.from(gramaje.presentaciones.values()).sort((a, b) =>
            a.tipoCafeNombre.localeCompare(b.tipoCafeNombre, 'es', {
              sensitivity: 'base',
            }),
          ),
        }))
        .sort(
          (a, b) =>
            a.pesoUnitarioGramos - b.pesoUnitarioGramos ||
            a.presentacionNombre.localeCompare(b.presentacionNombre, 'es', {
              sensitivity: 'base',
            }),
        ),
    }));
}

export function contarPresentacionesDisponibles(
  lotes: readonly LoteDisponible[],
): number {
  return lotes.reduce(
    (total, lote) =>
      total +
      lote.gramajes.reduce(
        (totalLote, gramaje) => totalLote + gramaje.presentaciones.length,
        0,
      ),
    0,
  );
}

export function contarPaquetesLote(lote: LoteDisponible): number {
  return lote.gramajes.reduce(
    (totalLote, gramaje) =>
      totalLote +
      gramaje.presentaciones.reduce(
        (totalGramaje, presentacion) =>
          totalGramaje + presentacion.cantidadPaquetes,
        0,
      ),
    0,
  );
}

export function contarPaquetesDisponibles(
  lotes: readonly LoteDisponible[],
): number {
  return lotes.reduce((total, lote) => total + contarPaquetesLote(lote), 0);
}

export function contarPaquetesPorPresentacion(
  lotes: readonly LoteDisponible[],
): PaquetesPorPresentacion[] {
  const grupos = new Map<number, PaquetesPorPresentacion>();

  for (const lote of lotes) {
    for (const gramaje of lote.gramajes) {
      const cantidadPaquetes = gramaje.presentaciones.reduce(
        (total, presentacion) => total + presentacion.cantidadPaquetes,
        0,
      );

      if (cantidadPaquetes <= 0) continue;

      const existente = grupos.get(gramaje.presentacionCafeId);
      if (existente) {
        existente.cantidadPaquetes += cantidadPaquetes;
      } else {
        grupos.set(gramaje.presentacionCafeId, {
          presentacionCafeId: gramaje.presentacionCafeId,
          presentacionNombre: gramaje.presentacionNombre,
          pesoUnitarioGramos: gramaje.pesoUnitarioGramos,
          cantidadPaquetes,
        });
      }
    }
  }

  return Array.from(grupos.values()).sort(
    (a, b) =>
      a.pesoUnitarioGramos - b.pesoUnitarioGramos ||
      a.presentacionNombre.localeCompare(b.presentacionNombre, 'es', {
        sensitivity: 'base',
      }),
  );
}

export function calcularPesoNetoKg(
  lotes: readonly LoteDisponible[],
): number {
  const totalGramos = lotes.reduce(
    (total, lote) =>
      total +
      lote.gramajes.reduce(
        (totalLote, gramaje) =>
          totalLote +
          gramaje.presentaciones.reduce(
            (totalGramaje, presentacion) =>
              totalGramaje +
              presentacion.cantidadPaquetes * gramaje.pesoUnitarioGramos,
            0,
          ),
        0,
      ),
    0,
  );

  return totalGramos / 1000;
}
