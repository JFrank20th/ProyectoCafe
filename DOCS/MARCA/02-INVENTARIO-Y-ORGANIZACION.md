# Inventario de marca y organización de recursos

**Fuente:** `C:\Users\Frank(work)\OneDrive - KinPOS Corporation\Escritorio\Marca`  
**Destino:** `C:\ProyectoCafe`  
**Fecha:** 30 de noviembre de 2026

---

## 1. Inventario del manual

| Categoría | Contenido disponible | Formatos | Uso previsto |
| --- | --- | --- | --- |
| Logotipo y variaciones | 39 archivos: horizontal con/sin tagline, apilado e isotipo; variantes Full Color, Blanco, Negro, Escala de Grises y Alternativo (Arena). | SVG, PNG, AI | Web, impresión, merch. |
| Tipografías | 3 familias: Fraunces, Montserrat y Bricolage Grotesque. Cada una con fuente variable, instancias estáticas y licencia OFL. | TTF, TXT | UI y materiales. |
| Colorimetría | 5 colores oficiales con RGB y CMYK: Ocre, Arena, Oliva, Café y Hueso. | PDF, AI | Tokens de diseño. |
| Iconos | 6 motivos (Finca, Flor, Grano, Hoja, Montaña, Taza) en 3 presentaciones: sobre claro, círculo crema y crema sobre olivo; además de versiones sin fondo en crema y olivo. | SVG, PNG, JPG, AI | Ilustración editorial, empty states. |
| Patrones | 6 patrones: Arcos, Espirales, Fragmentos del isotipo, Grieta, Ramas en línea y Ramas. | SVG, JPG, AI | Fondos decorativos. |
| Fuentes editables | 4 archivos `.ai` (logotipo, colorimetría, iconos, patrones). | AI | Diseño, no runtime. |

> Los archivos originales del manual **no se modificaron ni eliminaron**. Las copias del repositorio son adaptaciones para web (recorte de viewBox, exportaciones PNG/ICO) o copias exactas de recursos seleccionados.

---

## 2. Paleta oficial

| Nombre | HEX | RGB | CMYK | Rol propuesto |
| --- | --- | --- | --- | --- |
| Ocre | `#CC8B3F` | 204 · 139 · 63 | 16 · 48 · 85 · 3 | Acento, cosecha, destacados, warning. |
| Arena | `#D1C4A1` | 209 · 196 · 161 | 18 · 19 · 39 · 0 | Bordes, superficies suaves, divisores. |
| Oliva | `#68633E` | 104 · 99 · 62 | 50 · 43 · 79 · 34 | Primario, navegación activa, botones. |
| Café | `#533C2F` | 83 · 60 · 47 | 45 · 63 · 70 · 52 | Secundario, títulos, fondos oscuros. |
| Hueso | `#E9E6DC` | 233 · 230 · 220 | 8 · 7 · 13 · 0 | Fondo general. |

**Colores de apoyo (no oficiales, derivados de los recursos):**

| Nombre | HEX | Origen | Uso |
| --- | --- | --- | --- |
| Tinta | `#2E3111` | Isotipo e iconos olivo. | Texto principal e iconos. El logo Full Color usa `#2D320A`. |
| Crema | `#DACCB1` | Isotipo/iconos crema y logo alternativo. | Iconos sobre fondo oscuro, detalles. |

> La variante **Alternativo** del logotipo usa un beige propio (`#DCCBAD`), no el Arena oficial (`#D1C4A1`). Se agrupa bajo el sufijo `arena` por contexto de uso, pero no debe confundirse con el color oficial de la paleta.
| Paper | `#FBF8F1` | Hueso aclarado. | Tarjetas y superficies elevadas. |

Regla: los cinco colores oficiales son la base; los de apoyo solo resuelven necesidades de contraste y superficies.

---

## 3. Tipografías

| Familia | Archivo en el repo | Rol | Pesos recomendados |
| --- | --- | --- | --- |
| Fraunces | `Portal/src/assets/fonts/fraunces/Fraunces-VariableFont.ttf` | Display, títulos, login/registro. | 400–700 |
| Montserrat | `Portal/src/assets/fonts/montserrat/Montserrat-VariableFont.ttf` | Cuerpo, formularios, tablas, botones. | 400–700 |
| Bricolage Grotesque | `Portal/src/assets/fonts/bricolage-grotesque/BricolageGrotesque-VariableFont.ttf` | Etiquetas, overlines, chips, subtítulos. | 400–700 |

Cada carpeta incluye `OFL.txt`. Las fuentes se copiaron sin modificar.

> El manual no incluye una escala tipográfica explícita. Los roles de la tabla son una propuesta de implementación basada en el logotipo (serif), la tagline (sans) y el uso de Montserrat Thin en la lámina de colorimetría.

---

## 4. Recursos seleccionados para la aplicación

### 4.1 Logotipos

| Archivo destino | Variante | Uso recomendado |
| --- | --- | --- |
| `Portal/public/brand/logos/grieta-logo-horizontal-tagline-color.svg` | Horizontal con tagline, Full Color. | Marca principal sobre Hueso/blanco. |
| `.../grieta-logo-horizontal-tagline-blanco.svg` | Horizontal con tagline, blanco. | Sobre Café, Oliva u fondo fotográfico oscuro. |
| `.../grieta-logo-horizontal-tagline-negro.svg` | Horizontal con tagline, negro. | Monocromo, documentos, impresión. |
| `.../grieta-logo-horizontal-tagline-arena.svg` | Horizontal con tagline, Arena. | Sobre Café/Oliva cuando se busca bajo contraste elegante. |
| `.../grieta-logo-horizontal-color.svg` | Horizontal sin tagline, Full Color. | Header, sidebar abierto, espacios horizontales. |
| `.../grieta-logo-horizontal-blanco.svg` | Horizontal sin tagline, blanco. | Header sobre fondo oscuro. |
| `.../grieta-logo-horizontal-negro.svg` | Horizontal sin tagline, negro. | Monocromo. |
| `.../grieta-logo-horizontal-arena.svg` | Horizontal sin tagline, Arena. | Fondos Café/Oliva. |
| `.../grieta-logo-stacked-color.svg` | Apilado, Full Color. | Login/registro, tarjetas, espacios cuadrados. |
| `.../grieta-logo-stacked-blanco.svg` | Apilado, blanco. | Auth sobre fondo oscuro. |
| `.../grieta-logo-stacked-negro.svg` | Apilado, negro. | Monocromo. |
| `.../grieta-isotipo-color.svg` | Isotipo, Full Color. | Sidebar colapsado, favicon, avatares de marca. |
| `.../grieta-isotipo-blanco.svg` | Isotipo, blanco. | Sidebar colapsado sobre oscuro. |
| `.../grieta-isotipo-negro.svg` | Isotipo, negro. | Monocromo. |
| `.../grieta-isotipo-arena.svg` | Isotipo, Arena. | Fondos Café/Oliva. |

**Exportaciones PNG** en `Portal/public/brand/exports/png/`:

- `grieta-logo-horizontal-tagline-color.png` (1600 px)
- `grieta-logo-horizontal-tagline-blanco.png` (1600 px)
- `grieta-isotipo-color.png` (1024 px)
- `grieta-isotipo-blanco.png` (1024 px)
- `grieta-logo-stacked-color.png` (1024 px)

Se usan para correo, documentación o herramientas que no aceptan SVG. La web debe preferir SVG.

### 4.2 Favicon y social

| Archivo | Tamaño | Uso |
| --- | --- | --- |
| `exports/favicon/favicon.ico` | 16/32/48 | Navegador. |
| `exports/favicon/icon-16.png` | 16×16 | Fallback. |
| `exports/favicon/icon-32.png` | 32×32 | Fallback. |
| `exports/favicon/icon-48.png` | 48×48 | Fallback. |
| `exports/favicon/icon-192.png` | 192×192 | Android/PWA. |
| `exports/favicon/icon-512.png` | 512×512 | PWA/tienda. |
| `exports/favicon/apple-touch-icon-180.png` | 180×180 | iOS. |
| `exports/og/og-default.png` | 1200×630 | Open Graph / redes. |

Diseño: isotipo Oliva centrado sobre fondo Hueso; Open Graph con split Hueso/Café, filete Ocre, logo horizontal con tagline e isotipo Arena.

### 4.3 Iconos ilustrados

Se copiaron los 12 SVG sin fondo:

| Motivo | Crema | Olivo |
| --- | --- | --- |
| Finca | `icons/finca-crema.svg` | `icons/finca-olivo.svg` |
| Flor | `icons/flor-crema.svg` | `icons/flor-olivo.svg` |
| Grano | `icons/grano-crema.svg` | `icons/grano-olivo.svg` |
| Hoja | `icons/hoja-crema.svg` | `icons/hoja-olivo.svg` |
| Montaña | `icons/montana-crema.svg` | `icons/montana-olivo.svg` |
| Taza | `icons/taza-crema.svg` | `icons/taza-olivo.svg` |

Uso: empty states, encabezados de módulo, onboarding y tarjetas editoriales. **No** sustituyen a los iconos funcionales de Tabler.

### 4.4 Patrones

| Archivo | Uso |
| --- | --- |
| `patterns/arcos.svg` | Fondo de auth o cabeceras. |
| `patterns/espirales.svg` | Fondo decorativo. |
| `patterns/fragmentos-isotipo.svg` | Textura sutil. |
| `patterns/grieta.svg` | Fondo editorial. |
| `patterns/ramas-linea.svg` | Líneas decorativas. |
| `patterns/ramas.svg` | Fondo orgánico. |

Uso: siempre como capa decorativa de baja opacidad (8–15 %), nunca detrás de tablas densas, formularios o texto pequeño.

### 4.5 Tokens y documentación

| Archivo | Uso |
| --- | --- |
| `Portal/src/brand/tokens.ts` | Fuente de verdad de colores, fuentes, nombre, tagline y rutas. |
| `Portal/src/brand/README.md` | Reglas de consumo. |
| `Portal/src/assets/fonts/README.md` | Fuentes y licencias. |
| `DOCS/MARCA/fuente/Colorimetria Grieta.pdf` | Copia de referencia del manual. |

---

## 5. Recursos del manual no utilizados (y por qué)

| Recurso | Motivo |
| --- | --- |
| Variantes “Textil” del logotipo | Pensadas para merch/textiles; no aportan valor en pantalla. |
| Escala de grises y variantes de impresión no seleccionadas | Se conservan en el manual; la web usa color, blanco, negro y Arena. |
| PNG de logotipos no exportados | La web usa SVG; los PNG seleccionados cubren correo/documentación. |
| Iconos con fondo (círculo crema, crema sobre olivo) | Los SVG sin fondo son más flexibles para fondos y tamaños variables. |
| Patrones JPG | Los SVG escalan sin pérdida y pesan menos. |
| Fuentes estáticas | Las variables cubren todos los pesos y reducen archivos. |
| Archivos `.ai` | Son fuentes de diseño; el `.ai` del logotipo pesa 26 MB y no es un recurso runtime. |
| PDF de colorimetría | Se copió solo como referencia; los valores viven en `tokens.ts`. |

---

## 6. Organización propuesta en el repositorio

```text
C:\ProyectoCafe\
├─ DOCS\
│  └─ MARCA\
│     ├─ README.md
│     ├─ 01-DIAGNOSTICO.md
│     ├─ 02-INVENTARIO-Y-ORGANIZACION.md
│     ├─ 03-GUIA-USO-RECURSOS.md
│     ├─ 04-PLAN-IMPLEMENTACION.md
│     ├─ 05-PROMPTS.md
│     └─ fuente\
│        └─ Colorimetria Grieta.pdf
└─ Portal\
   ├─ public\
   │  └─ brand\
   │     ├─ logos\           (15 SVG recortados al área de tinta)
   │     ├─ icons\           (12 SVG sin fondo)
   │     ├─ patterns\        (6 SVG)
   │     ├─ exports\
   │     │  ├─ favicon\      (ICO + PNG 16/32/48/180/192/512)
   │     │  ├─ og\           (1200×630)
   │     │  └─ png\          (fallbacks de logo)
   └─ src\
      ├─ assets\
      │  └─ fonts\
      │     ├─ fraunces\
      │     ├─ montserrat\
      │     └─ bricolage-grotesque\
      └─ brand\
         ├─ tokens.ts
         └─ README.md
```

### Convenciones

- **Slugs ASCII en minúsculas** para archivos web: `grieta-logo-horizontal-tagline-color.svg`.
- **Prefijo `grieta-`** en todos los assets de marca para evitar colisiones.
- **Sufijos de variante**: `color`, `blanco`, `negro`, `arena`.
- **Tamaño y lockup en el nombre**: `horizontal`, `stacked`, `isotipo`, `tagline`.
- **Nunca** renombrar archivos dentro del manual original; los cambios se hacen en las copias del repo.
- Los SVG de logo están recortados al área de tinta; el espacio de resguardo se aplica con CSS.

---

## 7. Criterios de uso

### 7.1 Color

1. **Fondo general:** Hueso `#E9E6DC`.
2. **Superficies:** Paper `#FBF8F1`; bordes Arena `#D1C4A1`.
3. **Primario:** Oliva `#68633E`; texto blanco.
4. **Secundario:** Café `#533C2F`; texto blanco.
5. **Acento:** Ocre `#CC8B3F`; texto tinta, nunca blanco en tamaños pequeños.
6. **Texto principal:** Tinta `#2E3111`; secundario `#6A5B4F`.
7. **Estados:** success/error/info conservan su función, pero se armonizan con la paleta cálida; warning puede usar Ocre con texto tinta.
8. **Modo oscuro:** fondo `#241E1A`, paper `#2F2621`, primario claro `#B9B68A`, secundario `#C2A28E`, acento `#E0A45C`, texto Hueso.
9. **Prohibido:** usar Ocre como fondo de texto blanco pequeño, mezclar verdes fríos ajenos, introducir azules/morados no previstos o usar colores de marca para estados sin validar contraste.

### 7.2 Tipografía

1. **Fraunces:** h1–h3, títulos de auth, cifras destacadas y empty states. Tracking ligeramente negativo (-0.01em).
2. **Montserrat:** body1/body2, labels de formulario, tablas, botones, navegación y footer. Tracking normal.
3. **Bricolage Grotesque:** overlines, chips, subtítulos de sección, etiquetas de navegación y captions de marca. Mayúsculas con tracking 0.08em cuando sea etiqueta.
4. **No** usar Fraunces para párrafos largos ni Montserrat para el wordmark (el wordmark ya es un asset).
5. **Fallbacks:** Georgia/serif para Fraunces; Helvetica/Arial para Montserrat; Montserrat/Arial para Bricolage.

### 7.3 Logotipo

1. **Prioridad:** horizontal con tagline para presentación; horizontal sin tagline para header/sidebar; apilado para auth; isotipo para favicon/sidebar colapsado.
2. **Área de resguardo:** mínimo 25 % de la altura del isotipo alrededor del lockup.
3. **Tamaño mínimo digital:** horizontal 160 px de ancho; isotipo 24 px; apilado 120 px.
4. **Fondos:** Full Color sobre Hueso/blanco; Blanco sobre Café/Oliva; Arena sobre Café/Oliva cuando se busque contraste suave; Negro para monocromo.
5. **Prohibido:** recolorear, deformar, rotar, aplicar sombras, usar sobre fotos sin overlay, separar el isotipo del wordmark en el lockup, añadir efectos o encerrar en formas no previstas.

### 7.4 Patrones e iconos

1. Patrones como capa decorativa, opacidad 8–15 %, recortados o escalados; nunca detrás de tablas, formularios o texto pequeño.
2. Iconos ilustrados en empty states y cabeceras; tamaño mínimo 24 px; olivo sobre claro, crema sobre oscuro.
3. No usar los iconos ilustrados como botones de acción; para eso se mantiene Tabler.

### 7.5 Accesibilidad

- Validar AA (4.5:1 texto normal, 3:1 texto grande) en modo claro y oscuro.
- No comunicar estados solo con color; mantener texto/icono.
- Mantener `alt` descriptivo en el logo y `alt=""` cuando sea decorativo.
- Respetar `prefers-reduced-motion` en animaciones de patrones.

---

## 8. Licencias y mantenimiento

- Las fuentes están bajo SIL Open Font License 1.1; los `OFL.txt` se conservan junto a cada familia.
- Los recursos gráficos son propiedad de la marca; su uso se limita a este proyecto.
- Para actualizar un asset: reemplazar la copia en `Portal/public/brand` manteniendo el nombre, verificar el viewBox y actualizar `tokens.ts` solo si cambia la ruta.
- Para añadir una variante nueva: seguir la convención de slugs y documentarla en este inventario.
