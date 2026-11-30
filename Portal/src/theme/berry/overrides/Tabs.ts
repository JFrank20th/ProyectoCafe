// ==============================|| OVERRIDES - TABS ||============================== //

import type { Theme } from '@mui/material/styles';

/**
 * Las páginas ya envuelven las tabs en un contenedor con `borderBottom`; el
 * override no duplica esa línea. Solo ajusta tipografía, color y foco para que
 * la pestaña activa use el Oliva de la marca en claro y oscuro.
 */
export default function Tabs(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };

  return {
    MuiTabs: {
      styleOverrides: {
        flexContainer: {
          borderBottom: 'none'
        },
        indicator: {
          height: 3,
          borderTopLeftRadius: 3,
          borderTopRightRadius: 3,
          backgroundColor: vars.palette.primary.main
        }
      }
    },
    MuiTab: {
      styleOverrides: {
        root: {
          color: vars.palette.text.secondary,
          fontWeight: 600,
          '&.Mui-selected': {
            color: vars.palette.primary.main
          },
          '&.Mui-focusVisible': {
            outline: `2px solid ${vars.palette.primary.main}`,
            outlineOffset: -2,
            borderRadius: 4
          },
          ...theme.applyStyles('dark', {
            color: vars.palette.text.secondary,
            '&.Mui-selected': {
              color: vars.palette.primary.main
            }
          })
        }
      }
    }
  };
}
