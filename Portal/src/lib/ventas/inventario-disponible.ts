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
  fechaOrden: number | null;
  gramajes: Map<number, GramajeEnConstruccion>;
};

type FechaTuesteNormalizada = {
  valor: string | null;
  timestamp: number | null;
};

const DATE_ONLY_PATTERN = /^(\d{4})-(\d{2})-(\d{2})$/;

function normalizarFechaTueste(value?: string | null): FechaTuesteNormalizada {
  const raw = value?.trim();
  if (!raw) {
    return { valor: null, timestamp: null };
  }

  const dateOnlyMatch = DATE_ONLY_PATTERN.exec(raw);
  if (dateOnlyMatch) {
    const year = Number(dateOnlyMatch[1]);
    const month = Number(dateOnlyMatch[2]);
    const day = Number(dateOnlyMatch[3]);
    const timestamp = Date.UTC(year, month - 1, day);
    const date = new Date(timestamp);
    const isValidDate =
      date.getUTCFullYear() === year &&
      date.getUTCMonth() === month - 1 &&
      date.getUTCDate() === day;

    return isValidDate
      ? { valor: raw, timestamp }
      : { valor: null, timestamp: null };
  }

  const timestamp = Date.parse(raw);
  return Number.isNaN(timestamp)
    ? { valor: null, timestamp: null }
    : { valor: raw, timestamp };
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
    return a.fechaOrden - b.fechaOrden;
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
        fechaOrden: fechaTueste.timestamp,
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
