# Etapa 6 — QA visual, accesibilidad y cierre

**Fecha:** 30/11/2026  
**Marca:** Grieta — `Café · Encuentro · Origen`  
**Alcance:** login, registro, dashboard, administración, inventario, ventas y compras.  
**Regla:** no se modificó lógica de negocio, API, autenticación, cookies ni base
de datos.

---

## 1. Evidencia visual

Capturas finales generadas sobre el build de producción
(`node .next/standalone/server.js`), sin el indicador de desarrollo de Next.js:

`DOCS/MARCA/capturas/etapa-6/{light|dark}/{320|768|1440}/{pantalla}.png`

Índice navegable: [`capturas/etapa-6/README.md`](capturas/etapa-6/README.md).

| Pantalla | Ruta | Capturas |
| --- | --- | --- |
| Login | `/login` | 6 |
| Registro | `/register` | 6 |
| Dashboard | `/dashboard` | 6 |
| Administración | `/administracion/usuarios` | 6 |
| Inventario | `/inventario/CafeTostado` | 6 |
| Ventas | `/dashboard/ventas` | 6 |
| Compras | `/compras/cafe` | 6 |
| **Total** | | **42** |

También se verificó el breakpoint intermedio de 1024 px en ambos temas
(`qa-1024.json`): 14 combinaciones, 0 px de desbordamiento horizontal.

Datos crudos de las capturas: `qa-metrics.json` (título, overflow, imágenes,
fuentes, LCP/CLS y metadatos por combinación).

---

## 2. Metadatos, favicon, manifest y Open Graph

Comprobado contra el HTML servido y el runtime de producción:

| Elemento | Resultado |
| --- | --- |
| `<title>` | `Grieta — Gestión cafetalera` |
| `description` | Portal de gestión cafetalera de Grieta… |
| `application-name` | `Grieta` |
| Favicon | `favicon.ico` + `icon-16.png` + `icon-32.png` |
| Apple touch icon | `apple-touch-icon-180.png` (180×180) |
| Manifest | `/manifest.webmanifest` → 200; nombre, short name, colores e iconos 192/512 |
| Open Graph | `og:title`, `og:description`, `og:image` 1200×630, `og:site_name`, `og:locale` |
| Twitter | `summary_large_image`, título, descripción e imagen |
| `theme-color` | `#E9E6DC` (claro) y `#241E1A` (oscuro) |
| `robots.txt` | 200 `text/plain`; `User-Agent: *` + `Disallow: /` |

No aparece `ProyectoCafe` en el texto visible de ninguna de las 42 capturas ni
en títulos o metadatos. Permanece solo en nombres internos y variables técnicas.

---

## 3. Contraste AA

Ratios calculados sobre la paleta final:

| Combinación | Ratio | Resultado |
| --- | --- | --- |
| Claro · Oliva / blanco (botón primario) | 6.10 | AA |
| Claro · Café / blanco (botón secundario) | 10.22 | AA |
| Claro · Ocre / Tinta (warning) | 4.69 | AA |
| Claro · Tinta / Paper | 12.66 | AA |
| Claro · Café grisáceo / Paper | 6.14 | AA |
| Claro · Oliva / Paper (enlaces, tabs) | 5.75 | AA |
| Claro · Error / Paper | 4.61 | AA |
| Claro · Success / Paper | 4.67 | AA |
| Claro · Info / Paper | 5.37 | AA |
| Oscuro · Oliva claro / fondo | 7.93 | AA |
| Oscuro · Oliva claro / Paper | 7.13 | AA |
| Oscuro · Hueso / Paper | 11.84 | AA |
| Oscuro · Texto secundario / Paper | 6.48 | AA |
| Oscuro · Ocre claro / Paper | 6.78 | AA |
| Oscuro · Error claro / Paper | 5.67 | AA |
| Oscuro · Success claro / Paper | 6.83 | AA |
| Oscuro · Info claro / Paper | 6.42 | AA |
| Oscuro · Borde de input / Paper | 3.62 | AA no textual |

Auditoría DOM de las 14 combinaciones pantalla/tema (`qa-audit.json`):

- **0** fallos reales de contraste de texto. Los únicos ratios bajos
  corresponden a botones deshabilitados (`Actualizar`, `Limpiar filtros`), que
  WCAG exime; el color no es el único indicador porque el control está inactivo.
- **0** fallos de borde de input por debajo de 3:1.
- Los bordes de input usan `grey.400` para cumplir AA no textual; los divisores
  decorativos conservan Arena. Esta es una decisión registrada, no un cambio de
  alcance funcional.

---

## 4. Foco, teclado, `alt`, `aria-hidden` y movimiento

- **Foco:** botones, icon buttons, tabs, chips, celdas y navegación muestran
  contorno Oliva de 2 px (Oliva claro en oscuro). Los inputs muestran el borde
  Oliva de 2 px en el `notchedOutline`.
- **Teclado:** se recorrieron hasta 20 tabulaciones por pantalla. Se corrigieron
  los `Avatar` clicables del header (menú, notificaciones, búsqueda móvil y
  cierre), que ahora son `IconButton` reales. No quedan `div` clicables sin foco
  ni controles sin nombre accesible.
- **Landmark:** login y registro exponen `<main>`; el resto de pantallas usa el
  layout autenticado con su contenido principal.
- **Breadcrumbs:** dejaron de usar `h6`; ahora son texto `caption`, sin saltos de
  jerarquía de encabezados.
- **Listas de navegación:** el sidebar usa contenedores `div` con roles de botón
  y enlace; ya no genera `<ul>` con hijos que no son `<li>`.
- **`alt`:** 0 imágenes sin atributo `alt`. El logo usa `alt="Grieta"` o `alt=""`
  cuando es decorativo.
- **`aria-hidden`:** el patrón de autenticación y los adornos decorativos están
  fuera del árbol de accesibilidad; los menús exponen `aria-controls`.
- **Reduced motion:** con `prefers-reduced-motion: reduce`, 0 elementos superan
  0,05 s de animación/transición. Se añadió la regla global correspondiente.

Lighthouse (producción):

- Login: **Accessibility 1.0**, **Best Practices 1.0**.
- Dashboard: **Accessibility 1.0**, **Best Practices 1.0**.
- SEO marca 0.83 en algunas ejecuciones por un falso negativo de
  `meta-description`: la respuesta HTTP y el DOM contienen la descripción
  (`<meta name="description" content="Portal de gestión cafetalera de Grieta…">`).
  `robots.txt` sí se valida como correcto en el mismo informe.

---

## 5. Rendimiento: fuentes y patrones

Medición sobre el build de producción (`qa-metrics.json`):

| Pantalla | LCP mínimo | LCP máximo | CLS máximo |
| --- | --- | --- | --- |
| Login | 80 ms | 176 ms | 0.0001 |
| Registro | 68 ms | 104 ms | 0.0002 |
| Dashboard | 700 ms | 796 ms | 0 |
| Administración | 740 ms | 1.160 ms | 0 |
| Inventario | 784 ms | 1.296 ms | 0.0379 |
| Ventas | 756 ms | 828 ms | 0.0806 |
| Compras | 752 ms | 868 ms | 0.0043 |

- **LCP máximo:** 1,30 s (inventario a 1440 px). Todos los valores están en rango
  “good” (< 2,5 s).
- **CLS máximo:** 0,0806 (ventas a 320 px). Está en rango “good” (< 0,1). El
  origen es el reemplazo de la tabla al terminar la carga de datos; no hay
  movimiento del layout por fuentes ni por el patrón.
- **Fuentes:** locales con `display: 'swap'` y `adjustFontFallback`. Solo
  Montserrat se precarga; Fraunces y Bricolage usan `preload: false`.

| Fuente | Archivo | Peso | Gzip |
| --- | --- | --- | --- |
| Montserrat variable | `Montserrat-VariableFont.ttf` | 672,5 KB | 277,4 KB |
| Fraunces variable | `Fraunces-VariableFont.ttf` | 349,3 KB | 243,5 KB |
| Bricolage Grotesque variable | `BricolageGrotesque-VariableFont.ttf` | 398,3 KB | 247,9 KB |

- **Patrón de auth:** `grieta.svg` pesa 70,5 KB (12,5 KB gzip) y solo se solicita
  en login/registro. No se carga en las pantallas operativas.
- **Sin lazy loading adicional:** no hay imágenes below-the-fold pesadas ni
  patrones en dashboard/módulos. Los SVG de logo son pequeños y se sirven con
  `unoptimized` intencionalmente para preservar el trazo.
- **Pendiente recomendado:** convertir las fuentes a WOFF2 o subset Latin para
  reducir la transferencia de Montserrat (277 KB gzip precargados).

---

## 6. Limpieza

- Se eliminó `build_out3.txt`, un log de build temporal que estaba versionado.
- No quedan archivos temporales en `Portal/public/brand` ni capturas fuera de
  `DOCS/MARCA/capturas/etapa-6/`.
- Se revisaron imports y dependencias: todas las declaradas en `package.json`
  tienen consumidor (`@radix-ui`, `cva`, `clsx`, `lodash-es`, `lucide-react`,
  `tailwind-merge` y `tailwindcss-animate` incluidos).
- Los 15 SVG de logotipo son consumidos por las variantes de `BrandLogo`. Los
  iconos y patrones restantes son recursos del manual, documentados en
  `02-INVENTARIO-Y-ORGANIZACION.md`; no se empaquetan en JS y solo se sirven si
  se solicitan. Las exportaciones PNG están destinadas a correo/documentación.
- No se eliminaron recursos oficiales de marca para no romper el inventario del
  manual ni futuras etapas funcionales.

---

## 7. CI y Docker

| Validación | Resultado |
| --- | --- |
| `npm run lint` | Sin warnings ni errores |
| `npm run type-check` | Sin errores |
| `npm test` | 166 pruebas, 166 correctas |
| `npm run build` | Correcto; 14 rutas, First Load JS compartido 102 kB |
| `docker build -t pc-portal:qa Portal` | Correcto |

El build de Docker usa el mismo `Portal/Dockerfile` multi-etapa que Azure y
ejecuta lint, type-check y build dentro de la imagen.

---

## 8. Decisiones registradas

1. **Borde de input `grey.400`:** necesario para 3:1 sobre Paper; Arena se
   mantiene en divisores no interactivos.
2. **Header con `IconButton`:** los avatares clicables no eran accesibles por
   teclado ni podían llevar `aria-label` válido.
3. **Breadcrumbs en `caption`:** evita saltos de encabezado y respeta la guía
   (ruta en Montserrat caption).
4. **Listas de navegación sin `<ul>`:** los hijos son botones/enlaces; el
   contenedor semántico es `<nav>`.
5. **`robots.txt` con `Disallow: /`:** el Portal es privado y no debe indexarse.
6. **Reduced motion global:** los patrones son estáticos, pero la regla protege
   transiciones y futuras animaciones.
7. **Chips oscuros:** se redujo el tinte adicional para mantener AA cuando la fila
   de tabla está seleccionada.

---

## 9. Pendientes (no bloquean el cierre)

1. Optimizar fuentes a WOFF2/subsetting.
2. Evaluar PWA completa con service worker y offline.
3. Aplicar la identidad a correos transaccionales, si existen.
4. Rediseñar empty states de módulos con los iconos ilustrados del manual.
5. Incorporar las capturas/QA a CI visual si se decide automatizar.

---

## 10. Cierre

La identidad Grieta queda completa, documentada y verificada en claro/oscuro y
en 320/768/1024/1440. El checklist de `03-GUIA-USO-RECURSOS.md` y el DoD de
`04-PLAN-IMPLEMENTACION.md` están completos. No se introdujeron cambios
funcionales ni nuevos alcances.
