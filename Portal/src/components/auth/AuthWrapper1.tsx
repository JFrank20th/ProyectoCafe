'use client';

import type { ReactNode } from 'react';

import Box from '@mui/material/Box';
import { styled } from '@mui/material/styles';

import { BRAND_ASSETS } from '@/brand/tokens';

/**
 * Fondo de autenticación: Hueso con el patrón `grieta.svg` recortado en la
 * esquina inferior derecha. La capa decorativa es puramente visual: no recibe
 * eventos de puntero ni aparece en el árbol de accesibilidad.
 */
const AuthRoot = styled('div')(({ theme }) => ({
  position: 'relative',
  minHeight: '100vh',
  overflow: 'hidden',
  backgroundColor: theme.vars?.palette.background.default ?? theme.palette.background.default,
}));

export function AuthWrapper1({ children }: { children: ReactNode }) {
  return (
    <AuthRoot>
      <Box
        aria-hidden="true"
        sx={(theme) => ({
          position: 'absolute',
          inset: 0,
          zIndex: 0,
          pointerEvents: 'none',
          backgroundImage: `url(${BRAND_ASSETS.patterns.grieta})`,
          backgroundRepeat: 'no-repeat',
          backgroundSize: { xs: '560px auto', sm: '760px auto', md: '960px auto' },
          backgroundPosition: {
            xs: 'right -160px bottom -140px',
            sm: 'right -120px bottom -160px',
            md: 'right -80px bottom -180px',
          },
          opacity: 0.1,
          maskImage: 'linear-gradient(315deg, #000 0%, transparent 70%)',
          WebkitMaskImage: 'linear-gradient(315deg, #000 0%, transparent 70%)',
          ...theme.applyStyles('dark', { opacity: 0.08 }),
        })}
      />
      <Box component="main" sx={{ position: 'relative', zIndex: 1 }}>
        {children}
      </Box>
    </AuthRoot>
  );
}
