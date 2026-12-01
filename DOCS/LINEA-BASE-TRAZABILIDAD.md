# Línea base de trazabilidad — Fase 0

> **Documento histórico.** Describe el comportamiento anterior a la iniciativa y
> las contradicciones que se corrigieron. Ya no refleja el estado vigente; el
> cierre validado está en
> [`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).
>
> **Estado original:** captura de comportamiento anterior. Este documento **no
> implementa** la iniciativa de trazabilidad. No se modificaron entidades,
> endpoints, migraciones, pantallas productivas ni datos de la base de la
> aplicación.
>
> **Fecha de corte:** 2026-11-30 (reloj local) / 2026-12-01 02:56 UTC (reloj de
> la base consultada).
> **Rama:** `Development`
> **Commit base:** `a7e6686` (`feat: Implement operational Dashboard with KPIs,
> alerts, and summaries`).
> **Documento de referencia:** `DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md`.

---

## 1. Estado real del repositorio frente al plan

La Fase 0 del plan **no estaba ejecutada** y las fases 1–7 **no están
implementadas**:

- `git status` solo mostró el plan como archivo no rastreado al iniciar.
- No existen `InventarioCompraCafe`, `MovimientoInventarioCompraCafe`,
  `EsMezcla`, `PesoMateriaPrimaKg`, `PesoProducidoKg`, `OrigenMovimiento` ni
  `PesoEntradaKg` en el código productivo.
- `LoteCafeTerminado` sigue usando `TipoProcesoCafeId` y no tiene
  `TipoCompraCafeId`.
- `SecadoCompraCafe` sigue siendo 1:1 con `CompraCafe` y tiene un índice único
  por compra.
- La última migración es `20261130171630_RetirarCatalogoPreciosCompra`.
- `TipoCompraCafe` y `TipoProcesoCafe` siguen siendo catálogos separados.
- `VariedadesCafe` sigue en el esquema `Inventario`.

Cambios permitidos en esta fase y realmente realizados:

1. Este documento (`DOCS/LINEA-BASE-TRAZABILIDAD.md`).
2. El script de auditoría de solo lectura `DOCS/LINEA-BASE-AUDITORIA.sql`.
3. Una prueba nueva de caracterización en
   `ProyectoCafe.Tests/ComprasCafeModelTests.cs`.
4. Archivos de log temporales fuera del repositorio.

No hubo cambios en código productivo, entidades, endpoints, migraciones,
pantallas, `tools/sqlserver-migrate-current.sql` ni datos.

---

## 2. Comandos ejecutados y resultados

Todos los comandos se ejecutaron desde la raíz `C:\ProyectoCafe`.

| Validación | Comando | Resultado |
| --- | --- | --- |
| Build Release | `dotnet build ProyectoCafe.sln --configuration Release -warnaserror` en `server/api` | **Correcto**. 0 advertencias, 0 errores. |
| Pruebas backend (antes de la prueba nueva) | `dotnet test ProyectoCafe.sln --configuration Release` | **259 superadas**, 0 fallidas, 0 omitidas. |
| Pruebas backend (cierre de Fase 0) | `dotnet test ProyectoCafe.sln --configuration Release` | **260 superadas**, 0 fallidas, 0 omitidas (259 previas + 1 nueva). |
| Lint Portal | `npm run lint` | **Correcto**. Sin advertencias ni errores de ESLint. Emite aviso de que `next lint` será retirado en Next.js 16. |
| Type-check Portal | `npm run type-check` | **Correcto**. `tsc --noEmit` sin errores. |
| Pruebas Portal | `npm test` | **205 superadas**, 0 fallidas, 0 omitidas. |
| Build Portal | `npm run build` | **Correcto**. Next.js 15.5.15 compiló y generó las rutas. |

Notas de ejecución:

- No se ejecutó `npm ci` porque `Portal/node_modules` ya existía y el objetivo
  era validar el estado actual, no reinstalar dependencias. El `package-lock.json`
  está presente.
- Las pruebas SQL de integración usan la base local autorizada
  `ProyectoCafe_IntegrationTests` (factory que rechaza cualquier otro nombre de
  base). No apuntaron a la base de la aplicación.
- La cadena `Database__ConnectionString` del entorno apunta a la base de
  desarrollo en Azure SQL. Solo se usó para consultas `SELECT` de auditoría con
  `ApplicationIntent=ReadOnly`; no se aplicaron migraciones ni escrituras.
- Los logs de build/pruebas se guardaron en el directorio temporal de la sesión,
  no en el repositorio.

---

## 3. Contratos actuales que deben protegerse

### 3.1 Creación de compra de café

**Endpoint:** `POST /api/v1/compras/compras`
**Permiso:** `Compras.Compras:Crear`
**Respuesta:** `201 Created` con `CompraCafeDetalleDto`.

Request (`CreateCompraCafeRequest`):

```text
caficultorId, fechaCompra?, tipoCompraCafeId, pesoInicialKg,
precioCarga, incentivo? { modalidad, valor }, observacion?
```

Validaciones actuales:

- Caficultor existente y activo.
- Tipo de compra existente y activo.
- `fechaCompra` por defecto hoy; no puede ser futura.
- `pesoInicialKg > 0`, máximo 3 decimales.
- `precioCarga > 0`, máximo 2 decimales.
- Incentivo opcional y único: si existe, modalidad válida, valor mayor que 0,
  máximo 4 decimales y, en modalidad porcentual, menor o igual a 100.
- `observacion` máximo 250 caracteres.
- **No existe variedad en la compra.**

Liquidación (`CompraCafeReglas` y espejo en Portal):

```text
valorBase = round2(pesoKg / 125 * precioCarga * porcentajePrecioCarga / 100)

incentivo fijo por kg = round2(valor * pesoKg)
incentivo porcentual  = round2(valorBase * valor / 100)
valorIncentivos       = round2(monto del incentivo único; 0 si no hay)
totalPagar            = round2(valorBase + valorIncentivos)
```

El incentivo es opcional y máximo uno; se calcula sobre el `valorBase` original,
sin cascada. Redondeo monetario a 2 decimales con `MidpointRounding.AwayFromZero`.

Persistencia:

- Se guardan snapshots: caficultor (nombre e identificación), tipo (código,
  nombre, `RequiereSecado`), precio de carga, peso de carga aplicado (125 kg),
  porcentaje, valor base, incentivo único y total.
- Se crea el evento `Registro` en `EventosCompraCafe`.
- `NumeroCompra` es único y se obtiene dentro de la transacción.
- Conflicto de concurrencia devuelve `409`.
- La compra es inmutable: no hay `PUT` ni `DELETE` de compras.
- **No crea lotes, existencias ni movimientos de café terminado.**

Restricciones de base relevantes:

- `CK_Compras_ComprasCafe_PesoInicialKg > 0`.
- `CK_Compras_ComprasCafe_PrecioCargaAplicado > 0`.
- `CK_Compras_ComprasCafe_TotalPagarFormula`:
  `TotalPagar = ValorBase + ValorIncentivos`.
- `UQ_Compras_ComprasCafe_NumeroCompra`.

### 3.2 Secado de compra

**Endpoint:** `POST /api/v1/compras/compras/{id}/secado`
**Permiso:** `Compras.Secado:Crear`
**Respuesta:** `201 Created` con el detalle de la compra.

Request:

```text
fechaRecoleccion, pesoFinalKg, fechaPesajeFinal?, observacion?
```

Reglas actuales:

- La compra debe existir y tener `RequiereSecadoAplicado = true`.
- Se rechaza si ya tiene `Secado` o si el estado es `SecadoCompletado`.
- `fechaRecoleccion` requerida y no futura.
- `pesoFinalKg > 0`, máximo 3 decimales y `<= PesoInicialKg`.
- `fechaPesajeFinal` por defecto hoy; no anterior a recolección ni futura.
- `observacion` máximo 250 caracteres.
- Cálculo:
  `ReduccionKg = round3(PesoInicialKg - PesoFinalKg)`,
  `ReduccionPorcentaje = round4(diferencia / PesoInicialKg * 100)`.
- Crea **una sola fila** `SecadoCompraCafe`, cambia el estado a
  `SecadoCompletado` y agrega el evento `SecadoRegistrado`.
- **No recalcula** valor base, incentivo ni total.
- **No crea movimientos de inventario.**

Restricción de base:

- `UQ_Compras_SecadosCompraCafe_CompraCafeId` (1:1).
- Checks de `PesoFinalKg > 0`, `ReduccionKg >= 0` y porcentaje entre 0 y 100.

### 3.3 Alta de lote de café terminado

**Endpoint:** `POST /api/v1/inventario/lotes`
**Permiso:** `Inventario.Lotes:Crear`
**Respuesta:** `201 Created` con `{ loteCafeId }`.

Request (`CreateLoteCafeRequest`):

```text
codigoLote, fechaProduccion, fechaEnvasado?, fechaVencimiento?,
observacion, variedadCafeId, tipoTuesteCafeId, tipoProcesoCafeId
```

Reglas actuales:

- `codigoLote` se normaliza a mayúsculas, máximo 50 y es único.
- `fechaProduccion` requerida y no futura.
- `fechaEnvasado` opcional y no anterior a producción.
- `fechaVencimiento` la calcula el backend como producción + 3 meses; el valor
  enviado por el cliente no se confía.
- `observacion` obligatoria, máximo 250.
- Variedad, tipo de tueste y tipo de proceso son **obligatorios y activos**.
- El alta crea **solo el lote**; las líneas de ingreso se registran después con
  `POST /api/v1/inventario/lotes/{id}/movimientos`.
- Un lote puede quedar sin existencias hasta que se registre un movimiento.
- No hay consumo de materia prima ni relación con compras.

### 3.4 Movimientos de café terminado

**Endpoints:**

- `GET /api/v1/inventario/lotes/{id}/existencias` (`Inventario.Existencias:Ver`).
- `GET /api/v1/inventario/lotes/{id}/movimientos` (`Inventario.Movimientos:Ver`).
- `POST /api/v1/inventario/lotes/{id}/movimientos`
  (`Inventario.Movimientos:Crear`).

Request:

```text
tipoMovimiento (1 Ingreso, 2 Salida, 3 AjustePositivo, 4 AjusteNegativo),
presentacionCafeId, tipoCafeId, cantidadPaquetes, fechaMovimiento?,
referencia?, observacion?
```

Reglas actuales:

- Un lote `Bloqueado` no admite movimientos.
- `fechaMovimiento` por defecto hoy; no futura ni anterior a la fecha de tueste.
- Presentación y tipo de café deben existir y estar activos.
- `cantidadPaquetes > 0`.
- Ingreso y ajuste positivo crean o incrementan la existencia del SKU
  (presentación + tipo de café).
- Salida y ajuste negativo exigen saldo suficiente en esa existencia.
- Si la presentación cambió de peso unitario, no se puede mezclar con
  existencias históricas del mismo SKU.
- Los ajustes (positivo y negativo) exigen observación.
- `PesoNetoKg = round3(cantidadPaquetes * pesoUnitarioGramos / 1000)`.
- Al quedar en 0 paquetes, un lote `Activo` pasa a `Agotado`; al recuperar
  paquetes, un lote `Agotado` vuelve a `Activo`.
- La operación es transaccional y usa `RowVersion`; conflicto devuelve `409`.
- `referencia` máximo 100; `observacion` máximo 250.
- Los movimientos no se editan ni se eliminan por API.

### 3.5 Ventas

**Endpoint:** `POST /api/v1/ventas/ventas`
**Permiso:** `Ventas.Ventas:Crear`

Request:

```text
clienteId?, fechaVenta?, observacion?,
detalles[{ presentacionCafeId, tipoCafeId, loteCafeId, precioVentaId,
           cantidadPaquetes }]
```

Reglas actuales:

- Al menos un detalle.
- Cliente opcional; si viene, debe existir y estar activo.
- `fechaVenta` no futura.
- Presentación, tipo de café y tarifa deben existir y estar activos.
- La tarifa debe corresponder a la presentación.
- `cantidadPaquetes > 0`.
- `Subtotal = PrecioUnitario * Cantidad`; `Total = suma de subtotales`.
- Para cada detalle, el lote debe existir y estar `Activo`; un lote `Agotado`
  o `Bloqueado` no se puede vender.
- Se valida y descuenta la existencia exacta (lote + presentación + tipo).
- Se registra un movimiento `Salida` con referencia `VENTA-{numeroVenta}`.
- Se actualiza el estado del lote (`Agotado`/`Activo`) y `ActualizadoEn`.
- Toda la venta se ejecuta en una transacción; si un detalle falla, no se
  descuenta nada.
- La venta nace `Registrada` y con entrega `PendientePreparacion`.

### 3.6 Cancelación y anulación de ventas

**Endpoints:**

- `POST /api/v1/ventas/ventas/{id}/cancelar` (`Ventas.Ventas:Cancelar`).
- `POST /api/v1/ventas/ventas/{id}/anular` (`Ventas.Ventas:Anular`).

Reglas actuales:

- Motivo obligatorio, máximo 250 caracteres.
- Solo se puede cancelar/anular una venta `Registrada`.
- No se puede cancelar/anular una venta `Entregada`.
- Se buscan los movimientos `Salida` con referencia `VENTA-{numero}`.
- Por cada salida se restituyen los paquetes y se crea un movimiento
  `AjustePositivo` con referencia:
  - `CANCELACION-VENTA-{numero}` al cancelar.
  - `ANULACION-VENTA-{numero}` al anular.
- Un lote `Agotado` vuelve a `Activo`.
- No se modifican el total, los pagos ni los movimientos históricos de salida.
- Se guardan estado, fecha, usuario y motivo de cancelación/anulación.
- Una venta cancelada/anulada rechaza pagos nuevos y cambios de entrega.

### 3.7 Dashboard

**Endpoints y permisos:**

| Endpoint | Permiso |
| --- | --- |
| `GET /api/v1/dashboard/ventas` | `Ventas.Ventas:Ver` |
| `GET /api/v1/dashboard/compras` | `Compras.Compras:Ver` |
| `GET /api/v1/dashboard/inventario` | `Inventario.Lotes:Ver` + `Inventario.Existencias:Ver` |
| `GET /api/v1/dashboard/inventario/movimientos` | `Inventario.Movimientos:Ver` + `Inventario.Lotes:Ver` |
| `GET /api/v1/dashboard/clientes` | `Ventas.Clientes:Ver` |

Períodos: `7d`, `30d`, `90d`, `mes`; por defecto `30d`. Un código inválido
devuelve `400 ValidationProblem`. El rango es inclusivo y el comparativo es la
ventana inmediatamente anterior de igual duración.

Compras:

- Suma `TotalPagar`, `PesoInicialKg` y cuenta compras del período, sin filtrar
  por estado.
- Agrupa por `TipoCompraNombreAplicado` y top de caficultores.
- **Secado pendiente usa el estado actual, no el peso:** cuenta compras con
  `RequiereSecadoAplicado = true` y `Estado = Registrada`; los kg pendientes son
  el `PesoInicialKg` completo.
- La alerta de secado no está limitada al período.
- Completadas = compras que requieren secado con estado `SecadoCompletado`.
- Porcentaje completado = completadas / (completadas + pendientes).

Inventario:

- Solo existencias de lotes con estado distinto de `Eliminado`.
- Suma paquetes y kg netos actuales.
- Cuenta lotes activos, agotados, bloqueados y bloqueados con stock.
- Vencidos: fecha de vencimiento anterior a hoy y paquetes > 0.
- Por vencer: entre hoy y hoy + 30 días y paquetes > 0.
- Lotes producidos en el período usan `FechaProduccion`, no `CreadoEn`.

Movimientos:

- Filtra por `FechaMovimiento` dentro del período.
- Agrupa por tipo y devuelve los 8 movimientos más recientes.
- Los kg se redondean a 3 decimales.

Ventas:

- Excluye ventas canceladas y anuladas del facturado, cantidades y series.
- Cartera y existencias son fotos actuales, no dependen del período.
- Variación nula cuando no hay base anterior (`Sin comparación`).

---

## 4. Cobertura de pruebas existente

La cobertura actual ya protege los comportamientos críticos. No se reescribió
ninguna prueba existente.

| Área | Archivos principales | Qué protegen |
| --- | --- | --- |
| Compras — modelo | `ComprasCafeModelTests.cs` | Fórmulas, redondeos, mapeo de tablas/índices/constraints, persistencia de compra + incentivo único + secado + eventos. |
| Compras — servicio | `ComprasCafeServiceTests.cs` | Valores e incentivo único, validaciones, secado único, pago congelado, snapshots, conflicto de concurrencia. |
| Compras — endpoints | `ComprasCafeEndpointTests.cs` | CRUD de caficultores/catálogos, creación, filtros, detalle, secado, permisos, endpoints de precios retirados. |
| Inventario — modelo | `InventarioCafeModelTests.cs` | Lote, existencias y cantidades independientes por presentación/tipo. |
| Inventario — servicio | `InventarioCafeServiceTests.cs` | Conflicto de concurrencia al registrar movimiento. |
| Inventario — endpoints | `InventarioCafeEndpointTests.cs` | Lotes, ingresos acumulados, salidas, ajustes, catálogos inactivos, fechas, bloqueos, permisos, CSRF. |
| Ventas — endpoints | `VentasEndpointTests.cs` | Creación, stock insuficiente, FIFO entre lotes, fallo parcial sin descuento, cancelación/anulación, permisos y motivos. |
| Ventas — cancelación | `VentaCancelacionTests.cs` | Restitución de stock, estados, pagos históricos, entrega bloqueada, lote bloqueado. |
| Ventas — SQL | `VentaCancelacionSqlTests.cs`, `VentaConcurrenciaSqlTests.cs` | Concurrencia real: una sola cancelación/anulación gana, pagos y cancelación consistentes. |
| Dashboard | `Dashboard*EndpointTests.cs`, `DashboardPeriodoTests.cs` | Períodos, KPIs, series, vencimientos, exclusión de eliminados, permisos y redondeos. |
| Portal | `src/tests/compras-*.test.ts`, `inventario-*.test.ts`, `ventas.test.ts`, `dashboard-*.test.ts` | Fórmulas espejo, validaciones, payloads, filtros, estados, alertas, permisos y navegación. |

### Prueba de caracterización agregada

Se agregó **una** prueba en `ComprasCafeModelTests.cs`:

```text
Model_RegistrarCompraYSecado_NoCreaInventarioDeCafeTerminado
```

Verifica que registrar una compra y su secado:

- no crea `LotesCafeTerminado`;
- no crea `LotesCafeExistencias`;
- no crea `MovimientosLoteCafe`;
- no altera el `TotalPagar` congelado.

Motivo: es el contrato que el manual describe como “las compras no crean
existencias”. La prueba protege el límite actual y seguirá siendo válida en
Fase 2, porque el inventario de materia prima será una entidad distinta del
inventario de café terminado.

---

## 5. Puntos exactos donde el manual contradice el objetivo

Archivo: `DOCS/MANUAL_USUARIO_SISTEMA.md`.

| Línea | Texto / idea actual | Contradicción con el plan | Fase que debe corregirlo |
| --- | --- | --- | --- |
| 38 | “las compras … no crean existencias de café verde” | Fase 2 crea inventario de materia prima por compra y su ledger. | 2 |
| 108 | “Las compras de café no crean existencias de café verde en Inventario.” | Misma contradicción: la compra pasará a tener saldo disponible. | 2 |
| 150 | El secado se permite “solo una vez por compra”. | Pasa a ser 1:N por etapas. | 2 |
| 203 | Variedad, tueste y “tipo de proceso” son atributos del lote. | El tipo de proceso se fusiona en `TipoCompraCafe` y se deriva del consumo. | 1 y 3 |
| 221 | El secado registra un peso final y una reducción. | Debe registrar `PesoEntradaKg` y varias etapas por porción. | 2 |
| 347–348 | El Dashboard no muestra café verde “porque las compras no crean existencias”. | Fase 5 agrega KPIs de materia prima. | 5 |
| 538 | La tabla de lotes muestra “tipo de proceso”. | El proceso del lote se deriva de las compras consumidas. | 1 y 3 |
| 580 | Al crear lote se selecciona “tipo de proceso”. | El lote nuevo ya no selecciona proceso; consume materia prima. | 3 |
| 769 | “Las compras … no crean existencias de café verde ni modifican el inventario de café terminado.” | La primera mitad cambia; la segunda sigue siendo cierta. | 2 |
| 873 | “La única operación posterior permitida es registrar el secado.” | Se agregan ajustes de inventario y consulta de movimientos. | 2 |
| 900 | “El secado se registra una sola vez por compra.” | Pasa a etapas múltiples. | 2 |
| 909 | “La trazabilidad no crea movimientos de inventario.” | El ledger de materia prima es parte de la trazabilidad. | 2 |
| 1005 | “las compras … no crean existencias de café verde”. | Igual que línea 108. | 2 |
| 1011 | Las compras “solo admiten el registro de secado”. | Se agregan ajustes y consumo desde lotes. | 2 y 3 |
| 1045 | Glosario: secado = “registro de peso final y reducción”. | Debe describir etapas, peso de entrada y liberación de saldo. | 2 |

---

## 6. Datos de referencia de la base actual

Consulta ejecutada con `DOCS/LINEA-BASE-AUDITORIA.sql`, en modo de solo lectura
(`ApplicationIntent=ReadOnly`, `READ UNCOMMITTED`, únicamente `SELECT`).
Base: `proyectcoffee.dev` (Azure SQL de desarrollo).

| Métrica | Valor |
| --- | --- |
| Tablas de usuario | 32 |
| Compras | 2 |
| Kg comprados | 145.000 |
| Valor base total | 2.494.000 |
| Valor incentivos total | 278.900 |
| Total a pagar | 2.772.900 |
| Compras que requieren secado | 1 |
| Compras en estado Registrada | 1 |
| Compras en estado SecadoCompletado | 1 |
| Secados | 1 |
| Kg de peso final secado | 70.000 |
| Kg de reducción | 50.000 |
| Compras con secado inconsistente | 0 |
| Tipos de compra | 3 (3 activos) |
| Tipos de proceso | 3 (3 activos) |
| Variedades | 2 (2 activas) |
| Tipos de tueste | 3 (3 activos) |
| Presentaciones | 4 (4 activas) |
| Lotes de café terminado | 6 (6 activos, 0 agotados, 0 bloqueados, 0 eliminados) |
| Lotes sin tipo de proceso | 5 de 6 |
| Lotes sin variedad | 5 de 6 |
| Existencias | 14 |
| Paquetes en existencia | 79 |
| Kg netos en existencia | 34.710 |
| Movimientos tipo Ingreso | 14 movimientos / 105 paquetes / 43.866 kg |
| Movimientos tipo Salida | 16 movimientos / 36 paquetes / 12.672 kg |
| Movimientos tipo AjustePositivo | 6 movimientos / 12 paquetes / 4.220 kg |
| Movimientos tipo AjusteNegativo | 2 movimientos / 2 paquetes / 0.704 kg |
| Ventas registradas | 10 / 709.000 |
| Ventas canceladas | 1 / 159.000 |
| Pagos registrados | 5 / 213.000 |
| Lotes con ventas o movimientos | 4 |
| Movimientos de venta | 16 |
| Movimientos de cancelación | 2 |
| Movimientos de anulación | 0 |
| Roles | 3 |
| Permisos asignados | 76 |
| Permisos `Inventario.Variedades` | 4 |
| Permisos `Inventario.TiposProceso` | 4 |
| Permisos `Compras.Compras` | 2 |
| Lotes con proceso inexistente (FK lógica rota) | 0 |
| Compras con total inconsistente | 0 |

### 6.1 Catálogos actuales y mapeo hacia `TipoCompraCafe`

`Compras.TiposCompraCafe`:

| Código | Nombre | Requiere secado | % carga |
| --- | --- | --- | --- |
| LVD | Lavado | Sí | 50.0000 |
| ORD | Oreado | Sí | 55.0000 |
| SCO | Seco | No | 100.0000 |

`Inventario.TiposProcesoCafe` y su equivalencia actual:

| Código | Nombre | Equivalente en `TiposCompraCafe` |
| --- | --- | --- |
| HNY | Honey | **No existe** |
| LVD | Lavado | LVD |
| NTL | Natural | **No existe** |

Esto es un riesgo directo para la Fase 1: 2 de 3 tipos de proceso no tienen
equivalente por código ni por nombre.

### 6.2 Proyección de referencia para el backfill de Fase 2

Detalle de las dos compras existentes:

| Compra | Kg iniciales | Requiere secado | Peso final | Estado | Total a pagar |
| --- | --- | --- | --- | --- | --- |
| 1 | 25.000 | No | — | Registrada | 442.500 |
| 2 | 120.000 | Sí | 70.000 | SecadoCompletado | 2.330.400 |

Esta sección es una **proyección**, no un dato actual:

- Compra sin secado: 25.000 kg → saldo inicial 25.000 kg.
- Compra con secado completado: `PesoFinalKg` 70.000 kg → saldo inicial
  70.000 kg.
- Saldo total esperado tras el backfill: **95.000 kg**.
- `PesoConsumidoKg` esperado: **0** en todas las compras.
- `PesoEntradaKg` del único secado histórico: **120.000 kg** (el peso inicial
  de la compra), con pendiente 0.
- No hay compras con estado inconsistente que obliguen a inventar pesos.

---

## 7. Riesgos detectados

1. **Mapeo incompleto de tipos de proceso (alto).**
   `HNY` y `NTL` no existen en `TiposCompraCafe`. La Fase 1 debe insertarlos con
   valores seguros y dejar reporte de mapeo; no se puede asumir equivalencia por
   nombre.

2. **Lotes históricos sin proceso ni variedad (alto).**
   5 de 6 lotes no tienen `TipoProcesoCafeId` ni `VariedadCafeId`. No hay datos
   para derivar su proceso o variedad. La UI y la regularización deben mostrar
   “No especificado” y no inventar valores.

3. **Secado 1:1 y código acoplado (alto).**
   `CompraCafe.Secado` es una referencia única y la base tiene un índice único
   por compra. Pasar a 1:N exige cambiar entidad, navegaciones, DTOs, consultas,
   UI, constraint e índice. Cualquier lectura que asuma un solo secado se rompe.

4. **Dashboard de secado pendiente usa el estado, no el peso (alto).**
   Hoy “pendiente” = `Estado = Registrada` y los kg pendientes = peso inicial
   completo. Con secado por etapas esto será incorrecto. Existe una prueba que
   fija el comportamiento actual
   (`ComprasDashboard_SecadoPendienteFueraDelPeriodo_SigueEnLaAlerta`); deberá
   actualizarse de forma consciente en Fase 2, no por accidente.

5. **Bloqueo de lotes históricos con impacto operativo (alto).**
   Los 6 lotes actuales no tienen trazabilidad de materia prima. 4 de ellos ya
   tienen ventas o movimientos y hay 10 ventas registradas. Bloquear todos los
   lotes sin regularizar en Fase 4 afectará operación real; se necesita reporte
   previo, bandera de configuración y plan de regularización.

6. **Duplicidad de catálogos (medio).**
   `TipoCompraCafe` y `TipoProcesoCafe` siguen separados. El lote usa el segundo
   y la compra el primero; los códigos ya divergen (`HNY`/`NTL` vs
   `LVD`/`ORD`/`SCO`).

7. **Dependencia del script idempotente (medio).**
   `MigrationScriptTests` exige que `tools/sqlserver-migrate-current.sql`
   contenga todas las migraciones. Cualquier migración nueva de Fase 1+ debe
   regenerar el script en el mismo cambio.

8. **Pruebas SQL dependen de una base local (medio).**
   La suite de integración usa `ProyectoCafe_IntegrationTests` en `localhost`.
   Si el entorno de CI no la tiene, esas pruebas fallan. En esta ejecución
   pasaron las 260 pruebas, incluida la colección `SqlIntegration`.

9. **Secreto de conexión en el entorno (medio).**
   `Database__ConnectionString` está definida en el entorno y contiene
   credenciales. No debe imprimirse, registrarse en logs ni commitearse. En este
   documento solo se reporta el nombre de la base.

10. **Deriva entre manual y configuración (bajo).**
    El manual indica Oreado al 50 %, pero la base tiene `ORD` al 55 %. Es una
    decisión de negocio que debe confirmarse antes de tocar catálogos; esta fase
    no modifica datos.

11. **Lint de Next.js obsoleto (bajo).**
    `next lint` funciona hoy pero se retirará en Next.js 16. No bloquea la
    iniciativa; conviene migrar al CLI de ESLint en una tarea separada.

12. **Cambios de contrato de API (medio).**
    Las fases 1–4 retiran o cambian campos y endpoints. El Portal debe
    actualizarse en la misma fase; no hay clientes externos conocidos, pero sí
    pruebas de contrato que deben ajustarse de forma explícita.

---

## 8. Contratos que no se deben romper en las siguientes fases

1. **Liquidación:** fórmula, constante de 125 kg, incentivo único sin cascada y
   redondeo `AwayFromZero` a 2 decimales.
2. **Pago congelado:** el secado, los ajustes y el consumo de materia prima no
   recalculan `ValorBase`, `ValorIncentivos` ni `TotalPagar`.
3. **Inmutabilidad de compras:** no se editan ni se eliminan; los cambios
   posteriores son eventos/movimientos auditables.
4. **Snapshots de compra:** nombres, identificación, tipo, precio y parámetros
   aplicados se conservan aunque cambien los catálogos.
5. **Numeración única:** `NumeroCompra` y `CodigoLote` siguen siendo únicos.
6. **Inventario terminado:** las compras y su materia prima no deben crear ni
   modificar lotes, existencias o movimientos de café terminado.
7. **Movimientos:** los cuatro tipos actuales, sus ids y la fórmula de peso neto
   se conservan; las ventas siguen generando `Salida` con `VENTA-{n}`.
8. **Ventas:** descuento atómico, rechazo por stock insuficiente y lote no
   activo, y fallo total sin descuento parcial.
9. **Cancelación/anulación:** motivo obligatorio, prohibición sobre ventas
   entregadas, restitución con `AjustePositivo` y referencias
   `CANCELACION-VENTA-{n}` / `ANULACION-VENTA-{n}`.
10. **Dashboard:** períodos, semántica de rango inclusivo, exclusión de ventas
    canceladas/anuladas y de lotes eliminados, y permisos por sección.
11. **Permisos actuales:** los módulos y acciones existentes siguen siendo la
    base; los cortes de Fase 1/4 deben migrar `RolesPermisos`, no solo el código.
12. **Nombres de contrato JSON:** los DTOs actuales del Portal dependen de los
    nombres exactos (`pesoInicialKg`, `precioCarga`, `requiereSecadoAplicado`,
    `tipoProcesoCafeId`, etc.).
13. **Esquema y constraints actuales:** no se deben relajar los checks de pesos,
    montos, unicidad ni los `RowVersion` de concurrencia.

---

## 9. Consultas de auditoría preparadas

El archivo `DOCS/LINEA-BASE-AUDITORIA.sql` contiene 16 consultas de solo
lectura para repetir esta línea base:

- contexto de la base;
- compras, pesos, montos y estados;
- secados y compras inconsistentes;
- catálogos;
- lotes por estado y campos nulos;
- existencias y kg netos;
- movimientos por tipo;
- ventas y pagos;
- FKs lógicas rotas;
- lotes con ventas/movimientos;
- permisos actuales;
- consistencia de `TotalPagar`;
- muestra de compras recientes.

No contiene `INSERT`, `UPDATE`, `DELETE`, `ALTER`, `DROP`, `MERGE` ni comandos
de migración. Puede ejecutarse con cualquier cliente SQL con permisos de
lectura. Ejemplo:

```powershell
sqlcmd -S <servidor> -d <base> -U <usuario> -i DOCS/LINEA-BASE-AUDITORIA.sql
```

Para una copia local:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d ProyectoCafe.Dev -E -i DOCS/LINEA-BASE-AUDITORIA.sql
```

---

## 10. Cierre de la Fase 0

- Build Release con `-warnaserror`: correcto.
- `dotnet test`: 260 superadas, 0 fallos.
- Portal: lint, type-check, test y build correctos; 205 pruebas superadas.
- Datos de referencia capturados en modo de solo lectura.
- Contratos actuales documentados.
- Contradicciones del manual identificadas por línea.
- Una prueba de caracterización agregada; ninguna prueba existente reescrita.
- Sin cambios productivos, sin migraciones y sin modificaciones a la base de la
  aplicación. La suite de integración escribió únicamente en su base local
  autorizada `ProyectoCafe_IntegrationTests`.

**No se avanza a la Fase 1 en esta sesión.**
