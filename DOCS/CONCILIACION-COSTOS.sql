-- =============================================================================
-- ProyectoCafe — Conciliación de Costos y Rentabilidad
-- =============================================================================
-- Consultas de solo lectura para ejecutar después de aplicar
-- tools/sqlserver-migrate-current.sql y después del smoke funcional.
--
-- Criterio: cada consulta devuelve SOLO las anomalías. Un resultado vacío es el
-- resultado esperado. Ejecutar en SQL Server / Azure SQL con un usuario de solo
-- lectura o en una ventana de operación.
--
-- Esquemas: Costos, Compras, Inventario y Ventas.
-- FechaInicioCosteo separa los datos históricos (no costeados) de los nuevos.
-- =============================================================================

SET NOCOUNT ON;

DECLARE @FechaInicio date =
    (SELECT [FechaInicioCosteo] FROM [Costos].[ParametrosCosteo]
     WHERE [ParametroCosteoId] = 1);

IF @FechaInicio IS NULL
BEGIN
    RAISERROR('No existe la fila única Costos.ParametrosCosteo.', 16, 1);
    RETURN;
END;

-- =============================================================================
-- 1. Materia prima: costos sin movimiento, duplicados o mal vinculados
-- =============================================================================

-- 1.1 Costo de materia prima automático sin movimiento de consumo.
SELECT
    c.[CostoLoteId],
    c.[LoteCafeId],
    c.[Monto],
    c.[FechaCosto],
    'MATERIA_PRIMA sin MovimientoInventarioCompraCafeId' AS [Hallazgo]
FROM [Costos].[CostosLote] AS c
WHERE c.[OrigenCosto] = 1 -- MateriaPrimaAutomatica
  AND c.[MovimientoInventarioCompraCafeId] IS NULL;

-- 1.2 Más de un costo activo para el mismo movimiento de consumo.
SELECT
    c.[MovimientoInventarioCompraCafeId],
    COUNT(*) AS [Filas],
    SUM(c.[Monto]) AS [MontoTotal],
    'Movimiento con más de un CostoLote' AS [Hallazgo]
FROM [Costos].[CostosLote] AS c
WHERE c.[MovimientoInventarioCompraCafeId] IS NOT NULL
GROUP BY c.[MovimientoInventarioCompraCafeId]
HAVING COUNT(*) > 1;

-- 1.3 Costo vinculado a un movimiento inexistente, de otro lote o que no es
--     un ConsumoLote (tipo 3).
SELECT
    c.[CostoLoteId],
    c.[LoteCafeId],
    c.[MovimientoInventarioCompraCafeId],
    m.[LoteCafeId] AS [LoteDelMovimiento],
    m.[TipoMovimiento],
    'Movimiento inexistente, de otro lote o tipo distinto de ConsumoLote' AS [Hallazgo]
FROM [Costos].[CostosLote] AS c
LEFT JOIN [Compras].[MovimientosInventarioCompraCafe] AS m
    ON m.[MovimientoInventarioCompraCafeId] = c.[MovimientoInventarioCompraCafeId]
WHERE c.[MovimientoInventarioCompraCafeId] IS NOT NULL
  AND (m.[MovimientoInventarioCompraCafeId] IS NULL
       OR m.[LoteCafeId] IS NULL
       OR m.[LoteCafeId] <> c.[LoteCafeId]
       OR m.[TipoMovimiento] <> 3);

-- =============================================================================
-- 2. Estimados duplicados por lote / concepto / SKU
-- =============================================================================

SELECT
    c.[LoteCafeId],
    c.[ConceptoCostoId],
    c.[PresentacionCafeId],
    c.[TipoCafeId],
    COUNT(*) AS [Filas],
    SUM(c.[Monto]) AS [MontoTotal],
    'Estimado activo duplicado por lote/concepto/SKU' AS [Hallazgo]
FROM [Costos].[CostosLote] AS c
WHERE c.[TipoCosteo] = 1 -- Estimado
  AND c.[EstadoCosto] = 1 -- Activo
GROUP BY c.[LoteCafeId], c.[ConceptoCostoId], c.[PresentacionCafeId], c.[TipoCafeId]
HAVING COUNT(*) > 1;

-- =============================================================================
-- 3. Comisiones: duplicadas, faltantes o inconsistentes con la venta
-- =============================================================================

-- 3.1 Más de una comisión para la misma venta.
SELECT
    c.[VentaId],
    COUNT(*) AS [Filas],
    SUM(c.[Monto]) AS [MontoTotal],
    'Comisión duplicada por venta' AS [Hallazgo]
FROM [Ventas].[ComisionesVenta] AS c
GROUP BY c.[VentaId]
HAVING COUNT(*) > 1;

-- 3.2 Venta vigente con vendedor pero sin comisión.
SELECT
    v.[VentaId],
    v.[NumeroVenta],
    v.[VendedorId],
    v.[Total],
    'Venta vigente con vendedor y sin comisión' AS [Hallazgo]
FROM [Ventas].[Ventas] AS v
LEFT JOIN [Ventas].[ComisionesVenta] AS c ON c.[VentaId] = v.[VentaId]
WHERE v.[Estado] = 1 -- Registrada
  AND v.[VendedorId] IS NOT NULL
  AND c.[ComisionVentaId] IS NULL;

-- 3.3 Comisión anulada en una venta vigente.
SELECT
    c.[ComisionVentaId],
    c.[VentaId],
    v.[Estado] AS [EstadoVenta],
    c.[EstadoComision],
    c.[AnuladaEn],
    c.[MotivoAnulacion],
    'Comisión anulada de una venta vigente' AS [Hallazgo]
FROM [Ventas].[ComisionesVenta] AS c
JOIN [Ventas].[Ventas] AS v ON v.[VentaId] = c.[VentaId]
WHERE c.[EstadoComision] = 3 -- Anulada
  AND v.[Estado] = 1;         -- Registrada

-- 3.4 Comisión vigente o pagada en una venta cancelada/anulada.
SELECT
    c.[ComisionVentaId],
    c.[VentaId],
    v.[Estado] AS [EstadoVenta],
    c.[EstadoComision],
    'Comisión no anulada de una venta cancelada/anulada' AS [Hallazgo]
FROM [Ventas].[ComisionesVenta] AS c
JOIN [Ventas].[Ventas] AS v ON v.[VentaId] = c.[VentaId]
WHERE c.[EstadoComision] <> 3 -- Distinta de Anulada
  AND v.[Estado] <> 1;        -- Cancelada o Anulada

-- =============================================================================
-- 4. Ventas con costo nulo en lotes costeables
-- =============================================================================

SELECT
    v.[VentaId],
    v.[NumeroVenta],
    v.[FechaVenta],
    d.[VentaDetalleId],
    d.[LoteCafeId],
    l.[CodigoLote],
    l.[FechaProduccion],
    d.[TipoCosteoAplicado],
    d.[CostoProduccionTotalAplicado],
    'Línea de venta sin costo en lote posterior a FechaInicioCosteo' AS [Hallazgo]
FROM [Ventas].[VentaDetalles] AS d
JOIN [Ventas].[Ventas] AS v ON v.[VentaId] = d.[VentaId]
JOIN [Inventario].[LotesCafeTerminado] AS l ON l.[LoteCafeId] = d.[LoteCafeId]
WHERE v.[Estado] = 1 -- Registrada
  AND l.[Estado] <> 4 -- No eliminado
  AND l.[FechaProduccion] >= @FechaInicio
  AND d.[CostoProduccionTotalAplicado] IS NULL;

-- =============================================================================
-- 5. Suma de asignaciones vs costo total por lote
-- =============================================================================

-- 5.1 El total congelado de la línea debe ser el costo unitario por paquetes.
SELECT
    v.[VentaId],
    d.[VentaDetalleId],
    d.[CantidadPaquetes],
    d.[CostoUnitarioProduccionAplicado],
    d.[CostoProduccionTotalAplicado],
    ROUND(d.[CostoUnitarioProduccionAplicado] * d.[CantidadPaquetes], 2) AS [TotalEsperado],
    'Total congelado distinto de costo unitario × paquetes' AS [Hallazgo]
FROM [Ventas].[VentaDetalles] AS d
JOIN [Ventas].[Ventas] AS v ON v.[VentaId] = d.[VentaId]
WHERE v.[Estado] = 1
  AND d.[CostoUnitarioProduccionAplicado] IS NOT NULL
  AND d.[CostoProduccionTotalAplicado] IS NOT NULL
  AND ABS(d.[CostoProduccionTotalAplicado]
          - ROUND(d.[CostoUnitarioProduccionAplicado] * d.[CantidadPaquetes], 2)) > 0.01;

-- 5.2 Lo asignado a ventas no puede superar el costo de producción vigente del
--     lote más sus ajustes. La diferencia restante es inventario no vendido.
WITH CostoProduccion AS
(
    SELECT
        c.[LoteCafeId],
        SUM(c.[Monto]) AS [CostoProduccion]
    FROM [Costos].[CostosLote] AS c
    WHERE c.[EstadoCosto] = 1
      AND c.[EtapaAplicada] = 1 -- Producción
    GROUP BY c.[LoteCafeId]
),
CostoVendido AS
(
    SELECT
        d.[LoteCafeId],
        SUM(d.[CostoProduccionTotalAplicado]) AS [CostoVendido],
        COUNT(*) AS [Lineas]
    FROM [Ventas].[VentaDetalles] AS d
    JOIN [Ventas].[Ventas] AS v ON v.[VentaId] = d.[VentaId]
    WHERE v.[Estado] = 1
      AND d.[LoteCafeId] IS NOT NULL
      AND d.[CostoProduccionTotalAplicado] IS NOT NULL
    GROUP BY d.[LoteCafeId]
)
SELECT
    p.[LoteCafeId],
    p.[CostoProduccion],
    ISNULL(v.[CostoVendido], 0) AS [CostoVendido],
    p.[CostoProduccion] - ISNULL(v.[CostoVendido], 0) AS [CostoInventarioTeorico],
    ISNULL(v.[Lineas], 0) AS [LineasVendidas],
    'Costo vendido mayor que el costo de producción del lote' AS [Hallazgo]
FROM CostoProduccion AS p
LEFT JOIN CostoVendido AS v ON v.[LoteCafeId] = p.[LoteCafeId]
WHERE ISNULL(v.[CostoVendido], 0) > p.[CostoProduccion] + 0.01;

-- =============================================================================
-- 6. Costos huérfanos o de lotes eliminados
-- =============================================================================

-- 6.1 Costo activo de un lote inexistente, eliminado o con FKs rotas.
SELECT
    c.[CostoLoteId],
    c.[LoteCafeId],
    c.[ConceptoCostoId],
    c.[PresentacionCafeId],
    c.[TipoCafeId],
    c.[EstadoCosto],
    CASE
        WHEN l.[LoteCafeId] IS NULL THEN 'Lote inexistente'
        WHEN l.[Estado] = 4 THEN 'Lote eliminado con costo activo'
        WHEN cc.[ConceptoCostoId] IS NULL THEN 'Concepto inexistente'
        WHEN c.[PresentacionCafeId] IS NOT NULL AND p.[PresentacionCafeId] IS NULL THEN 'Presentación inexistente'
        WHEN c.[TipoCafeId] IS NOT NULL AND t.[TipoCafeId] IS NULL THEN 'Tipo de café inexistente'
        WHEN c.[CostoRelacionadoId] IS NOT NULL AND cr.[CostoLoteId] IS NULL THEN 'Ajuste con costo relacionado inexistente'
    END AS [Hallazgo]
FROM [Costos].[CostosLote] AS c
LEFT JOIN [Inventario].[LotesCafeTerminado] AS l ON l.[LoteCafeId] = c.[LoteCafeId]
LEFT JOIN [Costos].[ConceptosCosto] AS cc ON cc.[ConceptoCostoId] = c.[ConceptoCostoId]
LEFT JOIN [Inventario].[PresentacionesCafe] AS p ON p.[PresentacionCafeId] = c.[PresentacionCafeId]
LEFT JOIN [Inventario].[TiposCafe] AS t ON t.[TipoCafeId] = c.[TipoCafeId]
LEFT JOIN [Costos].[CostosLote] AS cr ON cr.[CostoLoteId] = c.[CostoRelacionadoId]
WHERE c.[EstadoCosto] = 1
  AND (l.[LoteCafeId] IS NULL
       OR l.[Estado] = 4
       OR cc.[ConceptoCostoId] IS NULL
       OR (c.[PresentacionCafeId] IS NOT NULL AND p.[PresentacionCafeId] IS NULL)
       OR (c.[TipoCafeId] IS NOT NULL AND t.[TipoCafeId] IS NULL)
       OR (c.[CostoRelacionadoId] IS NOT NULL AND cr.[CostoLoteId] IS NULL));

-- 6.2 Costo de materia prima apuntando a un movimiento de un lote eliminado.
SELECT
    c.[CostoLoteId],
    c.[LoteCafeId],
    c.[MovimientoInventarioCompraCafeId],
    l.[Estado] AS [EstadoLote],
    'Costo de materia prima de lote eliminado' AS [Hallazgo]
FROM [Costos].[CostosLote] AS c
JOIN [Inventario].[LotesCafeTerminado] AS l ON l.[LoteCafeId] = c.[LoteCafeId]
WHERE c.[EstadoCosto] = 1
  AND l.[Estado] = 4;

-- =============================================================================
-- 7. Histórico protegido: no debe existir backfill de lotes ni ventas
-- =============================================================================

-- 7.1 Lote anterior a FechaInicioCosteo con filas de costo.
SELECT
    l.[LoteCafeId],
    l.[CodigoLote],
    l.[FechaProduccion],
    COUNT(c.[CostoLoteId]) AS [FilasCosto],
    SUM(c.[Monto]) AS [MontoTotal],
    'Lote histórico con costos: posible backfill' AS [Hallazgo]
FROM [Inventario].[LotesCafeTerminado] AS l
JOIN [Costos].[CostosLote] AS c ON c.[LoteCafeId] = l.[LoteCafeId]
WHERE l.[FechaProduccion] < @FechaInicio
GROUP BY l.[LoteCafeId], l.[CodigoLote], l.[FechaProduccion];

-- 7.2 Detalle de venta anterior a FechaInicioCosteo con lote o costo aplicado.
SELECT
    v.[VentaId],
    v.[NumeroVenta],
    v.[FechaVenta],
    d.[VentaDetalleId],
    d.[LoteCafeId],
    d.[CostoProduccionTotalAplicado],
    d.[TipoCosteoAplicado],
    'Venta histórica con lote o costo: posible backfill' AS [Hallazgo]
FROM [Ventas].[VentaDetalles] AS d
JOIN [Ventas].[Ventas] AS v ON v.[VentaId] = d.[VentaId]
WHERE v.[FechaVenta] < @FechaInicio
  AND (d.[LoteCafeId] IS NOT NULL
       OR d.[CostoProduccionTotalAplicado] IS NOT NULL
       OR d.[CostoUnitarioProduccionAplicado] IS NOT NULL
       OR d.[TipoCosteoAplicado] IS NOT NULL);

-- 7.3 Cobertura informativa: lotes históricos/costeables y ventas con costo.
SELECT
    @FechaInicio AS [FechaInicioCosteo],
    SUM(CASE WHEN l.[FechaProduccion] >= @FechaInicio THEN 1 ELSE 0 END) AS [LotesCosteables],
    SUM(CASE WHEN l.[FechaProduccion] < @FechaInicio THEN 1 ELSE 0 END) AS [LotesHistoricos],
    SUM(CASE WHEN l.[FechaProduccion] < @FechaInicio AND l.[Costos] > 0
             THEN 1 ELSE 0 END) AS [HistoricosConCostos]
FROM
(
    SELECT
        l.[LoteCafeId],
        l.[FechaProduccion],
        (SELECT COUNT(*) FROM [Costos].[CostosLote] AS c
         WHERE c.[LoteCafeId] = l.[LoteCafeId]) AS [Costos]
    FROM [Inventario].[LotesCafeTerminado] AS l
    WHERE l.[Estado] <> 4
) AS l;

SELECT
    COUNT(*) AS [LineasVenta],
    SUM(CASE WHEN d.[CostoProduccionTotalAplicado] IS NOT NULL THEN 1 ELSE 0 END) AS [LineasConCosto],
    CAST(
        100.0 * SUM(CASE WHEN d.[CostoProduccionTotalAplicado] IS NOT NULL THEN 1 ELSE 0 END)
        / NULLIF(COUNT(*), 0) AS decimal(9,4)) AS [CoberturaPorcentaje]
FROM [Ventas].[VentaDetalles] AS d
JOIN [Ventas].[Ventas] AS v ON v.[VentaId] = d.[VentaId]
WHERE v.[Estado] = 1
  AND v.[FechaVenta] >= @FechaInicio;
