# Prompts de implementación — Dashboard principal de Grieta

> **Uso:** ejecutar las fases en orden, una sesión de IA por fase.
> **Documento de referencia obligatorio:**
> [`DOCS/DASHBOARD-PROPUESTA.md`](DASHBOARD-PROPUESTA.md).
>
> Cada prompt está pensado para iniciar una sesión limpia. Copia el prompt
> completo de la fase y adjunta o indica el documento de propuesta. No ejecutes
> dos fases en la misma sesión salvo que el equipo lo decida explícitamente.
>
> **Regla que aplica a todas las fases:** no se permiten datos ficticios,
> valores de demostración, arrays de ejemplo ni fallbacks con cifras inventadas.
> Todo dato visible debe provenir de la API y, en última instancia, de las tablas
> reales del sistema. Si no hay datos, se muestra un estado vacío o un cero real.

## Cómo copiar los prompts

Cada fase está dentro de un **bloque de código independiente**. Usa el botón de
copiar del bloque y pega el contenido completo en una sesión nueva de IA. No
copies los títulos, notas o separadores que están fuera de los bloques.

| Fase | Prompt | Depende de |
| --- | --- | --- |
| 1 | [Backend: Ventas](#fase-1--backend-contrato-de-período-y-resumen-de-ventas) | — |
| 2 | [Backend: Compras, Inventario y Clientes](#fase-2--backend-compras-inventario-movimientos-y-clientes) | Fase 1 |
| 3 | [Frontend: shell y KPIs](#fase-3--frontend-capa-de-datos-shell-del-dashboard-y-kpis) | Fases 1–2 |
| 4 | [Frontend: Ventas y tendencia](#fase-4--frontend-gráfico-de-tendencia-y-visualizaciones-de-ventas) | Fase 3 |
| 5 | [Frontend: Compras, Inventario y alertas](#fase-5--frontend-compras-inventario-clientes-alertas-y-tablas) | Fase 4 |
| 6 | [QA y cierre](#fase-6--qa-accesibilidad-documentación-y-cierre) | Fase 5 |

La sección **Contexto base del proyecto** que aparece a continuación es una
referencia para mantenimiento del documento. Cada prompt copiable ya incluye un
contexto compacto suficiente para ejecutarse de forma independiente.

---

## Contexto base del proyecto (referencia)

```text
Trabajas en C:\ProyectoCafe.

Arquitectura:
- Backend .NET 10 en server/api con capas Domain, Application, Infrastructure y API.
- Frontend Next.js 15 + React 19 + TypeScript + MUI 7 en Portal.
- La API se consume con cookies mediante Portal/src/lib/api/client.ts (apiFetch).
- La marca visible es Grieta; ProyectoCafe es solo el nombre técnico del repo.
- No se introducen colores fuera de Portal/src/brand/tokens.ts.
- Los endpoints no usan ProyectoCafeDbContext directamente: llaman servicios de
  Application, que usan interfaces implementadas en Infrastructure.
- Los permisos se declaran con Permissions.Policy(modulo, accion) y se reutilizan
  los permisos existentes de Ventas, Compras e Inventario.
- El Dashboard actual es un placeholder vacío. La propuesta funcional y de
  arquitectura está en DOCS/DASHBOARD-PROPUESTA.md.
- No se inventan métricas que el sistema no pueda calcular: no hay módulo de
  producción, contabilidad, costo por lote, margen ni stock mínimo configurado.
- Antes de cambiar código, lee los archivos indicados en la fase y respeta los
  patrones existentes de servicios, repositorios, DTOs, endpoints, componentes
  MUI, i18n y pruebas.
```

---

## Fase 1 — Backend: contrato de período y resumen de Ventas

> **Prompt copiable:** copia todo el bloque de código. Incluye contexto, alcance, criterios de aceptación y pruebas.

````markdown
# PROMPT — FASE 1: Backend: contrato de período y resumen de Ventas

Trabajas en `C:\ProyectoCafe`. Backend .NET 10 por capas (Domain, Application, Infrastructure, API) y Portal Next.js 15 + React 19 + MUI 7. La API se consume con cookies mediante `apiFetch`; la marca visible es Grieta. Lee `DOCS/DASHBOARD-PROPUESTA.md`. No uses datos ficticios, valores de demostración ni fallbacks con cifras inventadas. Esta sesión implementa solo esta fase.

### Objetivo

Crear la base del Dashboard en el backend y entregar el endpoint de resumen de
Ventas, con contrato de período reutilizable, permisos, agregaciones reales y
pruebas. Esta fase **no** toca el frontend.

### Contexto específico

- El Dashboard debe reutilizar `Ventas.Ventas` / `Ver`; no crear un permiso
  `Dashboard.Ver`.
- El período se envía como código `7d`, `30d`, `90d` o `mes`; el servidor calcula
  las fechas y el comparativo. No se aceptan fechas calculadas por el navegador
  en esta fase.
- Las ventas canceladas y anuladas se excluyen de todos los indicadores.
- La cartera es una foto actual; los cobros del período usan `FechaPago`.
- No se debe cargar la lista completa de ventas para agregar en memoria si se
  puede proyectar en SQL.

### Archivos a revisar antes de implementar

```text
server/api/ProyectoCafe.API/Endpoints/VentasEndpoints.cs
server/api/ProyectoCafe.API/Auth/Permissions.cs
server/api/ProyectoCafe.API/Extensions/WebApplicationExtensions.cs
server/api/ProyectoCafe.Application/DTOs/Ventas/VentasDtos.cs
server/api/ProyectoCafe.Application/Services/VentaService.cs
server/api/ProyectoCafe.Application/Services/PagoVentaService.cs
server/api/ProyectoCafe.Application/Abstractions/Persistence/IVentaRepository.cs
server/api/ProyectoCafe.Infrastructure/Repositories/VentaRepository.cs
server/api/ProyectoCafe.Infrastructure/Data/ProyectoCafeDbContext.cs
server/api/ProyectoCafe.Application/Extensions/ServiceCollectionExtensions.cs
server/api/ProyectoCafe.Infrastructure/Extensions/ServiceCollectionExtensions.cs
server/api/ProyectoCafe.Tests/VentasEndpointTests.cs
server/api/ProyectoCafe.Tests/Infrastructure/ProyectoCafeApiFactory.cs
DOCS/DASHBOARD-PROPUESTA.md (secciones 4.4, 4.5, 6 y 7)
```

### Archivos a crear

```text
server/api/ProyectoCafe.Application/DTOs/Dashboard/DashboardDtos.cs
server/api/ProyectoCafe.Application/Abstractions/Persistence/IDashboardRepository.cs
server/api/ProyectoCafe.Application/Services/DashboardService.cs
server/api/ProyectoCafe.Infrastructure/Repositories/DashboardRepository.cs
server/api/ProyectoCafe.API/Endpoints/DashboardEndpoints.cs
server/api/ProyectoCafe.Tests/DashboardPeriodoTests.cs
server/api/ProyectoCafe.Tests/DashboardVentasEndpointTests.cs
```

### Archivos a modificar

```text
server/api/ProyectoCafe.Application/Extensions/ServiceCollectionExtensions.cs
server/api/ProyectoCafe.Infrastructure/Extensions/ServiceCollectionExtensions.cs
server/api/ProyectoCafe.API/Extensions/WebApplicationExtensions.cs
```

### Qué desarrollar

1. **Contrato de período**
   - Enum/códigos `7d`, `30d`, `90d`, `mes`; por defecto `30d`.
   - Cálculo con `TimeProvider`:
     - `7d`: hoy − 6 días hasta hoy.
     - `30d`: hoy − 29 días hasta hoy.
     - `90d`: hoy − 89 días hasta hoy.
     - `mes`: primer día del mes actual hasta hoy.
   - Comparativo: ventana de igual cantidad de días inmediatamente anterior.
   - `DashboardPeriodoDto` con `codigo`, `desde`, `hasta`,
     `comparativoDesde`, `comparativoHasta` (fechas `DateOnly` serializadas como
     `yyyy-MM-dd`).
   - Código inválido: `400 ValidationProblem` con un error asociado a `periodo`.
   - Límites de consulta: `[desde 00:00, hasta + 1 día 00:00)`.

2. **DTOs de Ventas**
   - `MetricaComparadaDto` con `Actual`, `Anterior`, `VariacionPorcentaje`
     nullable.
   - `VentasDashboardDto` con:
     - `Periodo`
     - `MontoVendido`, `CantidadVentas`, `TicketPromedio`
     - `CobrosPeriodo`, `CobradoAcumuladoPeriodo`,
       `PorcentajeCobradoPeriodo`
     - `Cartera` (`Monto`, `VentasConSaldo`, `MontoMayor30Dias`,
       `VentasMayor30Dias`)
     - `VentasPorEstadoPago` (estado, cantidad, monto)
     - `Entregas` (`Abiertas`, `PorEstado`)
     - `Serie` (fecha, monto, cantidad)
     - `TopClientes` (clienteId nullable, nombre, ventas, total)
     - `TopProductos` (presentacion, tipoCafe, paquetes, total)
     - `VentasRecientes` (ventaId, numero, fecha, cliente, total,
       estadoPago, estadoEntrega)
     - `ClientesConVentas`

3. **Repositorio de Dashboard**
   - Interfaz `IDashboardRepository` en
     `Application/Abstractions/Persistence`.
   - Implementación EF Core con `AsNoTracking()` y proyecciones.
   - Método de Ventas que devuelva las filas necesarias para el servicio.
   - No cargar `Venta` completa con `Include`; usar agregaciones y proyecciones.
   - Para estado de pago, calcular con la suma de pagos por venta; respetar la
     regla: sin pagos = Pendiente, 0 < pagado < total = Abono, pagado ≥ total =
     Pagada.
   - Rellenar días sin datos con 0 en el servicio, no en SQL.

4. **Servicio de Dashboard**
   - `DashboardService` recibe `IDashboardRepository` y `TimeProvider`.
   - Calcula comparativos: `(actual − anterior) / anterior × 100` solo si
     `anterior > 0`; en otro caso `null`.
   - Redondea importes a 2 decimales y porcentajes a 2 decimales con
     `MidpointRounding.AwayFromZero`, siguiendo el estilo del backend.
   - No calcula margen, utilidad, producción ni valor de inventario.

5. **Endpoint**
   - `GET /api/v1/dashboard/ventas?periodo=30d`.
   - Política: `Ventas.Ventas` / `Ver`.
   - Registro en `MapDashboardEndpoints` y en `MapApiEndpoints`.
   - Errores de validación con `Results.ValidationProblem`.
   - No usar `ProyectoCafeDbContext` en el endpoint.

### Reglas de negocio obligatorias

- Solo ventas `Estado = Registrada` en facturado, ticket, top lists, serie,
  estados de pago y entregas.
- Canceladas y anuladas fuera de todos los agregados.
- `CobrosPeriodo` = pagos con `FechaPago` en el período, aunque la venta sea de
  otro período.
- `Cartera` = saldo de ventas registradas con saldo > 0, a la fecha actual.
- `Cartera > 30 días` = ventas registradas con saldo > 0 y
  `FechaVenta < hoy − 30 días`.
- `CobradoAcumuladoPeriodo` = suma de pagos de las ventas del período (hasta
  hoy); `PorcentajeCobradoPeriodo` = acumulado / facturado, 0 si facturado = 0.
- Top clientes incluye “Sin cliente” para ventas sin `ClienteId`.
- Top productos agrupa por presentación + tipo de café y suma paquetes/subtotal.
- Ventas recientes: máximo 8, orden descendente por fecha y id.
- Si no hay datos, devolver ceros y listas vacías; nunca `null` en la raíz.

### Criterios de aceptación

- [ ] `GET /api/v1/dashboard/ventas` responde 200 con permiso y 403 sin permiso.
- [ ] Sin sesión responde 401.
- [ ] `periodo` inválido responde 400 con error de validación.
- [ ] Los períodos `7d`, `30d`, `90d` y `mes` calculan bien desde/hasta y el
      comparativo.
- [ ] Ventas canceladas/anuladas no afectan ningún agregado.
- [ ] Cartera, cobros y avance de cobro respetan las fórmulas documentadas.
- [ ] Top clientes/productos y ventas recientes son deterministas y limitados.
- [ ] Base vacía devuelve 0 y listas vacías, no datos de ejemplo.
- [ ] No se agregó un permiso nuevo.
- [ ] No se modificó el comportamiento de los endpoints existentes.
- [ ] `dotnet build` y `dotnet test` pasan.

### Pruebas mínimas

Crear pruebas de período:
- 7d, 30d, 90d, mes.
- Comparativo correcto, incluyendo cambio de mes y año bisiesto.
- Código inválido.
- Límites inclusivos.

Crear pruebas de endpoint/servicio:
- Base vacía.
- Ventas registradas + cancelada + anulada: solo cuenta la registrada.
- Dos ventas con pagos parciales/totales: facturado, cobros, cartera y estados.
- Pago de una venta de otro período: afecta cobros del período, no el facturado.
- Venta sin cliente: aparece como “Sin cliente” en top clientes.
- Variación con período anterior > 0 y con anterior = 0 (`null`).
- Permisos 401/403 y período 400.

Comandos:

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release
```

### Entregable de la sesión

Resumen de archivos creados/modificados, contrato JSON real del endpoint
(ejemplo con datos de prueba o base vacía), comandos ejecutados y resultado de
las pruebas. No implementes frontend ni las fases 2–6.

````

---

## Fase 2 — Backend: Compras, Inventario, Movimientos y Clientes

> **Prompt copiable:** copia todo el bloque de código. Incluye contexto, alcance, criterios de aceptación y pruebas.

````markdown
# PROMPT — FASE 2: Backend: Compras, Inventario, Movimientos y Clientes

Trabajas en `C:\ProyectoCafe`. Backend .NET 10 por capas (Domain, Application, Infrastructure, API) y Portal Next.js 15 + React 19 + MUI 7. La API se consume con cookies mediante `apiFetch`; la marca visible es Grieta. Lee `DOCS/DASHBOARD-PROPUESTA.md` y asume que la Fase 1 (contrato de período y endpoint de Ventas) ya está implementada y probada. No uses datos ficticios, valores de demostración ni fallbacks con cifras inventadas. Esta sesión implementa solo esta fase.

### Objetivo

Completar la API del Dashboard con los resúmenes de Compras, Inventario,
Movimientos y Clientes, reutilizando el contrato de período y la arquitectura de
la fase 1. Esta fase **no** toca el frontend.

### Contexto específico

- Compras es inmutable; se incluyen ambos estados (`Registrada` y
  `SecadoCompletado`).
- Las compras **no** crean inventario de café verde. No sumar compras al stock de
  café terminado.
- Inventario es una foto actual; los movimientos y los lotes por fecha de
  producción son del período.
- No hay “kg producidos”: solo lotes registrados por `FechaProduccion` e
  ingresos a inventario por movimientos.
- Inventario requiere `Inventario.Lotes` + `Inventario.Existencias`; movimientos
  requiere además `Inventario.Movimientos`.
- Clientes requiere `Ventas.Clientes`; el top de clientes sigue en el endpoint de
  Ventas.

### Archivos a revisar antes de implementar

```text
server/api/ProyectoCafe.API/Endpoints/ComprasCafeEndpoints.cs
server/api/ProyectoCafe.API/Endpoints/InventarioCafeEndpoints.cs
server/api/ProyectoCafe.API/Auth/Permissions.cs
server/api/ProyectoCafe.Application/DTOs/Compras/ComprasCafeDtos.cs
server/api/ProyectoCafe.Application/DTOs/Inventario/InventarioCafeDtos.cs
server/api/ProyectoCafe.Application/Services/CompraCafeService.cs
server/api/ProyectoCafe.Application/Services/LoteCafeService.cs
server/api/ProyectoCafe.Application/Abstractions/Persistence/ICompraCafeRepository.cs
server/api/ProyectoCafe.Application/Abstractions/Persistence/ILoteCafeRepository.cs
server/api/ProyectoCafe.Infrastructure/Repositories/CompraCafeRepository.cs
server/api/ProyectoCafe.Infrastructure/Repositories/LoteCafeRepository.cs
server/api/ProyectoCafe.Infrastructure/Data/ProyectoCafeDbContext.cs
server/api/ProyectoCafe.Tests/ComprasCafeEndpointTests.cs
server/api/ProyectoCafe.Tests/InventarioCafeEndpointTests.cs
DOCS/DASHBOARD-PROPUESTA.md (secciones 4.6 a 4.9, 6 y 7)
```

### Archivos a modificar/crear

Extender los creados en la fase 1:

```text
server/api/ProyectoCafe.Application/DTOs/Dashboard/DashboardDtos.cs
server/api/ProyectoCafe.Application/Abstractions/Persistence/IDashboardRepository.cs
server/api/ProyectoCafe.Application/Services/DashboardService.cs
server/api/ProyectoCafe.Infrastructure/Repositories/DashboardRepository.cs
server/api/ProyectoCafe.API/Endpoints/DashboardEndpoints.cs
server/api/ProyectoCafe.Tests/DashboardComprasEndpointTests.cs
server/api/ProyectoCafe.Tests/DashboardInventarioEndpointTests.cs
server/api/ProyectoCafe.Tests/DashboardClientesEndpointTests.cs
```

### Qué desarrollar

1. **Compras**
   - `GET /api/v1/dashboard/compras?periodo=30d`.
   - Política: `Compras.Compras` / `Ver`.
   - DTO:
     - `Periodo`
     - `TotalComprado`, `CantidadCompras`, `KgComprados` como
       `MetricaComparadaDto`.
     - `PrecioPromedioKg` = total / kg (0 si kg = 0).
     - `ComprasPorTipo` (tipo, compras, kg, total).
     - `TopCaficultores` (caficultorId, nombre, compras, kg, total).
     - `Secado` (`Pendientes`, `KgPendientes`, `Completadas`,
       `PorcentajeCompletado`, `Items`).
     - `Serie` (fecha, total, kg, compras).
     - `ComprasRecientes` (compraId, numero, fecha, caficultor, kg, total,
       estado).
     - `CaficultoresConComprasPeriodo` (caficultores distintos con al menos una
       compra en el período).
   - Usar las columnas `*Aplicado` de `CompraCafe` para nombres históricos.
   - Secado pendiente: compras con `RequiereSecadoAplicado` y
     `Estado = Registrada`, sin límite de período (es una alerta operativa
     actual). La lista puede ser de hasta 5, ordenada por fecha ascendente.
   - Progreso de secado: completadas / (completadas + pendientes) entre las
     compras que requieren secado; si el denominador es 0, porcentaje 0 y no se
     muestra la barra.

2. **Inventario**
   - `GET /api/v1/dashboard/inventario?periodo=30d`.
   - Políticas: `Inventario.Lotes` / `Ver` **y**
     `Inventario.Existencias` / `Ver` (ambas).
   - DTO:
     - `Periodo`
     - `TotalPaquetes`, `TotalPesoNetoKg`
     - `LotesActivos`, `LotesAgotados`, `LotesBloqueados`,
       `LotesBloqueadosConStock`
     - `ExistenciasPorPresentacion` (presentacion, paquetes, kg)
     - `ExistenciasPorTipoCafe` (tipoCafe, paquetes, kg)
     - `LotesPorVencer` y `LotesVencidos` con loteId, codigo,
       fechaProduccion, fechaVencimiento, dias, paquetes, kg, estado
     - `LotesProducidosPeriodo` (conteo)
     - `SerieLotesProducidos` (fecha, lotes)
     - `LotesRecientes` (loteId, codigo, fechaProduccion, fechaVencimiento,
       estado, paquetes, kg)
   - Excluir lotes `Eliminado` de stock y conteos.
   - Stock kg = `Σ CantidadPaquetes × PesoUnitarioGramos / 1000`; usar la misma
     fórmula de la columna calculada.
   - Vencidos: `FechaVencimiento < hoy`, stock > 0. Por vencer: entre hoy y
     hoy + 30 días inclusive, stock > 0. No alertar lotes con stock 0.
   - Lotes por producción: `FechaProduccion` en el período; no llamarlo “kg
     producidos”.

3. **Movimientos**
   - `GET /api/v1/dashboard/inventario/movimientos?periodo=30d`.
   - Políticas: `Inventario.Movimientos` / `Ver` **y**
     `Inventario.Lotes` / `Ver`.
   - DTO:
     - `Periodo`
     - `IngresosKg`, `SalidasKg`, `AjustesPositivosKg`,
       `AjustesNegativosKg`
     - `MovimientosPorTipo` (tipo, cantidad, kg)
     - `MovimientosRecientes` (fecha, lote, presentacion, tipoCafe,
       tipoMovimiento, paquetes, kg, referencia)
   - Los kg de cada tipo se suman en valor absoluto; el tipo ya indica el signo
     operativo.
   - Lista reciente máximo 8.

4. **Clientes**
   - `GET /api/v1/dashboard/clientes?periodo=30d`.
   - Política: `Ventas.Clientes` / `Ver`.
   - DTO: `Periodo`, `Activos`, `NuevosPeriodo`.
   - `Activos`: `Estado = Activo`.
   - `NuevosPeriodo`: `CreadoEn` en el período.
   - No devolver montos ni datos de ventas en este endpoint. El conteo de
     clientes con ventas y el top de clientes viven en el endpoint de Ventas.

5. **Registro**
   - Registrar los nuevos métodos en `IDashboardRepository`,
     `DashboardService`, `DashboardRepository` y `DashboardEndpoints`.
   - No duplicar la lógica de período; reutilizar la fase 1.

### Criterios de aceptación

- [ ] Los cuatro endpoints responden 200 con sus permisos y 403 sin ellos.
- [ ] Inventario exige **ambos** permisos de Lotes y Existencias.
- [ ] Movimientos exige Movimientos + Lotes.
- [ ] Compras incluye ambos estados y respeta los valores aplicados.
- [ ] Secado pendiente solo incluye compras que requieren secado y están
      registradas.
- [ ] Inventario excluye lotes eliminados y calcula paquetes/kg correctamente.
- [ ] Lotes vencidos/por vencer solo incluyen stock > 0 y respetan el límite de
      30 días.
- [ ] Lotes por producción usa `FechaProduccion`, no `CreadoEn`.
- [ ] Movimientos agrupa por tipo y devuelve lista reciente limitada.
- [ ] Clientes no expone montos de ventas.
- [ ] Base vacía devuelve ceros/listas vacías.
- [ ] No se agregó un permiso nuevo ni se alteró el esquema sin necesidad.
- [ ] `dotnet build` y `dotnet test` pasan.

### Pruebas mínimas

- Compras:
  - registrada + secado completado cuentan en total;
  - compra que requiere secado y sigue registrada aparece como pendiente;
  - compra que no requiere secado no entra al denominador;
  - kg/total/precio promedio;
  - top caficultores y por tipo;
  - comparativo.
- Inventario:
  - dos lotes, uno eliminado: excluido;
  - existencias con paquetes/gramajes distintos: kg correctos;
  - lote con vencimiento hoy, +30, +31 y ayer; solo los correctos entran;
  - lote vencido con stock 0 no alerta;
  - estados activo/agotado/bloqueado;
  - lotes por `FechaProduccion` vs. `CreadoEn`.
- Movimientos:
  - ingreso, salida y ajustes; kg por tipo; permisos.
- Clientes:
  - activos y nuevos; cliente sin ventas; permisos; el endpoint no expone
    montos ni datos de ventas.
- API:
  - 401/403, período inválido, JSON camelCase y listas vacías.

Comandos:

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release
```

### Entregable de la sesión

Resumen de endpoints nuevos, ejemplo de respuesta de cada uno, pruebas
ejecutadas y resultados. No implementes frontend ni las fases 3–6.

````

---

## Fase 3 — Frontend: capa de datos, shell del Dashboard y KPIs

> **Prompt copiable:** copia todo el bloque de código. Incluye contexto, alcance, criterios de aceptación y pruebas.

````markdown
# PROMPT — FASE 3: Frontend: capa de datos, shell del Dashboard y KPIs

Trabajas en `C:\ProyectoCafe`. Portal Next.js 15 + React 19 + MUI 7; la API está en .NET 10 y se consume con cookies mediante `apiFetch`. La marca visible es Grieta. Lee `DOCS/DASHBOARD-PROPUESTA.md` y asume que las Fases 1 y 2 (endpoints del Dashboard) ya están implementadas y probadas. No uses datos ficticios, valores de demostración ni fallbacks con cifras inventadas. Esta sesión implementa solo esta fase.

### Objetivo

Reemplazar el placeholder de `/dashboard` por un Dashboard mínimo usable, con
datos reales, selector de período, carga en paralelo, estados de error/vacío y
tarjetas KPI. Esta fase **no** implementa todavía los gráficos ni las tablas de
detalle.

### Contexto específico

- La API de las fases 1 y 2 ya debe estar disponible.
- El layout `Portal/src/app/dashboard/layout.tsx` ya exige sesión.
- `Portal/src/tests/dashboard.test.ts` afirma que la página devuelve `null`; hay
  que actualizarlo.
- No se agrega todavía la librería de gráficos.
- El frontend no recalcula métricas de negocio; solo formatea y presenta los DTOs.

### Archivos a revisar antes de implementar

```text
Portal/src/app/dashboard/page.tsx
Portal/src/app/dashboard/layout.tsx
Portal/src/lib/api/client.ts
Portal/src/lib/auth/AuthProvider.tsx
Portal/src/lib/navigation.ts
Portal/src/lib/routes.ts
Portal/src/hooks/useTranslations.ts
Portal/src/providers/i18n-provider.tsx
Portal/src/components/layout/main-layout.tsx
Portal/src/components/ventas/ventas-historial-panel.tsx
Portal/src/components/compras/caficultores-panel.tsx
Portal/src/components/inventario/catalogo-cafe-panel.tsx
Portal/src/theme/BerryThemeProvider.tsx
Portal/src/theme/berry/palette.ts
Portal/src/brand/tokens.ts
Portal/messages/es.json
Portal/messages/en.json
Portal/messages/pt.json
Portal/messages/fr.json
Portal/src/tests/dashboard.test.ts
DOCS/DASHBOARD-PROPUESTA.md (secciones 4.1 a 4.5, 5 y 6.6)
```

### Archivos a crear

```text
Portal/src/lib/dashboard/types.ts
Portal/src/lib/dashboard/period.ts
Portal/src/lib/dashboard/format.ts
Portal/src/lib/dashboard/api.ts
Portal/src/hooks/useDashboardData.ts
Portal/src/components/dashboard/dashboard-view.tsx
Portal/src/components/dashboard/dashboard-header.tsx
Portal/src/components/dashboard/kpi-card.tsx
Portal/src/components/dashboard/section-card.tsx
Portal/src/components/dashboard/section-error.tsx
Portal/src/components/dashboard/empty-state.tsx
Portal/src/components/dashboard/dashboard-skeletons.tsx
Portal/src/tests/dashboard-format.test.ts
Portal/src/tests/dashboard-period.test.ts
```

### Archivos a modificar

```text
Portal/src/app/dashboard/page.tsx
Portal/messages/es.json
Portal/messages/en.json
Portal/messages/pt.json
Portal/messages/fr.json
Portal/src/tests/dashboard.test.ts
```

### Qué desarrollar

1. **Tipos**
   - `DashboardPeriod = '7d' | '30d' | '90d' | 'mes'`.
   - Tipos TypeScript que reflejen exactamente los DTOs de la API:
     `DashboardPeriodo`, `MetricaComparada`, `VentasDashboard`,
     `ComprasDashboard`, `InventarioDashboard`, `MovimientosDashboard`,
     `ClientesDashboard`.
   - No usar `any`; campos opcionales/nullable según el contrato.

2. **Capa API**
   - `fetchVentasDashboard(periodo, signal?)`.
   - `fetchComprasDashboard(periodo, signal?)`.
   - `fetchInventarioDashboard(periodo, signal?)`.
   - `fetchMovimientosDashboard(periodo, signal?)`.
   - `fetchClientesDashboard(periodo, signal?)`.
   - Usar `apiFetch` con `/api/v1/dashboard/...`; pasar `signal` para cancelar.
   - No crear URLs absolutas ni duplicar la lógica de `apiFetch`.

3. **Hook `useDashboardData(periodo)`**
   - Consultar solo secciones permitidas:
     - Ventas: `has('Ventas.Ventas', 'Ver')`.
     - Compras: `has('Compras.Compras', 'Ver')`.
     - Inventario: `has('Inventario.Lotes', 'Ver') && has('Inventario.Existencias', 'Ver')`.
     - Movimientos: inventario + `has('Inventario.Movimientos', 'Ver')`.
     - Clientes: `has('Ventas.Clientes', 'Ver')`.
   - Usar `Promise.allSettled` y mantener estado/error independiente por sección.
   - Abortar la consulta anterior al cambiar de período o desmontar.
   - Exponer `refresh()` y `lastUpdated`.
   - Si una sección falla con 403, tratarla como “sin permisos”, no como error
     genérico.

4. **Página y shell**
   - `Portal/src/app/dashboard/page.tsx` debe ser un Server Component delgado que
     renderice `<DashboardView />`.
   - `DashboardView` es Client Component (`'use client'`).
   - Header:
     - Título “Panel de control” (i18n).
     - Subtítulo con el rango de fechas devuelto por la API.
     - Selector de período: 7 días, 30 días, 90 días, Mes actual.
     - Botón Actualizar y hora de última actualización.
   - No mostrar botones de creación que no existan; los enlaces deben llevar al
     módulo correspondiente.
   - Grid responsive con `Box`/CSS grid o `Stack`; no introducir un sistema de
     layout nuevo.

5. **KPI cards**
   - Mostrar solo las tarjetas de módulos permitidos:
     - Ventas: monto, nº de ventas, variación, ticket promedio.
     - Cartera: monto, nº de ventas con saldo, monto > 30 días.
     - Compras: monto, kg, variación.
     - Inventario: kg, paquetes, lotes activos.
   - Formato:
     - COP completo en tablas; compacto en KPI.
     - Kg con hasta 3 decimales.
     - Variación con 1 decimal y texto “vs. período anterior”.
     - Si `variacionPorcentaje` es `null`: “Sin comparación”, no `0 %`.
   - Tooltip con la fórmula y exclusiones.
   - No usar colores de “bueno/malo” para compras o inventario.
   - Sin sparklines todavía.

6. **Estados**
   - Skeletons con altura estable.
   - Estado vacío por sección, con enlace al módulo si hay permiso.
   - Error por sección con botón Reintentar.
   - Si no hay ninguna sección permitida, mensaje claro y enlace a inicio o
     contacto administrativo.
   - No mostrar tarjetas con “—” como si fueran datos; usar 0 real o estado
     vacío.

7. **i18n**
   - Agregar namespace `dashboard` en los cuatro idiomas.
   - Incluir todas las claves usadas; no dejar textos hardcodeados.
   - Respetar el formato de claves existente (`namespace.key`).
   - Etiquetas mínimas: título, subtítulo, períodos, actualizar, última
     actualización, ventas, cartera, compras, inventario, ticket promedio,
     ventas con saldo, kg, paquetes, lotes activos, sin comparación, sin datos,
     error, reintentar, sin permisos, ver módulo.

8. **Pruebas**
   - Actualizar `dashboard.test.ts`: eliminar la expectativa de `null`; verificar
     que la página está implementada y que la ruta sigue siendo la entrada
     autenticada.
   - Agregar pruebas puras de:
     - etiquetas/rango de período;
     - formato COP, compacto, kg, porcentaje y variación;
     - selección de secciones según permisos (si se extrae a función pura).
   - No agregar React Testing Library en esta fase.

### Criterios de aceptación

- [ ] `/dashboard` ya no está vacío: muestra header, selector y KPIs reales.
- [ ] Los KPIs cambian al cambiar 7d/30d/90d/mes.
- [ ] El botón Actualizar vuelve a consultar y actualiza la hora.
- [ ] Solo se consultan y muestran secciones permitidas.
- [ ] Una sección con error no oculta las demás.
- [ ] Base vacía muestra 0/estados vacíos, nunca datos de ejemplo.
- [ ] No hay `null` en la página ni textos hardcodeados visibles.
- [ ] Los cuatro archivos de mensajes tienen el namespace `dashboard`.
- [ ] Funciona en 320, 768 y 1440 px sin overflow horizontal.
- [ ] Claro/oscuro usan tokens del tema.
- [ ] `npm run lint`, `npm run type-check`, `npm test` y `npm run build` pasan.

### Pruebas y comandos

```powershell
Set-Location C:\ProyectoCafe\Portal
npm run lint
npm run type-check
npm test
npm run build
```

Además, QA manual:
- Login con un usuario con todos los permisos.
- Login con un usuario solo de Compras: no debe ver KPIs de Ventas.
- Login con un usuario sin módulos: mensaje de cuenta sin módulos.
- Base vacía: verificar estados vacíos.

### Entregable de la sesión

Resumen de componentes/hook, captura o descripción del estado en 320/1440,
resultado de comandos y lista de claves i18n agregadas. No implementes los
gráficos ni las tablas de las fases 4–6.

````

---

## Fase 4 — Frontend: gráfico de tendencia y visualizaciones de Ventas

> **Prompt copiable:** copia todo el bloque de código. Incluye contexto, alcance, criterios de aceptación y pruebas.

````markdown
# PROMPT — FASE 4: Frontend: gráfico de tendencia y visualizaciones de Ventas

Trabajas en `C:\ProyectoCafe`. Portal Next.js 15 + React 19 + MUI 7; la API está en .NET 10 y se consume con cookies mediante `apiFetch`. La marca visible es Grieta. Lee `DOCS/DASHBOARD-PROPUESTA.md` y asume que la Fase 3 (shell, KPIs y capa de datos) ya está implementada y probada. No uses datos ficticios, valores de demostración ni fallbacks con cifras inventadas. Esta sesión implementa solo esta fase.

### Objetivo

Agregar la capa visual del Dashboard: gráfico de evolución de ventas/compras y
sección de Ventas con avance de cobro, estados de pago, top clientes, top
productos y ventas recientes. Todo con datos reales de la API.

### Contexto específico

- La fase 3 debe estar completa: página, hook, KPIs y estados.
- Instalar `@mui/x-charts@^9.18.1` y `@mui/system@^7.3.10`; verificar el
  `package-lock.json`.
- No usar librerías de gráficos adicionales si MUI X Charts cubre el caso.
- No mostrar utilidad, margen ni comparaciones que sugieran rentabilidad.
- Las ventas canceladas/anuladas ya vienen excluidas de la API.

### Archivos a revisar

```text
Portal/src/components/dashboard/
Portal/src/lib/dashboard/types.ts
Portal/src/lib/dashboard/api.ts
Portal/src/hooks/useDashboardData.ts
Portal/src/theme/berry/palette.ts
Portal/src/brand/tokens.ts
Portal/src/components/ventas/ventas-historial-panel.tsx
Portal/src/lib/ventas/ventas.ts
DOCS/DASHBOARD-PROPUESTA.md (secciones 4.5, 5, 6.6 y 6.7)
```

### Archivos a crear/modificar

```text
Portal/package.json
Portal/package-lock.json
Portal/src/components/dashboard/sales-trend-chart.tsx
Portal/src/components/dashboard/sales-summary-card.tsx
Portal/src/components/dashboard/top-clients-table.tsx
Portal/src/components/dashboard/top-products-chart.tsx
Portal/src/components/dashboard/recent-sales-table.tsx
Portal/src/components/dashboard/dashboard-view.tsx
Portal/src/lib/dashboard/chart-data.ts
Portal/src/tests/dashboard-chart-data.test.ts
Portal/messages/{es,en,pt,fr}.json
```

### Qué desarrollar

1. **Gráfico de tendencia**
   - Título “Evolución de ventas y compras”.
   - Dos series monetarias por día: ventas (Oliva) y compras (Ocre).
   - No usar eje dual: ambas están en COP. Aclarar en el tooltip que no es
     utilidad ni margen.
   - Datos de `VentasDashboard.Serie` y `ComprasDashboard.Serie`.
   - Si una sección no tiene permiso, mostrar solo la serie disponible.
   - Si no hay datos, estado vacío.
   - Tooltip con fecha y valor completo; leyenda; altura fija 280–320 px.
   - En móvil, leyenda compacta y sin solapamientos.

2. **Sección de Ventas**
   - Tarjeta de resumen:
     - Facturado, ticket promedio, cobros del período.
     - Barra de avance de cobro (`CobradoAcumuladoPeriodo / MontoVendido`).
     - Texto “Cobrado de ventas del período” para no confundir con caja.
   - Donut de estados de pago: Pendiente, Abono parcial, Pagada; colores
     warning/info/success.
   - Top clientes: tabla compacta con nombre, ventas, total y barra relativa;
     incluir “Sin cliente”.
   - Top productos: barras horizontales por presentación + tipo, paquetes y
     total.
   - Ventas recientes: tabla compacta con número, fecha, cliente, total, estado
     de pago y entrega; enlace “Ver historial” a `/dashboard/ventas`.
   - No abrir diálogos de detalle en el Dashboard; para eso está el módulo.

3. **Formato y accesibilidad**
   - Usar `formatCop`, `formatCopCompact`, `formatKg`, `formatDate` y
     `formatPercent` del namespace de dashboard.
   - Los gráficos tienen `aria-label` o resumen textual.
   - Tablas con `scope="col"`, scroll horizontal en móvil.
   - Colores desde `useTheme()`; no hex sueltos.
   - Modo oscuro: verificar contraste de series y tooltips.

4. **Pruebas puras**
   - Mapeo de series a datasets de MUI X Charts.
   - Relleno de días sin datos si el backend no lo hiciera; el frontend no debe
     inventar valores fuera de 0.
   - Cálculo de porcentaje de cobro solo con denominador > 0.
   - Orden de top lists (respetar el orden de la API; no reordenar por datos
     inventados).

### Criterios de aceptación

- [ ] El gráfico muestra ventas y compras reales del período.
- [ ] Si falta permiso de Compras, el gráfico sigue funcionando solo con ventas.
- [ ] El avance de cobro usa datos reales y no muestra barra si no hay
      facturación.
- [ ] Los estados de pago y top lists coinciden con la API.
- [ ] “Sin cliente” aparece cuando corresponde.
- [ ] No se muestra margen/utilidad.
- [ ] Tooltips, leyendas y tablas son legibles en claro/oscuro y 320/1440.
- [ ] Sin errores de consola ni warnings de hidratación.
- [ ] `npm run lint`, `npm run type-check`, `npm test` y `npm run build` pasan.

### Pruebas y comandos

```powershell
Set-Location C:\ProyectoCafe\Portal
npm install @mui/x-charts@^9.18.1 @mui/system@^7.3.10
npm run lint
npm run type-check
npm test
npm run build
```

QA manual:
- Período con datos y período vacío.
- Usuario con Ventas pero sin Compras.
- 320 px: tablas con scroll, gráfico sin recortes.
- Modo oscuro: series y tooltips con contraste.

### Entregable de la sesión

Resumen de dependencias, componentes, capturas/descripción de 1440 y 320, y
resultados de pruebas. No implementes las secciones de Compras/Inventario ni las
alertas de la fase 5.

````

---

## Fase 5 — Frontend: Compras, Inventario, Clientes, alertas y tablas

> **Prompt copiable:** copia todo el bloque de código. Incluye contexto, alcance, criterios de aceptación y pruebas.

````markdown
# PROMPT — FASE 5: Frontend: Compras, Inventario, Clientes, alertas y tablas

Trabajas en `C:\ProyectoCafe`. Portal Next.js 15 + React 19 + MUI 7; la API está en .NET 10 y se consume con cookies mediante `apiFetch`. La marca visible es Grieta. Lee `DOCS/DASHBOARD-PROPUESTA.md` y asume que las Fases 1–4 (API, shell, KPIs y visualizaciones de Ventas) ya están implementadas y probadas. No uses datos ficticios, valores de demostración ni fallbacks con cifras inventadas. Esta sesión implementa solo esta fase.

### Objetivo

Completar el Dashboard del MVP con las secciones de Compras, Inventario,
Clientes, el panel de alertas operativas y las tablas de detalle. Todo debe
componerse solo con datos reales y respetar permisos.

### Contexto específico

- Las fases 1–4 deben estar completas.
- No hay módulo de producción: etiquetar “Lotes registrados por producción” o
  “Lotes por fecha de producción”, no “kg producidos”.
- No hay stock mínimo: las alertas se basan en vencimiento, bloqueo, secado,
  cartera > 30 días y entregas abiertas.
- No mostrar valor económico del inventario.
- Los enlaces llevan a los módulos existentes; no crear rutas nuevas.

### Archivos a revisar

```text
Portal/src/components/dashboard/
Portal/src/lib/dashboard/types.ts
Portal/src/lib/dashboard/api.ts
Portal/src/lib/dashboard/format.ts
Portal/src/hooks/useDashboardData.ts
Portal/src/components/compras/compra-cafe-form-dialog.tsx
Portal/src/components/compras/compra-cafe-detalle-dialog.tsx
Portal/src/components/inventario/
Portal/src/app/compras/cafe/page.tsx
Portal/src/app/inventario/CafeTostado/page.tsx
Portal/src/lib/compras/cafe.ts
Portal/src/lib/inventario/cafe.ts
DOCS/DASHBOARD-PROPUESTA.md (secciones 4.6 a 4.9, 5 y 7)
```

### Archivos a crear/modificar

```text
Portal/src/components/dashboard/dashboard-alerts.tsx
Portal/src/components/dashboard/purchases-summary-card.tsx
Portal/src/components/dashboard/purchases-by-type-chart.tsx
Portal/src/components/dashboard/recent-purchases-table.tsx
Portal/src/components/dashboard/inventory-summary-card.tsx
Portal/src/components/dashboard/inventory-by-presentation-chart.tsx
Portal/src/components/dashboard/expiring-lots-table.tsx
Portal/src/components/dashboard/recent-movements-table.tsx
Portal/src/components/dashboard/clients-summary-card.tsx
Portal/src/components/dashboard/dashboard-view.tsx
Portal/src/lib/dashboard/alerts.ts
Portal/src/tests/dashboard-alerts.test.ts
Portal/messages/{es,en,pt,fr}.json
```

### Qué desarrollar

1. **Panel de alertas**
   - Construir alertas desde los DTOs disponibles:
     - lotes vencidos con stock (error);
     - lotes por vencer (warning);
     - lotes bloqueados con stock (`LotesBloqueadosConStock`, warning/error);
     - compras pendientes de secado (warning);
     - cartera > 30 días (warning);
     - entregas abiertas (info);
     - ventas con abono parcial (info);
     - sin alertas (success).
   - Cada alerta muestra un texto con cifras reales y un enlace al módulo.
   - Orden: error → warning → info → success.
   - Si falta una sección por permisos, no generar alertas de esa sección.
   - No usar umbrales distintos a los documentados; el de 30 días debe ser
     explícito en el texto/tooltip.

2. **Compras**
   - Tarjeta de resumen: total, compras, kg, precio promedio/kg y
     caficultores con compras en el período.
   - Gráfico de compras por tipo (barras o donut) con total/kg.
   - Secado: progreso real (`completadas / (completadas + pendientes)`), lista de
     pendientes y enlace a `/compras/cafe`.
   - Top caficultores: tabla compacta.
   - Compras recientes: tabla compacta con número, fecha, caficultor, kg, total,
     estado.
   - Nota visible o tooltip: las compras no generan inventario de café verde en
     esta versión.

3. **Inventario**
   - Tarjeta: kg, paquetes, lotes activos/agotados/bloqueados.
   - Barras horizontales de existencias por presentación.
   - Tabla de lotes por vencer/vencidos con días restantes, paquetes, kg y
     estado; enlace a `/inventario/CafeTostado`.
   - Movimientos recientes solo si hay permiso; si no, omitir la tarjeta.
   - Producción registrada: conteo de lotes por `FechaProduccion` y serie de
     lotes; etiquetar claramente que no es producción en kg.
   - No mostrar valor económico ni “stock bajo” sin regla.

4. **Clientes**
   - Tarjeta solo si `Ventas.Clientes` / `Ver`:
     - activos y nuevos en el período.
   - No mostrar montos ni datos de ventas en esta tarjeta; el top de clientes
     vive en la sección de Ventas.

5. **Composición**
   - Agregar las secciones a `DashboardView` respetando permisos y orden visual.
   - Las secciones deben apilarse correctamente en móvil.
   - Enlaces “Ver todo” a los módulos existentes.
   - No duplicar la carga de datos: usar el hook existente.

6. **Pruebas puras**
   - `buildDashboardAlerts`: prioridad, textos con cifras, omisión de secciones
     ausentes, caso sin alertas.
   - `inventory`/`purchases` helpers de formato y agrupación si se crean.
   - No testear componentes con DOM; usar type-check/build y QA visual.

### Criterios de aceptación

- [ ] Alertas correctas y ordenadas; sin alertas si no hay datos.
- [ ] Compras muestra total/kg/precio promedio y secado real.
- [ ] Inventario excluye eliminados y no alerta lotes con stock 0.
- [ ] Movimientos se omiten sin permiso.
- [ ] Clientes se omite sin permiso.
- [ ] “Producción” se etiqueta como lotes por fecha, sin kg inventados.
- [ ] Enlaces llevan a `/compras/cafe`, `/inventario/CafeTostado` y
      `/dashboard/ventas`.
- [ ] Sin overflow en 320/768/1440; claro/oscuro correctos.
- [ ] `npm run lint`, `npm run type-check`, `npm test` y `npm run build` pasan.

### Pruebas y comandos

```powershell
Set-Location C:\ProyectoCafe\Portal
npm run lint
npm run type-check
npm test
npm run build
```

QA manual:
- Usuario con todos los permisos.
- Usuario solo Compras.
- Usuario solo Inventario (sin Movimientos).
- Usuario solo Ventas (sin Clientes).
- Base con lote vencido, lote por vencer, lote bloqueado, compra pendiente de
  secado y venta con saldo > 30 días.
- Base vacía: estados vacíos y “sin alertas”.

### Entregable de la sesión

Resumen de secciones, tabla de alertas implementadas, capturas/descripción en
320/1440 y resultados de pruebas. No hagas todavía el cierre documental de la
fase 6.

````

---

## Fase 6 — QA, accesibilidad, documentación y cierre

> **Prompt copiable:** copia todo el bloque de código. Incluye contexto, alcance, criterios de aceptación y pruebas.

````markdown
# PROMPT — FASE 6: QA, accesibilidad, documentación y cierre

Trabajas en `C:\ProyectoCafe`. Backend .NET 10 y Portal Next.js 15 + React 19 + MUI 7. La marca visible es Grieta. Lee `DOCS/DASHBOARD-PROPUESTA.md` y asume que las Fases 1–5 están completas y aprobadas. No uses datos ficticios ni insertes datos de demostración en la base real. Esta sesión implementa solo el cierre de esta fase.

### Objetivo

Validar el Dashboard completo, corregir defectos de integración, actualizar la
documentación que aún lo describe como vacío y dejar evidencia de QA visual y
accesibilidad. Esta fase cierra el MVP; no agrega funcionalidades nuevas salvo
correcciones necesarias.

### Contexto específico

- Las fases 1–5 deben estar completas y aprobadas.
- La documentación actual dice que el Dashboard está vacío en:
  - `README.md`
  - `DOCS/PORTAL_VISUAL_GUIDE.md`
  - `DOCS/MANUAL_USUARIO_SISTEMA.md`
  - `Portal/src/tests/dashboard.test.ts`
- Hay que verificar que no existan datos ficticios ni métricas sin fuente.
- No agregar módulos nuevos (Administración, Producción, Contabilidad) en esta
  fase.

### Archivos a revisar/actualizar

```text
README.md
DOCS/PORTAL_VISUAL_GUIDE.md
DOCS/MANUAL_USUARIO_SISTEMA.md
DOCS/DASHBOARD-PROPUESTA.md
Portal/src/tests/dashboard.test.ts
Portal/src/components/dashboard/
Portal/src/lib/dashboard/
Portal/src/app/dashboard/page.tsx
Portal/messages/{es,en,pt,fr}.json
```

### Qué desarrollar

1. **QA funcional**
   - Probar cada endpoint con un usuario autorizado y uno sin permiso.
   - Verificar 401/403/400 y respuestas vacías.
   - Comparar cifras del Dashboard con los módulos:
     - una venta registrada, una cancelada y una anulada;
     - un pago total y uno parcial;
     - una compra registrada y una con secado;
     - un lote con stock, uno agotado, uno bloqueado y uno eliminado;
     - un lote vencido y uno por vencer;
     - un cliente con ventas y una venta sin cliente.
   - Confirmar que no hay diferencias de redondeo relevantes y que las
     exclusiones se cumplen.

2. **QA visual y accesibilidad**
   - Capturas en 320, 768 y 1440 px, claro y oscuro.
   - Guardar en `DOCS/MARCA/capturas/dashboard/` con nombres claros, por ejemplo:
     `dashboard-light-1440.png`, `dashboard-dark-320.png`.
   - Verificar:
     - contraste AA;
     - foco visible y navegación por teclado;
     - `aria-label` en gráficos y botones de icono;
     - tablas con encabezados;
     - sin overflow horizontal;
     - sin saltos de layout notorios (skeletons con altura estable);
     - `prefers-reduced-motion`.
   - Verificar que los gráficos no dependan solo del color.

3. **QA de datos**
   - Base vacía: todos los KPIs en 0, gráficos/tablas con estados vacíos, sin
     errores.
   - Sin comparación: chip “Sin comparación”, no `0 %` ni `∞`.
   - Sin permisos: secciones omitidas; mensaje si no hay ninguna.
   - Error parcial: simular fallo de un endpoint (por ejemplo, apagando la API o
     con un usuario sin permiso) y confirmar que el resto sigue visible.
   - Buscar en el diff valores hardcodeados, arrays de ejemplo, `mock`,
     `dummy`, `TODO` de datos y fallbacks con cifras.

4. **Documentación**
   - `README.md`: cambiar “Dashboard vacío” por “Dashboard operativo” y describir
     el alcance real (sin producción/contabilidad).
   - `DOCS/PORTAL_VISUAL_GUIDE.md`: agregar sección de Dashboard con semántica de
     KPIs, alertas, gráficos, tablas y modo oscuro.
   - `DOCS/MANUAL_USUARIO_SISTEMA.md`: agregar una sección de Dashboard con
     propósito, período, KPIs, alertas, límites y enlaces a módulos.
   - `DOCS/DASHBOARD-PROPUESTA.md`: marcar como implementado o actualizar el
     estado, sin borrar las decisiones y límites.
   - No documentar métricas que no existan.

5. **Cierre técnico**
   - Ejecutar todas las validaciones del repo.
   - Corregir cualquier lint, TypeScript, prueba o build fallido.
   - Revisar que `package-lock.json` esté actualizado si se agregó MUI X Charts.
   - Verificar que no se haya modificado el esquema sin migración/script.

### Criterios de aceptación

- [ ] Todas las cifras cuadran con los módulos y respetan las exclusiones.
- [ ] No hay datos ficticios ni métricas sin fuente.
- [ ] Base vacía, sin permisos, error parcial y sin comparación funcionan.
- [ ] Capturas 320/768/1440 en claro/oscuro guardadas.
- [ ] Contraste, foco, teclado y `aria-label` verificados.
- [ ] README, guía visual y manual ya no dicen que el Dashboard está vacío.
- [ ] `dashboard.test.ts` refleja el Dashboard implementado.
- [ ] Backend y frontend pasan todas las validaciones.
- [ ] No se agregaron módulos fuera del alcance.

### Pruebas y comandos

Backend:

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release
```

Frontend:

```powershell
Set-Location C:\ProyectoCafe\Portal
npm ci
npm run lint
npm run type-check
npm test
npm run build
```

QA local sugerido:

```powershell
# Terminal 1
Set-Location C:\ProyectoCafe\server\api\ProyectoCafe.API
dotnet run

# Terminal 2
Set-Location C:\ProyectoCafe\Portal
npm run dev
```

Si se usa base local para QA visual, crear datos solo en una base de desarrollo o
en la base de integración autorizada. No insertar datos de demostración en la
base real ni en el repositorio.

### Entregable de la sesión

Informe final con:
- checklist de aceptación;
- comandos y resultados;
- capturas y rutas;
- incidencias corregidas;
- riesgos/límites pendientes;
- confirmación explícita de que no hay datos ficticios.

````

---

## Anexo A — Extensiones fuera del MVP

No implementar en las seis fases. Quedan documentadas para evitar que se mezclen
con el alcance actual.

### A.1 Tarjeta de Administración

- Requiere `Administracion.Usuarios` / `Ver` y/o `Administracion.Roles` / `Ver`.
- Podría mostrar usuarios activos, pendientes de activación, inactivos y roles
  activos.
- No es un KPI del negocio cafetalero; ubicarla al final o en una vista aparte.
- No implementar sin una fase y pruebas propias.

### A.2 Módulo de Producción

- Requiere entidades nuevas (producción, consumo de materia prima, rendimiento,
  merma) y reglas de negocio.
- Sin ese módulo no se deben mostrar kg producidos, eficiencia ni costo de
  producción.
- El Dashboard actual solo puede mostrar lotes registrados por fecha de
  producción e ingresos a inventario.

### A.3 Rango personalizado y exportación

- Requiere parámetros `desde`/`hasta`, granularidad semanal/mensual y validación
  de rango.
- La exportación a PDF/Excel requiere un contrato y una fase de reportes; no se
  debe simular con capturas o datos hardcodeados.

### A.4 Enlaces profundos a filtros

- Las pantallas actuales no leen filtros desde query string.
- Si se quiere que “Ver ventas con saldo” abra el historial filtrado, primero se
  deben agregar parámetros de filtro a `/dashboard/ventas` y probar su
  compatibilidad.
