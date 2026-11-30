/**
 * Paleta base del tema Berry alineada con la identidad GRIETA.
 *
 * Fuente de verdad: `src/brand/tokens.ts`. Los cinco colores oficiales son
 * Ocre (#CC8B3F), Arena (#D1C4A1), Oliva (#68633E), Café (#533C2F) y
 * Hueso (#E9E6DC). El resto de valores son neutros y variantes derivadas
 * para estados interactivos y modo oscuro.
 */
export const berryDefaultColors = {
  // paper & background
  paper: '#FBF8F1',

  // primary (Oliva)
  primaryLight: '#EFEBDD',
  primary200: '#C9C6A8',
  primaryMain: '#68633E',
  primaryDark: '#4F4B2E',
  primary800: '#3C3923',

  // secondary (Café)
  secondaryLight: '#F0E6DF',
  secondary200: '#CDB4A5',
  secondaryMain: '#533C2F',
  secondaryDark: '#3C2A21',
  secondary800: '#2E2018',

  // success (verde oliva funcional, distinto del primario)
  successLight: '#E3EBDD',
  success200: '#B9C9A8',
  successMain: '#4F7A52',
  successDark: '#355B39',

  // error (terracota cálido)
  errorLight: '#F4E0DA',
  errorMain: '#B5543C',
  errorDark: '#8A3E2B',

  // orange (variante cálida del Ocre)
  orangeLight: '#F6E7D1',
  orangeMain: '#CC8B3F',
  orangeDark: '#8A5A20',

  // warning (Ocre con texto Tinta)
  warningLight: '#F6E7D1',
  warningMain: '#CC8B3F',
  warningDark: '#7A4E1D',

  // info (neutro frío controlado)
  infoLight: '#DCE9E6',
  infoMain: '#3E6F6A',
  infoDark: '#2F5551',

  // grey (neutros cálidos derivados de Hueso/Arena/Café/Tinta)
  grey50: '#FBF8F1',
  grey100: '#F4EFE5',
  grey200: '#E9E6DC',
  grey300: '#D1C4A1',
  grey400: '#8F806B',
  grey500: '#8A7B6D',
  grey600: '#6A5B4F',
  grey700: '#533C2F',
  grey900: '#2E3111',

  // ==============================|| DARK THEME VARIANTS ||============================== //

  // paper & background
  darkPaper: '#2F2621',
  darkBackground: '#241E1A',

  // dark 800 & 900
  darkLevel1: '#362C26',
  darkLevel2: '#241E1A',
  darkBorder: '#4A4036',
  darkInputBorder: '#8A7B6D',

  // text variants
  darkTextTitle: '#E9E6DC',
  darkTextPrimary: '#E9E6DC',
  darkTextSecondary: '#B9A99A',

  // primary dark (Oliva claro para contraste sobre fondo oscuro)
  darkPrimaryLight: '#D6D3AE',
  darkPrimaryMain: '#B9B68A',
  darkPrimaryDark: '#8E8B62',
  darkPrimary200: '#C9C6A8',
  darkPrimary800: '#A5A279',

  // secondary dark (Café claro)
  darkSecondaryLight: '#E0CCBC',
  darkSecondaryMain: '#C2A28E',
  darkSecondaryDark: '#A07E6A',
  darkSecondary200: '#CDB4A5',
  darkSecondary800: '#8A6B58',

  // success dark
  darkSuccessLight: '#B7D8B8',
  darkSuccess200: '#9ACB9D',
  darkSuccessMain: '#7FBF85',
  darkSuccessDark: '#5C9A63',

  // error dark
  darkErrorLight: '#F0B8A8',
  darkErrorMain: '#E08A72',
  darkErrorDark: '#C46A52',

  // orange dark
  darkOrangeLight: '#F2C88F',
  darkOrangeMain: '#E0A45C',
  darkOrangeDark: '#C98B45',

  // warning dark (Ocre claro)
  darkWarningLight: '#F2C88F',
  darkWarningMain: '#E0A45C',
  darkWarningDark: '#C98B45',

  // info dark
  darkInfoLight: '#AFD3CE',
  darkInfoMain: '#7FB5AE',
  darkInfoDark: '#5F9690',
} as const;
