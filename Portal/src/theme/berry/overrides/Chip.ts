import { withAlpha } from '../color-utils';

import type { ChipProps } from '@mui/material/Chip';
import type { Theme } from '@mui/material/styles';

// ===============================||  OVERRIDES - CHIP  ||=============================== //

type ChipOwnerState = {
  color?: ChipProps['color'];
};

type ChipVariantArgs = {
  ownerState: ChipOwnerState;
  theme: Theme;
};

function getSemanticChipOpacity(color: ChipProps['color']) {
  switch (color) {
    case 'warning':
    case 'accent':
      return 0.22;
    case 'success':
      return 0.18;
    case 'error':
      return 0.14;
    case 'info':
    case 'secondary':
      return 0.12;
    case 'primary':
    default:
      return 0.1;
  }
}

export default function Chip(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };

  return {
    MuiChip: {
      defaultProps: {
        color: 'primary',
        variant: 'light'
      },
      styleOverrides: {
        root: {
          variants: [
            {
              props: { variant: 'light' },
              style: ({ ownerState, theme }: ChipVariantArgs) => {
                const innerVars = theme.vars ?? { palette: theme.palette };
                const colorKey = ownerState.color;

                const paletteColor =
                  colorKey === 'primary'
                    ? innerVars.palette.primary
                    : colorKey === 'secondary'
                      ? innerVars.palette.secondary
                      : colorKey === 'accent'
                        ? innerVars.palette.accent
                        : colorKey === 'error'
                          ? innerVars.palette.error
                          : colorKey === 'warning'
                            ? innerVars.palette.warning
                            : colorKey === 'success'
                              ? innerVars.palette.success
                              : colorKey === 'info'
                                ? innerVars.palette.info
                                : undefined;

                if (!paletteColor) return {};

                const surfaceOpacity = getSemanticChipOpacity(ownerState.color);

                return {
                  color: paletteColor.dark ?? paletteColor.main,
                  backgroundColor: withAlpha(paletteColor.main, surfaceOpacity),
                  border: `1px solid ${withAlpha(paletteColor.main, 0.18)}`,
                  fontWeight: 600,

                  '& .MuiChip-icon, & .MuiChip-deleteIcon': {
                    color: 'inherit'
                  },

                  '&.MuiChip-clickable': {
                    '&:hover': {
                      color: paletteColor.contrastText,
                      backgroundColor: paletteColor.main,
                      borderColor: paletteColor.main
                    }
                  },

                  // En oscuro el texto debe ser claro y el fondo un tinte
                  // translúcido, no una superficie pastel.
                  ...theme.applyStyles('dark', {
                    color: paletteColor.light ?? paletteColor.main,
                    // Un tinte adicional grande baja el contraste del chip
                    // cuando la fila está seleccionada (fondo Oliva). El borde
                    // mantiene la definición sin sacrificar AA.
                    backgroundColor: withAlpha(paletteColor.main, Math.min(0.3, surfaceOpacity + 0.02)),
                    border: `1px solid ${withAlpha(paletteColor.main, 0.4)}`,

                    '&.MuiChip-clickable:hover': {
                      color: paletteColor.contrastText,
                      backgroundColor: paletteColor.main,
                      borderColor: paletteColor.main
                    }
                  })
                };
              }
            },
            {
              props: { variant: 'light', color: 'default' },
              style: {
                color: vars.palette.text.primary,
                backgroundColor: vars.palette.grey[200],
                border: `1px solid ${vars.palette.grey[300]}`,
                fontWeight: 600,
                // En oscuro se usa el nivel 1 (más claro que Paper) y un borde
                // Arena oscurecido para que el chip se lea como etiqueta.
                ...theme.applyStyles('dark', {
                  color: vars.palette.text.primary,
                  backgroundColor: vars.palette.grey[100],
                  borderColor: vars.palette.divider
                })
              }
            },
            {
              props: { variant: 'outlined', color: 'warning' },
              style: {
                borderColor: vars.palette.warning.dark,
                color: vars.palette.warning.dark,
                ...theme.applyStyles('dark', {
                  borderColor: withAlpha(vars.palette.warning.main, 0.6),
                  color: vars.palette.warning.light
                })
              }
            },
            {
              props: { variant: 'outlined', color: 'accent' },
              style: {
                borderColor: vars.palette.accent.dark,
                color: vars.palette.accent.dark,
                ...theme.applyStyles('dark', {
                  borderColor: withAlpha(vars.palette.accent.main, 0.6),
                  color: vars.palette.accent.light
                })
              }
            },
            {
              props: { variant: 'outlined', color: 'success' },
              style: {
                borderColor: vars.palette.success.dark,
                color: vars.palette.success.dark,
                ...theme.applyStyles('dark', {
                  borderColor: withAlpha(vars.palette.success.main, 0.6),
                  color: vars.palette.success.light
                })
              }
            },
            {
              props: { variant: 'outlined', color: 'info' },
              style: {
                borderColor: vars.palette.info.dark,
                color: vars.palette.info.dark,
                ...theme.applyStyles('dark', {
                  borderColor: withAlpha(vars.palette.info.main, 0.6),
                  color: vars.palette.info.light
                })
              }
            },
            {
              props: { variant: 'outlined', color: 'secondary' },
              style: {
                borderColor: vars.palette.secondary.dark,
                color: vars.palette.secondary.dark,
                ...theme.applyStyles('dark', {
                  borderColor: withAlpha(vars.palette.secondary.main, 0.6),
                  color: vars.palette.secondary.light
                })
              }
            }
          ],
          '&.MuiChip-deletable .MuiChip-deleteIcon': {
            color: 'inherit'
          },
          '&.MuiChip-clickable.Mui-focusVisible': {
            outline: `2px solid ${vars.palette.primary.main}`,
            outlineOffset: 2
          }
        }
      }
    }
  };
}
