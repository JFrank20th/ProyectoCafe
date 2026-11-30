import { BRAND_FONTS } from '@/brand/tokens';

export type UiConfigState = {
  fontFamily: string;
  borderRadius: number;
};

export const UI_CONFIG_STORAGE_KEY = 'proyectocafe-ui-config';

/** Pila de Montserrat expuesta por `next/font/local` en `layout.tsx`. */
export const BRAND_BODY_FONT_FAMILY = `var(--font-brand-body), ${BRAND_FONTS.body.stack}`;

export const UI_CONFIG_DEFAULTS: UiConfigState = {
  fontFamily: BRAND_BODY_FONT_FAMILY,
  borderRadius: 8,
};

/**
 * Solo se ofrecen familias de marca. Montserrat es la base de lectura; Fraunces
 * y Bricolage tienen roles reservados (títulos y etiquetas) y no se usan como
 * fuente general desde el personalizador.
 */
export const UI_FONT_FAMILIES: Array<{ id: string; value: string; label: string }> = [
  { id: 'montserrat', value: BRAND_BODY_FONT_FAMILY, label: 'Montserrat' },
];

export const UI_FONT_FAMILY_VALUES = UI_FONT_FAMILIES.map((item) => item.value);

/**
 * Normaliza el valor guardado en `localStorage`. Cualquier fuente heredada
 * (Roboto, Inter, Poppins u otro valor libre) cae en Montserrat.
 */
export function sanitizeFontFamily(value: unknown): string {
  if (typeof value !== 'string') return UI_CONFIG_DEFAULTS.fontFamily;

  const trimmed = value.trim();
  if (!trimmed) return UI_CONFIG_DEFAULTS.fontFamily;

  if (UI_FONT_FAMILY_VALUES.includes(trimmed)) return trimmed;

  // Cualquier fuente heredada (Roboto, Inter, Poppins, Montserrat textual, etc.)
  // cae en la familia base de marca.
  return UI_CONFIG_DEFAULTS.fontFamily;
}
