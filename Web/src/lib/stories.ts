import type { PublicStorySummary } from './api/types';

/** Categorías editoriales visibles en el índice de historias. */
export const STORY_CATEGORIES = ['Origen', 'Procesos', 'Cultura', 'Recetas'] as const;

export type StoryCategory = (typeof STORY_CATEGORIES)[number];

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

export type StoryArt = {
  src: string;
  alt: string;
};

const STORY_ART: Record<StoryCategory, StoryArt> = {
  Origen: {
    src: '/brand/editorial/cosecha.svg',
    alt: 'Cerezas de café maduras en la rama durante la cosecha',
  },
  Procesos: {
    src: '/brand/editorial/tueste.svg',
    alt: 'Tambor de tostión con granos de café y calor ámbar',
  },
  Cultura: {
    src: '/brand/editorial/galeria-manos.svg',
    alt: 'Manos recogiendo cerezas de café maduras',
  },
  Recetas: {
    src: '/brand/editorial/galeria-taza.svg',
    alt: 'Taza de café recién colado con vapor',
  },
};

const DEFAULT_STORY_ART: StoryArt = {
  src: '/brand/editorial/territorio.svg',
  alt: 'Mapa editorial del relieve y las quebradas del territorio cafetero',
};

/** Normaliza una categoría recibida por query o API a una de las cuatro oficiales. */
export function resolveStoryCategory(raw: string | null | undefined): StoryCategory | null {
  const normalized = (raw ?? '').trim().toLowerCase();
  if (!normalized) {
    return null;
  }

  return STORY_CATEGORIES.find((category) => category.toLowerCase() === normalized) ?? null;
}

export function getStoryArt(category: string | null | undefined): StoryArt {
  const resolved = resolveStoryCategory(category);
  return resolved ? STORY_ART[resolved] : DEFAULT_STORY_ART;
}

export type StoryListParams = {
  page: number;
  categoria: StoryCategory | null;
};

function firstParam(value: string | string[] | undefined): string | undefined {
  return Array.isArray(value) ? value[0] : value;
}

/** Lee `categoria` y `pagina` de los search params con saneamiento. */
export function parseStoryListParams(
  input: Record<string, string | string[] | undefined>,
): StoryListParams {
  const rawPage = Number.parseInt(firstParam(input.pagina) ?? firstParam(input.page) ?? '1', 10);
  const page = Number.isFinite(rawPage) && rawPage > 0 ? Math.min(rawPage, 9999) : 1;
  const categoria = resolveStoryCategory(firstParam(input.categoria));

  return { page, categoria };
}

export function buildStoriesHref({
  categoria,
  page,
}: {
  categoria?: string | null;
  page?: number;
}): string {
  const params = new URLSearchParams();
  const resolved = resolveStoryCategory(categoria);
  if (resolved) {
    params.set('categoria', resolved);
  }
  if (page && page > 1) {
    params.set('pagina', String(Math.floor(page)));
  }
  const query = params.toString();
  return query ? `/historias?${query}` : '/historias';
}

export type PaginationItem = number | 'ellipsis';

/** Ventana compacta de páginas para la paginación accesible del índice. */
export function getPaginationItems(current: number, totalPages: number): PaginationItem[] {
  const total = Math.max(0, Math.floor(totalPages));
  if (total <= 1) {
    return total === 1 ? [1] : [];
  }
  if (total <= 5) {
    return Array.from({ length: total }, (_, index) => index + 1);
  }

  const safeCurrent = Math.min(Math.max(Math.floor(current), 1), total);
  const pages = new Set<number>([1, total, safeCurrent - 1, safeCurrent, safeCurrent + 1]);
  const sorted = [...pages].filter((page) => page >= 1 && page <= total).sort((a, b) => a - b);

  const items: PaginationItem[] = [];
  let previous: number | null = null;
  for (const page of sorted) {
    if (previous !== null && page - previous > 1) {
      items.push('ellipsis');
    }
    items.push(page);
    previous = page;
  }
  return items;
}

/** Prioriza historias de la misma categoría y completa con las más recientes. */
export function getRelatedStories(
  current: Pick<PublicStorySummary, 'slug' | 'categoria'>,
  candidates: readonly PublicStorySummary[],
  limit = 3,
): PublicStorySummary[] {
  const currentSlug = current.slug?.trim().toLowerCase();
  const currentCategory = current.categoria?.trim().toLowerCase() ?? '';
  const seen = new Set<string>();
  if (currentSlug) {
    seen.add(currentSlug);
  }

  const sameCategory: PublicStorySummary[] = [];
  const rest: PublicStorySummary[] = [];

  for (const candidate of candidates) {
    const slug = candidate.slug?.trim().toLowerCase();
    if (!slug || seen.has(slug)) {
      continue;
    }
    seen.add(slug);

    const candidateCategory = candidate.categoria?.trim().toLowerCase() ?? '';
    if (currentCategory && candidateCategory === currentCategory) {
      sameCategory.push(candidate);
    } else {
      rest.push(candidate);
    }
  }

  return [...sameCategory, ...rest].slice(0, Math.max(0, limit));
}

function asRecord(value: unknown): Record<string, unknown> | null {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : null;
}

function readString(record: Record<string, unknown>, keys: string[]): string {
  for (const key of keys) {
    const value = record[key];
    if (typeof value === 'string') {
      return value;
    }
  }
  return '';
}

function readNumber(record: Record<string, unknown>, keys: string[]): number | undefined {
  for (const key of keys) {
    const value = record[key];
    if (typeof value === 'number' && Number.isFinite(value)) {
      return value;
    }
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
  if (!record) {
    return null;
  }

  const url = readString(record, ['url', 'Url', 'src', 'imagen']).trim();
  if (!url) {
    return null;
  }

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

/**
 * Normaliza el JSON de bloques tipados que viene de la API (`Contenido`).
 * Acepta camelCase/PascalCase y descarta bloques vacíos o desconocidos.
 */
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
    if (record && Array.isArray(record.bloques)) {
      list = record.bloques;
    } else if (record && Array.isArray(record.Bloques)) {
      list = record.Bloques;
    } else {
      return [];
    }
  }

  const blocks: StoryBlock[] = [];
  for (const item of list as unknown[]) {
    const record = asRecord(item);
    if (!record) {
      continue;
    }

    const tipo = readString(record, ['tipo', 'Tipo']).trim().toLowerCase();
    if (tipo === 'parrafo') {
      const texto = readString(record, ['texto', 'Texto']).trim();
      if (texto) {
        blocks.push({ tipo: 'parrafo', texto });
      }
    } else if (tipo === 'imagen') {
      const image = normalizeImageRef(record);
      if (image) {
        blocks.push({ tipo: 'imagen', ...image });
      }
    } else if (tipo === 'cita') {
      const texto = readString(record, ['texto', 'Texto']).trim();
      if (texto) {
        const autor = readString(record, ['autor', 'Autor']).trim();
        blocks.push({ tipo: 'cita', texto, ...(autor ? { autor } : {}) });
      }
    } else if (tipo === 'galeria') {
      const rawImages = record.imagenes ?? record.Imagenes ?? record.items ?? record.Items;
      const imagenes = Array.isArray(rawImages)
        ? rawImages
            .map(normalizeImageRef)
            .filter((entry): entry is StoryImageRef => entry !== null)
        : [];
      if (imagenes.length > 0) {
        blocks.push({ tipo: 'galeria', imagenes });
      }
    } else if (tipo === 'datos') {
      const titulo = readString(record, ['titulo', 'Titulo']).trim();
      const rawItems = record.items ?? record.Items ?? record.datos ?? record.Datos;
      const items = Array.isArray(rawItems)
        ? rawItems
            .map((entry) => {
              const itemRecord = asRecord(entry);
              if (!itemRecord) {
                return null;
              }
              const etiqueta = readString(itemRecord, ['etiqueta', 'Etiqueta', 'label']).trim();
              const valor = readString(itemRecord, ['valor', 'Valor', 'value']).trim();
              return etiqueta || valor ? { etiqueta, valor } : null;
            })
            .filter((entry): entry is StoryDataItem => entry !== null)
        : [];

      if (titulo || items.length > 0) {
        blocks.push({ tipo: 'datos', ...(titulo ? { titulo } : {}), items });
      }
    }
  }

  return blocks;
}

/** Solo se optimizan rutas locales y blobs del contenedor público `web-media`. */
export function isOptimizableImageSrc(src: string): boolean {
  const value = src.trim();
  if (!value) {
    return false;
  }
  if (value.startsWith('/') && !value.startsWith('//')) {
    return true;
  }
  return /^https:\/\/[a-z0-9-]+\.blob\.core\.windows\.net\/web-media\//i.test(value);
}

export function isSvgImageSrc(src: string): boolean {
  return /\.svg($|\?)/i.test(src.trim());
}
