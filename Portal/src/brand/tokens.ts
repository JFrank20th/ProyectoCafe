/**
 * Tokens de marca GRIETA
 * ---------------------------------------------------------------------------
 * Fuente: manual de identidad de marca (carpeta `Marca`).
 * Este archivo es la fuente de verdad para la implementación en el Portal.
 * En la fase de análisis todavía no se importa desde el tema; se conectará en
 * la Etapa 1 del plan (`DOCS/MARCA/04-PLAN-IMPLEMENTACION.md`).
 *
 * Reglas:
 * - Los cinco colores oficiales son Ocre, Arena, Oliva, Café y Hueso.
 * - `ink` y `crema` son colores de apoyo tomados de los archivos de isotipo e
 *   iconos; no sustituyen a la paleta oficial.
 * - Las fuentes son variables y se cargan localmente desde `src/assets/fonts`.
 */

export const BRAND = {
  name: 'Grieta',
  nameUpper: 'GRIETA',
  tagline: 'Café · Encuentro · Origen',
  descriptor: 'Gestión cafetalera',
} as const;

/** Paleta oficial del manual (Colorimetría Grieta). */
export const BRAND_COLORS = {
  ocre: '#CC8B3F',
  arena: '#D1C4A1',
  oliva: '#68633E',
  cafe: '#533C2F',
  hueso: '#E9E6DC',
} as const;

/** Colores de apoyo derivados de los recursos gráficos del manual. */
export const BRAND_SUPPORT_COLORS = {
  /** Tinta de texto e iconos. El logotipo Full Color usa #2D320A (diferencia imperceptible). */
  ink: '#2E3111',
  /** Variante crema de los iconos y el logotipo alternativo. */
  crema: '#DACCB1',
  /** Superficie de tarjetas: Hueso aclarado para separar del fondo. */
  paper: '#FBF8F1',
} as const;

export const BRAND_FONTS = {
  /** Títulos editoriales, logotipo y pantallas de acceso. */
  display: {
    family: 'Fraunces',
    stack: "'Fraunces', Georgia, 'Times New Roman', serif",
    weights: '100 900',
  },
  /** Cuerpo, formularios, tablas, botones y navegación. */
  body: {
    family: 'Montserrat',
    stack: "'Montserrat', 'Helvetica Neue', Arial, sans-serif",
    weights: '100 900',
  },
  /** Etiquetas, overlines, chips y subtítulos de sección. */
  label: {
    family: 'Bricolage Grotesque',
    stack: "'Bricolage Grotesque', 'Montserrat', Arial, sans-serif",
    weights: '200 800',
  },
} as const;

/**
 * Mapeo semántico propuesto para el tema MUI.
 * Los valores de modo oscuro son una propuesta a validar con contraste AA en
 * la Etapa 1; no deben usarse todavía como valores finales del tema.
 */
export const BRAND_SEMANTIC = {
  light: {
    primary: BRAND_COLORS.oliva,
    primaryContrast: '#FFFFFF',
    secondary: BRAND_COLORS.cafe,
    secondaryContrast: '#FFFFFF',
    accent: BRAND_COLORS.ocre,
    accentContrast: BRAND_SUPPORT_COLORS.ink,
    background: BRAND_COLORS.hueso,
    paper: BRAND_SUPPORT_COLORS.paper,
    textPrimary: BRAND_SUPPORT_COLORS.ink,
    textSecondary: '#6A5B4F',
    divider: BRAND_COLORS.arena,
  },
  dark: {
    primary: '#B9B68A',
    primaryContrast: '#241E1A',
    secondary: '#C2A28E',
    secondaryContrast: '#241E1A',
    accent: '#E0A45C',
    accentContrast: '#241E1A',
    background: '#241E1A',
    paper: '#2F2621',
    textPrimary: '#E9E6DC',
    textSecondary: '#B9A99A',
    divider: '#4A4036',
  },
} as const;

/** Rutas públicas de los recursos servidos desde `Portal/public/brand`. */
export const BRAND_ASSETS = {
  logos: {
    horizontalTaglineColor: '/brand/logos/grieta-logo-horizontal-tagline-color.svg',
    horizontalTaglineBlanco: '/brand/logos/grieta-logo-horizontal-tagline-blanco.svg',
    horizontalTaglineNegro: '/brand/logos/grieta-logo-horizontal-tagline-negro.svg',
    horizontalTaglineArena: '/brand/logos/grieta-logo-horizontal-tagline-arena.svg',
    horizontalColor: '/brand/logos/grieta-logo-horizontal-color.svg',
    horizontalBlanco: '/brand/logos/grieta-logo-horizontal-blanco.svg',
    horizontalNegro: '/brand/logos/grieta-logo-horizontal-negro.svg',
    horizontalArena: '/brand/logos/grieta-logo-horizontal-arena.svg',
    stackedColor: '/brand/logos/grieta-logo-stacked-color.svg',
    stackedBlanco: '/brand/logos/grieta-logo-stacked-blanco.svg',
    stackedNegro: '/brand/logos/grieta-logo-stacked-negro.svg',
    isotipoColor: '/brand/logos/grieta-isotipo-color.svg',
    isotipoBlanco: '/brand/logos/grieta-isotipo-blanco.svg',
    isotipoNegro: '/brand/logos/grieta-isotipo-negro.svg',
    isotipoArena: '/brand/logos/grieta-isotipo-arena.svg',
  },
  icons: {
    fincaCrema: '/brand/icons/finca-crema.svg',
    fincaOlivo: '/brand/icons/finca-olivo.svg',
    florCrema: '/brand/icons/flor-crema.svg',
    florOlivo: '/brand/icons/flor-olivo.svg',
    granoCrema: '/brand/icons/grano-crema.svg',
    granoOlivo: '/brand/icons/grano-olivo.svg',
    hojaCrema: '/brand/icons/hoja-crema.svg',
    hojaOlivo: '/brand/icons/hoja-olivo.svg',
    montanaCrema: '/brand/icons/montana-crema.svg',
    montanaOlivo: '/brand/icons/montana-olivo.svg',
    tazaCrema: '/brand/icons/taza-crema.svg',
    tazaOlivo: '/brand/icons/taza-olivo.svg',
  },
  patterns: {
    arcos: '/brand/patterns/arcos.svg',
    espirales: '/brand/patterns/espirales.svg',
    fragmentosIsotipo: '/brand/patterns/fragmentos-isotipo.svg',
    grieta: '/brand/patterns/grieta.svg',
    ramasLinea: '/brand/patterns/ramas-linea.svg',
    ramas: '/brand/patterns/ramas.svg',
  },
  exports: {
    faviconIco: '/brand/exports/favicon/favicon.ico',
    icon512: '/brand/exports/favicon/icon-512.png',
    icon192: '/brand/exports/favicon/icon-192.png',
    appleTouchIcon: '/brand/exports/favicon/apple-touch-icon-180.png',
    ogDefault: '/brand/exports/og/og-default.png',
  },
} as const;
