# Etapa 1 — Fundación visual (implementada)

**Estado:** completada.  
**Alcance:** tokens de color, tipografía de marca, variables CSS, configuración de UI y validación de contraste. No se modificaron nombres, logos, autenticación, metadatos ni lógica de negocio.

## 1. Archivos modificados

| Archivo | Cambio |
| --- | --- |
| `Portal/src/theme/berry/default-colors.ts` | Paleta oficial y neutros derivados para claro/oscuro. |
| `Portal/src/theme/berry/palette.ts` | Mapeo de `primary`, `secondary`, `warning`, `success`, `error`, `info`, `grey`, `text`, `background` y `divider`. |
| `Portal/src/theme/berry/typography.ts` | Fraunces en títulos, Montserrat en cuerpo/UI, Bricolage Grotesque en etiquetas. |
| `Portal/src/theme/berry/overrides/Alert.tsx` | Texto de alerts `filled` desde `contrastText`. |
| `Portal/src/theme/berry/overrides/Chip.ts` | Hover de chips desde `contrastText`. |
| `Portal/src/app/layout.tsx` | `next/font/local` para las tres familias; variables `--font-brand-*`. |
| `Portal/src/app/globals.css` | Variables HSL alineadas a la paleta; familia base Montserrat. |
| `Portal/src/lib/ui-config/defaults.ts` | Default Montserrat, solo familias de marca y saneo de valores heredados. |
| `Portal/src/providers/ui-config-provider.tsx` | Usa `sanitizeFontFamily` al leer y actualizar el estado. |
| `Portal/package.json`, `Portal/package-lock.json` | Retiradas las dependencias `@fontsource/inter`, `poppins` y `roboto`. |
| `Portal/src/tests/ui-brand.test.ts` | Pruebas de saneo de fuente y roles tipográficos. |

## 2. Paleta aplicada

| Rol | Claro | Oscuro |
| --- | --- | --- |
| Primario (Oliva) | `#68633E` | `#B9B68A` |
| Secundario (Café) | `#533C2F` | `#C2A28E` |
| Warning (Ocre) | `#CC8B3F` con texto Tinta | `#E0A45C` con texto oscuro |
| Fondo | `#E9E6DC` (Hueso) | `#241E1A` |
| Paper | `#FBF8F1` | `#2F2621` |
| Texto principal | `#2E3111` (Tinta) | `#E9E6DC` (Hueso) |
| Texto secundario | `#6A5B4F` | `#B9A99A` |
| Bordes/divisores | `#D1C4A1` (Arena) | `#4A4036` |

Los bordes de campos usan un neutro cálido más oscuro que Arena (`grey.400`) para alcanzar 3:1 sobre Paper; los divisores decorativos mantienen Arena según la guía.

## 3. Contraste validado (WCAG AA)

| Combinación | Ratio |
| --- | --- |
| Tinta sobre Hueso | 10.76:1 |
| Blanco sobre Oliva | 6.10:1 |
| Blanco sobre Café | 10.22:1 |
| Tinta sobre Ocre | 4.69:1 |
| Hueso sobre fondo oscuro | 13.18:1 |
| Oliva claro sobre fondo oscuro | 7.93:1 |
| Café claro sobre fondo oscuro | 6.94:1 |
| Ocre claro sobre fondo oscuro | 7.55:1 |

Los acentos suaves (`soft-accent.ts`) mantienen texto oscuro sobre fondos pastel en claro y texto claro sobre tintes translúcidos en oscuro; no requirieron cambios.

## 4. Tipografía

- **Fraunces**: `h1`–`h4`.
- **Montserrat**: cuerpo, formularios, botones, tablas y navegación.
- **Bricolage Grotesque**: `h6`, `overline`, chips y etiquetas.

Carga con `next/font/local`, `display: 'swap'`, preload solo de Montserrat y `adjustFontFallback` en las tres familias. Un valor antiguo de `localStorage` (`Roboto`, `Inter`, `Poppins`) se normaliza a Montserrat.

## 5. Capturas

En `DOCS/MARCA/capturas/etapa-1`:

- `login-claro.jpg`, `login-oscuro.jpg`
- `dashboard-claro.jpg`, `dashboard-oscuro.jpg`
- `inventario-claro.jpg`, `inventario-oscuro.jpg`
- `ventas-claro.jpg`, `ventas-oscuro.jpg`

## 6. Validación

`npm run lint`, `npm run type-check`, `npm test` (153 pruebas) y `npm run build` finalizan correctamente. El único aviso de lint es preexistente: `Divider` sin usar en `venta-detalle-dialog.tsx`.
