// ==============================|| OVERRIDES - BUTTON ||============================== //

import type { Theme } from '@mui/material/styles';

import { withAlpha } from '../color-utils';

/**
 * Botones de la marca: las acciones principales contenidas usan el acento
 * Naranja Ámbar (con texto Tinta para mantener contraste AA); el Oliva sigue
 * siendo el primario de la marca para foco, contornos y navegación. El
 * secundario es Café. Sin sombras ni degradados.
 */
export default function Button(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };
  const accent = vars.palette.accent;
  const action = vars.palette.action;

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
          backgroundColor: accent.main,
          color: accent.contrastText,
          '&:hover, &:active': {
            backgroundColor: accent.dark,
            color: '#FFFFFF'
          },
          '&.Mui-disabled': {
            backgroundColor: action.disabledBackground,
            color: action.disabled
          },
          ...theme.applyStyles('dark', {
            // Sobre fondo oscuro el hover se aclara para conservar contraste
            // con el texto oscuro del acento.
            backgroundColor: accent.main,
            color: accent.contrastText,
            '&:hover, &:active': {
              backgroundColor: accent.light,
              color: accent.contrastText
            },
            '&.Mui-disabled': {
              backgroundColor: action.disabledBackground,
              color: action.disabled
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
