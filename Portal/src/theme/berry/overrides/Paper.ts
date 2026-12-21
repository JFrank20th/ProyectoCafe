// ==============================|| OVERRIDES - PAPER ||============================== //

import type { Theme } from '@mui/material/styles';

export default function Paper(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };
  const borderRadius =
    typeof theme.shape.borderRadius === 'number'
      ? `${theme.shape.borderRadius}px`
      : theme.shape.borderRadius;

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
          borderRadius
        },
        outlined: {
          borderColor: vars.palette.divider
        }
      }
    }
  };
}
