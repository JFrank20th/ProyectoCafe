/**
 * Tipos de documento de identificación usados en Colombia.
 *
 * Se centralizan aquí para que todos los módulos (Compras de café, Ventas,
 * etc.) muestren los mismos códigos y nombres oficiales.
 */
export type TipoIdentificacionOpcion = {
  codigo: string;
  nombre: string;
};

export const TIPOS_IDENTIFICACION_COLOMBIA: readonly TipoIdentificacionOpcion[] = [
  { codigo: 'CC', nombre: 'Cédula de ciudadanía' },
  { codigo: 'CE', nombre: 'Cédula de extranjería' },
  { codigo: 'TI', nombre: 'Tarjeta de identidad' },
  { codigo: 'NIT', nombre: 'Número de Identificación Tributaria' },
  { codigo: 'PPT', nombre: 'Permiso por Protección Temporal' },
  { codigo: 'PA', nombre: 'Pasaporte' },
];

export const TIPO_IDENTIFICACION_PREDETERMINADO = 'CC';

export type TipoIdentificacionCodigo =
  (typeof TIPOS_IDENTIFICACION_COLOMBIA)[number]['codigo'];

export function normalizarTipoIdentificacion(valor: string): string {
  return valor.trim().toUpperCase();
}

export function obtenerTipoIdentificacion(
  valor: string,
): TipoIdentificacionOpcion | undefined {
  const codigo = normalizarTipoIdentificacion(valor);
  if (!codigo) return undefined;

  return TIPOS_IDENTIFICACION_COLOMBIA.find((opcion) => opcion.codigo === codigo);
}

export function formatearTipoIdentificacion(
  opcion: TipoIdentificacionOpcion,
): string {
  return `${opcion.codigo} — ${opcion.nombre}`;
}
