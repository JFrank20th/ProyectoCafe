// ==============================|| OVERRIDES - TABLE ROW ||============================== //

import type { Theme } from '@mui/material/styles';

import { withAlpha } from '../color-utils';

export default function TableRow(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };

  return {
    MuiTableRow: {
      styleOverrides: {
        root: {
          transition: 'background-color 160ms ease, border-color 160ms ease',

          // Solo la última fila del cuerpo elimina el borde; el encabezado
          // conserva la línea Arena que lo separa de los datos.
          'tbody &:last-of-type .MuiTableCell-root': {
            borderBottom: 'none'
          },

          '&.MuiTableRow-hover:hover': {
            backgroundColor: withAlpha(vars.palette.primary.main, 0.05)
          },

          '&.Mui-selected': {
            backgroundColor: withAlpha(vars.palette.primary.main, 0.1)
          },

          '&.Mui-selected:hover': {
            backgroundColor: withAlpha(vars.palette.primary.main, 0.14)
          },

          // El Oliva claro sobre Café necesita un poco más de presencia para
          // que hover y selección se distingan sin convertirse en bloques.
          ...theme.applyStyles('dark', {
            '&.MuiTableRow-hover:hover': {
              backgroundColor: withAlpha(vars.palette.primary.main, 0.08)
            },
            '&.Mui-selected': {
              backgroundColor: withAlpha(vars.palette.primary.main, 0.14)
            },
            '&.Mui-selected:hover': {
              backgroundColor: withAlpha(vars.palette.primary.main, 0.18)
            }
          })
        }
      }
    }
  };
}
