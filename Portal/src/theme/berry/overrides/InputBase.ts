// ==============================|| OVERRIDES - INPUT BASE ||============================== //

import type { Theme } from '@mui/material/styles';

export default function InputBase(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };

  return {
    MuiInputBase: {
      styleOverrides: {
        root: {
          color: vars.palette.text.primary,

          '&.Mui-disabled': {
            color: vars.palette.text.disabled
          }
        },
        input: {
          color: 'inherit',
          '&::placeholder': {
            color: vars.palette.text.secondary,
            opacity: 1,
            fontSize: '0.875rem'
          },
          '&.Mui-disabled': {
            WebkitTextFillColor: vars.palette.text.disabled
          }
        }
      }
    }
  };
}
