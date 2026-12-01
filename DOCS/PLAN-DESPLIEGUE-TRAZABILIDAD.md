# Plan de despliegue y rollback — Trazabilidad Compras → Café tostado

> **Fase:** 6 (validación integral, documentación y despliegue).
> **Alcance:** release de las fases 1–5 del
> [`PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md`](PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md).
> **Última validación:** 2026-12-01.
> **Estado:** plan listo para aprobación. **No se ejecutó contra producción.**

Este documento es el runbook de la release. La evidencia de pruebas,
migraciones y conciliaciones está en
[`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).

---

## 1. Qué cambia en esta release

| Componente | Cambio |
| --- | --- |
| Base de datos | 4 migraciones nuevas: catálogos unificados, inventario de materia prima y secado por etapas, consumo trazable desde lotes, origen de movimiento y regularización. |
| API | Nuevos endpoints de inventario de materia prima, variedades en Compras, alta transaccional de lote, regularización y eliminación con reversa. Se retiran los endpoints de variedades y tipos de proceso de Inventario. |
| Portal | Compras con pestaña Inventario, variedades y tipos unificados; Café tostado consume materia prima, muestra mezcla/rendimiento y bloquea históricos; Ventas bloquea lotes sin trazabilidad; Dashboard agrega KPIs de materia prima. |
| Permisos | `Inventario.Variedades` → `Compras.Variedades`; `Inventario.TiposProceso` → `Compras.Tipos`; se agrega `Compras.Inventario` y `Inventario.Lotes:Eliminar`. |
| Script | `tools/sqlserver-migrate-current.sql`, generado con EF Core, idempotente y probado dos veces. |

La release **no** agrega módulos de producción ni contabilidad, no cambia la
liquidación de compras y no cambia el cálculo de ventas.

---

## 2. Ventana de mantenimiento

La migración retira columnas y endpoints que la versión anterior de la API y el
Portal usan. Por eso **no es una release de cero downtime**.

1. Acordar una ventana de baja actividad con el negocio.
2. Avisar a los usuarios y no iniciar compras, secados, lotes, ventas,
   regularizaciones ni eliminaciones durante la ventana.
3. Detener el tráfico de negocio antes de migrar:
   - reducir `pc-api` y `pc-portal` a 0 réplicas, o
   - desactivar el ingress/ingress traffic de ambas apps, o
   - detener los contenedores en un entorno local.
4. Confirmar que no quedan solicitudes en curso ni jobs internos.
5. Ejecutar el respaldo y la migración.
6. Desplegar API, desplegar Portal y ejecutar el smoke test.
7. Reabrir tráfico y comunicar el cierre de la ventana.

Duración estimada de la interrupción: **15–30 minutos**, más el tiempo de
restauración si el rollback es necesario. La migración de la base es de pocos
segundos a pocos minutos según el volumen.

> En Azure Container Apps, `az containerapp update --min-replicas 0
> --max-replicas 0` no es un mecanismo de mantenimiento fiable. Es preferible
> retirar el tráfico del ingress o desplegar una revisión con una página de
> mantenimiento. No publiques la API sin ingress: el navegador la llama
> directamente.

---

## 3. Requisitos previos

- [ ] Aprobación explícita del responsable del sistema y del negocio.
- [ ] Ventana de mantenimiento confirmada.
- [ ] Backup completo de Azure SQL verificado (ver §4).
- [ ] Credencial DDL de despliegue con permisos para aplicar el script
      (`db_owner` o `db_ddladmin`).
- [ ] Imágenes anteriores de `pc-api` y `pc-portal` identificadas por tag SHA.
- [ ] Variables del environment `production` de GitHub verificadas
      (`API_BASE_URL`, `PORTAL_BASE_URL`, Key Vault y smoke test).
- [ ] Script `tools/sqlserver-migrate-current.sql` generado desde el commit que
      se va a desplegar.
- [ ] Resultado verde de CI y de las pruebas de la Fase 6.
- [ ] Consultas de conciliación preparadas
      ([`CONCILIACION-TRAZABILIDAD.sql`](CONCILIACION-TRAZABILIDAD.sql)).

---

## 4. Backup obligatorio

El rollback real es **restaurar el backup**. Las migraciones son
*forward-only* en producción y el `Down` de EF no recupera los consumos,
reversas, ajustes ni regularizaciones creados después de la release.

### 4.1 Azure SQL

Opción recomendada: copia de la base antes de la ventana.

```powershell
# Copia consistente dentro de Azure SQL (no requiere detener la API,
# pero la ventana de mantenimiento evita cambios durante la migración).
az sql db copy `
  --resource-group "<resource-group>" `
  --server "<sql-server>" `
  --name "<base-produccion>" `
  --dest-name "<base-backup-fase6>" `
  --service-objective "<mismo-o-mayor-slo>"
```

Verifica el estado y conserva el nombre de la copia en el registro del
despliegue:

```powershell
az sql db show -g "<resource-group>" -s "<sql-server>" -n "<base-backup-fase6>" `
  --query "{status:status, created:creationDate}" -o table
```

Alternativa: exportar un `.bacpac` a Storage con `sqlpackage` o
`az sql db export`. En cualquier caso, **no inicies la migración** hasta
confirmar que la copia está `Online` y que se puede consultar.

### 4.2 SQL Server local o VM

```powershell
sqlcmd -S <servidor> -E -C -b -Q `
  "BACKUP DATABASE [<base>] TO DISK=N'<ruta>\<base>-pre-fase6.bak' WITH INIT, CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'<ruta>\<base>-pre-fase6.bak';"
```

Guarda el `.bak` fuera del repositorio y verifica la restauración en una base
de ensayo antes de la ventana.

### 4.3 Qué guardar en el registro del despliegue

- Fecha y hora UTC del backup.
- Nombre de la base/copia y ubicación.
- Tag SHA de las imágenes anteriores de API y Portal.
- Resultado de `RESTORE VERIFYONLY` o estado `Online` de la copia.
- Responsable que aprobó la ventana y el backup.

---

## 5. Orden de despliegue

### Paso 1 — Congelar tráfico y confirmar estado

1. Detener API y Portal (0 réplicas o ingress sin tráfico).
2. Verificar que no hay operaciones en curso.
3. Ejecutar las consultas de línea base de
   [`CONCILIACION-TRAZABILIDAD.sql`](CONCILIACION-TRAZABILIDAD.sql) y guardar
   los resultados.
4. Confirmar el backup.

### Paso 2 — Aplicar el esquema

El workflow de CI aplica el script antes de actualizar la API, pero la
ventana de mantenimiento y el backup son responsabilidad del despliegue.

```powershell
$env:Database__ConnectionString = "<cadena-de-produccion>"
pwsh -File .\scripts\db-migrate.ps1
```

El script es idempotente. Si falla:

1. **No continúes** con el despliegue de imágenes.
2. Captura el error y el lote que falló.
3. Restaura el backup o corrige en una copia; no reintentes a ciegas.
4. Si ya se aplicaron migraciones parciales, el estado seguro es restaurar.

Verifica el historial y los objetos:

```sql
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;

SELECT OBJECT_ID(N'Compras.InventarioCompraCafe') AS InventarioMP,
       OBJECT_ID(N'Compras.MovimientosInventarioCompraCafe') AS LedgerMP,
       OBJECT_ID(N'Compras.TiposProcesoCafeLegacy') AS TiposLegacy;
```

Deben aparecer las 4 migraciones nuevas y las tablas de inventario/ledger.
En la release de trazabilidad (Fase 6) `TiposLegacy` debe existir. Después de
la limpieza de legado (Fase 7) debe ser `NULL`; ver
[`CIERRE-FASE-7-LIMPIEZA-LEGADO.md`](CIERRE-FASE-7-LIMPIEZA-LEGADO.md).

### Paso 3 — Desplegar la API

1. Publica/actualiza `pc-api` con la imagen del commit validado.
2. Espera la revisión `Provisioned`, `Running` y `Healthy`.
3. Comprueba `GET /health` y `GET /health/ready`.
4. No avances si readiness devuelve `503`.

### Paso 4 — Desplegar el Portal

1. Publica/actualiza `pc-portal` con la misma release.
2. Comprueba `GET /login` y que el Portal apunte a la API correcta.
3. Valida CORS/cookies si cambió el dominio; en esta release no se esperan
   cambios de configuración.

### Paso 5 — Verificación funcional

1. Ejecuta el smoke test de infraestructura:

   ```powershell
   $env:PROYECTOCAFE_SMOKE_EMAIL = "<usuario-smoke>"
   $env:PROYECTOCAFE_SMOKE_PASSWORD = "<contraseña>"
   pwsh -File .\scripts\smoke-azure.ps1 `
     -ApiBaseUrl "https://api.tudominio.com" `
     -PortalBaseUrl "https://app.tudominio.com"
   ```

2. Ejecuta las consultas de conciliación
   [`CONCILIACION-TRAZABILIDAD.sql`](CONCILIACION-TRAZABILIDAD.sql). Todas
   deben devolver 0 diferencias.
3. Con un usuario operativo, valida en el Portal:
   - compra sin secado con saldo;
   - compra con dos etapas de secado;
   - ajuste positivo y negativo;
   - lote con consumo parcial y lote con mezcla;
   - rechazo de consumo excesivo;
   - lote histórico bloqueado, regularizado y venta posterior;
   - eliminación de lote elegible y reversa del saldo;
   - Dashboard con KPIs de materia prima.
4. Reabre el tráfico y comunica el cierre de la ventana.

Los pasos funcionales detallados y su evidencia están en
[`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).

---

## 6. Variables y feature flag

Esta release **no agrega variables de entorno nuevas** ni requiere cambios en
Key Vault, CORS, cookies o dominios.

El plan original recomendaba una bandera
`Trazabilidad:BloquearLotesHistoricos`. **No está implementada en esta
release.** No la documentes como disponible ni la configures esperando efecto.
Si la operación necesita desbloquear temporalmente lotes históricos, las
opciones son:

1. regularizar los lotes antes de reabrir (recomendado);
2. posponer la release;
3. implementar la bandera en una release posterior, fuera del alcance de la
   Fase 6.

---

## 7. Rollback

### 7.1 Regla de oro

**Restaurar el backup y volver a las imágenes anteriores.** No ejecutes el
`Down` de EF en producción como rollback: elimina inventario, consumos,
reversas, ajustes y datos de trazabilidad creados después de la release.

### 7.2 Cuándo hacer rollback

- El script falla y no se puede completar de forma segura.
- La API no arranca o `/health/ready` no responde.
- La conciliación detecta diferencias de saldo, consumos o permisos.
- El smoke test funcional falla y no hay corrección inmediata.
- El negocio no puede operar por lotes históricos bloqueados.

### 7.3 Procedimiento

1. Detén API y Portal (0 réplicas o sin tráfico).
2. Restaura la base desde el backup verificado:
   - Azure SQL: restaura la copia/backup sobre la base de producción o crea
     una base nueva y actualiza la cadena de conexión.
   - SQL Server: `RESTORE DATABASE ... WITH REPLACE` desde el `.bak`.
3. Confirma que el historial de migraciones volvió al estado anterior y que
   las tablas nuevas ya no existen.
4. Despliega las imágenes anteriores de `pc-api` y `pc-portal` por tag SHA.
5. Verifica `GET /health`, `GET /health/ready`, `GET /login` y el smoke test de
   infraestructura.
6. Ejecuta una consulta de humo de compras, lotes y ventas.
7. Documenta el incidente, la causa y el estado final.

### 7.4 Rollback de una migración aislada

El `Down` de EF se probó en una copia durante la Fase 6 y revierte el esquema
de 18 a 14 migraciones. Sirve para ensayos y para entender el esquema, **no**
como rollback de producción: al revertir se pierden el inventario de materia
prima, los consumos, las reversas y las regularizaciones. La evidencia está en
[`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).

### 7.5 Rollback de la aplicación sin rollback de esquema

No es seguro: la versión anterior de la API usa `Inventario.VariedadesCafe`,
`Inventario.TiposProcesoCafe` y `LotesCafeTerminado.TipoProcesoCafeId`, que la
migración retira. Si el esquema nuevo está aplicado, la API anterior fallará.
El orden correcto es **restaurar base → desplegar imágenes anteriores**.

---

## 8. Verificación posterior

```sql
-- Una fila de inventario por compra
SELECT COUNT(*) FROM Compras.ComprasCafe c
WHERE NOT EXISTS (
    SELECT 1 FROM Compras.InventarioCompraCafe i
    WHERE i.CompraCafeId = c.CompraCafeId);

-- Saldo distinto del ledger
WITH L AS (
    SELECT CompraCafeId,
           SUM(CASE WHEN TipoMovimiento IN (1,2,4,5) THEN PesoKg ELSE 0 END)
             - SUM(CASE WHEN TipoMovimiento IN (3,6) THEN PesoKg ELSE 0 END) AS Saldo
    FROM Compras.MovimientosInventarioCompraCafe
    GROUP BY CompraCafeId)
SELECT COUNT(*) FROM Compras.InventarioCompraCafe i
LEFT JOIN L ON L.CompraCafeId = i.CompraCafeId
WHERE ABS(i.PesoDisponibleKg - ISNULL(L.Saldo, 0)) > 0.0005;

-- Permisos viejos que no deben existir
SELECT COUNT(*) FROM Seguridad.RolesPermisos
WHERE Modulo IN ('Inventario.Variedades', 'Inventario.TiposProceso');
```

El conjunto completo está en
[`CONCILIACION-TRAZABILIDAD.sql`](CONCILIACION-TRAZABILIDAD.sql).

---

## 9. Checklist de la ventana

**Antes**

- [ ] Aprobación y ventana confirmadas.
- [ ] Backup `Online`/verificado y registrado.
- [ ] Imágenes anteriores por SHA registradas.
- [ ] Script del commit correcto.
- [ ] Tráfico detenido.
- [ ] Línea base de conciliación guardada.

**Durante**

- [ ] Script aplicado sin errores.
- [ ] 4 migraciones nuevas en `__EFMigrationsHistory`.
- [ ] Tablas de inventario/ledger creadas.
- [ ] API desplegada y `health/ready` en `200`.
- [ ] Portal desplegado y `/login` en `200`.

**Después**

- [ ] Smoke test de infraestructura en `0`.
- [ ] Conciliación sin diferencias.
- [ ] Compra sin secado y con secado por etapas verificadas.
- [ ] Ajustes, consumo, mezcla, rendimiento, históricos y reversa verificados.
- [ ] Dashboard con KPIs de materia prima.
- [ ] Tráfico reabierto y usuarios avisados.
- [ ] Registro del despliegue cerrado.

---

## 10. Release posterior — limpieza de legado (Fase 7)

Esta release es independiente de la de trazabilidad y solo debe ejecutarse
**después de al menos una release estable** y con backup verificado.

| Componente | Cambio |
| --- | --- |
| Base de datos | 1 migración: `EliminarTiposProcesoCafeLegacy` retira `Compras.TiposProcesoCafeLegacy`. |
| Código/API/Portal | Sin cambios funcionales; no se tocan compras, lotes, inventario, ledger ni ventas. |
| Script | `tools/sqlserver-migrate-current.sql` regenerado (19 migraciones). |

Pasos:

1. Confirmar la release estable y el backup reciente.
2. Ejecutar el script idempotente en una copia y correr
   [`CONCILIACION-TRAZABILIDAD.sql`](CONCILIACION-TRAZABILIDAD.sql).
3. En la ventana, aplicar el script a producción.
4. Verificar:

   ```sql
   SELECT OBJECT_ID(N'Compras.TiposProcesoCafeLegacy', N'U') AS TiposLegacy; -- NULL
   SELECT COUNT(*) FROM dbo.__EFMigrationsHistory;                          -- 19
   ```

5. Smoke test de Compras y Café tostado (crear compra, lote y venta).

La migración falla y no elimina nada si encuentra un tipo legacy sin equivalente
en `Compras.TiposCompraCafe` o una FK que la referencie. El `Down` no recupera
datos: el rollback es restaurar el backup.
Ver [`CIERRE-FASE-7-LIMPIEZA-LEGADO.md`](CIERRE-FASE-7-LIMPIEZA-LEGADO.md).

---

## 11. Contactos y escalamiento

- Responsable funcional: negocio/operación cafetalera.
- Responsable técnico: ingeniería del ProyectoCafe.
- Responsable de base de datos: quien ejecuta el script y el backup.
- Si falla la migración o el smoke test, **no promociones** y aplica §7.
