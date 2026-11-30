import { BRAND_FONTS } from '@/brand/tokens';

/**
 * Familias tipográficas de marca.
 *
 * `next/font/local` expone cada familia mediante una variable CSS en
 * `layout.tsx`. Se usa la variable con la pila de `tokens.ts` como fallback
 * para evitar FOUC si la fuente aún no está disponible.
 */
export const BRAND_FONT_STACKS = {
  display: `var(--font-brand-display), ${BRAND_FONTS.display.stack}`,
  body: `var(--font-brand-body), ${BRAND_FONTS.body.stack}`,
  label: `var(--font-brand-label), ${BRAND_FONTS.label.stack}`,
} as const;

export function buildTypography(fontFamily: string) {
  const bodyFamily = fontFamily || BRAND_FONT_STACKS.body;

  return {
    fontFamily: bodyFamily,
    h1: {
      fontFamily: BRAND_FONT_STACKS.display,
      fontSize: '2.125rem',
      fontWeight: 600,
      lineHeight: 1.2,
    },
    h2: {
      fontFamily: BRAND_FONT_STACKS.display,
      fontSize: '1.5rem',
      fontWeight: 600,
      lineHeight: 1.25,
    },
    h3: {
      fontFamily: BRAND_FONT_STACKS.display,
      fontSize: '1.25rem',
      fontWeight: 600,
      lineHeight: 1.3,
    },
    h4: {
      fontFamily: BRAND_FONT_STACKS.display,
      fontSize: '1.125rem',
      fontWeight: 600,
      lineHeight: 1.35,
    },
    h5: {
      fontFamily: bodyFamily,
      fontSize: '0.875rem',
      fontWeight: 600,
    },
    h6: {
      fontFamily: BRAND_FONT_STACKS.label,
      fontSize: '0.75rem',
      fontWeight: 600,
    },
    subtitle1: {
      fontFamily: bodyFamily,
      fontSize: '0.875rem',
      fontWeight: 500,
    },
    subtitle2: {
      fontFamily: bodyFamily,
      fontSize: '0.75rem',
      fontWeight: 500,
    },
    caption: {
      fontFamily: bodyFamily,
      fontSize: '0.75rem',
      fontWeight: 400,
    },
    body1: {
      fontFamily: bodyFamily,
      fontSize: '0.875rem',
      fontWeight: 400,
      lineHeight: '1.334em',
    },
    body2: {
      fontFamily: bodyFamily,
      letterSpacing: '0em',
      fontSize: '0.8125rem',
      fontWeight: 400,
      lineHeight: '1.5em',
    },
    button: {
      fontFamily: bodyFamily,
      fontSize: '0.875rem',
      fontWeight: 600,
      textTransform: 'capitalize',
    },
    overline: {
      fontFamily: BRAND_FONT_STACKS.label,
      fontSize: '0.6875rem',
      fontWeight: 600,
      letterSpacing: '0.08em',
      textTransform: 'uppercase',
    },
    commonAvatar: {
      cursor: 'pointer',
      borderRadius: '8px',
    },
    smallAvatar: {
      width: '22px',
      height: '22px',
      fontSize: '1rem',
    },
    mediumAvatar: {
      width: '34px',
      height: '34px',
      fontSize: '1.2rem',
    },
    largeAvatar: {
      width: '44px',
      height: '44px',
      fontSize: '1.5rem',
    },
  };
}
