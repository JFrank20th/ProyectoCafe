/**
 * Paleta base del tema Berry alineada con la identidad GRIETA.
 *
 * Fuente de verdad: `src/brand/tokens.ts`. Los colores base son Ocre
 * (#CC8B3F), Arena (#D1C4A1), Oliva (#333C24), Café (#533C2F), Hueso
 * (#E9E6DC) y el acento Naranja Ámbar (#D98B36). El resto de valores son
 * neutros y variantes derivadas para estados interactivos y modo oscuro.
 */
export const berryDefaultColors = {
  // paper & background
  paper: '#FBF8F1',

  // primary (Oliva principal)
  primaryLight: '#E7EBDD',
  primary200: '#BEC7AD',
  primaryMain: '#333C24',
  primaryDark: '#232A18',
  primary800: '#191F11',

  // secondary (Café)
  secondaryLight: '#F0E6DF',
  secondary200: '#CDB4A5',
  secondaryMain: '#533C2F',
  secondaryDark: '#3C2A21',
  secondary800: '#2E2018',

  // accent (Naranja ámbar para acciones principales y destaque)
  accentLight: '#FBEAD5',
  accent200: '#F1C999',
  accentMain: '#D98B36',
  accentDark: '#8E5317',
  accent800: '#6B3E10',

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
  darkPrimaryLight: '#D5DCC8',
  darkPrimaryMain: '#B7C0A5',
  darkPrimaryDark: '#8E987B',
  darkPrimary200: '#CBD2BC',
  darkPrimary800: '#9FA88C',

  // secondary dark (Café claro)
  darkSecondaryLight: '#E0CCBC',
  darkSecondaryMain: '#C2A28E',
  darkSecondaryDark: '#A07E6A',
  darkSecondary200: '#CDB4A5',
  darkSecondary800: '#8A6B58',

  // accent dark (Naranja ámbar)
  darkAccentLight: '#F4C891',
  darkAccent200: '#E9B77A',
  darkAccentMain: '#D98B36',
  darkAccentDark: '#A96521',
  darkAccent800: '#BE782D',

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
