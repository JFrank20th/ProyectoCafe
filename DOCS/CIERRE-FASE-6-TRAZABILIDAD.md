# Cierre Fase 6 — Validación integral de trazabilidad

> **Fecha:** 2026-12-01.
> **Alcance:** cierre de las fases 1–5 del
> [`PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md`](PLAN-TRAZABILIDAD-COMPRAS-CAFE-TOSTADO.md).
> **Entorno:** Windows, .NET SDK 10.0.302, Node 22.19.0, SQL Server 2022 local.
> **Producción:** no se ejecutó ninguna migración ni prueba contra producción.
> **Runbook de despliegue:** [`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md).

---

## 1. Resultado ejecutivo

| Validación | Resultado |
| --- | --- |
| Build backend Release con `-warnaserror` | **Verde**: 0 errores, 0 advertencias. |
| Pruebas backend | **288/288 verdes** (~56 s). |
| Portal: `npm ci` | **Verde** (500 paquetes). |
| Portal: lint | **Verde**, sin advertencias ni errores de ESLint. |
| Portal: type-check | **Verde**. |
| Portal: pruebas | **219/219 verdes**. |
| Portal: build de producción | **Verde**. |
| Script idempotente | **18 migraciones**; aplicado dos veces sin cambios. |
| Migración hacia adelante desde una base anterior | **Verde** (12 → 18 migraciones). |
| Conciliación en dataset funcional limpio | **Sin diferencias**. |
| Smoke test funcional | **41/41 comprobaciones verdes**. |
| Rollback de esquema en copia | **Verde** (18 → 14 → 18); no sustituye el backup. |
| Permisos viejos → nuevos | **8 → 8 equivalentes** por rol y acción. |

**Conclusión:** la iniciativa está lista para revisión y aprobación de
despliegue. No se agregó funcionalidad nueva en la Fase 6.

---

## 2. Validación de código

### 2.1 Backend

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release
```

Resultado:

- Compilación correcta, 0 advertencias, 0 errores.
- `Pruebas totales: 288`, `Correcto: 288`.
- Incluye pruebas de modelo, servicio, endpoint, autorización, dashboard,
  migraciones/backfill y concurrencia SQL.

### 2.2 Portal

```powershell
Set-Location C:\ProyectoCafe\Portal
npm ci
npm run lint
npm run type-check
npm test
npm run build
```

Resultado:

- `npm ci`: 500 paquetes instalados.
- `next lint`: sin advertencias ni errores.
- `tsc --noEmit`: sin errores.
- `npm test`: `# tests 219`, `# pass 219`, `# fail 0`.
- `next build`: compilación y generación de rutas correctas, incluidas
  `/compras/cafe`, `/inventario/CafeTostado`, `/dashboard` y `/dashboard/ventas`.

> `npm ci` reportó 19 vulnerabilidades del árbol de dependencias
> (1 baja, 9 moderadas, 7 altas, 2 críticas) heredadas de la base actual. No se
> ejecutó `npm audit fix` porque cambia dependencias fuera del alcance de esta
> fase.

---

## 3. Migración e idempotencia

### 3.1 Script generado

```powershell
Set-Location C:\ProyectoCafe\server\api
dotnet ef migrations script --idempotent `
  --project ProyectoCafe.Infrastructure `
  --startup-project ProyectoCafe.API `
  --output ..\..\tools\sqlserver-migrate-current.sql
```

El script incluye las 4 migraciones de la iniciativa:

1. `20261201032002_UnificarCatalogoProcesosYVariedades`.
2. `20261201035835_AgregarInventarioMateriaPrimaYSecadoPorEtapas`.
3. `20261201044809_AgregarTrazabilidadConsumoLote`.
4. `20261201052751_AgregarOrigenMovimientoYRegularizacion`.

### 3.2 Copias usadas

| Base | Origen | Estado inicial | Uso |
| --- | --- | --- | --- |
| `ProyectoCafe.Fase6.Dev` | Copia restaurada de `ProyectoCafe.Dev` | Historial detenido en `20261101021158…` (12 migraciones) | Migración hacia adelante y repetición. |
| `ProyectoCafe.Fase6.Integracion` | Copia restaurada de `ProyectoCafe_IntegrationTests` | 18 migraciones y datos de pruebas | Idempotencia sobre datos y conciliación. |
| `ProyectoCafe.Fase6.Smoke` | Base nueva creada con el script | 18 migraciones, sin datos | Smoke funcional y conciliación limpia. |
| `ProyectoCafe.Fase6.Rollback` | Copia restaurada de `ProyectoCafe_IntegrationTests` | 18 migraciones | Ensayo de `Down` y reaplicación. |
| `ProyectoCafe.Fase6.Permisos` | Copia restaurada de `ProyectoCafe_IntegrationTests` | 18 migraciones | Comparación de permisos antes/después. |

Los respaldos usados para restaurar las copias quedaron en
`server/api/.artifacts/db-backups/` (ignorado por git). No contienen secretos del
repositorio.

### 3.3 Aplicación del script

```powershell
$env:Database__ConnectionString = "Server=localhost;Database=<copia>;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
pwsh -File .\scripts\db-migrate.ps1
```

| Base | Primera ejecución | Segunda ejecución | Resultado |
| --- | --- | --- | --- |
| `ProyectoCafe.Fase6.Dev` | Exit 0, 12 → 18 migraciones | Exit 0, sin cambios | Idempotente. |
| `ProyectoCafe.Fase6.Integracion` | Exit 0, sin cambios | Exit 0, sin cambios | Idempotente sobre datos. |

En `Fase6.Integracion` se compararon hashes y conteos antes y después de una
ejecución adicional:

| Métrica | Antes | Después |
| --- | --- | --- |
| Objetos | 166 | 166 |
| Columnas | 255 | 255 |
| Índices | 89 | 89 |
| FKs | 36 | 36 |
| Checks | 32 | 32 |
| Migraciones | 18 | 18 |
| Filas totales | 19.351 | 19.351 |

**Resultado:** sin cambios en esquema ni en datos.

---

## 4. Conciliación

El script de consultas está versionado en
[`CONCILIACION-TRAZABILIDAD.sql`](CONCILIACION-TRAZABILIDAD.sql).

### 4.1 Dataset funcional limpio (`ProyectoCafe.Fase6.Smoke`)

| Verificación | Resultado |
| --- | --- |
| Compras sin fila de inventario | 0 |
| Inventario huérfano | 0 |
| Saldo distinto del ledger | 0 |
| Consumido distinto del ledger | 0 |
| Lotes con consumo y `PesoMateriaPrimaKg` distinto | 0 de 4 |
| Saldos negativos | 0 |
| Etapas de secado sin movimiento o con peso distinto | 0 de 2 |
| Compras con `Σ PesoEntradaKg > PesoInicialKg` | 0 |
| Tipos legacy sin equivalente | 0 |
| Lotes con `TipoCompraCafeId` inexistente | 0 |
| Permisos viejos (`Inventario.Variedades`/`TiposProceso`) | 0 |
| Lotes con consumo y `PesoMateriaPrimaKg` nulo | 0 |
| Movimientos con `OrigenMovimiento` inválido | 0 |
| `PesoProducidoKg` distinto de la producción inicial | 0 de 4 |
| Compras con `TotalPagar ≠ ValorBase + ValorIncentivos` | 0 |

### 4.2 Copia con datos de integración (`ProyectoCafe.Fase6.Integracion`)

| Verificación | Resultado |
| --- | --- |
| Compras sin inventario / inventario huérfano | 0 / 0 |
| Saldos y consumidos contra ledger | 0 diferencias |
| Lotes con consumo vs `PesoMateriaPrimaKg` | 0 de 118 |
| Saldos negativos | 0 |
| Etapas de secado vs `EntradaSecado` | 0 de 11 |
| Secado por encima del peso inicial | 0 |
| Tipos legacy sin equivalente | 0 |
| Lotes con tipo inexistente | 0 |
| Permisos viejos | 0 |
| Lotes sin trazabilidad con consumos | 0 |
| Origen de movimiento inválido | 0 |
| `PesoProducidoKg` vs producción inicial | **48 de 745** (ver nota) |

**Nota sobre las 48 diferencias:** pertenecen a lotes sintéticos creados por
fixtures de prueba (`RB1-*`, `RB2-*`, `CC1-*`, `CC2-*`, `SQL-*`) que insertan
movimientos de producción sin pasar por `LoteCafeService`; por eso quedaron con
`PesoProducidoKg = 0`. No se reproducen en el dataset funcional limpio
(`Fase6.Smoke`: 0 diferencias) ni en lotes creados por la API. No se modificó la
base de integración porque es un artefacto de pruebas, no datos de negocio.

### 4.3 Permisos viejos vs nuevos

En una copia se retrocedió al esquema anterior, se leyeron las asignaciones
viejas, se reaplicó el script y se compararon las nuevas:

| Antes (`Inventario.*`) | Después (`Compras.*`) |
| --- | --- |
| 4 acciones de `Inventario.Variedades` | 4 acciones de `Compras.Variedades` |
| 4 acciones de `Inventario.TiposProceso` | 4 acciones de `Compras.Tipos` |

Comparación normalizada por rol y acción: **8 = 8, sin diferencias**. En el
dataset limpio los permisos viejos quedan en 0.

### 4.4 Lotes históricos

- `Fase6.Integracion`: 684 lotes sin `PesoMateriaPrimaKg`, todos bloqueados por
  la regla de trazabilidad; 118 lotes con consumo y peso de materia prima.
- Smoke test: un lote histórico insertado como fixture fue rechazado al vender,
  regularizado con saldo real y vendido después de la regularización.
- La regularización falla si no hay saldo; el lote permanece bloqueado.

---

## 5. Smoke test funcional

Se ejecutó contra una API local en `http://localhost:5099` con
`ASPNETCORE_ENVIRONMENT=Development`, base `ProyectoCafe.Fase6.Smoke` y el
usuario de desarrollo `admin@local`. El script de verificación es un artefacto
local en `server/api/.artifacts/smoke-fase6.ps1` (ignorado por git); no se
versiona porque crea datos de negocio.

| # | Escenario | Resultado |
| --- | --- | --- |
| 1 | Login y cookie CSRF | Verde |
| 2 | Crear compra sin secado y verificar saldo | Verde: saldo 100 kg, estado `SecadoCompletado`. |
| 3 | Crear compra con secado y dos etapas | Verde: saldo 0 inicial, 150 kg liberados, pendiente 0, 2 etapas. |
| 4 | Ajuste positivo y negativo | Verde: 100 + 5 − 2 = 103 kg. |
| 5 | Lote con consumo parcial | Verde: 40 kg de materia prima, 30 kg producidos, rendimiento 75 %, saldo 63 kg. |
| 6 | Lote combinando compras | Verde: mezcla de 2 variedades y 2 tipos, 50 kg de materia prima, 40 kg producidos, rendimiento 80 %. |
| 7 | Consumo excesivo | Verde: HTTP 400, mensaje de saldo, sin lote creado. |
| 8 | Venta de lote histórico | Verde: HTTP 400 con mensaje de trazabilidad. |
| 9 | Regularizar lote histórico | Verde: desbloqueado, 10 kg de materia prima, saldo 43 → 33. |
| 10 | Venta posterior a regularización | Verde: venta creada. |
| 11 | Eliminar lote elegible y verificar reversa | Verde: 5 kg devueltos, lote `Eliminado`, movimiento `ReversaConsumo` de 5 kg. |
| 12 | Dashboard de compras | Verde: 153 kg disponibles, 100 kg consumidos en el período, 0 kg pendientes de secado. |
| 13 | Dashboard de ventas | Verde: refleja la venta registrada. |
| 14 | Conciliación final del dataset | Verde: 0 diferencias de saldo/consumido contra el ledger. |

**Resultado: 41/41 comprobaciones verdes.**

---

## 6. Rollback ensayado

### 6.1 `Down` de esquema en copia

Sobre `ProyectoCafe.Fase6.Rollback` (copia de la base de integración):

```powershell
dotnet ef database update 20261130171630_RetirarCatalogoPreciosCompra `
  --project ProyectoCafe.Infrastructure `
  --startup-project ProyectoCafe.API `
  --connection "<cadena de la copia>"
```

Resultado:

- Revirtió las 4 migraciones: 18 → 14.
- Desapareció `Compras.InventarioCompraCafe`.
- `Inventario.VariedadesCafe` volvió al esquema `Inventario`.
- `Inventario.TiposProcesoCafe` se recreó.
- `LotesCafeTerminado.TipoCompraCafeId` desapareció.
- La tabla legacy dejó de existir.

Después se reaplicó el script dos veces: 14 → 18, `InventarioCompraCafe` con
140 filas de backfill y conciliación sin diferencias de saldo/ledger.

**Limitación comprobada:** al revertir se pierden los consumos, reversas,
ajustes, regularizaciones y el inventario de materia prima creados después de
la migración. Por eso el rollback de producción es **restaurar el backup**, no
ejecutar `Down`.

### 6.2 Restauración de backups

Se hicieron `BACKUP DATABASE ... WITH CHECKSUM` de las bases de trabajo y se
restauraron en bases nuevas (`Fase6.Dev`, `Fase6.Integracion`,
`Fase6.Rollback`, `Fase6.Permisos`) con `RESTORE DATABASE ... WITH MOVE`. Todas
quedaron `ONLINE`. El procedimiento de Azure SQL y SQL Server está en el runbook
de despliegue.

### 6.3 Hallazgo sobre la bandera de bloqueo

La bandera `Trazabilidad:BloquearLotesHistoricos` recomendada en el plan
original **no está implementada**. No se agregó en esta fase porque el alcance
prohíbe funcionalidad nueva y porque el bloqueo es parte de las reglas de
negocio de la Fase 4. El runbook documenta las alternativas: regularizar antes
de reabrir, posponer la release o implementar la bandera en una release
posterior.

---

## 7. Documentación actualizada

- `README.md`: alcance, inventario de materia prima, consumo desde lotes,
  históricos, eliminación con reversa y enlaces a los documentos de cierre.
- `server/api/README.md`: entidades, endpoints, reglas de consumo/mezcla/
  rendimiento, regularización, eliminación y permisos.
- `DOCS/MANUAL_USUARIO_SISTEMA.md`: secciones 2.2, 2.4, 4.8, 4.14, 4.15,
  Dashboard, alta de lote, ventas, permisos, límites y glosario.
- `DOCS/DESPLIEGUE-AZURE.md`: verificación manual del módulo Compras y enlace
  al runbook de despliegue/rollback.
- `DOCS/ENV.md`: ventana de mantenimiento, backup y ausencia de variables
  nuevas.
- `DOCS/PLAN-DESPLIEGUE-TRAZABILIDAD.md`: runbook de despliegue y rollback.
- `DOCS/CONCILIACION-TRAZABILIDAD.sql`: consultas de conciliación reutilizables.
- `DOCS/MIGRACION-*.md`: contexto de fase y enlaces al cierre.

---

## 8. Pendientes y riesgos residuales

| Tema | Estado | Recomendación |
| --- | --- | --- |
| 48 lotes sintéticos con `PesoProducidoKg = 0` en la base de integración | No bloqueante | Ajustar los fixtures de prueba en una tarea aparte; no afecta datos de negocio. |
| Bandera `Trazabilidad:BloquearLotesHistoricos` | No implementada | Regularizar antes de reabrir o implementarla post-release. |
| Vulnerabilidades de `npm` (19) | Heredadas | Planificar actualización de dependencias fuera de esta release. |
| Pruebas SQL en CI Linux | Riesgo preexistente | El job `backend` no provisiona SQL Server; las pruebas SQL requieren `localhost`. Añadir un servicio SQL Server al workflow o marcar las pruebas para ejecutarse solo con conexión disponible. En este entorno se ejecutaron contra SQL Server local. |
| Migración en producción | Pendiente de aprobación | Seguir el runbook, con backup verificado y ventana de mantenimiento. |

---

## 9. Reproducción

```powershell
# Backend
Set-Location C:\ProyectoCafe\server\api
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release

# Portal
Set-Location C:\ProyectoCafe\Portal
npm ci
npm run lint
npm run type-check
npm test
npm run build

# Script idempotente (contra una copia, nunca producción sin backup)
Set-Location C:\ProyectoCafe
$env:Database__ConnectionString = "<cadena de la copia>"
pwsh -File .\scripts\db-migrate.ps1
pwsh -File .\scripts\db-migrate.ps1

# Conciliación
sqlcmd -S <servidor> -d <copia> -i DOCS\CONCILIACION-TRAZABILIDAD.sql
```

**Fin del reporte de cierre.**
