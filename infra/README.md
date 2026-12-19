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

La plantilla **no** crea: Azure SQL (servidor/base), ACR, Key Vault, Storage,
redes/private endpoints, zonas DNS privadas, dominios personalizados ni
certificados. Tampoco crea identidades administradas ni asignaciones de rol.

Las imágenes se publican en Docker Hub público
(`frank12th/pc-api:<tag>` y `frank12th/pc-portal:<tag>`). Los puertos, probes
TCP (`8080`/`3000`), variables y escala reflejan la configuración desplegada
actual. Los endpoints HTTP `GET /health` y `GET /health/ready` siguen
disponibles en la API.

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
| `apiAppName` / `portalAppName` | `pc-api` / `pc-portal` | Nombres de las Container Apps. |
| `dockerHubNamespace` | `frank12th` | Usuario/namespace de Docker Hub. |
| `apiImageName` / `portalImageName` | `pc-api` / `pc-portal` | Repositorios de imágenes en Docker Hub. |
| `imageTag` | **requerido** | Tag **inmutable** de despliegue; el ejemplo usa `e5acf6c` (imagen actual), pero debe actualizarse al commit desplegado. No usar `latest`; el workflow usa el SHA completo. |
| `apiImage` / `portalImage` | vacío | Override de imagen completa; vacío usa Docker Hub + namespace + repositorio + `imageTag`. |
| `portalPublicFqdn` | vacío | FQDN del Portal para CORS, **sin** `https://`. |
| `apiPublicFqdn` | vacío | FQDN de la API para las variables del Portal, **sin** `https://`. |
| `logAnalyticsSku` | `PerGB2018` | SKU del workspace. |
| `logAnalyticsRetentionInDays` | `30` | Entre 30 y 730 días. |
| `logAnalyticsDailyQuotaGb` | `"0.1"` | Cuota diaria de ingesta en GB (cadena decimal; `0.1` = 100 MB/día). |
| `cookieSameSite` | `Lax` | `None` solo si Portal y API son sitios distintos. |
| `cookieDomain` | vacío | Dominio del atributo `Domain` de las cookies, sin esquema ni punto inicial. |
| `portalBrandName` | `ProyectoCafe` | Valor de `APP_NAME` en `pc-portal`. |
| `databaseConnectionString` | requerido (`@secure`) | Cadena de Azure SQL (`coffee.dev`). |
| `jwtSigningKey` | requerido (`@secure`, mín. 32) | Clave HS256 de la API. |
| `deployApps` | `true` | `false` crea solo la base (Log Analytics/environment) sin apps. |

Si `portalPublicFqdn` y `apiPublicFqdn` se omiten, la plantilla calcula
`<nombre-app>.<defaultDomain>` del environment. Para el entorno actual el
ejemplo incluye los FQDN `*.orangemushroom-7496c01d.centralus.azurecontainerapps.io`
y `cookieDomain=orangemushroom-7496c01d.centralus.azurecontainerapps.io`, que
comparten `pc_at`/`pc_csrf` entre Portal y API. En otro entorno, sustitúyelos
por los dominios correspondientes; si la cookie queda host-only, el middleware
del Portal no recibe `pc_at` y redirige a `/login`.

## Construir imágenes y desplegar

El flujo normal lo hace `.github/workflows/ci.yml` en Docker Hub. Para una
publicación manual desde la raíz del repo:

```powershell
$Tag = (git rev-parse HEAD) # SHA completo inmutable; no usar latest
docker build -t "frank12th/pc-api:$Tag" -f server/api/Dockerfile server/api
docker build -t "frank12th/pc-portal:$Tag" -f Portal/Dockerfile Portal
docker push "frank12th/pc-api:$Tag"
docker push "frank12th/pc-portal:$Tag"
```

El workflow de CI/CD publica también `:latest` solo como referencia, pero
despliega exclusivamente el tag inmutable `IMAGE_TAG=${GITHUB_SHA}` (SHA
completo) y nunca usa `latest` en `az containerapp update`.

Después actualiza las apps (o ejecuta el job de CI/CD):

```powershell
$Rg = 'rg-proyectocafe-prod'
az containerapp update -n pc-api -g $Rg --image "index.docker.io/frank12th/pc-api:$Tag"
az containerapp update -n pc-portal -g $Rg --image "index.docker.io/frank12th/pc-portal:$Tag"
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
- No se requieren roles `User Access Administrator` para asignar identidades:
  ya no hay identidades administradas ni asignaciones `AcrPull`/`Key Vault
  Secrets User`.
- El despliegue del workflow necesita permisos para actualizar Container Apps,
  listar secretos de `pc-api` y aplicar migraciones SQL; si faltan permisos en
  el service principal, documéntalos y asígnalos con mínimo privilegio fuera de
  esta plantilla. No se amplían roles automáticamente.

## CI/CD: seguridad, permisos pendientes y recomendaciones

El workflow `.github/workflows/ci.yml` ya usa Docker Hub (sin ACR/Key Vault),
construye con el SHA completo del commit como tag inmutable, lee la cadena SQL
del secreto `db-connection-string` de `pc-api`, la enmascara antes de escribirla
en `GITHUB_OUTPUT` y limita `DOCKERHUB_TOKEN` únicamente al paso de login.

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
- `apiAppName`, `portalAppName`.
- `apiFqdn`, `portalFqdn`, `apiIngressFqdn`, `portalIngressFqdn`, `apiUrl`, `portalUrl`.
- `apiImage`, `portalImage`.

## Rollback

Guarda la imagen anterior con `az containerapp show --query properties.template.containers[0].image`
antes de actualizar y vuelve con `az containerapp update --image <imagen-anterior>`.
Los tags inmutables de commits anteriores (por ejemplo `v1` o `e5acf6c`) quedan
en Docker Hub. No uses `--mode Complete` sobre recursos con datos y no vuelvas a
aplicar plantillas históricas que creen ACR/Key Vault.
