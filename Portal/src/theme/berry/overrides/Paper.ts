// ==============================|| OVERRIDES - PAPER ||============================== //

import type { Theme } from '@mui/material/styles';

export default function Paper(theme: Theme, borderRadius: number) {
  const vars = theme.vars ?? { palette: theme.palette };

  return {
    MuiPaper: {
      defaultProps: {
        elevation: 0
      },
      styleOverrides: {
        root: {
          backgroundImage: 'none',
          backgroundColor: vars.palette.background.paper
        },
        rounded: {
          borderRadius: `${borderRadius}px`
        },
        outlined: {
          borderColor: vars.palette.divider
        }
      }
    }
  };
}
