/*
    Conciliación de la iniciativa Compras de café → Café tostado.
    Fase 6 del plan DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md.

    SOLO LECTURA. Ejecutar en una copia restaurada después de aplicar
    tools/sqlserver-migrate-current.sql. No ejecutar contra producción sin
    backup y aprobación.

    Interpretación: todas las columnas de diferencia deben devolver 0.
    Desde la Fase 7 (limpieza de legado), la tabla
    Compras.TiposProcesoCafeLegacy ya no debe existir.
    Uso:
      sqlcmd -S <servidor> -d <base> -i DOCS/CONCILIACION-TRAZABILIDAD.sql
*/

SET NOCOUNT ON;

PRINT '1. Compras sin fila de inventario / inventario huérfano';
SELECT
    (SELECT COUNT(*) FROM Compras.ComprasCafe c
      WHERE NOT EXISTS (SELECT 1 FROM Compras.InventarioCompraCafe i
                        WHERE i.CompraCafeId = c.CompraCafeId)) AS ComprasSinInventario,
    (SELECT COUNT(*) FROM Compras.InventarioCompraCafe i
      WHERE NOT EXISTS (SELECT 1 FROM Compras.ComprasCafe c
                        WHERE c.CompraCafeId = i.CompraCafeId)) AS InventarioHuerfano;

PRINT '2. Saldo y consumido contra el ledger';
WITH Ledger AS (
    SELECT CompraCafeId,
           SUM(CASE WHEN TipoMovimiento IN (1,2,4,5) THEN PesoKg ELSE 0 END)
             - SUM(CASE WHEN TipoMovimiento IN (3,6) THEN PesoKg ELSE 0 END) AS Saldo,
           SUM(CASE WHEN TipoMovimiento = 3 THEN PesoKg ELSE 0 END)
             - SUM(CASE WHEN TipoMovimiento = 4 THEN PesoKg ELSE 0 END) AS Consumido
    FROM Compras.MovimientosInventarioCompraCafe
    GROUP BY CompraCafeId)
SELECT
    SUM(CASE WHEN ABS(i.PesoDisponibleKg - ISNULL(l.Saldo,0)) > 0.0005 THEN 1 ELSE 0 END) AS SaldosDescuadrados,
    SUM(CASE WHEN ABS(i.PesoConsumidoKg - ISNULL(l.Consumido,0)) > 0.0005 THEN 1 ELSE 0 END) AS ConsumidosDescuadrados
FROM Compras.InventarioCompraCafe i
LEFT JOIN Ledger l ON l.CompraCafeId = i.CompraCafeId;

PRINT '3. Lotes con consumo vs PesoMateriaPrimaKg';
WITH Consumos AS (
    SELECT LoteCafeId, SUM(PesoKg) AS Consumido
    FROM Compras.MovimientosInventarioCompraCafe
    WHERE TipoMovimiento = 3 AND LoteCafeId IS NOT NULL
    GROUP BY LoteCafeId)
SELECT
    COUNT(*) AS LotesConConsumo,
    SUM(CASE WHEN ABS(l.PesoMateriaPrimaKg - c.Consumido) > 0.0005 THEN 1 ELSE 0 END) AS PesosDescuadrados
FROM Inventario.LotesCafeTerminado l
JOIN Consumos c ON c.LoteCafeId = l.LoteCafeId;

PRINT '4. Saldos negativos';
SELECT COUNT(*) AS SaldosNegativos
FROM Compras.InventarioCompraCafe
WHERE PesoDisponibleKg < 0 OR PesoConsumidoKg < 0;

PRINT '5. EntradaSecado vs PesoFinalKg de cada etapa';
SELECT
    COUNT(*) AS Etapas,
    SUM(CASE WHEN m.MovimientoInventarioCompraCafeId IS NULL THEN 1 ELSE 0 END) AS SinMovimiento,
    SUM(CASE WHEN m.MovimientoInventarioCompraCafeId IS NOT NULL
              AND ABS(m.PesoKg - s.PesoFinalKg) > 0.0005 THEN 1 ELSE 0 END) AS PesoDistinto
FROM Compras.SecadosCompraCafe s
LEFT JOIN Compras.MovimientosInventarioCompraCafe m
  ON m.SecadoCompraCafeId = s.SecadoCompraCafeId AND m.TipoMovimiento = 2;

PRINT '6. Suma PesoEntradaKg > PesoInicialKg';
SELECT COUNT(*) AS ComprasConSecadoExcedido
FROM (
    SELECT c.CompraCafeId
    FROM Compras.ComprasCafe c
    JOIN Compras.SecadosCompraCafe s ON s.CompraCafeId = c.CompraCafeId
    GROUP BY c.CompraCafeId, c.PesoInicialKg
    HAVING SUM(s.PesoEntradaKg) > c.PesoInicialKg + 0.001
) x;

PRINT '7. Tabla legacy retirada y tipos históricos representados en el catálogo';
-- Tras la Fase 7 la tabla no debe existir. Antes de retirarla, la migración
-- validó que cada fila legacy tuviera equivalente por código o nombre.
SELECT
    CASE WHEN OBJECT_ID(N'Compras.TiposProcesoCafeLegacy', N'U') IS NULL
         THEN 0 ELSE 1 END AS TablaLegacyPresente,
    (SELECT COUNT(*) FROM Compras.TiposCompraCafe) AS TiposCompraVigentes;

PRINT '8. Lotes con TipoCompraCafeId inexistente';
SELECT COUNT(*) AS LotesConTipoInexistente
FROM Inventario.LotesCafeTerminado l
LEFT JOIN Compras.TiposCompraCafe c ON c.TipoCompraCafeId = l.TipoCompraCafeId
WHERE l.TipoCompraCafeId IS NOT NULL AND c.TipoCompraCafeId IS NULL;

PRINT '9. Permisos viejos y nuevos';
SELECT
    SUM(CASE WHEN Modulo = 'Inventario.Variedades' THEN 1 ELSE 0 END) AS PermisosViejosVariedades,
    SUM(CASE WHEN Modulo = 'Inventario.TiposProceso' THEN 1 ELSE 0 END) AS PermisosViejosTiposProceso,
    SUM(CASE WHEN Modulo = 'Compras.Variedades' THEN 1 ELSE 0 END) AS PermisosNuevosVariedades,
    SUM(CASE WHEN Modulo = 'Compras.Tipos' THEN 1 ELSE 0 END) AS PermisosNuevosTipos,
    SUM(CASE WHEN Modulo = 'Compras.Inventario' THEN 1 ELSE 0 END) AS PermisosInventarioMP
FROM Seguridad.RolesPermisos;

PRINT '10. Lotes históricos sin trazabilidad';
WITH Consumidos AS (
    SELECT DISTINCT LoteCafeId
    FROM Compras.MovimientosInventarioCompraCafe
    WHERE TipoMovimiento = 3 AND LoteCafeId IS NOT NULL)
SELECT
    SUM(CASE WHEN l.PesoMateriaPrimaKg IS NULL THEN 1 ELSE 0 END) AS LotesSinPesoMP,
    SUM(CASE WHEN l.PesoMateriaPrimaKg IS NOT NULL THEN 1 ELSE 0 END) AS LotesConPesoMP,
    SUM(CASE WHEN l.PesoMateriaPrimaKg IS NULL AND c.LoteCafeId IS NOT NULL THEN 1 ELSE 0 END) AS Inconsistentes
FROM Inventario.LotesCafeTerminado l
LEFT JOIN Consumidos c ON c.LoteCafeId = l.LoteCafeId;

PRINT '11. Movimientos de lote con origen inválido';
SELECT COUNT(*) AS OrigenInvalido
FROM Inventario.MovimientosLoteCafe
WHERE OrigenMovimiento NOT BETWEEN 1 AND 6;

PRINT '12. PesoProducidoKg vs producción inicial';
WITH Prod AS (
    SELECT e.LoteCafeId, SUM(m.PesoNetoKg) AS Producido
    FROM Inventario.MovimientosLoteCafe m
    JOIN Inventario.LotesCafeExistencias e ON e.LoteCafeExistenciaId = m.LoteCafeExistenciaId
    WHERE m.OrigenMovimiento = 1
    GROUP BY e.LoteCafeId)
SELECT
    COUNT(*) AS LotesConProduccion,
    SUM(CASE WHEN ABS(l.PesoProducidoKg - p.Producido) > 0.0005 THEN 1 ELSE 0 END) AS PesosDescuadrados
FROM Inventario.LotesCafeTerminado l
JOIN Prod p ON p.LoteCafeId = l.LoteCafeId
WHERE l.PesoProducidoKg IS NOT NULL;

PRINT '13. Total de compra inconsistente';
SELECT COUNT(*) AS ComprasTotalInconsistente
FROM Compras.ComprasCafe
WHERE ABS(TotalPagar - (ValorBase + ValorIncentivos)) > 0.0005;

PRINT '14. Lotes sin trazabilidad que tienen ventas o movimientos posteriores';
SELECT COUNT(DISTINCT l.LoteCafeId) AS LotesBloqueadosConMovimientos
FROM Inventario.LotesCafeTerminado l
JOIN Inventario.LotesCafeExistencias e ON e.LoteCafeId = l.LoteCafeId
JOIN Inventario.MovimientosLoteCafe m ON m.LoteCafeExistenciaId = e.LoteCafeExistenciaId
WHERE l.PesoMateriaPrimaKg IS NULL
  AND m.OrigenMovimiento <> 1;
