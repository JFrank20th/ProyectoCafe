// ==============================|| OVERRIDES - LIST ITEM BUTTON ||============================== //

import type { Theme } from '@mui/material/styles';

import { withAlpha } from '../color-utils';

/**
 * Navegación lateral y listas: el elemento seleccionado usa el acento Naranja
 * Ámbar (fondo suave y texto/icono oscuro en claro; tinte translúcido y texto
 * claro en oscuro). El hover mantiene el mismo acento con menor intensidad.
 */
export default function ListItemButton(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };
  const highlight = vars.palette.accent;

  return {
    MuiListItemButton: {
      styleOverrides: {
        root: {
          color: vars.palette.text.primary,
          paddingTop: '10px',
          paddingBottom: '10px',

          '&.Mui-selected': {
            color: highlight.dark,
            backgroundColor: highlight.light,
            '&:hover': {
              backgroundColor: highlight.light,
            },
            '& .MuiListItemIcon-root': {
              color: highlight.dark,
            },
            '& .MuiListItemText-primary': {
              color: highlight.dark,
            },

            // En oscuro el fondo pastel se cambia por un tinte translúcido
            // para mantener legible el texto claro.
            ...theme.applyStyles('dark', {
              color: highlight.light,
              backgroundColor: withAlpha(highlight.main, 0.2),
              '&:hover': {
                backgroundColor: withAlpha(highlight.main, 0.26),
              },
              '& .MuiListItemIcon-root': {
                color: highlight.light,
              },
              '& .MuiListItemText-primary': {
                color: highlight.light,
              },
            }),
          },

          '&:hover': {
            backgroundColor: withAlpha(highlight.main, 0.1),
            color: highlight.dark,
            '& .MuiListItemIcon-root': {
              color: highlight.dark,
            },
            '& .MuiListItemText-primary': {
              color: highlight.dark,
            },

            ...theme.applyStyles('dark', {
              backgroundColor: withAlpha(highlight.main, 0.12),
              color: highlight.light,
              '& .MuiListItemIcon-root': {
                color: highlight.light,
              },
              '& .MuiListItemText-primary': {
                color: highlight.light,
              },
            }),
          },
        },
      },
    },
  };
}
