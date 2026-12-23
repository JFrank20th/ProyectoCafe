/** DTOs públicos de `pc-api` (`/api/public/v1/*`). */

export type ProcesoPublico = 'Lavado' | 'Honey' | 'Natural' | (string & {});

export type MoliendaPublica =
  | 'GranoEntero'
  | 'V60'
  | 'PrensaFrancesa'
  | 'Espresso'
  | 'Moka'
  | 'Aeropress'
  | 'Greca';

export type PublicProductVariant = {
  productoPublicoVarianteId: number;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precio: number;
  sku: string;
  activo: boolean;
  stockPublico: number;
};

export type PublicProduct = {
  productoPublicoId: number;
  slug: string;
  nombre: string;
  tituloEditorial: string | null;
  resumen: string | null;
  historia: string | null;
  notasCata: string | null;
  alturaMsnm: number | null;
  variedadTexto: string | null;
  proceso: ProcesoPublico;
  cosecha: string | null;
  tueste: string | null;
  finca: string | null;
  region: string | null;
  productorPublico: string | null;
  destacado: boolean;
  orden: number;
  seoTitle: string | null;
  seoDescription: string | null;
  precioDesde: number | null;
  variantes: PublicProductVariant[];
};

export type PublicStorySummary = {
  articuloHistoriaId: number;
  slug: string;
  titulo: string;
  extracto: string | null;
  imagenPortadaId: number | null;
  categoria: string | null;
  tags: string[];
  autor: string | null;
  destacado: boolean;
  publicadoEn: string | null;
  seoTitle: string | null;
  seoDescription: string | null;
};

export type PublicStoryDetail = PublicStorySummary & {
  contenido: unknown;
};

export type PublicSite = {
  tarifaEnvio: number;
  umbralEnvioGratis: number;
  habilitarRecogida: boolean;
  contactoEmail: string | null;
  whatsApp: string | null;
  telefono: string | null;
  instagramUrl: string | null;
  facebookUrl: string | null;
  tikTokUrl: string | null;
  textoLegalPrivacidad: string | null;
  textoLegalTerminos: string | null;
  textoLegalEnvios: string | null;
  seoTituloGlobal: string | null;
  seoDescripcionGlobal: string | null;
};

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
};
