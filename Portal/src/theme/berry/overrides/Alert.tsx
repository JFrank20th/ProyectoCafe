import { withAlpha } from '../color-utils';

import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined';

import type { AlertProps } from '@mui/material/Alert';
import type { Theme } from '@mui/material/styles';

// ==============================|| OVERRIDES - ALERT ||============================== //

type AlertOwnerState = {
  severity?: AlertProps['severity'];
};

type VariantArgs = {
  ownerState: AlertOwnerState;
};

export default function Alert(theme: Theme) {
  const vars = theme.vars ?? { palette: theme.palette };

  const getPaletteColor = (severity: AlertProps['severity'] | undefined) =>
    severity ? vars.palette[severity] : vars.palette.info;

  const getCommonStyles = (ownerState: AlertOwnerState) => {
    const paletteColor = getPaletteColor(ownerState.severity);

    return {
      paletteColor,
      textColor: paletteColor.dark ?? paletteColor.main,
      filledTextColor: paletteColor.contrastText,
    };
  };

  const standardVariant = ({ ownerState }: VariantArgs) => {
    const { paletteColor, textColor } = getCommonStyles(ownerState);

    return {
      color: textColor,
      backgroundColor: withAlpha(paletteColor.main, 0.12),
      border: `1px solid ${withAlpha(paletteColor.main, 0.16)}`,
      '& .MuiAlert-icon': { color: textColor },
      ...theme.applyStyles('dark', {
        color: paletteColor.light ?? paletteColor.main,
        backgroundColor: withAlpha(paletteColor.main, 0.16),
        borderColor: withAlpha(paletteColor.main, 0.32),
        '& .MuiAlert-icon': { color: paletteColor.light ?? paletteColor.main }
      })
    };
  };

  const outlinedVariant = ({ ownerState }: VariantArgs) => {
    const { paletteColor, textColor } = getCommonStyles(ownerState);
    const darkTextColor = paletteColor.light ?? paletteColor.main;

    return {
      color: textColor,
      backgroundColor: withAlpha(paletteColor.main, 0.04),
      borderColor: withAlpha(paletteColor.main, 0.34),
      '& .MuiAlert-icon': { color: textColor },
      ...theme.applyStyles('dark', {
        color: darkTextColor,
        backgroundColor: withAlpha(paletteColor.main, 0.08),
        borderColor: withAlpha(paletteColor.main, 0.48),
        '& .MuiAlert-icon': { color: darkTextColor }
      })
    };
  };

  const filledVariant = ({ ownerState }: VariantArgs) => {
    const { paletteColor, filledTextColor } = getCommonStyles(ownerState);

    return {
      color: filledTextColor,
      backgroundColor: paletteColor.main,
      '& .MuiAlert-icon': {
        color: filledTextColor
      }
    };
  };

  return {
    MuiAlert: {
      defaultProps: {
        iconMapping: {
          primary: <InfoOutlinedIcon sx={{ fontSize: 'inherit' }} />
        }
      },
      styleOverrides: {
        root: {
          alignItems: 'center',
          borderRadius:
            typeof theme.shape.borderRadius === 'number'
              ? `${theme.shape.borderRadius + 4}px`
              : theme.shape.borderRadius,
          backgroundImage: 'none',
          '& .MuiAlert-message': {
            color: 'inherit',
            padding: '2px 0'
          },
          '& .MuiAlert-action': {
            color: 'inherit'
          },
          variants: [
            { props: { variant: 'standard' }, style: standardVariant },
            { props: { variant: 'outlined' }, style: outlinedVariant },
            { props: { variant: 'filled' }, style: filledVariant }
          ]
        },
        outlined: { border: '1px dashed' }
      }
    }
  };
}
