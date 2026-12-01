import {
  OBSERVACION_MAX_LENGTH,
  decimalPlaces,
  isIsoDate,
  parseDecimalInput,
  type AjusteInventarioCompraCafePayload,
  type CreateCompraCafePayload,
  type ModalidadIncentivoCompraCafe,
  type RegistrarSecadoCompraCafePayload,
} from '@/lib/compras/cafe';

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
  pesoEntradaKg: string;
  pesoFinalKg: string;
  fechaPesajeFinal: string;
  observacion: string;
};

export type SecadoCafeFieldError =
  | 'required'
  | 'invalidDate'
  | 'futureDate'
  | 'invalidWeight'
  | 'tooManyDecimals'
  | 'greaterThanPending'
  | 'greaterThanEntry'
  | 'beforeRecoleccion'
  | 'maxLength';

export type SecadoCafeFieldErrors = Partial<
  Record<keyof SecadoCafeFormValues, SecadoCafeFieldError>
>;

export type AjusteInventarioFormValues = {
  tipoMovimiento: string;
  pesoKg: string;
  observacion: string;
};

export type AjusteInventarioFieldError =
  | 'required'
  | 'invalidType'
  | 'invalidWeight'
  | 'tooManyDecimals'
  | 'greaterThanAvailable'
  | 'maxLength';

export type AjusteInventarioFieldErrors = Partial<
  Record<keyof AjusteInventarioFormValues, AjusteInventarioFieldError>
>;

export type CompraCafeValidationOptions =
  | string
  | {
      todayIso?: string;
    };

export type SecadoCafeValidationOptions = {
  pesoPendienteKg?: number;
  pesoInicialKg?: number;
  todayIso?: string;
};

export type AjusteInventarioValidationOptions = {
  pesoDisponibleKg: number;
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
  const pesoPendiente =
    options.pesoPendienteKg ?? options.pesoInicialKg ?? 0;

  const recoleccionError = dateFieldError(
    input.fechaRecoleccion,
    todayIso,
    true,
  );
  if (recoleccionError) errors.fechaRecoleccion = recoleccionError;

  const pesoEntrada = parseDecimalInput(input.pesoEntradaKg);
  if (!input.pesoEntradaKg.trim()) {
    errors.pesoEntradaKg = 'required';
  } else if (pesoEntrada === null || pesoEntrada <= 0) {
    errors.pesoEntradaKg = 'invalidWeight';
  } else if (decimalPlaces(input.pesoEntradaKg) > PESO_MAX_DECIMALES) {
    errors.pesoEntradaKg = 'tooManyDecimals';
  } else if (
    options.pesoPendienteKg !== undefined &&
    pesoEntrada > pesoPendiente + 0.001
  ) {
    errors.pesoEntradaKg = 'greaterThanPending';
  }

  const pesoFinal = parseDecimalInput(input.pesoFinalKg);
  if (!input.pesoFinalKg.trim()) {
    errors.pesoFinalKg = 'required';
  } else if (pesoFinal === null || pesoFinal <= 0) {
    errors.pesoFinalKg = 'invalidWeight';
  } else if (decimalPlaces(input.pesoFinalKg) > PESO_MAX_DECIMALES) {
    errors.pesoFinalKg = 'tooManyDecimals';
  } else if (
    pesoEntrada !== null &&
    !errors.pesoEntradaKg &&
    pesoFinal > pesoEntrada
  ) {
    errors.pesoFinalKg = 'greaterThanEntry';
  }

  const pesaje = input.fechaPesajeFinal.trim();
  if (pesaje) {
    if (!isIsoDate(pesaje)) {
      errors.fechaPesajeFinal = 'invalidDate';
    } else if (
      !errors.fechaRecoleccion &&
      input.fechaRecoleccion.trim() &&
      pesaje < input.fechaRecoleccion.trim()
    ) {
      errors.fechaPesajeFinal = 'beforeRecoleccion';
    } else if (pesaje > todayIso) {
      errors.fechaPesajeFinal = 'futureDate';
    }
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
    pesoEntradaKg: parseDecimalInput(input.pesoEntradaKg) ?? 0,
    pesoFinalKg: parseDecimalInput(input.pesoFinalKg) ?? 0,
    fechaPesajeFinal: input.fechaPesajeFinal.trim() || null,
    observacion: input.observacion.trim() || null,
  };
}

export function validateAjusteInventarioInput(
  input: AjusteInventarioFormValues,
  options: AjusteInventarioValidationOptions,
): AjusteInventarioFieldErrors {
  const errors: AjusteInventarioFieldErrors = {};
  const tipo = Number(input.tipoMovimiento);
  if (!Number.isInteger(tipo) || (tipo !== 5 && tipo !== 6)) {
    errors.tipoMovimiento = 'invalidType';
  }

  const peso = parseDecimalInput(input.pesoKg);
  if (!input.pesoKg.trim()) {
    errors.pesoKg = 'required';
  } else if (peso === null || peso <= 0) {
    errors.pesoKg = 'invalidWeight';
  } else if (decimalPlaces(input.pesoKg) > PESO_MAX_DECIMALES) {
    errors.pesoKg = 'tooManyDecimals';
  } else if (tipo === 6 && peso > options.pesoDisponibleKg) {
    errors.pesoKg = 'greaterThanAvailable';
  }

  if (!input.observacion.trim()) {
    errors.observacion = 'required';
  } else if (input.observacion.trim().length > OBSERVACION_MAX_LENGTH) {
    errors.observacion = 'maxLength';
  }

  return errors;
}

export function buildAjusteInventarioPayload(
  input: AjusteInventarioFormValues,
): AjusteInventarioCompraCafePayload {
  return {
    tipoMovimiento: Number(input.tipoMovimiento) as 5 | 6,
    pesoKg: parseDecimalInput(input.pesoKg) ?? 0,
    observacion: input.observacion.trim(),
  };
}

export const validateCreateCompraCafeInput = validateCompraCafeInput;
export const buildCreateCompraCafePayload = buildCompraCafePayload;
export const validateSecadoCompraCafeInput = validateSecadoCafeInput;
export const buildSecadoCompraCafePayload = buildSecadoCafePayload;

export function todayIsoUtc(): string {
  return new Date().toISOString().slice(0, 10);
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
  if (futureNotAllowed && normalized > todayIso) return 'futureDate';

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
