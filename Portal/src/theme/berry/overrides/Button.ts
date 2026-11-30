// ==============================|| OVERRIDES - BUTTON ||============================== //

import type { Theme } from '@mui/material/styles';

import { withAlpha } from '../color-utils';

/**
 * Botones de la marca: Oliva (primario) y Café (secundario), sin sombras ni
 * degradados. El foco se dibuja con el color primario, que en oscuro es el
 * Oliva claro para mantenerlo visible sobre las superficies Café.
 */
export default function Button(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };

  return {
    MuiIconButton: {
      styleOverrides: {
        root: {
          '&.Mui-focusVisible': {
            outline: `2px solid ${vars.palette.primary.main}`,
            outlineOffset: 2
          }
        }
      }
    },
    MuiListItemButton: {
      styleOverrides: {
        root: {
          '&.Mui-focusVisible': {
            outline: `2px solid ${vars.palette.primary.main}`,
            outlineOffset: -2
          }
        }
      }
    },
    MuiButton: {
      defaultProps: {
        disableElevation: true
      },
      styleOverrides: {
        root: {
          fontWeight: 600,
          boxShadow: 'none',
          '&:hover': {
            boxShadow: 'none'
          },
          '&.Mui-focusVisible': {
            outline: `2px solid ${vars.palette.primary.main}`,
            outlineOffset: 2
          }
        },
        contained: {
          '&:hover': {
            boxShadow: 'none'
          }
        },
        containedPrimary: {
          '&:hover': {
            backgroundColor: vars.palette.primary.dark,
            color: vars.palette.primary.contrastText
          },
          ...theme.applyStyles('dark', {
            // Sobre fondo oscuro se aclara en hover: el Oliva oscuro no
            // alcanza AA con el texto Tinta.
            '&:hover': {
              backgroundColor: vars.palette.primary.light,
              color: vars.palette.primary.contrastText
            }
          })
        },
        containedSecondary: {
          '&:hover': {
            backgroundColor: vars.palette.secondary.dark,
            color: vars.palette.secondary.contrastText
          },
          ...theme.applyStyles('dark', {
            '&:hover': {
              backgroundColor: vars.palette.secondary.light,
              color: vars.palette.secondary.contrastText
            }
          })
        },
        containedWarning: {
          // El texto de warning es Tinta sobre Ocre; al oscurecer el fondo en
          // hover se usa el Ocre claro como texto para conservar el contraste.
          '&:hover, &:active': {
            backgroundColor: vars.palette.warning.dark,
            color: vars.palette.warning.light
          },
          ...theme.applyStyles('dark', {
            '&:hover, &:active': {
              backgroundColor: vars.palette.warning.dark,
              color: vars.palette.warning.contrastText
            }
          })
        },
        containedError: {
          '&:hover': {
            backgroundColor: vars.palette.error.dark,
            color: vars.palette.error.contrastText
          },
          ...theme.applyStyles('dark', {
            '&:hover': {
              backgroundColor: vars.palette.error.light,
              color: vars.palette.error.contrastText
            }
          })
        },
        outlinedPrimary: {
          borderColor: vars.palette.primary.main,
          '&:hover': {
            borderColor: vars.palette.primary.main,
            backgroundColor: withAlpha(vars.palette.primary.main, 0.06)
          }
        },
        outlinedSecondary: {
          borderColor: vars.palette.secondary.main,
          '&:hover': {
            borderColor: vars.palette.secondary.main,
            backgroundColor: withAlpha(vars.palette.secondary.main, 0.06)
          }
        }
      }
    }
  };
}
