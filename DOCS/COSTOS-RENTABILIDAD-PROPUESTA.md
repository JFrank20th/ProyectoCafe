# Costos y rentabilidad por lote de café tostado — Propuesta funcional y técnica

> **Estado:** propuesta previa a la implementación. Este documento no modifica código.
> **Prompts de implementación:** [`PROMPTS-COSTOS-RENTABILIDAD-LOTES.md`](PROMPTS-COSTOS-RENTABILIDAD-LOTES.md).
> **Alcance:** módulos Compras de café, Café tostado (Inventario), Ventas y un nuevo módulo de Costos.
> **Moneda:** COP. **Impuestos:** no se modelan IVA ni retenciones en esta iniciativa.

---

## 1. Resumen ejecutivo

ProyectoCafe ya tiene trazabilidad física completa: una compra de materia prima entra a
un inventario por compra, un lote de café tostado consume una o varias compras y las
ventas descuentan existencias por lote, presentación y tipo de café. Lo que no existe es
la **trazabilidad económica**: hoy no se registran maquila, empaque, etiquetas,
transporte, selección ni comisión, y la venta no guarda de qué lote salió cada línea ni
cuánto costó producirla.

La propuesta agrega un **libro de costos por lote** (ledger), un **catálogo configurable
de conceptos y tarifas con vigencia**, la **distribución automática del costo a cada
presentación**, el **snapshot del costo al momento de vender** y la **comisión por
vendedor** calculada y congelada en la misma transacción de la venta. Con eso se puede
responder, sin recálculos históricos ambiguos:

- ¿Cuánto costó producir el lote y cada presentación?
- ¿Cuánto de ese costo es materia prima y cuánto son otros costos?
- ¿Cuánto se vendió, cuánto queda y cuánto se ganó realmente?
- ¿Cuál es la utilidad bruta y la utilidad neta después de comisión?
- ¿Qué concepto está destruyendo el margen?
- ¿Qué pasaría con el margen si se sube o baja el precio?

### Decisiones ya acordadas

| Tema | Decisión |
| --- | --- |
| Vendedor y comisión | Catálogo de vendedores con reglas de comisión. Una venta tiene un vendedor y una comisión congelada. |
| Datos históricos | Los lotes y ventas anteriores a la implantación **no se recalculan**. Se muestran como "sin costeo" y se excluyen de márgenes para no falsear indicadores. |
| Lote en la venta | Cada línea de venta guarda `LoteCafeId` y el costo aplicado. Se modifica el formulario de venta. |
| Impuestos y moneda | Solo COP, sin IVA. El costo es el valor pagado. |

### Qué se reutiliza

- `Compras.TotalPagar` como costo real de materia prima (incluye incentivos; no se vuelve a sumar).
- `Compras.MovimientosInventarioCompraCafe` para saber qué compra y cuántos kg consumió cada lote.
- `Compras.SecadosCompraCafe` para obtener el peso seco y el costo por kg real.
- `Inventario.LotesCafeExistencias` y `MovimientosLoteCafe` para producción, ventas y ajustes.
- `Ventas.PreciosVenta` y `VentaDetalles.PrecioUnitario` para ingresos reales.
- Patrón de snapshots (`*Aplicado`) ya usado en Compras.
- Patrón de servicios, repositorios, DTOs, endpoints, permisos, i18n y pruebas existente.

### Qué se agrega

- Esquema `Costos` con conceptos, tarifas, parámetros y ledger de costos por lote.
- Catálogo de vendedores y reglas de comisión en `Ventas`.
- Snapshot de costo y lote en `Ventas.VentaDetalles`.
- Comisión por venta con estado de pago y anulación.
- Reportes de costo unitario, estimado vs real, rentabilidad por lote/presentación y alertas.
- Pantallas de configuración, hoja de costos del lote, dashboard de rentabilidad y simulador.

---

## 2. Análisis del estado actual

### 2.1 Flujo físico vigente

```mermaid
flowchart LR
    C[Compra de café al caficultor] --> S[Secado / peso final]
    S --> I[Inventario de materia prima por compra]
    I --> L[Lote de café tostado]
    L --> E[Existencias por presentación y tipo]
    E --> V[Venta]
    V --> M[Movimiento de salida]
```

El flujo ya es transaccional y auditable:

1. **Compras de café** registra precio de carga, porcentaje del tipo, incentivo y
   `TotalPagar`. El secado es único y editable hasta marcarse completo.
2. **Inventario de materia prima** descuenta kg por compra y registra
   `ConsumoLote` / `ReversaConsumo`.
3. **Café tostado** crea el lote, consume una o varias compras, calcula mezcla y
   rendimiento, y genera existencias por presentación y tipo de café.
4. **Ventas** descuenta paquetes por lote/presentación/tipo, registra movimientos y
   permite cancelar o anular con reversa.
5. **Dashboard** agrega ventas, compras, inventario y clientes, pero no costos ni margen.

### 2.2 Entidades relevantes

| Entidad | Rol actual | Datos de costo disponibles |
| --- | --- | --- |
| `Compras.CompraCafe` | Compra de materia prima | `TotalPagar`, `PesoInicialKg`, `ValorBase`, `ValorIncentivos` |
| `Compras.SecadoCompraCafe` | Peso final del secado | `PesoFinalKg`, `ReduccionKg`, `Completo` |
| `Compras.InventarioCompraCafe` | Saldo por compra | `PesoDisponibleKg`, `PesoConsumidoKg` |
| `Compras.MovimientoInventarioCompraCafe` | Ledger de materia prima | `LoteCafeId`, `PesoKg`, tipo de movimiento |
| `Inventario.LoteCafeTerminado` | Lote producido | `PesoMateriaPrimaKg`, `PesoProducidoKg`, `EsMezcla` |
| `Inventario.LoteCafeExistencia` | SKU del lote | `PresentacionCafeId`, `TipoCafeId`, `CantidadPaquetes`, `PesoUnitarioGramos` |
| `Inventario.MovimientoLoteCafe` | Producción, venta, ajustes | `TipoMovimiento`, `OrigenMovimiento`, `CantidadPaquetes`, `PesoNetoKg` |
| `Ventas.Venta` | Venta | `Total`, estados, pagos |
| `Ventas.VentaDetalle` | Línea vendida | `PresentacionCafeId`, `TipoCafeId`, `CantidadPaquetes`, `PrecioUnitario`, `Subtotal` |
| `Ventas.PrecioVenta` | Tarifa de venta | `Precio` por presentación |

### 2.3 Brechas identificadas

1. **No hay costos de producción distintos de la materia prima.** Maquila, empaque,
   etiquetas, transporte, selección, servicios y mano de obra no se registran.
2. **No hay costo por lote ni por presentación.** El sistema conoce kg y paquetes, pero
   no cuánto costó cada unidad.
3. **No hay estimado vs real.** No existe presupuesto de costos antes de producir ni
   comparación contra facturas o pagos reales.
4. **No hay vendedor ni comisión.** `Venta` no tiene vendedor; no se puede calcular ni
   pagar comisión.
5. **La venta no guarda el lote en la línea.** `CreateVentaDetalleRequest` recibe
   `LoteCafeId`, pero `VentaDetalle` no lo persiste; el vínculo solo se reconstruye por
   la referencia `VENTA-{numero}` del movimiento. Es frágil y no permite congelar costo.
6. **No hay distribución de costos compartidos.** Los costos del lote no se reparten
   entre 250 g, 454 g, 2.500 g u otras presentaciones.
7. **No hay reportes de margen ni alertas.** El Dashboard actual no calcula utilidad.
8. **No hay historial de tarifas.** Cambiar un precio de maquila o empaque alteraría
   cualquier cálculo retrospectivo si no se congela.
9. **No hay control de duplicados.** Nada impide registrar dos veces el costo de la misma
   compra consumida o dos comisiones para la misma venta.
10. **No hay separación producción/comercialización.** La comisión y otros gastos de
    venta no existen como concepto separado.

---

## 3. Principios de diseño

1. **Un solo origen por cálculo.** Las fórmulas viven en `Domain/Rules` y las usan
   Application, API y pruebas. No se duplican en el Portal.
2. **Ledger inmutable.** Cada costo es una fila con snapshot de concepto, tarifa y base.
   Corregir no borra: agrega un ajuste relacionado.
3. **Snapshot al vender.** La línea de venta guarda el costo aplicado. Cambiar costos
   después no altera la utilidad histórica de lo vendido.
4. **Trazabilidad por movimiento.** El costo de materia prima se genera por cada
   `ConsumoLote`, con unicidad por movimiento. Así un lote con varias compras queda
   exactamente costeado y sin duplicados.
5. **Producción y comercialización separadas.** El costo de producción se calcula por
   lote; la comisión y los gastos de venta se restan después para obtener utilidad neta.
6. **Configurable sin código.** Conceptos, bases, métodos de distribución, tarifas,
   vigencias y parámetros se administran desde el Portal.
7. **Histórico protegido.** Lotes y ventas previos a `FechaInicioCosteo` no se
   recalculan; se informan como "sin costeo" y se muestra la cobertura de datos.
8. **Redondeo explícito.** Moneda a 2 decimales, kg a 3, porcentajes a 4, costo unitario
   a 6. El residual de distribución se asigna al SKU de mayor monto.
9. **Idempotencia.** Generar costos dos veces no duplica filas; las restricciones únicas
   lo garantizan.
10. **Deny-by-default.** Todo endpoint nuevo exige permiso; el Portal oculta lo que el
    usuario no puede ver.

---

## 4. Modelo de datos propuesto

### 4.1 Diagrama de relaciones

```mermaid
erDiagram
    COMPRA_CAFE ||--|| INVENTARIO_COMPRA : "saldo"
    COMPRA_CAFE ||--o{ MOVIMIENTO_INVENTARIO : "ledger"
    COMPRA_CAFE ||--o| SECADO_COMPRA : "peso final"
    LOTE_CAFE ||--o{ MOVIMIENTO_INVENTARIO : "consume"
    LOTE_CAFE ||--o{ LOTE_EXISTENCIA : "produce"
    LOTE_EXISTENCIA ||--o{ MOVIMIENTO_LOTE : "mueve"
    LOTE_CAFE ||--o{ COSTO_LOTE : "costea"
    CONCEPTO_COSTO ||--o{ TARIFA_CONCEPTO : "tarifa"
    CONCEPTO_COSTO ||--o{ COSTO_LOTE : "clasifica"
    COSTO_LOTE }o--o| PRESENTACION_CAFE : "directo"
    COSTO_LOTE }o--o| TIPO_CAFE : "directo"
    LOTE_CAFE ||--o{ VENTA_DETALLE : "vende"
    VENTA ||--o{ VENTA_DETALLE : "contiene"
    VENDEDOR ||--o{ VENTA : "realiza"
    REGLA_COMISION ||--o{ VENDEDOR : "asigna"
    VENTA ||--|| COMISION_VENTA : "comisiona"
```

### 4.2 Esquema `Costos`

#### `Costos.ConceptosCosto`

Catálogo de conceptos. `MATERIA_PRIMA` es un concepto de sistema, no editable ni
eliminable; su costo se genera automáticamente desde los consumos.

| Campo | Tipo | Regla |
| --- | --- | --- |
| `ConceptoCostoId` | int PK | identity |
| `Codigo` | varchar(50) | único, mayúsculas |
| `Nombre` | varchar(150) | requerido |
| `Descripcion` | varchar(500) | opcional |
| `Etapa` | tinyint | `Produccion=1`, `Comercializacion=2` |
| `Categoria` | tinyint | MateriaPrima, Maquila, Empaque, Etiqueta, Transporte, Seleccion, ManoObra, Servicio, Administrativo, Financiero, Otro |
| `BaseCalculo` | tinyint | ver 6.3 |
| `MetodoDistribucion` | tinyint | ver 6.5 |
| `RequierePresentacion` | bit | empaque/etiqueta por tamaño |
| `GeneraEstimadoAutomatico` | bit | crea estimado al nacer el lote |
| `EsSistema` | bit | protege `MATERIA_PRIMA` |
| `Estado` | tinyint | Activo, Inactivo, Eliminado |
| `Orden` | int | orden visual |
| `CreadoEn` / `ActualizadoEn` | datetime2 | auditoría |
| `RowVersion` | rowversion | concurrencia |

#### `Costos.TarifasConcepto`

Historial de tarifas. Una tarifa nueva cierra la anterior; nunca se sobrescribe el
pasado.

| Campo | Tipo | Regla |
| --- | --- | --- |
| `TarifaConceptoId` | int PK | identity |
| `ConceptoCostoId` | int FK | requerido |
| `PresentacionCafeId` | int FK nullable | obligatorio si `RequierePresentacion` |
| `Valor` | decimal(18,4) | >= 0; porcentaje <= 100 |
| `PorcentajeDesperdicio` | decimal(9,4) | 0–100, default 0 |
| `VigenteDesde` | date | requerido |
| `VigenteHasta` | date nullable | >= `VigenteDesde` |
| `Estado` | tinyint | Activa, Inactiva |
| `Observacion` | varchar(250) | opcional |
| `CreadoEn` / `RowVersion` | | |

Reglas:

- No se solapan tarifas activas del mismo concepto y presentación.
- Al crear una tarifa con fecha posterior, la vigente se cierra el día anterior.
- El costo guarda `TarifaAplicada`, `PorcentajeDesperdicioAplicado` y el nombre/código
  del concepto; cambiar la tarifa después no altera filas históricas.

#### `Costos.ParametrosCosteo`

Fila única (`ParametroCosteoId = 1`).

| Campo | Tipo | Default | Uso |
| --- | --- | --- | --- |
| `MargenObjetivoPorcentaje` | decimal(9,4) | 30 | alerta de margen bajo |
| `DiasAlertaCostoPendiente` | int | 7 | lote sin costos completos |
| `UmbralVariacionPorcentaje` | decimal(9,4) | 10 | alerta estimado vs real |
| `FechaInicioCosteo` | date | fecha de migración | excluye históricos de alertas/márgenes |

#### `Costos.CostosLote` (ledger)

| Campo | Tipo | Regla |
| --- | --- | --- |
| `CostoLoteId` | int PK | identity |
| `LoteCafeId` | int FK | requerido |
| `ConceptoCostoId` | int FK | requerido |
| `PresentacionCafeId` | int FK nullable | costo directo a presentación |
| `TipoCafeId` | int FK nullable | costo directo a tipo (opcional) |
| `EtapaAplicada` | tinyint | snapshot |
| `CategoriaAplicada` | tinyint | snapshot |
| `ConceptoCodigoAplicado` | varchar(50) | snapshot |
| `ConceptoNombreAplicado` | varchar(150) | snapshot |
| `TipoCosteo` | tinyint | `Estimado=1`, `Real=2`, `Ajuste=3` |
| `OrigenCosto` | tinyint | `MateriaPrimaAutomatica=1`, `EstimadoAutomatico=2`, `Manual=3`, `Ajuste=4` |
| `MovimientoInventarioCompraCafeId` | int FK nullable | único cuando no es nulo |
| `CostoRelacionadoId` | int FK nullable | ajuste sobre otra fila |
| `BaseCantidad` | decimal(18,3) nullable | kg o unidades |
| `TarifaAplicada` | decimal(18,4) nullable | snapshot |
| `PorcentajeDesperdicioAplicado` | decimal(9,4) | snapshot, default 0 |
| `Monto` | decimal(18,2) | producción/real >= 0; ajuste <> 0 |
| `FechaCosto` | date | fecha del gasto |
| `EstadoCosto` | tinyint | Activo, Anulado |
| `ProveedorNombre` | varchar(150) | opcional, para facturas de maquila/servicios |
| `ReferenciaDocumento` | varchar(100) | opcional, número de factura o soporte |
| `Observacion` | varchar(250) | opcional |
| `UsuarioId` | int FK nullable | auditoría |
| `CreadoEn` / `ActualizadoEn` / `RowVersion` | | |

Restricciones clave:

- `UQ_Costos_CostosLote_MovimientoMateriaPrima` único filtrado en
  `MovimientoInventarioCompraCafeId` cuando no es nulo: evita duplicar materia prima.
- `UQ_Costos_CostosLote_Estimado` único filtrado en
  (`LoteCafeId`, `ConceptoCostoId`, `PresentacionCafeId`, `TipoCafeId`) cuando
  `TipoCosteo = 1` y `EstadoCosto = 1`: un estimado por concepto/SKU.
- Índices por `LoteCafeId`, `ConceptoCostoId`, `PresentacionCafeId + TipoCafeId`.

### 4.3 Esquema `Ventas`

#### `Ventas.Vendedores`

| Campo | Tipo | Regla |
| --- | --- | --- |
| `VendedorId` | int PK | identity |
| `Nombre` | varchar(150) | requerido |
| `Documento` | varchar(30) | opcional |
| `UsuarioId` | int FK nullable | vínculo opcional con usuario |
| `ReglaComisionId` | int FK nullable | regla vigente asignada |
| `Estado` | tinyint | Activo, Inactivo, Eliminado |
| `CreadoEn` / `ActualizadoEn` / `RowVersion` | | |

#### `Ventas.ReglasComision`

| Campo | Tipo | Regla |
| --- | --- | --- |
| `ReglaComisionId` | int PK | identity |
| `Nombre` | varchar(150) | requerido |
| `Modalidad` | tinyint | `PorcentajeVenta=1`, `ValorFijoPorVenta=2`, `ValorFijoPorUnidad=3`, `PorcentajeUtilidad=4` |
| `Valor` | decimal(18,4) | >= 0; porcentaje <= 100 |
| `VigenteDesde` | date | requerido |
| `VigenteHasta` | date nullable | >= desde |
| `Estado` | tinyint | Activa, Inactiva, Eliminada |
| `Observacion` | varchar(250) | opcional |
| `CreadoEn` / `RowVersion` | | |

#### `Ventas.ComisionesVenta`

| Campo | Tipo | Regla |
| --- | --- | --- |
| `ComisionVentaId` | int PK | identity |
| `VentaId` | int FK | **único**; una comisión por venta |
| `VendedorId` | int FK | requerido |
| `ReglaComisionId` | int FK nullable | snapshot de la regla |
| `VendedorNombreAplicado` | varchar(150) | snapshot |
| `ModalidadAplicada` | tinyint | snapshot |
| `ValorAplicado` | decimal(18,4) | snapshot |
| `BaseCalculo` | decimal(18,2) | venta, utilidad o unidades |
| `Monto` | decimal(18,2) | >= 0 |
| `EstadoComision` | tinyint | Pendiente, Pagada, Anulada |
| `FechaCalculo` | datetime2 | requerido |
| `FechaPago` | date nullable | al marcar pagada |
| `ReferenciaPago` | varchar(100) | opcional |
| `AnuladaEn` | datetime2 nullable | cancelación/anulación |
| `MotivoAnulacion` | varchar(250) | opcional |
| `UsuarioId` | int FK nullable | auditoría |
| `Observacion` | varchar(250) | opcional |
| `CreadoEn` / `ActualizadoEn` / `RowVersion` | | |

### 4.4 Cambios a entidades existentes

#### `Ventas.Venta`

- Agregar `VendedorId int?` + navegación `Vendedor`.
- Agregar navegación `ComisionVenta?`.
- Las ventas históricas quedan con `VendedorId = null` y sin comisión.

#### `Ventas.VentaDetalle`

- Agregar `LoteCafeId int?` + navegación `LoteCafe`.
- Agregar snapshots:
  - `CostoUnitarioMateriaPrimaAplicado decimal(18,6)?`
  - `CostoUnitarioProduccionAplicado decimal(18,6)?`
  - `CostoMateriaPrimaTotalAplicado decimal(18,2)?`
  - `CostoProduccionTotalAplicado decimal(18,2)?`
  - `TipoCosteoAplicado tinyint?` (`Estimado=1`, `Real=2`, `SinCosto=3`, `Mixto=4`).
- Índice por `LoteCafeId`.
- Las ventas históricas quedan con estos campos en `null`.

#### Sin cambios

- `CompraCafe`, `SecadoCompraCafe`, `InventarioCompraCafe`,
  `MovimientoInventarioCompraCafe`, `LoteCafeTerminado`, `LoteCafeExistencia`,
  `MovimientoLoteCafe`, `PrecioVenta`, `PresentacionCafe`, `TipoCafe`.

No se duplica el costo de materia prima: `CompraCafe.TotalPagar` ya incluye incentivos.

### 4.5 Enumeraciones

```text
EtapaCosto: Produccion=1, Comercializacion=2
CategoriaCosto: MateriaPrima=1, Maquila=2, Empaque=3, Etiqueta=4, Transporte=5,
                Seleccion=6, ManoObra=7, Servicio=8, Administrativo=9,
                Financiero=10, Otro=99
BaseCalculoConcepto: FijoPorLote=1, PorKgMateriaPrima=2, PorKgProducido=3,
                     PorUnidadEmpacada=4, PorcentajeCostoMateriaPrima=5,
                     PorcentajeVenta=6, Manual=7
MetodoDistribucionCosto: PorKgNeto=1, PorUnidades=2, PorValorVenta=3,
                         PartesIguales=4, DirectoPresentacion=5, NoDistribuir=6
TipoCosteo: Estimado=1, Real=2, Ajuste=3
TipoCosteoAplicado: Estimado=1, Real=2, SinCosto=3, Mixto=4
OrigenCosto: MateriaPrimaAutomatica=1, EstimadoAutomatico=2, Manual=3, Ajuste=4
EstadoCosto: Activo=1, Anulado=2
ModalidadComision: PorcentajeVenta=1, ValorFijoPorVenta=2,
                   ValorFijoPorUnidad=3, PorcentajeUtilidad=4
EstadoComision: Pendiente=1, Pagada=2, Anulada=3
```

---

## 5. Reglas de cálculo

### 5.1 Precisión y redondeo

| Dato | Precisión | Redondeo |
| --- | --- | --- |
| Moneda | 2 decimales | AwayFromZero |
| Kg | 3 decimales | AwayFromZero |
| Porcentaje / tarifa | 4 decimales | AwayFromZero |
| Costo unitario | 6 decimales | AwayFromZero |
| Cantidad de paquetes | entero | — |

El residual de una distribución se asigna al SKU de mayor monto para que la suma de las
partes sea exactamente el total. Esto se prueba con valores no divisibles.

### 5.2 Costo de materia prima por lote

Para cada compra consumida por el lote:

```text
pesoBaseKgCompra =
    secadoCompleto && PesoFinalKg > 0
        ? PesoFinalKg
        : PesoInicialKg

costoKgCompra = TotalPagar / pesoBaseKgCompra

costoMateriaPrimaMovimiento = PesoKgConsumido * costoKgCompra
costoMateriaPrima = Σ costoMateriaPrimaMovimiento
```

- `TotalPagar` incluye `ValorBase + ValorIncentivos`. No se suma aparte.
- Si el secado no está completo o `PesoFinalKg = 0`, se usa `PesoInicialKg` y se
  genera una alerta de datos.
- El costo se genera por cada `MovimientoInventarioCompraCafe` de tipo `ConsumoLote`
  (y se revierte/anula con `ReversaConsumo` o eliminación del lote).
- La fila de costo se enlaza al movimiento; la restricción única impide duplicados.

### 5.3 Conceptos y bases de cálculo

| `BaseCalculo` | Fórmula | Uso típico |
| --- | --- | --- |
| `FijoPorLote` | `Monto = Tarifa` | transporte, análisis de calidad, ajuste de máquina |
| `PorKgMateriaPrima` | `Monto = Tarifa × kgMateriaPrima` | trilla, selección |
| `PorKgProducido` | `Monto = Tarifa × kgProducido` | tostión, energía, mantenimiento |
| `PorUnidadEmpacada` | `Monto = Tarifa × unidadesProducidas` | bolsas, etiquetas, mano de obra de empaque |
| `PorcentajeCostoMateriaPrima` | `Monto = Tarifa% × costoMateriaPrima` | administración, financiero |
| `PorcentajeVenta` | `Monto = Tarifa% × ingresos del lote` | publicidad, pasarela (comercialización) |
| `Manual` | `Monto` capturado | facturas mixtas, ajustes |

Para bases por cantidad, el monto incluye desperdicio cuando aplique:

```text
Monto = Tarifa × BaseCantidad × (1 + PorcentajeDesperdicio / 100)
```

`PorcentajeVenta` solo se permite en etapa `Comercializacion` y requiere ventas del lote.
Se calcula y congela al registrar el gasto; no se recalcula con ventas posteriores.

### 5.4 Estimado vs real

- Al crear el lote se genera:
  - **Materia prima real** (se conoce el costo de las compras consumidas).
  - **Estimados automáticos** para los conceptos con `GeneraEstimadoAutomatico = true`,
    usando la tarifa vigente y las cantidades del lote.
- Al registrar una factura o pago real, se crea una fila `TipoCosteo = Real`.
- Para cada concepto/SKU, el **costo vigente** es:
  - la suma de filas `Real` activas, si existe al menos una;
  - en su defecto, la suma de filas `Estimado` activas;
  - más las filas `Ajuste` activas relacionadas.
- El reporte muestra ambos: `CostoEstimado`, `CostoReal`, `Diferencia` y `Variación %`.
- Un lote puede estar:
  - `SinCosteo`: sin filas.
  - `Estimado`: solo materia prima + estimados.
  - `Real`: al menos un concepto distinto de materia prima tiene real.
  - `Conciliado`: todos los conceptos con estimado tienen real o ajuste aprobado.
- La utilidad usa el costo vigente (real donde exista, estimado donde falte) y marca
  explícitamente la base usada.

### 5.5 Distribución a presentaciones

Cada fila de costo puede ser:

- **Directa**: tiene `PresentacionCafeId` (y opcionalmente `TipoCafeId`). Se asigna solo
  a ese SKU. Ejemplo: bolsa de 250 g y etiqueta de 250 g.
- **Compartida**: sin presentación. Se distribuye entre los SKU producidos según
  `MetodoDistribucion`.

Denominador: **cantidad producida neta** por SKU = ingresos de producción inicial +
ajustes positivos − ajustes negativos (sin ventas). No se usa el stock actual, porque
vender no debe cambiar el costo unitario.

| Método | Base de reparto |
| --- | --- |
| `PorKgNeto` | kg netos producidos del SKU / kg netos producidos del lote |
| `PorUnidades` | unidades producidas del SKU / unidades producidas del lote |
| `PorValorVenta` | solo comercialización; valor de venta del SKU / valor de venta del lote |
| `PartesIguales` | 1 / número de SKU |
| `DirectoPresentacion` | requiere presentación; no se distribuye |
| `NoDistribuir` | queda a nivel de lote y se excluye del costo unitario |

Reglas:

- Si el denominador es cero, no se calcula costo unitario y se genera alerta.
- El residual de redondeo se asigna al SKU de mayor monto asignado.
- La materia prima es compartida y se distribuye por `PorKgNeto` por defecto.
- Empaque y etiqueta son directos por presentación y `PorUnidadEmpacada`.
- Un costo directo con `TipoCafeId = null` se reparte entre los tipos de café de esa
  presentación por kg neto.

### 5.6 Costo por presentación y por kg

```text
costoAsignadoSKU =
    costosDirectosSKU
  + Σ costosCompartidosDistribuidosSKU
  + ajustesSKU

costoUnitarioSKU = costoAsignadoSKU / unidadesProducidasNetasSKU

costoPorKgLote = costoProduccionTotal / kgProducidos
costoMateriaPrimaPorKgProducido = costoMateriaPrima / kgProducidos
costoMateriaPrimaPorKgConsumido = costoMateriaPrima / kgMateriaPrima
rendimientoPorcentaje = kgProducidos / kgMateriaPrima * 100
```

La **merma** no se registra como costo adicional (ya está dentro del costo de materia
prima). Se muestra como indicador:

```text
kgMerma = kgMateriaPrima - kgProducidos
costoMermaAproximado = costoMateriaPrimaPorKgConsumido * kgMerma
```

Esto evita duplicar el costo y permite ver cuánto pesa un rendimiento bajo.

### 5.7 Comisión

Una venta tiene como máximo un vendedor y una comisión. La comisión se calcula en la
misma transacción de la venta y se congela.

```text
PorcentajeVenta:
    Base = TotalVenta
    Monto = round2(TotalVenta * Valor / 100)

ValorFijoPorVenta:
    Base = TotalVenta
    Monto = round2(Valor)

ValorFijoPorUnidad:
    Base = unidadesVendidas
    Monto = round2(Valor * unidadesVendidas)

PorcentajeUtilidad:
    Base = TotalVenta - CostoProduccionAplicado
    Monto = round2(Base * Valor / 100)
```

Reglas:

- `PorcentajeUtilidad` exige que **todas** las líneas tengan costo aplicado; si falta,
  la venta se rechaza con un mensaje claro.
- Si el vendedor no tiene regla activa, no se permite seleccionarlo en la venta.
- La comisión se crea una sola vez (`VentaId` único). No se recalcula al editar la venta
  porque la venta no se edita; si se cancela o anula, la comisión pasa a `Anulada` y se
  conserva el monto para auditoría.
- Una comisión pagada no se borra; se anula con motivo y queda el rastro.
- Para reportes por presentación, la comisión de la venta se prorratea por subtotal de
  línea; si la modalidad es `PorcentajeUtilidad`, se prorratea por utilidad bruta de
  línea. Es una asignación de reporte, no una segunda comisión.

### 5.8 Rentabilidad

```text
ingresosLote = Σ subtotal de líneas vendidas (ventas no canceladas/anuladas)

costoVendido = Σ CostoProduccionTotalAplicado de esas líneas

comisionAsignada = Σ comisión prorrateada a las líneas del lote

utilidadBruta = ingresosLote - costoVendido
utilidadNeta = utilidadBruta - comisionAsignada - otrosGastosComercializacion

margenBruto = utilidadBruta / ingresosLote * 100
margenNeto = utilidadNeta / ingresosLote * 100

costoInventarioDisponible = Σ (unidadesDisponiblesSKU * costoUnitarioSKU)
utilidadProyectada = utilidadNeta + (inventarioDisponible * precioSimulado - costoInventarioDisponible)
```

Se muestran por separado:

- **Costo de producción del lote** (todo el lote, incluidas unidades no vendidas).
- **Costo de lo vendido** (snapshot de las líneas).
- **Costo del inventario disponible**.
- **Comisión y gastos de comercialización**.
- **Utilidad realizada** y **utilidad proyectada**.

### 5.9 Ajustes, inmutabilidad y duplicados

- Cualquier costo activo del lote, incluidos gastos adicionales y ajustes
  históricos, se puede editar o eliminar lógicamente antes o después de la primera
  venta. La eliminación es lógica: conserva la fila del costo en estado `Anulado` y
  su auditoría.
- La materia prima automática no se edita ni se elimina: proviene de la compra,
  conserva su valor original y se sincroniza desde los consumos del lote.
- Después de la primera venta, editar, eliminar o registrar un gasto actualiza el
  costo real unitario redistribuyéndose entre todas las unidades producidas del lote
  y agrega ajustes trazables (`AjusteCostoVenta`) por cada línea de venta activa.
  Cada edición o eliminación posterior agrega un nuevo ajuste compensatorio: el
  historial no se sobrescribe. Los snapshots originales de `VentaDetalle` se
  conservan intactos, las ventas canceladas o anuladas no se modifican y las
  comisiones pagadas no se recalculan.
- No se crean ajustes manuales nuevos; los ajustes históricos con
  `CostoRelacionadoId`, monto positivo o negativo y motivo se conservan y son
  editables/eliminables lógicamente igual que los gastos adicionales.
- Los snapshots de venta nunca se recalculan.
- Restricciones únicas:
  - materia prima activa por lote y detalle único por movimiento de consumo;
  - una comisión por venta;
  - una tarifa activa por concepto/presentación en una fecha.
- Si un lote se elimina, sus costos se marcan `Anulado`; no se borran.
- El generador automático solo actúa sobre lotes con
  `FechaProduccion >= FechaInicioCosteo`. Los lotes históricos no reciben costos
  automáticos ni se recalculan; se muestran como "sin costeo".

### 5.10 Costos adicionales y "ocultos" recomendados

Plantilla inicial sugerida (el usuario puede crear, editar o desactivar):

| Código | Concepto | Etapa | Base | Distribución | Nota |
| --- | --- | --- | --- | --- | --- |
| `MATERIA_PRIMA` | Materia prima | Producción | Automático | PorKgNeto | Sistema; no editable |
| `MAQUILA_TRILLA` | Trilla | Producción | PorKgMateriaPrima | PorKgNeto | Por kg de pergamino |
| `MAQUILA_TOSTION` | Tostión | Producción | PorKgProducido | PorKgNeto | Por kg tostado |
| `MAQUILA_MOLIENDA` | Molienda | Producción | PorKgProducido | PorKgNeto | Si aplica |
| `SELECCION` | Selección / preparación | Producción | PorKgMateriaPrima | PorKgNeto | Jornales u horas convertidos a kg |
| `TRANSPORTE_TOSTADORA` | Transporte a/desde tostadora | Producción | FijoPorLote | PorKgNeto | Ida y regreso |
| `EMPAQUE` | Bolsa / empaque | Producción | PorUnidadEmpacada | DirectoPresentacion | Requiere presentación; admite desperdicio |
| `ETIQUETA` | Etiqueta | Producción | PorUnidadEmpacada | DirectoPresentacion | Requiere presentación |
| `MANO_OBRA_EMPAQUE` | Mano de obra de empaque | Producción | PorUnidadEmpacada | PorUnidades | |
| `ENERGIA_GAS` | Energía / gas | Producción | PorKgProducido | PorKgNeto | Servicios de la tostadora |
| `MANTENIMIENTO` | Mantenimiento de equipos | Producción | PorKgProducido | PorKgNeto | Prorrateo |
| `DEPRECIACION` | Depreciación tostadora | Producción | PorKgProducido | PorKgNeto | Prorrateo |
| `CONTROL_CALIDAD` | Catación / análisis | Producción | FijoPorLote | PartesIguales | |
| `ADMINISTRATIVO` | Costos administrativos | Producción | PorcentajeCostoMateriaPrima | PorKgNeto | Prorrateo |
| `FLETE_VENTA` | Flete / domicilio | Comercialización | Manual o PorcentajeVenta | PorKgNeto | Se registra al cerrar ventas |
| `PASARELA_PAGO` | Pasarela / comisión bancaria | Comercialización | PorcentajeVenta | PorKgNeto | Incluye 4x1000 si aplica |
| `PUBLICIDAD` | Publicidad / muestras | Comercialización | Manual | PorKgNeto | |
| `DEVOLUCIONES` | Devoluciones / producto vencido | Comercialización | Manual | PorKgNeto | |

Costos que suelen quedar ocultos y conviene revisar:

- merma de trilla/tostado (rendimiento bajo);
- bolsas/etiquetas dañadas o desperdicio de empaque;
- flete de entrega al cliente, no solo a la tostadora;
- pasarela de pago, comisión bancaria y 4x1000;
- energía, gas, agua y mantenimiento de la tostadora;
- mano de obra de selección y empaque;
- catación, control de calidad y certificaciones;
- arriendo/bodegaje y costo financiero del inventario;
- muestras, cortesías, publicidad y devoluciones.

El costo financiero del capital inmovilizado es opcional y debe mostrarse separado para
no confundirlo con un desembolso operativo.

---

## 6. Ejemplo numérico de validación

### 6.1 Compras

| Compra | Peso inicial | Peso final (seco) | Total pagado | Costo/kg seco |
| --- | ---: | ---: | ---: | ---: |
| A | 500 kg | 400 kg | $2.000.000 | $5.000,0000 |
| B | 300 kg | 250 kg | $1.800.000 | $7.200,0000 |

### 6.2 Lote

El lote `L-2026-001` consume **60 kg de A + 20 kg de B**:

```text
Materia prima = 60 × 5.000 + 20 × 7.200
              = 300.000 + 144.000
              = $444.000
```

Producción:

| Presentación | Unidades | Kg netos |
| --- | ---: | ---: |
| 250 g | 123 | 30,750 |
| 454 g | 71 | 32,234 |
| 2.500 g | 2 | 5,000 |
| **Total** | **196** | **67,984** |

```text
Rendimiento = 67,984 / 80 = 84,98 %
```

### 6.3 Costos del lote

| Concepto | Base | Tarifa | Cálculo | Monto |
| --- | --- | ---: | --- | ---: |
| Materia prima | — | — | 60×5.000 + 20×7.200 | 444.000,00 |
| Trilla | 80 kg MP | 200,00 /kg | 80 × 200 | 16.000,00 |
| Tostión | 67,984 kg | 1.500,00 /kg | 67,984 × 1.500 | 101.976,00 |
| Transporte | fijo lote | 50.000,00 | — | 50.000,00 |
| Selección | 80 kg MP | 500,00 /kg | 80 × 500 | 40.000,00 |
| **Costos compartidos** | | | | **651.976,00** |
| Bolsas 250 g | 123 un | 600,00 | 123 × 600 | 73.800,00 |
| Bolsas 454 g | 71 un | 900,00 | 71 × 900 | 63.900,00 |
| Bolsas 2.500 g | 2 un | 2.500,00 | 2 × 2.500 | 5.000,00 |
| Etiquetas 250 g | 123 un | 150,00 | 123 × 150 | 18.450,00 |
| Etiquetas 454 g | 71 un | 180,00 | 71 × 180 | 12.780,00 |
| Etiquetas 2.500 g | 2 un | 250,00 | 2 × 250 | 500,00 |
| **Costos directos** | | | | **174.430,00** |
| **Costo total del lote** | | | | **826.406,00** |

### 6.4 Distribución de costos compartidos por kg

| Presentación | Kg | Participación | Compartido asignado | Directo | Costo total SKU | Unidades | Costo unitario |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 250 g | 30,750 | 45,2312 % | 294.896,77 | 92.250,00 | 387.146,77 | 123 | **3.147,53** |
| 454 g | 32,234 | 47,4141 % | 309.128,54 | 76.680,00 | 385.808,54 | 71 | **5.433,92** |
| 2.500 g | 5,000 | 7,3547 % | 47.950,69 | 5.500,00 | 53.450,69 | 2 | **26.725,35** |
| **Total** | **67,984** | **100 %** | **651.976,00** | **174.430,00** | **826.406,00** | **196** | |

El residual de redondeo se asigna al SKU de mayor monto.

### 6.5 Ventas y comisión

Ventas del período, comisión del 5 % sobre la venta:

| Presentación | Vendidas | Precio | Ingreso | Costo vendido | Utilidad bruta | Comisión 5 % | Utilidad neta | Margen neto |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 250 g | 80 | 9.000 | 720.000,00 | 251.802,40 | 468.197,60 | 36.000,00 | 432.197,60 | 60,03 % |
| 454 g | 40 | 16.000 | 640.000,00 | 217.356,80 | 422.643,20 | 32.000,00 | 390.643,20 | 61,04 % |
| 2.500 g | 1 | 65.000 | 65.000,00 | 26.725,35 | 38.274,65 | 3.250,00 | 35.024,65 | 53,88 % |
| **Total** | **121** | | **1.425.000,00** | **495.884,55** | **929.115,45** | **71.250,00** | **857.865,45** | **60,20 %** |

Inventario disponible:

| Presentación | Disponibles | Costo unitario | Costo inventario |
| --- | ---: | ---: | ---: |
| 250 g | 43 | 3.147,53 | 135.343,79 |
| 454 g | 31 | 5.433,92 | 168.451,52 |
| 2.500 g | 1 | 26.725,35 | 26.725,35 |
| **Total** | **75** | | **330.520,66** |

Comprobación:

```text
Costo vendido + costo inventario = 495.884,55 + 330.520,66 = 826.405,21
Costo total del lote             = 826.406,00
Diferencia de redondeo           = 0,79 (absorbida en el SKU de mayor monto)
```

### 6.6 Comparación estimado vs real

| Concepto | Estimado | Real | Diferencia | Variación |
| --- | ---: | ---: | ---: | ---: |
| Tostión | 100.000,00 | 101.976,00 | +1.976,00 | +1,98 % |
| Empaque | 140.000,00 | 142.700,00 | +2.700,00 | +1,93 % |
| Total del lote | 820.000,00 | 826.406,00 | +6.406,00 | +0,78 % |

### 6.7 Pareto de costos

| Concepto | Monto | % del costo total | Acumulado |
| --- | ---: | ---: | ---: |
| Materia prima | 444.000,00 | 53,73 % | 53,73 % |
| Empaque | 142.700,00 | 17,27 % | 71,00 % |
| Tostión | 101.976,00 | 12,34 % | 83,34 % |
| Transporte | 50.000,00 | 6,05 % | 89,39 % |
| Selección | 40.000,00 | 4,84 % | 94,23 % |
| Etiqueta | 31.730,00 | 3,84 % | 98,07 % |
| Trilla | 16.000,00 | 1,94 % | 100,00 % |

Los tres primeros conceptos explican el **83,34 %** del costo: ahí debe enfocarse
cualquier negociación o mejora de rendimiento.

### 6.8 Simulación de escenario

Escenario: +10 % en precio de venta, +5 % en costos distintos de materia prima, mismo
volumen vendido.

```text
Ingresos simulados      = 1.425.000 × 1,10 = 1.567.500
Costo producción sim.   = 444.000 + (826.406 - 444.000) × 1,05
                        = 444.000 + 401.526,30 = 845.526,30
Costo vendido sim.      = 845.526,30 × (495.884,55 / 826.406) ≈ 507.348
Utilidad bruta sim.     = 1.567.500 - 507.348 ≈ 1.060.152
Comisión 5 % sim.       = 78.375
Utilidad neta sim.      = 981.777
Margen neto sim.        ≈ 62,63 %
```

El simulador del Portal permite mover precio, costo y volumen y compara el escenario
contra la situación actual, sin escribir datos.

---

## 7. Flujo de usuario y pantallas

### 7.1 Navegación

Nuevo módulo **Costos** en el menú principal, visible con `Costos.Rentabilidad:Ver` o
`Costos.Conceptos:Ver`:

```text
Costos
├── /costos                      Resumen, lotes, conceptos, comisiones, simulador
└── /costos/lotes/{id}           Hoja de costos del lote
```

La venta sigue en `/dashboard/ventas`, con vendedor y vista previa de margen.

### 7.2 `/costos` — Dashboard de costos y rentabilidad

Pestañas:

1. **Resumen**
   - KPIs del período: ingresos, costo de producción vendido, comisión, utilidad bruta,
     utilidad neta, margen bruto, margen neto, lotes con costeo pendiente.
   - Gráficos: evolución de margen, costo por concepto (Pareto), margen por lote.
   - Alertas: conceptos sin tarifa, lotes sin costos, variación estimado/real, margen
     bajo objetivo, ventas sin costo.
   - Tabla de lotes: código, fecha, kg producidos, costo/kg, unidades vendidas,
     disponibles, ingreso, utilidad neta, margen, estado de costeo.
2. **Lotes**
   - Filtros por fecha, estado de costeo, variedad, margen.
   - Acción "Abrir hoja de costos".
3. **Conceptos y tarifas**
   - Tabla de conceptos con etapa, categoría, base, método, estado.
   - Diálogo crear/editar.
   - Historial de tarifas por concepto y presentación; "Nueva tarifa" con vigencia.
   - Plantilla de conceptos sugeridos.
   - Parámetros de costeo (margen objetivo, días de alerta, umbral de variación,
     fecha de inicio).
4. **Comisiones**
   - Sub-pestañas: Vendedores, Reglas, Comisiones.
   - Vendedores: nombre, documento, usuario, regla, estado.
   - Reglas: modalidad, valor, vigencia, estado.
   - Comisiones: venta, vendedor, base, monto, estado, fecha de pago; acciones
     "Marcar pagada" y "Anular" con motivo.
5. **Simulador**
   - Sliders de ajuste de precio, costo y volumen.
   - Selector de lote o todos.
   - Comparativo actual vs simulado por lote y total.
   - No persiste nada.

### 7.3 `/costos/lotes/{id}` — Hoja de costos del lote

Encabezado:

- Código, fecha, variedad/mezcla, estado del lote.
- Kg de materia prima, kg producidos, rendimiento, merma.
- Estado de costeo: sin costeo, estimado, real, conciliado.
- Costo total, costo por kg, costo unitario promedio.

Secciones:

1. **Resumen de costos**: materia prima, maquila, empaque, etiqueta, transporte,
   selección, otros, total estimado, total real, diferencia.
2. **Detalle por concepto**: tabla con etapa, categoría, base, cantidad, tarifa,
   estimado, real, ajuste, vigente, diferencia, estado, origen y acciones.
3. **Distribución por presentación**: producidas, vendidas, disponibles, kg, costo
   directo, compartido asignado, costo unitario, precio promedio, ingreso, costo vendido,
   comisión asignada, utilidad, margen.
4. **Ventas del lote**: venta, fecha, cliente, presentación, cantidad, precio, costo
   aplicado, costo actual, utilidad, margen, comisión.
5. **Estimado vs real**: comparación por concepto y total, con variación y alertas.
6. **Ajustes**: historial de ajustes con motivo, usuario y fecha.

Acciones:

- Registrar costo estimado o real.
- Registrar costo directo por presentación.
- Editar o eliminar lógicamente cualquier costo activo salvo materia prima, antes o
  después de la primera venta.
- Ajustar un costo con motivo; los ajustes trazables de venta no se sobrescriben.
- Recalcular vista (sin modificar datos).
- Exportar (CSV) opcional.

### 7.4 Alta de lote en `/inventario/CafeTostado`

- Al confirmar el lote, el backend genera el costo real de materia prima a partir de los consumos.
- El diálogo no muestra notas sobre costos estimados ni tarifas.
- No se requiere tarifa para crear el lote ni se bloquea la producción.
- Después de crear, se ofrece "Abrir hoja de costos".

### 7.5 Venta en `/dashboard/ventas`

- Selector de vendedor (solo activos con regla vigente).
- Vista previa de comisión según la regla.
- Cada línea ya elige lote; se muestra:
  - costo unitario aplicado (si el lote está costeado),
  - margen estimado de la línea,
  - advertencia si el lote no tiene costeo.
- Al guardar, el backend congela costo y comisión.
- En el detalle de la venta se muestra comisión, utilidad y margen.
- Si la modalidad es `PorcentajeUtilidad` y falta costo, se bloquea con mensaje claro.

### 7.6 Estados vacíos y errores

- Sin datos: "Aún no hay costos registrados para este lote" con acción para registrar.
- Lote histórico: "Lote anterior al inicio del costeo; no se calcula margen".
- Sin tarifa: alerta con enlace a configuración.
- Sin permisos: no se muestra la pestaña ni la acción.
- Errores de validación: mensajes por campo, en español, con el mismo patrón actual.

---

## 8. Integración y trazabilidad de extremo a extremo

| Etapa | Dato que se conserva | Costo que se genera |
| --- | --- | --- |
| 1. Compra al caficultor | Compra, caficultor, variedad, tipo, peso, `TotalPagar` | Costo/kg de materia prima (calculado, no persistido en compra) |
| 2. Inventario y selección | Saldo por compra, movimientos, ajustes | Selección y transporte como costos del lote |
| 3. Envío a maquila | Servicio, tarifa, factura | Maquila (trilla/tostión/molienda) real o estimada |
| 4. Recepción del tostado | Kg producidos, rendimiento, merma | Distribución de materia prima y maquila por kg |
| 5. Empaque y etiquetado | Presentación, unidades, tipo de café | Empaque/etiqueta directos por SKU, con desperdicio |
| 6. Inventario terminado | Existencias, movimientos | Costo unitario por SKU y costo del inventario |
| 7. Venta y comisión | Venta, líneas con lote, vendedor, comisión | Snapshot de costo y comisión congelada |
| 8. Rentabilidad | Ingresos, costo vendido, comisión, gastos | Utilidad bruta/neta, márgenes, acumulados |

### 8.1 Secuencia de una venta

```mermaid
sequenceDiagram
    participant P as Portal
    participant V as VentaService
    participant C as CostoLoteService
    participant L as LoteCafeRepository
    participant DB as SQL

    P->>V: POST /ventas (vendedor, líneas con lote)
    V->>L: validar lote, existencia y trazabilidad
    V->>C: obtener costo unitario por lote/presentación/tipo
    C->>DB: leer ledger de costos y producción neta
    C-->>V: costo unitario + tipo de costeo
    V->>V: calcular total y comisión
    V->>DB: guardar venta, detalles con snapshot y comisión
    V->>L: descontar existencias y registrar movimientos
    V-->>P: venta con costo, comisión y margen
```

### 8.2 Secuencia de un lote

```mermaid
sequenceDiagram
    participant P as Portal
    participant L as LoteCafeService
    participant I as InventarioCompra
    participant C as CostoLoteService
    participant DB as SQL

    P->>L: POST /inventario/lotes (consumos, ingresos)
    L->>I: validar saldo y descontar consumos
    L->>DB: guardar lote, existencias y movimientos
    L->>C: generar materia prima real + estimados
    C->>DB: insertar CostosLote (idempotente)
    L-->>P: lote creado con costeo inicial
```

---

## 9. Contrato de API propuesto

### 9.1 Costos

| Método | Ruta | Permiso | Uso |
| --- | --- | --- | --- |
| GET | `/api/v1/costos/conceptos` | `Costos.Conceptos:Ver` | catálogo |
| POST | `/api/v1/costos/conceptos` | `Costos.Conceptos:Crear` | crear |
| PUT | `/api/v1/costos/conceptos/{id}` | `Costos.Conceptos:Editar` | editar |
| DELETE | `/api/v1/costos/conceptos/{id}` | `Costos.Conceptos:Eliminar` | desactivar/eliminar |
| POST | `/api/v1/costos/conceptos/plantilla` | `Costos.Conceptos:Crear` | crear conceptos sugeridos |
| GET | `/api/v1/costos/conceptos/{id}/tarifas` | `Costos.Conceptos:Ver` | historial |
| POST | `/api/v1/costos/conceptos/{id}/tarifas` | `Costos.Conceptos:Crear` | nueva tarifa |
| PUT | `/api/v1/costos/tarifas/{id}` | `Costos.Conceptos:Editar` | corregir vigencia/valor |
| DELETE | `/api/v1/costos/tarifas/{id}` | `Costos.Conceptos:Eliminar` | anular tarifa futura |
| GET | `/api/v1/costos/parametros` | `Costos.Conceptos:Ver` | parámetros |
| PUT | `/api/v1/costos/parametros` | `Costos.Conceptos:Editar` | parámetros |
| GET | `/api/v1/costos/lotes/{loteId}/costos` | `Costos.Lotes:Ver` | ledger del lote |
| POST | `/api/v1/costos/lotes/{loteId}/costos` | `Costos.Lotes:Crear` | estimado/real |
| PUT | `/api/v1/costos/lotes/{loteId}/costos/{id}` | `Costos.Lotes:Editar` | editar costo salvo materia prima |
| DELETE | `/api/v1/costos/lotes/{loteId}/costos/{id}` | `Costos.Lotes:Eliminar` | eliminar lógicamente costo salvo materia prima |
| GET | `/api/v1/costos/lotes/{loteId}/costeo` | `Costos.Lotes:Ver` | hoja calculada |
| GET | `/api/v1/costos/lotes/{loteId}/rentabilidad` | `Costos.Rentabilidad:Ver` | rentabilidad |
| GET | `/api/v1/costos/rentabilidad/resumen` | `Costos.Rentabilidad:Ver` | KPIs y series |
| GET | `/api/v1/costos/rentabilidad/alertas` | `Costos.Rentabilidad:Ver` | alertas |
| POST | `/api/v1/costos/rentabilidad/simulacion` | `Costos.Rentabilidad:Ver` | escenario |

### 9.2 Vendedores y comisiones

| Método | Ruta | Permiso | Uso |
| --- | --- | --- | --- |
| GET/POST | `/api/v1/ventas/vendedores` | `Ventas.Vendedores:Ver/Crear` | catálogo |
| PUT/DELETE | `/api/v1/ventas/vendedores/{id}` | `Ventas.Vendedores:Editar/Eliminar` | editar |
| GET/POST | `/api/v1/ventas/reglas-comision` | `Ventas.Comisiones:Ver/Crear` | reglas |
| PUT/DELETE | `/api/v1/ventas/reglas-comision/{id}` | `Ventas.Comisiones:Editar/Eliminar` | editar |
| GET | `/api/v1/ventas/comisiones` | `Ventas.Comisiones:Ver` | listado |
| POST | `/api/v1/ventas/comisiones/{id}/pagar` | `Ventas.Comisiones:Editar` | marcar pagada |
| POST | `/api/v1/ventas/comisiones/{id}/anular` | `Ventas.Comisiones:Anular` | anular con motivo |

Los endpoints de venta existentes se amplían con `VendedorId` y los DTOs con costo,
comisión y margen; no se crea un endpoint nuevo para vender.

### 9.3 Permisos nuevos

| Módulo | Acciones |
| --- | --- |
| `Costos.Conceptos` | Ver, Crear, Editar, Eliminar |
| `Costos.Lotes` | Ver, Crear, Editar, Eliminar |
| `Costos.Rentabilidad` | Ver |
| `Ventas.Vendedores` | Ver, Crear, Editar, Eliminar |
| `Ventas.Comisiones` | Ver, Editar, Anular |

Actualizar las pruebas de catálogo de permisos y autorización.

---

## 10. Riesgos e impactos

| Riesgo | Impacto | Mitigación |
| --- | --- | --- |
| Cambiar `VentaDetalle` afecta DTOs, pruebas y Portal | Medio | Campos nullable; histórico sin costo; migración sin backfill |
| Generar costo de materia prima dentro del alta del lote | Alto si falla la transacción | Misma transacción, idempotencia por movimiento, pruebas de concurrencia |
| Lotes históricos sin costo | Reportes incompletos | Excluirlos de márgenes, mostrar "sin costeo" y cobertura de datos |
| Redondeo de distribuciones | Totales que no cuadran | Residual al SKU mayor; pruebas con decimales |
| Costos editados después de vender | Alteraría la historia | Bloqueo de edición; solo ajustes; snapshots de venta |
| Comisión duplicada | Pago doble | `VentaId` único; creación transaccional; pruebas |
| Comisión sobre utilidad sin costo | Cálculo incorrecto | Rechazar venta si falta costo en alguna línea |
| Tarifas solapadas | Ambigüedad de cálculo | Validación de vigencia y prueba de solapamiento |
| Permisos nuevos olvidados | Acceso indebido o pantallas vacías | Actualizar catálogo, pruebas y navegación |
| Rendimiento de consultas | Dashboard lento | Índices, proyecciones SQL, no cargar todo en memoria |
| Complejidad de configuración | Baja adopción | Plantilla de conceptos, valores por defecto, alertas guiadas |
| Datos de secado incompletos | Costo/kg erróneo | Fallback a peso inicial + alerta |
| Presentación sin producción | División por cero | Costo unitario nulo + alerta; no bloquear el lote |
| Cancelación/anulación de venta | Comisión pagada | Anular comisión, conservar monto y motivo |
| Migración en producción | Bloqueo o error | Script idempotente, backup, ventana, rollback documentado |

### 10.1 Impacto por módulo

- **Compras:** sin cambios de esquema. Se reutiliza `TotalPagar`, secado y movimientos.
- **Inventario:** `LoteCafeService` se integra con el generador de costos; alta,
  regularización y eliminación deben generar/anular costos. No cambian las reglas de
  stock.
- **Ventas:** cambios en entidad, DTOs, servicio y formulario. Se agrega vendedor,
  comisión y snapshot de costo. Cancelación/anulación anula comisión.
- **Dashboard:** se agregan KPIs de costos en el nuevo módulo; el Dashboard operativo
  actual no se reemplaza.
- **Administración:** nuevos permisos y roles; no cambia el modelo de seguridad.
- **Base de datos:** nuevo esquema `Costos`, tablas en `Ventas`, columnas nuevas y
  migraciones. El script idempotente se regenera.
- **CI:** nuevas pruebas backend y Portal; actualización de conteos de permisos.

---

## 11. Implementación por fases

Cada fase es una sesión independiente de IA. Los prompts están en
[`PROMPTS-COSTOS-RENTABILIDAD-LOTES.md`](PROMPTS-COSTOS-RENTABILIDAD-LOTES.md).

| Fase | Alcance | Depende de | Entregable |
| --- | --- | --- | --- |
| 1 | Backend: conceptos, tarifas, parámetros y permisos | — | Catálogo configurable + migración |
| 2 | Backend: ledger de costos del lote + materia prima automática | 1 | Costos por lote, estimados y ajustes |
| 3 | Backend: distribución y costo unitario por presentación | 2 | Hoja de costeo calculada |
| 4 | Backend: vendedores, reglas, comisión y snapshot en venta | 3 | Venta con costo congelado y comisión |
| 5 | Backend: rentabilidad, KPIs, alertas y simulación | 2, 3, 4 | Reportes y simulación |
| 6 | Portal: configuración de costos, vendedores y comisión | 1, 4 | Pantallas de configuración |
| 7 | Portal: hoja de costos del lote | 3, 5, 6 | Captura y análisis por lote |
| 8 | Portal: dashboard de rentabilidad, gráficos y simulador | 5, 6, 7 | Vista ejecutiva |
| 9 | QA integral, migración, documentación y cierre | 1–8 | Validación y despliegue |

### Criterios de aceptación por fase

1. **Catálogos:** CRUD de conceptos y tarifas, vigencia sin solapamientos, parámetros,
   permiso `Costos.Conceptos`, migración aplicada y pruebas verdes.
2. **Ledger:** materia prima automática por consumo sin duplicados, estimados
   automáticos, alta/edición/anulación/ajuste, integración con alta/regularización/
   eliminación de lote, pruebas de idempotencia y concurrencia.
3. **Distribución:** costo por SKU correcto para el ejemplo numérico, métodos de
   distribución, residual de redondeo, endpoint de hoja de costeo.
4. **Ventas:** `LoteCafeId` persistido, snapshots de costo, vendedor/regla/comisión,
   comisión única, anulación al cancelar, pruebas de las cuatro modalidades.
5. **Rentabilidad:** utilidad bruta/neta, márgenes, acumulados, Pareto, alertas,
   cobertura histórica, simulación sin escritura, pruebas con el ejemplo.
6. **Portal configuración:** conceptos/tarifas/parámetros, vendedores/reglas/comisiones,
   navegación, permisos, i18n en 4 idiomas, venta con vendedor y vista previa.
7. **Portal lote:** hoja de costos, alta de estimado/real/directo, ajustes, comparación,
   distribución, enlaces desde Inventario.
8. **Portal rentabilidad:** KPIs, gráficos, tablas, filtros, alertas, simulador
   interactivo, responsive y accesible.
9. **QA:** build/test backend, lint/type/test/build Portal, migración dos veces,
   conciliación SQL, smoke funcional, documentación y plan de rollback.

---

## 12. Estrategia de pruebas

### Backend

- **Unitarias de dominio:** fórmulas de costo/kg, bases, desperdicio, distribución,
  residual, comisión y márgenes; casos límite (división por cero, negativos, redondeo).
- **Servicios:** CRUD de conceptos/tarifas, solapamiento, generación de materia prima,
  idempotencia, edición bloqueada tras venta, ajustes, comisión por modalidad.
- **Endpoints:** permisos, CSRF, validaciones, 404/400/409, contratos DTO.
- **Integración SQL:** restricciones únicas, concurrencia de costos y comisiones,
  migración idempotente, rollback.
- **Regresión:** Compras, Inventario, Ventas y Dashboard siguen pasando.

### Portal

- Funciones puras de formato, cálculo de vista previa, distribución y simulación.
- Permisos y rutas (`route-access`, navegación).
- Paridad de claves i18n en es/en/fr/pt.
- Pruebas de componentes solo si el patrón existente lo permite; el proyecto usa
  pruebas de lógica, no de render.

### Validación manual

1. Crear compra A y B, completar secado.
2. Crear lote con 60 kg A + 20 kg B y las tres presentaciones.
3. Verificar materia prima y estimados.
4. Registrar reales de trilla, tostión, transporte, selección, empaque y etiqueta.
5. Verificar costo unitario y comparación estimado/real.
6. Crear vendedor con regla 5 % y venta con líneas de las tres presentaciones.
7. Verificar comisión, utilidad bruta/neta y margen.
8. Cancelar una venta y verificar anulación de comisión y reversa de stock.
9. Abrir dashboard, alertas y simulador.

---

## 13. Fuera de alcance (futuro)

- IVA, retenciones y moneda extranjera.
- Contabilidad general, centros de costo y asientos contables.
- Múltiples vendedores por venta o comisión por línea.
- Comisiones escalonadas por volumen o metas.
- Cierre contable bloqueante por período.
- Costeo por absorción con prorrateo de gastos corporativos.
- Integración con facturación electrónica o pasarelas de pago.
- Backfill automático de lotes/ventas históricos.
- Gestión de proveedores de maquila y órdenes de servicio.
- Devoluciones parciales y notas crédito.

---

## 14. Conclusión

La solución es viable sobre la arquitectura actual porque el flujo físico y los datos de
trazabilidad ya existen. El cambio principal es agregar una capa económica desacoplada
(esquema `Costos`), con snapshots y reglas explícitas, y conectar tres puntos:

1. alta/regularización de lote → generar costo de materia prima y estimados;
2. venta → congelar costo por línea y calcular comisión;
3. reportes → separar producción, comercialización y utilidad real.

Con eso, ProyectoCafe pasa de saber **cuánto café hay** a saber **cuánto cuesta, cuánto
deja y qué palanca mejora la rentabilidad**, sin romper la trazabilidad ni la historia.
