import type { MoliendaPublica, PublicProduct, PublicProductVariant } from './api/types';
import { getProcessDetails } from './format';

/** Opciones base de gramaje que muestra la ficha del microlote. */
export const BASE_PRODUCT_SIZES = [250, 340, 500] as const;

/** Gramajes adicionales que la API puede exponer (p. ej. 1000 g). */
export const EXTRA_PRODUCT_SIZES = [1000] as const;

export const GRIND_OPTIONS: ReadonlyArray<{
  value: MoliendaPublica;
  label: string;
}> = [
  { value: 'GranoEntero', label: 'Grano entero' },
  { value: 'V60', label: 'V60' },
  { value: 'PrensaFrancesa', label: 'Prensa francesa' },
  { value: 'Espresso', label: 'Espresso' },
  { value: 'Moka', label: 'Moka' },
  { value: 'Aeropress', label: 'Aeropress' },
  { value: 'Greca', label: 'Greca' },
];

const PROCESS_ORDER = ['Lavado', 'Honey', 'Natural'] as const;

export type ProductFilters = {
  proceso: string | null;
  tueste: string | null;
  nota: string | null;
  busqueda: string | null;
};

export type ProductFilterOptions = {
  procesos: string[];
  tuestes: string[];
  notas: string[];
};

export type ProductImage = {
  src: string;
  alt: string;
  caption: string;
  credit?: string;
};

export type ProductFact = {
  label: string;
  value: string;
};

export type MethodGuide = {
  title: string;
  description: string;
  recipe: string;
};

/** Normaliza texto para comparaciones de filtros (sin acentos ni mayúsculas). */
export function normalizeText(value: string | null | undefined): string {
  return (value ?? '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .trim();
}

function firstParam(value: string | string[] | undefined): string | undefined {
  return Array.isArray(value) ? value[0] : value;
}

function cleanParam(value: string | undefined, maxLength = 120): string | null {
  const trimmed = (value ?? '').trim();
  if (!trimmed) {
    return null;
  }
  return trimmed.slice(0, maxLength);
}

/** Resuelve el proceso canónico (Lavado, Honey o Natural). */
export function resolveProceso(raw: string | null | undefined): string | null {
  const normalized = normalizeText(raw);
  if (!normalized) {
    return null;
  }

  return PROCESS_ORDER.find((proceso) => normalizeText(proceso) === normalized) ?? null;
}

/** Lee y sanea los filtros discretos del catálogo desde la URL. */
export function parseProductListParams(
  input: Record<string, string | string[] | undefined>,
): ProductFilters {
  return {
    proceso: resolveProceso(firstParam(input.proceso)),
    tueste: cleanParam(firstParam(input.tueste), 80),
    nota: cleanParam(firstParam(input.nota) ?? firstParam(input.notas), 80),
    busqueda: cleanParam(firstParam(input.busqueda) ?? firstParam(input.q), 120),
  };
}

/** Construye la URL de `/tienda` conservando solo filtros activos. */
export function buildShopHref(filters: Partial<ProductFilters> = {}): string {
  const params = new URLSearchParams();
  const proceso = resolveProceso(filters.proceso);
  const tueste = filters.tueste?.trim();
  const nota = filters.nota?.trim();
  const busqueda = filters.busqueda?.trim();

  if (proceso) {
    params.set('proceso', proceso);
  }
  if (tueste) {
    params.set('tueste', tueste);
  }
  if (nota) {
    params.set('nota', nota);
  }
  if (busqueda) {
    params.set('busqueda', busqueda);
  }

  const query = params.toString();
  return query ? `/tienda?${query}` : '/tienda';
}

/** Separa las notas de cata en tokens discretos para el filtro. */
export function extractNoteTokens(notasCata: string | null | undefined): string[] {
  const raw = (notasCata ?? '').trim();
  if (!raw) {
    return [];
  }

  const seen = new Set<string>();
  const tokens: string[] = [];
  for (const part of raw.split(/[,;·•|/\n]+/)) {
    const token = part.replace(/\.+$/, '').trim();
    if (!token) {
      continue;
    }
    const key = normalizeText(token);
    if (!key || seen.has(key)) {
      continue;
    }
    seen.add(key);
    tokens.push(token);
  }

  return tokens;
}

/** Opciones de filtro disponibles en el catálogo publicado. */
export function getFilterOptions(products: readonly PublicProduct[]): ProductFilterOptions {
  const processCounts = new Map<string, { label: string; count: number }>();
  const roastCounts = new Map<string, { label: string; count: number }>();
  const noteCounts = new Map<string, { label: string; count: number }>();

  for (const product of products) {
    const proceso = product.proceso?.trim();
    if (proceso) {
      const key = normalizeText(proceso);
      const current = processCounts.get(key);
      processCounts.set(key, {
        label: current?.label ?? proceso,
        count: (current?.count ?? 0) + 1,
      });
    }

    const tueste = product.tueste?.trim();
    if (tueste) {
      const key = normalizeText(tueste);
      const current = roastCounts.get(key);
      roastCounts.set(key, {
        label: current?.label ?? tueste,
        count: (current?.count ?? 0) + 1,
      });
    }

    for (const token of extractNoteTokens(product.notasCata)) {
      const key = normalizeText(token);
      const current = noteCounts.get(key);
      noteCounts.set(key, {
        label: current?.label ?? token,
        count: (current?.count ?? 0) + 1,
      });
    }
  }

  const byFrequency = (a: { label: string; count: number }, b: { label: string; count: number }) =>
    b.count - a.count || a.label.localeCompare(b.label, 'es');

  const procesos = [...processCounts.values()]
    .sort((a, b) => {
      const aIndex = PROCESS_ORDER.findIndex((item) => normalizeText(item) === normalizeText(a.label));
      const bIndex = PROCESS_ORDER.findIndex((item) => normalizeText(item) === normalizeText(b.label));
      const safeA = aIndex === -1 ? PROCESS_ORDER.length : aIndex;
      const safeB = bIndex === -1 ? PROCESS_ORDER.length : bIndex;
      return safeA - safeB || byFrequency(a, b);
    })
    .map((item) => item.label);

  const tuestes = [...roastCounts.values()].sort(byFrequency).map((item) => item.label);

  const notas = [...noteCounts.values()]
    .sort(byFrequency)
    .slice(0, 12)
    .map((item) => item.label);

  return { procesos, tuestes, notas };
}

function matchesSearch(product: PublicProduct, busqueda: string): boolean {
  const terms = normalizeText(busqueda).split(/\s+/).filter(Boolean);
  if (terms.length === 0) {
    return true;
  }

  const haystack = normalizeText(
    [
      product.nombre,
      product.tituloEditorial,
      product.resumen,
      product.notasCata,
      product.finca,
      product.region,
      product.variedadTexto,
      product.proceso,
      product.tueste,
      product.cosecha,
      product.productorPublico,
    ]
      .filter(Boolean)
      .join(' '),
  );

  return terms.every((term) => haystack.includes(term));
}

/** Aplica los filtros discretos y la búsqueda sobre el catálogo ya cargado. */
export function filterProducts(
  products: readonly PublicProduct[],
  filters: Partial<ProductFilters>,
): PublicProduct[] {
  const proceso = filters.proceso ? normalizeText(filters.proceso) : '';
  const tueste = filters.tueste ? normalizeText(filters.tueste) : '';
  const nota = filters.nota ? normalizeText(filters.nota) : '';
  const busqueda = filters.busqueda?.trim() ?? '';

  return products.filter((product) => {
    if (proceso && normalizeText(product.proceso) !== proceso) {
      return false;
    }

    if (tueste && normalizeText(product.tueste) !== tueste) {
      return false;
    }

    if (nota) {
      const tokens = extractNoteTokens(product.notasCata).map(normalizeText);
      const matchesToken = tokens.includes(nota);
      const matchesPhrase = normalizeText(product.notasCata).includes(nota);
      if (!matchesToken && !matchesPhrase) {
        return false;
      }
    }

    if (busqueda && !matchesSearch(product, busqueda)) {
      return false;
    }

    return true;
  });
}

/** Variantes activas y con precio válido del producto. */
export function getActiveVariants(product: PublicProduct): PublicProductVariant[] {
  return (product.variantes ?? []).filter(
    (variant) => variant.activo && variant.presentacionGramos > 0 && variant.precio > 0,
  );
}

/** Precio "desde" del producto según variantes activas o el valor de la API. */
export function getProductPrice(product: PublicProduct): number | null {
  if (typeof product.precioDesde === 'number' && Number.isFinite(product.precioDesde)) {
    return product.precioDesde;
  }

  const prices = getActiveVariants(product).map((variant) => variant.precio);
  return prices.length > 0 ? Math.min(...prices) : null;
}

/** Gramajes visibles en la ficha: 250/340/500 g más cualquier extra de la API. */
export function getSizeOptions(variants: readonly PublicProductVariant[]): number[] {
  const sizes = new Set<number>([...BASE_PRODUCT_SIZES]);
  for (const variant of variants) {
    if (variant.presentacionGramos > 0) {
      sizes.add(variant.presentacionGramos);
    }
  }
  return [...sizes].sort((a, b) => a - b);
}

export function findVariant(
  variants: readonly PublicProductVariant[],
  presentacionGramos: number,
  molienda: MoliendaPublica,
): PublicProductVariant | undefined {
  return variants.find(
    (variant) =>
      variant.presentacionGramos === presentacionGramos && variant.molienda === molienda,
  );
}

export function hasSize(variants: readonly PublicProductVariant[], presentacionGramos: number): boolean {
  return variants.some((variant) => variant.presentacionGramos === presentacionGramos);
}

export function hasGrind(
  variants: readonly PublicProductVariant[],
  presentacionGramos: number,
  molienda: MoliendaPublica,
): boolean {
  return Boolean(findVariant(variants, presentacionGramos, molienda));
}

function grindOrder(molienda: string): number {
  const index = GRIND_OPTIONS.findIndex((option) => option.value === molienda);
  return index === -1 ? GRIND_OPTIONS.length : index;
}

function sizeOrder(presentacionGramos: number): number {
  const known = [...BASE_PRODUCT_SIZES, ...EXTRA_PRODUCT_SIZES] as readonly number[];
  const index = known.indexOf(presentacionGramos);
  return index === -1 ? known.length : index;
}

/** Selección inicial: prefiere una variante con stock y grano entero. */
export function resolveDefaultSelection(
  product: PublicProduct,
): { presentacionGramos: number; molienda: MoliendaPublica } | null {
  const variants = getActiveVariants(product);
  if (variants.length === 0) {
    return null;
  }

  const sorted = [...variants].sort(
    (a, b) =>
      sizeOrder(a.presentacionGramos) - sizeOrder(b.presentacionGramos) ||
      grindOrder(a.molienda) - grindOrder(b.molienda),
  );
  const chosen = sorted.find((variant) => variant.stockPublico > 0) ?? sorted[0];

  return {
    presentacionGramos: chosen.presentacionGramos,
    molienda: chosen.molienda,
  };
}

/** Al cambiar de gramaje, conserva la molienda si existe o elige la mejor disponible. */
export function resolveGrindForSize(
  variants: readonly PublicProductVariant[],
  presentacionGramos: number,
  preferred?: MoliendaPublica | null,
): MoliendaPublica | null {
  const candidates = variants.filter(
    (variant) => variant.presentacionGramos === presentacionGramos,
  );
  if (candidates.length === 0) {
    return null;
  }

  if (preferred && candidates.some((variant) => variant.molienda === preferred)) {
    return preferred;
  }

  const sorted = [...candidates].sort(
    (a, b) =>
      Number(b.stockPublico > 0) - Number(a.stockPublico > 0) ||
      grindOrder(a.molienda) - grindOrder(b.molienda),
  );
  return sorted[0].molienda;
}

export function getGrindLabel(molienda: string | null | undefined): string {
  return GRIND_OPTIONS.find((option) => option.value === molienda)?.label ?? 'Grano entero';
}

export function formatAltitude(alturaMsnm: number | null | undefined): string | null {
  if (typeof alturaMsnm !== 'number' || !Number.isFinite(alturaMsnm) || alturaMsnm <= 0) {
    return null;
  }

  return `${new Intl.NumberFormat('es-CO', { maximumFractionDigits: 0 }).format(alturaMsnm)} msnm`;
}

/** Ficha de origen y cata mostrada en la columna derecha. */
export function getProductFacts(product: PublicProduct): ProductFact[] {
  const facts: ProductFact[] = [];

  if (product.region?.trim()) {
    facts.push({ label: 'Origen', value: product.region.trim() });
  }
  if (product.finca?.trim()) {
    facts.push({ label: 'Finca', value: product.finca.trim() });
  }
  const altitude = formatAltitude(product.alturaMsnm);
  if (altitude) {
    facts.push({ label: 'Altura', value: altitude });
  }
  if (product.variedadTexto?.trim()) {
    facts.push({ label: 'Variedad', value: product.variedadTexto.trim() });
  }
  if (product.cosecha?.trim()) {
    facts.push({ label: 'Cosecha', value: product.cosecha.trim() });
  }
  facts.push({ label: 'Proceso', value: product.proceso?.trim() || 'Origen' });
  if (product.tueste?.trim()) {
    facts.push({ label: 'Tueste', value: product.tueste.trim() });
  }
  if (product.productorPublico?.trim()) {
    facts.push({ label: 'Productor', value: product.productorPublico.trim() });
  }

  return facts;
}

const PROCESS_ART: Record<string, { src: string; alt: string; caption: string }> = {
  Lavado: {
    src: '/brand/editorial/cosecha.svg',
    alt: 'Cerezas de café maduras en la rama durante la cosecha',
    caption: 'Cosecha selectiva de cerezas maduras',
  },
  Honey: {
    src: '/brand/editorial/finca.svg',
    alt: 'Finca cafetera entre montañas con beneficio y secado al sol',
    caption: 'Finca y beneficio del microlote',
  },
  Natural: {
    src: '/brand/editorial/territorio.svg',
    alt: 'Mapa editorial del relieve y las quebradas del territorio cafetero',
    caption: 'Territorio y relieve de origen',
  },
};

const DEFAULT_PROCESS_ART = {
  src: '/brand/editorial/hero-montana.svg',
  alt: 'Montañas cafeteras al amanecer con un sol cálido sobre la cordillera',
  caption: 'Paisaje de montaña del microlote',
};

/** Galería editorial del microlote: portada por proceso, tueste y taza. */
export function getProductGallery(
  product: Pick<PublicProduct, 'proceso' | 'nombre' | 'finca' | 'region'>,
): ProductImage[] {
  const processArt = PROCESS_ART[product.proceso] ?? DEFAULT_PROCESS_ART;
  const origin = [product.finca, product.region].filter(Boolean).join(' · ');
  const originSuffix = origin ? ` (${origin})` : '';

  return [
    {
      src: processArt.src,
      alt: `${processArt.alt} — ${product.nombre}${originSuffix}`,
      caption: processArt.caption,
      credit: 'Ilustración editorial · Grieta Café',
    },
    {
      src: '/brand/editorial/tueste.svg',
      alt: `Tambor de tostión y granos de café del microlote ${product.nombre}`,
      caption: 'Tueste de autor',
      credit: 'Ilustración editorial · Grieta Café',
    },
    {
      src: '/brand/editorial/galeria-taza.svg',
      alt: `Taza de café recién preparada con el microlote ${product.nombre}`,
      caption: 'La taza servida',
      credit: 'Ilustración editorial · Grieta Café',
    },
  ];
}

function collectStoryText(value: unknown, output: string[]): void {
  if (typeof value === 'string') {
    const text = value.trim();
    if (text) {
      output.push(text);
    }
    return;
  }

  if (Array.isArray(value)) {
    for (const item of value) {
      collectStoryText(item, output);
    }
    return;
  }

  if (value && typeof value === 'object') {
    const record = value as Record<string, unknown>;
    const tipo = typeof record.tipo === 'string' ? record.tipo.toLowerCase() : '';
    if (tipo === 'cita') {
      const texto = typeof record.texto === 'string' ? record.texto.trim() : '';
      const autor = typeof record.autor === 'string' ? record.autor.trim() : '';
      if (texto) {
        output.push(autor ? `«${texto}» — ${autor}` : `«${texto}»`);
      }
      return;
    }

    if (typeof record.texto === 'string') {
      collectStoryText(record.texto, output);
      return;
    }

    for (const key of ['bloques', 'Bloques', 'parrafos', 'Parrafos', 'items', 'Items']) {
      if (key in record) {
        collectStoryText(record[key], output);
        return;
      }
    }
  }
}

/**
 * La `Historia` del producto puede llegar como texto plano o como JSON de
 * bloques (mismo formato editorial de las historias). Devuelve párrafos listos
 * para renderizar, con un respaldo de marca si el campo viene vacío.
 */
export function getProductStoryParagraphs(product: PublicProduct): string[] {
  const raw = product.historia?.trim();
  if (raw) {
    if (raw.startsWith('{') || raw.startsWith('[')) {
      try {
        const parsed: unknown = JSON.parse(raw);
        const collected: string[] = [];
        collectStoryText(parsed, collected);
        if (collected.length > 0) {
          return collected;
        }
      } catch {
        // No es JSON válido: se usa como texto plano.
      }
    }

    const paragraphs = raw
      .split(/\n{2,}|\r\n\r\n/)
      .map((paragraph) => paragraph.trim())
      .filter(Boolean);
    if (paragraphs.length > 0) {
      return paragraphs;
    }
  }

  const fallback: string[] = [];
  if (product.resumen?.trim()) {
    fallback.push(product.resumen.trim());
  }
  fallback.push(getProcessDetails(product.proceso).detail);
  return fallback;
}

const METHOD_GUIDES: Record<string, MethodGuide> = {
  GranoEntero: {
    title: 'Grano entero',
    description:
      'Conserva el aroma por más tiempo. Muele justo antes de preparar y ajusta la molienda al método que elijas.',
    recipe: 'Muele al momento · guarda en lugar seco y lejos de la luz',
  },
  V60: {
    title: 'V60',
    description:
      'Un filtro cónico que resalta la claridad y las notas florales o cítricas del microlote.',
    recipe: '15 g · 250 ml · 92–94 °C · 2:30–3:00 min',
  },
  PrensaFrancesa: {
    title: 'Prensa francesa',
    description:
      'Inmersión total que construye cuerpo y dulzor, ideal para procesos honey y naturales.',
    recipe: '18 g · 300 ml · 92 °C · 4 min',
  },
  Espresso: {
    title: 'Espresso',
    description:
      'Extracción corta y concentrada. Busca un flujo estable y ajusta el molido según la taza.',
    recipe: '18 g · 36–40 g en taza · 25–30 s',
  },
  Moka: {
    title: 'Moka',
    description:
      'Una taza intensa y cálida. Mantén el fuego bajo para evitar amargores y disfrutar el dulzor.',
    recipe: '16 g · 200 ml · fuego medio-bajo',
  },
  Aeropress: {
    title: 'Aeropress',
    description:
      'Versátil y limpia: permite jugar con temperatura y tiempo sin perder el carácter del lote.',
    recipe: '15 g · 220 ml · 85–90 °C · 1:30 min',
  },
  Greca: {
    title: 'Greca',
    description:
      'Preparación tradicional de cuerpo generoso. Retira del fuego antes de que hierva para cuidar las notas.',
    recipe: '16 g · 220 ml · agua a punto de hervir',
  },
};

export function getMethodGuide(molienda: string | null | undefined): MethodGuide {
  return METHOD_GUIDES[molienda ?? ''] ?? METHOD_GUIDES.GranoEntero;
}

export function getOrderedGrindOptions(): ReadonlyArray<{
  value: MoliendaPublica;
  label: string;
}> {
  return GRIND_OPTIONS;
}
