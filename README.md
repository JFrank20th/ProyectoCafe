# ProyectoCafe

ProyectoCafe migra la funcionalidad de berry-free-react-admin-template a una arquitectura limpia alineada a Next-RPS.

- Backend: `ProyectoCafe/server/api` (.NET, capas Domain/Application/Infrastructure/API)
- Portal administrativo: `ProyectoCafe/Portal` (Next.js)
- Web pública: `ProyectoCafe/Web` (Next.js, `pc-web`, marca Grieta; Fase 1 del plan `DOCS/PLAN-PC-WEB.md`)

> Este repo está en construcción: migración por módulos, evitando copiar la estructura legacy.
>
> Alcance funcional actual: **Administración** (invitaciones, usuarios, roles
> predefinidos y personalizados, permisos individuales, revisión de accesos y
> auditoría), **Inventario** de café terminado con trazabilidad de materia prima,
> **Ventas**,
> **Compras de café** (materia prima, secado único editable e inventario por compra),
> **Costos y rentabilidad por lote** y **Dashboard** operativo. El Dashboard resume
> Ventas, Compras, Inventario y Clientes con datos reales de esos módulos. El módulo
> de Costos agrega el ledger económico por lote con materia prima automática,
> gastos adicionales, distribución por kg producido, comisión del vendedor, márgenes
> y simulador. No incluye Producción ni Contabilidad.

## Módulos y pantallas vigentes

| Módulo | Rutas del Portal | Estado |
| --- | --- | --- |
| Administración | `/administracion/usuarios`, `/administracion/usuarios/revision`, `/administracion/roles` | Implementado: invitaciones y activación con acceso, roles predefinidos protegidos y duplicado, matriz de permisos, ajustes individuales con revocación prevalente, revisión de accesos y auditoría |
| Inventario | `/inventario/CafeTostado` | Implementado |
| Ventas | `/dashboard/ventas` | Implementado |
| Compras | `/compras/cafe` | Implementado |
| Costos y rentabilidad | `/costos`, `/costos/lotes/[id]` | Implementado: Resumen con simulador integrado, Lotes y Configuración de vendedores y comisiones, hoja de costos con materia prima automática, gastos adicionales y distribución por kg producido |
| Dashboard | `/dashboard` | Implementado: resumen operativo de Ventas, Compras, Inventario y Clientes |

La **Administración** permite invitar usuarios con un enlace de un solo uso
(`/register?invitacion=<token>`), activar cuentas pendientes con sus roles y
ajustes en una sola operación, gestionar roles predefinidos protegidos (solo
lectura y duplicables), editar permisos en matriz y aplicar concesiones o
revocaciones individuales con revocación prevalente. La ruta
`/administracion/usuarios/revision` resume usuarios sin rol activo, roles sin
usuarios, permisos nuevos del catálogo y los últimos 25 cambios auditados. El
auto-registro público se mantiene y deja la cuenta pendiente de activación.

El **Dashboard** es la entrada autenticada del Portal. Muestra KPIs, alertas,
tendencias y tablas del período seleccionado (`7d`, `30d`, `90d` o `mes`) y
oculta las secciones para las que el usuario no tiene permiso. Las cifras se
calculan en la API a partir de Ventas, Compras e Inventario; el Portal solo las
formatea. No muestra producción agregada en kg, utilidad, margen, valor de
inventario ni stock mínimo porque el sistema no registra esas métricas; el
rendimiento se consulta por lote y los kg de materia prima se muestran como KPI
separado.

**Inventario**, **Ventas** y **Compras** no están retirados: tienen endpoints en
`ProyectoCafe.API/Endpoints`, migraciones en `ProyectoCafe.Infrastructure` y
pantallas en el Portal. El detalle funcional está en
[`DOCS/MANUAL_USUARIO_SISTEMA.md`](DOCS/MANUAL_USUARIO_SISTEMA.md).

## Identidad visual

La interfaz se presenta como **Grieta** — `Café · Encuentro · Origen`.
`ProyectoCafe` se conserva únicamente como nombre interno del repositorio y de
los identificadores técnicos (JWT, cookies, contenedores, rutas y variables de
entorno). El nombre visible se puede ajustar por entorno con `APP_NAME`.

- **Tokens de marca:** [`Portal/src/brand/tokens.ts`](Portal/src/brand/tokens.ts).
- **Guía de uso:** [`DOCS/MARCA/03-GUIA-USO-RECURSOS.md`](DOCS/MARCA/03-GUIA-USO-RECURSOS.md).
- **Guía visual del Portal:** [`DOCS/PORTAL_VISUAL_GUIDE.md`](DOCS/PORTAL_VISUAL_GUIDE.md).
- **QA visual, accesibilidad y cierre:** [`DOCS/MARCA/06-QA-CIERRE.md`](DOCS/MARCA/06-QA-CIERRE.md).
- **Capturas finales:** [`DOCS/MARCA/capturas/etapa-6/`](DOCS/MARCA/capturas/etapa-6/README.md) (claro/oscuro y 320/768/1440).

La identidad cubre login, registro, dashboard, administración, inventario, ventas
y compras. Los metadatos incluyen título, favicon, manifest y Open Graph; el
Portal no se indexa (`robots.txt` con `Disallow: /`).

En **Compras de café** el precio de la carga de 125 kg se captura al registrar
cada compra y queda guardado en ella; no existe un catálogo de precios de compra.
Cada tipo de compra configura su liquidación con un porcentaje sobre el precio de
la carga y la bandera de secado; el valor base es
`redondear2(pesoInicialKg / 125 × precioCarga × porcentaje / 100)`.

El incentivo es **opcional y único** por compra. Se captura manualmente en el
formulario con una de dos modalidades: **fijo por kg** (`valor × pesoInicialKg`)
o **porcentaje sobre el valor base** (`valorBase × valor / 100`, máximo 100 %).
No existe catálogo de incentivos ni endpoints `/incentivos`, y el permiso
`Compras.Incentivos` fue retirado. La tabla operativa
`Compras.ComprasCafeIncentivos` conserva como máximo una fila por compra, mientras
que `Compras.TiposCompraCafe` sigue siendo el único catálogo de tipo/proceso.

El catálogo **Tipos** de Compras es el único catálogo de proceso/tipo de compra
(con `RequiereSecado` y liquidación). El catálogo **Variedades** también se
administra en Compras y la tabla vive en el esquema `Compras`. Cada compra nueva
exige variedad y guarda sus snapshots; las compras históricas se muestran como
**No especificado**. Los lotes históricos conservan su proceso mediante el mapeo
a `TipoCompraCafe`. La tabla temporal `Compras.TiposProcesoCafeLegacy` se retiró
en la Fase 7, después de validar que todos sus tipos tenían equivalente en el
catálogo único; ver
[`DOCS/CIERRE-FASE-7-LIMPIEZA-LEGADO.md`](DOCS/CIERRE-FASE-7-LIMPIEZA-LEGADO.md).

Cada compra mantiene un inventario de materia prima en
`Compras.InventarioCompraCafe` y un ledger en
`Compras.MovimientosInventarioCompraCafe`. Las compras sin secado reciben su peso
inicial de inmediato; las que requieren secado mantienen un único registro con
`PesoFinalKg` editable y una marca `Completo` que libera el saldo y bloquea
cambios posteriores. Una compra se puede editar mientras no tenga un lote de
café tostado vigente (los lotes eliminados no bloquean) y se puede eliminar
físicamente en cascada si no tiene lote vigente ni costos históricos. Los
ajustes de materia prima se registran siempre como movimientos de ledger con
observación y permiso `Compras.Compras:Editar`, sin modificar el peso consumido.
La pestaña **Inventario** de `/compras/cafe` muestra kg comprados, secados,
consumidos, ajustados y disponibles, y el detalle permite consultar el secado,
movimientos, editar la compra, ajustar el inventario y eliminarla según su
elegibilidad.

El alta de un lote en **Inventario > Café Tostado** consume materia prima en la
misma transacción: descuenta el saldo de una o varias compras, registra
`ConsumoLote`, calcula mezcla y rendimiento y no crea el lote si falta saldo. Los
lotes históricos sin consumos quedan bloqueados para movimientos y ventas hasta
una regularización auditada. La eliminación de un lote elegible revierte sus
consumos con `ReversaConsumo` y devuelve el saldo a las compras. El Dashboard
resume kg de materia prima disponible, consumidos en el período y pendientes de
secado.

### Costos y rentabilidad por lote

El módulo **Costos** (`/costos` y `/costos/lotes/{id}`) es la capa económica sobre
la trazabilidad física. No reemplaza Compras, Inventario ni Ventas: se alimenta de
ellos y conserva snapshots para que un cambio posterior de costos no altere la
historia.

- **Navegación en tres secciones.** `/costos` agrupa **Resumen**, **Lotes** y
  **Configuración**; esta última contiene solo **Vendedores y comisiones** según
  permisos. La sección y la subsección activas viven en la URL (`seccion` y
  `config=comisiones`). El simulador está integrado en Resumen como sección
  desplegable y solo se carga al expandirla.
- **Materia prima automática.** Al crear o actualizar un lote, el backend consolida
  un único costo activo de materia prima a partir de los consumos de compras. El
  costo/kg usa `TotalPagar` de la compra y el peso final del secado cuando está
  completo; si no, el peso inicial. Cada consumo queda trazado en el detalle del
  costo. La materia prima automática no se edita ni se elimina: se corrige con un
  ajuste relacionado.
- **Gastos adicionales con concepto y valor total.** En la hoja de costos se
  registran gastos adicionales capturando solo el concepto (sugerido o texto libre)
  y el valor total del lote, por ejemplo Maquila, Transporte o Bolsas. Cualquier
  costo activo salvo la materia prima (gastos adicionales y ajustes) se puede editar
  o eliminar lógicamente antes o después de la primera venta. Tras la primera venta,
  los cambios generan ajustes de costo trazables por línea activa sin modificar los
  snapshots originales. Los ajustes no modifican la fila original y quedan trazados.
- **Distribución automática por kg producido.** El costo total de producción
  (materia prima, gastos adicionales y ajustes) se distribuye entre los SKU con
  producción en proporción a sus kg netos producidos. Si un lote no tiene kg netos,
  se usa un fallback por unidades. La producción neta usa ingresos iniciales y
  ajustes, no el stock actual; vender no cambia el costo unitario. El residual de
  redondeo se asigna al SKU de mayor monto para que la suma coincida con el total.
- **Hoja compacta.** La hoja prioriza costo total, costo/kg, utilidad neta y margen
  neto, y deja el resto de indicadores en desplegables. La tabla de costos muestra
  materia prima automática, gastos adicionales y ajustes con su monto vigente y
  detalle expandible; el resumen lista los mismos bloques. Los ajustes piden monto
  y motivo, con fecha, proveedor y referencia en opciones avanzadas.
- **Venta con costo y comisión congelados.** Cada línea de `Ventas.VentaDetalles`
  guarda `LoteCafeId`, costo unitario y total aplicados y utilidad. La venta admite
  un vendedor y crea como máximo una comisión (`VentaId` único), con reglas por
  porcentaje de venta, valor fijo por venta, valor fijo por unidad o porcentaje de
  utilidad. Cancelar o anular la venta revierte el stock y anula la comisión
  conservando monto y motivo. Las comisiones se agrupan en Pendientes/Pagadas/Todas
  y las reglas nuevas se crean en línea desde el diálogo de vendedor.
- **Rentabilidad y alertas.** El resumen muestra ingresos, costo vendido, comisión,
  utilidad bruta/neta, márgenes, inventario disponible y Pareto de costos. El
  simulador mueve precio, costo y volumen sin escribir datos. Las alertas cubren
  lotes sin gastos adicionales, ventas sin costo, margen bajo objetivo y comisiones
  pendientes.
- **Histórico protegido.** Los lotes y ventas anteriores a `FechaInicioCosteo` no se
  recalculan ni reciben materia prima automática. Los reportes los excluyen de
  márgenes y muestran la cobertura de líneas con costo.

Permisos: `Costos.Lotes` (Ver/Crear/Editar/Eliminar), `Costos.Rentabilidad:Ver`,
`Ventas.Vendedores` (Ver/Crear/Editar/Eliminar) y `Ventas.Comisiones`
(Ver/Editar/Anular). El catálogo de permisos suma 22 módulos y las pruebas de
autorización cubren los endpoints vigentes.

## Arquitectura del backend

El backend respeta una arquitectura por capas real:

- `Domain`: entidades y reglas de dominio, sin dependencias externas.
- `Application`: DTOs, casos de uso y puertos de persistencia/seguridad.
- `Infrastructure`: EF Core, migraciones y repositorios.
- `API`: Minimal APIs y detalles de transporte/seguridad perimetral.

Los endpoints no acceden directamente a `ProyectoCafeDbContext`: invocan los
servicios de Application, que a su vez usan las abstracciones implementadas por
Infrastructure. El detalle de reglas y estructura está en
[`server/api/README.md`](server/api/README.md).

## Arquitectura de despliegue

En Azure Container Apps hay tres aplicaciones (`pc-api`, `pc-portal` y
`pc-web`) y una base de datos existente (`coffee.dev`). El navegador del Portal
llama directamente a la API (CORS con credenciales limitado a `pc-portal`); el
Portal usa la misma URL para el navegador y una URL de servidor para middleware
y Server Components. El sitio público `pc-web` no emite CORS y nunca se agrega a
la allowlist global de `pc-api`: su navegador solo habla con su propio origen y
el servidor de Next (Server Components/ISR y route handlers BFF) consume
`PC_WEB_API_URL`. Las cookies `pc_at`/`pc_csrf` de administración no se
comparten con el dominio público.

El entorno productivo actual usa **imágenes públicas de Docker Hub** (sin ACR),
**secretos propios de Container Apps** (sin Key Vault), `minReplicas=0` y la
oferta gratuita de Azure SQL con auto-pausa. La política de costos Azure es
**$0 estricta** (`DOCS/PLAN-PC-WEB.md` §3.3); la única excepción aprobada es
`storagecoffedev` (se recrea en Fase 2 con los límites documentados). El runbook
y el estado concreto del entorno están en
[`DOCS/DESPLIEGUE-AZURE.md`](DOCS/DESPLIEGUE-AZURE.md), las variables en
[`DOCS/ENV.md`](DOCS/ENV.md) y el estado de presupuesto/alertas en
[`DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`](DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md).

```mermaid
flowchart LR
    B[Navegador público] -->|HTTPS 443| W[pc-web<br/>Next.js :3000]
    W -->|Server Components/BFF<br/>HTTPS 443| A[pc-api<br/>.NET :8080]
    B2[Administrador] -->|HTTPS 443| P[pc-portal<br/>Next.js :3000]
    P -->|HTTPS 443| A
    A -->|TDS 1433| S[(Azure SQL<br/>coffee.dev<br/>free + auto-pause)]
    A -->|logs| LA[Log Analytics<br/>tope 0.1 GB/día]
    DH[Docker Hub público<br/>frank12th/pc-api<br/>frank12th/pc-portal<br/>frank12th/pc-web] -->|pull| P
    DH -->|pull| A
    DH -->|pull| W
```

| Contenedor | Imagen actual | Puerto interno | Publicación local | Ingress ACA | Health checks |
| --- | --- | --- | --- | --- | --- |
| `pc-api` | Docker Hub público `frank12th/pc-api:<tag>` (`e5acf6c`) | `8080` | `localhost:5000` → `8080` (`API_PORT`) | Externo `443` → `8080` | HTTP `GET /health` y `GET /health/ready` disponibles; la revisión actual conserva probes TCP en `8080` |
| `pc-portal` | Docker Hub público `frank12th/pc-portal:<tag>` (`e5acf6c`) | `3000` | `localhost:3010` → `3000` (`PORTAL_PORT`) | Externo `443` → `3000` | TCP `3000` |
| `pc-web` | Docker Hub público `frank12th/pc-web:<sha>` (Fase 1; `minReplicas=0`, `maxReplicas=1`, `0.5 CPU/1Gi`) | `3000` | `localhost:3020` → `3000` (`WEB_PORT`) | Externo `443` → `3000` | Startup TCP `3000`; liveness/readiness HTTP `GET /api/health` |
| Azure SQL | `databasesqlcoffee` / `coffee.dev` (oferta gratuita) | `1433` | No aplica | No expuesto | Auto-pausa (verificar retardo real); la API lo valida en `/health/ready` |

El Portal **no** hace de proxy de la API: el navegador necesita alcanzar la API
pública para enviar la cookie de sesión y el token CSRF. `pc-api`, `pc-portal` y
`pc-web` usan ingress externo; los contenedores no publican puertos adicionales
fuera del ingress. La topología completa, las variables por app, la política de
costos, la verificación y el rollback están en
[`DOCS/DESPLIEGUE-AZURE.md`](DOCS/DESPLIEGUE-AZURE.md) y
[`DOCS/ENV.md`](DOCS/ENV.md). La arquitectura y decisiones de `pc-web` están en
[`DOCS/WEB/ADR-001-arquitectura-pc-web.md`](DOCS/WEB/ADR-001-arquitectura-pc-web.md).

# Configurar la clave de firma JWT (solo la primera vez; se guarda fuera del repo)
Set-Location -Path "c:\ProyectoCafe\server\api\ProyectoCafe.API"
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes); $rng.Dispose()
$key = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Auth:Jwt:SigningKey" $key
Remove-Variable rng, bytes, key

# Iniciar Back y front
Set-Location -Path "c:\ProyectoCafe\Portal"; npm run dev
Set-Location -Path "c:\ProyectoCafe\server\api\ProyectoCafe.API"; dotnet run

> Guía detallada de arranque local, credenciales de Development y solución de
> errores: [`DOCS/ARRANQUE-LOCAL.md`](DOCS/ARRANQUE-LOCAL.md).

# Base de datos (SQL Server / Azure SQL)

El esquema vigente se aplica con el script idempotente generado por EF Core
(`tools/sqlserver-migrate-current.sql`). El antiguo
`tools/sqlserver-create-current.sql` está **obsoleto**: no incluye Ventas ni los
catálogos de lote, se conserva solo como referencia histórica y ningún
procedimiento del repositorio lo ejecuta.

```powershell
# Cadena de conexión solo en el entorno; nunca en el repositorio.
$env:Database__ConnectionString = "Server=(localdb)\MSSQLLocalDB;Database=ProyectoCafe.Dev;Trusted_Connection=True;TrustServerCertificate=True"

# Aplica el esquema. Es idempotente: repetirlo no duplica tablas ni migraciones.
pwsh -File .\scripts\db-migrate.ps1 -CreateDatabaseIfMissing
```

Antes del primer despliegue manual, ejecuta `scripts/db-migrate.ps1` contra la
base existente (sin `-CreateDatabaseIfMissing`). En `Production` la API no
aplica migraciones; el workflow de despliegue aplica el mismo script idempotente
antes de actualizar `pc-api`. Procedimiento completo:
[`DOCS/ENV.md`](DOCS/ENV.md) y [`DOCS/DESPLIEGUE-AZURE.md`](DOCS/DESPLIEGUE-AZURE.md).

La iniciativa de trazabilidad se implementó completa (fases 1–5) y la Fase 6
dejó la validación integral. La iniciativa de costos y rentabilidad se cerró con
los Prompts 1–8 y su validación de cierre. Los documentos son:

- [`DOCS/CIERRE-COSTOS-RENTABILIDAD.md`](DOCS/CIERRE-COSTOS-RENTABILIDAD.md):
  resultados de build, pruebas, migración idempotente, conciliación, smoke y
  rollback de costos.
- [`DOCS/CONCILIACION-COSTOS.sql`](DOCS/CONCILIACION-COSTOS.sql): consultas de
  anomalías de ledger, materia prima consolidada, comisiones, ventas sin costo,
  asignaciones y backfill histórico.
- [`DOCS/MIGRACION-COSTOS-CONSOLIDACION.md`](DOCS/MIGRACION-COSTOS-CONSOLIDACION.md):
  migraciones de consolidación de materia prima y retiro del catálogo legado.
- [`DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md`](DOCS/COSTOS-RENTABILIDAD-PROPUESTA.md)
  y [`DOCS/PROMPTS-COSTOS-RENTABILIDAD-LOTES.md`](DOCS/PROMPTS-COSTOS-RENTABILIDAD-LOTES.md):
  diseño, reglas y plan de implementación por fases.
- [`DOCS/CIERRE-FASE-6-TRAZABILIDAD.md`](DOCS/CIERRE-FASE-6-TRAZABILIDAD.md):
  resultados de build, pruebas, migración, conciliación, smoke test y rollback de
  trazabilidad.
- [`DOCS/PLAN-DESPLIEGUE-TRAZABILIDAD.md`](DOCS/PLAN-DESPLIEGUE-TRAZABILIDAD.md):
  ventana de mantenimiento, backup, orden de despliegue y rollback.
- [`DOCS/CONCILIACION-TRAZABILIDAD.sql`](DOCS/CONCILIACION-TRAZABILIDAD.sql):
  consultas de conciliación de trazabilidad.
- [`DOCS/MIGRACION-UNIFICAR-CATALOGOS.md`](DOCS/MIGRACION-UNIFICAR-CATALOGOS.md)
  y [`DOCS/MIGRACION-INVENTARIO-MATERIA-PRIMA.md`](DOCS/MIGRACION-INVENTARIO-MATERIA-PRIMA.md):
  detalle de las migraciones de datos.

La migración de costos agrega el esquema `Costos`, las tablas de vendedores y
comisiones en `Ventas` y columnas nullable de snapshot en `VentaDetalles`. No
hace backfill: los datos anteriores a `FechaInicioCosteo` quedan como históricos
sin costeo. **El rollback real requiere restaurar un backup completo**; el `Down`
de EF solo se usa en copias de ensayo.

# Validación local

El build del Portal ya **no** ignora errores de TypeScript ni de ESLint. Para validar
todo antes de abrir un cambio:

```powershell
# Backend
Set-Location -Path "c:\ProyectoCafe\server\api"
dotnet build ProyectoCafe.sln --configuration Release -warnaserror
dotnet test ProyectoCafe.sln --configuration Release

# Portal administrativo
Set-Location -Path "c:\ProyectoCafe\Portal"
npm ci
npm run lint
npm run type-check
npm test
npm run build

# Web pública (pc-web)
Set-Location -Path "c:\ProyectoCafe\Web"
npm ci
npm run lint
npm run type-check
npm test
npm run test:e2e
npm run build
```

La cobertura de pruebas del flujo carrito → checkout → pedido → consulta
pública de `pc-web` está documentada en
[`DOCS/WEB/PRUEBAS-WEB.md`](DOCS/WEB/PRUEBAS-WEB.md).

# Las tres imágenes juntas (Docker Compose)

`compose.yaml` levanta `pc-api`, `pc-portal` y `pc-web` contra Azure SQL, con red
interna, healthchecks y variables tomadas de un `.env` local (gitignored):

```powershell
Copy-Item .env.example .env   # completa la cadena y la clave JWT
docker compose up --build
```

- Portal: <http://localhost:3010>
- Web pública: <http://localhost:3020> (`GET /api/health`)
- API: <http://localhost:5000/health>

El navegador usa `PROYECTOCAFE_API_URL` y el servidor del Portal usa
`PROYECTOCAFE_API_URL_INTERNAL` (`http://api:8080`). `pc-web` solo llama a la
API desde el servidor/BFF mediante `PC_WEB_API_URL` (`http://api:8080` en
Compose) y publica su origen con `PC_WEB_PUBLIC_ORIGIN`
(`http://localhost:3020`). Guía completa, firewall de Azure SQL y login:
[`DOCS/ARRANQUE-LOCAL.md`](DOCS/ARRANQUE-LOCAL.md#5-levantar-api-y-portal-juntos-con-docker-compose-azure-sql).

# Infraestructura Azure (estado actual y plantilla Bicep)

El entorno desplegado actualmente en `rg-proyectocafe-prod` / `cae-proyectocafe-prod`
no usa ACR ni Key Vault: las Container Apps `pc-api` y `pc-portal` consumen
imágenes públicas de Docker Hub (`frank12th/pc-api:e5acf6c` y
`frank12th/pc-portal:e5acf6c`), los secretos `db-connection-string` y
`jwt-signing-key` viven como secretos de Container Apps, `minReplicas=0` en las
apps, la base es `coffee.dev` (oferta gratuita con auto-pausa) y Log Analytics
tiene cuota diaria de `0.1 GB`. `pc-web` (`frank12th/pc-web:<sha>`) queda
definida en `infra/main.bicep` y en el pipeline con `minReplicas=0`,
`maxReplicas=1`, `0.5 CPU / 1Gi`, puerto `3000` y probes HTTP `/api/health` +
TCP `3000`, sin tocar `Cors__AllowedOrigins` de `pc-api`. `storagecoffedev` fue
eliminada y se recreará solo en Fase 2 como única excepción autorizada de costo
(ver [`infra/README.md`](infra/README.md#excepción-autorizada-de-storage-33)).
Presupuesto mensual y estado de alertas:
[`DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`](DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md).

El despliegue actual se hace construyendo y publicando imágenes en Docker Hub y
actualizando las apps con `az containerapp update --image`; el procedimiento
completo, el inventario de recursos, la verificación de `pc-web` y el rollback
están en
[`DOCS/DESPLIEGUE-AZURE.md`](DOCS/DESPLIEGUE-AZURE.md#despliegue-actual-con-docker-hub-entorno-0).

[`infra/`](infra/README.md) contiene la plantilla Bicep alineada con esta
topología: imágenes públicas de Docker Hub (`pc-api`, `pc-portal`, `pc-web`),
secretos propios de Container App (`databaseConnectionString` y `jwtSigningKey`
como parámetros `@secure()`), `minReplicas=0`, `pc-web` en `maxReplicas=1`, sin
ACR/Key Vault y Log Analytics con cuota diaria `0.1 GB`. No crea Azure SQL (la
base `coffee.dev` ya existe y su conectividad se configura aparte) ni Storage
(la única excepción aprobada, `storagecoffedev`, se crea fuera de la plantilla
en Fase 2 con los límites de §3.3). No versiones valores reales de secretos.

```powershell
# Compilación local del template (no despliega)
az bicep build --file infra/main.bicep --stdout > $null

# Para evaluar un despliegue, copia el ejemplo a un archivo local no versionado,
# completa databaseConnectionString y jwtSigningKey, y ejecuta what-if.
az deployment group what-if `
  --resource-group "<resource-group>" `
  --template-file infra/main.bicep `
  --parameters @infra/main.parameters.local.json
```

# Integración continua y despliegue

`.github/workflows/ci.yml` ejecuta las validaciones del backend, del Portal
(`frontend`) y de `Web/` (`web`: lint, type-check, test y build) en cada `push`
a `main`/`master`/`Development` y en cada `pull_request`. Cualquier fallo de
compilación, lint, TypeScript o pruebas marca el workflow como fallido (incluido
el job agregador `CI required`, que exige `backend`, `frontend` y `web`).

El job `deploy` se ejecuta después de `CI required` en `push` a `main`/`Development`
o manualmente con `deploy=true` desde esas ramas, usando el environment
`production` y OIDC para Azure. Construye y publica las imágenes en Docker Hub
con tag inmutable `:${GITHUB_SHA}` (SHA completo) y `:latest` solo como
referencia (`pc-api`, `pc-portal` y `pc-web`); guarda las imágenes previas, lee
la cadena SQL del secreto propio de Container App `db-connection-string` de
`pc-api` (enmascarada en logs), aplica las migraciones idempotentes con
`azure/sql-action`, actualiza `pc-api`, `pc-portal` y después `pc-web` a los tags
inmutables (si `pc-web` aún no existe, la crea con la misma configuración de
referencia de `pc-api`/`pc-portal`: entorno existente, ingress externo puerto
`3000`, `minReplicas=0`/`maxReplicas=1` y probes de `/api/health`) y verifica la
revisión Healthy (`/health`, `/login` y `/api/health`).
No crea ACR ni otros servicios de pago; el job `web` y la imagen adicional
incrementan minutos de GitHub Actions (posible costo en repo privado) y pulls de
Docker Hub.

Variables/secrets requeridos en el environment `production` (no versionados):
`DOCKERHUB_USERNAME` (variable), `DOCKERHUB_TOKEN` (secret con permiso de push,
limitado al paso de login) además de las variables Azure ya usadas. Para `pc-web`
son opcionales `WEB_APP_NAME`/`WEB_IMAGE_NAME` (por defecto `pc-web`),
`WEB_CONTAINER_NAME` y `WEB_BASE_URL`; el service principal necesita permiso para
actualizar la Container App `pc-web`. `API_DB_SECRET_NAME` es opcional y usa
`db-connection-string` por defecto. No se usa ACR ni Key Vault; el service
principal debe tener permisos para listar secretos de `pc-api` y aplicar
migraciones (ver
[`DOCS/DESPLIEGUE-AZURE.md`](DOCS/DESPLIEGUE-AZURE.md#flujo-de-cicd-actual-docker-hub)).

La verificación funcional completa (login, cookies, CSRF, administración, ventas,
inventario y portal) se hace con `scripts/smoke-azure.ps1`; los pasos, la
configuración de dominios y el rollback están en
[`DOCS/DESPLIEGUE-AZURE.md`](DOCS/DESPLIEGUE-AZURE.md).

Para bloquear la fusión de cambios, configura en GitHub la protección de la rama
principal y marca **`CI required`** como *required status check*.

