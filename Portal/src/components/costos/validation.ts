const VALIDATION_KEYS: Record<string, string> = {
  required: 'errorRequired',
  maxLength: 'errorMaxLength',
  invalid: 'errorInvalid',
  percentagePositive: 'errorPercentagePositive',
  percentageRange: 'errorPercentageRange',
  maxDecimals: 'errorMaxDecimals',
  dateRange: 'errorDateRange',
  baseRequiresCommercialization: 'errorBaseRequiresCommercialization',
};

export function validationMessage(
  t: (key: string) => string,
  code?: string,
): string | undefined {
  if (!code) return undefined;
  return t(VALIDATION_KEYS[code] ?? 'errorInvalid');
}
