# Scripts de base de datos

## Vigente

- `sqlserver-migrate-current.sql` — **script oficial del esquema**. Se genera con
  EF Core a partir de las migraciones y es idempotente: puede aplicarse sobre una
  base vacía o ya migrada sin duplicar objetos ni filas del historial.
- `../scripts/db-migrate.ps1` — aplica el script anterior usando la cadena de
  conexión de la variable de entorno `Database__ConnectionString`.
- `.github/workflows/ci.yml` (job `deploy`) — aplica el mismo script con
  `azure/sql-action` antes de actualizar `pc-api`; no requiere Docker ni `sqlcmd`
  local.
- `../DOCS/CONCILIACION-COSTOS.sql` — consultas de solo lectura para validar el
  ledger de costos, consolidación de materia prima, estimados, comisiones,
  ventas sin costo, asignaciones, ausencia de tablas legadas y backfill
  histórico después de migrar.
- `../DOCS/MIGRACION-COSTOS-CONSOLIDACION.md` — alcance de las migraciones de
  consolidación/retiro del catálogo de costos, validaciones y procedimiento de
  rollback.
- `sqlserver-reset-datos-operativos.sql` — reinicia los datos operativos y la
  configuración de ventas/costos sin tocar la estructura: vacía 21 tablas
  transaccionales y de configuración (ya sin las tablas legadas
  `Costos.ConceptosCosto` ni `Costos.TarifasConcepto`), reinicia sus
  `IDENTITY` y conserva seguridad (usuarios, roles y permisos), catálogos base
  y el historial de migraciones. Se ejecuta con
  `sqlcmd -b -v ApplyChanges=0` para vista previa completa (ejecuta el plan
  dentro de una transacción y hace ROLLBACK) o `-v ApplyChanges=1` para aplicar.
  Aborta si el esquema tiene tablas no contempladas; actualízalo cuando una
  migración agregue o retire tablas.

```powershell
$env:Database__ConnectionString = "<cadena de conexión>"
pwsh -File .\scripts\db-migrate.ps1
```

Para desarrollo local, si la base todavía no existe:

```powershell
$env:Database__ConnectionString = "Server=(localdb)\MSSQLLocalDB;Database=ProyectoCafe.Dev;Trusted_Connection=True;TrustServerCertificate=True"
pwsh -File .\scripts\db-migrate.ps1 -CreateDatabaseIfMissing
```

## Obsoletos (solo referencia histórica)

- `sqlserver-create-current.sql` — creación manual antigua; no incluye el esquema
  `Ventas` ni los catálogos de lote. Se conserva solo como referencia histórica y
  no se ejecuta.
- `sqlserver-reset-operacion-real.sql` — limpieza con un baseline de migraciones
  anterior a Ventas.

No uses estos dos scripts para preparar Azure SQL ni una base nueva.

## Regenerar el script oficial

Cada vez que se agrega o modifica una migración:

```powershell
Set-Location -Path "c:\ProyectoCafe\server\api"
dotnet ef migrations script --idempotent `
  --project ProyectoCafe.Infrastructure `
  --startup-project ProyectoCafe.API `
  --output ..\..\tools\sqlserver-migrate-current.sql
```

No edites el archivo generado a mano. Si tu `dotnet-ef` local es más antiguo que
los paquetes de EF Core del proyecto, actualízalo (`dotnet tool update --local
dotnet-ef`) para eliminar la advertencia de versión.
