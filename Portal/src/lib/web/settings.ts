import type { AdminSiteSettingsDto, UpsertSiteSettingsRequest } from '@/lib/web/types';

export type SiteSettingsFormValues = {
  tarifaEnvio: string;
  umbralEnvioGratis: string;
  habilitarRecogida: boolean;
  contactoEmail: string;
  whatsApp: string;
  telefono: string;
  instagramUrl: string;
  facebookUrl: string;
  tikTokUrl: string;
  textoLegalPrivacidad: string;
  textoLegalTerminos: string;
  textoLegalEnvios: string;
  seoTituloGlobal: string;
  seoDescripcionGlobal: string;
};

export const SITE_SETTINGS_LIMITS = {
  whatsApp: 30,
  telefono: 30,
  legalText: 20000,
  seoTitle: 200,
  seoDescription: 400,
} as const;

export function emptySiteSettingsFormValues(): SiteSettingsFormValues {
  return {
    tarifaEnvio: '0',
    umbralEnvioGratis: '0',
    habilitarRecogida: true,
    contactoEmail: '',
    whatsApp: '',
    telefono: '',
    instagramUrl: '',
    facebookUrl: '',
    tikTokUrl: '',
    textoLegalPrivacidad: '',
    textoLegalTerminos: '',
    textoLegalEnvios: '',
    seoTituloGlobal: '',
    seoDescripcionGlobal: '',
  };
}

export function siteSettingsToFormValues(
  settings: AdminSiteSettingsDto,
): SiteSettingsFormValues {
  return {
    tarifaEnvio: String(settings.tarifaEnvio ?? 0),
    umbralEnvioGratis: String(settings.umbralEnvioGratis ?? 0),
    habilitarRecogida: Boolean(settings.habilitarRecogida),
    contactoEmail: settings.contactoEmail ?? '',
    whatsApp: settings.whatsApp ?? '',
    telefono: settings.telefono ?? '',
    instagramUrl: settings.instagramUrl ?? '',
    facebookUrl: settings.facebookUrl ?? '',
    tikTokUrl: settings.tikTokUrl ?? '',
    textoLegalPrivacidad: settings.textoLegalPrivacidad ?? '',
    textoLegalTerminos: settings.textoLegalTerminos ?? '',
    textoLegalEnvios: settings.textoLegalEnvios ?? '',
    seoTituloGlobal: settings.seoTituloGlobal ?? '',
    seoDescripcionGlobal: settings.seoDescripcionGlobal ?? '',
  };
}

function parseDecimal(value: string): number {
  const normalized = (value ?? '').trim().replace(',', '.');
  if (!normalized) return Number.NaN;
  return Number(normalized);
}

function cleanOptional(value: string): string | null {
  const normalized = (value ?? '').trim();
  return normalized.length > 0 ? normalized : null;
}

function isValidOptionalEmail(value: string): boolean {
  const normalized = (value ?? '').trim();
  if (!normalized) return true;
  return normalized.length <= 150 && /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalized);
}

function isValidOptionalUrl(value: string): boolean {
  const normalized = (value ?? '').trim();
  if (!normalized) return true;
  try {
    const parsed = new URL(normalized);
    return parsed.protocol === 'http:' || parsed.protocol === 'https:';
  } catch {
    return false;
  }
}

export function validateSiteSettingsForm(values: SiteSettingsFormValues): string[] {
  const errors: string[] = [];
  const add = (key: string) => {
    if (!errors.includes(key)) errors.push(key);
  };

  const tarifa = parseDecimal(values.tarifaEnvio);
  if (!Number.isFinite(tarifa) || tarifa < 0) add('validationTarifaEnvio');

  const umbral = parseDecimal(values.umbralEnvioGratis);
  if (!Number.isFinite(umbral) || umbral < 0) add('validationUmbralEnvioGratis');

  if (!isValidOptionalEmail(values.contactoEmail)) add('validationEmail');

  if ((values.whatsApp ?? '').trim().length > SITE_SETTINGS_LIMITS.whatsApp) {
    add('validationWhatsAppLength');
  }
  if ((values.telefono ?? '').trim().length > SITE_SETTINGS_LIMITS.telefono) {
    add('validationTelefonoLength');
  }

  for (const key of ['instagramUrl', 'facebookUrl', 'tikTokUrl'] as const) {
    if (!isValidOptionalUrl(values[key])) add('validationUrl');
  }

  for (const key of [
    'textoLegalPrivacidad',
    'textoLegalTerminos',
    'textoLegalEnvios',
  ] as const) {
    if ((values[key] ?? '').trim().length > SITE_SETTINGS_LIMITS.legalText) {
      add('validationLegalLength');
    }
  }

  if ((values.seoTituloGlobal ?? '').trim().length > SITE_SETTINGS_LIMITS.seoTitle) {
    add('validationSeoTitleLength');
  }
  if ((values.seoDescripcionGlobal ?? '').trim().length > SITE_SETTINGS_LIMITS.seoDescription) {
    add('validationSeoDescriptionLength');
  }

  return errors;
}

export function buildSiteSettingsPayload(
  values: SiteSettingsFormValues,
): UpsertSiteSettingsRequest {
  return {
    tarifaEnvio: parseDecimal(values.tarifaEnvio),
    umbralEnvioGratis: parseDecimal(values.umbralEnvioGratis),
    habilitarRecogida: Boolean(values.habilitarRecogida),
    contactoEmail: cleanOptional(values.contactoEmail),
    whatsApp: cleanOptional(values.whatsApp),
    telefono: cleanOptional(values.telefono),
    instagramUrl: cleanOptional(values.instagramUrl),
    facebookUrl: cleanOptional(values.facebookUrl),
    tikTokUrl: cleanOptional(values.tikTokUrl),
    textoLegalPrivacidad: cleanOptional(values.textoLegalPrivacidad),
    textoLegalTerminos: cleanOptional(values.textoLegalTerminos),
    textoLegalEnvios: cleanOptional(values.textoLegalEnvios),
    seoTituloGlobal: cleanOptional(values.seoTituloGlobal),
    seoDescripcionGlobal: cleanOptional(values.seoDescripcionGlobal),
  };
}
