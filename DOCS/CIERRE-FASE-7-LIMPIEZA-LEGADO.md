# Cierre Fase 7 — Limpieza de legado

> **Fecha:** 2026-12-01.
> **Alcance:** retiro de `Compras.TiposProcesoCafeLegacy` y de las referencias
> operativas al catálogo de procesos retirado.
> **Entorno:** Windows, .NET SDK 10.0.302, EF Core 10.0.15, Node 22.19.0,
> SQL Server 2022 local.
> **Producción:** no se ejecutó ninguna migración contra producción. La
> aplicación en producción queda pendiente de la ventana y el backup del
> runbook.
> **Confirmación recibida:** el responsable confirmó una release estable y un
> backup reciente verificado antes de iniciar la limpieza.

---

## 1. Resultado ejecutivo

| Validación | Resultado |
| --- | --- |
| Referencias de código a `TipoProcesoCafe` / `Inventario.VariedadesCafe` | **0** en Domain, Application, Infrastructure (no migraciones), API y Portal. |
| Objetos SQL, jobs o reportes que usen la tabla legacy | **0** dependencias en la copia. |
| Build backend Release con `-warnaserror` | **Verde**: 0 errores, 0 advertencias. |
| Pruebas backend | **288/288 verdes**. |
| Portal: lint, type-check, pruebas y build | **Verde**: 219/219 pruebas y build de producción correcto. |
| Migración en copia con datos | **Verde**: 18 → 19 migraciones; se retiró solo la tabla legacy. |
| Idempotencia | **Verde**: dos ejecuciones sin cambios. |
| Guarda de auditoría | **Verde**: falla y conserva la tabla si un tipo legacy no tiene equivalente. |
| Conciliación | **Sin diferencias nuevas** respecto de la Fase 6. |
| Smoke test Compras / Café tostado | **41/41 comprobaciones verdes**. |
| Rollback | Solo por restauración de backup; `Down` falla de forma explícita. |

**Conclusión:** la limpieza está lista para la ventana de producción. No cambia
reglas de negocio ni el modelo funcional; solo retira el objeto temporal de
auditoría.

---

## 2. Cambios realizados

### 2.1 Migración

`20261201135251_EliminarTiposProcesoCafeLegacy`:

- Si `Compras.TiposProcesoCafeLegacy` existe:
  1. verifica que no haya claves foráneas que la referencien;
  2. verifica que **cada** fila legacy tenga equivalente por código o nombre en
     `Compras.TiposCompraCafe`;
  3. solo entonces ejecuta `DROP TABLE`.
- Si falta un equivalente o hay una FK, lanza un error y **no elimina nada**.
  Esto garantiza que no se pierde información de auditoría que aún no esté
  representada en el catálogo único.
- Es idempotente: la guarda `OBJECT_ID(...) IS NOT NULL` y el historial de EF
  permiten ejecutarla varias veces.
- `Down` no reconstruye datos y falla con un mensaje que indica restaurar el
  backup. El rollback real es la restauración completa, tal como se documentó
  en la Fase 6.

### 2.2 Código

No hubo cambios de código productivo. La búsqueda global confirmó que el
catálogo ya no existe en:

- `ProyectoCafe.Domain`, `ProyectoCafe.Application`, `ProyectoCafe.Infrastructure`
  (fuera del historial de migraciones), `ProyectoCafe.API` ni `Portal/src`.
- Se conservan como guardas de regresión:
  - `InventarioCafeModelTests` verifica que no exista la entidad
    `TipoProcesoCafe` ni la columna `TipoProcesoCafeId`;
  - `InventarioCafeEndpointTests` verifica que los endpoints viejos devuelvan
    `404`.

Las migraciones históricas conservan sus referencias porque son inmutables y
describen el estado anterior. No se editaron.

### 2.3 Documentación y scripts

- `DOCS/CONCILIACION-TRAZABILIDAD.sql`: el punto 7 ahora verifica que la tabla
  legacy **no exista** (`TablaLegacyPresente = 0`).
- `README.md`, `server/api/README.md`,
  `DOCS/MIGRACION-UNIFICAR-CATALOGOS.md` y
  `DOCS/PLAN-DESPLIEGUE-TRAZABILIDAD.md`: estado final y procedimiento de la
  Fase 7.
- `DOCS/PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md`: nota de Fase 7 ejecutada;
  el resto se conserva como registro histórico.
- `DOCS/PROMPTS-COMPRAS-CAFE.md` y los documentos de línea base quedan marcados
  como históricos.
- `tools/sqlserver-migrate-current.sql`: regenerado con **19 migraciones**.

---

## 3. Verificación previa

### 3.1 Referencias en el repositorio

Búsqueda global sobre código y documentación operativa:

- Portal (`Portal/src`, `Portal/scripts`): **0 referencias**.
- Backend sin migraciones: solo las guardas de prueba mencionadas.
- Migraciones: referencias históricas esperadas.
- Scripts SQL operativos: `CONCILIACION-TRAZABILIDAD.sql` usa la tabla solo para
  comprobar su ausencia.

### 3.2 Objetos de base de datos

En `ProyectoCafe.Fase6.Integracion` (copia con datos y 446 filas legacy):

```sql
SELECT OBJECT_SCHEMA_NAME(referencing_id), OBJECT_NAME(referencing_id)
FROM sys.sql_expression_dependencies
WHERE referenced_entity_name IN ('TiposProcesoCafeLegacy', 'TiposProcesoCafe');
-- 0 filas

SELECT name, type_desc
FROM sys.objects
WHERE type IN ('P','V','FN','IF','TF','TR')
  AND OBJECT_DEFINITION(object_id) LIKE '%TiposProcesoCafe%';
-- 0 filas
```

No hay jobs, procedimientos, vistas ni reportes que dependan de la tabla.

### 3.3 Equivalencia de datos

| Verificación | Resultado |
| --- | --- |
| Filas en `Compras.TiposProcesoCafeLegacy` | 446 |
| Tipos legacy sin equivalente por código o nombre | **0** |
| Códigos legacy duplicados | 0 |

---

## 4. Validación en copias

### 4.1 Copias y backups

Backups con `COPY_ONLY, CHECKSUM` en
`server/api/.artifacts/db-backups/` (ignorado por git):

- `Fase7.Integracion.bak` (origen: `ProyectoCafe.Fase6.Integracion`).
- `Fase7.Smoke.bak` (origen: `ProyectoCafe.Fase6.Smoke`).

Copias usadas:

| Base | Origen | Uso |
| --- | --- | --- |
| `ProyectoCafe.Fase7.Copia` | Restauración de `Fase6.Integracion` | Migración con datos y comparación de conteos. |
| `ProyectoCafe.Fase7.Guard` | Restauración de `Fase6.Integracion` | Prueba negativa de la guarda de auditoría. |
| `ProyectoCafe.Fase7.SmokeLimpia` | Base nueva creada con el script | Smoke funcional limpio. |

### 4.2 Migración con datos

`ProyectoCafe.Fase7.Copia`:

- Primera ejecución: `Exit 0`, 18 → 19 migraciones.
- `Compras.TiposProcesoCafeLegacy`: `NULL`.
- Comparación de filas por tabla contra la copia sin migrar: la **única**
  diferencia es la desaparición de `Compras.TiposProcesoCafeLegacy` (446 filas).
  Compras, lotes, inventario, ledger, ventas y seguridad conservan sus conteos.

### 4.3 Guarda de auditoría

En `ProyectoCafe.Fase7.Guard` se insertó un tipo legacy artificial
(`ZZZ-GUARD`):

- La migración falló con el mensaje:
  `No se puede retirar Compras.TiposProcesoCafeLegacy: hay tipos legacy sin
  equivalente en Compras.TiposCompraCafe...`
- `Exit 5`, historial en 18 migraciones, tabla y 447 filas intactas.
- Se eliminó la fila artificial y se ejecutó el script **dos veces**:
  `Exit 0` en ambas, 19 migraciones y tabla legacy eliminada.

### 4.4 Idempotencia

| Base | Ejecuciones | Resultado |
| --- | --- | --- |
| `Fase7.Copia` | 1 | 18 → 19, sin errores. |
| `Fase7.Guard` | 2 posteriores al fallo | Sin cambios en la segunda. |
| `Fase7.SmokeLimpia` | 1 + reejecución de verificación | Sin cambios. |

### 4.5 Conciliación

`CONCILIACION-TRAZABILIDAD.sql` sobre `Fase7.Copia`:

| Verificación | Resultado |
| --- | --- |
| Compras sin inventario / inventario huérfano | 0 / 0 |
| Saldos y consumidos contra ledger | 0 diferencias |
| Lotes con consumo vs `PesoMateriaPrimaKg` | 0 de 118 |
| Saldos negativos | 0 |
| Etapas de secado vs `EntradaSecado` | 0 de 11 |
| Secado por encima del peso inicial | 0 |
| **Tabla legacy presente** | **0** |
| Lotes con tipo inexistente | 0 |
| Permisos viejos | 0 |
| Movimientos con origen inválido | 0 |
| Total de compra inconsistente | 0 |

Se mantienen las dos diferencias conocidas de la Fase 6, sin relación con esta
limpieza: 48 lotes sintéticos de fixtures con `PesoProducidoKg = 0` y 660 lotes
históricos bloqueados con movimientos previos. No se modificaron datos.

---

## 5. Smoke test funcional

Contra `ProyectoCafe.Fase7.SmokeLimpia` (base nueva creada con el script, 19
migraciones y sin tabla legacy), API local en `http://localhost:5099`,
`ASPNETCORE_ENVIRONMENT=Development` y script
`server/api/.artifacts/smoke-fase6.ps1`:

| # | Escenario | Resultado |
| --- | --- | --- |
| 1 | Login y CSRF | Verde |
| 2 | Compra sin secado y saldo | Verde: 100 kg |
| 3 | Compra con secado y dos etapas | Verde: 150 kg liberados |
| 4 | Ajustes +5 / −2 | Verde: 103 kg |
| 5 | Lote con consumo parcial | Verde: 40 kg MP, 30 kg producidos, 75 % |
| 6 | Lote combinado | Verde: mezcla de 2 variedades y 2 tipos, 80 % |
| 7 | Consumo excesivo | Verde: rechazo 400 sin lote |
| 8 | Venta de lote histórico | Verde: bloqueada |
| 9 | Regularización | Verde: desbloqueado, saldo 43 → 33 |
| 10 | Venta posterior | Verde |
| 11 | Eliminación y reversa | Verde: 5 kg devueltos |
| 12 | Dashboard de compras | Verde: 153 / 100 / 0 kg |
| 13 | Dashboard de ventas | Verde |
| 14 | Conciliación final | Verde: 0 diferencias |

**Resultado: 41/41 comprobaciones verdes.**

---

## 6. Despliegue a producción

Seguir la sección 10 de
[`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md):

1. Confirmar la ventana y el backup verificado del momento.
2. Aplicar `tools/sqlserver-migrate-current.sql` con
   `scripts/db-migrate.ps1`.
3. Verificar:

   ```sql
   SELECT COUNT(*) FROM dbo.__EFMigrationsHistory;                     -- 19
   SELECT OBJECT_ID(N'Compras.TiposProcesoCafeLegacy', N'U');          -- NULL
   ```

4. Ejecutar `DOCS/CONCILIACION-TRAZABILIDAD.sql`; el punto 7 debe devolver
   `TablaLegacyPresente = 0`.
5. Smoke test de Compras y Café tostado.

**Rollback:** restaurar el backup completo previo y desplegar la imagen
anterior. El `Down` de esta migración no recupera la tabla ni sus datos.

---

## 7. Riesgos residuales

| Tema | Estado | Recomendación |
| --- | --- | --- |
| Migración en producción | Pendiente de ventana | Ejecutar con backup y el runbook. |
| Rollback sin backup | No soportado | El `Down` falla a propósito; restaurar backup. |
| Documentos históricos | Conservan menciones al catálogo retirado | Están marcados como históricos; no son operativos. |
| Diferencias de fixtures de integración | Preexistentes | No afectan datos de negocio; tarea aparte. |

**Fin del reporte de cierre de la Fase 7.**
