import type { MoliendaPublica, PublicProduct } from './api/types';
import type { CartAddDetail } from './cart-bridge';
import { getGrindLabel, GRIND_OPTIONS } from './shop';

/** Clave y versión del carrito persistido en `localStorage`. */
export const CART_STORAGE_KEY = 'grieta:cart:v1';
export const CART_STORAGE_VERSION = 1;

/** Límites defensivos para el carrito de cliente. */
export const MAX_CART_LINE_QUANTITY = 20;
export const MAX_CART_LINES = 50;

export type CartLine = {
  productoPublicoId: number;
  productoPublicoVarianteId: number;
  slug: string;
  nombre: string;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  /** Precio unitario (COP) con el que se agregó la línea. */
  precio: number;
  /** Stock público conocido al agregar o validar por última vez. */
  stockPublico: number;
  cantidad: number;
  proceso?: string;
};

export type CartCatalogVariant = {
  productoPublicoVarianteId: number;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precio: number;
  activo: boolean;
  stockPublico: number;
};

export type CartCatalogProduct = {
  productoPublicoId: number;
  slug: string;
  nombre: string;
  proceso?: string;
  variantes: CartCatalogVariant[];
};

export type CartLineView = CartLine & {
  disponible: boolean;
  motivo: string | null;
  /** Precio unitario vigente según el catálogo público. */
  precioUnitario: number;
  stockActual: number;
  subtotal: number;
  precioActualizado: boolean;
  cantidadAjustada: boolean;
};

export type CartValidation = {
  lines: CartLineView[];
  /** Líneas con stock/cantidad normalizados para persistir. */
  linesActualizadas: CartLine[];
  subtotal: number;
  cantidadTotal: number;
  hayNoDisponibles: boolean;
  needsSync: boolean;
  canCheckout: boolean;
};

export type AddToCartFailureReason = 'no-disponible' | 'sin-stock' | 'limite';

export type AddToCartResult =
  | {
      ok: true;
      lines: CartLine[];
      line: CartLine;
      action: 'added' | 'incremented';
      adjusted: boolean;
      message: string;
    }
  | {
      ok: false;
      lines: CartLine[];
      reason: AddToCartFailureReason;
      message: string;
    };

export type CartStorage = Pick<Storage, 'getItem' | 'setItem' | 'removeItem'>;

const GRIND_VALUES = new Set<string>(GRIND_OPTIONS.map((option) => option.value));

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function positiveInt(value: unknown): number | null {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    return null;
  }
  const rounded = Math.floor(value);
  return rounded > 0 ? rounded : null;
}

function nonNegativeInt(value: unknown): number | null {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    return null;
  }
  return Math.max(0, Math.floor(value));
}

function positivePrice(value: unknown): number | null {
  if (typeof value !== 'number' || !Number.isFinite(value)) {
    return null;
  }
  return value > 0 ? value : null;
}

function cleanText(value: unknown, maxLength = 160): string | null {
  if (typeof value !== 'string') {
    return null;
  }
  const trimmed = value.trim();
  if (!trimmed) {
    return null;
  }
  return trimmed.slice(0, maxLength);
}

function isMolienda(value: unknown): value is MoliendaPublica {
  return typeof value === 'string' && GRIND_VALUES.has(value);
}

/** Limita la cantidad de una línea al stock disponible y al tope del carrito. */
export function maxLineQuantity(stockPublico: number): number {
  if (!Number.isFinite(stockPublico) || stockPublico <= 0) {
    return MAX_CART_LINE_QUANTITY;
  }
  return Math.min(Math.floor(stockPublico), MAX_CART_LINE_QUANTITY);
}

function clampQuantity(cantidad: number, stockPublico: number): number {
  const safe = Number.isFinite(cantidad) ? Math.floor(cantidad) : 1;
  return Math.min(Math.max(1, safe), maxLineQuantity(stockPublico));
}

/** Convierte un valor desconocido (p. ej. de `localStorage`) en una línea válida. */
export function sanitizeCartLine(value: unknown): CartLine | null {
  if (!isRecord(value)) {
    return null;
  }

  const productoPublicoId = positiveInt(value.productoPublicoId);
  const productoPublicoVarianteId = positiveInt(value.productoPublicoVarianteId);
  const presentacionGramos = positiveInt(value.presentacionGramos);
  const precio = positivePrice(value.precio);
  const stockPublico = nonNegativeInt(value.stockPublico);
  const cantidad = positiveInt(value.cantidad);
  const slug = cleanText(value.slug, 180);
  const nombre = cleanText(value.nombre, 180);

  if (
    !productoPublicoId ||
    !productoPublicoVarianteId ||
    !presentacionGramos ||
    !precio ||
    stockPublico === null ||
    !cantidad ||
    !slug ||
    !nombre ||
    !isMolienda(value.molienda)
  ) {
    return null;
  }

  const proceso = typeof value.proceso === 'string' ? cleanText(value.proceso, 80) ?? undefined : undefined;
  const safeQuantity = stockPublico > 0 ? clampQuantity(cantidad, stockPublico) : Math.min(cantidad, MAX_CART_LINE_QUANTITY);

  return {
    productoPublicoId,
    productoPublicoVarianteId,
    slug,
    nombre,
    presentacionGramos,
    molienda: value.molienda,
    precio,
    stockPublico,
    cantidad: safeQuantity,
    ...(proceso ? { proceso } : {}),
  };
}

/** Parsea el JSON persistido y descarta líneas inválidas o duplicadas. */
export function parseCartLines(raw: string | null | undefined): CartLine[] {
  if (!raw) {
    return [];
  }

  let parsed: unknown;
  try {
    parsed = JSON.parse(raw);
  } catch {
    return [];
  }

  let candidates: unknown[] = [];
  if (Array.isArray(parsed)) {
    candidates = parsed;
  } else if (isRecord(parsed) && Array.isArray(parsed.lines)) {
    candidates = parsed.lines;
  } else {
    return [];
  }

  const merged = new Map<number, CartLine>();
  for (const candidate of candidates.slice(0, MAX_CART_LINES * 2)) {
    const line = sanitizeCartLine(candidate);
    if (!line) {
      continue;
    }

    const existing = merged.get(line.productoPublicoVarianteId);
    if (existing) {
      merged.set(line.productoPublicoVarianteId, {
        ...existing,
        cantidad: clampQuantity(existing.cantidad + line.cantidad, existing.stockPublico),
      });
      continue;
    }

    if (merged.size >= MAX_CART_LINES) {
      break;
    }
    merged.set(line.productoPublicoVarianteId, line);
  }

  return [...merged.values()];
}

export function serializeCartLines(lines: readonly CartLine[]): string {
  return JSON.stringify({ version: CART_STORAGE_VERSION, lines });
}

/** Lee el carrito desde un almacenamiento compatible con `localStorage`. */
export function loadCartFromStorage(
  storage: CartStorage | null | undefined,
  key = CART_STORAGE_KEY,
): CartLine[] {
  if (!storage) {
    return [];
  }

  try {
    return parseCartLines(storage.getItem(key));
  } catch {
    return [];
  }
}

/** Persiste el carrito; si queda vacío elimina la clave. */
export function saveCartToStorage(
  storage: CartStorage | null | undefined,
  lines: readonly CartLine[],
  key = CART_STORAGE_KEY,
): boolean {
  if (!storage) {
    return false;
  }

  try {
    if (lines.length === 0) {
      storage.removeItem(key);
      return true;
    }
    storage.setItem(key, serializeCartLines(lines));
    return true;
  } catch {
    return false;
  }
}

/** Recorta el catálogo público a los campos que necesita el carrito en cliente. */
export function toCartCatalog(products: readonly PublicProduct[]): CartCatalogProduct[] {
  return products.map((product) => ({
    productoPublicoId: product.productoPublicoId,
    slug: product.slug,
    nombre: product.nombre,
    proceso: product.proceso,
    variantes: (product.variantes ?? []).map((variant) => ({
      productoPublicoVarianteId: variant.productoPublicoVarianteId,
      presentacionGramos: variant.presentacionGramos,
      molienda: variant.molienda,
      precio: variant.precio,
      activo: variant.activo,
      stockPublico: variant.stockPublico,
    })),
  }));
}

type CatalogEntry = {
  product: CartCatalogProduct;
  variant: CartCatalogVariant;
};

function findCatalogEntry(
  catalog: readonly CartCatalogProduct[],
  productoPublicoId: number,
  slug: string,
  productoPublicoVarianteId: number,
): CatalogEntry | null {
  const normalizedSlug = slug.trim().toLowerCase();
  const product =
    catalog.find((item) => item.productoPublicoId === productoPublicoId) ??
    catalog.find((item) => item.slug.trim().toLowerCase() === normalizedSlug);
  if (!product) {
    return null;
  }

  const variant = product.variantes.find(
    (item) => item.productoPublicoVarianteId === productoPublicoVarianteId,
  );
  return variant ? { product, variant } : null;
}

function lineFromCatalog(
  product: Pick<CartCatalogProduct, 'productoPublicoId' | 'slug' | 'nombre' | 'proceso'>,
  variant: CartCatalogVariant,
  cantidad: number,
): CartLine {
  const proceso = product.proceso?.trim();
  return {
    productoPublicoId: product.productoPublicoId,
    productoPublicoVarianteId: variant.productoPublicoVarianteId,
    slug: product.slug,
    nombre: product.nombre,
    presentacionGramos: variant.presentacionGramos,
    molienda: variant.molienda,
    precio: variant.precio,
    stockPublico: Math.max(0, Math.floor(variant.stockPublico)),
    cantidad,
    ...(proceso ? { proceso } : {}),
  };
}

function addFailure(
  lines: readonly CartLine[],
  reason: AddToCartFailureReason,
  message: string,
): AddToCartResult {
  return { ok: false, lines: [...lines], reason, message };
}

function descriptionFor(nombre: string, presentacionGramos: number, molienda: MoliendaPublica): string {
  return `${nombre} (${presentacionGramos} g · ${getGrindLabel(molienda)})`;
}

/**
 * Agrega o incrementa una línea. Si se entrega el catálogo público, el precio
 * y el stock autoritativos salen de él; si no, se valida el detalle recibido.
 */
export function addCartItem(
  lines: readonly CartLine[],
  detail: CartAddDetail,
  catalog?: readonly CartCatalogProduct[],
): AddToCartResult {
  const requested = positiveInt(detail?.cantidad) ?? 1;
  let sourceProduct: Pick<CartCatalogProduct, 'productoPublicoId' | 'slug' | 'nombre' | 'proceso'>;
  let sourceVariant: CartCatalogVariant;

  if (catalog !== undefined) {
    const entry = findCatalogEntry(
      catalog,
      detail.productoPublicoId,
      detail.slug,
      detail.productoPublicoVarianteId,
    );
    if (!entry) {
      return addFailure(lines, 'no-disponible', 'Esta presentación ya no está disponible.');
    }

    const { product, variant } = entry;
    if (!variant.activo || variant.precio <= 0 || variant.presentacionGramos <= 0) {
      return addFailure(lines, 'no-disponible', 'Esta presentación ya no está disponible.');
    }
    if (variant.stockPublico <= 0) {
      return addFailure(lines, 'sin-stock', 'Esta presentación está agotada por ahora.');
    }

    sourceProduct = product;
    sourceVariant = variant;
  } else {
    const safe = sanitizeCartLine({
      ...detail,
      precio: detail?.precio,
      stockPublico: detail?.stockPublico,
      cantidad: requested,
    });
    if (!safe) {
      return addFailure(lines, 'no-disponible', 'Esta presentación ya no está disponible.');
    }
    sourceProduct = {
      productoPublicoId: safe.productoPublicoId,
      slug: safe.slug,
      nombre: safe.nombre,
      proceso: safe.proceso,
    };
    sourceVariant = {
      productoPublicoVarianteId: safe.productoPublicoVarianteId,
      presentacionGramos: safe.presentacionGramos,
      molienda: safe.molienda,
      precio: safe.precio,
      activo: true,
      stockPublico: safe.stockPublico,
    };
    if (sourceVariant.stockPublico <= 0) {
      return addFailure(lines, 'sin-stock', 'Esta presentación está agotada por ahora.');
    }
  }

  const stock = Math.max(0, Math.floor(sourceVariant.stockPublico));
  const limit = Math.max(1, Math.min(stock, MAX_CART_LINE_QUANTITY));
  const existing = lines.find(
    (line) => line.productoPublicoVarianteId === sourceVariant.productoPublicoVarianteId,
  );

  if (existing) {
    if (existing.cantidad >= limit) {
      return addFailure(
        lines,
        'limite',
        `Solo hay ${limit} ${limit === 1 ? 'unidad disponible' : 'unidades disponibles'} de esta presentación.`,
      );
    }

    const desired = existing.cantidad + requested;
    const nextQuantity = Math.min(desired, limit);
    const adjusted = nextQuantity < desired;
    const updatedLine = lineFromCatalog(sourceProduct, sourceVariant, nextQuantity);
    const nextLines = lines.map((line) =>
      line.productoPublicoVarianteId === sourceVariant.productoPublicoVarianteId ? updatedLine : line,
    );

    return {
      ok: true,
      lines: nextLines,
      line: updatedLine,
      action: 'incremented',
      adjusted,
      message: adjusted
        ? `Ajustamos ${descriptionFor(updatedLine.nombre, updatedLine.presentacionGramos, updatedLine.molienda)} a ${nextQuantity} unidades disponibles.`
        : `Actualizamos la cantidad de ${descriptionFor(updatedLine.nombre, updatedLine.presentacionGramos, updatedLine.molienda)} a ${nextQuantity}.`,
    };
  }

  if (lines.length >= MAX_CART_LINES) {
    return addFailure(lines, 'limite', 'Tu selección alcanzó el máximo de productos distintos.');
  }

  const quantity = Math.min(requested, limit);
  const adjusted = quantity < requested;
  const newLine = lineFromCatalog(sourceProduct, sourceVariant, quantity);

  return {
    ok: true,
    lines: [...lines, newLine],
    line: newLine,
    action: 'added',
    adjusted,
    message: adjusted
      ? `Agregamos ${descriptionFor(newLine.nombre, newLine.presentacionGramos, newLine.molienda)} con ${quantity} ${quantity === 1 ? 'unidad disponible' : 'unidades disponibles'}.`
      : `Agregamos ${descriptionFor(newLine.nombre, newLine.presentacionGramos, newLine.molienda)} a tu selección.`,
  };
}

export function updateCartItemQuantity(
  lines: readonly CartLine[],
  productoPublicoVarianteId: number,
  cantidad: number,
): CartLine[] {
  const index = lines.findIndex((line) => line.productoPublicoVarianteId === productoPublicoVarianteId);
  if (index === -1) {
    return [...lines];
  }

  const line = lines[index];
  const nextQuantity = clampQuantity(cantidad, line.stockPublico);
  if (nextQuantity === line.cantidad) {
    return [...lines];
  }

  return lines.map((item, itemIndex) =>
    itemIndex === index ? { ...item, cantidad: nextQuantity } : item,
  );
}

export function removeCartItem(
  lines: readonly CartLine[],
  productoPublicoVarianteId: number,
): CartLine[] {
  return lines.filter((line) => line.productoPublicoVarianteId !== productoPublicoVarianteId);
}

export function clearCartItems(): CartLine[] {
  return [];
}

export function getCartItemCount(lines: readonly CartLine[]): number {
  return lines.reduce((total, line) => total + line.cantidad, 0);
}

export function getCartSubtotal(lines: readonly CartLine[]): number {
  return lines.reduce((total, line) => total + line.precio * line.cantidad, 0);
}

function samePersistableLine(a: CartLine, b: CartLine): boolean {
  return (
    a.productoPublicoId === b.productoPublicoId &&
    a.productoPublicoVarianteId === b.productoPublicoVarianteId &&
    a.slug === b.slug &&
    a.nombre === b.nombre &&
    a.presentacionGramos === b.presentacionGramos &&
    a.molienda === b.molienda &&
    a.precio === b.precio &&
    a.stockPublico === b.stockPublico &&
    a.cantidad === b.cantidad &&
    (a.proceso ?? '') === (b.proceso ?? '')
  );
}

/**
 * Valida las líneas contra el catálogo público: actualiza precio/stock,
 * ajusta cantidades al stock real y conserva las líneas no disponibles para
 * que puedan retirarse desde la interfaz sin contarlas en el subtotal.
 */
export function validateCart(
  lines: readonly CartLine[],
  catalog: readonly CartCatalogProduct[],
): CartValidation {
  const index = new Map<number, CatalogEntry>();
  for (const product of catalog) {
    for (const variant of product.variantes) {
      index.set(variant.productoPublicoVarianteId, { product, variant });
    }
  }

  const views: CartLineView[] = [];
  const updatedLines: CartLine[] = [];
  let subtotal = 0;
  let cantidadTotal = 0;
  let hayNoDisponibles = false;
  let needsSync = false;

  for (const line of lines) {
    const entry = index.get(line.productoPublicoVarianteId);
    if (!entry) {
      views.push({
        ...line,
        disponible: false,
        motivo: 'Este producto ya no está disponible.',
        precioUnitario: line.precio,
        stockActual: 0,
        subtotal: 0,
        precioActualizado: false,
        cantidadAjustada: false,
      });
      updatedLines.push(line);
      hayNoDisponibles = true;
      continue;
    }

    const { product, variant } = entry;
    const stockActual = Math.max(0, Math.floor(variant.stockPublico));
    const process = product.proceso?.trim();
    const baseLine: CartLine = {
      ...line,
      slug: product.slug || line.slug,
      nombre: product.nombre || line.nombre,
      presentacionGramos: variant.presentacionGramos || line.presentacionGramos,
      molienda: variant.molienda ?? line.molienda,
      stockPublico: stockActual,
      ...(process ? { proceso: process } : {}),
    };

    let view: CartLineView;
    let updated: CartLine = baseLine;

    if (!variant.activo || variant.precio <= 0 || variant.presentacionGramos <= 0) {
      view = {
        ...baseLine,
        disponible: false,
        motivo: 'Esta presentación ya no está disponible.',
        precioUnitario: variant.precio > 0 ? variant.precio : line.precio,
        stockActual,
        subtotal: 0,
        precioActualizado: false,
        cantidadAjustada: false,
      };
      hayNoDisponibles = true;
    } else if (stockActual <= 0) {
      view = {
        ...baseLine,
        disponible: false,
        motivo: 'Agotado por ahora.',
        precioUnitario: variant.precio,
        stockActual: 0,
        subtotal: 0,
        precioActualizado: variant.precio !== line.precio,
        cantidadAjustada: false,
      };
      hayNoDisponibles = true;
    } else {
      const nextQuantity = clampQuantity(line.cantidad, stockActual);
      const cantidadAjustada = nextQuantity !== line.cantidad;
      const precioActualizado = variant.precio !== line.precio;
      updated = { ...baseLine, cantidad: nextQuantity };
      const lineSubtotal = variant.precio * nextQuantity;
      subtotal += lineSubtotal;
      cantidadTotal += nextQuantity;
      view = {
        ...updated,
        disponible: true,
        motivo: null,
        precioUnitario: variant.precio,
        stockActual,
        subtotal: lineSubtotal,
        precioActualizado,
        cantidadAjustada,
      };
    }

    if (!samePersistableLine(line, updated)) {
      needsSync = true;
    }
    updatedLines.push(updated);
    views.push(view);
  }

  return {
    lines: views,
    linesActualizadas: updatedLines,
    subtotal,
    cantidadTotal,
    hayNoDisponibles,
    needsSync,
    canCheckout: cantidadTotal > 0 && !hayNoDisponibles,
  };
}
