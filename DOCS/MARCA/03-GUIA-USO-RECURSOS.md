# Guía de uso e implementación de la marca

**Marca:** Grieta — `Café · Encuentro · Origen`  
**Aplicación:** Portal de gestión ProyectoCafe  
**Objetivo:** aplicar la identidad del manual sin alterar la estructura, los flujos ni la lógica de negocio.

---

## 1. Principios

1. **Una sola fuente de verdad.** Colores, fuentes, nombre y rutas viven en `Portal/src/brand/tokens.ts`.
2. **Marca primero, plantilla después.** El tema Berry se adapta a Grieta; no se agregan capas visuales que compitan con la marca.
3. **Contraste y legibilidad.** La identidad no justifica texto ilegible: se valida AA en claro y oscuro.
4. **Decoración con moderación.** Patrones e ilustraciones acompañan; no sustituyen información ni saturan tablas.
5. **Coherencia entre módulos.** Un mismo estado usa el mismo color, tipografía y tratamiento en Administración, Inventario, Ventas y Compras.

---

## 2. Mapeo de color al tema

### 2.1 Modo claro

| Token MUI | Valor propuesto | Origen | Uso |
| --- | --- | --- | --- |
| `primary.main` | `#68633E` | Oliva | Botones principales, selección, enlaces, foco. |
| `primary.light` | `#EFEBDD` | Oliva 10 % sobre Hueso | Fondos suaves, hover. |
| `primary.dark` | `#4F4B2E` | Oliva oscurecido | Hover/pressed. |
| `primary.contrastText` | `#FFFFFF` | — | Texto sobre Oliva. |
| `secondary.main` | `#533C2F` | Café | Estructura, roles, títulos de auth. |
| `secondary.light` | `#F0E6DF` | Café 8 % sobre Hueso | Fondos suaves. |
| `secondary.dark` | `#3C2A21` | Café oscurecido | Hover/pressed. |
| `secondary.contrastText` | `#FFFFFF` | — | Texto sobre Café. |
| `warning.main` | `#CC8B3F` | Ocre | Acentos, cosecha, warning. |
| `warning.contrastText` | `#2E3111` | Tinta | Texto sobre Ocre. |
| `background.default` | `#E9E6DC` | Hueso | Fondo general. |
| `background.paper` | `#FBF8F1` | Paper | Tarjetas, tablas, diálogos. |
| `text.primary` | `#2E3111` | Tinta | Texto principal. |
| `text.secondary` | `#6A5B4F` | Café grisáceo | Texto secundario. |
| `text.heading` | `#2E3111` | Tinta | Títulos. |
| `divider` | `#D1C4A1` | Arena | Bordes y divisores. |
| `grey.100` | `#F4EFE5` | Hueso claro | Fondos alternos. |
| `grey.200` | `#E9E6DC` | Hueso | Superficies neutras. |
| `grey.300` | `#D1C4A1` | Arena | Bordes. |
| `grey.500` | `#8A7B6D` | Neutro cálido | Texto deshabilitado. |
| `grey.700` | `#533C2F` | Café | Texto fuerte. |
| `grey.900` | `#2E3111` | Tinta | Máximo contraste. |

### 2.2 Modo oscuro

| Token MUI | Valor propuesto | Uso |
| --- | --- | --- |
| `primary.main` | `#B9B68A` | Oliva claro para contraste. |
| `primary.light` | `#D6D3AE` | Hover/texto. |
| `primary.dark` | `#8E8B62` | Pressed. |
| `secondary.main` | `#C2A28E` | Café claro. |
| `secondary.light` | `#E0CCBC` | Texto/detalle. |
| `warning.main` | `#E0A45C` | Ocre claro. |
| `background.default` | `#241E1A` | Fondo. |
| `background.paper` | `#2F2621` | Tarjetas. |
| `text.primary` | `#E9E6DC` | Hueso. |
| `text.secondary` | `#B9A99A` | Neutro claro. |
| `divider` | `#4A4036` | Bordes. |

> Los valores de modo oscuro son una base; la Etapa 1 debe validar contraste real sobre los componentes y ajustar si alguna combinación no alcanza AA.

### 2.3 Reglas semánticas

- **No** usar el color como único indicador de estado: acompañar con texto e icono.
- **Success:** verde oliva funcional, distinto del primario; no usar Oliva para “éxito” si también es el color de acción.
- **Error:** terracota cálido; no usar Ocre para errores.
- **Warning:** Ocre con texto Tinta; nunca blanco sobre Ocre.
- **Info:** neutro frío controlado (verde azulado apagado), solo si no compite con la marca.
- **Charts:** derivar una secuencia de Oliva, Ocre, Café, Arena y un verde/terracota funcional; documentarla en la etapa de componentes.

---

## 3. Tipografía

### 3.1 Escala propuesta

| Variante MUI | Familia | Tamaño | Peso | Uso |
| --- | --- | --- | --- | --- |
| `h1` | Fraunces | 2.125rem | 600 | Títulos de página excepcionales. |
| `h2` | Fraunces | 1.5rem | 600 | Títulos de auth, cabeceras. |
| `h3` | Fraunces | 1.25rem | 600 | Títulos de sección. |
| `h4` | Fraunces | 1.125rem | 600 | Títulos de card/diálogo. |
| `h5` | Montserrat | 0.875rem | 600 | Subtítulos y labels fuertes. |
| `h6` | Bricolage Grotesque | 0.75rem | 600 | Overlines/etiquetas. |
| `subtitle1` | Montserrat | 0.875rem | 500 | Apoyo. |
| `subtitle2` | Montserrat | 0.75rem | 500 | Apoyo secundario. |
| `body1` | Montserrat | 0.875rem | 400 | Texto principal. |
| `body2` | Montserrat | 0.8125rem | 400 | Texto denso/tablas. |
| `caption` | Montserrat | 0.75rem | 400 | Metadatos. |
| `button` | Montserrat | 0.875rem | 600 | Botones. |
| `overline` | Bricolage Grotesque | 0.6875rem | 600 | Etiquetas en mayúsculas, tracking 0.08em. |

### 3.2 Reglas

- **Fraunces** solo en títulos y cifras editoriales; nunca en párrafos, tablas o formularios.
- **Montserrat** es la base de lectura; mantener tamaños actuales para no romper densidad.
- **Bricolage Grotesque** se usa con moderación: overlines, chips, subtítulos de sección y tagline. No usar en bloques largos.
- **Capitalización:** los botones mantienen `textTransform: 'none'` o `capitalize`; no usar mayúsculas sostenidas en acciones.
- **Carga:** `next/font/local` con `display: 'swap'`, `preload` solo para Montserrat y variables CSS para las tres familias.
- **Migración:** eliminar `@fontsource/inter`, `poppins` y `roboto` cuando ningún componente los use; sanear `localStorage` para que un valor antiguo caiga en Montserrat.

---

## 4. Logotipo

### 4.1 Selección por contexto

| Contexto | Variante |
| --- | --- |
| Login/registro | Apilado Full Color sobre Hueso; apilado blanco si el fondo es Café. |
| Sidebar abierto | Horizontal sin tagline Full Color. |
| Sidebar colapsado | Isotipo Full Color. |
| Header | Horizontal sin tagline o wordmark textual con Fraunces; no ambos. |
| Favicon/PWA | Isotipo sobre Hueso (exportaciones listas). |
| Open Graph | `og-default.png`. |
| Empty states | Isotipo o icono ilustrado, no el lockup completo. |
| Footer | Wordmark discreto o nombre en Fraunces; tagline en Bricolage. |

### 4.2 Componente propuesto

```tsx
<BrandLogo
  variant="horizontal" | "stacked" | "isotipo"
  tone="color" | "blanco" | "negro" | "arena"
  size={32}            // altura del isotipo o ancho según variante
  withTagline={false}
  decorative={false}
/>
```

- Usar `next/image` con `width`/`height` explícitos para evitar CLS. Para SVG, usar `unoptimized` o un `<img>`; no habilitar `dangerouslyAllowSVG` sin revisión de seguridad.
- `alt="Grieta"` en el lockup; `alt=""` si es decorativo y el nombre ya está en texto.
- La variante `arena` del componente corresponde al archivo **Alternativo** del manual (`#DCCBAD`), no al Arena oficial (`#D1C4A1`).
- Aplicar `object-fit: contain` y no deformar.
- Área de resguardo: 25 % de la altura del isotipo; implementarla con `padding` o `gap`, no dentro del SVG.

### 4.3 Prohibiciones

- Recolorear, invertir, rotar, inclinar, aplicar sombras o degradados.
- Usar el logo como patrón o fondo de texto.
- Separar isotipo y wordmark fuera del lockup oficial.
- Colocar Full Color sobre Café/Oliva sin probar contraste; usar Blanco/Arena.
- Usar la versión con tagline en tamaños menores a 160 px de ancho.

---

## 5. Patrones e ilustraciones

### 5.1 Patrones

- Capa decorativa con opacidad 8–15 %, `pointer-events: none`, `aria-hidden="true"`.
- En auth: patrón `grieta.svg` o `ramas-linea.svg` en una esquina, con máscara/desvanecido.
- En cabeceras: `arcos.svg` o `espirales.svg` recortados.
- Nunca detrás de tablas, formularios, texto pequeño o diálogos con mucho contenido.
- En modo oscuro, usar versiones con opacidad menor o filtro de luminosidad.

### 5.2 Iconos ilustrados

- Empty states: icono 64–96 px, centrado, con título Fraunces y texto Montserrat.
- Cabeceras de módulo: 32–40 px junto al título.
- Fondo claro → variante olivo; fondo oscuro → variante crema.
- No usarlos como iconos de acción ni dentro de botones.

---

## 6. Reglas por componente

### Layout y navegación

- **AppBar/Header:** fondo Paper, borde inferior Arena, altura actual. Wordmark a la izquierda, acciones a la derecha. No duplicar nombre en header y sidebar en desktop.
- **Sidebar:** cabecera con logo horizontal; colapsado con isotipo. El nombre de la app no compite con el usuario. Mantener el chip de versión.
- **Breadcrumbs:** título de página en Fraunces h4; ruta en Montserrat caption. No cambiar la estructura.
- **Footer:** `© {year} Grieta.` + tagline en Bricolage; versión discreta.

### Autenticación

- Fondo Hueso con patrón sutil; tarjeta Paper con sombra actual.
- Logo apilado, título en Fraunces Café, subtítulo Montserrat.
- Botón principal Oliva; enlace secundario Café/Oliva.
- No cambiar campos, validaciones ni flujo.

### Tablas y datos

- Encabezado con `grey.100`, texto `text.secondary`, borde Arena.
- Hover/selección con tinte Oliva suave.
- Cifras alineadas a la derecha; no usar Fraunces en tablas.
- Chips de estado con las reglas de `Chip.ts`; warning con texto Tinta.

### Formularios

- Labels Montserrat 500; inputs con borde neutro cálido (`grey.400`) para 3:1 y foco Oliva. Arena se reserva para divisores decorativos.
- Errores con terracota y texto, no solo borde.
- Mantener densidad y tamaños actuales.

### Botones

- Primario: Oliva, texto blanco, radio actual.
- Secundario: Café, texto blanco.
- Outlined: borde Oliva/Café, texto correspondiente.
- Destructivo: terracota; no Ocre.
- No usar degradados ni sombras nuevas.

### Chips y alerts

- Mantener la lógica de `Chip.ts` y `Alert.tsx`.
- Warning: Ocre claro + texto Tinta.
- Success/error/info: armonizar con la paleta, sin verdes/azules chillones.
- `filled` solo para alta prioridad.

### Diálogos y cards

- Paper, borde Arena, sombra actual.
- Título Fraunces h4; contenido Montserrat.
- No añadir logos grandes dentro de diálogos operativos.

### Empty states y dashboard

- Dashboard sigue vacío por decisión funcional; no agregar contenido no solicitado.
- Empty states de módulos: icono ilustrado + título Fraunces + texto Montserrat + acción primaria.

---

## 7. Modo oscuro

- Fondo Café muy oscuro (`#241E1A`), Paper (`#2F2621`), texto Hueso.
- Primario claro (`#B9B68A`) para que contraste sobre fondo; no usar Oliva oscuro.
- Sombras más profundas y bordes Café/Arena oscurecidos.
- Patrones con opacidad reducida; iconos en variante crema.
- Validar tablas, chips y alerts: los fondos pastel del modo claro no se reutilizan.

---

## 8. Accesibilidad y calidad

- Contraste AA en texto normal y grande; revisar con herramienta antes de cerrar cada etapa.
- Foco visible en todos los interactivos (Oliva en claro, Oliva claro en oscuro).
- `alt` correcto en logos; `aria-hidden` en patrones.
- No transmitir estados solo por color.
- Respetar `prefers-reduced-motion` si se animan patrones.
- Mantener navegación por teclado y lectores de pantalla.
- Revisar en 320, 768, 1024 y 1440 px.

---

## 9. Lista de verificación para cada etapa

**Estado Etapa 6:** verificada y cerrada el 30/11/2026. Evidencia en
`DOCS/MARCA/06-QA-CIERRE.md` y `DOCS/MARCA/capturas/etapa-6/`.

- [x] No se modificó lógica de negocio, endpoints, auth ni base de datos.
- [x] Los valores salen de `tokens.ts`; no hay hex duplicados.
- [x] Claro y oscuro cumplen contraste.
- [x] El logo no se deforma y tiene área de resguardo.
- [x] Las fuentes cargan sin bloquear el render y sin CLS.
- [x] `localStorage` antiguo no rompe la tipografía.
- [x] Los textos visibles usan Grieta, no ProyectoCafe.
- [x] No se añadieron patrones detrás de contenido denso.
- [x] `npm run lint`, `npm run type-check`, `npm test` y `npm run build` pasan.
- [x] Se actualizó la documentación de la etapa.
