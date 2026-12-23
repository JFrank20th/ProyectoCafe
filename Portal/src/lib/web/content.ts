import type {
  AdminProductDto,
  AdminStoryDto,
  EstadoContenidoPublico,
  MoliendaPublica,
  ProcesoPublicoCafe,
  UpsertProductRequest,
  UpsertStoryRequest,
} from '@/lib/web/types';

export {
  ESTADOS_CONTENIDO,
  MOLIENDAS,
  PRESENTACIONES_PERMITIDAS,
  PROCESOS,
} from '@/lib/web/types';

export const WEB_SLUG_PATTERN = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;

export function isValidWebSlug(value: string): boolean {
  const normalized = (value ?? '').trim();
  return normalized.length > 0 && normalized.length <= 120 && WEB_SLUG_PATTERN.test(normalized);
}

export function estadoContenidoKey(estado: EstadoContenidoPublico): string {
  switch (estado) {
    case 'Publicado':
      return 'statusPublicado';
    case 'Archivado':
      return 'statusArchivado';
    default:
      return 'statusBorrador';
  }
}

export function estadoContenidoColor(
  estado: EstadoContenidoPublico,
): 'default' | 'success' | 'warning' {
  switch (estado) {
    case 'Publicado':
      return 'success';
    case 'Archivado':
      return 'warning';
    default:
      return 'default';
  }
}

export function procesoKey(proceso: ProcesoPublicoCafe): string {
  switch (proceso) {
    case 'Honey':
      return 'procesoHoney';
    case 'Natural':
      return 'procesoNatural';
    default:
      return 'procesoLavado';
  }
}

export function moliendaKey(molienda: MoliendaPublica): string {
  switch (molienda) {
    case 'V60':
      return 'moliendaV60';
    case 'PrensaFrancesa':
      return 'moliendaPrensaFrancesa';
    case 'Espresso':
      return 'moliendaEspresso';
    case 'Moka':
      return 'moliendaMoka';
    case 'Aeropress':
      return 'moliendaAeropress';
    case 'Greca':
      return 'moliendaGreca';
    default:
      return 'moliendaGranoEntero';
  }
}

export function formatCop(locale: string, value: number): string {
  try {
    return new Intl.NumberFormat(locale || 'es-CO', {
      style: 'currency',
      currency: 'COP',
      maximumFractionDigits: 0,
    }).format(value);
  } catch {
    return `$${Math.round(value).toLocaleString('es-CO')}`;
  }
}

export function formatWebDate(locale: string, value: string | null | undefined): string {
  if (!value) return '—';
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) return value;
  try {
    return new Intl.DateTimeFormat(locale || 'es-CO', {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
    }).format(parsed);
  } catch {
    return parsed.toISOString().slice(0, 10);
  }
}

export function toDateTimeLocalValue(value: string | null | undefined): string {
  if (!value) return '';
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) return '';
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${parsed.getFullYear()}-${pad(parsed.getMonth() + 1)}-${pad(parsed.getDate())}T${pad(
    parsed.getHours(),
  )}:${pad(parsed.getMinutes())}`;
}

export function fromDateTimeLocalValue(value: string): string | null {
  const normalized = (value ?? '').trim();
  if (!normalized) return null;
  const parsed = new Date(normalized);
  return Number.isNaN(parsed.getTime()) ? null : parsed.toISOString();
}

/* -------------------------------------------------------------------------- */
/* Productos                                                                  */
/* -------------------------------------------------------------------------- */

export type ProductVariantFormValues = {
  key: string;
  productoPublicoVarianteId?: number | null;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precio: string;
  sku: string;
  activo: boolean;
  stockPublico: string;
};

export type ProductFormValues = {
  nombre: string;
  slug: string;
  tituloEditorial: string;
  resumen: string;
  historia: string;
  notasCata: string;
  alturaMsnm: string;
  variedadTexto: string;
  proceso: ProcesoPublicoCafe;
  cosecha: string;
  tueste: string;
  finca: string;
  region: string;
  productorPublico: string;
  loteCafeId: string;
  estado: EstadoContenidoPublico;
  destacado: boolean;
  orden: string;
  seoTitle: string;
  seoDescription: string;
  variantes: ProductVariantFormValues[];
};

let variantKeySeed = 0;

export function newVariantKey(): string {
  variantKeySeed += 1;
  return `variant-${Date.now()}-${variantKeySeed}`;
}

export function createEmptyVariant(gramaje = 250): ProductVariantFormValues {
  return {
    key: newVariantKey(),
    productoPublicoVarianteId: null,
    presentacionGramos: gramaje,
    molienda: 'GranoEntero',
    precio: '',
    sku: '',
    activo: true,
    stockPublico: '0',
  };
}

export function emptyProductFormValues(): ProductFormValues {
  return {
    nombre: '',
    slug: '',
    tituloEditorial: '',
    resumen: '',
    historia: '',
    notasCata: '',
    alturaMsnm: '',
    variedadTexto: '',
    proceso: 'Lavado',
    cosecha: '',
    tueste: '',
    finca: '',
    region: '',
    productorPublico: '',
    loteCafeId: '',
    estado: 'Borrador',
    destacado: false,
    orden: '0',
    seoTitle: '',
    seoDescription: '',
    variantes: [createEmptyVariant(250)],
  };
}

export function productToFormValues(product: AdminProductDto): ProductFormValues {
  return {
    nombre: product.nombre ?? '',
    slug: product.slug ?? '',
    tituloEditorial: product.tituloEditorial ?? '',
    resumen: product.resumen ?? '',
    historia: product.historia ?? '',
    notasCata: product.notasCata ?? '',
    alturaMsnm: product.alturaMsnm == null ? '' : String(product.alturaMsnm),
    variedadTexto: product.variedadTexto ?? '',
    proceso: product.proceso ?? 'Lavado',
    cosecha: product.cosecha ?? '',
    tueste: product.tueste ?? '',
    finca: product.finca ?? '',
    region: product.region ?? '',
    productorPublico: product.productorPublico ?? '',
    loteCafeId: product.loteCafeId == null ? '' : String(product.loteCafeId),
    estado: product.estado ?? 'Borrador',
    destacado: Boolean(product.destacado),
    orden: String(product.orden ?? 0),
    seoTitle: product.seoTitle ?? '',
    seoDescription: product.seoDescription ?? '',
    variantes: (product.variantes ?? []).map((variant) => ({
      key: `variant-${variant.productoPublicoVarianteId}`,
      productoPublicoVarianteId: variant.productoPublicoVarianteId,
      presentacionGramos: variant.presentacionGramos,
      molienda: variant.molienda,
      precio: String(variant.precio),
      sku: variant.sku ?? '',
      activo: Boolean(variant.activo),
      stockPublico: String(variant.stockPublico ?? 0),
    })),
  };
}

function cleanOptional(value: string): string | null {
  const normalized = (value ?? '').trim();
  return normalized.length > 0 ? normalized : null;
}

function parseDecimal(value: string): number {
  const normalized = (value ?? '').trim().replace(',', '.');
  if (!normalized) return Number.NaN;
  return Number(normalized);
}

function parseInteger(value: string): number {
  const normalized = (value ?? '').trim();
  if (!normalized) return Number.NaN;
  return Number(normalized);
}

export function validateProductForm(values: ProductFormValues): string[] {
  const errors: string[] = [];
  const add = (key: string) => {
    if (!errors.includes(key)) errors.push(key);
  };

  if (!(values.nombre ?? '').trim()) add('validationNameRequired');
  if (!(values.slug ?? '').trim()) add('validationSlugRequired');
  else if (!isValidWebSlug(values.slug)) add('validationSlugFormat');

  const altura = (values.alturaMsnm ?? '').trim();
  if (altura) {
    const parsed = parseInteger(altura);
    if (!Number.isInteger(parsed) || parsed < 0 || parsed > 9000) add('validationAltura');
  }

  const orden = (values.orden ?? '').trim();
  if (orden) {
    const parsed = parseInteger(orden);
    if (!Number.isInteger(parsed) || parsed < 0) add('validationOrden');
  }

  if (values.variantes.length === 0) {
    add('validationVariantsRequired');
  }

  const combinations = new Set<string>();
  const skus = new Set<string>();
  for (const variant of values.variantes) {
    if (![250, 340, 500, 1000].includes(variant.presentacionGramos)) {
      add('validationVariantGramaje');
    }

    const precio = parseDecimal(variant.precio);
    if (!Number.isFinite(precio) || precio <= 0) add('validationVariantPrice');

    const sku = (variant.sku ?? '').trim();
    if (!sku || sku.length > 60) add('validationVariantSku');
    else {
      const normalizedSku = sku.toLowerCase();
      if (skus.has(normalizedSku)) add('validationVariantSkuDuplicate');
      skus.add(normalizedSku);
    }

    const stock = parseInteger(variant.stockPublico || '0');
    if (!Number.isInteger(stock) || stock < 0) add('validationVariantStock');

    const combination = `${variant.presentacionGramos}:${variant.molienda}`;
    if (combinations.has(combination)) add('validationVariantDuplicate');
    combinations.add(combination);
  }

  return errors;
}

export function buildProductPayload(values: ProductFormValues): UpsertProductRequest {
  const altura = (values.alturaMsnm ?? '').trim();
  const lote = (values.loteCafeId ?? '').trim();
  const orden = (values.orden ?? '').trim();

  return {
    slug: (values.slug ?? '').trim().toLowerCase(),
    nombre: (values.nombre ?? '').trim(),
    tituloEditorial: cleanOptional(values.tituloEditorial),
    resumen: cleanOptional(values.resumen),
    historia: cleanOptional(values.historia),
    notasCata: cleanOptional(values.notasCata),
    alturaMsnm: altura ? Math.trunc(parseInteger(altura)) : null,
    variedadTexto: cleanOptional(values.variedadTexto),
    proceso: values.proceso,
    cosecha: cleanOptional(values.cosecha),
    tueste: cleanOptional(values.tueste),
    finca: cleanOptional(values.finca),
    region: cleanOptional(values.region),
    productorPublico: cleanOptional(values.productorPublico),
    loteCafeId: lote ? Math.trunc(parseInteger(lote)) : null,
    estado: values.estado,
    destacado: values.destacado,
    orden: orden ? Math.trunc(parseInteger(orden)) : 0,
    seoTitle: cleanOptional(values.seoTitle),
    seoDescription: cleanOptional(values.seoDescription),
    variantes: values.variantes.map((variant) => ({
      productoPublicoVarianteId: variant.productoPublicoVarianteId ?? undefined,
      presentacionGramos: variant.presentacionGramos,
      molienda: variant.molienda,
      precio: parseDecimal(variant.precio),
      sku: (variant.sku ?? '').trim(),
      activo: variant.activo,
      stockPublico: Math.trunc(parseInteger(variant.stockPublico || '0')),
    })),
  };
}

export function productVariantPriceFrom(variants: readonly ProductVariantFormValues[]): number | null {
  const prices = variants
    .filter((variant) => variant.activo)
    .map((variant) => parseDecimal(variant.precio))
    .filter((price) => Number.isFinite(price) && price > 0);
  return prices.length > 0 ? Math.min(...prices) : null;
}

export function productVariantTotalStock(
  variants: readonly ProductVariantFormValues[],
): number {
  return variants
    .filter((variant) => variant.activo)
    .reduce((total, variant) => {
      const stock = parseInteger(variant.stockPublico || '0');
      return total + (Number.isFinite(stock) && stock > 0 ? stock : 0);
    }, 0);
}

export function productMinPrice(product: AdminProductDto): number | null {
  const prices = (product.variantes ?? [])
    .filter((variant) => variant.activo)
    .map((variant) => variant.precio)
    .filter((price) => Number.isFinite(price) && price > 0);
  return prices.length > 0 ? Math.min(...prices) : null;
}

export function productTotalStock(product: AdminProductDto): number {
  return (product.variantes ?? [])
    .filter((variant) => variant.activo)
    .reduce((total, variant) => total + Math.max(0, variant.stockPublico ?? 0), 0);
}

export function filterAdminProducts(
  products: readonly AdminProductDto[],
  query: string,
  estado: 'all' | EstadoContenidoPublico,
): AdminProductDto[] {
  const needle = (query ?? '').trim().toLowerCase();
  return products.filter((product) => {
    if (estado !== 'all' && product.estado !== estado) return false;
    if (!needle) return true;
    return (
      product.nombre.toLowerCase().includes(needle) ||
      product.slug.toLowerCase().includes(needle)
    );
  });
}

/* -------------------------------------------------------------------------- */
/* Historias y bloques                                                        */
/* -------------------------------------------------------------------------- */

export type StoryImageRef = {
  url: string;
  alt?: string;
  credito?: string;
  recursoId?: number;
};

export type StoryParagraphBlock = { tipo: 'parrafo'; texto: string };
export type StoryImageBlock = { tipo: 'imagen' } & StoryImageRef;
export type StoryQuoteBlock = { tipo: 'cita'; texto: string; autor?: string };
export type StoryGalleryBlock = { tipo: 'galeria'; imagenes: StoryImageRef[] };
export type StoryDataItem = { etiqueta: string; valor: string };
export type StoryDataBlock = { tipo: 'datos'; titulo?: string; items: StoryDataItem[] };

export type StoryBlock =
  | StoryParagraphBlock
  | StoryImageBlock
  | StoryQuoteBlock
  | StoryGalleryBlock
  | StoryDataBlock;

function asRecord(value: unknown): Record<string, unknown> | null {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : null;
}

function readString(record: Record<string, unknown>, keys: string[]): string {
  for (const key of keys) {
    const value = record[key];
    if (typeof value === 'string') return value;
  }
  return '';
}

function readNumber(record: Record<string, unknown>, keys: string[]): number | undefined {
  for (const key of keys) {
    const value = record[key];
    if (typeof value === 'number' && Number.isFinite(value)) return value;
    if (typeof value === 'string' && value.trim() && Number.isFinite(Number(value))) {
      return Number(value);
    }
  }
  return undefined;
}

function normalizeImageRef(value: unknown): StoryImageRef | null {
  if (typeof value === 'string') {
    const url = value.trim();
    return url ? { url } : null;
  }

  const record = asRecord(value);
  if (!record) return null;
  const url = readString(record, ['url', 'Url', 'src', 'imagen']).trim();
  if (!url) return null;
  const alt = readString(record, ['alt', 'Alt']).trim();
  const credito = readString(record, ['credito', 'Credito', 'credit']).trim();
  const recursoId = readNumber(record, ['recursoId', 'RecursoId', 'recursoMultimediaId']);
  return {
    url,
    ...(alt ? { alt } : {}),
    ...(credito ? { credito } : {}),
    ...(recursoId != null ? { recursoId } : {}),
  };
}

export function normalizeStoryBlocks(raw: unknown): StoryBlock[] {
  let list: unknown = raw;
  if (typeof raw === 'string') {
    try {
      list = JSON.parse(raw) as unknown;
    } catch {
      return [];
    }
  }

  if (!Array.isArray(list)) {
    const record = asRecord(list);
    if (record && Array.isArray(record.bloques)) list = record.bloques;
    else return [];
  }

  const blocks: StoryBlock[] = [];
  for (const item of list as unknown[]) {
    const record = asRecord(item);
    if (!record) continue;
    const tipo = readString(record, ['tipo', 'Tipo']).trim().toLowerCase();
    if (tipo === 'parrafo') {
      blocks.push({ tipo: 'parrafo', texto: readString(record, ['texto', 'Texto']) });
    } else if (tipo === 'imagen') {
      const image = normalizeImageRef(record);
      if (image) blocks.push({ tipo: 'imagen', ...image });
    } else if (tipo === 'cita') {
      const autor = readString(record, ['autor', 'Autor']).trim();
      blocks.push({
        tipo: 'cita',
        texto: readString(record, ['texto', 'Texto']),
        ...(autor ? { autor } : {}),
      });
    } else if (tipo === 'galeria') {
      const rawImages = record.imagenes ?? record.Imagenes ?? record.items ?? record.Items;
      const images = Array.isArray(rawImages)
        ? rawImages
            .map(normalizeImageRef)
            .filter((entry): entry is StoryImageRef => Boolean(entry))
        : [];
      blocks.push({ tipo: 'galeria', imagenes: images });
    } else if (tipo === 'datos') {
      const titulo = readString(record, ['titulo', 'Titulo']).trim();
      const rawItems = record.items ?? record.Items ?? record.datos ?? record.Datos;
      const items = Array.isArray(rawItems)
        ? rawItems
            .map((entry) => {
              const itemRecord = asRecord(entry);
              if (!itemRecord) return null;
              const etiqueta = readString(itemRecord, ['etiqueta', 'Etiqueta', 'label']).trim();
              const valor = readString(itemRecord, ['valor', 'Valor', 'value']).trim();
              return etiqueta || valor ? { etiqueta, valor } : null;
            })
            .filter((entry): entry is StoryDataItem => Boolean(entry))
        : [];
      blocks.push({
        tipo: 'datos',
        ...(titulo ? { titulo } : {}),
        items,
      });
    }
  }

  return blocks;
}

export function serializeStoryBlocks(blocks: readonly StoryBlock[]): StoryBlock[] {
  return blocks.map((block) => {
    switch (block.tipo) {
      case 'parrafo':
        return { tipo: 'parrafo', texto: block.texto };
      case 'imagen':
        return {
          tipo: 'imagen',
          url: block.url,
          ...(block.alt ? { alt: block.alt } : {}),
          ...(block.credito ? { credito: block.credito } : {}),
          ...(block.recursoId != null ? { recursoId: block.recursoId } : {}),
        };
      case 'cita':
        return {
          tipo: 'cita',
          texto: block.texto,
          ...(block.autor ? { autor: block.autor } : {}),
        };
      case 'galeria':
        return {
          tipo: 'galeria',
          imagenes: block.imagenes.map((image) => ({
            url: image.url,
            ...(image.alt ? { alt: image.alt } : {}),
            ...(image.credito ? { credito: image.credito } : {}),
            ...(image.recursoId != null ? { recursoId: image.recursoId } : {}),
          })),
        };
      case 'datos':
        return {
          tipo: 'datos',
          ...(block.titulo ? { titulo: block.titulo } : {}),
          items: block.items.map((item) => ({ etiqueta: item.etiqueta, valor: item.valor })),
        };
    }
  });
}

export function validateStoryBlocks(blocks: readonly StoryBlock[]): string[] {
  const errors: string[] = [];
  const add = (key: string) => {
    if (!errors.includes(key)) errors.push(key);
  };

  for (const block of blocks) {
    switch (block.tipo) {
      case 'parrafo':
        if (!(block.texto ?? '').trim()) add('validationBlockParagraph');
        break;
      case 'imagen':
        if (!(block.url ?? '').trim()) add('validationBlockImage');
        break;
      case 'cita':
        if (!(block.texto ?? '').trim()) add('validationBlockQuote');
        break;
      case 'galeria':
        if (
          block.imagenes.length === 0 ||
          block.imagenes.some((image) => !(image.url ?? '').trim())
        ) {
          add('validationBlockGallery');
        }
        break;
      case 'datos':
        if (
          block.items.length === 0 ||
          block.items.some((item) => !(item.etiqueta ?? '').trim() || !(item.valor ?? '').trim())
        ) {
          add('validationBlockData');
        }
        break;
    }
  }

  return errors;
}

export function parseTags(value: string): string[] {
  const seen = new Set<string>();
  const result: string[] = [];
  for (const raw of (value ?? '').split(',')) {
    const tag = raw.trim();
    if (!tag) continue;
    const key = tag.toLowerCase();
    if (seen.has(key)) continue;
    seen.add(key);
    result.push(tag);
  }
  return result;
}

export function formatTags(tags: readonly string[] | null | undefined): string {
  return (tags ?? []).join(', ');
}

export type StoryFormValues = {
  titulo: string;
  slug: string;
  extracto: string;
  categoria: string;
  autor: string;
  tags: string;
  estado: EstadoContenidoPublico;
  destacado: boolean;
  publicadoEn: string;
  seoTitle: string;
  seoDescription: string;
  imagenPortadaId: number | null;
  contenido: StoryBlock[];
};

export function emptyStoryFormValues(): StoryFormValues {
  return {
    titulo: '',
    slug: '',
    extracto: '',
    categoria: '',
    autor: '',
    tags: '',
    estado: 'Borrador',
    destacado: false,
    publicadoEn: '',
    seoTitle: '',
    seoDescription: '',
    imagenPortadaId: null,
    contenido: [],
  };
}

export function storyToFormValues(story: AdminStoryDto): StoryFormValues {
  return {
    titulo: story.titulo ?? '',
    slug: story.slug ?? '',
    extracto: story.extracto ?? '',
    categoria: story.categoria ?? '',
    autor: story.autor ?? '',
    tags: formatTags(story.tags),
    estado: story.estado ?? 'Borrador',
    destacado: Boolean(story.destacado),
    publicadoEn: toDateTimeLocalValue(story.publicadoEn),
    seoTitle: story.seoTitle ?? '',
    seoDescription: story.seoDescription ?? '',
    imagenPortadaId: story.imagenPortadaId ?? null,
    contenido: normalizeStoryBlocks(story.contenido),
  };
}

export function validateStoryForm(values: StoryFormValues): string[] {
  const errors: string[] = [];
  const add = (key: string) => {
    if (!errors.includes(key)) errors.push(key);
  };

  if (!(values.titulo ?? '').trim()) add('validationTitleRequired');
  if (!(values.slug ?? '').trim()) add('validationSlugRequired');
  else if (!isValidWebSlug(values.slug)) add('validationSlugFormat');

  for (const key of validateStoryBlocks(values.contenido)) add(key);
  return errors;
}

export function buildStoryPayload(values: StoryFormValues): UpsertStoryRequest {
  return {
    slug: (values.slug ?? '').trim().toLowerCase(),
    titulo: (values.titulo ?? '').trim(),
    extracto: cleanOptional(values.extracto),
    contenido: serializeStoryBlocks(values.contenido),
    imagenPortadaId: values.imagenPortadaId,
    categoria: cleanOptional(values.categoria),
    tags: parseTags(values.tags),
    autor: cleanOptional(values.autor),
    estado: values.estado,
    destacado: values.destacado,
    publicadoEn: fromDateTimeLocalValue(values.publicadoEn),
    seoTitle: cleanOptional(values.seoTitle),
    seoDescription: cleanOptional(values.seoDescription),
  };
}

export function filterAdminStories(
  stories: readonly AdminStoryDto[],
  query: string,
  estado: 'all' | EstadoContenidoPublico,
): AdminStoryDto[] {
  const needle = (query ?? '').trim().toLowerCase();
  return stories.filter((story) => {
    if (estado !== 'all' && story.estado !== estado) return false;
    if (!needle) return true;
    return (
      story.titulo.toLowerCase().includes(needle) ||
      story.slug.toLowerCase().includes(needle) ||
      (story.categoria ?? '').toLowerCase().includes(needle)
    );
  });
}
