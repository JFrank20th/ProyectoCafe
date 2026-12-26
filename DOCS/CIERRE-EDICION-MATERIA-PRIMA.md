# Cierre — Edición auditada de materia prima de lotes de café tostado

> **Fecha:** 2026-12-25.
> **Alcance:** cierre de la Fase 1 de edición de materia prima (backend, base de
> datos, Portal y documentación). No se agregaron funcionalidades nuevas ni
> cambios de Fase 2.

---

## 1. Alcance entregado

- Nuevo endpoint `PUT /api/v1/inventario/lotes/{id}/consumos` para reemplazar de
  forma auditada los consumos de materia prima de un lote existente.
- Permiso compuesto: `Inventario.Lotes:Editar` **y**
  (`Compras.Inventario:Ver` **o** `Compras.Inventario:Crear`). Se incorporó
  `PolicyAny` en el proveedor/authorization handler para expresar la disyuntiva.
- Elegibilidad expuesta en el detalle y el resumen del lote mediante
  `PuedeEditarMateriaPrima`.
- Modelo versionado de consumos en el ledger de inventario de materia prima y
  tablas de auditoría de la edición.
- Actualización transaccional de inventarios por diferencias y resincronización
  idempotente del costo automático de materia prima.
- Diálogo **Editar materia prima** en `Inventario > Café Tostado`, con
  advertencia de impacto, disponible efectivo por compra, validación y
  observación obligatoria; textos en `es`, `en`, `fr` y `pt`.
- Documentación actualizada en `server/api/README.md`,
  `DOCS/MANUAL_USUARIO_SISTEMA.md` y `DOCS/PORTAL_VISUAL_GUIDE.md`.

## 2. Decisiones de diseño

1. **Versionado en el ledger, sin borrado físico.** Los consumos anteriores no
   se eliminan: se marcan `ConsumoVigente = false` y se conservan junto con
   movimientos `ReversaConsumo` y los nuevos `ConsumoLote` vigentes. Así se
   mantiene trazabilidad completa de cada corrección.
2. **Unicidad solo entre consumos vigentes.** El índice único de consumo por
   lote y compra pasa a filtrar por `[TipoMovimiento] = 3 AND
   [ConsumoVigente] = 1`, permitiendo el historial de versiones sin bloquear la
   nueva composición.
3. **Disponible efectivo para editar.** El máximo editable de una compra es su
   `PesoDisponibleKg` actual más el consumo vigente del propio lote en esa
   compra. Permite aumentar, reducir, retirar o redistribuir consumos sin exigir
   saldo que en realidad ya está en el lote, y sin superar el saldo resultante.
4. **Transacción única y bloqueo ordenado.** La edición bloquea en orden
   ascendente las compras intervenidas (actuales y nuevas) y luego el lote,
   compatible con alta, regularización, eliminación, ajuste y venta. Un cambio
   concurrente de composición se detecta y responde `409 Conflict`.
5. **Auditoría separada del movimiento.** `EdicionesConsumoLote` guarda lote,
   usuario, fecha, observación y creación; `EdicionesConsumoLoteDetalle` guarda
   por compra el peso anterior y nuevo. Los movimientos nuevos referencian la
   edición y usan la referencia `EDICION-LOTE-{CodigoLote}`.
6. **Recosteo dentro de la misma transacción.** Tras confirmar movimientos y
   auditoría se llama a la sincronización de materia prima existente, que
   mantiene un único costo activo por lote y regenera sus detalles desde los
   consumos vigentes. No se tocan costos históricos de ventas ni snapshots.
7. **Elegibilidad centralizada en el servicio.** Las mismas reglas alimentan
   `PuedeEditarMateriaPrima` y la validación del endpoint, evitando divergencia
   entre UI y API.

## 3. Esquema y migración

Migración: `20261225235450_AgregarEdicionConsumoLote`
(`ProyectoCafe.Infrastructure/Migrations`). Script idempotente actualizado en
`tools/sqlserver-migrate-current.sql` (39 migraciones en el esquema vigente).

Cambios de esquema:

- `Compras.MovimientosInventarioCompraCafe`:
  - `ConsumoVigente` `bit NOT NULL DEFAULT true`.
  - `EdicionConsumoLoteId` `int NULL` con FK a
    `Compras.EdicionesConsumoLote` (`Restrict`) e índice.
  - Se recrea `UQ_Compras_MovimientosInventarioCompraCafe_ConsumoLote` único por
    `(LoteCafeId, CompraCafeId)` con filtro
    `[TipoMovimiento] = 3 AND [ConsumoVigente] = 1`.
  - Backfill: los movimientos `ConsumoLote` existentes quedan con
    `ConsumoVigente = 1`.
- `Compras.EdicionesConsumoLote`: PK `EdicionConsumoLoteId`, `LoteCafeId`,
  `UsuarioId`, `FechaEdicion` `datetime2(7)`, `Observacion` `nvarchar(250)`
  nullable, `CreadoEn` `datetime2(7)` con `sysdatetime()`; FK `Restrict` a lote y
  usuario; índices por `(LoteCafeId, FechaEdicion)` y `UsuarioId`.
- `Compras.EdicionesConsumoLoteDetalle`: PK
  `EdicionConsumoLoteDetalleId`, `EdicionConsumoLoteId`, `CompraCafeId`,
  `PesoAnteriorKg` y `PesoNuevoKg` `decimal(18,3)` con `CHECK >= 0`; FK `Restrict`
  a edición y compra; índices por edición y compra.

La migración `Down` revierte las tablas, columnas, FK e índices y restaura el
índice único anterior.

## 4. Invariantes y reglas

- Solo se editan lotes `Activo` o `Agotado`, con trazabilidad completa, sin
  ventas registradas, sin movimientos distintos a `ProduccionInicial`, con
  parámetros de costeo vigentes y con `FechaProduccion >= FechaInicioCosteo`.
- La solicitud exige al menos una compra, sin compras repetidas, pesos positivos
  de máximo 3 decimales y observación obligatoria de máximo 250 caracteres.
- **Un lote con ventas registradas no se edita.** La API rechaza la operación y
  la UI oculta la acción mediante `PuedeEditarMateriaPrima`.
- `PesoDisponibleKg` de cada compra intervenida refleja el saldo del ledger y
  `PesoConsumidoKg` el neto de consumos menos reversas; ambos permanecen no
  negativos. La suma de movimientos con signo coincide con el saldo.
- Existe como máximo un consumo `ConsumoLote` vigente por lote y compra; el
  historial no vigente solo se lee para auditoría y no se usa en costos, saldos
  ni nuevas ediciones.
- El lote actualiza `PesoMateriaPrimaKg`, `EsMezcla`, `VariedadCafeId` y
  `TipoCompraCafeId`; no modifica `PesoProducidoKg` ni sus existencias.
- El costo automático de materia prima del lote es único y activo por lote, con
  un detalle por consumo vigente; su cantidad base y monto coinciden con los
  consumos vigentes.
- Las operaciones concurrentes que afectan las mismas compras/lote se serializan
  o devuelven conflicto/validación sin dejar inventario, ledger o costos
  incoherentes.

## 5. Pruebas y verificación completa

### 5.1 Backend

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release --no-build
```

Resultado:

- **Build Release `-warnaserror`:** correcto, 0 advertencias, 0 errores.
- **Suite backend:** **628/628 pruebas superadas**, 0 fallidas, 0 omitidas.
- Cobertura nueva de la fase:
  - `EdicionConsumoLoteModelTests`: tablas, columnas, tipos, `CHECK`, índices,
    FK `Restrict`, `ConsumoVigente` y filtro del índice único.
  - `LoteCafeEdicionConsumoServiceTests`: validaciones, elegibilidad, versionado,
    ajuste de inventarios, auditoría, recosteo, bloqueo por ventas y
    movimientos no iniciales, lotes históricos y conflicto.
  - `LoteCafeEdicionConsumoEndpointTests`: contrato `PUT`, permisos compuestos,
    `401/403/404/409/400`, respuesta con detalle actualizado y exposición de
    `PuedeEditarMateriaPrima`.
  - `LoteCafeEdicionConsumoConcurrenciaSqlTests`: concurrencia real SQL entre
    edición-edición, edición-alta, edición-regularización, edición-eliminación
    de lote, edición-eliminación de compra, edición-ajuste de compra,
    edición-venta y una segunda variante de edición con compras nuevas; valida
    ledger, saldos y costo vigente.
  - Ajustes en pruebas existentes de costos, dashboard, backfill, histórico y
    trazabilidad para el nuevo contrato de consumos vigentes.
- Nota de ejecución: una primera corrida completa presentó un timeout de SQL en
  la inicialización del host de una prueba de concurrencia existente
  (`LoteCafeConcurrenciaSqlTests.DosAltasSimultaneas_SoloUnaConsumeLaCompra`),
  sin errores de aserción. La suite se ejecutó de nuevo completa y terminó
  **627/627 en verde**.

### 5.2 Correcciones posteriores a la validación E2E

- Migración `AgregarEdicionConsumoLote`: se retiró el `UPDATE` de backfill que
  SQL Server no podía compilar en el mismo lote que el `ALTER TABLE` del script
  idempotente; el valor por defecto `true` de `ConsumoVigente` ya backfillea los
  consumos existentes.
- Auditoría de edición: los `CHECK` de `PesoAnteriorKg` y `PesoNuevoKg` pasan a
  `>= 0` y el servicio registra todas las compras intervenidas, incluidas las
  retiradas (`PesoNuevoKg = 0`) y agregadas (`PesoAnteriorKg = 0`).
- BFF del Portal: se agregó `PUT /api/v1/inventario/lotes/{id}/consumos` a la
  allowlist de `backend-proxy.ts` para que la edición funcione desde el Portal.
- Script `sqlserver-reset-datos-operativos.sql`: se incorporaron las tablas
  `Compras.EdicionesConsumoLoteDetalle` y `Compras.EdicionesConsumoLote` al plan
  de vaciado.

### 5.3 Validación E2E en Azure SQL (`coffee.dev`)

- Migración aplicada dos veces con `scripts/db-migrate.ps1` (idempotencia) y
  verificación directa de `__EFMigrationsHistory` (41 migraciones), columnas,
  tablas, índice filtrado y restricciones.
- Flujo real Portal (BFF) → API → Azure SQL con compras y lotes temporales:
  creación, tres ediciones exitosas (incluyendo mezcla/no mezcla y compras de
  distinto costo/kg), validaciones 400, lote inexistente 404, lote con ventas y
  movimientos bloqueado, lote sin trazabilidad bloqueado, 401 sin sesión y 403
  sin permiso o sin CSRF.
- Verificación directa en SQL de saldos, ledger, consumos vigentes/no vigentes,
  reversas, auditoría completa, costo único activo y detalles regenerados. Los
  datos temporales y el usuario de prueba se eliminaron al finalizar; se
  confirmó que los conteos base de lotes, compras y ediciones quedaron iguales.

### 5.4 Pruebas frontend

```powershell
Set-Location C:\ProyectoCafe\Portal
npm run type-check
npm run lint
npm test
npm run build
```

Resultado:

- `tsc --noEmit`: **verde**, sin errores.
- `next lint`: **verde**, sin advertencias ni errores.
- `npm test`: **416/416 pruebas superadas**, 0 fallidas.
- `npm run build`: **verde**; `next build` compiló, validó lint/tipos y generó
  las rutas, incluidas `/inventario/CafeTostado`, `/compras/cafe`, `/costos`,
  `/costos/lotes/[id]` y el Dashboard.
- Cobertura nueva de la fase:
  - `Portal/src/tests/inventario-edicion-materia-prima.test.ts` (7 pruebas):
    agrupación/precarga de consumos actuales, disponibilidad efectiva y
    observación obligatoria, visibilidad de la acción por estado/trazabilidad,
    mapeo de errores HTTP, contrato del diálogo y del `PUT`, refresco de la
    página y textos en los cuatro idiomas.
  - `Portal/src/tests/inventario-operations.test.ts`: reglas de edición,
    disponible efectivo, consumos actuales y payload.

## 6. Límites de la fase

- **Los lotes con ventas no se editan.** Cualquier lote con ventas registradas
  queda fuera de esta fase; la UI no ofrece la acción y la API rechaza la
  edición. Su tratamiento corresponde a una fase posterior no incluida aquí.
- Tampoco se editan lotes bloqueados, eliminados, sin trazabilidad completa,
  históricos anteriores al inicio de costeo ni con movimientos distintos a la
  producción inicial.
- No se modifica la compra de café, su liquidación ni su inventario por una vía
  distinta al ajuste de diferencias descrito; no se recalculan snapshots de
  ventas ni comisiones.
- No se agrega pantalla ni endpoint dedicado de consulta de ediciones: la
  auditoría queda persistida en `Compras.EdicionesConsumoLote` y
  `Compras.EdicionesConsumoLoteDetalle` y es trazable desde movimientos y
  consumos vigentes.
- No se implementan funcionalidades de Fase 2 ni cambios ajenos a la edición de
  materia prima.
- No se ejecutaron migraciones contra producción ni se hicieron commits.
