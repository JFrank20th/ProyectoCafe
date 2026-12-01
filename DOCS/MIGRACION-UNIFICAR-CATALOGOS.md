# Migración `UnificarCatalogoProcesosYVariedades`

> **Fase 1 del plan de trazabilidad.** Aplica el catálogo único de
> proceso/tipo de compra, mueve las variedades a `Compras` y agrega la variedad a
> las compras. En su momento no implementó inventario de materia prima, secado
> múltiple ni consumo desde lotes; esas capacidades se agregaron en las fases 2–4.
> El estado final validado está en
> [`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).

## Qué hace

1. Agrega `VariedadCafeId`, `VariedadCodigoAplicado` y
   `VariedadNombreAplicado` a `Compras.ComprasCafe` (nullable para históricas).
2. Mapea cada `Inventario.TiposProcesoCafe` a `Compras.TiposCompraCafe`:
   - primero por `Codigo` (sin distinguir mayúsculas ni espacios exteriores);
   - si no existe, por `Nombre`;
   - si tampoco existe, inserta el tipo con valores seguros:
     `RequiereSecado = 1`, `PorcentajePrecioCarga = 100`,
     `ValorAdicionalPorKg = 0` y el `Estado` original.
3. Agrega `TipoCompraCafeId` a `Inventario.LotesCafeTerminado`, backfillea desde
   el proceso mapeado y elimina la FK/columna `TipoProcesoCafeId`.
4. Mueve `Inventario.VariedadesCafe` a `Compras.VariedadesCafe` con
   `ALTER SCHEMA ... TRANSFER`, conservando datos, FKs e índices. Renombra los
   índices a `UQ_Compras_VariedadesCafe_*`.
5. Renombra la tabla vieja de procesos a `Compras.TiposProcesoCafeLegacy`. No
   está mapeada por EF; se conservó para auditoría hasta la Fase 7, que la
   retiró con la migración `EliminarTiposProcesoCafeLegacy`. Ver
   [`CIERRE-FASE-7-LIMPIEZA-LEGADO.md`](CIERRE-FASE-7-LIMPIEZA-LEGADO.md).
6. Migra `Seguridad.RolesPermisos`:
   - `Inventario.Variedades:*` → `Compras.Variedades:*`;
   - `Inventario.TiposProceso:*` → `Compras.Tipos:*`;
   - elimina las filas viejas sin duplicar acciones ya existentes.

## Regla de mapeo y datos históricos

- Los tipos de proceso que no existían en `TiposCompraCafe` (por ejemplo `HNY`
  y `NTL` en la línea base) se insertan con valores seguros y quedan visibles en
  la pestaña **Tipos** de Compras.
- Los lotes históricos conservan el proceso mediante `TipoCompraCafeId`. Los
  lotes sin proceso siguen con el campo nulo.
- Las compras históricas no tienen variedad; la API y el Portal las muestran
  como **No especificado**. No se inventan valores.

## Validación ejecutada

- Build Release con `-warnaserror` y `dotnet test` verdes.
- Portal: lint, type-check, test y build verdes.
- Migración aplicada en una copia local (`ProyectoCafe_MigrationTest`) con datos
  representativos:
  - tipos de proceso `LVD`, `HNY`, `NTL`;
  - variedades y lotes históricos;
  - permisos viejos asignados a un rol.
- Auditoría posterior:
  - 0 tipos de proceso sin equivalente por código;
  - 3 lotes con proceso y 3 con `TipoCompraCafeId` (el cuarto no tenía proceso);
  - `Compras.VariedadesCafe` existe y conserva sus filas;
  - `Compras.TiposProcesoCafeLegacy` existe;
  - 0 permisos viejos y 3 permisos nuevos equivalentes;
  - `DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS` sin errores.
- `Down` probado en la copia: devuelve variedades a `Inventario`, recrea
  `TiposProcesoCafe`, restaura `TipoProcesoCafeId`, devuelve los permisos viejos
  y conserva el mapeo de lotes. Después se volvió a aplicar `Up`.
- `tools/sqlserver-migrate-current.sql` regenerado y aplicado **dos veces** en
  una base vacía (`ProyectoCafe_ScriptTest`) sin errores: 15 migraciones en ese
  momento. La release final de la Fase 6 tiene 18 migraciones; la validación
  definitiva está en [`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).

## Rollback

El `Down` revierte el esquema hasta donde es posible, pero **el rollback real
requiere restaurar un backup completo**:

- no puede recuperar tipos de compra creados después de la migración;
- no puede reconstruir tipos de proceso que no existían en la tabla legacy;
- los permisos nuevos de `Compras.Tipos` no se eliminan para no perder
  asignaciones legítimas.

Procedimiento recomendado:

1. Backup completo de la base antes de migrar.
2. Detener la API o entrar en ventana de mantenimiento.
3. Aplicar el script idempotente.
4. Ejecutar las consultas de auditoría.
5. Si falla, restaurar el backup y desplegar la imagen anterior. El `Down` de EF
   sirve para ensayos en copia, no como sustituto del backup.

## Consultas de auditoría

```sql
-- Tabla legacy retirada en la Fase 7 (debe devolver NULL)
SELECT OBJECT_ID(N'Compras.TiposProcesoCafeLegacy', N'U') AS TiposLegacy;

-- La equivalencia legacy → catálogo único se validó antes del DROP. Si alguna
-- fila legacy no tenía equivalente por código o nombre, la migración
-- EliminarTiposProcesoCafeLegacy falló y no eliminó la tabla.

-- Lotes sin tipo de compra (incluye los que históricamente no tenían proceso)
SELECT l.CodigoLote
FROM Inventario.LotesCafeTerminado l
WHERE l.TipoCompraCafeId IS NULL;

-- Permisos viejos restantes
SELECT RolId, Modulo, Accion
FROM Seguridad.RolesPermisos
WHERE Modulo IN ('Inventario.Variedades', 'Inventario.TiposProceso');

-- Constraints rotos
DBCC CHECKCONSTRAINTS WITH ALL_CONSTRAINTS;
```
