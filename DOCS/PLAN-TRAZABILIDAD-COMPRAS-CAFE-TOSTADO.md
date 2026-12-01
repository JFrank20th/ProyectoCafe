# Plan de trazabilidad — Compras de café → Café tostado

> **Estado:** **implementado y validado (fases 1–6).** El diagnóstico y las
> brechas de las secciones 1–2 describen el estado **anterior** a la iniciativa.
> La evidencia final está en
> [`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md) y el runbook
> de despliegue en
> [`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md).
>
> **Fase 7 (limpieza de legado):** ejecutada el 2026-12-01 sobre copias locales.
> Retira `Compras.TiposProcesoCafeLegacy` y las referencias operativas al
> catálogo retirado. Evidencia en
> [`CIERRE-FASE-7-LIMPIEZA-LEGADO.md`](CIERRE-FASE-7-LIMPIEZA-LEGADO.md).
> Las secciones 1–2 y el resto de este documento se conservan como registro
> histórico de la planificación.
>
> **Fecha del plan:** 2026-11-30. **Fecha de cierre:** 2026-12-01.
> **Alcance:** ProyectoCafe (`server/api` .NET + `Portal` Next.js).
> **Objetivo:** que Compras de café administre el inventario de café pergamino y
> que Café tostado lo consuma con trazabilidad completa, sin perder información
> existente.

---

## 0. Resumen ejecutivo

Hoy el sistema tiene dos mundos separados:

- **Compras de café** registra compras, liquida su pago y guarda un secado
  único. No crea inventario de materia prima y no se relaciona con los lotes
  tostados.
- **Inventario / Café tostado** crea lotes de café terminado con variedad, tipo
  de tueste y tipo de proceso, pero sin decir de qué compras salió el café.

La propuesta une ambos mundos con un **ledger de inventario por compra** y un
**consumo transaccional al crear el lote**. Cada compra tendrá:

- peso inicial comprado;
- peso liberado por secado (una o varias etapas);
- peso consumido por lotes tostados;
- ajustes;
- peso disponible;
- historial de movimientos y lotes asociados.

El catálogo `TipoProcesoCafe` se fusiona en `TipoCompraCafe` para eliminar la
duplicidad seco/lavado/oreado. `VariedadCafe` pasa a administrarse en Compras y
se agrega a la compra. Los lotes históricos sin trazabilidad quedan bloqueados
hasta una regularización manual auditada; los lotes nuevos consumen materia
prima en la misma transacción en que se crean.

**Decisiones confirmadas con el negocio:**

| Tema | Decisión |
| --- | --- |
| Módulo Café tostado | Se adapta el actual `Inventario > Café Tostado` (`/inventario/CafeTostado`). No se crea un módulo nuevo. |
| Momento del consumo | Al crear el lote, en la misma transacción. Si no hay saldo, el lote no se crea. |
| Catálogos | Se fusiona `TipoProcesoCafe` dentro de `TipoCompraCafe`. El lote usa `TipoCompraCafeId`. |
| Datos de la compra | Variedad y tipo (proceso) obligatorios para compras nuevas. Históricas quedan nulas o “No especificado”. |
| Mezcla | Se permite cualquier mezcla; el lote se marca `EsMezcla` y muestra la lista de variedades/procesos consumidos. |
| Tipos sin secado | Disponibles inmediatamente con el peso inicial. |
| Secado | Varias etapas, cada una de una porción distinta; cada etapa libera su peso final. Sin cierre manual: manda el saldo. |
| “Completamente seco” | Cada etapa registrada representa una porción seca y disponible. El saldo pendiente es informativo. |
| Ajustes | Sí, positivos/negativos, con permiso, motivo y auditoría; solo sobre saldo disponible. |
| Eliminación de lote | Solo si no tiene ventas ni movimientos distintos a la producción inicial. Revierte automáticamente el consumo. |
| Rendimiento | Se calcula con los kg de los ingresos del lote contra la materia prima consumida; sin captura adicional. |
| Inventario histórico | Backfill: secadas usan peso final; sin secado requerido usan peso inicial; pendientes quedan en cero. |
| Lotes históricos | Bloqueados hasta regularización manual que descuenta saldo actual. |
| API/permisos | Corte limpio: nuevos endpoints/permisos y migración de `RolesPermisos`. |
| Esquema | `VariedadesCafe` se mueve al esquema `Compras`. `TiposProcesoCafe` se fusiona y se conserva como tabla legacy de auditoría. |
| UI inventario MP | Nueva pestaña “Inventario” en `/compras/cafe`; el detalle de compra muestra su historial. |
| Dashboard | Se agregan KPIs de materia prima en esta iniciativa. |

---

## 1. Diagnóstico del funcionamiento actual

### 1.1 Arquitectura

El backend respeta capas:

- `ProyectoCafe.Domain`: entidades y reglas sin dependencias externas.
- `ProyectoCafe.Application`: DTOs, servicios/casos de uso y puertos.
- `ProyectoCafe.Infrastructure`: EF Core, migraciones y repositorios.
- `ProyectoCafe.API`: Minimal APIs, autenticación y permisos.

Los endpoints no usan `ProyectoCafeDbContext`; invocan servicios de Application.
Los servicios usan `OperationResult`/`OperationResult<T>`, `IUnitOfWork`,
`TimeProvider`, `RowVersion` y validaciones con diccionarios de errores.

### 1.2 Compras de café

Entidades y tablas actuales:

- `CompraCafe` (`Compras.ComprasCafe`): compra inmutable con snapshots de
  caficultor, tipo, precio de carga, porcentaje, valor adicional, incentivos y
  total. No tiene variedad.
- `SecadoCompraCafe` (`Compras.SecadosCompraCafe`): relación **1:1** con la
  compra, con `PesoFinalKg`, `ReduccionKg` y `ReduccionPorcentaje`.
- `CompraCafeIncentivo`, `CompraCafeEvento`.
- `TipoCompraCafe` (`Compras.TiposCompraCafe`): código, nombre,
  `RequiereSecado`, `PorcentajePrecioCarga`, `ValorAdicionalPorKg` y estado.
- `IncentivoCompraCafe`, `Caficultor`.

Servicios/endpoints:

- `CompraCafeService`: listar, consultar, crear y registrar secado.
- `CompraCafeCatalogoService`: tipos de compra e incentivos.
- `GET/POST /api/v1/compras/compras`, `GET /{id}`,
  `POST /{id}/secado`.
- `GET/POST/PUT/DELETE /api/v1/compras/tipos-compra`,
  `/api/v1/compras/incentivos`, `/api/v1/compras/caficultores`.

Reglas actuales relevantes:

- Una compra registrada es inmutable.
- El pago se congela al registrar; el secado no lo recalcula.
- Solo los tipos con `RequiereSecado = true` permiten secado.
- El secado se registra **una sola vez** por compra.
- **Las compras no crean existencias de café verde/materia prima.**
  (Estado anterior a la iniciativa; documentado entonces en
  `DOCS/MANUAL_USUARIO_SISTEMA.md`. La Fase 2 creó el inventario de materia
  prima y la Fase 3 el consumo desde lotes.)

### 1.3 Café tostado / Inventario

Entidades y tablas actuales:

- `LoteCafeTerminado` (`Inventario.LotesCafeTerminado`): código, fechas,
  estado, `VariedadCafeId`, `TipoTuesteCafeId`, `TipoProcesoCafeId`.
- `LoteCafeExistencia`: paquetes por presentación y tipo de café.
- `MovimientoLoteCafe`: ingresos, salidas y ajustes del café terminado.
- Catálogos: `PresentacionCafe`, `TipoCafe`, `VariedadCafe`, `TipoTuesteCafe`,
  `TipoProcesoCafe`.

Servicios/endpoints:

- `LoteCafeService`: crear lote, listar/consultar, existencias y movimientos.
- `CatalogoCafeService`: presentaciones, tipos de café, variedades, tipos de
  tueste y tipos de proceso.
- `POST /api/v1/inventario/lotes`, `GET /api/v1/inventario/lotes`,
  `GET /{id}`, `GET /{id}/existencias`, `GET/POST /{id}/movimientos`.
- `GET/POST/PUT/DELETE /api/v1/inventario/{presentaciones,tipos-cafe,variedades,tipos-tueste,tipos-proceso}`.

El alta de lote en el Portal (`create-lote-dialog.tsx`) hace dos pasos:

1. `POST /api/v1/inventario/lotes` con variedad, tueste y proceso.
2. Por cada línea de ingreso, `POST /api/v1/inventario/lotes/{id}/movimientos`.

No hay consumo de materia prima, ni relación con compras, ni rendimiento.

### 1.4 Duplicidad de catálogos

`TipoCompraCafe` y `TipoProcesoCafe` representan el mismo concepto de proceso
(seco/lavado/oreado) en dos tablas y dos pantallas distintas:

- `TipoCompraCafe` agrega la bandera `RequiereSecado` y la liquidación.
- `TipoProcesoCafe` solo tiene código/nombre y lo usa el lote.

Esto obliga a configurar dos veces el mismo proceso y permite que un lote y una
compra usen códigos distintos para el mismo café.

### 1.5 Seguridad y permisos

- Permisos por módulo/acción en `ProyectoCafe.API/Auth/Permissions.cs`.
- El catálogo de permisos se construye dinámicamente desde los endpoints
  (`PermissionCatalogService`), por lo que un endpoint nuevo aparece solo.
- El Portal usa `useAuth().has(...)`, `route-access.ts` y `navigation.ts`.
- Permisos actuales relevantes: `Compras.Compras`, `Compras.Tipos`,
  `Compras.Secado`, `Inventario.Lotes`, `Inventario.Variedades`,
  `Inventario.TiposProceso`.

### 1.6 Pruebas y documentación

- Backend: pruebas de modelo, servicio y endpoint para Compras e Inventario;
  pruebas SQL de concurrencia y migraciones.
- Portal: Vitest para helpers de compras, inventario, ventas, dashboard,
  navegación y permisos.
- Documentación: manual de usuario, README, `server/api/README.md` y documentos
  de prompts por módulo.
- El manual **anterior** contradecía el objetivo: decía que Compras no crea
  existencias y que el secado es único. Se corrigió en la Fase 6.

### 1.7 Brechas frente al objetivo

1. No existe inventario de materia prima por compra.
2. No existe relación compra → lote tostado.
3. No se puede consumir parcialmente una compra ni combinar compras.
4. No hay historial de movimientos de materia prima.
5. El secado es único y no genera saldo disponible.
6. La variedad no se registra en la compra.
7. `TipoProcesoCafe` duplica a `TipoCompraCafe`.
8. No hay rendimiento ni control de lotes históricos.

---

## 2. Propuesta de funcionamiento integrado

### 2.1 Flujo completo

```
Caficultor
   │
   ▼
Compra de café (variedad + tipo/proceso + peso inicial + liquidación)
   │
   ├── Tipo sin secado ──► Entrada de inventario por peso inicial
   │
   └── Tipo con secado ──► Etapa 1 de secado (porción) ──► libera peso final
                           Etapa 2 de secado (porción) ──► libera peso final
                           ...
   │
   ▼
Inventario de materia prima por compra
   │  peso comprado / secado / consumido / ajustado / disponible
   │
   ▼
Alta de lote de Café tostado
   │  selecciona una o varias compras y kg a consumir
   │  consume en la misma transacción
   │  registra lote, consumos, existencias iniciales y movimientos
   ▼
Lote de café tostado con trazabilidad completa
   │  compras utilizadas, kg por compra, mezcla, rendimiento
   ▼
Ventas / movimientos del café terminado
```

### 2.2 Catálogo único de proceso/tipo de compra

- Se conserva `TipoCompraCafe` como **único catálogo** de proceso.
- `TipoCompraCafe` mantiene: `Codigo`, `Nombre`, `RequiereSecado`,
  `PorcentajePrecioCarga`, `ValorAdicionalPorKg`, `Estado`, timestamps,
  `RowVersion`.
- `TipoProcesoCafe` se retira del dominio, API y Portal.
- `LoteCafeTerminado.TipoProcesoCafeId` se reemplaza por
  `LoteCafeTerminado.TipoCompraCafeId`.
- La compra ya tenía `TipoCompraCafeId`; solo se le agrega `VariedadCafeId`.
- La UI puede rotular el catálogo como “Tipo de compra / proceso” para dejar
  claro que cumple ambos papeles.

**Migración de datos:**

1. Para cada `TiposProcesoCafe`:
   - si existe `TiposCompraCafe` con el mismo `Codigo`, se reutiliza;
   - si no, se inserta en `TiposCompraCafe` con los mismos datos y valores
     seguros por defecto (`RequiereSecado = 1`,
     `PorcentajePrecioCarga = 100`, `ValorAdicionalPorKg = 0`);
   - si el código no coincide pero el nombre sí, se puede mapear por nombre
     (decisión del script, documentada).
2. Se agrega `TipoCompraCafeId` a `LotesCafeTerminado` y se backfillea desde
   `TipoProcesoCafeId` usando el mapeo anterior.
3. Se elimina la FK/columna `TipoProcesoCafeId`.
4. La tabla vieja se conserva como `Compras.TiposProcesoCafeLegacy` (no mapeada
   por EF) para auditoría y rollback lógico. Se puede retirar en una release
   posterior.

### 2.3 Variedades en Compras

- La tabla `VariedadesCafe` se mueve del esquema `Inventario` al esquema
  `Compras` con `ALTER SCHEMA ... TRANSFER` (conserva datos, FKs e índices).
- Se actualiza el modelo EF y los nombres de índices a `UQ_Compras_...`.
- `CompraCafe` agrega:
  - `VariedadCafeId` (nullable solo para históricas; obligatoria en compras
    nuevas);
  - `VariedadCodigoAplicado` y `VariedadNombreAplicado` (snapshots).
- La administración (endpoints, permisos, pestaña) pasa a Compras.
- El lote sigue mostrando variedades, pero ahora derivadas de las compras
  consumidas; para lotes no mezclados se puede seguir guardando una variedad
  única como atributo de presentación.

### 2.4 Secado por etapas

Cada compra con `RequiereSecado = true` puede tener **varias etapas**. Cada
etapa representa una **porción distinta** de café:

- `PesoEntradaKg`: peso húmedo de la porción que entra a secado.
- `PesoFinalKg`: peso seco obtenido de esa porción.
- `FechaRecoleccion`, `FechaPesajeFinal`, `Observacion`, usuario.
- `ReduccionKg = PesoEntradaKg - PesoFinalKg`.
- `ReduccionPorcentaje = ReduccionKg / PesoEntradaKg * 100`.

Reglas:

- `PesoEntradaKg > 0` y `PesoFinalKg > 0`.
- `PesoFinalKg <= PesoEntradaKg`.
- La suma de `PesoEntradaKg` de todas las etapas no puede superar
  `PesoInicialKg` (con tolerancia de 0.001 kg).
- Cada etapa libera su `PesoFinalKg` como disponible de inmediato.
- No hay “cierre manual”. El saldo pendiente es
  `PesoInicialKg - suma(PesoEntradaKg)`.
- Cuando el pendiente llega a cero, la compra puede marcarse automáticamente
  `SecadoCompletado`; si no, sigue `Registrada`.
- La UI muestra el pendiente y permite seguir registrando etapas.

**Interpretación de “solo café completamente seco”:** cada etapa registrada
corresponde a una porción que ya terminó su secado; por eso su peso es
consumible. La compra puede tener otras porciones aún pendientes, pero el saldo
disponible siempre es café seco.

### 2.5 Inventario de materia prima

Se crea un registro de inventario **1:1 con cada compra**:

- `PesoDisponibleKg` (saldo actual).
- `PesoConsumidoKg` (neto de reversas).
- `RowVersion` para concurrencia.
- Timestamps.

Y un **ledger de movimientos** por compra:

- `EntradaCompra`: compra de tipo sin secado.
- `EntradaSecado`: cada etapa de secado.
- `ConsumoLote`: consumo desde un lote tostado.
- `ReversaConsumo`: reversa por eliminación de lote.
- `AjustePositivo` / `AjusteNegativo`.

El ledger es la fuente de auditoría. El saldo se actualiza en la misma
transacción que el movimiento y se protege con `RowVersion` para evitar doble
consumo concurrente.

### 2.6 Consumo desde Café tostado

El alta de lote se vuelve **transaccional y atómica**:

1. Valida lote, tueste, observación, consumos e ingresos iniciales.
2. Por cada compra seleccionada:
   - valida que exista, que tenga saldo y que el kg no supere el disponible;
   - descuenta el saldo;
   - registra `ConsumoLote` en el ledger;
   - incrementa `PesoConsumidoKg`.
3. Crea el lote.
4. Crea las existencias y movimientos iniciales de producto terminado.
5. Calcula:
   - `PesoMateriaPrimaKg` = suma de kg consumidos;
   - `PesoProducidoKg` = suma de kg de los ingresos iniciales;
   - `EsMezcla` = hay más de una variedad o más de un tipo/proceso;
   - `VariedadCafeId` y `TipoCompraCafeId` solo si no es mezcla;
   - listas de variedades/procesos derivadas de los consumos.
6. Si algo falla, no se guarda nada.

El mismo endpoint recibe `consumos` e `ingresos` para no dejar un lote creado
sin consumo o sin producto. El `CodigoLote` único evita doble consumo si el
cliente reintenta una creación ya confirmada.

### 2.7 Lotes históricos

Los lotes existentes no tienen consumos. Se consideran **sin trazabilidad**:

- Se muestran normalmente, con la marca “Sin trazabilidad de materia prima”.
- No admiten nuevos movimientos ni ventas hasta regularizarse.
- La regularización es una acción auditada:
  - el usuario selecciona compras y kg consumidos;
  - se descuenta saldo actual;
  - se registran movimientos de consumo con fecha del lote;
  - se completa `PesoMateriaPrimaKg`, `EsMezcla`, `PesoProducidoKg` y listas;
  - si no hay saldo suficiente, no se desbloquea.
- Los movimientos y ventas históricos ya existentes no se modifican.

### 2.8 Eliminación de lote y reversa

Se agrega eliminación lógica de lote con permiso `Inventario.Lotes.Eliminar`:

- Solo si no tiene ventas ni movimientos distintos a la producción inicial.
- Se registran `ReversaConsumo` por cada consumo del lote.
- Se devuelve el saldo a cada compra.
- El lote queda `Estado = Eliminado` y deja de mostrarse.
- El historial de la compra conserva el consumo y la reversa.

Para distinguir la producción inicial de movimientos posteriores se agrega
`OrigenMovimiento` a `MovimientoLoteCafe`:

- `ProduccionInicial`, `Venta`, `CancelacionVenta`, `AnulacionVenta`, `Ajuste`,
  `Otro`.

### 2.9 Rendimiento

- `PesoMateriaPrimaKg`: suma de kg de materia prima consumida.
- `PesoProducidoKg`: suma de kg de los ingresos iniciales del lote.
- `RendimientoPorcentaje = PesoProducidoKg / PesoMateriaPrimaKg * 100`.
- Se muestra en el detalle del lote y en el Dashboard.
- Para lotes históricos sin datos, se muestra “—” hasta regularizar.

### 2.10 Experiencia de usuario

**Compras de café** (`/compras/cafe`):

- Pestañas: `Compras`, `Inventario`, `Caficultores`, `Incentivos`,
  `Variedades`, `Tipos`.
- La pestaña `Tipos` es el único catálogo de proceso/tipo de compra.
- La pestaña `Inventario` muestra por compra: peso inicial, kg secados, kg
  consumidos, ajustes, kg disponibles y estado.
- El detalle de compra muestra: variedad, etapas de secado, movimientos y lotes
  que la consumieron.
- El formulario de compra exige variedad y tipo.
- El diálogo de secado permite múltiples etapas y muestra el pendiente.
- El diálogo de ajuste exige motivo y respeta el saldo disponible.

**Café tostado** (`/inventario/CafeTostado`):

- El alta de lote incluye una sección “Materia prima” con compras disponibles.
- Cada línea muestra: número de compra, caficultor, variedad, tipo, kg
  disponibles y kg a consumir.
- Se valida que el total no supere el disponible y que no haya compras
  repetidas.
- Se eliminan los selectores de variedad/proceso del lote; se derivan del
  consumo. Se conserva el tipo de tueste.
- El detalle muestra: mezcla, listas de variedades/procesos, kg de materia
  prima, kg producidos, rendimiento, consumos y estado de trazabilidad.
- Lotes históricos muestran “Sin trazabilidad” y botón “Regularizar”.

**Ventas**:

- Los lotes sin trazabilidad no se pueden seleccionar/vender.
- El panel de inventario disponible los muestra deshabilitados o los oculta con
  un aviso.

**Dashboard**:

- Nuevos KPIs: kg de materia prima disponible, kg consumidos en el período,
  compras pendientes de secado y kg pendientes de secado.
- La alerta de secado pendiente usa el peso pendiente real, no el estado.

---

## 3. Modelo de datos y relaciones necesarias

### 3.1 Entidades modificadas

| Entidad | Tabla | Cambios |
| --- | --- | --- |
| `CompraCafe` | `Compras.ComprasCafe` | `VariedadCafeId` nullable + snapshots de variedad; navegación a inventario, secados y movimientos. |
| `SecadoCompraCafe` | `Compras.SecadosCompraCafe` | Pasa de 1:1 a 1:N; agrega `PesoEntradaKg`; se elimina el índice único por compra. |
| `LoteCafeTerminado` | `Inventario.LotesCafeTerminado` | `TipoCompraCafeId` reemplaza a `TipoProcesoCafeId`; agrega `EsMezcla`, `PesoMateriaPrimaKg`, `PesoProducidoKg`, datos de regularización. |
| `MovimientoLoteCafe` | `Inventario.MovimientosLoteCafe` | Agrega `OrigenMovimiento`. |
| `VariedadCafe` | `Compras.VariedadesCafe` | Se mueve de esquema; sin cambios de columnas. |
| `TipoCompraCafe` | `Compras.TiposCompraCafe` | Absorbe el catálogo de procesos; sin columnas nuevas obligatorias. |
| `TipoProcesoCafe` | — | Se retira del modelo y la API; tabla legacy de auditoría. |

### 3.2 Entidades nuevas

| Entidad | Tabla | Campos principales |
| --- | --- | --- |
| `InventarioCompraCafe` | `Compras.InventarioCompraCafe` | `InventarioCompraCafeId`, `CompraCafeId` (único), `PesoDisponibleKg`, `PesoConsumidoKg`, `CreadoEn`, `ActualizadoEn`, `RowVersion`. |
| `MovimientoInventarioCompraCafe` | `Compras.MovimientosInventarioCompraCafe` | `MovimientoInventarioCompraCafeId`, `CompraCafeId`, `TipoMovimiento`, `PesoKg`, `FechaMovimiento`, `SecadoCompraCafeId?`, `LoteCafeId?`, `Referencia`, `Observacion`, `UsuarioId?`, `CreadoEn`. |

### 3.3 Enumeraciones nuevas

```csharp
public enum TipoMovimientoInventarioCompraCafe
{
    EntradaCompra = 1,
    EntradaSecado = 2,
    ConsumoLote = 3,
    ReversaConsumo = 4,
    AjustePositivo = 5,
    AjusteNegativo = 6,
}

public enum OrigenMovimientoLoteCafe
{
    ProduccionInicial = 1,
    Venta = 2,
    CancelacionVenta = 3,
    AnulacionVenta = 4,
    Ajuste = 5,
    Otro = 6,
}

public enum EstadoInventarioCompraCafe
{
    PendienteSecado = 1,   // requiere secado y no tiene etapas
    EnSecado = 2,          // tiene etapas y pendiente > 0
    SecadoCompletado = 3,  // pendiente = 0 o no requiere secado
    ParcialmenteUtilizada = 4,
    Agotada = 5,
}
```

`EstadoInventarioCompraCafe` puede ser un enum de dominio o un valor calculado
en Application/DTO. No necesita columna propia; se deriva de los pesos.

### 3.4 Relaciones

```mermaid
erDiagram
    CAFICULTOR ||--o{ COMPRA_CAFE : entrega
    TIPO_COMPRA_CAFE ||--o{ COMPRA_CAFE : clasifica
    VARIEDAD_CAFE ||--o{ COMPRA_CAFE : variedad
    COMPRA_CAFE ||--|| INVENTARIO_COMPRA_CAFE : saldo
    COMPRA_CAFE ||--o{ SECADO_COMPRA_CAFE : etapas
    COMPRA_CAFE ||--o{ MOVIMIENTO_INVENTARIO_COMPRA_CAFE : ledger
    LOTE_CAFE ||--o{ MOVIMIENTO_INVENTARIO_COMPRA_CAFE : consume
    LOTE_CAFE ||--o{ LOTE_CAFE_EXISTENCIA : existencias
    LOTE_CAFE_EXISTENCIA ||--o{ MOVIMIENTO_LOTE_CAFE : movimientos
    TIPO_COMPRA_CAFE ||--o{ LOTE_CAFE : tipo
    VARIEDAD_CAFE ||--o{ LOTE_CAFE : variedad
```

### 3.5 Reglas de integridad y concurrencia

- `InventarioCompraCafe.CompraCafeId` único.
- `PesoDisponibleKg >= 0` y `PesoConsumidoKg >= 0` (check constraints).
- `MovimientoInventarioCompraCafe.PesoKg > 0`.
- `EntradaSecado` exige `SecadoCompraCafeId` no nulo.
- `ConsumoLote` y `ReversaConsumo` exigen `LoteCafeId` no nulo.
- Índice filtrado único `(SecadoCompraCafeId) WHERE TipoMovimiento = 2` para
  impedir doble entrada por etapa.
- Índice filtrado único `(LoteCafeId, CompraCafeId) WHERE TipoMovimiento = 3`
  para impedir doble consumo del mismo lote contra la misma compra.
- El saldo se actualiza en la misma transacción y con `RowVersion`; si dos
  solicitudes compiten, una falla con 409 y no se consume dos veces.
- `PesoKg` y pesos se redondean a 3 decimales con
  `MidpointRounding.AwayFromZero`.
- Las fechas se manejan en UTC como el resto del sistema.

---

## 4. Reglas de negocio y validaciones

### 4.1 Creación de compra

- Caficultor existente y activo.
- Tipo de compra existente y activo.
- Variedad existente y activa.
- Fecha de compra no futura.
- `PesoInicialKg > 0`, máximo 3 decimales.
- `PrecioCarga > 0`, máximo 2 decimales.
- Incentivos existentes, activos, sin repetir.
- Observación máximo 250 caracteres.
- Cálculo de liquidación sin cambios.
- En la misma transacción:
  - crear compra, incentivos y evento de registro;
  - crear `InventarioCompraCafe`;
  - si no requiere secado: entrada por `PesoInicialKg`, saldo inicial =
    `PesoInicialKg`;
  - si requiere secado: saldo inicial = 0 y estado pendiente.

### 4.2 Secado por etapas

- La compra existe y requiere secado.
- `PesoEntradaKg > 0`, 3 decimales.
- `PesoEntradaKg <= pendiente` (tolerancia 0.001).
- `PesoFinalKg > 0`, 3 decimales.
- `PesoFinalKg <= PesoEntradaKg`.
- Fechas válidas: recolección no futura; pesaje final >= recolección; no futuro.
- Observación máximo 250.
- Registrar etapa + movimiento `EntradaSecado` + incrementar saldo.
- Actualizar estado de compra automáticamente si el pendiente llega a cero.
- No permitir etapas sobre compras eliminadas o inexistentes.
- La operación es transaccional y usa `RowVersion`.

### 4.3 Ajustes de inventario

- Solo sobre saldo disponible.
- `PesoKg > 0`, 3 decimales.
- Observación obligatoria, máximo 250.
- Ajuste negativo: `PesoKg <= PesoDisponibleKg`.
- Ajuste positivo: suma al saldo disponible.
- No ajusta peso pendiente de secado.
- Permiso `Compras.Inventario.Crear`.
- Registra movimiento y usuario.

### 4.4 Disponibilidad para Café tostado

Una compra es seleccionable si:

- existe y no está eliminada;
- `PesoDisponibleKg > 0`;
- si requiere secado, tiene al menos una etapa registrada (el saldo proviene de
  etapas, por lo que ya es café seco);
- si no requiere secado, tiene la entrada inicial.

La UI muestra los kg disponibles y valida que la suma solicitada no los supere.

### 4.5 Creación de lote tostado

- Código único, máximo 50, normalizado a mayúsculas.
- Fecha de producción requerida y no futura.
- Fecha de envasado opcional, no anterior a producción.
- Fecha de vencimiento calculada por backend (producción + 3 meses).
- Observación requerida, máximo 250.
- Tipo de tueste existente y activo.
- Al menos un consumo de materia prima.
- Cada consumo:
  - compra existente, no eliminada, con saldo;
  - `PesoKg > 0`, 3 decimales;
  - `PesoKg <= PesoDisponibleKg`;
  - sin compras repetidas en la misma solicitud.
- Ingresos iniciales:
  - presentación y tipo de café activos;
  - cantidad de paquetes > 0;
  - peso unitario coherente con la presentación.
- Cálculos:
  - `PesoMateriaPrimaKg` = suma de consumos;
  - `PesoProducidoKg` = suma de kg de ingresos iniciales;
  - `EsMezcla` = más de una variedad o más de un tipo;
  - si no es mezcla, guardar `VariedadCafeId` y `TipoCompraCafeId`;
  - si es mezcla, dejarlos nulos y mostrar listas.
- Todo en una sola transacción.
- `CodigoLote` único evita doble consumo por reintento.

### 4.6 Mezcla

- Se permite cualquier combinación de compras.
- `EsMezcla = true` si hay más de una variedad o más de un tipo/proceso.
- El lote no guarda un atributo único en mezcla; muestra las listas derivadas
  de los consumos.
- El detalle debe indicar claramente “Mezcla” y las variedades/procesos.

### 4.7 Lotes históricos

- Sin consumos registrados = `TrazabilidadCompleta = false`.
- No admiten `RegisterMovementAsync` ni ventas nuevas.
- Se muestran con la marca “Sin trazabilidad de materia prima”.
- Regularización:
  - permiso `Inventario.Lotes.Editar` + `Compras.Inventario.Ver/Crear`;
  - selecciona compras y kg;
  - descuenta saldo actual;
  - si no alcanza, falla y el lote sigue bloqueado;
  - registra consumos con fecha del lote;
  - completa campos de trazabilidad y desbloquea.
- No se modifican ventas ni movimientos históricos.

### 4.8 Eliminación de lote

- Permiso `Inventario.Lotes.Eliminar`.
- Solo si no tiene ventas ni movimientos distintos a `ProduccionInicial`.
- Revierte cada `ConsumoLote` con `ReversaConsumo`.
- Devuelve saldo a las compras.
- Marca lote `Eliminado` (baja lógica).
- Conserva el historial de consumo y reversa.
- Si hay ventas o ajustes, rechaza con mensaje claro.

### 4.9 Rendimiento

- `RendimientoPorcentaje = PesoProducidoKg / PesoMateriaPrimaKg * 100`.
- Si `PesoMateriaPrimaKg = 0`, no calcular.
- Redondear a 2 decimales para mostrar.
- No se captura un peso real adicional; se usan los ingresos iniciales.

### 4.10 Permisos

| Permiso | Uso |
| --- | --- |
| `Compras.Compras` | CRUD/consulta de compras. |
| `Compras.Tipos` | Catálogo único de tipo/proceso. |
| `Compras.Variedades` | Nuevo: catálogo de variedades en Compras. |
| `Compras.Inventario` | Ver inventario/movimientos; `Crear` para ajustes. |
| `Compras.Secado` | Registrar etapas de secado. |
| `Compras.Caficultores` | Caficultores. |
| `Compras.Incentivos` | Incentivos. |
| `Inventario.Lotes` | Crear/consultar/eliminar lotes; `Editar` para regularizar. |
| `Inventario.Existencias` | Existencias del café terminado. |
| `Inventario.Movimientos` | Movimientos del café terminado. |
| `Inventario.Presentaciones` | Presentaciones. |
| `Inventario.TiposCafe` | Tipos de café. |
| `Inventario.TiposTueste` | Tipos de tueste. |

Se retiran `Inventario.Variedades` e `Inventario.TiposProceso`.

**Migración de permisos:**

- `Inventario.Variedades:*` → `Compras.Variedades:*`.
- `Inventario.TiposProceso:*` → `Compras.Tipos:*`.
- Roles con `Inventario.Lotes.Crear` → agregar `Compras.Inventario:Ver`.
- Roles con `Compras.Compras.Ver` → agregar `Compras.Inventario:Ver`
  (recomendado para que puedan consultar saldos).
- Eliminar filas viejas de `RolesPermisos`.
- Verificar que el rol Admin reciba los permisos nuevos por el bootstrap.

---

## 5. Impacto en los módulos existentes

### 5.1 Domain

- `TipoProcesoCafe` se elimina.
- `TipoCompraCafe` se convierte en catálogo único.
- `CompraCafe` agrega variedad, snapshots, navegación a inventario y secados.
- `SecadoCompraCafe` pasa a colección y agrega `PesoEntradaKg`.
- `LoteCafeTerminado` cambia `TipoProcesoCafeId` por `TipoCompraCafeId` y agrega
  campos de trazabilidad.
- `MovimientoLoteCafe` agrega `OrigenMovimiento`.
- Nuevas entidades `InventarioCompraCafe` y
  `MovimientoInventarioCompraCafe`.

### 5.2 Application

- `CompraCafeService`: creación con inventario, secado múltiple, ajustes.
- `CompraCafeCatalogoService`: sin cambios de contrato salvo que ahora es el
  único catálogo.
- `CatalogoCafeService`: se retiran variedades y tipos de proceso.
- `LoteCafeService`: creación transaccional con consumos e ingresos; bloqueo de
  históricos; regularización; eliminación con reversa.
- `VentaService`: bloquear lotes sin trazabilidad.
- `DashboardService`: nuevos KPIs.
- Nuevos DTOs y puertos de persistencia.

### 5.3 Infrastructure

- `ProyectoCafeDbContext`: nuevas entidades, configuraciones, FKs, índices,
  check constraints.
- Nuevo repositorio de inventario de materia prima.
- `CompraCafeRepository`: incluir secados (colección), inventario, movimientos.
- `LoteCafeRepository`: incluir consumos y origen de movimientos.
- `DashboardRepository`: consultas de materia prima.
- Migraciones nuevas y script idempotente.

### 5.4 API

- Compras:
  - `GET /api/v1/compras/inventario`
  - `GET /api/v1/compras/inventario/{compraCafeId}`
  - `GET /api/v1/compras/inventario/{compraCafeId}/movimientos`
  - `POST /api/v1/compras/inventario/{compraCafeId}/ajustes`
  - `GET/POST/PUT/DELETE /api/v1/compras/variedades`
  - `POST /api/v1/compras/compras/{id}/secado` (multietapa)
  - `GET /api/v1/compras/compras` y `/{id}` con nuevos campos.
- Inventario:
  - `POST /api/v1/inventario/lotes` con `consumos` e `ingresos`.
  - `GET /api/v1/inventario/lotes/{id}` con consumos, mezcla y rendimiento.
  - `DELETE /api/v1/inventario/lotes/{id}`.
  - `POST /api/v1/inventario/lotes/{id}/regularizar-trazabilidad`.
- Se retiran:
  - `/api/v1/inventario/variedades`.
  - `/api/v1/inventario/tipos-proceso`.

### 5.5 Portal

- `compras/cafe/page.tsx`: nuevas pestañas y columnas.
- `inventario/CafeTostado/page.tsx`: quitar variedades/tipos proceso; agregar
  trazabilidad, rendimiento y regularización.
- Componentes nuevos: panel de inventario MP, diálogo de ajuste, panel de
  variedades.
- Componentes modificados: formulario de compra, detalle de compra, secado,
  alta de lote, paneles de catálogo, ventas, dashboard.
- `lib/compras`, `lib/inventario`, `lib/ventas`, `lib/dashboard`: tipos,
  helpers y validaciones.
- `messages/{es,en,fr,pt}.json`: nuevas etiquetas.
- `navigation.ts`, `route-access.ts`: permisos y accesos.

### 5.6 Ventas

- No cambia el cálculo de ventas.
- Se agrega validación de trazabilidad del lote.
- El panel de inventario disponible debe filtrar/avisar lotes bloqueados.
- Los movimientos de venta se marcan con `OrigenMovimiento = Venta`; las
  cancelaciones/anulaciones con su origen correspondiente.

### 5.7 Dashboard

- `GET /api/v1/dashboard/compras` agrega KPIs de materia prima.
- La alerta de secado pendiente usa peso pendiente real.
- No se agregan endpoints nuevos; se mantiene el permiso
  `Compras.Compras.Ver`.

### 5.8 Pruebas

- Actualizar pruebas existentes de Compras e Inventario por cambios de contrato.
- Nuevas pruebas de:
  - inventario y saldos;
  - secado múltiple;
  - ajustes;
  - consumo parcial y combinado;
  - mezcla;
  - concurrencia/doble consumo;
  - bloqueo y regularización de históricos;
  - eliminación con reversa;
  - permisos y catálogo de endpoints;
  - dashboard.
- Pruebas SQL de integración para constraints, concurrencia y migraciones.

### 5.9 Documentación

- `README.md`: el alcance ahora incluye inventario de materia prima.
- `DOCS/MANUAL_USUARIO_SISTEMA.md`: corregir la afirmación de que Compras no
  crea existencias; documentar secado por etapas, consumo, mezcla, rendimiento,
  históricos y eliminación.
- `server/api/README.md`: nuevas entidades, endpoints y reglas.
- `DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md`: este documento.
- Script de migración idempotente generado por EF.

---

## 6. Plan de implementación por fases

> Cada fase debe terminar con build, pruebas y migración probada. No se debe
> iniciar la siguiente sin cerrar la anterior. Las fases 1–4 cambian contrato
> de API; el Portal se actualiza en la misma fase para no dejar la aplicación
> rota.

| Fase | Nombre | Depende de | Resultado |
| --- | --- | --- | --- |
| 0 | Línea base y caracterización | — | Pruebas actuales verdes y datos de auditoría capturados. |
| 1 | Catálogos unificados y variedades en Compras | 0 | Un solo catálogo de proceso/tipo; variedades en Compras; compras con variedad. |
| 2 | Inventario de materia prima, secado por etapas y ajustes | 1 | Saldo por compra, ledger, secado múltiple y ajustes. |
| 3 | Consumo transaccional desde Café tostado | 2 | Lotes nuevos con trazabilidad, mezcla y rendimiento. |
| 4 | Lotes históricos, bloqueo, regularización y eliminación | 3 | Históricos bloqueados/regularizables; eliminación con reversa. |
| 5 | Dashboard, navegación, permisos e i18n | 2, 3 | KPIs de materia prima y experiencia completa. |
| 6 | Validación integral, documentación y despliegue | 1–5 | Migración reconciliada, pruebas completas y rollout seguro. |
| 7 | Limpieza de legado (post-release) | 6 | **Ejecutada:** retiro de `Compras.TiposProcesoCafeLegacy` y código temporal. |

### Fase 0 — Línea base y caracterización

- Ejecutar build/tests actuales y guardar resultados.
- Revisar y anotar los contratos actuales de Compras, Inventario y Ventas.
- Capturar conteos y sumas de la base actual:
  - compras, secados, lotes, existencias, movimientos;
  - tipos de compra, tipos de proceso, variedades;
  - roles/permisos.
- Crear pruebas de caracterización para no romper cálculo de liquidación,
  ventas y movimientos.
- No cambiar código productivo.

### Fase 1 — Catálogos unificados y variedades en Compras

- Fusionar `TipoProcesoCafe` en `TipoCompraCafe`.
- Mover `VariedadesCafe` al esquema `Compras`.
- Agregar variedad a `CompraCafe` y snapshots.
- Migrar lotes de `TipoProcesoCafeId` a `TipoCompraCafeId`.
- Retirar endpoints/permisos/UI de variedades y tipos de proceso de Inventario.
- Crear endpoints/permisos/UI de variedades en Compras.
- Actualizar pruebas y documentación de catálogos.

### Fase 2 — Inventario de materia prima, secado por etapas y ajustes

- Crear `InventarioCompraCafe` y `MovimientosInventarioCompraCafe`.
- Backfill de inventario para compras existentes.
- Crear entrada automática en compras sin secado.
- Convertir secado en colección y agregar `PesoEntradaKg`.
- Implementar ajustes con permiso y motivo.
- Crear endpoints y pestaña de inventario en Compras.
- Actualizar detalle de compra y diálogo de secado.
- Ajustar la consulta de secado pendiente del Dashboard para usar peso real.

### Fase 3 — Consumo transaccional desde Café tostado

- Extender el alta de lote con `consumos` e `ingresos`.
- Consumir materia prima en la misma transacción.
- Calcular mezcla, pesos y rendimiento.
- Actualizar el diálogo de alta de lote y el detalle del lote.
- Mostrar consumos en el detalle de compra.
- Pruebas de concurrencia y doble consumo.

### Fase 4 — Lotes históricos, bloqueo, regularización y eliminación

- Agregar `OrigenMovimiento` y backfill.
- Bloquear lotes sin trazabilidad en movimientos y ventas.
- Implementar regularización manual auditada.
- Implementar eliminación con reversa automática.
- Actualizar UI de Café tostado y Ventas.
- Pruebas de históricos, reversa y permisos.

### Fase 5 — Dashboard, navegación, permisos e i18n

- Agregar KPIs de materia prima al Dashboard.
- Actualizar alertas de secado pendiente.
- Actualizar navegación, route-access, etiquetas y traducciones.
- Auditar y migrar permisos de roles.
- Pruebas de dashboard, navegación y autorización.

### Fase 6 — Validación integral, documentación y despliegue

- Generar script idempotente de migraciones.
- Ejecutar pruebas completas backend/frontend.
- Probar migración en copia restaurada y reconciliar conteos/sumas.
- Actualizar manual, README y docs de API.
- Smoke test funcional completo.
- Ensayar rollback.

### Fase 7 — Limpieza de legado (post-release)

- Retirar `Compras.TiposProcesoCafeLegacy` después de una release estable.
- Eliminar código/columnas temporales.
- Actualizar documentación final.

### Orden y despliegue

1. Fase 0 en rama de trabajo, sin despliegue.
2. Fase 1 se despliega junto con el Portal actualizado (corte de catálogos).
3. Fase 2 se despliega con la pestaña de inventario; el alta de lote aún no
   consume.
4. Fase 3 se despliega con el nuevo alta de lote; los lotes nuevos consumen.
5. Fase 4 se despliega cuando la regularización esté disponible; antes de
   activar el bloqueo, ejecutar el reporte de lotes históricos.
6. Fase 5 y 6 cierran la experiencia y la validación.
7. Fase 7 solo después de una release estable.

> **Nota de cierre:** esta secuencia describe el orden **previsto** durante la
> planificación. Las fases 1–5 ya están implementadas y la Fase 6 las valida como
> una sola release. El orden real de la ventana de despliegue está en
> [`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md).

> **Recomendación original:** desplegar la Fase 4 (bloqueo) con una bandera de
> configuración `Trazabilidad:BloquearLotesHistoricos` (default `true` en
> producción) para poder desactivar el bloqueo temporalmente si la operación lo
> necesita mientras regulariza lotes. **La bandera no se implementó en la
> release de cierre**; la operación debe regularizar los lotes antes de reabrir.
> Ver [`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md).

---

## 7. Riesgos, migraciones y consideraciones para no perder información

### 7.1 Riesgos principales

| Riesgo | Impacto | Mitigación |
| --- | --- | --- |
| Mapeo incorrecto de `TipoProcesoCafe` a `TipoCompraCafe` | Lotes con proceso equivocado o nulo | Auditoría previa por código/nombre; mapeo determinista; tabla legacy; reporte de no mapeados. |
| Pérdida de datos al mover/drop tablas | Irreversible sin backup | `ALTER SCHEMA` para variedades; tabla legacy para tipos de proceso; backup completo; script `Down` probado. |
| Backfill de inventario duplicado | Saldos inflados | Backfill set-based por estado; conciliación de sumas; probar en copia. |
| Compras con estado “SecadoCompletado” sin fila de secado | Saldo faltante o inflado | Reporte previo; tratar como pendiente y regularizar con ajuste. |
| Secado por etapas mal interpretado | Saldos incorrectos | `PesoEntradaKg` por porción; suma de entradas <= peso inicial; suma de salidas <= entradas; tolerancia 0.001. |
| Doble consumo concurrente | Inventario negativo o consumo duplicado | Transacción + `RowVersion` + check de saldo + índices filtrados; prueba SQL. |
| Reintento de alta de lote | Doble consumo | `CodigoLote` único; el reintento falla sin consumir. |
| Bloqueo de lotes históricos | Operación detenida | Reporte previo; UI de regularización; bandera de configuración; plan de regularización. |
| Eliminación de lote con ventas | Inconsistencia comercial | Solo si no hay ventas/ajustes; `OrigenMovimiento`; validación en servicio. |
| Permisos viejos retirados | Usuarios sin acceso | Migración de `RolesPermisos`; pruebas de autorización; reporte antes/después. |
| Contrato de API roto | Portal roto | Cambios coordinados en la misma fase; pruebas de contrato; no hay clientes externos conocidos. |
| Rendimiento de consultas | Listados lentos | Índices por compra/fecha/lote; proyecciones; evitar N+1. |
| Redondeo | Diferencias de saldo | 3 decimales, `AwayFromZero`, tolerancia 0.001 en validaciones. |
| Documentación contradictoria | Errores operativos | Actualizar manual/README en Fase 6; revisar afirmaciones antiguas. |

### 7.2 Estrategia de migraciones

- Una migración EF por fase, con nombre descriptivo:
  - `UnificarCatalogoProcesosYVariedades`.
  - `AgregarInventarioMateriaPrimaYSecadoPorEtapas`.
  - `AgregarTrazabilidadConsumoLote`.
  - `AgregarOrigenMovimientoYRegularizacion`.
- Cada migración debe ser idempotente al generar el script y probarse en SQL
  Server real (no solo InMemory).
- Las actualizaciones de datos deben ser set-based, no fila por fila.
- No usar `EnsureCreated` ni aplicar migraciones automáticamente en producción;
  seguir el flujo actual con `tools/sqlserver-migrate-current.sql`.

### 7.3 Backfill de inventario

Para cada compra existente:

| Caso | Saldo inicial | Movimiento |
| --- | --- | --- |
| `RequiereSecadoAplicado = false` | `PesoInicialKg` | `EntradaCompra` |
| `RequiereSecadoAplicado = true` y tiene secado | `PesoFinalKg` | `EntradaSecado` |
| `RequiereSecadoAplicado = true` y no tiene secado | `0` | Ninguno (pendiente) |

- `PesoConsumidoKg = 0` para todas (no había consumo antes).
- `PesoEntradaKg` de secados existentes = `PesoInicialKg` (el único secado
  procesó toda la compra).
- `Estado` de compras sin secado requerido puede quedar `SecadoCompletado` o
  `Registrada`; la UI usa el estado calculado de inventario.
- Si una compra tiene `Estado = SecadoCompletado` pero no tiene fila de secado,
  **no inventar** un peso: dejarla pendiente y reportarla para ajuste manual.

### 7.4 Conciliación posterior

Ejecutar y comparar contra la línea base:

- Número de compras = número de filas de `InventarioCompraCafe`.
- Por compra: `PesoDisponibleKg` = suma de movimientos con signo.
- `PesoConsumidoKg` = suma(`ConsumoLote`) - suma(`ReversaConsumo`).
- Ningún `PesoDisponibleKg < 0`.
- Suma de `EntradaSecado` = suma de `PesoFinalKg` de secados.
- Suma de `PesoEntradaKg` de secados <= `PesoInicialKg` por compra.
- Cada lote con consumo tiene `PesoMateriaPrimaKg = suma(ConsumoLote)`.
- Cada lote con `PesoProducidoKg` tiene como suma los movimientos
  `ProduccionInicial`.
- Todo lote histórico sin consumo sigue bloqueado hasta regularizar.
- Todo `TipoProcesoCafe` legacy tiene equivalente en `TiposCompraCafe`.
- Roles con permisos viejos tienen los nuevos.

### 7.5 Rollback

- **Antes de migrar:** backup completo de la base y del script actual.
- **Rollback de aplicación:** la versión anterior no es compatible con el
  esquema nuevo (se retiran tablas/columnas). El rollback seguro es:
  1. restaurar el backup;
  2. desplegar la imagen anterior;
  3. verificar `/health/ready` y smoke test.
- **Rollback de esquema:** cada migración debe tener `Down` probado en copia.
  Para la fusión de catálogos, el `Down` recrea `TiposProcesoCafe` desde la
  tabla legacy y revierte la columna del lote. No se garantiza recuperar
  procesos que no existían antes; por eso el backup es obligatorio.
- **Ventana de mantenimiento:** las fases 1 y 4 son las más sensibles; ejecutar
  en ventana baja y con la API detenida o en modo mantenimiento.

### 7.6 Checklist pre/post despliegue

**Pre:**

- [ ] Backup completo.
- [ ] Reporte de tipos de proceso vs tipos de compra.
- [ ] Reporte de lotes con proceso no mapeable.
- [ ] Reporte de compras con estado de secado inconsistente.
- [ ] Reporte de lotes históricos y ventas/movimientos.
- [ ] Script de migración revisado y probado en copia.
- [ ] Pruebas backend/frontend verdes.

**Post:**

- [ ] Migración aplicada sin errores.
- [ ] Conteos y sumas reconciliados.
- [ ] Login y permisos verificados.
- [ ] Compra sin secado genera saldo.
- [ ] Compra con secado por etapas libera saldo.
- [ ] Alta de lote consume y no permite exceder saldo.
- [ ] Lote mezcla muestra listas.
- [ ] Lote histórico bloqueado y regularizable.
- [ ] Eliminación de lote revierte consumo.
- [ ] Dashboard muestra KPIs.
- [ ] Smoke test completo.

---

## 8. Prompts por fase

> **Contexto común para todas las sesiones.** Antes de ejecutar cualquier
> prompt, la sesión debe:
>
> 1. Leer este documento completo, en especial las decisiones confirmadas y la
>    fase correspondiente.
> 2. Revisar el estado real del repositorio (`git status`, rama, últimos
>    commits) y no asumir que el código coincide con el plan si hay cambios
>    posteriores.
> 3. Respetar Clean Architecture: `Domain` → `Application` →
>    `Infrastructure`/`API`. Los endpoints no usan `ProyectoCafeDbContext`.
> 4. Usar `OperationResult`/`OperationResult<T>`, `IUnitOfWork`,
>    `TimeProvider`, `RowVersion`, validaciones con diccionarios de errores y
>    el patrón de repositorios existente.
> 5. Mantener el estilo de nombres, DTOs, migraciones, permisos, pruebas y
>    mensajes del proyecto.
> 6. No modificar módulos no relacionados salvo el impacto estrictamente
>    necesario.
> 7. Ejecutar las validaciones indicadas y reportar resultados.
>
> **Validación base del backend:**
>
> ```powershell
> Set-Location C:\ProyectoCafe\server\api
> dotnet build ProyectoCafe.sln --configuration Release -warnaserror
> dotnet test ProyectoCafe.sln --configuration Release
> ```
>
> **Validación base del Portal:**
>
> ```powershell
> Set-Location C:\ProyectoCafe\Portal
> npm ci
> npm run lint
> npm run type-check
> npm test
> npm run build
> ```

---

### Prompt 0 — Línea base y caracterización

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md completo.
- Revisa server/api/README.md, README.md y DOCS/MANUAL_USUARIO_SISTEMA.md.
- Revisa el estado real del repo y no asumas que el plan ya está implementado.

OBJETIVO
Capturar una línea base confiable del comportamiento actual antes de tocar
Compras de café y Café tostado, y dejar pruebas de caracterización que protejan
la liquidación de compras, el inventario de café terminado, las ventas y los
movimientos.

ALCANCE
- Solo análisis, pruebas de caracterización y documentación de línea base.
- No cambiar entidades, endpoints, migraciones ni pantallas productivas.
- No modificar la base de datos.

ARCHIVOS Y COMPONENTES A REVISAR
- ProyectoCafe.Domain/Entities/CompraCafe.cs, SecadoCompraCafe.cs,
  TipoCompraCafe.cs, TipoProcesoCafe.cs, LoteCafeTerminado.cs,
  MovimientoLoteCafe.cs.
- ProyectoCafe.Application/Services/CompraCafeService.cs,
  CompraCafeCatalogoService.cs, CatalogoCafeService.cs, LoteCafeService.cs,
  VentaService.cs, DashboardService.cs.
- ProyectoCafe.Infrastructure/Data/ProyectoCafeDbContext.cs y migraciones.
- ProyectoCafe.API/Endpoints/ComprasCafeEndpoints.cs,
  InventarioCafeEndpoints.cs, VentasEndpoints.cs, DashboardEndpoints.cs.
- ProyectoCafe.Tests/ComprasCafe*, InventarioCafe*, Ventas*, Dashboard*.
- Portal/src/lib/compras, lib/inventario, lib/ventas, lib/dashboard y pruebas.

TAREAS
1. Ejecutar build y pruebas actuales; registrar resultados y fallos previos.
2. Documentar los contratos actuales de:
   - creación y secado de compras;
   - alta de lote y movimientos;
   - ventas y cancelaciones;
   - dashboard de compras e inventario.
3. Identificar y anotar los puntos exactos donde el manual contradice el nuevo
   objetivo (por ejemplo, “Compras no crea existencias”).
4. Agregar pruebas de caracterización solo si falta cobertura crítica; no
   reescribir pruebas existentes.
5. Crear un anexo breve en DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md o un
   archivo DOCS/LINEA-BASE-TRAZABILIDAD.md con:
   - comandos ejecutados;
   - resultados;
   - conteos/sumas de referencia (si hay base disponible);
   - riesgos detectados.
6. No avanzar a la Fase 1.

VALIDACIONES
- Build Release con -warnaserror.
- dotnet test completo.
- npm run lint, type-check, test y build.
- Si no hay base de datos disponible, indicarlo y dejar las consultas de
  auditoría preparadas, sin inventar datos.

CRITERIOS DE ACEPTACIÓN
- Existe un documento de línea base con resultados verificables.
- Las pruebas actuales siguen verdes o se documenta cualquier fallo previo.
- No hay cambios productivos ni migraciones.
- Queda claro qué contratos no se deben romper en las siguientes fases.

RESTRICCIONES
- No modificar código productivo, entidades, endpoints ni migraciones.
- No ejecutar migraciones contra bases reales.
- No asumir reglas de negocio no documentadas.
```

---

### Prompt 1 — Catálogos unificados y variedades en Compras

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md, secciones 0, 2.2, 2.3,
  3, 4.1, 5 y 7.
- Revisa el estado real del repo. Si la Fase 0 dejó un documento de línea base,
  léelo.
- Respeta Clean Architecture y las convenciones actuales.

OBJETIVO
Eliminar la duplicidad de catálogos y centralizar en Compras de café la
administración de variedades y del tipo/proceso. Al terminar, debe existir un
solo catálogo TipoCompraCafe (con RequiereSecado y liquidación), VariedadCafe
debe vivir en el esquema Compras, y cada compra nueva debe registrar variedad.

ALCANCE
- Fusionar TipoProcesoCafe en TipoCompraCafe.
- Mover VariedadesCafe del esquema Inventario al esquema Compras.
- Agregar VariedadCafeId y snapshots de variedad a CompraCafe.
- Migrar LotesCafeTerminado.TipoProcesoCafeId a TipoCompraCafeId.
- Mover endpoints/permisos/pestañas de variedades a Compras.
- Retirar endpoints/permisos/pestañas de tipos de proceso de Inventario.
- Actualizar pruebas y documentación de catálogos.
- No implementar todavía inventario de materia prima, secado múltiple ni
  consumo desde lotes.

ARCHIVOS Y COMPONENTES A REVISAR
- Domain: TipoCompraCafe.cs, TipoProcesoCafe.cs, VariedadCafe.cs,
  CompraCafe.cs, LoteCafeTerminado.cs.
- Application: CompraCafeCatalogoService.cs, CatalogoCafeService.cs,
  CompraCafeService.cs, LoteCafeService.cs, DTOs/Compras/ComprasCafeDtos.cs,
  DTOs/Inventario/InventarioCafeDtos.cs, ICatalogoCafeRepository.cs.
- Infrastructure: ProyectoCafeDbContext.cs, CatalogoCafeRepository.cs,
  CompraCafeRepository.cs, LoteCafeRepository.cs, migraciones.
- API: ComprasCafeEndpoints.cs, InventarioCafeEndpoints.cs,
  Permissions.cs, PermissionCatalogService.
- Portal: app/compras/cafe/page.tsx,
  app/inventario/CafeTostado/page.tsx,
  components/compras/compra-cafe-form-dialog.tsx,
  components/compras/compra-cafe-detalle-dialog.tsx,
  components/compras/compra-catalogo-panel.tsx,
  components/inventario/catalogo-cafe-*.tsx,
  lib/compras/cafe.ts, lib/compras/catalogos.ts,
  lib/inventario/cafe.ts, lib/inventario/catalogos.ts,
  lib/auth/route-access.ts, lib/navigation.ts,
  messages/es.json, en.json, fr.json, pt.json.
- Tests: ComprasCafe*, InventarioCafe*, compras-*.test.ts,
  inventario-catalogos.test.ts, navigation.test.ts, route-access.test.ts.

TAREAS
1. Crear una migración EF con nombre descriptivo
   (UnificarCatalogoProcesosYVariedades) que:
   - agregue VariedadCafeId y snapshots de variedad a ComprasCafe;
   - mueva Inventario.VariedadesCafe a Compras.VariedadesCafe con
     ALTER SCHEMA ... TRANSFER, conservando datos, FKs e índices;
   - agregue TipoCompraCafeId a Inventario.LotesCafeTerminado;
   - inserte en TiposCompraCafe los TiposProcesoCafe que no tengan equivalente
     por código (o nombre, con regla documentada), con valores seguros:
     RequiereSecado = 1, PorcentajePrecioCarga = 100, ValorAdicionalPorKg = 0,
     Estado copiado;
   - backfillee LotesCafeTerminado.TipoCompraCafeId desde TipoProcesoCafeId;
   - elimine la FK/columna TipoProcesoCafeId;
   - conserve la tabla vieja como Compras.TiposProcesoCafeLegacy (no mapeada
     por EF) para auditoría;
   - agregue FKs e índices nuevos.
   El Down debe revertir el esquema hasta donde sea posible y estar probado en
   copia. Documenta que el rollback real requiere backup.
2. Actualizar Domain: eliminar TipoProcesoCafe; LoteCafeTerminado usa
   TipoCompraCafeId; CompraCafe agrega variedad y snapshots; ajustar
   navegaciones.
3. Actualizar Application:
   - retirar variedades y tipos de proceso de CatalogoCafeService;
   - agregar variedades a CompraCafeCatalogoService o a un servicio de catálogo
     de Compras;
   - validar variedad obligatoria y activa en CreateCompraAsync;
   - mapear snapshots y DTOs;
   - actualizar LoteCafeService para TipoCompraCafeId y listas de tipos.
4. Actualizar Infrastructure: DbContext, repositorios, configuraciones,
   índices y nombres de constraints.
5. Actualizar API:
   - mover variedades a /api/v1/compras/variedades;
   - retirar /api/v1/inventario/variedades y /tipos-proceso;
   - agregar permiso Compras.Variedades;
   - retirar Inventario.Variedades e Inventario.TiposProceso de
     Permissions.Modulos.All;
   - migrar RolesPermisos:
     Inventario.Variedades:* -> Compras.Variedades:*;
     Inventario.TiposProceso:* -> Compras.Tipos:*;
     eliminar filas viejas.
6. Actualizar Portal:
   - mover la pestaña Variedades a /compras/cafe;
   - retirar Variedades y Tipos de proceso de /inventario/CafeTostado;
   - el catálogo Tipos de Compras pasa a ser el único catálogo de
     proceso/tipo; actualizar etiquetas y ayudas;
   - agregar el selector de variedad al formulario de compra;
   - mostrar variedad en listado/detalle de compra;
   - actualizar el lote para usar TipoCompraCafeId y listas;
   - actualizar route-access, navigation y traducciones.
7. Actualizar pruebas backend y Portal; agregar pruebas de migración/mapeo.
8. Actualizar README, server/api/README.md y el manual en las secciones de
   catálogos y alcance.

VALIDACIONES
- Build Release con -warnaserror y dotnet test.
- npm run lint, type-check, test, build.
- Generar el script idempotente:
  dotnet ef migrations script --idempotent --project ProyectoCafe.Infrastructure
  --startup-project ProyectoCafe.API --output ..\..\tools\sqlserver-migrate-current.sql
- Probar la migración en una copia restaurada.
- Consultas de auditoría:
  - todo TipoProcesoCafe tiene equivalente en TiposCompraCafe;
  - todo lote con proceso tiene TipoCompraCafeId;
  - no hay FKs rotas;
  - los roles conservan acciones equivalentes.
- Verificar que no queden referencias de código a TipoProcesoCafe salvo la
  tabla legacy/migración.

CRITERIOS DE ACEPTACIÓN
- Existe un solo catálogo de proceso/tipo: TipoCompraCafe.
- VariedadesCafe vive en el esquema Compras y su administración está en Compras.
- Las compras nuevas exigen variedad; las históricas muestran “No especificado”.
- Los lotes históricos conservan su proceso mediante el mapeo a TipoCompraCafe.
- Los endpoints viejos de variedades/tipos de proceso ya no existen.
- El catálogo de permisos muestra Compras.Variedades y ya no muestra
  Inventario.Variedades/TiposProceso.
- Build, pruebas y migración pasan; el script es idempotente.
- No se implementó todavía inventario de materia prima ni consumo.

RESTRICCIONES
- No usar EnsureCreated.
- No perder datos: tabla legacy y backup.
- No cambiar reglas de liquidación ni de ventas.
- No modificar módulos no relacionados.
```

---

### Prompt 2 — Inventario de materia prima, secado por etapas y ajustes

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md, secciones 0, 2.1, 2.4,
  2.5, 3, 4.1–4.4, 5 y 7.
- Verifica que la Fase 1 ya esté implementada: un solo catálogo
  TipoCompraCafe, variedades en Compras y compras con variedad.
- Revisa el estado real del repo.

OBJETIVO
Crear el inventario de materia prima por compra, con ledger de movimientos,
secado por etapas y ajustes auditados. Al terminar, cada compra debe tener
peso comprado, secado, consumido (cero por ahora), ajustado y disponible, y la
pantalla de Compras debe permitir consultarlo.

ALCANCE
- Crear InventarioCompraCafe y MovimientosInventarioCompraCafe.
- Backfill de inventario para compras existentes.
- Crear entrada automática para compras sin secado.
- Convertir SecadoCompraCafe en colección 1:N y agregar PesoEntradaKg.
- Implementar ajustes positivos/negativos con permiso y motivo.
- Endpoints y pestaña de inventario en Compras.
- Actualizar detalle de compra y diálogo de secado.
- Ajustar la consulta de secado pendiente del Dashboard para usar peso real.
- No implementar aún el consumo desde lotes tostados.

ARCHIVOS Y COMPONENTES A REVISAR
- Domain: CompraCafe.cs, SecadoCompraCafe.cs, TipoCompraCafe.cs, nuevas
  entidades/enums.
- Application: CompraCafeService.cs, DTOs/Compras/ComprasCafeDtos.cs,
  ICompraCafeRepository.cs, IUnitOfWork.cs, nuevos DTOs/puertos.
- Infrastructure: ProyectoCafeDbContext.cs, CompraCafeRepository.cs,
  nuevo repositorio, migraciones, DashboardRepository.cs.
- API: ComprasCafeEndpoints.cs, Permissions.cs.
- Portal: app/compras/cafe/page.tsx,
  components/compras/compra-cafe-form-dialog.tsx,
  compra-cafe-detalle-dialog.tsx, secado-dialog.tsx,
  nuevos inventario-materia-prima-panel.tsx y ajuste-inventario-dialog.tsx,
  lib/compras/cafe.ts, lib/compras/operations.ts,
  lib/dashboard/*, messages/*.json.
- Tests: ComprasCafeModelTests, ComprasCafeServiceTests,
  ComprasCafeEndpointTests, DashboardComprasEndpointTests,
  compras-*.test.ts, dashboard-*.test.ts.

TAREAS
1. Crear la migración AgregarInventarioMateriaPrimaYSecadoPorEtapas:
   - crear Compras.InventarioCompraCafe con CompraCafeId único,
     PesoDisponibleKg, PesoConsumidoKg, timestamps y RowVersion;
   - crear Compras.MovimientosInventarioCompraCafe con los campos del plan;
   - agregar PesoEntradaKg a SecadosCompraCafe, backfill con PesoInicialKg de
     la compra y luego hacerla NOT NULL;
   - eliminar el índice único por CompraCafeId de secados y crear índice no
     único;
   - backfill de inventario:
     * sin secado requerido: saldo = PesoInicialKg + movimiento EntradaCompra;
     * con secado existente: saldo = PesoFinalKg + movimiento EntradaSecado;
     * con secado requerido sin secado: saldo = 0, sin movimiento;
   - check constraints e índices filtrados;
   - no inventar datos para compras con estado inconsistente; reportarlas.
2. Implementar Domain/Application/Infrastructure:
   - CompraCafeService.CreateCompraAsync crea inventario y entrada en la misma
     transacción;
   - RegistrarSecadoAsync permite múltiples etapas, valida PesoEntradaKg,
     pendiente, PesoFinalKg <= PesoEntradaKg, fechas, y libera saldo;
   - ajuste de inventario con validación de saldo y observación obligatoria;
   - consultas de inventario, movimientos y detalle por compra;
   - estado calculado EstadoInventarioCompraCafe;
   - RowVersion y transacciones para concurrencia.
3. Crear endpoints:
   - GET /api/v1/compras/inventario
   - GET /api/v1/compras/inventario/{compraCafeId}
   - GET /api/v1/compras/inventario/{compraCafeId}/movimientos
   - POST /api/v1/compras/inventario/{compraCafeId}/ajustes
   - actualizar POST /api/v1/compras/compras/{id}/secado para múltiples etapas.
4. Permisos:
   - agregar Compras.Inventario (Ver/Crear);
   - migrar RolesPermisos para que los roles que crean/ven compras o crean
     lotes tengan Compras.Inventario:Ver;
   - el ajuste requiere Compras.Inventario:Crear.
5. Actualizar Portal:
   - nueva pestaña Inventario en /compras/cafe;
   - tabla con kg comprados/secados/consumidos/ajustados/disponibles/estado;
   - filtros por caficultor, variedad, tipo, estado y disponibilidad;
   - detalle de compra con variedad, etapas de secado, movimientos y resumen;
   - diálogo de secado con PesoEntradaKg, pendiente y validaciones;
   - diálogo de ajuste con motivo y tipo;
   - actualizar traducciones y estados.
6. Actualizar DashboardRepository/Service para que la alerta de secado
   pendiente use PesoInicialKg - suma(PesoEntradaKg), no el estado.
7. Actualizar pruebas backend/Portal y agregar pruebas de:
   - compra sin secado disponible de inmediato;
   - compra con secado en cero hasta la primera etapa;
   - varias etapas suman saldo;
   - no se puede secar más que el pendiente;
   - no se puede ajustar más que el disponible;
   - backfill correcto.

VALIDACIONES
- Build/test backend y Portal.
- Generar script idempotente y probarlo en copia.
- Conciliación:
  - una fila de inventario por compra;
  - saldo = suma de movimientos con signo;
  - ninguna compra con saldo negativo;
  - suma de entradas de secado = suma de PesoFinalKg;
  - suma de PesoEntradaKg <= PesoInicialKg.
- Prueba SQL de concurrencia de secado/ajuste.

CRITERIOS DE ACEPTACIÓN
- Cada compra tiene inventario y historial de movimientos.
- Compras sin secado quedan disponibles con peso inicial.
- Compras con secado liberan saldo por etapa; el pendiente se calcula bien.
- Los ajustes respetan el saldo y exigen motivo/permiso.
- La pestaña Inventario muestra los cuatro totales y el detalle.
- El Dashboard no cuenta como pendiente el café ya secado.
- Build, pruebas y migración pasan.
- No se implementó aún consumo desde lotes.

RESTRICCIONES
- No usar DbContext en endpoints.
- No duplicar el ledger ni el saldo de forma inconsistente.
- No permitir saldo negativo.
- No inventar datos en el backfill.
```

---

### Prompt 3 — Consumo transaccional desde Café tostado y trazabilidad del lote

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md, secciones 0, 2.6, 2.9,
  3, 4.5, 4.6, 4.9, 5 y 7.
- Verifica que las Fases 1 y 2 estén implementadas: catálogo único, variedades
  en Compras, inventario por compra, secado por etapas y ajustes.
- Revisa el estado real del repo.

OBJETIVO
Hacer que el alta de un lote de Café tostado consuma materia prima del
inventario de Compras en la misma transacción, registre los consumos y calcule
mezcla y rendimiento. Al terminar, un lote nuevo no puede existir sin
trazabilidad de materia prima.

ALCANCE
- Extender CreateLoteCafeRequest con consumos e ingresos iniciales.
- Consumir inventario de forma atómica.
- Registrar movimientos ConsumoLote y actualizar saldos.
- Agregar EsMezcla, PesoMateriaPrimaKg y PesoProducidoKg al lote.
- Actualizar DTOs, endpoints, alta de lote, detalle y pruebas.
- No implementar todavía bloqueo/regularización de históricos ni eliminación
  con reversa.

ARCHIVOS Y COMPONENTES A REVISAR
- Domain: LoteCafeTerminado.cs, InventarioCompraCafe.cs,
  MovimientoInventarioCompraCafe.cs, CompraCafe.cs.
- Application: LoteCafeService.cs, CompraCafeService.cs,
  DTOs/Inventario/InventarioCafeDtos.cs, DTOs/Compras/ComprasCafeDtos.cs,
  ILoteCafeRepository.cs, IInventarioCompraCafeRepository.cs.
- Infrastructure: LoteCafeRepository.cs, InventarioCompraCafeRepository.cs,
  ProyectoCafeDbContext.cs, migraciones.
- API: InventarioCafeEndpoints.cs.
- Portal: components/inventario/create-lote-dialog.tsx,
  app/inventario/CafeTostado/page.tsx,
  lib/inventario/operations.ts, lib/inventario/cafe.ts,
  lib/compras/cafe.ts, messages/*.json.
- Tests: InventarioCafeServiceTests, InventarioCafeEndpointTests,
  ComprasCafe*Tests, inventario-operations.test.ts,
  inventario-cafe.test.ts.

TAREAS
1. Crear la migración AgregarTrazabilidadConsumoLote:
   - agregar EsMezcla (default false), PesoMateriaPrimaKg y PesoProducidoKg a
     LotesCafeTerminado;
   - backfill de PesoProducidoKg desde los movimientos Ingreso existentes, si
     es posible; si no, dejarlo nulo;
   - no backfillear consumos históricos.
2. Extender CreateLoteCafeRequest:
   - Consumos: lista de { compraCafeId, pesoKg };
   - Ingresos: lista de { presentacionCafeId, tipoCafeId, cantidadPaquetes };
   - mantener código, fecha de producción, envasado opcional, observación y
     tipo de tueste;
   - retirar la obligatoriedad de variedad y tipo de proceso; se derivan.
3. Implementar LoteCafeService.CreateLoteAsync en una sola transacción:
   - validar lote, tueste, observación, consumos e ingresos;
   - validar compras existentes, con saldo y sin repetir;
   - descontar saldo y registrar ConsumoLote;
   - crear lote, existencias y movimientos iniciales de producto terminado;
   - calcular PesoMateriaPrimaKg, PesoProducidoKg, EsMezcla, variedad/tipo
     único si no hay mezcla y listas si hay mezcla;
   - usar RowVersion y devolver 409 ante conflicto;
   - si algo falla, rollback total.
4. Actualizar DTOs:
   - LoteCafeResumenDto y DetalleDto con EsMezcla, PesoMateriaPrimaKg,
     PesoProducidoKg, RendimientoPorcentaje, listas de variedades/tipos,
     consumos y TrazabilidadCompleta.
   - CompraCafeDetalleDto con el historial de consumos y lotes asociados.
5. Actualizar endpoints:
   - POST /api/v1/inventario/lotes con el nuevo contrato;
   - GET /api/v1/inventario/lotes/{id} con consumos y rendimiento;
   - GET /api/v1/compras/compras/{id} con consumos/lotes.
6. Actualizar Portal:
   - alta de lote con sección Materia prima: compra, caficultor, variedad,
     tipo, kg disponibles, kg a consumir;
   - validar total, duplicados y saldo;
   - enviar consumos e ingresos en un solo POST;
   - eliminar selectores de variedad/proceso del lote; conservar tueste;
   - detalle del lote con mezcla, listas, kg, rendimiento y consumos;
   - detalle de compra con lotes asociados.
7. Actualizar pruebas:
   - consumo parcial de una compra;
   - combinación de varias compras;
   - lote mezcla;
   - saldo insuficiente no crea nada;
   - compra repetida en la misma solicitud;
   - concurrencia/doble consumo (SQL);
   - rendimiento y redondeo.

VALIDACIONES
- Build/test backend y Portal.
- Generar script idempotente y probarlo en copia.
- Conciliación:
  - PesoMateriaPrimaKg = suma de ConsumoLote del lote;
  - saldo de compra = entradas - consumos - ajustes;
  - ningún saldo negativo;
  - no hay dos consumos activos del mismo lote contra la misma compra.
- Prueba SQL de dos altas concurrentes sobre la misma compra: solo una debe
  consumir.

CRITERIOS DE ACEPTACIÓN
- Un lote nuevo exige al menos un consumo y no se crea si no hay saldo.
- Se permiten consumos parciales y combinación de compras.
- El lote mezcla se marca y muestra listas de variedades/procesos.
- El detalle muestra kg de materia prima, kg producidos y rendimiento.
- El historial de la compra muestra los lotes que la consumieron.
- No hay doble consumo por concurrencia ni por reintento.
- Build, pruebas y migración pasan.
- No se implementó aún bloqueo/regularización de históricos ni eliminación.

RESTRICCIONES
- No permitir consumo fuera de transacción.
- No confiar en el cliente para los cálculos de mezcla o rendimiento.
- No crear el lote si falla cualquier consumo o ingreso.
- No modificar ventas en esta fase.
```

---

### Prompt 4 — Lotes históricos, bloqueo, regularización y eliminación con reversa

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md, secciones 0, 2.7, 2.8,
  3, 4.7, 4.8, 5 y 7.
- Verifica que las Fases 1–3 estén implementadas: inventario, consumo
  transaccional y trazabilidad del lote.
- Revisa el estado real del repo y el reporte de lotes históricos.

OBJETIVO
Bloquear los lotes históricos sin trazabilidad, permitir regularizarlos de
forma auditada y agregar eliminación de lote con reversa automática del
consumo, sin afectar ventas ni movimientos históricos.

ALCANCE
- Agregar OrigenMovimiento a MovimientoLoteCafe y backfill.
- Bloquear lotes sin trazabilidad en movimientos y ventas.
- Regularización manual con descuento de saldo actual.
- Eliminación lógica de lote con ReversaConsumo.
- Actualizar UI de Café tostado y Ventas.
- No implementar Dashboard en esta fase.

ARCHIVOS Y COMPONENTES A REVISAR
- Domain: MovimientoLoteCafe.cs, LoteCafeTerminado.cs, enums.
- Application: LoteCafeService.cs, VentaService.cs,
  DTOs/Inventario/InventarioCafeDtos.cs, ILoteCafeRepository.cs,
  IInventarioCompraCafeRepository.cs.
- Infrastructure: LoteCafeRepository.cs, VentaRepository.cs,
  ProyectoCafeDbContext.cs, migraciones.
- API: InventarioCafeEndpoints.cs, VentasEndpoints.cs, Permissions.cs.
- Portal: app/inventario/CafeTostado/page.tsx,
  components/inventario/*, components/ventas/*,
  lib/inventario/*, lib/ventas/*, messages/*.json.
- Tests: InventarioCafe*, Ventas*, VentaCancelacion*, SQL integration,
  inventario-*.test.ts, ventas.test.ts.

TAREAS
1. Crear la migración AgregarOrigenMovimientoYRegularizacion:
   - agregar OrigenMovimiento a MovimientosLoteCafe con default Otro;
   - backfill:
     * ProduccionInicial: TipoMovimiento = Ingreso y Referencia IS NULL;
     * Venta: Referencia LIKE 'VENTA-%';
     * CancelacionVenta: Referencia LIKE 'CANCELACION-%';
     * AnulacionVenta: Referencia LIKE 'ANULACION-%';
     * Ajuste: TipoMovimiento IN (AjustePositivo, AjusteNegativo);
   - agregar TrazabilidadRegularizadaEn y RegularizadoPorUsuarioId a
     LotesCafeTerminado;
   - backfill de PesoProducidoKg desde movimientos ProduccionInicial si quedó
     nulo.
2. Actualizar Domain/Application/Infrastructure:
   - nuevos movimientos de producción inicial usan
     OrigenMovimiento = ProduccionInicial;
   - ventas usan Venta; cancelaciones/anulaciones usan su origen;
   - ajustes usan Ajuste.
3. Bloqueo:
   - un lote con PesoMateriaPrimaKg nulo y sin consumos se considera sin
     trazabilidad;
   - RegisterMovementAsync rechaza movimientos;
   - CreateVentaAsync rechaza la venta;
   - el DTO expone TrazabilidadCompleta para que el Portal deshabilite.
4. Regularización:
   - POST /api/v1/inventario/lotes/{id}/regularizar-trazabilidad;
   - request con consumos [{ compraCafeId, pesoKg }];
   - validar lote histórico, saldo actual, compras no repetidas y kg > 0;
   - descontar saldo, registrar ConsumoLote con fecha del lote y observación
     de regularización;
   - completar PesoMateriaPrimaKg, EsMezcla, variedades/tipos, PesoProducidoKg
     y datos de auditoría;
   - si no hay saldo, fallar y mantener bloqueado;
   - permisos Inventario.Lotes.Editar + Compras.Inventario.Ver/Crear.
5. Eliminación:
   - DELETE /api/v1/inventario/lotes/{id};
   - permiso Inventario.Lotes.Eliminar;
   - solo si no hay ventas ni movimientos con OrigenMovimiento distinto a
     ProduccionInicial;
   - por cada ConsumoLote del lote, registrar ReversaConsumo y devolver saldo;
   - marcar lote Eliminado, conservar historial;
   - devolver errores claros si no es elegible.
6. Portal:
   - mostrar chip “Sin trazabilidad” y botón Regularizar en el detalle;
   - diálogo de regularización con compras disponibles y kg;
   - deshabilitar movimientos y venta de lotes bloqueados;
   - botón Eliminar lote solo si cumple condiciones y con confirmación;
   - mostrar consumo y reversa en el historial.
7. Pruebas:
   - histórico bloqueado en movimiento y venta;
   - regularización exitosa y fallida por saldo;
   - eliminación elegible revierte saldo;
   - eliminación rechazada con venta/ajuste;
   - no se alteran ventas históricas;
   - backfill de OrigenMovimiento.

VALIDACIONES
- Build/test backend y Portal.
- Generar script idempotente y probarlo en copia.
- Conciliación:
  - todo movimiento tiene origen válido;
  - todo lote con consumo tiene PesoMateriaPrimaKg;
  - todo lote sin consumo está bloqueado;
  - saldo después de reversa = saldo antes del consumo;
  - no hay ventas nuevas sobre lotes bloqueados.
- Prueba SQL de eliminación concurrente con venta.

CRITERIOS DE ACEPTACIÓN
- Los lotes históricos no se pueden mover ni vender hasta regularizar.
- La regularización descuenta saldo actual y es auditada.
- La eliminación solo procede sin ventas/ajustes y revierte el consumo.
- El historial conserva consumo y reversa.
- Las ventas de lotes trazables siguen funcionando.
- Build, pruebas y migración pasan.
- No se implementó Dashboard.

RESTRICCIONES
- No borrar físicamente lotes ni movimientos.
- No revertir consumo de lotes con ventas.
- No permitir saldo negativo.
- No romper cancelaciones/anulaciones existentes.
```

---

### Prompt 5 — Dashboard, navegación, permisos e i18n

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md, secciones 0, 2.10, 3,
  5.7, 5.8 y 7.
- Verifica que las Fases 1–4 estén implementadas.
- Revisa el estado real del repo y los permisos/roles actuales.

OBJETIVO
Agregar los KPIs de materia prima al Dashboard, actualizar la navegación y las
traducciones, y dejar los permisos de roles consistentes con los módulos
movidos.

ALCANCE
- Dashboard de compras con kg disponible, kg consumido del período, compras
  pendientes de secado y kg pendientes.
- Alerta de secado pendiente basada en peso real.
- Navegación, route-access y etiquetas.
- Auditoría/migración de permisos de roles.
- Traducciones es/en/fr/pt.
- No cambiar reglas de inventario ni de consumo.

ARCHIVOS Y COMPONENTES A REVISAR
- Application: DashboardService.cs, DTOs/Dashboard/*.
- Infrastructure: DashboardRepository.cs, IDashboardRepository.cs.
- API: DashboardEndpoints.cs, Permissions.cs.
- Portal: app/dashboard/page.tsx, components/dashboard/*,
  lib/dashboard/*, lib/navigation.ts, lib/auth/route-access.ts,
  components/layout/app-sidebar.tsx, messages/*.json.
- Tests: DashboardComprasEndpointTests, dashboard-*.test.ts,
  navigation.test.ts, route-access.test.ts,
  PermissionCatalogEndpointTests, AuthorizationEndpointTests.

TAREAS
1. Extender DashboardComprasData/DTO con:
   - KgMateriaPrimaDisponible;
   - KgMateriaPrimaConsumidaPeriodo;
   - ComprasPendientesSecado;
   - KgPendientesSecado;
   - opcional: KgSecadosPeriodo.
2. Implementar consultas en DashboardRepository:
   - saldo actual desde InventarioCompraCafe;
   - consumos del período desde MovimientosInventarioCompraCafe
     (ConsumoLote - ReversaConsumo);
   - pendiente de secado = PesoInicialKg - suma(PesoEntradaKg) para compras
     que requieren secado;
   - no usar EstadoCompraCafe para el pendiente.
3. Actualizar DashboardService y los componentes del Portal:
   - tarjeta/resumen de materia prima;
   - alertas de secado pendiente;
   - etiquetas y formatos.
4. Actualizar navegación y route-access:
   - Compras incluye Compras.Inventario y Compras.Variedades;
   - Inventario ya no incluye Variedades/TiposProceso;
   - Café tostado sigue accesible con Inventario.Lotes/Presentaciones/TiposCafe.
5. Auditar y migrar permisos:
   - roles con Inventario.Lotes.Crear reciben Compras.Inventario:Ver;
   - roles con Compras.Compras.Ver reciben Compras.Inventario:Ver;
   - verificar Admin y roles personalizados;
   - documentar cualquier permiso que requiera asignación manual.
6. Actualizar traducciones en los cuatro idiomas.
7. Pruebas de dashboard, navegación, route-access y autorización.

VALIDACIONES
- Build/test backend y Portal.
- Verificar que el Dashboard oculte la sección sin permiso.
- Verificar que los KPIs cuadren con el ledger en un escenario de prueba.
- Verificar navegación con cada conjunto de permisos.
- Revisar que no queden etiquetas de “tipos de proceso” duplicadas.

CRITERIOS DE ACEPTACIÓN
- El Dashboard muestra KPIs de materia prima coherentes.
- La alerta de secado pendiente usa peso real.
- La navegación y route-access reflejan los módulos movidos.
- Los roles conservan acceso equivalente y los nuevos permisos están
  asignados.
- Traducciones completas y sin claves faltantes.
- Build y pruebas pasan.

RESTRICCIONES
- No agregar endpoints nuevos de Dashboard.
- No cambiar cálculos de ventas.
- No duplicar lógica de saldos en el Portal; el backend calcula.
```

---

### Prompt 6 — Validación integral, documentación y despliegue

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md completo.
- Verifica que las Fases 1–5 estén implementadas y que el repo esté limpio.
- Revisa README.md, server/api/README.md, DOCS/MANUAL_USUARIO_SISTEMA.md,
  DOCS/DESPLIEGUE-AZURE.md y DOCS/ENV.md.

OBJETIVO
Cerrar la iniciativa con validación integral, migración reconciliada,
documentación coherente y un plan de despliegue/rollback seguro.

ALCANCE
- Pruebas completas backend/frontend.
- Generación y prueba del script idempotente.
- Conciliación de datos y smoke test funcional.
- Actualización de documentación.
- Plan de despliegue y rollback.
- No agregar funcionalidad nueva.

ARCHIVOS Y COMPONENTES A REVISAR
- Todo el backend y Portal.
- tools/sqlserver-migrate-current.sql.
- scripts/db-migrate.ps1, scripts/smoke-azure.ps1.
- .github/workflows/ci.yml.
- README.md, server/api/README.md, DOCS/MANUAL_USUARIO_SISTEMA.md,
  DOCS/DESPLIEGUE-AZURE.md, DOCS/ENV.md.
- Pruebas de migración, SQL integration y smoke.

TAREAS
1. Ejecutar la validación completa:
   - dotnet build Release -warnaserror;
   - dotnet test;
   - npm ci, lint, type-check, test, build.
2. Generar el script idempotente y aplicarlo dos veces en una copia restaurada
   para comprobar idempotencia.
3. Ejecutar conciliaciones:
   - compras vs inventario;
   - saldos vs ledger;
   - consumos vs lotes;
   - tipos legacy vs tipos nuevos;
   - permisos viejos vs nuevos;
   - lotes históricos bloqueados.
4. Smoke test funcional:
   - crear compra sin secado y verificar saldo;
   - crear compra con secado y registrar dos etapas;
   - ajustar positivo y negativo;
   - crear lote con una compra parcial;
   - crear lote combinando compras y verificar mezcla/rendimiento;
   - intentar consumir de más y verificar rechazo;
   - intentar vender un lote histórico y verificar bloqueo;
   - regularizar un lote histórico;
   - eliminar un lote elegible y verificar reversa;
   - consultar Dashboard.
5. Actualizar documentación:
   - README (alcance y módulos);
   - manual de usuario (secciones 2.2, 2.4, 4.8, 4.14, 4.15, glosario);
   - server/api/README.md (entidades, endpoints, reglas);
   - notas de migración/rollback.
6. Preparar el plan de despliegue:
   - orden de fases;
   - ventana de mantenimiento;
   - backup;
   - variables/feature flag si se usa;
   - pasos de rollback.
7. Reportar resultados y pendientes.

VALIDACIONES
- Todas las pruebas verdes.
- Script idempotente (dos ejecuciones sin cambios).
- Conciliación sin diferencias.
- Smoke test completo.
- Documentación sin contradicciones (especialmente la frase de que Compras no
  crea existencias).
- Revisión de que no queden endpoints/permisos viejos.

CRITERIOS DE ACEPTACIÓN
- Build y pruebas completas verdes.
- Migración probada y reconciliada.
- Smoke test funcional aprobado.
- Documentación actualizada y coherente.
- Plan de rollback documentado y probado.
- No hay cambios de funcionalidad fuera del alcance.

RESTRICCIONES
- No ejecutar migraciones contra producción sin backup y aprobación.
- No inventar resultados de pruebas.
- No dejar documentación contradictoria.
```

---

### Prompt 7 — Limpieza de legado (post-release)

```text
Sesión nueva. Actúas como ingeniero senior del ProyectoCafe.

CONTEXTO OBLIGATORIO
- La iniciativa de trazabilidad ya fue desplegada y validada en producción.
- Lee DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md y el reporte de la Fase 6.
- Confirma con el responsable que pasó al menos una release estable y que
  existe backup.

OBJETIVO
Retirar la tabla/columnas legacy y el código temporal que se conservó para
auditoría y rollback, sin afectar la operación.

ALCANCE
- Eliminar Compras.TiposProcesoCafeLegacy.
- Eliminar columnas/campos temporales si existen.
- Limpiar código y documentación.
- No cambiar reglas de negocio.

TAREAS
1. Verificar que no haya consultas, jobs ni reportes que usen la tabla legacy.
2. Crear una migración de limpieza con backup previo.
3. Eliminar la tabla legacy y actualizar el snapshot de EF.
4. Buscar referencias a TipoProcesoCafe, VariedadesCafe en Inventario y
   cualquier compatibilidad temporal; retirarlas.
5. Actualizar documentación y script idempotente.
6. Ejecutar build, pruebas y migración en copia.

VALIDACIONES
- Búsqueda global sin referencias obsoletas.
- Script idempotente.
- Build y pruebas verdes.
- Smoke test de Compras/Café tostado.

CRITERIOS DE ACEPTACIÓN
- No queda tabla/columna legacy en uso.
- No quedan referencias de código a los catálogos retirados.
- Documentación y script actualizados.
- Operación sin regresiones.

RESTRICCIONES
- No ejecutar sin backup y aprobación.
- No eliminar datos que aún se necesiten para auditoría.
```

---

## 9. Anexos

### 9.1 Endpoints propuestos (resumen)

| Método | Ruta | Permiso | Uso |
| --- | --- | --- | --- |
| GET | `/api/v1/compras/inventario` | `Compras.Inventario:Ver` | Listar saldos por compra. |
| GET | `/api/v1/compras/inventario/{compraCafeId}` | `Compras.Inventario:Ver` | Detalle de saldo y consumos. |
| GET | `/api/v1/compras/inventario/{compraCafeId}/movimientos` | `Compras.Inventario:Ver` | Ledger de la compra. |
| POST | `/api/v1/compras/inventario/{compraCafeId}/ajustes` | `Compras.Inventario:Crear` | Ajuste positivo/negativo. |
| GET/POST/PUT/DELETE | `/api/v1/compras/variedades` | `Compras.Variedades:*` | Catálogo de variedades. |
| POST | `/api/v1/compras/compras/{id}/secado` | `Compras.Secado:Crear` | Registrar etapa de secado. |
| POST | `/api/v1/inventario/lotes` | `Inventario.Lotes:Crear` | Crear lote con consumos e ingresos. |
| DELETE | `/api/v1/inventario/lotes/{id}` | `Inventario.Lotes:Eliminar` | Eliminar lote y revertir consumo. |
| POST | `/api/v1/inventario/lotes/{id}/regularizar-trazabilidad` | `Inventario.Lotes:Editar` | Regularizar lote histórico. |

### 9.2 Consultas de auditoría previas (conceptuales)

```sql
-- Tipos de proceso sin equivalente en tipos de compra
SELECT p.Codigo, p.Nombre
FROM Inventario.TiposProcesoCafe p
WHERE NOT EXISTS (
    SELECT 1 FROM Compras.TiposCompraCafe c
    WHERE c.Codigo = p.Codigo
);

-- Lotes con proceso que no mapea
SELECT l.LoteCafeId, l.CodigoLote, l.TipoProcesoCafeId
FROM Inventario.LotesCafeTerminado l
LEFT JOIN Inventario.TiposProcesoCafe p
    ON p.TipoProcesoCafeId = l.TipoProcesoCafeId
WHERE l.TipoProcesoCafeId IS NOT NULL AND p.TipoProcesoCafeId IS NULL;

-- Compras que requieren secado y estado inconsistente
SELECT c.CompraCafeId, c.NumeroCompra, c.Estado
FROM Compras.ComprasCafe c
WHERE c.RequiereSecadoAplicado = 1
  AND c.Estado = 2
  AND NOT EXISTS (
      SELECT 1 FROM Compras.SecadosCompraCafe s
      WHERE s.CompraCafeId = c.CompraCafeId
  );

-- Lotes con ventas/movimientos (impacto del bloqueo)
SELECT l.LoteCafeId, l.CodigoLote, COUNT(m.MovimientoLoteCafeId) AS Movimientos
FROM Inventario.LotesCafeTerminado l
LEFT JOIN Inventario.LotesCafeExistencias e ON e.LoteCafeId = l.LoteCafeId
LEFT JOIN Inventario.MovimientosLoteCafe m ON m.LoteCafeExistenciaId = e.LoteCafeExistenciaId
GROUP BY l.LoteCafeId, l.CodigoLote;

-- Permisos viejos asignados
SELECT r.Nombre, rp.Modulo, rp.Accion
FROM Seguridad.RolesPermisos rp
JOIN Seguridad.Roles r ON r.RolId = rp.RolId
WHERE rp.Modulo IN ('Inventario.Variedades', 'Inventario.TiposProceso');
```

### 9.3 Consultas de conciliación posteriores

```sql
-- Una fila de inventario por compra
SELECT c.CompraCafeId
FROM Compras.ComprasCafe c
LEFT JOIN Compras.InventarioCompraCafe i ON i.CompraCafeId = c.CompraCafeId
WHERE i.InventarioCompraCafeId IS NULL;

-- Saldo distinto de la suma del ledger
SELECT i.CompraCafeId, i.PesoDisponibleKg,
       SUM(CASE
           WHEN m.TipoMovimiento IN (1,2,5) THEN m.PesoKg
           WHEN m.TipoMovimiento IN (3,4,6) THEN -m.PesoKg
           ELSE 0
       END) AS SaldoLedger
FROM Compras.InventarioCompraCafe i
LEFT JOIN Compras.MovimientosInventarioCompraCafe m
    ON m.CompraCafeId = i.CompraCafeId
GROUP BY i.CompraCafeId, i.PesoDisponibleKg
HAVING i.PesoDisponibleKg <> SUM(CASE
    WHEN m.TipoMovimiento IN (1,2,5) THEN m.PesoKg
    WHEN m.TipoMovimiento IN (3,4,6) THEN -m.PesoKg
    ELSE 0
END);

-- Consumos vs lotes
SELECT l.LoteCafeId, l.PesoMateriaPrimaKg,
       SUM(m.PesoKg) AS Consumido
FROM Inventario.LotesCafeTerminado l
LEFT JOIN Compras.MovimientosInventarioCompraCafe m
    ON m.LoteCafeId = l.LoteCafeId AND m.TipoMovimiento = 3
GROUP BY l.LoteCafeId, l.PesoMateriaPrimaKg
HAVING l.PesoMateriaPrimaKg <> SUM(m.PesoKg);

-- Saldos negativos
SELECT * FROM Compras.InventarioCompraCafe WHERE PesoDisponibleKg < 0;
```

### 9.4 Glosario de estados

| Estado | Significado |
| --- | --- |
| `PendienteSecado` | Compra que requiere secado y aún no tiene etapas. Saldo 0. |
| `EnSecado` | Compra con etapas y peso pendiente > 0. Puede tener saldo. |
| `SecadoCompletado` | No requiere secado o ya se asignó todo el peso inicial a etapas. |
| `ParcialmenteUtilizada` | Tiene saldo y ya fue consumida por algún lote. |
| `Agotada` | Saldo 0 y tuvo consumos. |
| `Sin trazabilidad` | Lote histórico sin consumos registrados. Bloqueado. |
| `Mezcla` | Lote con más de una variedad o tipo/proceso. |
| `Rendimiento` | `PesoProducidoKg / PesoMateriaPrimaKg * 100`. |

---

> **Fin del documento.** Cualquier cambio de alcance debe reflejarse aquí antes
> de ejecutar los prompts.
