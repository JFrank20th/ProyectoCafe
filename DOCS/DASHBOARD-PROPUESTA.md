# Dashboard principal de Grieta — análisis y propuesta

> **Estado:** implementado. Fases 1–6 completadas y aprobadas.
> **Fecha:** 30 de noviembre de 2026.
> **Alcance:** Dashboard de `/dashboard` para los módulos vigentes:
> Administración, Inventario, Ventas y Compras de café. El Dashboard resume
> Ventas, Compras, Inventario y Clientes; no incluye Producción ni Contabilidad.
> **Regla principal:** todos los valores salen de datos reales del sistema.
> No se admiten cifras, series, clientes, productos ni alertas de demostración.

---

## 1. Resumen ejecutivo

El Portal ya tenía módulos operativos de Inventario, Ventas y Compras, pero el
Dashboard era una pantalla vacía (`Portal/src/app/dashboard/page.tsx` devolvía
`null`). La propuesta convirtió esa entrada en un panel operativo que responde,
en menos de una pantalla, cuatro preguntas:

1. **¿Cuánto se vendió y cuánto falta por cobrar?**
2. **¿Cuánto se compró y qué café sigue pendiente de secado?**
3. **¿Qué inventario hay disponible y qué lotes requieren atención?**
4. **¿Qué clientes y productos explican el resultado del período?**

La propuesta es **modular por permisos**: cada usuario ve solo las secciones de
los módulos que puede consultar. No se crea un permiso nuevo de Dashboard; se
reutilizan los permisos existentes de Ventas, Compras e Inventario.

La implementación recomendada se divide en **seis fases** para que cada sesión
de IA tenga un alcance cerrado, pruebas propias y una integración verificable.
Los prompts detallados están en
[`DOCS/PROMPTS-DASHBOARD.md`](PROMPTS-DASHBOARD.md).

---

## 2. Análisis del sistema

### 2.1 Stack y convenciones

| Capa | Tecnología | Observaciones |
| --- | --- | --- |
| Backend | .NET 10, Minimal APIs | Capas `Domain`, `Application`, `Infrastructure`, `API` |
| Persistencia | EF Core 10 + SQL Server/Azure SQL | Repositorios y migraciones idempotentes |
| Frontend | Next.js 15, React 19, TypeScript | App Router, componentes cliente para datos |
| UI | MUI 7, Emotion, Tabler Icons | Tema Berry adaptado a la marca Grieta |
| Estilos | MUI `sx` + Tailwind disponible | El patrón dominante del Portal es MUI `sx` |
| i18n | JSON propio (`messages/es.json`, `en`, `pt`, `fr`) | Claves planas por namespace |
| Pruebas backend | xUnit + `WebApplicationFactory` + EF InMemory | Hay pruebas SQL opcionales |
| Pruebas frontend | `node:test` + `tsx` | Se ejecutan sobre `src/**/*.test.ts` |

Convenciones relevantes:

- Los endpoints no usan `ProyectoCafeDbContext` directamente: invocan servicios
  de `Application`.
- Los servicios usan abstracciones de `Application/Abstractions/Persistence`
  implementadas en `Infrastructure/Repositories`.
- Los DTOs viven en `Application/DTOs`.
- Los endpoints se registran en `WebApplicationExtensions.MapApiEndpoints`.
- Los permisos se declaran con `Permissions.Policy(modulo, accion)`.
- El Portal consume la API con `apiFetch` y cookies; no usa un proxy de API.
- Los textos visibles no deben decir “ProyectoCafe”; la marca visible es
  **Grieta**.

### 2.2 Módulos y rutas vigentes

| Módulo | Pantalla | Estado | Datos principales |
| --- | --- | --- | --- |
| Administración | `/administracion/usuarios`, `/administracion/roles` | Implementado | Usuarios, roles, permisos |
| Inventario | `/inventario/CafeTostado` | Implementado | Lotes, existencias, movimientos, catálogos |
| Ventas | `/dashboard/ventas` | Implementado | Ventas, pagos, entregas, precios, clientes |
| Compras | `/compras/cafe` | Implementado | Caficultores, compras, liquidación, secado |
| Dashboard | `/dashboard` | **Implementado** | Resumen de Ventas, Compras, Inventario y Clientes |

### 2.3 Modelo de datos disponible

| Entidad / tabla | Campos útiles para el Dashboard | Estados / reglas |
| --- | --- | --- |
| `Venta` | `FechaVenta`, `Total`, `ClienteId`, `EstadoEntrega`, `Observacion` | `EstadoVenta`: Registrada, Cancelada, Anulada |
| `VentaDetalle` | `PresentacionCafeId`, `TipoCafeId`, `CantidadPaquetes`, `Subtotal` | Se usa para top productos |
| `PagoVenta` | `Monto`, `FechaPago`, `MetodoPago` | `MontoPagado` y `SaldoPendiente` se calculan desde los pagos |
| `Cliente` | `Nombre`, `Estado`, `CreadoEn` | Activo, Inactivo, Eliminado |
| `CompraCafe` | `FechaCompra`, `PesoInicialKg`, `TotalPagar`, `ValorBase`, `ValorIncentivos`, `Estado` | Registrada o SecadoCompletado; compra inmutable |
| `SecadoCompraCafe` | `PesoFinalKg`, `ReduccionKg`, `ReduccionPorcentaje` | Solo para compras que requieren secado |
| `Caficultor` | `Nombre`, `Estado`, `CreadoEn` | Activo, Inactivo, Eliminado |
| `LoteCafeTerminado` | `CodigoLote`, `FechaProduccion`, `FechaVencimiento`, `Estado` | Activo, Agotado, Bloqueado, Eliminado |
| `LoteCafeExistencia` | `CantidadPaquetes`, `PesoUnitarioGramos`, `PesoNetoKg` | El peso neto es columna calculada |
| `MovimientoLoteCafe` | `TipoMovimiento`, `CantidadPaquetes`, `PesoNetoKg`, `FechaMovimiento` | Ingreso, Salida, Ajuste positivo, Ajuste negativo |
| `PresentacionCafe`, `TipoCafe` | `Nombre`, `Codigo`, `Estado` | Catálogos activos/inactivos/eliminados |
| `PrecioVenta` | `Precio`, `PresentacionCafeId` | No se usa para histórico de ventas: la venta congela `PrecioUnitario` |

### 2.4 Permisos existentes que gobiernan el Dashboard

No se propone un módulo `Dashboard` nuevo. Las secciones usan los permisos
vigentes:

| Sección | Permiso requerido |
| --- | --- |
| Ventas, cartera, top clientes/productos, ventas recientes | `Ventas.Ventas` / `Ver` |
| Clientes (activos, nuevos, con ventas) | `Ventas.Clientes` / `Ver` |
| Compras, caficultores, secado | `Compras.Compras` / `Ver` |
| Inventario, lotes, existencias, vencimientos | `Inventario.Lotes` / `Ver` **y** `Inventario.Existencias` / `Ver` |
| Movimientos de inventario | `Inventario.Movimientos` / `Ver` **y** `Inventario.Lotes` / `Ver` |

La API sigue siendo la autoridad final. El frontend puede ocultar secciones,
pero cada endpoint debe exigir sus políticas.

### 2.5 Estado actual del Dashboard

- `Portal/src/app/dashboard/page.tsx` renderiza `<DashboardView />`; ya no
  devuelve `null`.
- `Portal/src/app/dashboard/layout.tsx` exige sesión. Los permisos se aplican en
  cada endpoint y en la selección de secciones del frontend.
- `Portal/src/lib/navigation.ts` expone Dashboard como entrada principal
  autenticada.
- `Portal/src/tests/dashboard.test.ts` verifica que el Dashboard está
  implementado, que sigue dentro del shell autenticado y que los cuatro idiomas
  comparten el namespace `dashboard`.
- Los endpoints viven en `/api/v1/dashboard` y reutilizan los permisos de
  Ventas, Compras e Inventario. El detalle de contratos, fórmulas y pruebas está
  en este documento.
- La documentación de usuario y la guía visual describen el Dashboard operativo
  desde la fase 6.

### 2.6 Límites reales del sistema que condicionan la propuesta

Estos límites son importantes para no inventar métricas:

1. **No existe un módulo de Producción agregado.** Hay lotes de café terminado
   con `FechaProduccion` y, desde la iniciativa de trazabilidad, consumos de
   materia prima y rendimiento por lote. El Dashboard no agrega “kg producidos”
   ni “eficiencia de producción” global; muestra “lotes registrados por fecha de
   producción”, “ingresos a inventario” y los KPIs de materia prima, con
   etiquetas precisas.
2. **No existe contabilidad ni costo por lote.** No hay costo unitario del café
   terminado, costo de producción ni margen. No se mostrará utilidad, margen ni
   rentabilidad. Se puede comparar valor vendido contra valor comprado, pero
   **no** es margen: son magnitudes de módulos distintos.
3. **La materia prima y el café terminado son inventarios separados.** Las
   compras crean inventario de materia prima por compra, no existencias de café
   terminado. El Dashboard muestra ambos por separado y no suma la materia prima
   al inventario disponible para la venta.
4. **El precio de compra se congela en cada compra.** No hay catálogo histórico
   de precios de compra; el cálculo se hace con los valores aplicados guardados
   en la compra.
5. **Las ventas canceladas o anuladas no son ventas válidas.** Se excluyen de
   todos los indicadores comerciales. El inventario ya refleja sus restituciones.
6. **No hay stock mínimo configurado.** No se puede afirmar “stock bajo” sin una
   regla de negocio. Las alertas de inventario se basarán en hechos objetivos:
   agotado, bloqueado, vencido o próximo a vencer.
7. **No hay presupuesto ni metas.** Las barras de progreso solo se usarán cuando
   exista un denominador real (por ejemplo, cobrado/facturado o secado
   completado/pendiente), nunca contra una meta inventada.
8. **El cliente es opcional en la venta.** Los reportes deben incluir un grupo
   “Sin cliente” en lugar de descartar esas ventas.

---

## 3. Principios de diseño

1. **Datos reales o nada.** Cada tarjeta, gráfico y tabla se alimenta de la API.
   Si no hay datos, se muestra un estado vacío honesto; no un valor de ejemplo.
2. **Permisos primero.** Un usuario de Compras no debe recibir datos de Ventas ni
   viceversa. La UI y la API respetan los permisos existentes.
3. **Lectura en una sola pasada.** El período se elige una vez y afecta a todas
   las secciones temporales. El inventario se muestra como foto actual.
4. **Métricas explicables.** Cada KPI tiene una fórmula y una fuente. Los
   tooltips explican qué incluye y qué excluye.
5. **Comparaciones honestas.** Una variación solo se muestra si existe período
   anterior con base. Si no, se indica “Sin comparación”.
6. **Densidad visual controlada.** Mucha información, pero jerarquizada: primero
   KPIs, después tendencia y alertas, luego detalle por módulo.
7. **Accesibilidad y modo oscuro desde el inicio.** No se deja para el final.
8. **Cero acoplamiento a datos de demo.** No hay arrays de ejemplo, ni fallback
   con valores aleatorios, ni “mock data” en componentes.

---

## 4. Propuesta funcional

### 4.1 Objetivo de la pantalla

El Dashboard debe ser la vista de entrada para un usuario autenticado y servir
como resumen operativo, no como reemplazo de los módulos. Cada sección debe
permitir detectar una situación y llevar al módulo correspondiente para actuar.

### 4.2 Distribución propuesta

Vista de escritorio (≥ 1200 px):

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│ Panel de control                                      [7d] [30d] [90d] [Mes] │
│ Estado general de Grieta · 1–30 nov 2026              Actualizar · 10:42      │
├──────────────────────────────────────────────────────────────────────────────┤
│ ┌──────────────┐ ┌──────────────┐ ┌──────────────┐ ┌──────────────┐          │
│ │ Ventas       │ │ Cartera      │ │ Compras      │ │ Inventario   │          │
│ │ $12,4 M      │ │ $4,5 M       │ │ $8,1 M       │ │ 182,4 kg     │          │
│ │ 42 ventas    │ │ 7 con saldo  │ │ 1.250 kg     │ │ 96 paquetes  │          │
│ │ ▲ 27,5 %     │ │ 2 > 30 días  │ │ ▲ 12,0 %     │ │ 8 lotes      │          │
│ └──────────────┘ └──────────────┘ └──────────────┘ └──────────────┘          │
├───────────────────────────────────────────────┬──────────────────────────────┤
│ Evolución de ventas y compras                 │ Alertas operativas           │
│ (línea/área, monto COP por día)               │ • 2 lotes vencidos           │
│                                               │ • 3 compras por secar        │
│                                               │ • 5 lotes por vencer         │
│                                               │ • 7 ventas con saldo         │
├───────────────────────┬───────────────────────┼──────────────────────────────┤
│ Ventas                │ Compras               │ Inventario                   │
│ • Avance de cobro     │ • Tipos de compra     │ • Existencias por presentación│
│ • Estados de pago     │ • Secado pendiente    │ • Lotes por vencer           │
│ • Top clientes        │ • Top caficultores    │ • Últimos movimientos        │
│ • Top productos       │                       │                              │
├───────────────────────────────────────┬──────────────────────────────────────┤
│ Últimas ventas                        │ Últimas compras                      │
│ (tabla compacta)                      │ (tabla compacta)                     │
├───────────────────────────────────────┴──────────────────────────────────────┤
│ Clientes · Lotes recientes · Producción registrada (lotes por fecha)         │
└──────────────────────────────────────────────────────────────────────────────┘
```

No es obligatorio que todas las filas existan para todos los usuarios: si falta
un permiso, la sección se omite y la grilla se reacomoda.

Vista móvil:

- Header apilado; selector de período con scroll horizontal o `Select`.
- KPIs en una columna (dos columnas desde `sm` si el ancho lo permite).
- Gráficos a ancho completo, altura fija de 260–300 px.
- Tablas con scroll horizontal y primera columna legible.
- Alertas antes de los detalles, para que lo urgente quede arriba.

### 4.3 Selector de período

Para evitar desfases de zona horaria y simplificar la API, el período se envía
como un código, no como fechas calculadas por el navegador:

| Código | Rango | Comparativo |
| --- | --- | --- |
| `7d` | Hoy y los 6 días anteriores | 7 días inmediatamente anteriores |
| `30d` | Hoy y los 29 días anteriores | 30 días inmediatamente anteriores |
| `90d` | Hoy y los 89 días anteriores | 90 días inmediatamente anteriores |
| `mes` | Primer día del mes actual hasta hoy | Ventana de igual longitud inmediatamente anterior |

- Período por defecto: `30d`.
- El servidor calcula las fechas con `TimeProvider` y las devuelve en el DTO
  `periodo`; el frontend usa esas fechas para las etiquetas.
- El comparativo es la ventana de igual número de días inmediatamente anterior.
- No se admiten fechas futuras ni rangos personalizados en el MVP. Si más
  adelante se requiere un rango personalizado, se agrega como parámetro
  `desde`/`hasta` con validación y granularidad.

### 4.4 KPIs principales

La fila superior muestra hasta cuatro tarjetas. Cada tarjeta incluye: etiqueta,
valor principal, contexto (cantidad, kg o saldo), variación contra el período
anterior cuando aplica, y un tooltip con la fórmula.

| # | KPI | Valor principal | Contexto | Comparación | Fuente |
| --- | --- | --- | --- | --- | --- |
| 1 | **Ventas del período** | Suma de `Total` de ventas registradas | N.º de ventas y ticket promedio | % vs. período anterior | `Ventas` + `VentaDetalle` |
| 2 | **Cartera pendiente** | Suma de saldos de ventas registradas | N.º de ventas con saldo y monto > 30 días | Sin comparación temporal; se muestra antigüedad | `Ventas` + `PagosVenta` |
| 3 | **Compras del período** | Suma de `TotalPagar` | Kg recibidos y precio promedio por kg | % vs. período anterior | `CompraCafe` |
| 4 | **Inventario disponible** | Kg netos actuales | Paquetes y lotes activos | Sin comparación; es una foto actual | `LotesCafeExistencia` + `LoteCafeTerminado` |

Reglas de presentación:

- Ventas: si el período anterior es 0, la variación es `null` y se muestra
  “Sin comparación”. No se muestra `∞` ni un porcentaje inventado.
- Compras: la variación es informativa, no “buena” o “mala”; se usa color
  neutro. Aumentar compras no implica mejor desempeño.
- Cartera: un aumento se marca con `warning`, no con `success`.
- Inventario: no se compara contra un período porque el stock es una foto; solo
  se comparan los movimientos del período.

### 4.5 Sección de Ventas

| Indicador / componente | Fórmula o regla | Visualización |
| --- | --- | --- |
| Facturado | `Σ Venta.Total` donde `Estado = Registrada` y `FechaVenta` en el período | KPI + serie diaria |
| N.º de ventas | Conteo de ventas registradas en el período | KPI / subtítulo |
| Ticket promedio | `Facturado / N.º de ventas` (0 si no hay ventas) | Mini KPI |
| Cobros del período | `Σ PagoVenta.Monto` con `FechaPago` en el período, sin importar la fecha de la venta | Mini KPI de flujo de caja |
| Cobrado acumulado del período | `Σ MontoPagado` de las ventas del período (pagos hasta hoy) | Barra de progreso |
| Avance de cobro | `Cobrado acumulado del período / Facturado` | `LinearProgress` con porcentaje |
| Cartera pendiente | `Σ max(0, Total − Σ pagos)` de ventas registradas con saldo > 0 | KPI + tabla/segmento |
| Cartera > 30 días | Ventas registradas con saldo > 0 y `FechaVenta < hoy − 30 días` | Alerta warning |
| Ventas por estado de pago | Pendiente: sin pagos; Abono: 0 < pagado < total; Pagada: pagado ≥ total | Donut + leyenda |
| Entregas abiertas | Ventas registradas con `EstadoEntrega != Entregada` | Contador + pipeline |
| Serie diaria | Agrupación por día de `FechaVenta`; se rellenan días sin ventas con 0 | Gráfico de línea/área |
| Top clientes | Agrupar por `ClienteId`; incluir “Sin cliente”; ordenar por total descendente; top 5 | Tabla con barra relativa |
| Top productos | Agrupar por presentación + tipo de café; sumar paquetes y subtotal; top 5 | Barras horizontales |
| Ventas recientes | Últimas 5–8 ventas registradas, ordenadas por fecha descendente | Tabla compacta |
| Clientes con ventas | Clientes distintos con al menos una venta registrada en el período | Mini KPI |

Notas:

- **No** se usa `PrecioVenta` para recalcular ventas históricas: el detalle ya
  guarda `PrecioUnitario` y `Subtotal`.
- Las ventas canceladas y anuladas se excluyen de todos los agregados.
- “Cobros del período” y “Cobrado acumulado del período” son métricas distintas:
  la primera es caja por fecha de pago; la segunda es el avance de las ventas del
  período. La UI debe nombrarlas con precisión.
- La cartera es una foto actual, no del período.

### 4.6 Sección de Compras

| Indicador / componente | Fórmula o regla | Visualización |
| --- | --- | --- |
| Total comprado | `Σ TotalPagar` de compras del período (ambos estados) | KPI |
| N.º de compras | Conteo de compras del período | Subtítulo |
| Kg recibidos | `Σ PesoInicialKg` del período | KPI secundario |
| Precio promedio por kg | `TotalPagar / PesoInicialKg` (0 si no hay kg) | Mini KPI; es un promedio calculado, no un precio de catálogo |
| Compras por tipo | Agrupar por `TipoCompraNombreAplicado`; contar, kg y total | Barras o donut |
| Top caficultores | Agrupar por `CaficultorId`; contar compras, kg y total; top 5 | Tabla |
| Secado pendiente | Compras con `RequiereSecadoAplicado = true` y `Estado = Registrada` | Alerta + lista |
| Secado completado | Compras con `Estado = SecadoCompletado` / total que requiere secado | Progreso real |
| Serie diaria | `Σ TotalPagar` y kg por `FechaCompra` | Gráfico |
| Compras recientes | Últimas 5 compras, ordenadas por fecha descendente | Tabla compacta |
| Caficultores con compras | Caficultores distintos con al menos una compra en el período | Mini KPI |

Notas:

- Las compras son inmutables; no se editan ni eliminan. Se incluyen en el
  período por `FechaCompra`.
- El estado `SecadoCompletado` no recalcula la liquidación; el total pagado es
  el valor congelado de la compra.
- No se muestra inventario de café verde ni se suma a las existencias de café
  terminado.

### 4.7 Sección de Inventario y “producción registrada”

| Indicador / componente | Fórmula o regla | Visualización |
| --- | --- | --- |
| Kg disponibles | `Σ CantidadPaquetes × PesoUnitarioGramos / 1000` de existencias de lotes no eliminados | KPI |
| Paquetes disponibles | `Σ CantidadPaquetes` de esas existencias | KPI secundario |
| Lotes activos / agotados / bloqueados | Conteo por `EstadoLoteCafe`, excluyendo Eliminado; además `LotesBloqueadosConStock` para la alerta | Chips / tarjetas |
| Existencias por presentación | Agrupar existencias por presentación; paquetes y kg | Barras horizontales |
| Existencias por tipo de café | Agrupar por tipo; paquetes y kg | Barras o tabla |
| Lotes por vencer | Lotes no eliminados con stock > 0 y `FechaVencimiento` entre hoy y hoy + 30 días | Lista warning |
| Lotes vencidos | Lotes no eliminados con stock > 0 y `FechaVencimiento < hoy` | Lista error |
| Movimientos del período | Agrupar por tipo: ingreso, salida, ajuste positivo, ajuste negativo; kg y cantidad | Mini tarjetas |
| Movimientos recientes | Últimos 5–8 movimientos del período | Tabla compacta |
| Lotes registrados por producción | Lotes con `FechaProduccion` en el período; conteo y serie | Mini KPI / gráfico |
| Lotes recientes | Últimos lotes por `FechaProduccion` | Tabla compacta |

Notas:

- No se muestra “kg producidos”: el sistema no guarda la cantidad producida
  inicial del lote. Solo se conoce la existencia actual y los movimientos.
- “Ingresos a inventario” es la suma de movimientos de ingreso/ajuste positivo
  del período; no equivale automáticamente a producción.
- No se muestra valor económico del inventario porque no hay costo por lote.
- Los lotes bloqueados se muestran como alerta operativa; no se ofrecen acciones
  de movimiento desde el Dashboard.

### 4.8 Clientes

| Indicador | Fórmula | Permiso |
| --- | --- | --- |
| Clientes activos | `Cliente.Estado = Activo` | `Ventas.Clientes` / `Ver` |
| Clientes nuevos | `Cliente.CreadoEn` en el período | `Ventas.Clientes` / `Ver` |
| Clientes con ventas | Clientes distintos con venta registrada en el período | `Ventas.Ventas` / `Ver` |
| Top clientes | Agrupación de ventas por cliente (incluye “Sin cliente”) | `Ventas.Ventas` / `Ver` |

Si el usuario no tiene permiso de Clientes, la tarjeta de directorio se omite.
El conteo de clientes con ventas y el top de clientes siguen disponibles dentro
de Ventas porque se derivan de las ventas que el usuario ya puede consultar.

### 4.9 Alertas operativas

Las alertas son reglas basadas en hechos del sistema. No son umbrales inventados
de “stock bajo” ni proyecciones.

| Alerta | Condición | Severidad | Acción |
| --- | --- | --- | --- |
| Lotes vencidos con stock | `FechaVencimiento < hoy` y stock > 0 | Error | Ir a Inventario |
| Lotes por vencer | `FechaVencimiento` entre hoy y hoy + 30 días y stock > 0 | Warning | Ir a Inventario |
| Lotes bloqueados con stock | `Estado = Bloqueado` y stock > 0 | Warning/Error | Ir a Inventario |
| Compras pendientes de secado | `RequiereSecadoAplicado` y `Estado = Registrada` | Warning | Ir a Compras |
| Cartera con más de 30 días | Venta registrada con saldo > 0 y `FechaVenta < hoy − 30 días` | Warning | Ir a Ventas |
| Entregas abiertas | Venta registrada con `EstadoEntrega != Entregada` | Info | Ir a Ventas |
| Ventas con abono parcial | Venta registrada con 0 < pagado < total | Info | Ir a Ventas |
| Sin alertas | Ninguna condición anterior | Success | — |

El umbral de 30 días es una regla operativa explícita y visible en el tooltip;
no es un dato histórico. Si el negocio define otro umbral, se cambia en un solo
lugar del backend.

### 4.10 Tablas y resúmenes

Tablas del MVP:

1. **Últimas ventas**: número, fecha, cliente, total, estado de pago, estado de
   entrega.
2. **Últimas compras**: número, fecha, caficultor, kg, total, estado.
3. **Top clientes**: cliente, ventas, total, participación relativa.
4. **Top productos**: presentación/tipo, paquetes, total.
5. **Top caficultores**: caficultor, compras, kg, total.
6. **Lotes por vencer/vencidos**: código, fecha de producción, vencimiento,
   días restantes, paquetes, kg, estado.
7. **Movimientos recientes**: fecha, lote, presentación/tipo, tipo de movimiento,
   paquetes, kg, referencia.

Las tablas son compactas (`size="small"`), con scroll horizontal en móvil y
enlaces “Ver todo” al módulo correspondiente. No se implementan filtros propios
del Dashboard en el MVP: para filtrar, el usuario va al módulo.

### 4.11 Interacciones

- Cambio de período actualiza todas las secciones temporales en paralelo.
- Botón **Actualizar** vuelve a consultar; muestra la hora de última
  actualización.
- Tooltips en gráficos y KPIs con fórmula, período y exclusiones.
- Leyendas de gráficos permiten ocultar/mostrar series.
- Alertas y enlaces “Ver todo” navegan al módulo.
- Reintento por sección si una llamada falla; el resto del Dashboard sigue
  visible.
- Sin acciones destructivas desde el Dashboard.

### 4.12 Estados de la pantalla

| Estado | Comportamiento |
| --- | --- |
| Cargando | Skeletons con la misma altura que las tarjetas/gráficos; sin saltos de layout |
| Sin datos | Cero real en KPIs + estado vacío ilustrado en gráficos/tablas, con enlace al módulo si tiene permiso |
| Error parcial | Alerta en la sección afectada + botón Reintentar; las demás secciones siguen |
| Sin permisos | Se omite la sección; si no hay ninguna, mensaje “Tu cuenta no tiene módulos asignados” |
| Sin comparación | Chip “Sin comparación”; no se calcula variación |
| Modo oscuro | Mismos significados; superficies y textos desde tokens |
| Sesión expirada | `apiFetch` redirige a login (comportamiento existente) |

---

## 5. Identidad visual

La fuente de verdad es `Portal/src/brand/tokens.ts`. No se introducen colores
fuera de la paleta ni se recolorea el logotipo.

### 5.1 Paleta y semántica

| Uso | Token / color |
| --- | --- |
| Primario / ventas | Oliva `#68633E` (`primary.main`) |
| Secundario / inventario | Café `#533C2F` (`secondary.main`) |
| Acento / compras | Ocre `#CC8B3F` (`warning.main` / `orange.main`) |
| Fondo | Hueso `#E9E6DC` (`background.default`) |
| Tarjetas | Paper `#FBF8F1` (`background.paper`) |
| Bordes | Arena `#D1C4A1` (`divider`) |
| Texto | Tinta `#2E3111` (`text.primary`) |
| Éxito | Verde oliva funcional (`success.main`) |
| Advertencia | Ocre (`warning.main`) |
| Error | Terracota (`error.main`) |
| Información | Verde azulado controlado (`info.main`) |

Reglas:

- El color no es el único portador de significado: siempre hay texto, icono o
  etiqueta.
- Compras usa Ocre, pero su variación no se pinta como “buena/mala”.
- Cartera usa warning; no se usa success para “más cartera”.
- Los gráficos usan la paleta del tema, no hex sueltos.

### 5.2 Tipografía y componentes

- Títulos de página: Fraunces (`h1`/`h4`).
- Cuerpo, tablas y botones: Montserrat.
- Overlines, etiquetas y chips: Bricolage Grotesque.
- Valores grandes de KPI: Fraunces, peso 600, tamaño 1.75–2rem.
- Tarjetas: `Card variant="outlined"`, borde `divider`, fondo `paper`, radio del
  tema; sin sombras pesadas.
- Encabezado del Dashboard: bloque limpio con una línea de acento Ocre; sin
  patrones decorativos detrás de datos densos.
- Iconos: Tabler (`@tabler/icons-react`), tamaño 20–24 px, en círculo con tinte
  del color semántico.
- Chips de variación: flecha + porcentaje + “vs. período anterior”; variante
  `default` cuando no hay comparación.

### 5.3 Accesibilidad

- Contraste AA en claro y oscuro.
- `aria-label` en gráficos, botones de icono y enlaces “Ver todo”.
- Tablas con encabezados `scope="col"`.
- Foco visible en chips de período, botones y enlaces.
- Los gráficos tienen una tabla o texto alternativo con los valores principales.
- `prefers-reduced-motion`: sin animaciones de entrada; transiciones discretas.
- No se usan colores solos para estados de pago/entrega.

---

## 6. Arquitectura de implementación

### 6.1 Endpoints propuestos

Todos cuelgan de `/api/v1/dashboard` y aceptan `?periodo=7d|30d|90d|mes`.
El período por defecto es `30d`.

| Método | Ruta | Políticas | Devuelve |
| --- | --- | --- | --- |
| GET | `/api/v1/dashboard/ventas` | `Ventas.Ventas:Ver` | Resumen comercial, cartera, serie, top lists y ventas recientes |
| GET | `/api/v1/dashboard/compras` | `Compras.Compras:Ver` | Resumen de compras, tipos, caficultores, secado y serie |
| GET | `/api/v1/dashboard/inventario` | `Inventario.Lotes:Ver` + `Inventario.Existencias:Ver` | Stock actual, lotes, vencimientos y lotes por producción |
| GET | `/api/v1/dashboard/inventario/movimientos` | `Inventario.Movimientos:Ver` + `Inventario.Lotes:Ver` | Movimientos del período y resumen por tipo |
| GET | `/api/v1/dashboard/clientes` | `Ventas.Clientes:Ver` | Activos y nuevos en el período |

Decisiones:

- **No** se crea un endpoint monolítico con todo. Endpoints separados permiten
  permisos precisos, carga en paralelo y fallos parciales.
- **No** se crea un permiso `Dashboard.Ver`; se reutilizan los permisos de los
  módulos. Un usuario sin módulos no ve datos.
- Los endpoints son de solo lectura. No hay escrituras desde el Dashboard.
- Las rutas usan el grupo `/api/v1/dashboard` y se registran en
  `MapDashboardEndpoints`.

### 6.2 Contrato de período

DTO compartido:

```json
{
  "periodo": {
    "codigo": "30d",
    "desde": "2026-11-01",
    "hasta": "2026-11-30",
    "comparativoDesde": "2026-10-02",
    "comparativoHasta": "2026-10-31"
  }
}
```

Reglas:

- `codigo` es el código solicitado y normalizado.
- `desde`/`hasta` son fechas inclusivas.
- El backend calcula el comparativo con la misma cantidad de días.
- Un código inválido devuelve `400 ValidationProblem` con el campo `periodo`.
- Los cálculos usan límites `[desde 00:00, hasta + 1 día 00:00)` y
  `DateOnly` para las fechas del contrato.
- El servidor usa `TimeProvider` para que las pruebas sean deterministas.

### 6.3 Forma de los DTOs (resumen)

Los nombres exactos se definen en
`ProyectoCafe.Application/DTOs/Dashboard/DashboardDtos.cs`. La forma recomendada:

```text
DashboardPeriodoDto
  Codigo, Desde, Hasta, ComparativoDesde, ComparativoHasta

MetricaComparadaDto
  Actual, Anterior, VariacionPorcentaje (nullable)

VentasDashboardDto
  Periodo
  MontoVendido, CantidadVentas, TicketPromedio (MetricaComparadaDto)
  CobrosPeriodo
  CobradoAcumuladoPeriodo
  PorcentajeCobradoPeriodo
  Cartera (monto, ventasConSaldo, montoMayor30Dias, ventasMayor30Dias)
  VentasPorEstadoPago[]
  Entregas (abiertas, porEstado[])
  Serie[] (fecha, monto, cantidad)
  TopClientes[] (clienteId?, nombre, ventas, total)
  TopProductos[] (presentacion, tipoCafe, paquetes, total)
  VentasRecientes[] (ventaId, numero, fecha, cliente, total, estadoPago, estadoEntrega)
  ClientesConVentas

ComprasDashboardDto
  Periodo
  TotalComprado, CantidadCompras, KgComprados (MetricaComparadaDto)
  PrecioPromedioKg
  ComprasPorTipo[] (tipo, compras, kg, total)
  TopCaficultores[] (caficultorId, nombre, compras, kg, total)
  Secado (pendientes, kgPendientes, completadas, porcentajeCompletado, items[])
  Serie[] (fecha, total, kg, compras)
  ComprasRecientes[] (compraId, numero, fecha, caficultor, kg, total, estado)
  CaficultoresConComprasPeriodo

InventarioDashboardDto
  Periodo
  TotalPaquetes, TotalPesoNetoKg
  LotesActivos, LotesAgotados, LotesBloqueados, LotesBloqueadosConStock
  ExistenciasPorPresentacion[] (presentacion, paquetes, kg)
  ExistenciasPorTipoCafe[] (tipoCafe, paquetes, kg)
  LotesPorVencer[] (loteId, codigo, fechaProduccion, fechaVencimiento, dias, paquetes, kg, estado)
  LotesVencidos[]
  LotesProducidosPeriodo
  SerieLotesProducidos[] (fecha, lotes)
  LotesRecientes[]

MovimientosDashboardDto
  Periodo
  IngresosKg, SalidasKg, AjustesPositivosKg, AjustesNegativosKg
  MovimientosPorTipo[]
  MovimientosRecientes[] (fecha, lote, presentacion, tipoCafe, tipoMovimiento, paquetes, kg, referencia)

ClientesDashboardDto
  Periodo
  Activos, NuevosPeriodo
```

Los importes se serializan como números decimales; el frontend los formatea en
COP. Las listas “top” se limitan a 5 y las recientes a 5–8 para no inflar la
respuesta.

### 6.4 Capas del backend

Archivos nuevos:

```text
server/api/ProyectoCafe.Application/DTOs/Dashboard/DashboardDtos.cs
server/api/ProyectoCafe.Application/Abstractions/Persistence/IDashboardRepository.cs
server/api/ProyectoCafe.Application/Services/DashboardService.cs
server/api/ProyectoCafe.Infrastructure/Repositories/DashboardRepository.cs
server/api/ProyectoCafe.API/Endpoints/DashboardEndpoints.cs
```

Archivos a modificar:

```text
server/api/ProyectoCafe.Application/Extensions/ServiceCollectionExtensions.cs
server/api/ProyectoCafe.Infrastructure/Extensions/ServiceCollectionExtensions.cs
server/api/ProyectoCafe.API/Extensions/WebApplicationExtensions.cs
```

Reglas:

- El endpoint solo orquesta: valida el período, invoca `DashboardService` y
  devuelve `Results.Ok` o `Results.ValidationProblem`.
- `DashboardService` calcula comparativos y arma los DTOs.
- `DashboardRepository` proyecta directamente en SQL con `AsNoTracking()`, sin
  cargar entidades completas ni provocar N+1.
- Los nombres de catálogo aplicados en compras se toman de las columnas
  `*Aplicado` de `CompraCafe` para conservar el histórico.
- Para ventas se usan los nombres actuales de presentación/tipo; el detalle de
  venta ya congeló precio y subtotal.
- No se modifica el esquema salvo que una medición demuestre que falta un índice.
  Si se agrega, se crea migración y se regenera el script idempotente.

### 6.5 Estrategia de consultas

- Ventas del período: filtrar por `Estado == Registrada` y rango de
  `FechaVenta`; agregar `Sum(Total)`, `Count`.
- Pagos: sumar `PagoVenta.Monto` por `FechaPago` del período.
- Cartera: sumar `Total − pagos` por venta registrada con saldo > 0. Para el
  tramo > 30 días, filtrar por `FechaVenta`.
- Estado de pago: calcular en SQL con el total pagado por venta (subconsulta
  agregada) o proyectar y agrupar en memoria si el volumen es pequeño. Preferir
  SQL para no traer todas las ventas.
- Top productos: `VentaDetalle` unido a `Venta` registrada, agrupado por
  presentación + tipo.
- Compras: agrupar por columnas aplicadas y por `CaficultorId`.
- Inventario: sumar `CantidadPaquetes` y
  `CantidadPaquetes * PesoUnitarioGramos / 1000` de existencias cuyo lote no esté
  eliminado. Es la misma fórmula de la columna calculada `PesoNetoKg`.
- Vencimientos: filtrar por `FechaVencimiento` y stock > 0; calcular los días en
  memoria después de la consulta.
- Movimientos: unir existencia → lote/presentación/tipo, filtrar por
  `FechaMovimiento`, agrupar por tipo y listar recientes.
- Series: agrupar por día y rellenar los días sin datos con 0 en el servicio.
- Consultas de listas: `OrderByDescending(...).ThenBy(...).Take(limit)` con
  desempate estable.

Índices: el esquema actual ya tiene índices por `FechaVenta`, `FechaCompra`,
`Estado` de lote y movimientos. No se agregan índices “por si acaso”. Si el
volumen real lo exige, se evalúan compuestos como
`Ventas(Estado, FechaVenta)` y `PagosVenta(FechaPago)` con una migración y su
script idempotente.

### 6.6 Frontend

Archivos nuevos:

```text
Portal/src/lib/dashboard/types.ts
Portal/src/lib/dashboard/period.ts
Portal/src/lib/dashboard/format.ts
Portal/src/lib/dashboard/api.ts
Portal/src/lib/dashboard/alerts.ts
Portal/src/hooks/useDashboardData.ts
Portal/src/components/dashboard/
  dashboard-view.tsx
  dashboard-header.tsx
  kpi-card.tsx
  dashboard-alerts.tsx
  sales-trend-chart.tsx
  sales-summary-card.tsx
  top-clients-table.tsx
  top-products-chart.tsx
  recent-sales-table.tsx
  purchases-summary-card.tsx
  purchases-by-type-chart.tsx
  recent-purchases-table.tsx
  inventory-summary-card.tsx
  inventory-by-presentation-chart.tsx
  expiring-lots-table.tsx
  recent-movements-table.tsx
  clients-summary-card.tsx
  section-card.tsx
  section-error.tsx
  empty-state.tsx
  dashboard-skeletons.tsx
```

Archivos a modificar:

```text
Portal/src/app/dashboard/page.tsx
Portal/messages/es.json
Portal/messages/en.json
Portal/messages/pt.json
Portal/messages/fr.json
Portal/src/tests/dashboard.test.ts
Portal/package.json (solo cuando se agregue el gráfico, fase 4)
```

Patrón:

- `page.tsx` es un Server Component delgado que renderiza `<DashboardView />`.
- `DashboardView` es un Client Component (`'use client'`) porque usa `useAuth`,
  `apiFetch`, estado y MUI.
- `useDashboardData(periodo)` consulta en paralelo solo las secciones
  permitidas, con `Promise.allSettled` y un `AbortController` por período.
- Cada sección tiene su propio estado de carga/error; un fallo no tumba la
  pantalla.
- El frontend no recalcula métricas de negocio: consume los DTOs. Solo formatea,
  ordena y compone alertas a partir de campos ya calculados.
- Los textos van en el namespace `dashboard` de los cuatro idiomas. No se
  hardcodean etiquetas visibles en los componentes.

### 6.7 Gráficos

Se recomienda `@mui/x-charts@^9.18.1` por compatibilidad verificada con MUI 7.3
y React 19. Agregar también `@mui/system@^7.3.10` como dependencia directa para
satisfacer el peer dependency.

Tipos:

- Línea/área para ventas y compras por día.
- Donut para estado de pago.
- Barras horizontales para productos, presentaciones y tipos.
- Sparkline opcional dentro de KPI si el rendimiento lo permite.

Reglas:

- Colores desde `useTheme()`/tokens, no hex sueltos.
- Tooltip con valor completo en COP y fecha.
- Leyenda con series; en móvil, leyenda compacta.
- Altura fija para evitar CLS.
- Si el bundle crece demasiado, cargar los gráficos con `next/dynamic` y
  skeleton; no bloquear los KPIs.
- Los gráficos deben tener un resumen textual o tabla alternativa para
  accesibilidad.

### 6.8 Formato y localización

- Moneda: COP con `Intl.NumberFormat(locale, { style: 'currency', currency: 'COP' })`.
- KPI grandes: notación compacta (`$12,4 M`) con tooltip/aria-label del valor
  completo; tablas con valor completo.
- Kg: hasta 3 decimales, sin ceros innecesarios.
- Paquetes: entero.
- Porcentajes: 1 decimal para variaciones; hasta 2 para avances.
- Fechas: `Intl.DateTimeFormat(locale, { dateStyle: 'medium' })`; el período se
  muestra como rango.
- “Sin cliente” es una etiqueta i18n, no un nombre inventado.

---

## 7. Reglas de datos, exclusiones y fórmulas

### 7.1 Reglas transversales

1. Período inclusivo `[desde, hasta]`, consultado como
   `[desde 00:00, hasta + 1 día 00:00)`.
2. Ventas válidas: `Estado = Registrada`. Canceladas y anuladas se excluyen.
3. Compras válidas: ambos estados (`Registrada`, `SecadoCompletado`) porque la
   compra es un hecho inmutable.
4. Lotes válidos para stock: `Estado != Eliminado`.
5. Stock con cantidad 0 no genera alerta de vencimiento, pero sí cuenta en
   “agotados”.
6. Los importes se calculan en `decimal`; no se usa `double`.
7. Los top lists tienen desempate estable por nombre/código.
8. Los días sin datos se rellenan con 0 solo en la serie; no se inventan ventas.
9. Si el período anterior no tiene base, `VariacionPorcentaje = null`.
10. No se muestran métricas sin fuente: margen, utilidad, valor de inventario,
    kg producidos, eficiencia, stock mínimo.

### 7.2 Fórmulas clave

```text
Facturado            = Σ Venta.Total (Estado = Registrada, FechaVenta ∈ período)
N.º ventas           = Count(Venta) (mismas condiciones)
Ticket promedio      = Facturado / N.º ventas
Cobros del período   = Σ PagoVenta.Monto (FechaPago ∈ período)
Cartera              = Σ max(0, Venta.Total − Σ Pagos) (Estado = Registrada, saldo > 0)
Cartera > 30 días    = Σ max(0, Venta.Total − Σ Pagos) (FechaVenta < hoy − 30 días)
Avance de cobro      = Σ MontoPagado de ventas del período / Facturado
Total comprado       = Σ CompraCafe.TotalPagar (FechaCompra ∈ período)
Kg comprados         = Σ CompraCafe.PesoInicialKg (FechaCompra ∈ período)
Precio promedio/kg   = Total comprado / Kg comprados
Stock paquetes       = Σ LoteCafeExistencia.CantidadPaquetes (lote ≠ Eliminado)
Stock kg             = Σ (CantidadPaquetes × PesoUnitarioGramos / 1000)
Lotes por vencer     = Lotes (Estado ≠ Eliminado, stock > 0) con
                       hoy ≤ FechaVencimiento ≤ hoy + 30 días
Lotes vencidos       = Lotes (Estado ≠ Eliminado, stock > 0) con FechaVencimiento < hoy
Secado pendiente     = Compras (RequiereSecadoAplicado, Estado = Registrada)
Secado completado %  = Compras SecadoCompletado / (SecadoCompletado + Registradas que requieren secado)
```

### 7.3 Casos borde

| Caso | Decisión |
| --- | --- |
| Período sin ventas | KPI en 0, serie en 0, gráfico con estado vacío |
| Período anterior en 0 | Variación `null`; texto “Sin comparación” |
| Venta sin cliente | Grupo “Sin cliente” en top clientes |
| Cliente inactivo con ventas históricas | Se muestra en top por nombre; no se elimina del histórico |
| Lote eliminado | Se excluye de stock, conteos y vencimientos |
| Lote agotado con fecha vencida | No genera alerta de vencimiento (stock 0); sí cuenta en agotados |
| Compra sin secado | No entra en el denominador de secado |
| Pago posterior al período | No suma en “Cobros del período”; sí en “Cobrado acumulado” de la venta |
| Catálogo inactivo/eliminado con existencias | El stock se muestra; el nombre se conserva |
| Día sin datos dentro del período | Punto 0 en la serie |
| Fecha de vencimiento nula | No entra en vencimientos |
| Venta cancelada/anulada | Excluida de todos los agregados comerciales |
| Período inválido | 400, sin consultar la base |

---

## 8. Estrategia de pruebas

### 8.1 Backend

- **Período:** 7d, 30d, 90d, mes; comparativo correcto; código inválido; límites
  de mes y año bisiesto.
- **Ventas:** ventas registradas incluidas; canceladas/anuladas excluidas;
  facturado, ticket, cobros, cartera, tramo > 30 días; top clientes/productos;
  ventas sin cliente; serie con días en 0; comparativo con y sin base.
- **Compras:** ambos estados incluidos; kg y total; precio promedio; top
  caficultores; secado pendiente/completado; compras sin secado fuera del
  denominador.
- **Inventario:** exclusión de lotes eliminados; suma de paquetes/kg; conteos por
  estado; existencias por presentación/tipo; vencidos/por vencer con stock 0 y
  stock > 0; lotes por fecha de producción.
- **Movimientos:** tipos y kg; permisos; lista reciente.
- **Clientes:** activos, nuevos y con ventas; cliente sin ventas.
- **API:** 401 sin sesión, 403 sin permiso, 200 con permiso, 400 período
  inválido, JSON camelCase, listas vacías en base vacía.
- **SQL:** si el entorno de integración está disponible, verificar que las
  consultas agregadas se traducen y no hay N+1.

Herramientas: xUnit, `ProyectoCafeApiFactory` para integración InMemory y
`ProyectoCafeSqlIntegrationFactory` para SQL opcional.

### 8.2 Frontend

- Pruebas puras (`node:test` + `tsx`) para:
  - etiquetas de período y rango;
  - formato COP/compacto, kg, porcentajes y variaciones;
  - composición y orden de alertas;
  - mapeo de series a datasets de gráficos;
  - selección de secciones según permisos (función pura).
- Actualizar `Portal/src/tests/dashboard.test.ts`: ya no debe afirmar que la
  página es `null`; debe verificar que el Dashboard está implementado y que la
  ruta sigue siendo la entrada autenticada.
- No se agrega React Testing Library si no existe; las pruebas de componentes se
  cubren con type-check/build y QA visual. Si se decide agregarla, hacerlo en una
  fase separada.

### 8.3 QA visual y manual

- 320, 768 y 1440 px; claro y oscuro.
- Sin overflow horizontal.
- Contraste AA en textos, chips, botones y gráficos.
- Navegación por teclado y foco visible.
- Estados: cargando, vacío, error parcial, sin permisos, sin comparación.
- Verificar que no haya cifras de ejemplo: base vacía debe mostrar 0/estados
  vacíos, no datos demo.
- Capturas en `DOCS/MARCA/capturas/dashboard/`.

---

## 9. Fases de implementación

| Fase | Alcance | Depende de | Entregable |
| --- | --- | --- | --- |
| 1 | Contrato de período + endpoint de Ventas + pruebas | — | `GET /api/v1/dashboard/ventas` probado |
| 2 | Endpoints de Compras, Inventario, Movimientos y Clientes + pruebas | Fase 1 | API completa del Dashboard |
| 3 | Capa de datos frontend + shell + KPIs + estados + i18n | Fases 1–2 | Dashboard mínimo usable con datos reales |
| 4 | Gráfico de tendencia + visualizaciones de Ventas | Fase 3 | Sección comercial visual |
| 5 | Compras, Inventario, Clientes, alertas y tablas | Fase 4 | Dashboard completo del MVP |
| 6 | QA, accesibilidad, documentación, capturas y cierre | Fase 5 | MVP validado y documentado |

Los prompts completos, con contexto, archivos, criterios de aceptación y pruebas,
están en [`DOCS/PROMPTS-DASHBOARD.md`](PROMPTS-DASHBOARD.md).

**Estado de las fases:** las seis fases están implementadas. La fase 6 cerró el
MVP con QA funcional, visual y de datos, documentación y capturas en
`DOCS/MARCA/capturas/dashboard/`. Las decisiones y los límites de las secciones
2.6, 7 y 11 se mantienen vigentes.

---

## 10. Riesgos y mitigaciones

| Riesgo | Mitigación |
| --- | --- |
| Consultas lentas con muchos datos | Agregaciones en SQL, `AsNoTracking`, listas limitadas, índices solo si se miden |
| Desfase de zona horaria | Período calculado en el servidor con códigos (`7d`, `30d`, etc.) |
| Permisos mal aplicados | Políticas por endpoint + guardas de UI + pruebas 401/403 |
| Métricas engañosas | Fórmulas documentadas, exclusiones explícitas, tooltips |
| Datos vacíos interpretados como error | Estados vacíos claros y valores 0 reales |
| Dependencia de gráficos incompatible | Versión verificada; si falla, gráficos SVG propios como plan B |
| Alcance excesivo en una sesión | Seis fases con alcance y pruebas cerradas |
| Prueba existente del placeholder | Se actualiza en la fase 3 y se cierra en la fase 6 |
| “Producción” inexistente | Se etiqueta como lotes registrados/ingresos, no como producción real |

---

## 11. Decisiones abiertas

1. **Gráficos:** se recomienda MUI X Charts. Alternativa: SVG propio para evitar
   la dependencia. Decidir antes de la fase 4.
2. **Rango personalizado:** el MVP usa presets. Si se necesita, se agrega
   `desde`/`hasta` con granularidad semanal/mensual.
3. **Tarjeta de Administración:** fuera del MVP. Se puede agregar después con
   usuarios activos/pendientes y roles, usando los endpoints existentes.
4. **Módulo de Producción:** fuera del alcance. Si el negocio necesita kg
   producidos, rendimiento o merma, primero debe existir un módulo de producción
   con sus entidades y reglas.
5. **Exportación:** no incluida. Si se requiere PDF/Excel, hacerlo en una fase
   posterior con un contrato propio.

---

## 12. Referencias

- `README.md`
- `DOCS/MANUAL_USUARIO_SISTEMA.md`
- `DOCS/PORTAL_VISUAL_GUIDE.md`
- `Portal/src/brand/tokens.ts`
- `Portal/src/app/dashboard/page.tsx`
- `Portal/src/app/dashboard/layout.tsx`
- `Portal/src/lib/navigation.ts`
- `Portal/src/lib/api/client.ts`
- `Portal/src/lib/auth/AuthProvider.tsx`
- `Portal/src/components/ventas/ventas-historial-panel.tsx`
- `Portal/src/components/compras/`
- `Portal/src/components/inventario/`
- `Portal/src/tests/dashboard.test.ts`
- `server/api/ProyectoCafe.API/Endpoints/VentasEndpoints.cs`
- `server/api/ProyectoCafe.API/Endpoints/ComprasCafeEndpoints.cs`
- `server/api/ProyectoCafe.API/Endpoints/InventarioCafeEndpoints.cs`
- `server/api/ProyectoCafe.API/Auth/Permissions.cs`
- `server/api/ProyectoCafe.Application/DTOs/Ventas/VentasDtos.cs`
- `server/api/ProyectoCafe.Application/DTOs/Compras/ComprasCafeDtos.cs`
- `server/api/ProyectoCafe.Application/DTOs/Inventario/InventarioCafeDtos.cs`
- `server/api/ProyectoCafe.Infrastructure/Data/ProyectoCafeDbContext.cs`
- `server/api/ProyectoCafe.Infrastructure/Repositories/`
- `server/api/ProyectoCafe.Tests/Infrastructure/ProyectoCafeApiFactory.cs`
