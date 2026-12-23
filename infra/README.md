# Infraestructura Azure (Bicep) — topología actual Docker Hub / costo $0

Plantilla reproducible para ProyectoCafe en Azure Container Apps. Crea la base
de ejecución sin ACR ni Key Vault y **no crea Azure SQL**: la base `coffee.dev`
ya existe y su conectividad se configura aparte (firewall o private endpoint).

> **Advertencia histórica:** la versión anterior de esta plantilla creaba un
> Azure Container Registry, un Key Vault, identidades administradas y usaba
> `minReplicas=1`. Esa topología fue retirada del entorno productivo. No
> recrees ACR ni Key Vault en `rg-proyectocafe-prod` y no apliques plantillas
> antiguas: generarían costos no deseados. El detalle de la topología anterior
> se conserva como referencia histórica en
> [`../DOCS/DESPLIEGUE-AZURE.md`](../DOCS/DESPLIEGUE-AZURE.md).

## Recursos

| Recurso | Nombre por defecto | Notas |
| --- | --- | --- |
| Log Analytics | `log-proyectocafe-prod` | SKU `PerGB2018`, retención 30 días, cuota diaria `0.1 GB`. |
| Container Apps Environment | `cae-proyectocafe-prod` | Logs a Log Analytics, ingress público. |
| Container App API | `pc-api` | Ingress externo, target port `8080`, `minReplicas: 0`, `maxReplicas: 2`, CPU `0.5`, memoria `1Gi`, `ephemeralStorage: 2Gi`. |
| Container App Portal | `pc-portal` | Ingress externo, target port `3000`, `minReplicas: 0`, `maxReplicas: 3`, CPU `0.5`, memoria `1Gi`, `ephemeralStorage: 2Gi`. |
| Container App Web | `pc-web` | Ingress externo, target port `3000`, `minReplicas: 0`, `maxReplicas: 1` (MVP), CPU `0.5`, memoria `1Gi`, `ephemeralStorage: 2Gi`, startup TCP `3000` y liveness/readiness HTTP `GET /api/health` en `3000`. |

La plantilla **no** crea: Azure SQL (servidor/base), ACR, Key Vault, Storage,
redes/private endpoints, zonas DNS privadas, dominios personalizados ni
certificados. `pc-api` recibe una identidad administrada de sistema (para
Storage) mediante el parámetro `systemAssignedIdentity` del módulo de Container
App; `pc-portal` y `pc-web` quedan con `identity.type=None`. La asignación RBAC
de Storage se realiza con `scripts/setup-storage-web.ps1`, no en esta plantilla.

### Excepción autorizada de Storage (§3.3)

La **única excepción aprobada** a la política de costo $0 es la cuenta de Azure
Storage `storagecoffedev` (recreada en la Fase 2 fuera de esta plantilla con
`scripts/setup-storage-web.ps1`, idempotente). Debe cumplir estrictamente estos
límites:

- `StorageV2`, `Standard_LRS`, tier `Hot` por defecto (sin GRS/ZRS ni
  replicación de objetos), sin versionado, sin snapshots y sin soft delete salvo
  que se acote y presupueste su retención.
- Solo el contenedor `web-media` con lectura pública anónima y **sin listado**.
  Escritura únicamente desde `pc-api` con identidad administrada de sistema y rol
  `Storage Blob Data Contributor` acotado al contenedor; sin clave de cuenta, sin
  `storage-connection-string` y sin `AllowSharedKeyAccess`.
- Lifecycle para borrar huérfanos/variantes antiguas y limpieza al
  despublicar/eliminar productos o historias; descartar originales; máximo 8 MB
  por carga y hasta 4 tamaños × 2 formatos (WebP/AVIF) por imagen.
- Prohibidos: static website, CDN/Front Door, Defender for Storage (prueba que
  luego factura), diagnostic settings de Storage hacia Log Analytics, private
  endpoints/Private Link, Azure DNS nuevo y claves de larga duración.
- Alertas de capacidad, transacciones, egress y presupuesto. El egress gratuito
  es de ~100 GB/mes a nivel de suscripción; el exceso se cobra. El presupuesto
  mensual del resource group ya está configurado; las reglas de métricas de
  Storage y de Log Analytics quedan documentadas como pendientes de aprobación
  en [`DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`](../DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md)
  porque pueden generar cargos de Azure Monitor.
- Script: `scripts/setup-storage-web.ps1` (cuenta, contenedor `web-media`,
  lifecycle `tmp/` 1 día y `orphans/`/`obsolete/` 7 días, identidad de sistema
  de `pc-api` y rol acotado). `scripts/seed-web-demo.sql` carga contenido de
  prueba idempotente.

Ningún otro recurso de Storage, ACR, Key Vault, Application Insights, Front
Door/CDN, WAF, API Management, Redis, ACS Email/SMS, Logic Apps, Functions,
Container Apps Jobs, Private Endpoints ni Defender for Storage debe crearse sin
aprobación explícita.

Las imágenes se publican en Docker Hub público
(`frank12th/pc-api:<tag>`, `frank12th/pc-portal:<tag>` y
`frank12th/pc-web:<tag>`). Los puertos, probes TCP (`8080`/`3000`) de API y
Portal, los probes HTTP de `pc-web` (`/api/health`), variables y escala reflejan
la configuración desplegada actual. Los endpoints HTTP `GET /health` y
`GET /health/ready` siguen disponibles en la API. `pc-web` expone
`GET /api/health` (sin depender de `pc-api`) y nunca se agrega a
`Cors__AllowedOrigins` de `pc-api`: el navegador público usa su propio origen
(route handlers BFF de Next) y `pc-api` atiende las lecturas desde el servidor
de `pc-web`.

## Secretos

`pc-api` usa secretos propios de Container App, no Key Vault:

| Secreto de Container App | Parámetro Bicep `@secure()` | Variable de la API |
| --- | --- | --- |
| `db-connection-string` | `databaseConnectionString` | `Database__ConnectionString` (`secretRef`) |
| `jwt-signing-key` | `jwtSigningKey` | `Auth__Jwt__SigningKey` (`secretRef`) |

Los valores se pasan en tiempo de despliegue desde un archivo de parámetros
local no versionado o variables del entorno; nunca deben commitearse en el
repositorio ni imprimirse en logs. `main.parameters.example.json` deja esos dos
campos vacíos a propósito y Bicep exige `@secure()` con `@minLength(1)` para la
cadena SQL y `@minLength(32)` para el JWT.

> **Importante:** desplegar la plantilla **sobrescribe** los secretos actuales
> de `pc-api` con los valores de los parámetros. No ejecutes el despliegue con
> el archivo de ejemplo ni con valores vacíos/de prueba: fallará la validación
> o dejará la API sin conexión/autenticación. Usa un archivo local completo,
> revisa el `what-if` y obtén aprobación explícita antes de aplicar.

## Parámetros

Copia `main.parameters.example.json` a un archivo local no versionado (por
ejemplo `main.parameters.local.json`) y ajusta los valores. No hay secretos en
el repositorio.

| Parámetro | Por defecto | Uso |
| --- | --- | --- |
| `location` | resource group | Región de los recursos. El ejemplo usa `centralus`. |
| `namePrefix` | `pc` | Prefijo de nombres generados (máx. 6). |
| `logAnalyticsName` | `log-proyectocafe-prod` | Nombre del workspace. |
| `containerAppsEnvironmentName` | `cae-proyectocafe-prod` | Nombre del environment. |
| `apiAppName` / `portalAppName` / `webAppName` | `pc-api` / `pc-portal` / `pc-web` | Nombres de las Container Apps. |
| `dockerHubNamespace` | `frank12th` | Usuario/namespace de Docker Hub. |
| `apiImageName` / `portalImageName` / `webImageName` | `pc-api` / `pc-portal` / `pc-web` | Repositorios de imágenes en Docker Hub. |
| `imageTag` | **requerido** | Tag **inmutable** de despliegue; el ejemplo usa `e5acf6c` (imagen actual), pero debe actualizarse al commit desplegado. No usar `latest`; el workflow usa el SHA completo. |
| `apiImage` / `portalImage` / `webImage` | vacío | Override de imagen completa; vacío usa Docker Hub + namespace + repositorio + `imageTag`. |
| `portalPublicFqdn` | vacío | FQDN del Portal para CORS, **sin** `https://`. |
| `apiPublicFqdn` | vacío | FQDN de la API para las variables del Portal y de `pc-web`, **sin** `https://`. |
| `webPublicFqdn` | vacío | FQDN de `pc-web` para `PC_WEB_PUBLIC_ORIGIN`, **sin** `https://`. |
| `logAnalyticsSku` | `PerGB2018` | SKU del workspace. |
| `logAnalyticsRetentionInDays` | `30` | Entre 30 y 730 días. |
| `logAnalyticsDailyQuotaGb` | `"0.1"` | Cuota diaria de ingesta en GB (cadena decimal; `0.1` = 100 MB/día). |
| `cookieSameSite` | `Lax` | `None` solo si Portal y API son sitios distintos. |
| `cookieDomain` | vacío | Dominio del atributo `Domain` de las cookies, sin esquema ni punto inicial. |
| `portalBrandName` | `ProyectoCafe` | Valor de `APP_NAME` en `pc-portal`. |
| `databaseConnectionString` | requerido (`@secure`) | Cadena de Azure SQL (`coffee.dev`). |
| `jwtSigningKey` | requerido (`@secure`, mín. 32) | Clave HS256 de la API. |
| `deployApps` | `true` | `false` crea solo la base (Log Analytics/environment) sin apps. |
| `storageAccountName` | `storagecoffedev` | Cuenta existente de la excepción aprobada; se inyecta en `Storage__AccountName` y `Storage__BlobServiceUri`. La plantilla no crea la cuenta. |
| `storageContainerName` | `web-media` | Contenedor público sin listado; se inyecta en `Storage__ContainerName` y `Storage__PublicBaseUrl`. |
| `storageEndpointSuffix` | `core.windows.net` | Sufijo DNS del endpoint de Blob Storage para construir las variables `Storage__*`. |

Si `portalPublicFqdn`, `apiPublicFqdn` y `webPublicFqdn` se omiten, la plantilla
calcula `<nombre-app>.<defaultDomain>` del environment. Para el entorno actual el
ejemplo incluye los FQDN `*.orangemushroom-7496c01d.centralus.azurecontainerapps.io`
y `cookieDomain=orangemushroom-7496c01d.centralus.azurecontainerapps.io`, que
comparten `pc_at`/`pc_csrf` entre Portal y API. El dominio de `pc-web` no debe
compartir cookies de administración: su navegador solo habla con su propio
origen y no recibe `Cors__AllowedOrigins` de `pc-api`. En otro entorno,
sustituye los FQDN por los correspondientes; si la cookie queda host-only, el
middleware del Portal no recibe `pc_at` y redirige a `/login`.

`pc-web` recibe en runtime `PC_WEB_API_URL` (URL de `pc-api` usada solo por
servidor/BFF), `PC_WEB_PUBLIC_ORIGIN` (origen público para SEO/Open Graph) y
`APP_NAME` (`Grieta Café`). No se usan variables `NEXT_PUBLIC_*` para valores por
entorno: la misma imagen sirve en local, QA y producción.

## Construir imágenes y desplegar

El flujo normal lo hace `.github/workflows/ci.yml` en Docker Hub. Para una
publicación manual desde la raíz del repo:

```powershell
$Tag = (git rev-parse HEAD) # SHA completo inmutable; no usar latest
docker build -t "frank12th/pc-api:$Tag" -f server/api/Dockerfile server/api
docker build -t "frank12th/pc-portal:$Tag" -f Portal/Dockerfile Portal
docker build -t "frank12th/pc-web:$Tag" -f Web/Dockerfile Web
docker push "frank12th/pc-api:$Tag"
docker push "frank12th/pc-portal:$Tag"
docker push "frank12th/pc-web:$Tag"
```

El workflow de CI/CD publica también `:latest` solo como referencia, pero
despliega exclusivamente el tag inmutable `IMAGE_TAG=${GITHUB_SHA}` (SHA
completo) y nunca usa `latest` en `az containerapp update`.

Después actualiza las apps (o ejecuta el job de CI/CD):

```powershell
$Rg = 'rg-proyectocafe-prod'
az containerapp update -n pc-api -g $Rg --image "index.docker.io/frank12th/pc-api:$Tag"
az containerapp update -n pc-portal -g $Rg --image "index.docker.io/frank12th/pc-portal:$Tag"
az containerapp update -n pc-web -g $Rg --image "index.docker.io/frank12th/pc-web:$Tag"
```

Antes de un `what-if` o despliegue con la plantilla, valida localmente sin
llamar a Azure:

```powershell
az bicep build --file infra/main.bicep --stdout > $null
```

Despliegue supervisado (requiere parámetros locales con secretos; no ejecutar
sin aprobación):

```powershell
az deployment group what-if `
  --resource-group $Rg `
  --template-file infra/main.bicep `
  --parameters @infra/main.parameters.local.json
```

Notas:
- La plantilla es incremental y no crea Azure SQL ni recursos de red. El
  servidor `databasesqlcoffee` requiere conectividad desde Container Apps
  (regla `AllowAllWindowsAzureIps` o private endpoint) y la base debe tener el
  esquema al día (`scripts/db-migrate.ps1` / workflow de CI).
- La plantilla declara la identidad de sistema de `pc-api`, pero no asigna roles
  de Azure. Para ejecutar `scripts/setup-storage-web.ps1` y crear la asignación
  `Storage Blob Data Contributor` acotada a `web-media` se requiere
  `Microsoft.Authorization/roleAssignments/write` (Owner o User Access
  Administrator) además de `Microsoft.Storage/storageAccounts/write` y
  `Microsoft.App/containerApps/write`. No hay roles `AcrPull`/Key Vault Secrets
  User ni identidades adicionales.
- El despliegue del workflow necesita permisos para actualizar Container Apps,
  listar secretos de `pc-api` y aplicar migraciones SQL; si faltan permisos en
  el service principal, documéntalos y asígnalos con mínimo privilegio fuera de
  esta plantilla. No se amplían roles automáticamente.

## CI/CD: seguridad, permisos pendientes y recomendaciones

El workflow `.github/workflows/ci.yml` ya usa Docker Hub (sin ACR/Key Vault),
construye con el SHA completo del commit como tag inmutable, lee la cadena SQL
del secreto `db-connection-string` de `pc-api`, la enmascara antes de escribirla
en `GITHUB_OUTPUT` y limita `DOCKERHUB_TOKEN` únicamente al paso de login.

Incluye un job `web` obligatorio (`lint`, `type-check`, `test` y `build` en
`Web/`) agregado a `ci-success`, y en `deploy` construye/publica
`frank12th/pc-web:${GITHUB_SHA}` y `:latest`, guarda la imagen previa de
`pc-web`, actualiza `pc-web` después de `pc-api`/`pc-portal` y verifica
`/api/health`. Si `pc-web` no existe todavía, el job la crea con
`az containerapp create` usando el mismo entorno, ingress, escala
(`minReplicas=0`/`maxReplicas=1`), variables y probes definidos en
`infra/main.bicep`. Variables opcionales del environment `production`:
`WEB_APP_NAME` (por defecto `pc-web`), `WEB_IMAGE_NAME` (por defecto `pc-web`),
`WEB_CONTAINER_NAME` y `WEB_BASE_URL`.

Impacto de CI/CD fuera de Azure (no son cargos de Azure, pero deben considerarse):

- **Minutos de GitHub Actions:** el job `web` agrega instalación npm, lint,
  type-check, test y build en cada push/PR; el job `deploy` agrega un build y
  push de imagen `pc-web`. En repositorio público los minutos estándar son
  gratuitos; en repositorio privado consumen la cuota mensual y el exceso se
  factura. No se agrega ningún runner de pago.
- **Límites de Docker Hub:** cada `docker push`/`pull` de `pc-web`, `pc-api` y
  `pc-portal` consume cuota de Docker Hub (límites de pull anónimo y de cuentas
  gratuitas, sujetos a los términos vigentes de Docker). `minReplicas=0` reduce
  pulls al arrancar bajo demanda, y las etiquetas inmutables permiten volver a
  una imagen ya publicada. No crear un ACR ni otro registro/servicio de pago como
  respuesta a estos límites; si se agotan, optimizar builds con caché, reducir
  frecuencia de despliegues o evaluar un registro alternativo con aprobación
  explícita.
- **Almacenamiento de imágenes:** cada commit desplegado conserva sus tags
  `pc-web`, `pc-api` y `pc-portal`; conviene limpiar tags antiguos manualmente
  cuando excedan la retención deseada.

Antes del primer despliegue, verifica fuera del repositorio (sin cambios de
roles automáticos):

- **GitHub environment `production`:** variable `DOCKERHUB_USERNAME` y secreto
  `DOCKERHUB_TOKEN` con permiso de push; opcional `API_DB_SECRET_NAME`
  (por defecto `db-connection-string`).
- **Permiso de lectura de secretos:** el service principal OIDC necesita
  `Microsoft.App/containerApps/listSecrets/action` sobre `pc-api` (normalmente
  incluido en `Container Apps Contributor`; verificar en el tenant antes de
  ejecutar el job).
- **Migraciones SQL:** `azure/sql-action` intenta agregar/quitar la regla de
  firewall del runner; el service principal necesita permiso de
  `SQL Security Manager`/firewall sobre `databasesqlcoffee`, o bien el runner
  debe tener acceso de red previo y configurarse `SQL_SKIP_FIREWALL_CHECK=true`.
  La regla `AllowAllWindowsAzureIps` actual no garantiza por sí sola el acceso
  desde un runner de GitHub.
- **Supply chain:** las actions del workflow (`actions/checkout`,
  `actions/setup-dotnet`, `actions/cache`, `actions/upload-artifact`,
  `actions/setup-node`, `azure/login`, `azure/sql-action`) están referenciadas
  por tags mutables (`@v4`, `@v2`, `@v2.3`). Se recomienda fijarlas a SHA de
  commit completos y actualizarlas de forma controlada; verificar los SHA antes
  de cambiarlas.

## Salidas

- `logAnalyticsName`, `containerAppsEnvironmentName`, `containerAppsDefaultDomain`.
- `apiAppName`, `portalAppName`, `webAppName`.
- `apiFqdn`, `portalFqdn`, `webFqdn`, `apiIngressFqdn`, `portalIngressFqdn`, `webIngressFqdn`, `apiUrl`, `portalUrl`, `webUrl`.
- `apiImage`, `portalImage`, `webImage`.

## Verificación, costos y alertas

Antes de aplicar cambios, `az deployment group what-if` debe mostrar únicamente
`pc-web` y cambios de configuración, sin recursos de pago nuevos (ni ACR, Key
Vault, Storage, Application Insights, Front Door, etc.). Revisa también
`az resource list -g rg-proyectocafe-prod` y Cost Management en cada fase.

La política de costo $0 de `DOCS/PLAN-PC-WEB.md` §3.3 exige un presupuesto
mensual a nivel de suscripción/grupo de recursos con notificación por correo
(los presupuestos alertan, no bloquean el gasto) y alertas al 60 % y 80 % de la
cuota diaria de Log Analytics (`0.1 GB`). Los comandos exactos y el estado de
estas alertas están en
[`DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`](../DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md).

## Rollback

Guarda la imagen anterior con `az containerapp show --query properties.template.containers[0].image`
antes de actualizar y vuelve con `az containerapp update --image <imagen-anterior>`
(en `pc-web`, verifica después `GET /api/health`). Los tags inmutables de commits
anteriores (por ejemplo `v1` o `e5acf6c`) quedan en Docker Hub. No uses
`--mode Complete` sobre recursos con datos y no vuelvas a aplicar plantillas
históricas que creen ACR/Key Vault.
