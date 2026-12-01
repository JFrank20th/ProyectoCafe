import {
  OBSERVACION_MAX_LENGTH,
  decimalPlaces,
  parseDecimalInput,
  type EstadoCatalogoCafe,
  type IncentivoCompraCafe,
  type ModalidadIncentivoCompraCafe,
  type TipoCompraCafe,
  type VariedadCafe,
} from '@/lib/compras/cafe';

export const CATALOGO_CODIGO_MAX_LENGTH = 20;
export const CATALOGO_NOMBRE_MAX_LENGTH = 80;
export const TIPO_IDENTIFICACION_MAX_LENGTH = 10;
export const NUMERO_IDENTIFICACION_MAX_LENGTH = 30;
export const CAFICULTOR_NOMBRE_MAX_LENGTH = 150;
export const TELEFONO_MAX_LENGTH = 30;
export const VEREDA_MAX_LENGTH = 120;
export const FINCA_MAX_LENGTH = 120;

export const CAFICULTORES_PATH = '/api/v1/compras/caficultores';
export const TIPOS_COMPRA_CAFE_PATH = '/api/v1/compras/tipos-compra';
export const VARIEDADES_CAFE_PATH = '/api/v1/compras/variedades';
export const INCENTIVOS_COMPRA_CAFE_PATH = '/api/v1/compras/incentivos';

export const MAX_DECIMALES_PARAMETROS_TIPO = 4;

export type CatalogoCompraCafeKind =
  | 'caficultor'
  | 'tipoCompra'
  | 'variedad'
  | 'incentivo';

export type EstadoCatalogoCafeEditable = 1 | 2;

export type CatalogoCompraCafeFieldError =
  | 'required'
  | 'maxLength'
  | 'invalidState'
  | 'invalidValue'
  | 'invalidModality'
  | 'percentageTooHigh'
  | 'invalidPercentage'
  | 'percentageTooManyDecimals'
  | 'invalidAdditionalValue'
  | 'additionalValueTooManyDecimals';

export type CaficultorFormValues = {
  tipoIdentificacion: string;
  numeroIdentificacion: string;
  nombre: string;
  telefono: string;
  vereda: string;
  finca: string;
  observacion: string;
  estado: EstadoCatalogoCafeEditable;
};

export type CaficultorFieldErrors = Partial<
  Record<keyof CaficultorFormValues, CatalogoCompraCafeFieldError>
>;

export type UpsertCaficultorPayload = {
  tipoIdentificacion: string;
  numeroIdentificacion: string;
  nombre: string;
  telefono: string | null;
  vereda: string | null;
  finca: string | null;
  observacion: string | null;
  estado: EstadoCatalogoCafe;
};

export type TipoCompraCafeFormValues = {
  codigo: string;
  nombre: string;
  requiereSecado: boolean;
  porcentajePrecioCarga: string;
  valorAdicionalPorKg: string;
  estado: EstadoCatalogoCafeEditable;
};

export type TipoCompraCafeFieldErrors = Partial<
  Record<keyof TipoCompraCafeFormValues, CatalogoCompraCafeFieldError>
>;

export type UpsertTipoCompraCafePayload = {
  codigo: string;
  nombre: string;
  requiereSecado: boolean;
  porcentajePrecioCarga: number;
  valorAdicionalPorKg: number;
  estado: EstadoCatalogoCafe;
};

export type VariedadCafeFormValues = {
  codigo: string;
  nombre: string;
  estado: EstadoCatalogoCafeEditable;
};

export type VariedadCafeFieldErrors = Partial<
  Record<keyof VariedadCafeFormValues, CatalogoCompraCafeFieldError>
>;

export type UpsertVariedadCafePayload = {
  codigo: string;
  nombre: string;
  estado: EstadoCatalogoCafe;
};

export type IncentivoCompraCafeFormValues = {
  codigo: string;
  nombre: string;
  modalidad: ModalidadIncentivoCompraCafe;
  valor: string;
  estado: EstadoCatalogoCafeEditable;
};

export type IncentivoCompraCafeFieldErrors = Partial<
  Record<keyof IncentivoCompraCafeFormValues, CatalogoCompraCafeFieldError>
>;

export type UpsertIncentivoCompraCafePayload = {
  codigo: string;
  nombre: string;
  modalidad: ModalidadIncentivoCompraCafe;
  valor: number;
  estado: EstadoCatalogoCafe;
};

export type CatalogoCompraCafeRow = {
  id: number;
  codigo: string;
  nombre: string;
  estado: EstadoCatalogoCafe;
  actualizadoEn?: string | null;
  requiereSecado?: boolean;
  porcentajePrecioCarga?: number;
  valorAdicionalPorKg?: number;
  modalidad?: ModalidadIncentivoCompraCafe;
  valor?: number;
};

export function toTipoCompraCafeRow(item: TipoCompraCafe): CatalogoCompraCafeRow {
  return {
    id: item.tipoCompraCafeId,
    codigo: item.codigo,
    nombre: item.nombre,
    estado: item.estado,
    actualizadoEn: item.actualizadoEn,
    requiereSecado: item.requiereSecado,
    porcentajePrecioCarga: item.porcentajePrecioCarga,
    valorAdicionalPorKg: item.valorAdicionalPorKg,
  };
}

export function toVariedadCafeRow(item: VariedadCafe): CatalogoCompraCafeRow {
  return {
    id: item.variedadCafeId,
    codigo: item.codigo,
    nombre: item.nombre,
    estado: item.estado,
    actualizadoEn: item.actualizadoEn,
  };
}

export function toIncentivoCompraCafeRow(
  item: IncentivoCompraCafe,
): CatalogoCompraCafeRow {
  return {
    id: item.incentivoCompraCafeId,
    codigo: item.codigo,
    nombre: item.nombre,
    estado: item.estado,
    actualizadoEn: item.actualizadoEn,
    modalidad: item.modalidad,
    valor: item.valor,
  };
}

export function catalogoCompraCafePath(kind: CatalogoCompraCafeKind): string {
  switch (kind) {
    case 'caficultor':
      return CAFICULTORES_PATH;
    case 'tipoCompra':
      return TIPOS_COMPRA_CAFE_PATH;
    case 'variedad':
      return VARIEDADES_CAFE_PATH;
    case 'incentivo':
      return INCENTIVOS_COMPRA_CAFE_PATH;
  }
}

export const catalogoCompraPath = catalogoCompraCafePath;

export function validateCaficultorInput(
  input: CaficultorFormValues,
): CaficultorFieldErrors {
  const errors: CaficultorFieldErrors = {};

  assignTextError(
    errors,
    'tipoIdentificacion',
    input.tipoIdentificacion,
    TIPO_IDENTIFICACION_MAX_LENGTH,
  );
  assignTextError(
    errors,
    'numeroIdentificacion',
    input.numeroIdentificacion,
    NUMERO_IDENTIFICACION_MAX_LENGTH,
  );
  assignTextError(errors, 'nombre', input.nombre, CAFICULTOR_NOMBRE_MAX_LENGTH);

  if (input.telefono.trim().length > TELEFONO_MAX_LENGTH) {
    errors.telefono = 'maxLength';
  }
  if (input.vereda.trim().length > VEREDA_MAX_LENGTH) {
    errors.vereda = 'maxLength';
  }
  if (input.finca.trim().length > FINCA_MAX_LENGTH) {
    errors.finca = 'maxLength';
  }
  if (input.observacion.trim().length > OBSERVACION_MAX_LENGTH) {
    errors.observacion = 'maxLength';
  }

  const stateError = estadoError(input.estado);
  if (stateError) errors.estado = stateError;

  return errors;
}

export function buildCaficultorPayload(
  input: CaficultorFormValues,
): UpsertCaficultorPayload {
  return {
    tipoIdentificacion: input.tipoIdentificacion.trim().toUpperCase(),
    numeroIdentificacion: input.numeroIdentificacion.trim(),
    nombre: input.nombre.trim(),
    telefono: optionalText(input.telefono),
    vereda: optionalText(input.vereda),
    finca: optionalText(input.finca),
    observacion: optionalText(input.observacion),
    estado: input.estado,
  };
}

export const buildUpsertCaficultorPayload = buildCaficultorPayload;

export function validateTipoCompraCafeInput(
  input: TipoCompraCafeFormValues,
): TipoCompraCafeFieldErrors {
  const errors: TipoCompraCafeFieldErrors = {};

  assignTextError(errors, 'codigo', input.codigo, CATALOGO_CODIGO_MAX_LENGTH);
  assignTextError(errors, 'nombre', input.nombre, CATALOGO_NOMBRE_MAX_LENGTH);

  const porcentajeInput = input.porcentajePrecioCarga;
  const porcentaje = parseDecimalInput(porcentajeInput);
  if (!porcentajeInput.trim()) {
    errors.porcentajePrecioCarga = 'required';
  } else if (porcentaje === null || porcentaje <= 0) {
    errors.porcentajePrecioCarga = 'invalidPercentage';
  } else if (porcentaje > 100) {
    errors.porcentajePrecioCarga = 'percentageTooHigh';
  } else if (decimalPlaces(porcentajeInput) > MAX_DECIMALES_PARAMETROS_TIPO) {
    errors.porcentajePrecioCarga = 'percentageTooManyDecimals';
  }

  const valorAdicionalInput = input.valorAdicionalPorKg;
  const valorAdicional = parseDecimalInput(valorAdicionalInput);
  if (!valorAdicionalInput.trim()) {
    errors.valorAdicionalPorKg = 'required';
  } else if (valorAdicional === null || valorAdicional < 0) {
    errors.valorAdicionalPorKg = 'invalidAdditionalValue';
  } else if (decimalPlaces(valorAdicionalInput) > MAX_DECIMALES_PARAMETROS_TIPO) {
    errors.valorAdicionalPorKg = 'additionalValueTooManyDecimals';
  }

  const stateError = estadoError(input.estado);
  if (stateError) errors.estado = stateError;

  return errors;
}

export function buildTipoCompraCafePayload(
  input: TipoCompraCafeFormValues,
): UpsertTipoCompraCafePayload {
  return {
    codigo: input.codigo.trim().toUpperCase(),
    nombre: input.nombre.trim(),
    requiereSecado: input.requiereSecado,
    porcentajePrecioCarga: parseDecimalInput(input.porcentajePrecioCarga) ?? 0,
    valorAdicionalPorKg: parseDecimalInput(input.valorAdicionalPorKg) ?? 0,
    estado: input.estado,
  };
}

export const buildUpsertTipoCompraCafePayload = buildTipoCompraCafePayload;

export function validateVariedadCafeInput(
  input: VariedadCafeFormValues,
): VariedadCafeFieldErrors {
  const errors: VariedadCafeFieldErrors = {};

  assignTextError(errors, 'codigo', input.codigo, CATALOGO_CODIGO_MAX_LENGTH);
  assignTextError(errors, 'nombre', input.nombre, CATALOGO_NOMBRE_MAX_LENGTH);

  const stateError = estadoError(input.estado);
  if (stateError) errors.estado = stateError;

  return errors;
}

export function buildVariedadCafePayload(
  input: VariedadCafeFormValues,
): UpsertVariedadCafePayload {
  return {
    codigo: input.codigo.trim().toUpperCase(),
    nombre: input.nombre.trim(),
    estado: input.estado,
  };
}

export function validateIncentivoCompraCafeInput(
  input: IncentivoCompraCafeFormValues,
): IncentivoCompraCafeFieldErrors {
  const errors: IncentivoCompraCafeFieldErrors = {};

  assignTextError(errors, 'codigo', input.codigo, CATALOGO_CODIGO_MAX_LENGTH);
  assignTextError(errors, 'nombre', input.nombre, CATALOGO_NOMBRE_MAX_LENGTH);

  if (input.modalidad !== 1 && input.modalidad !== 2) {
    errors.modalidad = 'invalidModality';
  }

  const valor = parseDecimalInput(input.valor);
  if (!input.valor.trim()) {
    errors.valor = 'required';
  } else if (valor === null || valor <= 0) {
    errors.valor = 'invalidValue';
  } else if (input.modalidad === 2 && valor > 100) {
    errors.valor = 'percentageTooHigh';
  }

  const stateError = estadoError(input.estado);
  if (stateError) errors.estado = stateError;

  return errors;
}

export function buildIncentivoCompraCafePayload(
  input: IncentivoCompraCafeFormValues,
): UpsertIncentivoCompraCafePayload {
  return {
    codigo: input.codigo.trim().toUpperCase(),
    nombre: input.nombre.trim(),
    modalidad: input.modalidad,
    valor: parseDecimalInput(input.valor) ?? 0,
    estado: input.estado,
  };
}

export const buildUpsertIncentivoCompraCafePayload = buildIncentivoCompraCafePayload;

function assignTextError<T extends string>(
  errors: Partial<Record<T, CatalogoCompraCafeFieldError>>,
  field: T,
  value: string,
  maxLength: number,
) {
  const normalized = value.trim();
  if (!normalized) {
    errors[field] = 'required';
  } else if (normalized.length > maxLength) {
    errors[field] = 'maxLength';
  }
}

function estadoError(
  estado: EstadoCatalogoCafeEditable,
): 'invalidState' | null {
  return estado !== 1 && estado !== 2 ? 'invalidState' : null;
}

function optionalText(value: string): string | null {
  const normalized = value.trim();
  return normalized || null;
}
