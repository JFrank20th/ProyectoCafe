# Guía visual del Portal — Grieta

## Alcance

El portal vigente cubre los módulos **Administración**, **Inventario**, **Ventas**,
**Compras de café**, **Costos y rentabilidad** y el **Dashboard** operativo. La guía
describe cómo comunicar visualmente los indicadores de usuarios, invitaciones,
roles predefinidos y personalizados, permisos efectivos y ajustes individuales,
revisión de accesos, lotes, existencias, movimientos, ventas, pagos, entregas,
compras de materia prima, el resumen económico de Costos y el resumen del
Dashboard.

La interfaz usa la identidad **Grieta** (`Café · Encuentro · Origen`).
`ProyectoCafe` queda como nombre interno del repositorio y de los identificadores
técnicos; no debe aparecer en textos visibles.

## Semántica del Dashboard

El Dashboard es un resumen de lectura de los módulos vigentes. No crea datos ni
métricas nuevas: presenta cifras calculadas por la API y enlaza al módulo donde
se actúa.

### Organización en pestañas

- El encabezado compartido contiene el título **Panel de control**, el rango del
  período, la nota de alcance, el selector **7 días**, **30 días**, **90 días** y
  **Este mes**, el botón **Actualizar** y la última actualización. Cambiar de
  pestaña no repite consultas.
- Las pestañas, en orden, son **Resumen**, **Ventas**, **Compras**, **Inventario**
  y **Clientes**. **Resumen** es la inicial y el respaldo si la pestaña activa no
  está permitida. Solo se muestra el contenido de la pestaña activa y cada una
  lleva una descripción breve debajo del grupo de pestañas.
- La visibilidad depende de los permisos: Resumen aparece con al menos una
  sección permitida; Ventas con `Ventas.Ventas:Ver`; Compras con
  `Compras.Compras:Ver`; Inventario con `Inventario.Lotes:Ver` e
  `Inventario.Existencias:Ver`; y Clientes con `Ventas.Clientes:Ver`. Movimientos
  no tiene pestaña propia: vive en Inventario y requiere
  `Inventario.Movimientos:Ver`.
- **Resumen** reúne los KPIs generales, el gráfico **Ventas y compras por día** y
  las alertas. **Ventas** reúne **Facturación y cobros del período**, **Clientes
  con mayores ventas**, **Productos más vendidos** y **Últimas ventas del
  período**. **Compras** reúne **Compras y materia prima**, **Compras por tipo de
  café** y **Últimas compras del período**. **Inventario** reúne **Existencias
  actuales de café terminado**, **Paquetes disponibles por presentación**, **Lotes
  vencidos o próximos a vencer** y **Últimos movimientos del período**.
  **Clientes** reúne **Resumen de clientes**.

### KPIs

- **Ventas del período** (`primary`): total facturado de ventas registradas.
  Incluye **Ventas registradas** y **Promedio por venta**. Excluye canceladas y
  anuladas.
- **Cartera pendiente** (`warning`): saldo pendiente de ventas registradas. Es una
  foto actual, no del período; un aumento no se pinta como éxito. Muestra
  **Ventas con saldo pendiente** y **Saldo con más de 30 días**.
- **Compras del período** (`accent`, variación neutra): **Total comprado en el
  período**, **Compras registradas** y **kg recibidos** de compras registradas o
  con secado completado. La variación es informativa: no significa mejor o peor
  desempeño.
- **Inventario disponible** (`secondary`): total de paquetes disponibles de lotes
  no eliminados como valor principal, con el desglose de paquetes por
  presentación y **Lotes activos**. Es una foto actual y no se compara contra el
  período anterior.
- **Clientes activos** (`info`): **Clientes activos** y **Nuevos en el período**.
  No muestra montos de ventas; esos datos viven en la pestaña Ventas.
- Sin base comparable se muestra el chip **Sin comparación**; nunca `0 %`, `∞`
  ni una variación inventada.

### Alertas

Las alertas viven en **Resumen** bajo el título **Alertas y avisos operativos**.
Son hechos objetivos, no umbrales de stock mínimo:

- **Error**: lotes vencidos con stock.
- **Warning**: lotes por vencer en 30 días, lotes bloqueados con stock, compras
  pendientes de secado y cartera con más de 30 días.
- **Info**: entregas abiertas y ventas con abono parcial.
- **Success**: **No hay situaciones pendientes en las secciones disponibles.**
  cuando hay secciones disponibles y ninguna condición se cumple.

Cada alerta usa texto, icono y color, y enlaza al módulo correspondiente con el
botón **Revisar**. Las secciones sin permiso o con error no generan alertas. La
pestaña **Resumen** muestra un contador discreto con las alertas pendientes
(estado distinto de `success`) y una etiqueta accesible **Alertas pendientes:
{count}**; el aviso `success` no se cuenta.

### Gráficos

- **Ventas y compras por día**: líneas con montos diarios en COP. Ventas usa
  Oliva y compras Ámbar; la leyenda y el resumen textual distinguen las series sin
  depender del color. El subtítulo aclara que no es utilidad ni margen.
- **Ventas por estado de pago**: dona con leyenda textual (Pendiente, Abono
  parcial, Pagada); el estado también se escribe en tablas y alertas.
- **Paquetes disponibles por presentación**: tarjetas en cuadrícula responsive,
  ordenadas de mayor a menor cantidad de paquetes. Cada tarjeta muestra la
  presentación, la cantidad de paquetes como cifra principal, su participación en
  el total y una barra relativa a la presentación con más paquetes. No muestra kg
  para priorizar la lectura operativa diaria.
- **Barras horizontales** de **Productos más vendidos**, **Compras por tipo de
  café** y **Clientes con mayores ventas**: cada barra acompaña etiqueta y cifra,
  por lo que el color no es el único portador de significado.
- **Lotes registrados por fecha de producción** se presenta dentro de
  **Existencias actuales de café terminado** como barras por fecha, sin
  confundirse con kg producidos.
- Los gráficos tienen `aria-label` con el resumen de valores y altura fija para
  evitar saltos de layout.

### Tablas

- **Últimas ventas del período** y **Últimas compras del período**: número, fecha,
  cliente o caficultor, montos y estado.
- **Clientes con mayores ventas**, **Caficultores con mayores compras**,
  **Lotes vencidos o próximos a vencer** y **Últimos movimientos del período**.
- Usan `size="small"`, encabezados con `scope="col"`, scroll horizontal contenido
  en móvil y acciones **Ver historial de ventas**, **Ver módulo de compras**,
  **Ver módulo de inventario**, **Ver movimientos de inventario** y **Ver clientes
  en Ventas** según la sección. No incluyen filtros propios del Dashboard.

### Modo oscuro y accesibilidad

- Los mismos significados y tokens semánticos aplican en claro y oscuro; cambian
  las superficies, no el color de los estados.
- El foco visible usa Oliva (Oliva claro en oscuro); las pestañas, chips de
  período, botones, enlaces y celdas son navegables por teclado. Las pestañas
  usan `variant="scrollable"` con botones de desplazamiento en móvil y cada
  pestaña está asociada a su panel (`role="tabpanel"`, `aria-labelledby`).
- Cambiar de pestaña solo alterna la vista activa sin repetir consultas; el
  selector de período y **Actualizar** renuevan los datos.
- `prefers-reduced-motion` desactiva la animación de los gráficos y las
  transiciones decorativas.
- Las tablas y los estados vacíos mantienen altura estable; los skeletons de KPIs
  y secciones reservan el mismo espacio que el contenido final.


## Semántica de administración

- **Navegación Seguridad**: el grupo Seguridad de **Administración** agrupa
  **Usuarios** (`/administracion/usuarios`), **Revisión de accesos**
  (`/administracion/usuarios/revision`) y **Roles** (`/administracion/roles`),
  todos con sus permisos de lectura correspondientes.
- **Usuarios**: usar primario verde cafetal para altas y estado de las cuentas.
  La sección **Invitaciones** muestra email, roles, expiración y estado
  (**Pendiente**, **Expirada**, **Aceptada**, **Cancelada**); el enlace nunca se
  muestra en la lista, solo en el diálogo **Invitación creada** con una alerta
  warning de que se muestra una única vez. En la tabla de usuarios, la columna
  **Acceso** combina chips de roles con el distintivo warning **N ajustes**.
- **Roles**: usar secundario café tostado para la estructura de roles y sus
  asignaciones. Los roles predefinidos llevan el chip info **Rol base** y solo
  ofrecen **Ver permisos** y **Duplicar**; los personalizados ofrecen **Editar**,
  **Permisos**, **Duplicar** y **Eliminar**.
- **Permisos**: usar acento ámbar para permisos efectivos, módulos cubiertos y
  asignaciones por rol. La matriz agrupa módulos por área (**Administración**,
  **Compras**, **Inventario**, **Ventas** y **Otros**), con columnas de acciones,
  selector de plantilla por fila, búsqueda, contadores y acciones masivas sobre
  lo visible. En ajustes individuales, cada celda marca su estado: **Heredado**
  (neutro), **Concedido** (success), **Revocado** (error) y **Sin acceso**
  (neutro).
- **Riesgo y excepción**: usar warning y error solo para cuentas pendientes,
  bloqueos, roles inactivos, permisos nuevos del catálogo o inconsistencias
  reales. La advertencia de impacto al guardar permisos de un rol con usuarios
  activos y la advertencia de enlace de invitación de un solo uso usan warning.
- **Revisión de accesos**: mostrar las seis tarjetas de resumen en cuadrícula
  responsive (2 columnas en móvil, 3 en tablet, 6 en pantallas grandes). Los
  **Permisos nuevos del catálogo** usan alerta warning con botón **Marcar como
  revisados** solo si el usuario tiene `Administracion.Permisos:Editar`; las
  tablas de usuarios sin rol, roles sin usuarios y cambios recientes usan
  `size="small"` y estados vacíos en texto secundario. Los cambios recientes
  muestran fecha, actor (o **Sistema**), acción como chip, entidad y resumen.

## Semántica de inventario

- **Lotes**: usar primario verde cafetal para lotes activos y el detalle seleccionado.
- **Existencias**: mostrar paquetes y peso neto con cifras alineadas a la derecha; el saldo bajo o insuficiente usa warning.
- **Movimientos**: diferenciar ingreso, salida, ajuste positivo y ajuste negativo con chips y colores consistentes.
- **Catálogos**: usar chips para activo, inactivo y eliminado; los catálogos inactivos o eliminados se muestran solo para conservar el historial.
- **Lote bloqueado**: usar error y una alerta visible; no ofrecer acciones de movimiento.
- **Acciones del lote**: **Editar materia prima**, **Editar lote** y **Eliminar
  lote** se muestran cuando el usuario tiene su permiso base
  (`Inventario.Lotes:Editar` o `Inventario.Lotes:Eliminar`). Si el lote no es
  elegible, el botón se muestra deshabilitado y debajo aparece el motivo visible
  traducido desde los códigos de no elegibilidad de la API, asociado al botón con
  `aria-describedby`; no se oculta la razón. Los motivos cubren estado inválido,
  trazabilidad incompleta, ventas activas, movimientos bloqueantes, costeo no
  disponible y lote anterior al inicio del costeo. Si falta el permiso base, la
  acción no se muestra. Una venta está activa solo cuando su estado es
  **Registrada**; las ventas **Cancelada** y **Anulada** no bloquean **Editar
  materia prima** ni **Eliminar lote**.
- **Editar materia prima**: requiere `Inventario.Lotes:Editar`,
  `Compras.Compras:Ver` y `Compras.Inventario:Crear` (los tres obligatorios).
  La acción **Regularizar** exige la misma combinación de permisos. El diálogo
  advierte con un alert warning el impacto en inventario (ajuste del saldo de
  cada compra por la diferencia entre consumo actual y nuevo) y en costo
  (recalculo del costo automático de materia prima). La tabla muestra
  **Disponible efectivo** con el desglose `saldo actual + consumo actual`, y
  exige una observación obligatoria de máximo 250 caracteres. Los errores de
  materia prima insuficiente, validación, permisos, no encontrado y conflicto
  usan alert error con el mensaje correspondiente; al guardar se refresca el
  detalle, la lista de lotes y el inventario de compras.

## Semántica de ventas

- **Venta registrada**: estado neutro o primario; **cancelada** y **anulada** usan warning/error según el impacto. Solo la venta en estado **Registrada** se considera activa; una venta cancelada o anulada conserva su historial y no bloquea las acciones del lote.
- **Pago pendiente, abono parcial y pagada**: usar warning, info y success respectivamente.
- **Entrega**: usar una progresión visual discreta (pendiente, lista, entregada) sin competir con el estado de pago.
- **Inventario disponible**: reutilizar la semántica de existencias; no mostrar acciones de venta si faltan permisos de inventario.
- **Acciones destructivas**: **Cancelar venta** y **Anular venta** exigen confirmación y motivo; se presentan como operaciones administrativas separadas del flujo normal. Están permitidas también en ventas **Entregadas**; en ese caso la pestaña **Gestión** muestra un alert warning con la restitución de inventario, la aclaración de que los pagos no se reembolsan automáticamente y la confirmación de devolución física, y la confirmación final repite la advertencia.

## Semántica de costos y rentabilidad

- **Navegación y secciones**: `/costos` se organiza en **Resumen**, **Lotes** y
  **Configuración**; dentro de Configuración solo existe **Vendedores y
  comisiones**. No hay pantallas ni enlaces de conceptos de costo, tarifas de
  costo, parámetros de costeo ni estimados. Las pestañas sin permiso no se
  muestran. El simulador vive dentro de Resumen como sección desplegable y no como
  pestaña independiente.
- **Resumen económico**: los cuatro KPIs principales (ingresos, costo vendido,
  utilidad neta y margen neto) usan los tonos semánticos del Dashboard; los
  indicadores adicionales se pliegan en **Ver más indicadores** sin inventar
  cifras. La cobertura baja se comunica con `warning`.
- **Hoja de costos del lote**: muestra solo materia prima automática (consolidada
  desde los consumos), gastos adicionales registrados con concepto y valor total,
  y ajustes con motivo. El encabezado prioriza costo total, costo/kg, utilidad
  neta y margen neto; el resto de indicadores y el análisis quedan en
  desplegables. La tabla de costos es compacta, con chips de clase (materia prima,
  gasto adicional, ajuste), monto vigente y detalle expandible por fila. Cualquier
  costo activo salvo materia prima permite editar y eliminar lógicamente, antes o
  después de vender; los cambios posteriores a la venta se reflejan con ajustes
  trazables sin alterar el snapshot original. El diálogo de gasto pide solo concepto
  y valor total; el de ajuste pide monto y motivo y pliega fecha, proveedor y
  referencia en opciones avanzadas.
- **Distribución automática**: el costo de producción se reparte por kg neto
  producido entre las presentaciones; la tabla muestra producidas, vendidas,
  disponibles, kg, costo asignado, costo unitario, ingreso, costo vendido,
  comisión, utilidad y margen. Los estados de costeo mantienen sus colores
  semánticos y los históricos se marcan como sin costeo.
- **Comisiones**: las pestañas Pendientes/Pagadas/Todas y los filtros plegables
  usan los mismos chips de estado; las acciones de pago y anulación se separan
  visualmente y exigen fecha o motivo respectivamente.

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

- **Acceso completo** (`success`): usuario activo con al menos un rol vigente o
  permisos concedidos individualmente.
- **Sin rol asignado** (`info`): cuenta activa sin rol activo; solo accede a lo
  que le concedan sus ajustes individuales.
- **Pendiente de activación** (`warning`): cuenta registrada que aún requiere
  activación, o activación con acceso en un solo paso.
- **Rol inactivo** (`default`): rol conservado, pero no vigente para asignación.
- **Invitación**: estados **Pendiente** (`warning`), **Expirada** (`default`),
  **Aceptada** (`success`) y **Cancelada** (`default`).
- **Ajustes individuales**: **Heredado**, **Concedido**, **Revocado** y
  **Sin acceso** como estados por permiso en la matriz del asistente de acceso.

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
- `Portal/src/app/administracion/usuarios/revision/page.tsx`
- `Portal/src/app/administracion/roles/page.tsx`
- `Portal/src/components/admin/permission-matrix.tsx`
- `Portal/src/components/admin/user-access-wizard.tsx`
- `Portal/src/lib/admin/roles.ts`
- `Portal/src/lib/admin/users.ts`
- `Portal/src/lib/admin/user-access.ts`
- `Portal/src/lib/admin/access-review.ts`
- `Portal/src/app/inventario/CafeTostado/page.tsx`
- `Portal/src/app/dashboard/ventas/page.tsx`
- `Portal/src/app/dashboard/page.tsx`
- `Portal/src/app/dashboard/layout.tsx`
- `Portal/src/app/compras/cafe/page.tsx`
- `Portal/src/app/costos/page.tsx`
- `Portal/src/app/costos/lotes/[id]/page.tsx`
- `Portal/src/components/costos/`
- `Portal/src/lib/costos/`
- `Portal/src/components/inventario/`
- `Portal/src/components/ventas/`
- `Portal/src/components/dashboard/`
- `Portal/src/lib/dashboard/`
- `Portal/src/hooks/useDashboardData.ts`
- `Portal/src/app/globals.css`
- `DOCS/MARCA/06-QA-CIERRE.md`
- `DOCS/MARCA/capturas/dashboard/`
