# Guía visual del Portal — Grieta

## Alcance

El portal vigente cubre los módulos **Administración**, **Inventario**, **Ventas**,
**Compras de café** y el **Dashboard** operativo. La guía describe cómo comunicar
visualmente los indicadores de usuarios, roles, permisos, lotes, existencias,
movimientos, ventas, pagos, entregas, compras de materia prima y el resumen del
Dashboard.

La interfaz usa la identidad **Grieta** (`Café · Encuentro · Origen`).
`ProyectoCafe` queda como nombre interno del repositorio y de los identificadores
técnicos; no debe aparecer en textos visibles.

## Semántica del Dashboard

El Dashboard es un resumen de lectura de los módulos vigentes. No crea datos ni
métricas nuevas: presenta cifras calculadas por la API y enlaza al módulo donde
se actúa.

### KPIs

- **Ventas del período** (`primary`): total facturado de ventas registradas.
  Incluye cantidad de ventas y ticket promedio. Excluye canceladas y anuladas.
- **Cartera** (`warning`): saldo pendiente de ventas registradas. Es una foto
  actual, no del período; un aumento no se pinta como éxito. Muestra ventas con
  saldo y monto con más de 30 días.
- **Compras del período** (`accent`, variación neutra): total pagado y kg
  recibidos de compras registradas o con secado completado. La variación es
  informativa: no significa mejor o peor desempeño.
- **Inventario** (`secondary`): kg netos y paquetes disponibles de lotes no
  eliminados. Es una foto actual y no se compara contra el período anterior.
- **Clientes** (`info`): clientes activos y nuevos del período. No muestra montos
  de ventas; esos datos viven en la sección de Ventas.
- Sin base comparable se muestra el chip **Sin comparación**; nunca `0 %`, `∞`
  ni una variación inventada.

### Alertas

Las alertas son hechos objetivos, no umbrales de stock mínimo:

- **Error**: lotes vencidos con stock.
- **Warning**: lotes por vencer en 30 días, lotes bloqueados con stock, compras
  pendientes de secado y cartera con más de 30 días.
- **Info**: entregas abiertas y ventas con abono parcial.
- **Success**: “Sin alertas operativas” cuando hay secciones disponibles y
  ninguna condición se cumple.

Cada alerta usa texto, icono y color, y enlaza al módulo correspondiente. Las
secciones sin permiso no generan alertas.

### Gráficos

- **Evolución de ventas y compras**: líneas con montos diarios en COP. Ventas usa
  Oliva y compras Ámbar; la leyenda y el resumen textual distinguen las series sin
  depender del color. El texto aclara que no es utilidad ni margen.
- **Estados de pago**: dona con leyenda textual (pendiente, abono parcial,
  pagada); el estado también se escribe en tablas y alertas.
- **Barras horizontales** de productos, compras por tipo y existencias por
  presentación: cada barra acompaña etiqueta y cifra, por lo que el color no es
  el único portador de significado.
- Los gráficos tienen `aria-label` con el resumen de valores y altura fija para
  evitar saltos de layout.

### Tablas

- **Ventas recientes** y **compras recientes**: número, fecha, cliente o
  caficultor, montos y estado.
- **Top clientes**, **lotes vencidos/por vencer** y **movimientos recientes**.
- Usan `size="small"`, encabezados con `scope="col"`, scroll horizontal contenido
  en móvil y enlaces “Ver…” al módulo. No incluyen filtros propios del Dashboard.

### Modo oscuro y accesibilidad

- Los mismos significados y tokens semánticos aplican en claro y oscuro; cambian
  las superficies, no el color de los estados.
- El foco visible usa Oliva (Oliva claro en oscuro); los chips de período,
  botones, enlaces y celdas son navegables por teclado.
- `prefers-reduced-motion` desactiva la animación de los gráficos y las
  transiciones decorativas.
- Las tablas y los estados vacíos mantienen altura estable; los skeletons de KPIs
  y secciones reservan el mismo espacio que el contenido final.


## Semántica de administración

- **Usuarios**: usar primario verde cafetal para altas y estado de las cuentas.
- **Roles**: usar secundario café tostado para la estructura de roles y sus asignaciones.
- **Permisos**: usar acento ámbar para permisos efectivos, módulos cubiertos y asignaciones por rol.
- **Riesgo y excepción**: usar warning y error solo para cuentas pendientes, bloqueos, roles inactivos o inconsistencias reales.

## Semántica de inventario

- **Lotes**: usar primario verde cafetal para lotes activos y el detalle seleccionado.
- **Existencias**: mostrar paquetes y peso neto con cifras alineadas a la derecha; el saldo bajo o insuficiente usa warning.
- **Movimientos**: diferenciar ingreso, salida, ajuste positivo y ajuste negativo con chips y colores consistentes.
- **Catálogos**: usar chips para activo, inactivo y eliminado; los catálogos inactivos o eliminados se muestran solo para conservar el historial.
- **Lote bloqueado**: usar error y una alerta visible; no ofrecer acciones de movimiento.

## Semántica de ventas

- **Venta registrada**: estado neutro o primario; **cancelada** y **anulada** usan warning/error según el impacto.
- **Pago pendiente, abono parcial y pagada**: usar warning, info y success respectivamente.
- **Entrega**: usar una progresión visual discreta (pendiente, lista, entregada) sin competir con el estado de pago.
- **Inventario disponible**: reutilizar la semántica de existencias; no mostrar acciones de venta si faltan permisos de inventario.
- **Acciones destructivas**: **Cancelar venta** y **Anular venta** exigen confirmación y motivo; se presentan como operaciones administrativas separadas del flujo normal.

## Reglas por componente

- **Chips**: la variante light usa fondo suave, texto oscuro y borde tenue. `default` queda en neutro cálido para estados inactivos o informativos sin prioridad.
- **Alerts**: `standard` y `outlined` comunican contexto sin competir con la navegación; `filled` queda reservado para confirmaciones o alertas de mayor prioridad.
- **Tablas**: fondo paper, encabezado neutro cálido, hover y selección con tinte primario. Los chips dentro de celdas deben verse como etiquetas, no como bloques pesados.

## Modo oscuro

- Las mismas reglas semánticas aplican en claro y oscuro; cambian las superficies, no el significado de los estados.
- Los chips y alerts usan tintes translúcidos del color semántico sobre Paper, nunca los fondos pastel del modo claro.
- Los encabezados de tabla usan el nivel 1 de la escala neutra (`grey.100`), más claro que Paper, con texto secundario.
- El foco visible usa el Oliva claro (`primary.main` en oscuro) sobre botones, tabs, chips e inputs.
- Los diálogos mantienen Paper, borde Divider y acciones en `grey.100`; no se añaden logos grandes ni patrones detrás del contenido denso.

## Autenticación (Login y Register)

- Ambas pantallas comparten `AuthWrapper1` y `AuthCardWrapper` para conservar el fondo, la tarjeta, el sombreado y el espaciado.
- La tarjeta ocupa el 100% del ancho disponible con un máximo de 400 px en móvil/tablet y 475 px en `lg`. Así, la cantidad de campos de cada formulario no altera el ancho de la tarjeta.
- El contenedor de la tarjeta se estira al ancho disponible y centra su contenido con flex, evitando desbordes horizontales en pantallas pequeñas.
- Los campos, botones y enlaces usan `fullWidth` y el mismo `gap` en ambas pantallas para mantener la alineación vertical.

## Estados de acceso

- **Acceso completo** (`success`): usuario activo con al menos un rol vigente.
- **Sin rol asignado** (`info`): cuenta activa que no puede acceder a secciones protegidas.
- **Pendiente de activación** (`warning`): cuenta registrada que aún requiere acción administrativa.
- **Rol inactivo** (`default`): rol conservado, pero no vigente para asignación.

## Identidad y tokens

- La fuente de verdad es `Portal/src/brand/tokens.ts`; no se introducen hex fuera de la paleta.
- Paleta de marca: Oliva `#333C24` como primario, Café `#533C2F` como secundario, Naranja Ámbar `#D98B36` como acento, más Ocre `#CC8B3F`, Arena `#D1C4A1` y Hueso `#E9E6DC`.
- El acento ámbar se reserva para acciones principales contenidas (Guardar, Crear, Confirmar, Registrar), el elemento activo de la navegación lateral, iconos destacados e indicadores de énfasis. El Oliva se mantiene en foco, pestañas, contornos y estructura general.
- Tipografía: Fraunces en títulos, Montserrat en cuerpo/UI y Bricolage Grotesque en etiquetas y overlines.
- El logotipo se usa desde `Portal/public/brand/logos` mediante `BrandLogo`; no se recolorea ni se deforma.
- Los patrones son decorativos: opacidad baja, `pointer-events: none` y `aria-hidden="true"`.

## Accesibilidad

- **Contraste:** los pares de texto de la marca alcanzan AA en claro y oscuro. El detalle de ratios está en `DOCS/MARCA/06-QA-CIERRE.md`.
- **Bordes de formulario:** los inputs usan el neutro cálido `grey.400` para lograr 3:1 sobre Paper (AA no textual). Los divisores decorativos conservan Arena.
- **Foco:** botones, icon buttons, tabs, chips, celdas y elementos de navegación muestran un contorno Oliva de 2 px (Oliva claro en oscuro).
- **Teclado:** los controles del header son botones reales; no hay `Avatar`/`div` clicables sin foco.
- **Semántica:** los breadcrumbs no usan encabezados; el título de página es el `h4`/`h1` correspondiente.
- **Movimiento:** no hay patrones animados. `globals.css` reduce animaciones y transiciones cuando `prefers-reduced-motion: reduce`.
- **Imágenes:** el logotipo tiene `alt="Grieta"` o `alt=""` si es decorativo; los patrones quedan fuera del árbol de accesibilidad.

## QA visual y rendimiento

- Capturas finales en `DOCS/MARCA/capturas/etapa-6/`: 7 pantallas × 2 temas × 3 anchos (320/768/1440).
- Capturas del Dashboard en `DOCS/MARCA/capturas/dashboard/`: claro y oscuro en 320, 768 y 1440 px.
- El informe `DOCS/MARCA/06-QA-CIERRE.md` registra contraste, foco, teclado, CLS/LCP, fuentes, patrones, metadatos y limpieza.
- Las fuentes son locales con `display: 'swap'`; solo Montserrat se precarga. Fraunces y Bricolage usan `preload: false` y `adjustFontFallback`.
- El patrón `grieta.svg` se carga solo en login/registro; no se sirve en las pantallas operativas.

## Archivos de referencia

- `Portal/src/brand/tokens.ts`
- `Portal/src/components/brand/brand-logo.tsx`
- `Portal/src/components/layout/header.tsx`
- `Portal/src/theme/berry/overrides/Chip.ts`
- `Portal/src/theme/berry/overrides/Alert.tsx`
- `Portal/src/theme/berry/overrides/DataGrid.ts`
- `Portal/src/app/administracion/usuarios/page.tsx`
- `Portal/src/app/administracion/roles/page.tsx`
- `Portal/src/app/inventario/CafeTostado/page.tsx`
- `Portal/src/app/dashboard/ventas/page.tsx`
- `Portal/src/app/dashboard/page.tsx`
- `Portal/src/app/dashboard/layout.tsx`
- `Portal/src/app/compras/cafe/page.tsx`
- `Portal/src/components/inventario/`
- `Portal/src/components/ventas/`
- `Portal/src/components/dashboard/`
- `Portal/src/lib/dashboard/`
- `Portal/src/hooks/useDashboardData.ts`
- `Portal/src/app/globals.css`
- `DOCS/MARCA/06-QA-CIERRE.md`
- `DOCS/MARCA/capturas/dashboard/`
