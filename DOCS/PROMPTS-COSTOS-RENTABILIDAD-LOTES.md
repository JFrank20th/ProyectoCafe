# Prompts — Costos y rentabilidad por lote de café tostado

> **Uso:** ejecuta un prompt por sesión de IA, en el orden indicado. Cada bloque es
> independiente y se puede copiar tal cual. No ejecutes dos fases en la misma sesión
> salvo que el equipo lo decida.
>
> **Documento de referencia obligatorio:**
> [`COSTOS-RENTABILIDAD-PROPUESTA.md`](COSTOS-RENTABILIDAD-PROPUESTA.md). Cada prompt
> indica las secciones que debe leer antes de tocar código.
>
> **Regla general:** no se permiten datos ficticios, valores de demostración ni
> fallbacks con cifras inventadas. Todo dato visible debe venir de la API y, en última
> instancia, de las tablas reales. Si no hay datos, se muestra un estado vacío o un cero
> real.
>
> **Decisiones cerradas:** COP sin IVA; un vendedor y una comisión por venta; cada línea
> de venta guarda lote y costo; los lotes/ventas históricos no se recalculan.

## Orden y dependencias

| Orden | Prompt | Depende de |
| --- | --- | --- |
| 1 | Backend: conceptos, tarifas y parámetros | — |
| 2 | Backend: ledger de costos y materia prima automática | 1 |
| 3 | Backend: distribución y costo unitario por presentación | 2 |
| 4 | Backend: vendedores, comisión y snapshot en venta | 3 |
| 5 | Backend: rentabilidad, KPIs, alertas y simulación | 2, 3, 4 |
| 6 | Portal: configuración de costos, vendedores y comisión | 1, 4 |
| 7 | Portal: hoja de costos del lote | 3, 5, 6 |
| 8 | Portal: dashboard de rentabilidad y simulador | 5, 6, 7 |
| 9 | QA, migración, documentación y cierre | 1–8 |

---

## Contexto base del proyecto (referencia)

```text
Trabajas en C:\ProyectoCafe.

Arquitectura:
- Backend .NET 10 en server/api con capas Domain, Application, Infrastructure y API.
- Frontend Next.js 15 + React 19 + TypeScript + MUI 7 en Portal.
- La API se consume con cookies mediante Portal/src/lib/api/client.ts (apiFetch).
- La marca visible es Grieta; ProyectoCafe es solo el nombre técnico.
- No se introducen colores fuera de Portal/src/brand/tokens.ts.
- Los endpoints no usan ProyectoCafeDbContext directamente: llaman servicios de
  Application, que usan interfaces implementadas en Infrastructure.
- Los permisos se declaran con Permissions.Policy(modulo, accion).
- Las fechas de negocio usan TimeProvider; el dinero usa decimal y redondeo
  AwayFromZero; nunca uses double para dinero.
- El esquema actual usa los esquemas Compras, Inventario, Ventas y Seguridad.
- El nuevo esquema de costos se llama Costos.
- La propuesta completa está en DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md.

Reglas de negocio cerradas:
- Moneda COP, sin IVA ni retenciones.
- Compras: CompraCafe.TotalPagar es el costo real de materia prima e incluye incentivos.
- Secado: si está completo y PesoFinalKg > 0, el costo por kg usa PesoFinalKg; si no,
  usa PesoInicialKg.
- Un lote puede consumir una o varias compras.
- Un lote puede producir varias presentaciones (250 g, 454 g, 2.500 g, etc.) y tipos.
- La venta debe guardar LoteCafeId y el costo aplicado por línea.
- Una venta tiene como máximo un vendedor y una comisión.
- Los lotes y ventas anteriores a FechaInicioCosteo no se recalculan.
- Costos de producción y gastos de comercialización se reportan separados.
```

---

## Prompt 1 — Backend: conceptos, tarifas y parámetros

```text
Trabaja en C:\ProyectoCafe, backend .NET 10 por capas (Domain, Application,
Infrastructure, API). No toques el Portal. Lee DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md,
secciones 4.2, 5.1, 5.3, 5.10, 9.3, y revisa los patrones de
CompraCafeCatalogoService, CatalogoCafeService, ComprasCafeEndpoints y
ProyectoCafeDbContext.

Objetivo: crear el catálogo configurable de conceptos de costo, el historial de
tarifas con vigencia y los parámetros de costeo. Esta fase no calcula costos de lotes
ni toca Ventas.

Implementa:

1. Domain/Entities/ConceptoCosto.cs, TarifaConcepto.cs y ParametroCosteo.cs con los
   enums de la sección 4.5: EtapaCosto, CategoriaCosto, BaseCalculoConcepto,
   MetodoDistribucionCosto. Reutiliza EstadoCatalogoCafe para el estado de conceptos
   y tarifas.
2. Reglas de redondeo en Domain/Rules/CosteoReglas.cs: moneda 2 decimales, kg 3,
   porcentajes/tarifas 4, costo unitario 6, siempre AwayFromZero. No dupliques
   fórmulas en Application.
3. DTOs en Application/DTOs/Costos/CostosDtos.cs:
   - ConceptoCostoDto, UpsertConceptoCostoRequest.
   - TarifaConceptoDto, UpsertTarifaConceptoRequest.
   - ParametroCosteoDto, UpsertParametroCosteoRequest.
   - ResultadoPlantillaConceptosDto.
4. ICatalogoCostoRepository en Application/Abstractions/Persistence y su
   implementación en Infrastructure/Repositories/CatalogoCostoRepository.cs.
5. ConceptoCostoService en Application/Services:
   - CRUD de conceptos; no permitir borrar conceptos de sistema ni con tarifas o
     costos asociados; desactivar en su lugar.
   - CRUD de tarifas por concepto y presentación; validar que si
     RequierePresentacion la presentación sea obligatoria y esté activa.
   - Validar valor >= 0; si la base es porcentual, valor > 0 y <= 100;
     PorcentajeDesperdicio entre 0 y 100; VigenteHasta >= VigenteDesde.
   - No permitir tarifas activas solapadas para el mismo concepto y presentación.
     Al crear una tarifa posterior, cerrar la anterior el día anterior.
   - Endpoint POST /conceptos/plantilla: crear de forma idempotente los conceptos
     sugeridos de la sección 5.10, sin tarifas y sin duplicar códigos existentes.
   - Get/Update de ParametrosCosteo (fila única): margen objetivo, días de alerta,
     umbral de variación y FechaInicioCosteo. Validar rangos.
6. API/Endpoints/CostosEndpoints.cs con /api/v1/costos/conceptos,
   /conceptos/{id}/tarifas, /tarifas/{id} y /parametros. Registra el grupo en
   WebApplicationExtensions.
7. Permiso Costos.Conceptos (Ver, Crear, Editar, Eliminar) en Permissions.cs y
   Modulos.All. Actualiza PermissionCatalogEndpointTests (18 -> 19) y cualquier
   lista de autorización afectada.
8. DbContext: tablas Costos.ConceptosCosto, Costos.TarifasConcepto y
   Costos.ParametrosCosteo; FKs a Inventario.PresentacionesCafe y Seguridad.Usuarios;
   checks e índices de esas tres tablas según la sección 4.2; RowVersion y auditoría.
9. Migración AddCostosCatalogos desde server/api con dotnet ef. Crea el esquema
   Costos, siembra el concepto de sistema MATERIA_PRIMA (EsSistema=true, etapa
   Produccion, categoría MateriaPrima, distribución PorKgNeto, sin estimado
   automático) y la fila única de parámetros con FechaInicioCosteo = fecha de
   migración. No edites el snapshot a mano.
10. Registra repositorio y servicio en los ServiceCollectionExtensions.

Pruebas:
- CostosModelTests: tablas, esquema, índices, checks y FKs.
- CostosCatalogoServiceTests: CRUD, solapamiento, porcentajes, sistema protegido,
  plantilla idempotente, parámetros.
- CostosCatalogoEndpointTests: permisos, CSRF, validaciones y contrato.
- Actualiza pruebas de catálogo de permisos.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --filter Costos
dotnet test ProyectoCafe.sln --configuration Release --filter PermissionCatalog

Aceptación: catálogo y tarifas administrables por API, vigencias sin solapamiento,
concepto MATERIA_PRIMA protegido, parámetros únicos, migración aplicada y pruebas
verdes. No hay todavía ledger de costos ni cambios en Ventas.
```

---

## Prompt 2 — Backend: ledger de costos y materia prima automática

```text
Trabaja en C:\ProyectoCafe, backend .NET 10 por capas. No toques el Portal. Lee
DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 4.2 (CostosLote), 4.4, 5.1, 5.2,
5.4, 5.9 y 8.2. Asume ejecutado el Prompt 1: existen conceptos, tarifas, parámetros
y CostosReglas.

Objetivo: registrar el costo real de materia prima de cada lote desde sus consumos,
generar estimados automáticos y permitir costos manuales, ediciones, anulaciones y
ajustes. Esta fase no distribuye por presentación ni calcula rentabilidad.

Implementa:

1. Domain/Entities/CostoLote.cs con los enums TipoCosteo, OrigenCosto y EstadoCosto
   de la sección 4.5. Incluye los snapshots de concepto, etapa, categoría, tarifa y
   porcentaje de desperdicio, más ProveedorNombre y ReferenciaDocumento para
   facturas, RowVersion y campos de auditoría.
2. CosteoReglas:
   - CalcularCostoKgCompra(totalPagar, pesoInicialKg, pesoFinalKg, secadoCompleto):
     usa PesoFinalKg si el secado está completo y es > 0; si no, PesoInicialKg.
   - CalcularMontoConcepto(baseCalculo, tarifa, baseCantidad, costoMateriaPrima,
     porcentajeDesperdicio): aplica la fórmula de la sección 5.3.
   - Redondeos y guardas para bases <= 0.
3. ICostoLoteRepository + CostoLoteRepository:
   - listar/find/add/update por lote;
   - listar consumos del lote con compra, secado, TotalPagar y peso base;
   - listar ingresos de producción inicial por existencia;
   - buscar costo de materia prima por movimiento;
   - listar costos activos y verificar si el lote ya tiene ventas.
4. CostoLoteService:
   - GenerarCostosInicialesAsync(loteId): idempotente. Solo actúa si
     FechaProduccion >= FechaInicioCosteo; los lotes históricos no se costean. Por
     cada movimiento ConsumoLote crea una fila de materia prima real enlazada al
     movimiento, con tarifa = costo/kg de la compra y monto = kg consumido * tarifa.
     Si ya existe, no duplica. Si falta el concepto de sistema MATERIA_PRIMA, falla
     con un error de configuración claro; no inventes otro concepto.
   - Generar estimados para conceptos activos con GeneraEstimadoAutomatico=true y
     tarifa vigente: FijoPorLote, PorKgMateriaPrima, PorKgProducido,
     PorUnidadEmpacada (una fila por presentación), PorcentajeCostoMateriaPrima.
     Si falta tarifa, no bloquea: omite y deja evidencia para la alerta.
   - RegistrarCostoAsync(loteId, request, usuarioId): estimado o real; directo a
     presentación/tipo o compartido; permite tarifa vigente o monto manual; valida
     concepto, presentación, tipo, base, monto y fechas. Si no se envía base, usa
     la del concepto: kg de materia prima, kg producidos o unidades de la
     presentación. Para PorcentajeCostoMateriaPrima usa el costo de materia prima
     del lote; para PorcentajeVenta exige etapa Comercializacion, usa los ingresos
     vendidos del lote al momento y congela la base y el monto (no se recalcula).
   - ActualizarCostoAsync / AnularCostoAsync: permiten editar o eliminar
     lógicamente cualquier fila activa (gastos adicionales y ajustes) antes o
     después de la primera venta. Si el lote ya tiene ventas, recalcular el costo
     vigente y agregar un nuevo AjusteCostoVenta compensatorio por cada línea de
     venta activa (historial acumulativo, nunca se sobrescribe el anterior). Las
     filas de materia prima automática no se editan ni eliminan: se sincronizan
     desde los consumos del lote. La eliminación nunca borra la fila: cambia
     EstadoCosto a Anulado. Los ajustes manuales históricos se conservan en el
     ledger y pueden editarse o eliminarse lógicamente, pero no se crean nuevos.
   - AnularCostosLoteAsync(loteId): al eliminar el lote, marca sus costos como
     Anulados; no los borra.
   - ListarCostosAsync(loteId): filas + totales estimado, real y ajustes.
5. Integración con LoteCafeService:
   - en CreateLoteInTransactionAsync, después de guardar lote/consumos, llamar a
     GenerarCostosInicialesAsync y volver a guardar dentro de la misma transacción;
   - en RegularizarTrazabilidadInTransactionAsync, después de guardar los nuevos
     consumos, generar los costos que falten solo si el lote cumple
     FechaProduccion >= FechaInicioCosteo;
   - en DeleteLoteAsync, anular los costos del lote.
   Inyecta CostoLoteService y registra el servicio en DI. No cambies las reglas de
   stock ni de trazabilidad.
6. Endpoints en CostosEndpoints:
   - GET/POST /api/v1/costos/lotes/{loteId}/costos
   - PUT/DELETE /api/v1/costos/lotes/{loteId}/costos/{id}
   Permiso Costos.Lotes (Ver, Crear, Editar, Eliminar).
7. Migración AddCostosLote con tabla Costos.CostosLote, FKs a lote, concepto,
   presentación, tipo, movimiento de inventario y usuario; checks e índices de la
   sección 4.2; índice único filtrado por movimiento de materia prima y único
   filtrado de estimados. No hagas backfill de lotes históricos.
8. Actualiza PermissionCatalogEndpointTests (19 -> 20).

Pruebas:
- CosteoReglasTests: fórmula de materia prima con y sin secado, montos por base,
  desperdicio, redondeo.
- CostoLoteServiceTests: lote con dos compras, idempotencia, estimados, duplicados,
  costo directo por presentación, edición/anulación antes y después de vender,
  ajuste, anulación al eliminar lote.
- LoteCafeCostosTests: alta, regularización y eliminación generan/anulan costos en
  la misma transacción.
- CostosLoteEndpointTests: permisos, validaciones, 404 y contrato.
- Si el patrón SQL existe, prueba de concurrencia/duplicado con dos solicitudes.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --filter Costo
dotnet test ProyectoCafe.sln --configuration Release --filter LoteCafe
dotnet test ProyectoCafe.sln --configuration Release --filter PermissionCatalog

Aceptación: todo lote nuevo queda con materia prima real sin duplicados y estimados
automáticos; los costos manuales, ajustes y anulaciones respetan la inmutabilidad
post-venta; no se recalculan lotes históricos. No hay distribución por presentación
todavía.
```

---

## Prompt 3 — Backend: distribución y costo unitario por presentación

```text
Trabaja en C:\ProyectoCafe, backend .NET 10 por capas. No toques el Portal. Lee
DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 5.5, 5.6, 6.4 y 7.3. Asume
ejecutados los Prompts 1 y 2: existen el catálogo y el ledger Costos.CostosLote.

Objetivo: calcular la hoja de costeo de un lote: costos compartidos distribuidos a
cada presentación/tipo, costos directos, costo unitario y comparación estimado vs
real. Esta fase no calcula ventas ni comisión.

Implementa:

1. En CosteoReglas agrega una función pura de distribución:
   - recibe monto total, bases por SKU y método;
   - devuelve montos por SKU con residual de redondeo asignado al SKU de mayor monto;
   - si la suma de bases es 0, devuelve error de cálculo, no divide por cero.
2. Repositorio de cálculo (ICostoLoteRepository o uno nuevo):
   - producción neta por SKU del lote: ingresos de producción inicial + ajustes
     positivos - ajustes negativos, agrupada por presentación y tipo de café, sin
     ventas;
   - costos activos del lote agrupados por concepto/SKU;
   - existencia actual por SKU para mostrar producidas, vendidas y disponibles.
3. CostoLoteCalculadora en Application/Services:
   - para el costo unitario de producción considera solo filas con
     EtapaAplicada=Produccion; los costos de comercialización se muestran aparte y
     no contaminan el costo del producto;
   - selecciona por concepto/SKU: reales si existen; si no, estimados; más ajustes;
   - separa costos directos (con presentación) y compartidos;
   - distribuye según MetodoDistribucion: PorKgNeto, PorUnidades, PartesIguales,
     DirectoPresentacion, NoDistribuir; PorValorVenta solo aplica a
     comercialización y se completa cuando existen ventas (fase 5); en la hoja de
     producción queda como no distribuido y se informa;
   - si un costo directo no tiene tipo de café, reparte entre los tipos de esa
     presentación por kg neto;
   - calcula costo total, costo por kg, costo de materia prima por kg producido y
     por kg consumido, rendimiento y merma;
   - calcula costo unitario por SKU con 6 decimales internos;
   - expone ObtenerCostoUnitarioAsync(loteId, presentacionId, tipoCafeId) para la
     fase de ventas.
4. DTOs en Application/DTOs/Costos:
   - CosteoLoteDto con totales, rendimiento, merma y estado de costeo;
   - CostoConceptoCalculadoDto con estimado, real, ajuste, vigente y diferencia;
   - CostoPresentacionDto con producidas, vendidas, disponibles, kg, directo,
     compartido, costo unitario y costo del inventario.
5. Endpoint GET /api/v1/costos/lotes/{loteId}/costeo con permiso Costos.Lotes:Ver.
6. No agregues migración: usa el esquema existente.

Pruebas:
- CosteoDistribucionTests con el ejemplo de la sección 6: lote de 80 kg de materia
  prima, 67,984 kg producidos, tres presentaciones, costo total 826.406.
  Verifica costo unitario 3.147,53 / 5.433,92 / 26.725,35 (tolerancia 0,01 por
  redondeo) y que la suma de asignaciones sea exactamente el total.
- Casos: método PorUnidades, PartesIguales, directo por presentación, costo con
  tipo de café nulo, SKU sin producción, lote sin costos y lote histórico.
- Endpoint: contrato, permisos y lote inexistente.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --filter Costeo
dotnet test ProyectoCafe.sln --configuration Release --filter Costo

Aceptación: la hoja de costeo cuadra con el ejemplo, no divide por cero, separa
directos/compartidos y deja disponible el costo unitario por SKU para Ventas.
```

---

## Prompt 4 — Backend: vendedores, comisión y snapshot en venta

```text
Trabaja en C:\ProyectoCafe, backend .NET 10 por capas. No toques el Portal. Lee
DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 4.3, 4.4, 5.7, 8.1 y 9.2. Asume
ejecutado el Prompt 3: existe ObtenerCostoUnitarioAsync por lote/presentación/tipo.

Objetivo: agregar vendedores y reglas de comisión, guardar el lote y el costo
aplicado en cada línea de venta, y calcular una comisión única por venta.

Implementa:

1. Domain/Entities/Vendedor.cs, ReglaComision.cs y ComisionVenta.cs con los enums
   ModalidadComision y EstadoComision de la sección 4.5. Reutiliza EstadoCatalogoCafe
   para el estado de vendedores y reglas.
2. Ventas.Venta: agrega VendedorId nullable y navegación Vendedor; navegación
   ComisionVenta.
3. Ventas.VentaDetalle: agrega LoteCafeId nullable, navegación LoteCafe y snapshots
   CostoUnitarioMateriaPrimaAplicado, CostoUnitarioProduccionAplicado,
   CostoMateriaPrimaTotalAplicado, CostoProduccionTotalAplicado y
   TipoCosteoAplicado (Estimado, Real, SinCosto o Mixto). Todos nullable para ventas
   históricas.
4. DTOs:
   - CreateVentaRequest agrega VendedorId.
   - CreateVentaDetalleRequest ya tiene LoteCafeId: persístelo en la entidad.
   - VentaDetalleDto agrega LoteCafeId, CodigoLote, costo aplicado, TipoCosteo,
     utilidad y margen de línea.
   - VentaDto agrega vendedor y resumen de comisión.
   - CRUD de vendedores, reglas y comisiones; request de pago y anulación.
   - PrevisualizacionVentaDto para el formulario.
5. Servicios:
   - VendedorService: CRUD, no eliminar con ventas; desactivar.
   - ReglaComisionService: CRUD, vigencia sin solapamiento, porcentaje <= 100.
   - ComisionVentaService: listar, marcar pagada, anular con motivo; una comisión
     por venta.
6. VentaService:
   - valida vendedor activo y regla vigente si se selecciona vendedor;
   - persiste LoteCafeId en cada VentaDetalle;
   - obtiene costo unitario por lote/presentación/tipo; guarda snapshots; si el
     lote no tiene costeo, deja null y TipoCosteoAplicado=SinCosto;
   - calcula el total y luego la comisión:
     PorcentajeVenta, ValorFijoPorVenta, ValorFijoPorUnidad y PorcentajeUtilidad;
   - PorcentajeUtilidad exige costo en todas las líneas; si falta, rechaza la venta;
   - crea una sola comisión con VentaId único y snapshots de vendedor, regla,
     modalidad, valor, base y monto;
   - al cancelar o anular la venta, marca la comisión como Anulada y conserva el
     monto y el motivo.
   - No recalcules ventas históricas.
7. Endpoint GET /api/v1/ventas/previsualizacion con lote, presentación, tipo,
   cantidad y precioVentaId opcional: devuelve costo unitario/total, precio,
   utilidad, margen, tipo de costeo y advertencia si el lote no está costeado.
   Permiso Ventas.Ventas:Ver.
8. Endpoints de vendedores, reglas y comisiones en VentasEndpoints o un archivo
   nuevo. Permisos Ventas.Vendedores (Ver, Crear, Editar, Eliminar) y
   Ventas.Comisiones (Ver, Editar, Anular). Actualiza Modulos.All.
9. Migración AddVentasVendedoresComisionesYSnapshotCosto con tablas, columnas
   nullable, FKs, checks, índices y único de VentaId en comisiones. No hagas
   backfill.
10. Actualiza PermissionCatalogEndpointTests (20 -> 22), AuthorizationEndpointTests
    y pruebas de Ventas afectadas.

Pruebas:
- ComisionVentaServiceTests: cuatro modalidades, redondeo, vendedor sin regla,
  porcentaje > 100, comisión duplicada, pago y anulación.
- VentasCostoSnapshotTests: línea con lote y costo, lote sin costeo, venta con
  varias presentaciones, cancelación/anulación anula comisión, histórico null.
- VentasEndpointTests: contrato ampliado, permisos, previsualización.
- Regresión de stock, pagos y estados de entrega.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --filter Venta
dotnet test ProyectoCafe.sln --configuration Release --filter Comision
dotnet test ProyectoCafe.sln --configuration Release --filter PermissionCatalog
dotnet test ProyectoCafe.sln --configuration Release --filter Authorization

Aceptación: cada línea guarda lote y costo aplicado; hay como máximo una comisión
por venta; las cuatro modalidades funcionan; cancelar/anular anula la comisión; las
ventas históricas siguen funcionando con valores null.
```

---

## Prompt 5 — Backend: rentabilidad, KPIs, alertas y simulación

```text
Trabaja en C:\ProyectoCafe, backend .NET 10 por capas. No toques el Portal. Lee
DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 5.8, 6.5, 6.6, 6.7, 6.8, 7.2 y
9.1. Asume ejecutados los Prompts 2, 3 y 4.

Objetivo: exponer la rentabilidad real por lote y presentación, los KPIs del
período, las alertas de costos y la simulación de escenarios sin escribir datos.

Implementa:

1. DTOs en Application/DTOs/Costos/RentabilidadDtos.cs:
   - RentabilidadLoteDto y RentabilidadPresentacionDto;
   - VentaLoteDto con costo aplicado, costo actual, comisión asignada, utilidad y
     margen;
   - RentabilidadResumenDto con período, KPIs, series, Pareto, top lotes y top
     presentaciones;
   - AlertaCostoDto con tipo, severidad, entidad, mensaje y ruta de acción;
   - SimulacionRequest/Response.
2. Consultas en Infrastructure:
   - ventas no canceladas/anuladas por lote y línea;
   - costo aplicado y costo actual;
   - comisiones por venta;
   - costos vigentes por concepto;
   - producción neta y stock disponible;
   - filtro por período y cobertura de ventas con costo.
   Proyecta en SQL; no cargues listas completas para agregar en memoria.
3. RentabilidadService:
   - utilidad bruta = ingresos - costo vendido;
   - comisión asignada por línea: por subtotal o por utilidad bruta según modalidad;
   - utilidad neta = utilidad bruta - comisión - gastos de comercialización del lote;
   - margen bruto y neto;
   - costo del inventario disponible y utilidad proyectada;
   - rentabilidad acumulada por lote y presentación;
   - Pareto de conceptos y variación estimado vs real;
   - cobertura: porcentaje de ventas con costo trazable; excluye históricos de
     FechaInicioCosteo.
4. Alertas:
   - concepto activo con GeneraEstimadoAutomatico y sin tarifa vigente;
   - lote costeable sin costos distintos de materia prima después de N días;
   - variación estimado/real mayor al umbral;
   - margen neto bajo el objetivo;
   - línea de venta sin costo en lote costeable;
   - comisión pendiente de pago después de N días.
5. Simulación:
   - recibe ajuste de precio %, ajuste de costo %, ajuste de volumen %, lote(s)
     opcional y si incluye inventario disponible;
   - devuelve actual vs simulado: ingresos, costo, comisión, utilidad bruta/neta y
     margen, por lote y total;
   - no persiste nada ni modifica costos.
6. Endpoints:
   - GET /api/v1/costos/lotes/{loteId}/rentabilidad
   - GET /api/v1/costos/rentabilidad/resumen?periodo=
   - GET /api/v1/costos/rentabilidad/alertas
   - POST /api/v1/costos/rentabilidad/simulacion
   Permiso Costos.Rentabilidad:Ver. Actualiza Modulos.All y
   PermissionCatalogEndpointTests (22 -> 23).
7. No agregues migración salvo índices estrictamente necesarios; si los agregas,
   documenta por qué.

Pruebas:
- RentabilidadLoteTests con el ejemplo: ingresos 1.425.000, costo vendido
  495.884,55, comisión 71.250, utilidad neta 857.865,45, margen 60,20 %.
- Casos: venta cancelada/anulada, lote sin costeo, línea sin costo, comisión fija,
  comisión por utilidad, varias presentaciones, inventario disponible, período.
- Alertas: cada tipo, severidad y filtro de FechaInicioCosteo.
- Simulación: no escribe, cuadra totales y respeta ajustes.
- Endpoint: permisos y contrato.

Validación:
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --filter Rentabilidad
dotnet test ProyectoCafe.sln --configuration Release --filter Costo
dotnet test ProyectoCafe.sln --configuration Release --filter PermissionCatalog

Aceptación: los indicadores cuadran con el ejemplo, separan producción y
comercialización, excluyen históricos no costeados, informan cobertura y la
simulación no altera la base.
```

---

## Prompt 6 — Portal: configuración de costos, vendedores y comisión

```text
Trabaja en C:\ProyectoCafe\Portal. Next.js 15 + React 19 + TypeScript + MUI 7.
Lee DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 7.1, 7.2, 7.5 y 9, y revisa
los patrones de precios-venta-panel, catalogo-cafe-panel, navigation, routes,
route-access, permissions y los JSON de messages. No toques el backend. No uses
datos ficticios ni valores de demostración.

Objetivo: crear el módulo /costos y sus pantallas de configuración: conceptos,
tarifas con historial, parámetros, vendedores, reglas de comisión y comisiones.
Además, agregar vendedor y vista previa de comisión al formulario de venta. La vista
previa de costo y margen por línea se implementa en la fase 8.

Implementa:

1. Rutas y navegación:
   - agrega COSTOS_ROUTE = '/costos' y COSTOS_LOTE_ROUTE para el detalle;
   - ítem "Costos" en NAV con permisos Costos.Rentabilidad:Ver o
     Costos.Conceptos:Ver;
   - PERMISSION_ROUTES: /costos con permissions [Costos.Conceptos:Ver,
     Costos.Rentabilidad:Ver]; /costos/lotes/[id] con [Costos.Lotes:Ver,
     Costos.Rentabilidad:Ver]; pruebas de route-access/navigation.
2. src/lib/costos/: tipos, API, operaciones puras y formateo (COP, kg, %).
   src/lib/ventas/comisiones.ts: tipos y cálculo de vista previa.
3. src/app/costos/layout.tsx y page.tsx con pestañas:
   Resumen, Lotes, Conceptos y tarifas, Comisiones, Simulador. En esta fase
   implementa Conceptos y Comisiones; las demás muestran un estado vacío honesto
   ("Disponible en una fase posterior"), sin cifras inventadas.
4. Componentes:
   - conceptos-costo-panel + dialogo crear/editar;
   - tarifas-costo-panel + dialogo nueva tarifa + historial por vigencia;
   - parametros-costeo-panel;
   - vendedores-panel + dialogo;
   - reglas-comision-panel + dialogo;
   - comisiones-panel con filtros, marcar pagada y anular con motivo.
   Usa MUI, tokens de marca, tablas responsive y estados de carga/error/vacío.
5. Formulario de venta:
   - selector de vendedor activo con regla vigente;
   - vista previa de comisión usando la regla;
   - no bloquea la venta salvo que el backend lo exija (por ejemplo, comisión por
     utilidad sin costo).
6. i18n en es/en/fr/pt: todas las claves nuevas, sin textos hardcodeados.
7. Permisos en UI: oculta pestañas y acciones sin permiso; no inventes un permiso
   comodín.
8. Pruebas de lógica: cálculo de comisión, formato, vigencias, route-access,
   navegación y paridad de claves i18n.

Validación:
npm run lint
npm run type-check
npm test
npm run build

Aceptación: /costos permite administrar conceptos, tarifas, parámetros, vendedores,
reglas y comisiones con datos reales; la venta permite elegir vendedor y ver la
comisión; navegación, permisos e i18n funcionan; build y pruebas pasan.
```

---

## Prompt 7 — Portal: hoja de costos del lote

```text
Trabaja en C:\ProyectoCafe\Portal. Next.js 15 + React 19 + TypeScript + MUI 7.
Lee DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 5.5, 5.6, 5.8, 6 y 7.3.
Asume ejecutados los Prompts 3, 5 y 6: existen /costos/lotes/{id}/costeo,
/costos/lotes/{id}/rentabilidad y el shell del módulo. No toques el backend. No uses
datos ficticios.

Objetivo: construir la hoja de costos del lote con captura de estimados, reales,
costos directos por presentación, ajustes y análisis de rentabilidad.

Implementa:

1. Ruta /costos/lotes/[id] con layout y page. Enlace desde la tabla de lotes de
   /inventario/CafeTostado y desde la pestaña Lotes de /costos.
2. Encabezado: código, fecha, variedad/mezcla, estado, kg de materia prima, kg
   producidos, rendimiento, merma, estado de costeo (sin costeo, estimado, real,
   conciliado), costo total, costo por kg y costo unitario promedio.
3. Componentes:
   - resumen-costos-lote (materia prima, maquila, empaque, etiqueta, transporte,
     selección, otros, estimado, real, diferencia);
   - tabla-costos-lote (concepto, etapa, base, cantidad, tarifa, estimado, real,
     ajuste, vigente, diferencia, estado, origen, acciones);
   - dialogo-costo-lote (concepto y monto total; permite alta y edición antes o
     después de la primera venta);
   - tabla-distribucion-presentacion (producidas, vendidas, disponibles, kg,
     directo, compartido, costo unitario, precio promedio, ingreso, costo vendido,
     comisión, utilidad, margen);
   - tabla-ventas-lote (venta, fecha, cliente, presentación, cantidad, precio, costo
     aplicado, costo actual, comisión, utilidad, margen);
   - panel-estimado-real y alertas del lote.
4. Reglas de UI:
   - antes y después de la primera venta se puede registrar, editar y eliminar
     lógicamente cualquier gasto adicional, salvo materia prima;
   - si el lote es anterior a FechaInicioCosteo, muestra "histórico sin costeo" y
     no permite márgenes;
   - si falta tarifa, muestra alerta con enlace a /costos (Conceptos).
5. En el diálogo de alta de lote de /inventario/CafeTostado, agrega una nota de que
   se generarán estimados con las tarifas vigentes y, al crear, un enlace "Abrir
   hoja de costos".
6. i18n en es/en/fr/pt y permisos Costos.Lotes / Costos.Rentabilidad.
7. Pruebas de lógica: totales, distribución mostrada, formato, estados de costeo,
   route-access e i18n.

Validación:
npm run lint
npm run type-check
npm test
npm run build

Aceptación: la hoja muestra costos reales y estimados, permite capturar y ajustar,
cuadra con la distribución por presentación, muestra ventas y margen del lote, y
respeta permisos e históricos.
```

---

## Prompt 8 — Portal: dashboard de rentabilidad y simulador

```text
Trabaja en C:\ProyectoCafe\Portal. Next.js 15 + React 19 + TypeScript + MUI 7.
Lee DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 5.8, 6.5–6.8, 7.2 y 9.
Asume ejecutados los Prompts 5, 6 y 7: existen resumen, alertas, simulación y hoja
de costos. No toques el backend. No uses datos ficticios.

Objetivo: completar las pestañas Resumen, Lotes y Simulador del módulo /costos con
KPIs, gráficos, tablas, alertas y simulación interactiva.

Implementa:

1. Resumen:
   - KPIs del período: ingresos, costo de producción vendido, comisión, utilidad
     bruta, utilidad neta, margen bruto, margen neto, lotes con costeo pendiente;
   - serie de margen/ingresos, Pareto de costos, margen por lote;
   - alertas con severidad, mensaje y enlace a la entidad;
   - tabla de lotes con código, fecha, kg, costo/kg, vendidas, disponibles,
     ingreso, utilidad neta, margen y estado de costeo.
2. Lotes: filtros por fecha, estado de costeo, variedad y margen; ordenamiento;
   enlace a la hoja de costos.
3. Simulador:
   - sliders de ajuste de precio, costo y volumen;
   - selector de lote o todos;
   - comparativo actual vs simulado por lote y total;
   - llama a POST /api/v1/costos/rentabilidad/simulacion con debounce;
   - no persiste ni modifica datos;
   - muestra advertencia si la cobertura de costos es baja.
4. Formulario de venta: agrega costo, utilidad y margen por línea con
   GET /api/v1/ventas/previsualizacion; advierte si el lote no está costeado. La
   fase 6 solo agregó vendedor y comisión, así que aquí se completa la vista de
   margen.
5. Reutiliza los componentes de dashboard existentes, MUI x-charts, tokens de
   marca, formatos de moneda/porcentaje y estados vacíos. Responsive 320/768/1440.
6. i18n en es/en/fr/pt; permisos Costos.Rentabilidad:Ver.
7. Pruebas de lógica: transformación de series, Pareto, KPIs, simulación, formato,
   route-access e i18n.

Validación:
npm run lint
npm run type-check
npm test
npm run build

Aceptación: el dashboard muestra datos reales, cuadra con la API, alerta costos
pendientes y permite simular precios/costos/volumen sin escribir; la venta muestra
margen por línea; build y pruebas pasan.
```

---

## Prompt 9 — QA, migración, documentación y cierre

```text
Trabaja en C:\ProyectoCafe. Esta sesión cierra la iniciativa de costos y
rentabilidad. Lee DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md, secciones 10, 11 y 12, y
verifica que los Prompts 1 a 8 estén implementados. No agregues funcionalidad nueva
salvo defectos encontrados en la validación.

Objetivo: validar de extremo a extremo, regenerar el script idempotente, documentar
la operación y dejar evidencia de cierre y rollback.

Tareas:

1. Backend:
   dotnet build ProyectoCafe.sln --configuration Release -warnaserror
   dotnet test ProyectoCafe.sln --configuration Release
2. Portal:
   npm ci
   npm run lint
   npm run type-check
   npm test
   npm run build
3. Regenera el script idempotente desde server/api:
   dotnet ef migrations script --idempotent --project ProyectoCafe.Infrastructure
     --startup-project ProyectoCafe.API
     --output ..\..\tools\sqlserver-migrate-current.sql
   Aplícalo dos veces en una base de prueba con scripts/db-migrate.ps1 y confirma
   que la segunda ejecución no falla ni duplica datos.
4. Verifica que NO se hayan backfilled lotes ni ventas históricos:
   - lotes anteriores a FechaInicioCosteo sin CostosLote;
   - VentaDetalles históricos con LoteCafeId null y costos null;
   - reportes que excluyen históricos y muestran cobertura.
5. Consultas SQL de conciliación (agrégalas a DOCS/CONCILIACION-COSTOS.sql):
   - costos de materia prima sin movimiento o duplicados por movimiento;
   - estimados duplicados por lote/concepto/SKU;
   - comisiones duplicadas por venta;
   - ventas con costo null en lotes costeados;
   - suma de asignaciones vs costo total por lote;
   - comisiones anuladas de ventas vigentes y viceversa;
   - costos huérfanos o de lotes eliminados.
6. Smoke funcional completo:
   compra A y B -> secado -> lote con 60 kg A + 20 kg B y tres presentaciones ->
   materia prima y estimados -> reales -> venta con vendedor 5 % -> comisión,
   utilidad y margen -> cancelar una venta -> reversa y comisión anulada ->
   dashboard, alertas y simulador.
7. Documentación:
   - actualiza README.md (módulo Costos y alcance);
   - actualiza DOCS/MANUAL_USUARIO_SISTEMA.md con flujo, pantallas, conceptos,
     tarifas, estimado vs real, comisión y reportes;
   - crea DOCS/CIERRE-COSTOS-RENTABILIDAD.md con resultados de build, pruebas,
     migración, conciliación, smoke, riesgos residuales y rollback (restaurar
     backup; el Down de EF solo en ensayo).
8. Si encuentras defectos, corrígelos con pruebas y vuelve a ejecutar la validación
   completa. No ocultes fallos ni desactives pruebas.

Aceptación: build y pruebas verdes; script idempotente aplicado dos veces; sin
backfill histórico; conciliación sin duplicados ni huérfanos; smoke completo;
documentación y plan de rollback listos. Entrega un resumen con comandos ejecutados,
resultados y pendientes.
```
