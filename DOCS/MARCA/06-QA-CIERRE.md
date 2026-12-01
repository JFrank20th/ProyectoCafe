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
| Dashboard | `/dashboard` | 6 + 6 (cierre Fase 6 en `capturas/dashboard/`) |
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

## 10. Cierre de identidad visual

La identidad Grieta queda completa, documentada y verificada en claro/oscuro y
en 320/768/1024/1440. El checklist de `03-GUIA-USO-RECURSOS.md` y el DoD de
`04-PLAN-IMPLEMENTACION.md` están completos. No se introdujeron cambios
funcionales ni nuevos alcances.

---

## 11. Cierre del Dashboard — QA de Fase 6

### 11.1 Evidencia visual

Nuevas capturas de página completa en `DOCS/MARCA/capturas/dashboard/`:

| Combinación | Archivo | Viewport | Altura capturada |
| --- | --- | --- | --- |
| Claro 320 | `dashboard-light-320.png` | 320 px | 9.290 px |
| Oscuro 320 | `dashboard-dark-320.png` | 320 px | 9.290 px |
| Claro 768 | `dashboard-light-768.png` | 768 px | 6.984 px |
| Oscuro 768 | `dashboard-dark-768.png` | 768 px | 6.984 px |
| Claro 1440 | `dashboard-light-1440.png` | 1440 px | 5.578 px |
| Oscuro 1440 | `dashboard-dark-1440.png` | 1440 px | 5.578 px |

Índice: [`capturas/dashboard/README.md`](capturas/dashboard/README.md). Las
capturas de `capturas/etapa-6/` para Dashboard son históricas y corresponden a la
pantalla anterior.

Evidencia de datos: [`capturas/dashboard/qa-summary.json`](capturas/dashboard/qa-summary.json).
Evidencia de accesibilidad: [`capturas/dashboard/qa-audit.json`](capturas/dashboard/qa-audit.json).
Evidencia de estados parciales: [`capturas/dashboard/qa-runtime.json`](capturas/dashboard/qa-runtime.json).

### 11.2 Datos y exclusiones

La base de desarrollo local permitió contrastar contra los módulos: ventas
registradas y una cancelada, pagos totales y parciales, una compra registrada y
una con secado, lotes con stock y un lote vencido, una venta sin cliente y un
cliente con ventas.

Los casos que la base local no contenía se cubren con las pruebas de integración
`DashboardVentasEndpointTests` y `DashboardInventarioEndpointTests`:
venta anulada, lote agotado, lote bloqueado, lote eliminado y lote por vencer.

Reglas verificadas:

- Ventas registradas incluidas; canceladas y anuladas excluidas.
- Pago total y pago parcial reflejados en el estado de pago y la cartera.
- Compras en estado Registrada y Secado completado incluidas.
- Lotes con stock, agotado, bloqueado y eliminado: el eliminado no suma stock ni
  vencimientos.
- Lote vencido y lote por vencer respetan la regla de 30 días y stock > 0.
- Venta sin cliente aparece como “Sin cliente”; cliente con ventas aparece en el
  top.
- Comparativo sin base devuelve `Sin comparación`; no se muestra `0 %` ni `∞`.
- Sin diferencias de redondeo apreciables: COP a 2 decimales internos, kg a 3 y
  porcentajes a 2.

Cifras del período `90d` contrastadas con los módulos:

| Métrica | Dashboard | Cálculo desde módulos |
| --- | --- | --- |
| Facturado | $709.000 | $709.000 (10 ventas registradas) |
| Cartera | $655.000 (8 ventas) | $655.000 |
| Compras | $2.772.900 / 145 kg | $2.772.900 / 145 kg (2 compras) |
| Inventario | 79 paquetes / 34,71 kg | 79 paquetes / 34,71 kg |
| Clientes | 3 activos / 3 nuevos | 3 activos / 3 nuevos |
| Cobros del período | $54.000 | $54.000 |

El detalle y los `checks` automáticos están en `qa-summary.json`; el resultado
fue `OK`.

### 11.3 API

Cada endpoint `/api/v1/dashboard/*` se probó con los cuatro escenarios:

| Escenario | Resultado |
| --- | --- |
| Usuario autorizado (`admin@local`) | 200 |
| Usuario sin permisos de módulo (`user@local`) | 403 |
| Sin sesión | 401 |
| Período inválido (`?periodo=abc`) | 400 `ValidationProblem` |

Estados de pantalla verificados en navegador con `qa-runtime.json`:

- **Error parcial:** al bloquear `/dashboard/compras`, la sección muestra el
  error con “Reintentar” y Ventas, Inventario y Clientes siguen visibles.
- **Sin permisos:** con `user@local` (solo lectura de Administración) se muestra
  “Tu cuenta no tiene módulos asignados” y no se consultan indicadores.

### 11.4 Accesibilidad automatizada

Auditoría axe-core (WCAG 2 A/AA) en 320/768/1440, claro y oscuro:

- 0 violaciones de contraste tras ajustar el texto de los chips de período a
  `text.secondary` (4.34 → >4.5 sobre Hueso).
- 0 violaciones de `aria-label` prohibido: los tooltips de la serie de producción
  usan `describeChild` (`aria-describedby`).
- 0 regiones con scroll sin acceso por teclado en tablas del Dashboard: los
  contenedores tienen `tabIndex=0`, `role="region"` y nombre accesible.
- 0 controles interactivos anidados en el botón de personalización del shell.
- 0 enlaces o botones visibles sin nombre accesible.
- 0 tablas sin `thead` o celdas de encabezado sin `scope="col"`.
- `scrollWidth == viewport` en 320, 768 y 1440; las tablas anchas hacen scroll
  dentro de su contenedor.
- Foco visible por teclado: contorno Oliva de 2 px en botones, enlaces, celdas y
  chips de período.
- Con `prefers-reduced-motion: reduce`, las animaciones restantes tienen duración
  efectiva `1e-05s` (desactivadas por `globals.css`); los gráficos usan
  `skipAnimation`.
- Los encabezados del Dashboard no tienen saltos: `h1` de página y `h2` de
  sección; las subsecciones usan `h3` cuando aplica.

### 11.5 Incidencias corregidas

1. Texto de chips de período con contraste 4.34:1 (AA exige 4.5).
2. `aria-label` en barras de producción sin rol válido.
3. Contenedores de tabla con scroll horizontal sin acceso por teclado.
4. Botón de personalización con `IconButton` anidado dentro de un `Fab`.
5. Jerarquía de encabezados `h1 → h6`.
6. Nombres accesibles de enlaces “Ver…” que no contenían el texto visible.
