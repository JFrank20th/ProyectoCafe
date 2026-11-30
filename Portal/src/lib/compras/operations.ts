import {
  OBSERVACION_MAX_LENGTH,
  decimalPlaces,
  isIsoDate,
  parseDecimalInput,
  type CreateCompraCafePayload,
  type RegistrarSecadoCompraCafePayload,
} from '@/lib/compras/cafe';

export { OBSERVACION_MAX_LENGTH };

export const PESO_MAX_DECIMALES = 3;

export type CompraCafeFormValues = {
  caficultorId: string;
  fechaCompra: string;
  tipoCompraCafeId: string;
  pesoInicialKg: string;
  precioCarga: string;
  incentivoIds: Array<string | number>;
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
  | 'duplicate'
  | 'maxLength';

export type CompraCafeFieldErrors = Partial<
  Record<keyof CompraCafeFormValues, CompraCafeFieldError>
>;

export type SecadoCafeFormValues = {
  fechaRecoleccion: string;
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
  | 'greaterThanInitial'
  | 'beforeRecoleccion'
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
  pesoInicialKg: number;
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
  const fechaCompraError = dateFieldError(input.fechaCompra, todayIso, true);
  if (fechaCompraError) errors.fechaCompra = fechaCompraError;
  assignWeightError(errors, 'pesoInicialKg', input.pesoInicialKg);
  assignPriceError(errors, input.precioCarga);
  assignIncentivosError(errors, input.incentivoIds);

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
    pesoInicialKg: parseDecimalInput(input.pesoInicialKg) ?? 0,
    precioCarga: parseDecimalInput(input.precioCarga) ?? 0,
    incentivoIds: normalizeIncentivoIds(input.incentivoIds),
    observacion: input.observacion.trim() || null,
  };
}

export function validateSecadoCafeInput(
  input: SecadoCafeFormValues,
  pesoInicialKgOrOptions: number | SecadoCafeValidationOptions,
  todayIsoArg?: string,
): SecadoCafeFieldErrors {
  const options =
    typeof pesoInicialKgOrOptions === 'number'
      ? { pesoInicialKg: pesoInicialKgOrOptions, todayIso: todayIsoArg }
      : pesoInicialKgOrOptions;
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
  } else if (options.pesoInicialKg > 0 && pesoFinal > options.pesoInicialKg) {
    errors.pesoFinalKg = 'greaterThanInitial';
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
    pesoFinalKg: parseDecimalInput(input.pesoFinalKg) ?? 0,
    fechaPesajeFinal: input.fechaPesajeFinal.trim() || null,
    observacion: input.observacion.trim() || null,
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

function assignIncentivosError(
  errors: CompraCafeFieldErrors,
  value: Array<string | number> | null | undefined,
) {
  const ids: number[] = [];

  for (const item of value ?? []) {
    const id = Number(item);
    if (!Number.isInteger(id) || id <= 0) {
      errors.incentivoIds = 'invalidIncentive';
      return;
    }
    ids.push(id);
  }

  if (new Set(ids).size !== ids.length) {
    errors.incentivoIds = 'duplicate';
  }
}

function normalizeIncentivoIds(
  value: Array<string | number> | null | undefined,
): number[] {
  return Array.from(
    new Set(
      (value ?? [])
        .map((item) => Number(item))
        .filter((id) => Number.isInteger(id) && id > 0),
    ),
  );
}
