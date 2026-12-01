# Fase 4 — Lotes históricos, regularización y eliminación con reversa

> **Estado:** implementado en la rama `Development`.
> **Fecha:** 2026-12-01.
> **Migración:** `20261201052751_AgregarOrigenMovimientoYRegularizacion`.
> **Alcance:** bloqueo de lotes sin trazabilidad, regularización auditada y
> eliminación lógica con reversa automática. No incluye Dashboard.

---

## 1. Cambios implementados

### 1.1 Dominio y persistencia

- `MovimientoLoteCafe` agrega `OrigenMovimiento` con los valores
  `ProduccionInicial`, `Venta`, `CancelacionVenta`, `AnulacionVenta`, `Ajuste`
  y `Otro` (valor por defecto).
- `LoteCafeTerminado` agrega `TrazabilidadRegularizadaEn` y
  `RegularizadoPorUsuarioId`.
- Se agregan índices para el origen del movimiento y para el usuario que
  regulariza.

### 1.2 Backfill de la migración

- `ProduccionInicial`: `TipoMovimiento = Ingreso` y `Referencia IS NULL`.
- `Venta`: referencia `VENTA-%`.
- `CancelacionVenta`: referencia `CANCELACION-%`.
- `AnulacionVenta`: referencia `ANULACION-%`.
- `Ajuste`: movimientos de ajuste que no coinciden con una venta o su reversa.
- `Otro`: movimientos sin clasificación.
- `PesoProducidoKg` se completa desde los ingresos de producción inicial
  cuando el lote aún lo tenía nulo. No se crean consumos históricos.

### 1.3 Bloqueo de lotes históricos

- Un lote con `PesoMateriaPrimaKg` nulo y sin consumos de materia prima se
  considera sin trazabilidad.
- `RegisterMovementAsync` rechaza cualquier movimiento nuevo.
- `CreateVentaAsync` rechaza la venta del lote.
- Los DTO de lote exponen `TrazabilidadCompleta` y `PuedeEliminarse` para que
  el Portal deshabilite acciones.

### 1.4 Regularización auditada

- `POST /api/v1/inventario/lotes/{id}/regularizar-trazabilidad`.
- Permisos: `Inventario.Lotes:Editar` + `Compras.Inventario:Ver` +
  `Compras.Inventario:Crear`.
- Valida lote histórico, compras existentes, saldo actual, compras no
  repetidas y kg positivos con máximo 3 decimales.
- Descuenta saldo actual, registra `ConsumoLote` con la fecha de producción del
  lote y observación de regularización.
- Completa `PesoMateriaPrimaKg`, `EsMezcla`, variedad/tipo único cuando no hay
  mezcla, `PesoProducidoKg` y los datos de auditoría.
- Si no hay saldo, la operación falla y el lote sigue bloqueado.

### 1.5 Eliminación lógica con reversa

- `DELETE /api/v1/inventario/lotes/{id}` con permiso
  `Inventario.Lotes:Eliminar`.
- Solo procede si el lote no tiene ventas ni movimientos con origen distinto a
  `ProduccionInicial`.
- Por cada `ConsumoLote` registra un `ReversaConsumo` y devuelve el saldo a la
  compra.
- Marca el lote como `Eliminado`, conserva existencias y movimientos históricos
  y lo retira de las consultas.
- La eliminación toma un bloqueo de actualización sobre el lote y usa
  `RowVersion`, por lo que una venta concurrente y la eliminación no pueden
  confirmar ambas.

### 1.6 Portal

- Chip «Sin trazabilidad» en listado y detalle.
- Botón «Regularizar» con diálogo de compras disponibles y kg consumidos.
- Movimientos y venta deshabilitados para lotes bloqueados.
- Botón «Eliminar lote» solo cuando el backend marca `PuedeEliminarse`.
- Diálogo de confirmación de eliminación.
- Columna de origen del movimiento en el historial del lote.
- Aviso de lotes bloqueados ocultos en el panel de inventario de Ventas.

---

## 2. Reporte de lotes históricos

El reporte de referencia de la Fase 0
(`DOCS/LINEA-BASE-TRAZABILIDAD.md`) registró:

| Métrica | Valor |
| --- | --- |
| Lotes de café terminado | 6 |
| Lotes activos | 6 |
| Lotes con ventas o movimientos | 4 |
| Lotes sin variedad | 5 de 6 |
| Lotes sin tipo de proceso | 5 de 6 |
| Lotes sin consumos de materia prima | 6 de 6 |

Con la regla de bloqueo, esos 6 lotes quedan sin trazabilidad hasta
regularizarse. Los 4 que ya tienen ventas o movimientos conservan su historial;
la regularización no modifica ventas, movimientos ni existencias históricas.

La base de desarrollo consultada durante esta sesión está en una migración
anterior a la Fase 3, por lo que el reporte definitivo debe ejecutarse después
de aplicar las migraciones en la base objetivo:

```sql
SELECT l.LoteCafeId,
       l.CodigoLote,
       l.PesoMateriaPrimaKg,
       l.PesoProducidoKg,
       l.TrazabilidadRegularizadaEn,
       CASE
           WHEN l.PesoMateriaPrimaKg IS NULL AND NOT EXISTS (
               SELECT 1
               FROM [Compras].[MovimientosInventarioCompraCafe] AS m
               WHERE m.LoteCafeId = l.LoteCafeId
                 AND m.TipoMovimiento = 3
           ) THEN 1 ELSE 0
       END AS Bloqueado
FROM [Inventario].[LotesCafeTerminado] AS l
WHERE l.Estado <> 4
ORDER BY l.FechaProduccion, l.LoteCafeId;
```

---

## 3. Validación ejecutada

| Validación | Resultado |
| --- | --- |
| `dotnet build ProyectoCafe.sln --configuration Release -warnaserror` | Correcto, 0 errores y 0 advertencias. |
| `dotnet test ProyectoCafe.sln --configuration Release` | **287 pruebas superadas**, 0 fallidas. Incluye pruebas SQL de backfill y concurrencia. |
| `npm run type-check` | Correcto. |
| `npm run lint` | Correcto. |
| `npm test` | **217 pruebas superadas**, 0 fallidas. |
| `npm run build` | Correcto. |
| Script idempotente aplicado dos veces en base temporal | Correcto; 18 migraciones registradas y columna `OrigenMovimiento` presente. |

### Pruebas nuevas relevantes

- Histórico bloqueado en movimiento y venta.
- Regularización exitosa con descuento de saldo y desbloqueo.
- Regularización fallida por saldo insuficiente; el lote sigue bloqueado.
- Eliminación elegible: revierte saldo y conserva consumo + reversa.
- Eliminación rechazada con venta y con ajuste.
- Regularización no altera ventas históricas.
- Backfill de `OrigenMovimiento` y `PesoProducidoKg` en SQL Server.
- Eliminación concurrente con venta en SQL Server: solo una operación
  confirma y el inventario queda consistente.

---

## 4. Consultas de conciliación posteriores

```sql
-- Todo movimiento tiene un origen válido (1 a 6).
SELECT MovimientoLoteCafeId, OrigenMovimiento
FROM [Inventario].[MovimientosLoteCafe]
WHERE OrigenMovimiento NOT BETWEEN 1 AND 6;

-- Todo lote con consumo tiene PesoMateriaPrimaKg.
SELECT l.LoteCafeId, l.CodigoLote
FROM [Inventario].[LotesCafeTerminado] AS l
WHERE EXISTS (
    SELECT 1
    FROM [Compras].[MovimientosInventarioCompraCafe] AS m
    WHERE m.LoteCafeId = l.LoteCafeId
      AND m.TipoMovimiento = 3
)
AND l.PesoMateriaPrimaKg IS NULL;

-- Todo lote sin consumo está bloqueado por regla de aplicación.
SELECT l.LoteCafeId, l.CodigoLote
FROM [Inventario].[LotesCafeTerminado] AS l
WHERE l.Estado <> 4
  AND l.PesoMateriaPrimaKg IS NULL
  AND NOT EXISTS (
      SELECT 1
      FROM [Compras].[MovimientosInventarioCompraCafe] AS m
      WHERE m.LoteCafeId = l.LoteCafeId
        AND m.TipoMovimiento = 3
  );

-- Consumo y reversa por lote eliminado.
SELECT m.LoteCafeId,
       SUM(CASE WHEN m.TipoMovimiento = 3 THEN m.PesoKg ELSE 0 END) AS Consumido,
       SUM(CASE WHEN m.TipoMovimiento = 4 THEN m.PesoKg ELSE 0 END) AS Revertido
FROM [Compras].[MovimientosInventarioCompraCafe] AS m
WHERE m.LoteCafeId IS NOT NULL
GROUP BY m.LoteCafeId;

-- No hay ventas nuevas sobre lotes bloqueados.
SELECT m.MovimientoLoteCafeId, e.LoteCafeId, m.Referencia
FROM [Inventario].[MovimientosLoteCafe] AS m
INNER JOIN [Inventario].[LotesCafeExistencias] AS e
    ON e.[LoteCafeExistenciaId] = m.[LoteCafeExistenciaId]
INNER JOIN [Inventario].[LotesCafeTerminado] AS l
    ON l.[LoteCafeId] = e.[LoteCafeId]
WHERE m.OrigenMovimiento = 2
  AND l.PesoMateriaPrimaKg IS NULL
  AND NOT EXISTS (
      SELECT 1
      FROM [Compras].[MovimientosInventarioCompraCafe] AS c
      WHERE c.LoteCafeId = l.LoteCafeId
        AND c.TipoMovimiento = 3
  );
```
