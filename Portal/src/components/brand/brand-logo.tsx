'use client';

import Image from 'next/image';

import Box from '@mui/material/Box';

import { BRAND_ASSETS } from '@/brand/tokens';

export type BrandLogoVariant = 'horizontal' | 'stacked' | 'isotipo';
export type BrandLogoTone = 'color' | 'blanco' | 'negro' | 'arena';

export type BrandLogoProps = {
  /** Lockup oficial que se muestra. */
  variant?: BrandLogoVariant;
  /** Variante cromática del manual. */
  tone?: BrandLogoTone;
  /**
   * Ancho del lockup horizontal/apilado o altura del isotipo, en píxeles.
   * El componente calcula la otra dimensión con la proporción del SVG para no
   * deformar el logotipo.
   */
  size?: number;
  /** Solo aplica a la variante horizontal; el apilado no tiene versión con tagline. */
  withTagline?: boolean;
  /** Cuando el nombre ya está en texto, se oculta a lectores de pantalla. */
  decorative?: boolean;
  /** Precarga el logo cuando está sobre el pliegue (sidebar/header). */
  priority?: boolean;
};

type LogoGeometry = {
  width: number;
  height: number;
};

/**
 * Dimensiones intrínsecas de los SVG recortados al área de tinta.
 * Se mantienen aquí para calcular altura y área de resguardo sin depender de
 * leer el archivo en tiempo de ejecución.
 */
const LOGO_GEOMETRY: Record<'horizontal' | 'horizontalTagline' | 'stacked' | 'isotipo', LogoGeometry> = {
  horizontal: { width: 902.94, height: 208.71 },
  horizontalTagline: { width: 945.61, height: 218.32 },
  stacked: { width: 949.74, height: 639.16 },
  isotipo: { width: 524.47, height: 527 },
};

function resolveSource(variant: BrandLogoVariant, tone: BrandLogoTone, withTagline: boolean): string {
  const logos = BRAND_ASSETS.logos;

  if (variant === 'isotipo') {
    if (tone === 'blanco') return logos.isotipoBlanco;
    if (tone === 'negro') return logos.isotipoNegro;
    if (tone === 'arena') return logos.isotipoArena;
    return logos.isotipoColor;
  }

  if (variant === 'stacked') {
    // El manual no incluye versión Alternativo/Arena del apilado.
    if (tone === 'blanco') return logos.stackedBlanco;
    if (tone === 'negro') return logos.stackedNegro;
    return logos.stackedColor;
  }

  if (withTagline) {
    if (tone === 'blanco') return logos.horizontalTaglineBlanco;
    if (tone === 'negro') return logos.horizontalTaglineNegro;
    if (tone === 'arena') return logos.horizontalTaglineArena;
    return logos.horizontalTaglineColor;
  }

  if (tone === 'blanco') return logos.horizontalBlanco;
  if (tone === 'negro') return logos.horizontalNegro;
  if (tone === 'arena') return logos.horizontalArena;
  return logos.horizontalColor;
}

export function BrandLogo({
  variant = 'horizontal',
  tone = 'color',
  size = 160,
  withTagline = false,
  decorative = false,
  priority = false,
}: BrandLogoProps) {
  const geometryKey = variant === 'horizontal' && withTagline ? 'horizontalTagline' : variant;
  const geometry = LOGO_GEOMETRY[geometryKey];

  const imageWidth = size;
  const imageHeight =
    variant === 'isotipo' ? size : Math.round((size * geometry.height) / geometry.width);

  /**
   * Área de resguardo: 25 % de la altura del isotipo. En horizontal el isotipo
   * ocupa la altura completa del lockup; en apilado se toma la altura total
   * como referencia conservadora (nunca menor al mínimo del manual).
   */
  const safeArea = variant === 'isotipo' ? size * 0.25 : imageHeight * 0.25;

  return (
    <Box
      component="span"
      sx={{
        display: 'inline-flex',
        alignItems: 'center',
        justifyContent: 'center',
        flexShrink: 0,
        lineHeight: 0,
        p: `${safeArea}px`,
      }}
    >
      <Image
        src={resolveSource(variant, tone, withTagline)}
        alt={decorative ? '' : 'Grieta'}
        aria-hidden={decorative ? 'true' : undefined}
        width={imageWidth}
        height={imageHeight}
        priority={priority}
        unoptimized
        style={{
          display: 'block',
          width: imageWidth,
          height: imageHeight,
          objectFit: 'contain',
        }}
      />
    </Box>
  );
}
