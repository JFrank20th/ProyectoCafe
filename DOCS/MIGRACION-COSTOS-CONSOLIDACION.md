# Migración de consolidación de costos y retiro del catálogo legado

## Alcance

Migraciones involucradas (en orden):

1. `20261220175600_EvolucionarCostosLoteClaseConceptoDetalleMateriaPrima`
   - Agrega `ClaseCostoLote`, `Concepto` y la tabla
     `Costos.CostosLoteMateriaPrimaDetalle`.
   - Backfill de `ClaseCostoLote`:
     - `OrigenCosto = 1` (`MateriaPrimaAutomatica`) → `1` (`MateriaPrima`)
     - `OrigenCosto = 4` (`Ajuste`) → `3` (`Ajuste`)
     - resto → `2` (`GastoAdicional`)
2. `20261220181220_ConsolidarCostoMateriaPrimaPorLote`
   - Reasegura el backfill de `ClaseCostoLote`.
   - Por cada lote con filas activas de materia prima automática:
     - deja como cabecera la fila de menor `CostoLoteId`;
     - suma `Monto` y `BaseCantidad` en la cabecera;
     - crea un `CostosLoteMateriaPrimaDetalle` por cada movimiento original,
       tomando monto/base/tarifa de la fila y compra/secado del movimiento;
     - anula las filas adicionales con observación
       `Consolidado en CostoLoteId X` (conservando su monto/base originales);
     - remapea `CostoRelacionadoId` de los ajustes hacia la cabecera.
   - Anula estimados automáticos activos (`TipoCosteo = 1` o
     `OrigenCosto = 2`) únicamente en lotes sin filas en
     `Ventas.VentaDetalles`. Los lotes vendidos y sus snapshots de venta no se
     modifican.
   - Crea el índice único filtrado
     `UQ_Costos_CostosLote_MateriaPrimaActiva` sobre `LoteCafeId` con filtro
     `[ClaseCostoLote] = 1 AND [EstadoCosto] = 1`.
3. `20261220203111_RetirarUmbralVariacionCosteo`
   - Retira `UmbralVariacionPorcentaje` y su restricción CHECK.
4. `20261220212814_RetirarCatalogoCostoLegacy`
   - Elimina la FK e índice de `CostosLote.ConceptoCostoId`.
   - Conserva `ConceptoCostoId` nullable como columna histórica legada, sin
     navegación EF ni uso activo.
   - Verifica que no existan FKs externas hacia el catálogo y elimina
     `Costos.TarifasConcepto` y `Costos.ConceptosCosto`.
   - Guarda idempotente para retirar `UmbralVariacionPorcentaje` si aún
     existiera en una base parcialmente migrada.

4. `20261221012521_AgregarAjustesCostoVenta`
   - Crea `Costos.AjustesCostoVenta` para registrar ajustes trazables por línea de
     venta sin modificar los snapshots originales.
5. `20261221020000_AjustesCostoVentaHistorialEdicionCostos`
   - Reemplaza el índice único `UQ_Costos_AjustesCostoVenta_CostoLoteDetalle` por
     el índice no único `IX_Costos_AjustesCostoVenta_CostoLoteDetalle`.
   - Permite acumular varios ajustes de venta para la misma fila de costo y línea
     cuando un costo se edita o elimina después de la venta, conservando el
     historial completo de ajustes compensatorios.

El modelo EF ya no contiene las entidades `ConceptoCosto` ni
`TarifaConcepto`. Los enums de clasificación histórica se conservan en
`ClasificacionCosto.cs`.

## Aplicación

1. Tomar backup verificado (`COPY_ONLY, CHECKSUM`) de la base.
2. Aplicar el script oficial idempotente:

   ```powershell
   $env:Database__ConnectionString = "<cadena>"
   pwsh -File .\scripts\db-migrate.ps1
   ```

3. Validar con `DOCS/CONCILIACION-COSTOS.sql` (cada consulta debe devolver
   vacío) y revisar que no existan `Costos.ConceptosCosto` ni
   `Costos.TarifasConcepto`.
4. Ejecutar la prueba de integración SQL:

   ```powershell
   dotnet test server/api/ProyectoCafe.Tests/ProyectoCafe.Tests.csproj `
     --filter "FullyQualifiedName~ConsolidacionCostosMigracionSqlTests"
   ```

La prueba siembra datos históricos (dos movimientos de materia prima en un
lote sin ventas, ajuste apuntando a una fila no cabecera, estimados en lote sin
ventas y en lote vendido con snapshot, catálogo legado y umbral), aplica todas
las migraciones, compara totales antes/después, valida detalles, índice único,
ausencia de tablas/FK legadas, snapshot intacto y ejecuta el rollback.

`tools/sqlserver-reset-datos-operativos.sql` ya no contempla las dos tablas
legadas: vacía 21 tablas (20 con IDENTITY; `Costos.ParametrosCosteo` sin
IDENTITY) y conserva 10 tablas.

## Rollback

### Rollback recomendado en producción (exacto)

Restaurar el backup completo previo a la migración y desplegar la imagen
anterior de la API/Portal. Es el único procedimiento que recupera exactamente
el contenido histórico de `ConceptosCosto`, `TarifasConcepto`, las
observaciones originales y el destino original de cada ajuste cuando un lote
tenía más de una fila consolidada.

### Rollback estructural de EF Core

Para deshacer las migraciones nuevas en una copia de prueba:

```powershell
dotnet ef database update 20261219050740_RetirarEstadoEntregaEnPreparacion `
  --project ProyectoCafe.Infrastructure `
  --startup-project ProyectoCafe.API `
  --connection "<cadena de la copia>"
```

El `Down` de `RetirarCatalogoCostoLegacy` recrea la estructura de las tablas
legadas (con conceptos de respaldo para los ids históricos referenciados), el
`Down` de `RetirarUmbralVariacionCosteo` restituye la columna y el `Down` de
`ConsolidarCostoMateriaPrimaPorLote`:

- reactiva las filas anuladas por consolidación y restaura el monto/base/tarifa
  original de la cabecera desde su detalle;
- reactiva los estimados anulados por la migración;
- elimina los detalles de materia prima creados por la consolidación;
- restaura el índice no filtrado `IX_Costos_CostosLote_LoteCafeId`.

Este rollback deja la base consistente y conserva totales, pero no reconstruye
el contenido exacto de las tablas legadas eliminadas ni el texto exacto de las
observaciones reemplazadas. Por eso la prueba de rollback valida totales,
filas activas, snapshots y estructura; para recuperación literal usar el
backup.
