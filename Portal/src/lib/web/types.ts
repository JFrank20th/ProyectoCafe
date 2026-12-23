export type EstadoContenidoPublico = 'Borrador' | 'Publicado' | 'Archivado';

export type ProcesoPublicoCafe = 'Lavado' | 'Honey' | 'Natural';

export type MoliendaPublica =
  | 'GranoEntero'
  | 'V60'
  | 'PrensaFrancesa'
  | 'Espresso'
  | 'Moka'
  | 'Aeropress'
  | 'Greca';

export const PRESENTACIONES_PERMITIDAS = [250, 340, 500, 1000] as const;

export const MOLIENDAS: readonly MoliendaPublica[] = [
  'GranoEntero',
  'V60',
  'PrensaFrancesa',
  'Espresso',
  'Moka',
  'Aeropress',
  'Greca',
];

export const PROCESOS: readonly ProcesoPublicoCafe[] = ['Lavado', 'Honey', 'Natural'];

export const ESTADOS_CONTENIDO: readonly EstadoContenidoPublico[] = [
  'Borrador',
  'Publicado',
  'Archivado',
];

export type AdminProductVariantDto = {
  productoPublicoVarianteId: number;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precio: number;
  sku: string;
  activo: boolean;
  stockPublico: number;
};

export type AdminProductDto = {
  productoPublicoId: number;
  slug: string;
  nombre: string;
  tituloEditorial?: string | null;
  resumen?: string | null;
  historia?: string | null;
  notasCata?: string | null;
  alturaMsnm?: number | null;
  variedadTexto?: string | null;
  proceso: ProcesoPublicoCafe;
  cosecha?: string | null;
  tueste?: string | null;
  finca?: string | null;
  region?: string | null;
  productorPublico?: string | null;
  loteCafeId?: number | null;
  estado: EstadoContenidoPublico;
  destacado: boolean;
  orden: number;
  seoTitle?: string | null;
  seoDescription?: string | null;
  creadoEn: string;
  actualizadoEn?: string | null;
  variantes: AdminProductVariantDto[];
};

export type UpsertProductVariantRequest = {
  productoPublicoVarianteId?: number | null;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precio: number;
  sku: string;
  activo: boolean;
  stockPublico: number;
};

export type UpsertProductRequest = {
  slug: string;
  nombre: string;
  tituloEditorial: string | null;
  resumen: string | null;
  historia: string | null;
  notasCata: string | null;
  alturaMsnm: number | null;
  variedadTexto: string | null;
  proceso: ProcesoPublicoCafe;
  cosecha: string | null;
  tueste: string | null;
  finca: string | null;
  region: string | null;
  productorPublico: string | null;
  loteCafeId: number | null;
  estado: EstadoContenidoPublico;
  destacado: boolean;
  orden: number;
  seoTitle: string | null;
  seoDescription: string | null;
  variantes: UpsertProductVariantRequest[];
};

export type AdminStoryDto = {
  articuloHistoriaId: number;
  slug: string;
  titulo: string;
  extracto?: string | null;
  contenido: unknown;
  imagenPortadaId?: number | null;
  categoria?: string | null;
  tags: string[];
  autor?: string | null;
  estado: EstadoContenidoPublico;
  destacado: boolean;
  publicadoEn?: string | null;
  seoTitle?: string | null;
  seoDescription?: string | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type UpsertStoryRequest = {
  slug: string;
  titulo: string;
  extracto: string | null;
  contenido: unknown[];
  imagenPortadaId: number | null;
  categoria: string | null;
  tags: string[];
  autor: string | null;
  estado: EstadoContenidoPublico;
  destacado: boolean;
  publicadoEn: string | null;
  seoTitle: string | null;
  seoDescription: string | null;
};

export type MediaVariantDto = {
  recursoMultimediaId: number;
  blobName: string;
  url: string;
  ancho: number;
  alto: number;
  mime: string;
  formato: string;
  alt?: string | null;
  credito?: string | null;
  blurHash?: string | null;
  puntoFocal?: string | null;
};

export type MediaUploadResultDto = {
  hash: string;
  blurHash?: string | null;
  puntoFocal?: string | null;
  anchoOriginal: number;
  altoOriginal: number;
  variantes: MediaVariantDto[];
  og?: MediaVariantDto | null;
};

/* -------------------------------------------------------------------------- */
/* Pedidos públicos                                                           */
/* -------------------------------------------------------------------------- */

export const ESTADOS_PEDIDO = [
  'Nuevo',
  'Confirmado',
  'EnPreparacion',
  'Enviado',
  'Entregado',
  'Cancelado',
] as const;

export type EstadoPedidoPublico = (typeof ESTADOS_PEDIDO)[number];

export const ESTADOS_PAGO = ['Pendiente', 'Pagado', 'Rechazado', 'Reembolsado'] as const;

export type EstadoPagoPedidoPublico = (typeof ESTADOS_PAGO)[number];

export type MetodoEntregaPedido = 'Envio' | 'Recogida';

export type MetodoPagoPedido = 'Contraentrega' | 'Transferencia' | 'CoordinarPorWhatsApp';

export const TIPOS_EVENTO_PEDIDO = [
  'Creacion',
  'CambioEstado',
  'CambioPago',
  'ConversionVenta',
  'NotaInterna',
] as const;

export type TipoEventoPedidoPublico = (typeof TIPOS_EVENTO_PEDIDO)[number];

export type PagedResult<T> = {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
};

export type AdminOrderSummaryDto = {
  pedidoPublicoId: number;
  codigoPublico: string;
  estado: EstadoPedidoPublico;
  estadoPago: EstadoPagoPedidoPublico;
  clienteNombre: string;
  clienteEmail: string;
  clienteTelefono: string;
  moneda: string;
  total: number;
  ventaId?: number | null;
  creadoEn: string;
  actualizadoEn?: string | null;
};

export type AdminOrderItemDto = {
  pedidoPublicoItemId: number;
  nombreProducto: string;
  slugProducto: string;
  presentacionGramos: number;
  molienda: MoliendaPublica;
  precioUnitario: number;
  cantidad: number;
  subtotal: number;
  loteCafeId?: number | null;
};

export type AdminOrderEventDto = {
  pedidoPublicoEventoId: number;
  tipoEvento: TipoEventoPedidoPublico;
  estadoAnterior?: EstadoPedidoPublico | null;
  estadoNuevo?: EstadoPedidoPublico | null;
  estadoPagoAnterior?: EstadoPagoPedidoPublico | null;
  estadoPagoNuevo?: EstadoPagoPedidoPublico | null;
  usuarioId?: number | null;
  ventaId?: number | null;
  fechaEvento: string;
  nota?: string | null;
};

export type AdminOrderDetailDto = {
  pedidoPublicoId: number;
  codigoPublico: string;
  estado: EstadoPedidoPublico;
  estadoPago: EstadoPagoPedidoPublico;
  clienteNombre: string;
  clienteEmail: string;
  clienteTelefono: string;
  clienteDocumento?: string | null;
  metodoEntrega: MetodoEntregaPedido;
  direccionEntrega?: string | null;
  ciudad?: string | null;
  departamento?: string | null;
  codigoPostal?: string | null;
  metodoPago: MetodoPagoPedido;
  moneda: string;
  subtotal: number;
  envio: number;
  total: number;
  notas?: string | null;
  aceptaHabeasData: boolean;
  utmSource?: string | null;
  utmMedium?: string | null;
  utmCampaign?: string | null;
  ventaId?: number | null;
  creadoEn: string;
  actualizadoEn?: string | null;
  items: AdminOrderItemDto[];
  eventos: AdminOrderEventDto[];
};

export type AdminOrderQuery = {
  estado?: EstadoPedidoPublico;
  estadoPago?: EstadoPagoPedidoPublico;
  fechaDesde?: string;
  fechaHasta?: string;
  codigo?: string;
  page?: number;
  pageSize?: number;
};

/* -------------------------------------------------------------------------- */
/* Ajustes del sitio                                                          */
/* -------------------------------------------------------------------------- */

export type AdminSiteSettingsDto = {
  tarifaEnvio: number;
  umbralEnvioGratis: number;
  habilitarRecogida: boolean;
  contactoEmail?: string | null;
  whatsApp?: string | null;
  telefono?: string | null;
  instagramUrl?: string | null;
  facebookUrl?: string | null;
  tikTokUrl?: string | null;
  textoLegalPrivacidad?: string | null;
  textoLegalTerminos?: string | null;
  textoLegalEnvios?: string | null;
  seoTituloGlobal?: string | null;
  seoDescripcionGlobal?: string | null;
  existe: boolean;
  actualizadoEn?: string | null;
};

export type UpsertSiteSettingsRequest = {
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
