// ==============================|| OVERRIDES - OUTLINED INPUT ||============================== //

import type { Theme } from '@mui/material/styles';

import { withAlpha } from '../color-utils';

export default function OutlinedInput(theme: Theme, outlinedFilled: boolean) {
  const vars = theme.vars ?? { palette: theme.palette };
  const fieldBackground = outlinedFilled ? vars.palette.grey[50] : 'transparent';
  const borderRadius =
    typeof theme.shape.borderRadius === 'number'
      ? `${theme.shape.borderRadius}px`
      : theme.shape.borderRadius;

  return {
    MuiOutlinedInput: {
      styleOverrides: {
        root: {
          background: fieldBackground,
          borderRadius,

          // El borde del input es información visual del control: se usa el
          // neutro cálido 400 para alcanzar 3:1 sobre Paper (AA no textual),
          // a diferencia de los divisores decorativos, que conservan Arena.
          '& .MuiOutlinedInput-notchedOutline': {
            borderColor: vars.palette.grey[400]
          },

          '&:hover .MuiOutlinedInput-notchedOutline': {
            borderColor: withAlpha(vars.palette.primary.main, 0.7)
          },

          '&.Mui-focused .MuiOutlinedInput-notchedOutline': {
            borderColor: vars.palette.primary.main,
            borderWidth: 2
          },

          '&.Mui-disabled': {
            background: vars.palette.grey[100],

            '& .MuiOutlinedInput-notchedOutline': {
              borderColor: vars.palette.divider
            }
          },

          '&.MuiInputBase-multiline': {
            padding: 1
          },

          // En oscuro el borde Arena no contrasta con Paper; se usa el neutro
          // de entrada y el mismo foco Oliva claro.
          ...theme.applyStyles('dark', {
            '& .MuiOutlinedInput-notchedOutline': {
              borderColor: vars.palette.grey[400]
            },

            '&:hover .MuiOutlinedInput-notchedOutline': {
              borderColor: vars.palette.primary.main
            },

            '&.Mui-focused .MuiOutlinedInput-notchedOutline': {
              borderColor: vars.palette.primary.main
            }
          })
        },
        input: {
          fontWeight: 500,
          background: 'transparent',
          padding: '15.5px 14px',
          borderRadius,

          '&.MuiInputBase-inputSizeSmall': {
            padding: '10px 14px',

            '&.MuiInputBase-inputAdornedStart': {
              paddingLeft: 0
            }
          }
        },
        inputAdornedStart: {
          paddingLeft: 4
        },
        notchedOutline: {
          borderRadius
        }
      }
    }
  };
}
