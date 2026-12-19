import type { CSSProperties } from 'react';

declare module '@mui/material/styles' {
  interface Palette {
    accent: Palette['primary'];
    orange: Palette['primary'];
    dark: Palette['primary'];
  }

  interface PaletteOptions {
    accent?: PaletteOptions['primary'];
    orange?: PaletteOptions['primary'];
    dark?: PaletteOptions['primary'];
  }

  interface PaletteColor {
    200?: string;
    800?: string;
    900?: string;
  }

  interface SimplePaletteColorOptions {
    200?: string;
    800?: string;
    900?: string;
  }

  interface TypeText {
    dark?: string;
    hint?: string;
    heading?: string;
  }

  interface TypographyVariants {
    commonAvatar: CSSProperties;
    smallAvatar: CSSProperties;
    mediumAvatar: CSSProperties;
    largeAvatar: CSSProperties;
  }

  interface TypographyVariantsOptions {
    commonAvatar?: CSSProperties;
    smallAvatar?: CSSProperties;
    mediumAvatar?: CSSProperties;
    largeAvatar?: CSSProperties;
  }

  // Útil para portar patrones de Berry sin forzar `any`
  interface Theme {
    customShadows?: Record<string, string>;
  }

  interface ThemeOptions {
    customShadows?: Record<string, string>;
  }
}

declare module '@mui/material/Button' {
  interface ButtonPropsColorOverrides {
    accent: true;
  }
}

declare module '@mui/material/Chip' {
  interface ChipPropsColorOverrides {
    accent: true;
  }
}

declare module '@mui/material/Fab' {
  interface FabPropsColorOverrides {
    accent: true;
  }
}
