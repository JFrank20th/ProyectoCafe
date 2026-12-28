import {
  OBSERVACION_MAX_LENGTH,
  decimalPlaces,
  isIsoDate,
  parseDecimalInput,
  toDateOnly,
  type AjustarInventarioCompraCafePayload,
  type CompraCafeDetalle,
  type CreateCompraCafePayload,
  type ModalidadIncentivoCompraCafe,
  type RegistrarSecadoCompraCafePayload,
  type UpdateCompraCafePayload,
} from '@/lib/compras/cafe';
import { isDateOnlyAfter, todayBusinessDate } from '@/lib/fechas';

export { OBSERVACION_MAX_LENGTH };

export const PESO_MAX_DECIMALES = 3;

export type CompraCafeFormValues = {
  caficultorId: string;
  fechaCompra: string;
  tipoCompraCafeId: string;
  variedadCafeId: string;
  pesoInicialKg: string;
  precioCarga: string;
  incentivoModalidad: '' | '1' | '2';
  incentivoValor: string;
  observacion: string;
};

export type CompraCafeFieldError =
  | 'required'
  | 'invalidDate'
  | 'futureDate'
  | 'invalidWeight'
  | 'tooManyDecimals'
  | 'invalidPrice'
  | 'priceTooManyDecimals'
  | 'invalidIncentive'
  | 'incentiveTooManyDecimals'
  | 'percentageTooHigh'
  | 'maxLength';

export type CompraCafeFieldErrors = Partial<
  Record<keyof CompraCafeFormValues, CompraCafeFieldError>
>;

export type SecadoCafeFormValues = {
  fechaRecoleccion: string;
  pesoFinalKg: string;
  completo: boolean;
  observacion: string;
};

export type SecadoCafeFieldError =
  | 'required'
  | 'invalidDate'
  | 'futureDate'
  | 'invalidWeight'
  | 'tooManyDecimals'
  | 'greaterThanInitial'
  | 'maxLength';

export type SecadoCafeFieldErrors = Partial<
  Record<keyof SecadoCafeFormValues, SecadoCafeFieldError>
>;

export type CompraCafeValidationOptions =
  | string
  | {
      todayIso?: string;
    };

export type SecadoCafeValidationOptions = {
  pesoInicialKg?: number;
  todayIso?: string;
};

export function validateCompraCafeInput(
  input: CompraCafeFormValues,
  todayIsoOrOptions: CompraCafeValidationOptions = todayIsoUtc(),
): CompraCafeFieldErrors {
  const errors: CompraCafeFieldErrors = {};
  const todayIso =
    typeof todayIsoOrOptions === 'string'
      ? todayIsoOrOptions
      : todayIsoOrOptions.todayIso ?? todayIsoUtc();

  assignRequiredId(errors, 'caficultorId', input.caficultorId);
  assignRequiredId(errors, 'tipoCompraCafeId', input.tipoCompraCafeId);
  assignRequiredId(errors, 'variedadCafeId', input.variedadCafeId);
  const fechaCompraError = dateFieldError(input.fechaCompra, todayIso, true);
  if (fechaCompraError) errors.fechaCompra = fechaCompraError;
  assignWeightError(errors, 'pesoInicialKg', input.pesoInicialKg);
  assignPriceError(errors, input.precioCarga);
  assignIncentivoError(errors, input.incentivoModalidad, input.incentivoValor);

  if (input.observacion.trim().length > OBSERVACION_MAX_LENGTH) {
    errors.observacion = 'maxLength';
  }

  return errors;
}

export function buildCompraCafePayload(
  input: CompraCafeFormValues,
): CreateCompraCafePayload {
  return {
    caficultorId: Number(input.caficultorId),
    fechaCompra: input.fechaCompra.trim() || null,
    tipoCompraCafeId: Number(input.tipoCompraCafeId),
    variedadCafeId: Number(input.variedadCafeId),
    pesoInicialKg: parseDecimalInput(input.pesoInicialKg) ?? 0,
    precioCarga: parseDecimalInput(input.precioCarga) ?? 0,
    incentivo: buildIncentivoPayload(
      input.incentivoModalidad,
      input.incentivoValor,
    ),
    observacion: input.observacion.trim() || null,
  };
}

export function buildUpdateCompraCafePayload(
  input: CompraCafeFormValues,
): UpdateCompraCafePayload {
  return buildCompraCafePayload(input);
}

export function compraCafeFormValuesFromDetalle(
  detalle: CompraCafeDetalle,
): CompraCafeFormValues {
  const incentivo = detalle.incentivos[0] ?? null;

  return {
    caficultorId: String(detalle.caficultorId),
    fechaCompra: toDateOnly(detalle.fechaCompra),
    tipoCompraCafeId: String(detalle.tipoCompraCafeId),
    variedadCafeId:
      detalle.variedadCafeId != null ? String(detalle.variedadCafeId) : '',
    pesoInicialKg: String(detalle.pesoInicialKg),
    precioCarga: String(detalle.precioCargaAplicado),
    incentivoModalidad: incentivo
      ? (String(incentivo.modalidadAplicada) as '1' | '2')
      : '',
    incentivoValor: incentivo ? String(incentivo.valorAplicado) : '',
    observacion: detalle.observacion ?? '',
  };
}

export type AjusteInventarioFormValues = {
  pesoDisponibleObjetivoKg: string;
  observacion: string;
};

export type AjusteInventarioFieldError =
  | 'required'
  | 'invalidWeight'
  | 'tooManyDecimals'
  | 'maxLength';

export type AjusteInventarioFieldErrors = Partial<
  Record<keyof AjusteInventarioFormValues, AjusteInventarioFieldError>
>;

export function validateAjusteInventarioInput(
  input: AjusteInventarioFormValues,
): AjusteInventarioFieldErrors {
  const errors: AjusteInventarioFieldErrors = {};
  const pesoNormalizado = input.pesoDisponibleObjetivoKg.trim();

  if (!pesoNormalizado) {
    errors.pesoDisponibleObjetivoKg = 'required';
  } else {
    const peso = parseDecimalInput(pesoNormalizado);
    if (peso === null || peso < 0) {
      errors.pesoDisponibleObjetivoKg = 'invalidWeight';
    } else if (decimalPlaces(pesoNormalizado) > PESO_MAX_DECIMALES) {
      errors.pesoDisponibleObjetivoKg = 'tooManyDecimals';
    }
  }

  const observacion = input.observacion.trim();
  if (!observacion) {
    errors.observacion = 'required';
  } else if (observacion.length > OBSERVACION_MAX_LENGTH) {
    errors.observacion = 'maxLength';
  }

  return errors;
}

export function buildAjusteInventarioPayload(
  input: AjusteInventarioFormValues,
): AjustarInventarioCompraCafePayload {
  return {
    pesoDisponibleObjetivoKg: parseDecimalInput(input.pesoDisponibleObjetivoKg) ?? 0,
    observacion: input.observacion.trim(),
  };
}

export function validateSecadoCafeInput(
  input: SecadoCafeFormValues,
  pesoInicialOrOptions: number | SecadoCafeValidationOptions,
  todayIsoArg?: string,
): SecadoCafeFieldErrors {
  const options =
    typeof pesoInicialOrOptions === 'number'
      ? { pesoInicialKg: pesoInicialOrOptions, todayIso: todayIsoArg }
      : pesoInicialOrOptions;
  const todayIso = options.todayIso ?? todayIsoUtc();
  const errors: SecadoCafeFieldErrors = {};

  const recoleccionError = dateFieldError(
    input.fechaRecoleccion,
    todayIso,
    true,
  );
  if (recoleccionError) errors.fechaRecoleccion = recoleccionError;

  const pesoFinal = parseDecimalInput(input.pesoFinalKg);
  if (!input.pesoFinalKg.trim()) {
    errors.pesoFinalKg = 'required';
  } else if (pesoFinal === null || pesoFinal <= 0) {
    errors.pesoFinalKg = 'invalidWeight';
  } else if (decimalPlaces(input.pesoFinalKg) > PESO_MAX_DECIMALES) {
    errors.pesoFinalKg = 'tooManyDecimals';
  } else if (
    options.pesoInicialKg !== undefined &&
    pesoFinal > options.pesoInicialKg
  ) {
    errors.pesoFinalKg = 'greaterThanInitial';
  }

  if (input.observacion.trim().length > OBSERVACION_MAX_LENGTH) {
    errors.observacion = 'maxLength';
  }

  return errors;
}

export function buildSecadoCafePayload(
  input: SecadoCafeFormValues,
): RegistrarSecadoCompraCafePayload {
  return {
    fechaRecoleccion: input.fechaRecoleccion.trim(),
    pesoFinalKg: parseDecimalInput(input.pesoFinalKg) ?? 0,
    completo: input.completo,
    observacion: input.observacion.trim() || null,
  };
}

export const validateCreateCompraCafeInput = validateCompraCafeInput;
export const buildCreateCompraCafePayload = buildCompraCafePayload;
export const validateUpdateCompraCafeInput = validateCompraCafeInput;
export const validateSecadoCompraCafeInput = validateSecadoCafeInput;
export const buildSecadoCompraCafePayload = buildSecadoCafePayload;

export function todayIsoUtc(): string {
  return todayBusinessDate();
}

function assignRequiredId<T extends keyof CompraCafeFormValues>(
  errors: CompraCafeFieldErrors,
  field: T,
  value: string,
) {
  const id = Number(value.trim());
  if (!Number.isInteger(id) || id <= 0) {
    errors[field] = 'required';
  }
}

function dateFieldError(
  value: string,
  todayIso: string,
  futureNotAllowed: boolean,
): 'required' | 'invalidDate' | 'futureDate' | null {
  const normalized = value.trim();
  if (!normalized) return 'required';
  if (!isIsoDate(normalized)) return 'invalidDate';
  if (futureNotAllowed && isDateOnlyAfter(normalized, todayIso)) return 'futureDate';

  return null;
}

function assignWeightError(
  errors: CompraCafeFieldErrors,
  field: 'pesoInicialKg',
  value: string,
) {
  const normalized = value.trim();
  if (!normalized) {
    errors[field] = 'required';
    return;
  }

  const peso = parseDecimalInput(normalized);
  if (peso === null || peso <= 0) {
    errors[field] = 'invalidWeight';
    return;
  }

  if (decimalPlaces(normalized) > PESO_MAX_DECIMALES) {
    errors[field] = 'tooManyDecimals';
  }
}

function assignPriceError(
  errors: CompraCafeFieldErrors,
  value: string,
) {
  const normalized = value.trim();
  if (!normalized) {
    errors.precioCarga = 'required';
    return;
  }

  const precio = parseDecimalInput(normalized);
  if (precio === null || precio <= 0) {
    errors.precioCarga = 'invalidPrice';
    return;
  }

  if (decimalPlaces(normalized) > 2) {
    errors.precioCarga = 'priceTooManyDecimals';
  }
}

function assignIncentivoError(
  errors: CompraCafeFieldErrors,
  modalidad: CompraCafeFormValues['incentivoModalidad'],
  valor: string,
) {
  const normalized = valor.trim();
  const hasModalidad = modalidad === '1' || modalidad === '2';

  if (!hasModalidad && !normalized) return;

  if (!hasModalidad) {
    errors.incentivoModalidad = 'required';
    return;
  }

  if (!normalized) {
    errors.incentivoValor = 'required';
    return;
  }

  const parsed = parseDecimalInput(normalized);
  if (parsed === null || parsed <= 0) {
    errors.incentivoValor = 'invalidIncentive';
    return;
  }

  if (decimalPlaces(normalized) > 4) {
    errors.incentivoValor = 'incentiveTooManyDecimals';
    return;
  }

  if (modalidad === '2' && parsed > 100) {
    errors.incentivoValor = 'percentageTooHigh';
  }
}

function buildIncentivoPayload(
  modalidad: CompraCafeFormValues['incentivoModalidad'],
  valor: string,
): CreateCompraCafePayload['incentivo'] {
  if (modalidad !== '1' && modalidad !== '2') return null;

  const parsed = parseDecimalInput(valor);
  if (parsed === null) return null;

  return {
    modalidad: Number(modalidad) as ModalidadIncentivoCompraCafe,
    valor: parsed,
  };
}
