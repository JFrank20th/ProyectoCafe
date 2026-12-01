/*
    Línea base de auditoría — Compras de café / Café tostado / Ventas.
    Fase 0 del plan DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md

    SOLO LECTURA. Este script no crea, actualiza ni elimina datos ni esquema.
    Ejecutar contra una copia o contra la base de desarrollo con permiso de
    lectura. No ejecutar migraciones a partir de este archivo.

    Uso:
      sqlcmd -S <servidor> -d <base> -U <usuario> -N -i DOCS/LINEA-BASE-AUDITORIA.sql
*/

SET NOCOUNT ON;
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;

/* 1. Contexto de la base consultada. */
SELECT
    DB_NAME() AS BaseDatos,
    SYSUTCDATETIME() AS FechaUtcConsulta,
    (SELECT COUNT(*) FROM sys.tables) AS TablasUsuario;

/* 2. Compras: conteos, pesos y montos. */
SELECT
    COUNT(*) AS Compras,
    ISNULL(SUM(PesoInicialKg), 0) AS KgComprados,
    ISNULL(SUM(ValorBase), 0) AS ValorBaseTotal,
    ISNULL(SUM(ValorIncentivos), 0) AS ValorIncentivosTotal,
    ISNULL(SUM(TotalPagar), 0) AS TotalPagar,
    SUM(CASE WHEN RequiereSecadoAplicado = 1 THEN 1 ELSE 0 END) AS ComprasRequierenSecado,
    SUM(CASE WHEN Estado = 1 THEN 1 ELSE 0 END) AS ComprasRegistradas,
    SUM(CASE WHEN Estado = 2 THEN 1 ELSE 0 END) AS ComprasSecadoCompletado
FROM Compras.ComprasCafe;

/* 3. Secados: conteo y pesos. */
SELECT
    COUNT(*) AS Secados,
    ISNULL(SUM(PesoFinalKg), 0) AS KgPesoFinal,
    ISNULL(SUM(ReduccionKg), 0) AS KgReduccion,
    ISNULL(SUM(ReduccionPorcentaje), 0) AS SumaPorcentajesReduccion
FROM Compras.SecadosCompraCafe;

/* 4. Compras que requieren secado, siguen Registradas y no tienen fila de secado. */
SELECT
    COUNT(*) AS ComprasInconsistentesSecado
FROM Compras.ComprasCafe c
WHERE c.RequiereSecadoAplicado = 1
  AND c.Estado = 1
  AND NOT EXISTS (
      SELECT 1 FROM Compras.SecadosCompraCafe s
      WHERE s.CompraCafeId = c.CompraCafeId
  );

/* 5. Catálogos involucrados. */
SELECT 'TiposCompraCafe' AS Catalogo, COUNT(*) AS Total,
       SUM(CASE WHEN Estado = 1 THEN 1 ELSE 0 END) AS Activos
FROM Compras.TiposCompraCafe
UNION ALL
SELECT 'TiposProcesoCafe', COUNT(*), SUM(CASE WHEN Estado = 1 THEN 1 ELSE 0 END)
FROM Inventario.TiposProcesoCafe
UNION ALL
SELECT 'VariedadesCafe', COUNT(*), SUM(CASE WHEN Estado = 1 THEN 1 ELSE 0 END)
FROM Inventario.VariedadesCafe
UNION ALL
SELECT 'TiposTuesteCafe', COUNT(*), SUM(CASE WHEN Estado = 1 THEN 1 ELSE 0 END)
FROM Inventario.TiposTuesteCafe
UNION ALL
SELECT 'PresentacionesCafe', COUNT(*), SUM(CASE WHEN Estado = 1 THEN 1 ELSE 0 END)
FROM Inventario.PresentacionesCafe;

/* 6. Lotes de café terminado por estado. */
SELECT
    COUNT(*) AS Lotes,
    SUM(CASE WHEN Estado = 1 THEN 1 ELSE 0 END) AS Activos,
    SUM(CASE WHEN Estado = 2 THEN 1 ELSE 0 END) AS Agotados,
    SUM(CASE WHEN Estado = 3 THEN 1 ELSE 0 END) AS Bloqueados,
    SUM(CASE WHEN Estado = 4 THEN 1 ELSE 0 END) AS Eliminados,
    SUM(CASE WHEN TipoProcesoCafeId IS NULL THEN 1 ELSE 0 END) AS SinTipoProceso,
    SUM(CASE WHEN VariedadCafeId IS NULL THEN 1 ELSE 0 END) AS SinVariedad
FROM Inventario.LotesCafeTerminado;

/* 7. Existencias: paquetes y kg netos. */
SELECT
    COUNT(*) AS Existencias,
    ISNULL(SUM(CantidadPaquetes), 0) AS Paquetes,
    ISNULL(SUM(CAST(CantidadPaquetes AS decimal(18,3)) * PesoUnitarioGramos / 1000.0), 0) AS KgNetos
FROM Inventario.LotesCafeExistencias;

/* 8. Movimientos por tipo. */
SELECT
    TipoMovimiento,
    COUNT(*) AS Movimientos,
    ISNULL(SUM(CantidadPaquetes), 0) AS Paquetes,
    ISNULL(SUM(PesoNetoKg), 0) AS Kg
FROM Inventario.MovimientosLoteCafe
GROUP BY TipoMovimiento
ORDER BY TipoMovimiento;

/* 9. Ventas por estado. */
SELECT
    Estado,
    COUNT(*) AS Ventas,
    ISNULL(SUM(Total), 0) AS Total
FROM Ventas.Ventas
GROUP BY Estado
ORDER BY Estado;

/* 10. Pagos de ventas. */
SELECT
    COUNT(*) AS Pagos,
    ISNULL(SUM(Monto), 0) AS MontoPagado
FROM Ventas.PagosVenta;

/* 11. Lotes con proceso que no existe en el catálogo (FK huérfana lógica). */
SELECT COUNT(*) AS LotesConProcesoInexistente
FROM Inventario.LotesCafeTerminado l
LEFT JOIN Inventario.TiposProcesoCafe p
    ON p.TipoProcesoCafeId = l.TipoProcesoCafeId
WHERE l.TipoProcesoCafeId IS NOT NULL
  AND p.TipoProcesoCafeId IS NULL;

/* 12. Lotes con ventas o movimientos distintos de la producción inicial.
       Referencia histórica: VENTA-*, CANCELACION-*, ANULACION-*. */
SELECT
    COUNT(DISTINCT l.LoteCafeId) AS LotesConVentasOMovimientos
FROM Inventario.LotesCafeTerminado l
JOIN Inventario.LotesCafeExistencias e
    ON e.LoteCafeId = l.LoteCafeId
JOIN Inventario.MovimientosLoteCafe m
    ON m.LoteCafeExistenciaId = e.LoteCafeExistenciaId
WHERE m.Referencia LIKE 'VENTA-%'
   OR m.Referencia LIKE 'CANCELACION-%'
   OR m.Referencia LIKE 'ANULACION-%';

/* 13. Movimientos de venta/cancelación/anulación por prefijo de referencia. */
SELECT
    SUM(CASE WHEN Referencia LIKE 'VENTA-%' THEN 1 ELSE 0 END) AS MovimientosVenta,
    SUM(CASE WHEN Referencia LIKE 'CANCELACION-%' THEN 1 ELSE 0 END) AS MovimientosCancelacion,
    SUM(CASE WHEN Referencia LIKE 'ANULACION-%' THEN 1 ELSE 0 END) AS MovimientosAnulacion
FROM Inventario.MovimientosLoteCafe;

/* 14. Seguridad: roles y permisos actuales. */
SELECT
    (SELECT COUNT(*) FROM Seguridad.Roles) AS Roles,
    (SELECT COUNT(*) FROM Seguridad.RolesPermisos) AS PermisosAsignados,
    (SELECT COUNT(*) FROM Seguridad.RolesPermisos
      WHERE Modulo = 'Inventario.Variedades') AS PermisosInventarioVariedades,
    (SELECT COUNT(*) FROM Seguridad.RolesPermisos
      WHERE Modulo = 'Inventario.TiposProceso') AS PermisosInventarioTiposProceso,
    (SELECT COUNT(*) FROM Seguridad.RolesPermisos
      WHERE Modulo = 'Compras.Compras') AS PermisosComprasCompras;

/* 15. Compras con liquidación que no cumple TotalPagar = ValorBase + ValorIncentivos.
       No debería devolver filas por el check constraint. */
SELECT COUNT(*) AS ComprasConTotalInconsistente
FROM Compras.ComprasCafe
WHERE TotalPagar <> ValorBase + ValorIncentivos;

/* 16. Detalle mínimo para conciliación por compra (opcional, puede ser largo). */
SELECT TOP (20)
    CompraCafeId,
    NumeroCompra,
    FechaCompra,
    PesoInicialKg,
    RequiereSecadoAplicado,
    Estado,
    ValorBase,
    ValorIncentivos,
    TotalPagar
FROM Compras.ComprasCafe
ORDER BY CompraCafeId DESC;
