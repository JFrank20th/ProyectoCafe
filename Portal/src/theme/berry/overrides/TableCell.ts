// ==============================|| OVERRIDES - TABLE CELL ||============================== //

import type { Theme } from '@mui/material/styles';

import { withAlpha } from '../color-utils';

export default function TableCell(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };

  return {
    MuiTableCell: {
      styleOverrides: {
        root: {
          borderColor: withAlpha(vars.palette.divider, 0.92),
          paddingTop: theme.spacing(1.75),
          paddingBottom: theme.spacing(1.75),

          // Encabezado neutro cálido (grey.100): Hueso claro en claro y
          // nivel 1 en oscuro, sin reutilizar superficies pastel.
          '&.MuiTableCell-head': {
            fontSize: '0.75rem',
            letterSpacing: '0.08em',
            textTransform: 'uppercase',
            color: vars.palette.text.secondary,
            fontWeight: 600,
            backgroundColor: vars.palette.grey[100],
            borderBottom: `1px solid ${vars.palette.divider}`
          },

          '&.MuiTableCell-body': {
            color: vars.palette.text.primary,
            backgroundColor: 'transparent'
          },

          '&.MuiTableCell-footer': {
            color: vars.palette.text.secondary,
            fontWeight: 600,
            backgroundColor: vars.palette.grey[100]
          }
        }
      }
    }
  };
}
