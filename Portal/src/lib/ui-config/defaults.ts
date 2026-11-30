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
 * Montserrat es la única familia general de la marca; Fraunces y Bricolage
 * tienen roles reservados (títulos y etiquetas) y no se ofrecen como preset de
 * lectura. El personalizador ya no expone un selector tipográfico.
 */
export function sanitizeFontFamily(value: unknown): string {
  if (typeof value !== 'string') return UI_CONFIG_DEFAULTS.fontFamily;

  const trimmed = value.trim();
  if (!trimmed) return UI_CONFIG_DEFAULTS.fontFamily;

  // Cualquier fuente heredada (Roboto, Inter, Poppins, Montserrat textual, etc.)
  // cae en la familia base de marca.
  return trimmed === UI_CONFIG_DEFAULTS.fontFamily ? trimmed : UI_CONFIG_DEFAULTS.fontFamily;
}
