# Migración — Inventario de materia prima y secado por etapas

> **Migración:** `20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas`
> **Fase:** 2 del plan de trazabilidad.
> **Script idempotente:** `tools/sqlserver-migrate-current.sql`.
>
> **Nota de cierre:** este documento describe el backfill de la Fase 2. El
> consumo desde lotes se implementó en la Fase 3 y la regularización/eliminación
> con reversa en la Fase 4. El estado final validado está en
> [`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).

## 1. Qué cambia

- Crea `Compras.InventarioCompraCafe` (1:1 con `Compras.ComprasCafe`) con
  `PesoDisponibleKg`, `PesoConsumidoKg`, timestamps y `RowVersion`.
- Crea `Compras.MovimientosInventarioCompraCafe` con el ledger de movimientos.
- Agrega `Compras.SecadosCompraCafe.PesoEntradaKg` y elimina el índice único por
  compra (el secado pasa a 1:N).
- Agrega checks e índices filtrados para evitar doble entrada de una etapa y
  doble consumo del mismo lote contra la misma compra.
- Migra `RolesPermisos`: los roles que ven/crean compras o crean lotes reciben
  `Compras.Inventario:Ver`.

## 2. Backfill aplicado

| Caso histórico | Saldo inicial | Movimiento |
| --- | --- | --- |
| No requiere secado | `PesoInicialKg` | `EntradaCompra` con el peso inicial |
| Requiere secado y tiene secado | suma de `PesoFinalKg` | `EntradaSecado` por cada secado |
| Requiere secado y no tiene secado | `0` | Ninguno (pendiente) |

Reglas adicionales:

- `PesoEntradaKg` de los secados históricos se llena con el `PesoInicialKg` de
  la compra, porque el único secado anterior procesaba toda la compra.
- `PesoConsumidoKg = 0` para todas las compras históricas: el backfill no
  inventa consumos. Los consumos reales se registran a partir de la Fase 3 al
  crear lotes o al regularizar un lote histórico.
- No se inventan pesos para compras con estado inconsistente. El script no
  crea un secado faltante ni un saldo distinto de cero.
- La migración se detiene si encuentra un secado sin compra o sin peso inicial,
  en lugar de rellenar datos arbitrarios.

## 3. Reporte de compras con estado inconsistente

Ejecutar antes y después de la migración. Estas consultas solo leen datos.

```sql
-- Requiere secado, estado SecadoCompletado, pero no tiene fila de secado.
SELECT c.CompraCafeId, c.NumeroCompra, c.PesoInicialKg, c.Estado
FROM Compras.ComprasCafe c
WHERE c.RequiereSecadoAplicado = 1
  AND c.Estado = 2
  AND NOT EXISTS (
      SELECT 1 FROM Compras.SecadosCompraCafe s
      WHERE s.CompraCafeId = c.CompraCafeId);

-- No requiere secado, pero tiene filas de secado.
SELECT c.CompraCafeId, c.NumeroCompra, c.PesoInicialKg, c.Estado
FROM Compras.ComprasCafe c
WHERE c.RequiereSecadoAplicado = 0
  AND EXISTS (
      SELECT 1 FROM Compras.SecadosCompraCafe s
      WHERE s.CompraCafeId = c.CompraCafeId);

-- La suma de pesos de entrada supera el peso inicial de la compra.
SELECT c.CompraCafeId, c.NumeroCompra, c.PesoInicialKg,
       SUM(s.PesoEntradaKg) AS PesoEntradaTotal
FROM Compras.ComprasCafe c
INNER JOIN Compras.SecadosCompraCafe s ON s.CompraCafeId = c.CompraCafeId
GROUP BY c.CompraCafeId, c.NumeroCompra, c.PesoInicialKg
HAVING SUM(s.PesoEntradaKg) > c.PesoInicialKg + 0.001;
```

Las compras inconsistentes quedan con saldo `0` y sin movimiento cuando no se
puede determinar un peso real. Deben regularizarse con un ajuste auditado, no
con datos inventados por la migración.

## 4. Consultas de conciliación posterior

```sql
-- 1. Una fila de inventario por compra y ninguna compra sin inventario.
SELECT c.CompraCafeId, COUNT(i.InventarioCompraCafeId) AS FilasInventario
FROM Compras.ComprasCafe c
LEFT JOIN Compras.InventarioCompraCafe i ON i.CompraCafeId = c.CompraCafeId
GROUP BY c.CompraCafeId
HAVING COUNT(i.InventarioCompraCafeId) <> 1;

-- 2. Saldo = suma de movimientos con signo.
SELECT i.CompraCafeId, i.PesoDisponibleKg,
       COALESCE(SUM(CASE
           WHEN m.TipoMovimiento IN (1, 2, 4, 5) THEN m.PesoKg
           WHEN m.TipoMovimiento IN (3, 6) THEN -m.PesoKg
           ELSE 0 END), 0) AS SaldoLedger
FROM Compras.InventarioCompraCafe i
LEFT JOIN Compras.MovimientosInventarioCompraCafe m
    ON m.CompraCafeId = i.CompraCafeId
GROUP BY i.CompraCafeId, i.PesoDisponibleKg
HAVING ABS(i.PesoDisponibleKg -
    COALESCE(SUM(CASE
        WHEN m.TipoMovimiento IN (1, 2, 4, 5) THEN m.PesoKg
        WHEN m.TipoMovimiento IN (3, 6) THEN -m.PesoKg
        ELSE 0 END), 0)) > 0.001;

-- 3. Ningún saldo negativo.
SELECT CompraCafeId, PesoDisponibleKg
FROM Compras.InventarioCompraCafe
WHERE PesoDisponibleKg < 0;

-- 4. Suma de EntradaSecado = suma de PesoFinalKg de los secados.
SELECT c.CompraCafeId,
       COALESCE(SUM(s.PesoFinalKg), 0) AS Secados,
       COALESCE(SUM(CASE WHEN m.TipoMovimiento = 2 THEN m.PesoKg ELSE 0 END), 0)
           AS EntradasSecado
FROM Compras.ComprasCafe c
LEFT JOIN Compras.SecadosCompraCafe s ON s.CompraCafeId = c.CompraCafeId
LEFT JOIN Compras.MovimientosInventarioCompraCafe m
    ON m.CompraCafeId = c.CompraCafeId
GROUP BY c.CompraCafeId
HAVING ABS(COALESCE(SUM(s.PesoFinalKg), 0) -
    COALESCE(SUM(CASE WHEN m.TipoMovimiento = 2 THEN m.PesoKg ELSE 0 END), 0)) > 0.001;

-- 5. Suma de PesoEntradaKg <= PesoInicialKg por compra.
SELECT c.CompraCafeId, c.PesoInicialKg, SUM(s.PesoEntradaKg) AS EntradaTotal
FROM Compras.ComprasCafe c
INNER JOIN Compras.SecadosCompraCafe s ON s.CompraCafeId = c.CompraCafeId
GROUP BY c.CompraCafeId, c.PesoInicialKg
HAVING SUM(s.PesoEntradaKg) > c.PesoInicialKg + 0.001;
```

## 5. Prueba realizada

El script idempotente se ejecutó dos veces seguidas en una base temporal local:

- primera ejecución: aplicó todas las migraciones;
- segunda ejecución: no reaplicó nada;
- `__EFMigrationsHistory` quedó con 16 filas;
- `InventarioCompraCafe` y `MovimientosInventarioCompraCafe` quedaron creadas.

También se probó sobre una copia con datos: se aplicó el esquema hasta
`UnificarCatalogoProcesosYVariedades`, se insertaron una compra sin secado
(25 kg) y una con secado (120 kg, peso final 70 kg), y se ejecutó el script
idempotente. El resultado fue saldo 25 kg con una entrada y saldo 70 kg con una
entrada de secado, sin duplicar movimientos.

La prueba automatizada
`InventarioCompraCafeBackfillSqlTests.Migracion_BackfilleaInventarioSinInventarDatos`
aplica el esquema anterior en una base temporal, inserta compras con y sin
secado, aplica la migración y verifica los saldos, los movimientos y el caso
inconsistente sin inventar datos.
