# Despliegue en Azure Container Apps

## Estado actual del entorno (costo $0, Docker Hub)

El entorno productivo actual está en la suscripción
`fe111718-3dfb-477b-a126-3f492091bf75`:

| Elemento | Estado actual |
| --- | --- |
| Resource groups | `rg-proyectocafe-prod` (apps, environment y logs) y `AzureSql` (SQL Server/base). |
| Container Apps | `pc-api` y `pc-portal` en `cae-proyectocafe-prod`, ingress externo, `minReplicas=0`, CPU `0.5` y memoria `1Gi`. `pc-web` queda definida en `infra/main.bicep` y en el pipeline (Fase 1) con `minReplicas=0`/`maxReplicas=1`; su despliegue efectivo requiere aplicar la plantilla y publicar la imagen. |
| Imágenes | Docker Hub **público**, sin ACR: `frank12th/pc-api:0b9b19fe08fb301e7a1a624385026e352389702b`, `frank12th/pc-portal:0b9b19fe08fb301e7a1a624385026e352389702b` y `frank12th/pc-web:0b9b19fe08fb301e7a1a624385026e352389702b` (tag inmutable = SHA desplegado por el run `51247694563` de `Development`, 23/12/2026; `:latest` solo referencia). |
| URLs | API: `https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io` · Portal: `https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io` · Web: `https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io`. |
| Secretos | Secretos propios de Container App en `pc-api`: `db-connection-string` y `jwt-signing-key` (no hay Key Vault). `pc-api` tiene identidad administrada de sistema con `Storage Blob Data Contributor` acotado al contenedor `web-media`; no usa clave de Storage ni `storage-connection-string`. |
| Storage | `storagecoffedev` (`StorageV2`, `Standard_LRS`, `Hot`, `AllowSharedKeyAccess=false`, sin versionado/soft delete/snapshots); contenedor `web-media` con `publicAccess=Blob` (sin listado); lifecycle `tmp/` 1 día, `orphans/` y `obsolete/` 7 días; sin Defender for Storage, diagnostic settings, static website, CDN/Front Door ni private endpoints. |
| Base de datos | Azure SQL `databasesqlcoffee` / `coffee.dev` (oferta gratuita con `useFreeLimit=true`, `AutoPause` y auto-pausa a los 60 s), firewall `AllowAllWindowsAzureIps` + reglas de IP de desarrollo. |
| Costos/limpieza | `storagecoffedev` recreada en Fase 2 como única excepción aprobada (`StorageV2`/`Standard_LRS`/`Hot`, contenedor `web-media` público sin listado, sin claves compartidas); `log-proyectocafe-prod` con cuota diaria `0.1 GB`; sin ACR, Key Vault ni Storage adicional. Historial de Cost Management muestra un cargo de ACR de $2.86 USD del 1–22/12/2026 correspondiente al ACR retirado antes de la Fase 2; no hay recursos de pago nuevos. |
| Estado validado | CORR-04 (23/12/2026): run `51247694563` (`Development` @ `0b9b19f…`) en `success`; revisiones activas `pc-api--0000009` (misma imagen tras retirar `Auth__Cookie__Domain`), `pc-portal--0000008` y `pc-web--0000003` Healthy tráfico `100`; health checks `200`; BFF same-origin operativo; CORS solo `pc-portal`; cookies host-only sin `Domain`. Pendiente prueba interactiva con credenciales reales y smoke E2E de contenido (CORR-05). |

> **Alcance de este documento:** las secciones iniciales describen el entorno
> actual, el despliegue manual con Docker Hub y el flujo CI/CD ya migrado a
> Docker Hub + secretos de Container App. El job `deploy` y `infra/main.bicep`
> ya no usan ACR ni Key Vault. Las secciones posteriores sobre la topología
> anterior (ACR, Key Vault, Bicep histórico) se conservan como documentación de
> referencia; no apliques esos pasos ni recrees esos recursos en el entorno $0.

## Configuración final (resumen del entorno actual)

| Elemento | Valor de referencia actual |
| --- | --- |
| Portal | `https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (Container App `pc-portal`, puerto `3000`). |
| API | `https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (Container App `pc-api`, puerto `8080`). |
| Certificados | Gestionados por Container Apps; en este entorno se usan los FQDN por defecto `*.orangemushroom-7496c01d.centralus.azurecontainerapps.io`. |
| CORS API | `Cors__AllowedOrigins__0=https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (origen exacto, sin barra final). `pc-web` nunca se agrega a esta allowlist. |
| Cookies | **Decisión CORR-02 (Vía A), activada en CORR-04:** `SameSite=Lax`, `Secure=true`, **sin `Auth__Cookie__Domain`** (host-only del host que responde, `pc-portal` mediante su BFF same-origin). La plantilla Bicep ya eliminó el parámetro `cookieDomain` y la variable de entorno. En producción el valor compartido `orangemushroom-7496c01d.centralus.azurecontainerapps.io` se retiró el 23/12/2026 con `az containerapp update --remove-env-vars Auth__Cookie__Domain` sin cambiar la imagen (`pc-api--0000009` Healthy, imagen `<SHA>`). |
| Secretos | Secretos de Container App `db-connection-string` y `jwt-signing-key` en `pc-api` (sin Key Vault). |
| Azure SQL | `databasesqlcoffee` / `coffee.dev`, oferta gratuita con auto-pausa; firewall `AllowAllWindowsAzureIps` más IPs de desarrollo. |
| Imágenes | `index.docker.io/frank12th/pc-api:0b9b19fe08fb301e7a1a624385026e352389702b`, `index.docker.io/frank12th/pc-portal:0b9b19fe08fb301e7a1a624385026e352389702b` y `index.docker.io/frank12th/pc-web:0b9b19fe08fb301e7a1a624385026e352389702b` (desplegadas por pipeline en CORR-04). |
| Web pública | `pc-web` (Container App en `cae-proyectocafe-prod`, puerto `3000`, `minReplicas=0`, `maxReplicas=1`, `0.5 CPU/1Gi`, `GET /api/health`). Sin secretos ni cookies admin; BFF del mismo origen. |
| Verificación | `pwsh -File scripts/smoke-azure.ps1 -ApiBaseUrl ... -PortalBaseUrl ... -ExpectedCookieSameSite Lax` (sin `-ExpectedCookieDomain`; comprobar en DevTools/`Set-Cookie` que **no** hay atributo `Domain` y que `pc-web` no recibe `pc_at`/`pc_csrf`). |

Los valores concretos de otro entorno se pasan por variables; no se versionan
secretos.

## CORR-02 — decisión Vía A: BFF same-origin en Portal + cookies host-only

**Decisión:** se elige la **Vía A** (sin costo ni dependencia de DNS externo).

- `Portal/src/app/api/backend/[...path]/route.ts` (+ `Portal/src/lib/server/backend-proxy.ts`)
  implementa un BFF same-origin con **allowlist explícita de rutas y métodos**
  (no es un proxy abierto), límites de tamaño (1 MiB JSON / 9 MiB subida de
  medios), límites de respuesta (16 MiB) y timeout (15 s / 30 s subida). Solo
  reenvía `Cookie`, `X-CSRF`, `Content-Type`, `Accept` y `X-Forwarded-For`
  saneado; **nunca** reenvía `Authorization` ni acepta orígenes externos, y
  **no** emite cabeceras CORS.
- `Portal/src/lib/api/client.ts` usa el prefijo relativo `/api/backend` para
  todas las llamadas del navegador (mantiene lectura de `pc_csrf`, envío de
  `X-CSRF`, `credentials: 'include'`, caché, manejo de errores y redirección
  401). El middleware del Portal excluye `/api/backend/*` de su guard de páginas;
  la API sigue siendo la autoridad de sesión/permisos/CSRF.
- El BFF reescribe cada `Set-Cookie` eliminando el atributo `Domain`, de modo que
  `pc_at` y `pc_csrf` quedan **host-only del host de `pc-portal`**.
- `auth__cookie__secure=true`, `auth__cookie__samesite=Lax` y
  `Cors__AllowedOrigins__0` solo con el origen exacto de `pc-portal` se
  conservan. `pc-web` nunca se agrega a CORS ni comparte host/dominio de cookie.
- `infra/main.bicep` y `infra/main.parameters.example.json` ya **no** definen
  `cookieDomain`/`Auth__Cookie__Domain`. `AuthOptionsValidator` y las pruebas de
  API siguen aceptando el caso vacío como cookie host-only.

**Activación en producción (ejecutada en CORR-04 el 23/12/2026):** desplegado
por pipeline el commit con el BFF (`0b9b19f…`, run `51247694563` `success`) y
verificado `pc-portal--0000008` Healthy, se ejecutó la actualización puntual
autorizada sin cambiar la imagen:

```powershell
$Rg = 'rg-proyectocafe-prod'
# 1) Verificar configuración actual sin escribir en Azure
az containerapp show -n pc-api -g $Rg `
  --query "properties.template.containers[0].env[?name=='Auth__Cookie__Domain' || starts_with(name,'Cors__AllowedOrigins') || starts_with(name,'Auth__Cookie')].{name:name,value:value}" -o table

# 2) Retirar solo la variable de dominio, sin cambiar la imagen del pipeline
az containerapp update -n pc-api -g $Rg --remove-env-vars Auth__Cookie__Domain

# 3) Confirmar nueva revisión Healthy con la misma imagen <SHA>
az containerapp revision list -n pc-api -g $Rg `
  --query "[?properties.active].{name:name,image:properties.template.containers[0].image,health:properties.healthState,traffic:properties.trafficWeight}" -o table
```

Resultado: `pc-api--0000009` Healthy, tráfico `100`, imagen
`index.docker.io/frank12th/pc-api:0b9b19fe08fb301e7a1a624385026e352389702b`;
`Auth__Cookie__Domain` ausente, `Auth__Cookie__Secure=true`,
`Auth__Cookie__SameSite=Lax`, `Cors__AllowedOrigins__0` solo `pc-portal`.
`Set-Cookie` de `pc_at`/`pc_csrf` sin `Domain` en API directa y en el BFF;
navegador perfil limpio sin cookies admin en `pc-web` (pendiente prueba
interactiva con credenciales reales). Rollback de configuración solo con
aprobación: volver a fijar `Auth__Cookie__Domain` únicamente si se restaura la
imagen anterior del Portal sin BFF; el orden recomendado es restaurar la imagen
anterior de `pc-portal` antes de tocar `pc-api`.

## Topología desplegada

```mermaid
flowchart LR
    B[Navegador público] -->|HTTPS 443| W[pc-web<br/>Next.js :3000]
    W -->|Server Components/BFF<br/>HTTPS 443| A[pc-api<br/>.NET :8080]
    B2[Administrador] -->|HTTPS 443| P[pc-portal<br/>Next.js :3000]
    B2 -.->|mismo origen /api/backend<br/>cookies host-only| P
    P -->|BFF same-origin<br/>HTTPS 443| A
    A -->|TDS 1433| S[(Azure SQL<br/>coffee.dev<br/>free + auto-pause)]
    A -->|logs| LA[Log Analytics<br/>tope 0.1 GB/día]
    DH[Docker Hub público<br/>frank12th/pc-api<br/>frank12th/pc-portal<br/>frank12th/pc-web] -->|pull| P
    DH -->|pull| A
    DH -->|pull| W
```

| Contenedor | Imagen actual | Puerto interno | Ingress ACA | Probes | Configuración |
| --- | --- | --- | --- | --- | --- |
| `pc-api` | Docker Hub `frank12th/pc-api:e5acf6c` | `8080` | Externo `443` → `8080` | TCP `8080` (revisión actual); HTTP `GET /health` y `GET /health/ready` disponibles | Secretos de Container App, CORS y cookies por variables de entorno. |
| `pc-portal` | Docker Hub `frank12th/pc-portal:e5acf6c` | `3000` | Externo `443` → `3000` | TCP `3000` | `PROYECTOCAFE_API_URL`, `PROYECTOCAFE_API_URL_INTERNAL`, `PROYECTOCAFE_AUTH_COOKIE_NAME` y `APP_NAME`. |
| `pc-web` | Docker Hub `frank12th/pc-web:<sha>` | `3000` | Externo `443` → `3000` | Startup TCP `3000`; liveness/readiness HTTP `GET /api/health` | `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN`, `APP_NAME`; sin secretos ni CORS. |
| Azure SQL | `databasesqlcoffee` / `coffee.dev` | `1433` | No expuesto | La API lo valida en readiness | Oferta gratuita con auto-pausa; no lo crea la plantilla. |

La API se publica con ingress externo para el BFF del Portal y para
`pc-web` (solo servidor), pero el navegador del Portal ya no la llama
directamente: consume `/api/backend/...` same-origin en `pc-portal`, que reenvía
`Cookie`/`X-CSRF` y elimina `Domain` de `Set-Cookie` (cookies host-only). La
allowlist CORS de `pc-api` se mantiene solo con `pc-portal` como defensa en
profundidad; `pc-web` nunca se agrega. No abras puertos del contenedor fuera del
ingress ni agregues CORS en el ingress de Container Apps. Las variables exactas
por app están en [`ENV.md`](ENV.md#variables-en-azure-container-apps-entorno-actual).

## Despliegue actual con Docker Hub (entorno $0)

### 1. Construir y publicar imágenes con tag inmutable

Desde la raíz del repo, usa el SHA completo del commit como tag (no uses
`latest` para desplegar). Ejemplo:

```powershell
$Tag = (git rev-parse HEAD)

docker build -t "frank12th/pc-api:$Tag" -f server/api/Dockerfile server/api
docker build -t "frank12th/pc-portal:$Tag" -f Portal/Dockerfile Portal
docker build -t "frank12th/pc-web:$Tag" -f Web/Dockerfile Web

docker push "frank12th/pc-api:$Tag"
docker push "frank12th/pc-portal:$Tag"
docker push "frank12th/pc-web:$Tag"
```

La imagen de la API debe corresponder al esquema de `coffee.dev`; una imagen
vieja contra una base migrada puede fallar con errores SQL como
`Invalid column name 'TipoProcesoCafeId'`. El tag `v1` anterior se conserva como
rollback.

### 2. Actualizar las Container Apps

```powershell
$Tag = (git rev-parse HEAD) # usar el SHA completo recién publicado
$Rg  = 'rg-proyectocafe-prod'

az containerapp update -n pc-api -g $Rg `
  --image "index.docker.io/frank12th/pc-api:$Tag" `
  --revision-suffix $Tag

az containerapp update -n pc-portal -g $Rg `
  --image "index.docker.io/frank12th/pc-portal:$Tag" `
  --revision-suffix $Tag

az containerapp update -n pc-web -g $Rg `
  --image "index.docker.io/frank12th/pc-web:$Tag" `
  --revision-suffix $Tag
```

`pc-web` se actualiza después de `pc-api`/`pc-portal`; si aún no existe la
Container App, el job `deploy` la crea automáticamente con la configuración de
`pc-web` (o puede crearse antes con `infra/main.bicep` revisando el `what-if`).
No agregues `pc-web` a `Cors__AllowedOrigins` de `pc-api`.

Verifica que cada revisión quede `Provisioned/Succeeded`, `Running`, `Healthy`
y con tráfico `100`:

```powershell
foreach ($app in 'pc-api','pc-portal','pc-web') {
  az containerapp revision list -n $app -g $Rg `
    --query "[?properties.active].{name:name, provision:properties.provisioningState, running:properties.runningState, health:properties.healthState, traffic:properties.trafficWeight, image:properties.template.containers[0].image}" `
    -o table
}
```

### 3. Verificar

```powershell
$ApiUrl    = 'https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io'
$PortalUrl = 'https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io'
$WebUrl    = 'https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io'

(Invoke-WebRequest "$ApiUrl/health" -UseBasicParsing).StatusCode
(Invoke-WebRequest "$ApiUrl/health/ready" -UseBasicParsing -TimeoutSec 120).StatusCode
(Invoke-WebRequest "$PortalUrl/login" -UseBasicParsing).StatusCode
(Invoke-WebRequest "$WebUrl/api/health" -UseBasicParsing -TimeoutSec 120).StatusCode
```

Para el smoke funcional completo, define las credenciales en variables de entorno
(sin imprimirlas ni pasarlas por la línea de comandos) y ejecuta
`scripts/smoke-azure.ps1` con `-ExpectedCookieSameSite Lax` **sin**
`-ExpectedCookieDomain` (las cookies son host-only; verifica además en
`Set-Cookie`/DevTools que no aparece `Domain`). Con `minReplicas=0` y la base en
auto-pausa, el primer acceso puede tardar >30 s: precalienta `/health/ready` o
usa un `-TimeoutSec` amplio (p. ej. `120`).

### Secretos y rotación en Container Apps

- `pc-api` usa los secretos de app `db-connection-string` (cadena a
  `databasesqlcoffee` / `coffee.dev`) y `jwt-signing-key` (HS256, mínimo 32
  bytes). Se referencian con `secretRef` en `Database__ConnectionString` y
  `Auth__Jwt__SigningKey`.
- Actualiza un secreto con `az containerapp secret set -n pc-api -g $Rg --secrets "nombre=valor"`
  sin imprimir el valor. Después del cambio, Azure avisa que la app debe
  reiniciarse: crea una revisión nueva con `az containerapp revision copy` (o
  reinicia la revisión) y verifica `/health/ready` = `200` y el smoke test.
- Rotar `jwt-signing-key` invalida todas las sesiones existentes.
- La cadena de conexión debe apuntar a `coffee.dev`; valida el dato sin imprimir
  la contraseña. El esquema actual corresponde a las migraciones hasta
  `20261202041126_AddVentasVendedoresComisionesYSnapshotCosto` (commit
  `e5acf6c`).

## Flujo de CI/CD actual (Docker Hub)

`.github/workflows/ci.yml` conserva los jobs `backend`, `frontend` y agrega el
job `web` (`lint`, `type-check`, `test` y `build` en `Web/`), todos requeridos por
`ci-success`. El job `deploy` se ejecuta después de `CI required`, en `push` a
`main`/`Development` o manualmente con `deploy=true` desde esas ramas, usando el
environment `production` y OIDC para Azure:

1. Valida las variables requeridas de Azure (`AZURE_CLIENT_ID`,
   `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP`),
   `DOCKERHUB_USERNAME`, y los nombres de apps `API_APP_NAME`/`PORTAL_APP_NAME`;
   el secreto `DOCKERHUB_TOKEN` se inyecta únicamente en el paso de login a
   Docker Hub. No requiere `ACR_NAME` ni `KEY_VAULT_NAME`.
2. Resuelve imágenes Docker Hub con tag inmutable de commit:
   `index.docker.io/${DOCKERHUB_USERNAME}/${API_IMAGE_NAME:-pc-api}:${GITHUB_SHA}`,
   el equivalente del Portal y el de `pc-web`
   (`${WEB_IMAGE_NAME:-pc-web}`, app `${WEB_APP_NAME:-pc-web}`). Publica también
   `:latest` solo como referencia; el despliegue usa siempre el SHA completo
   (`IMAGE_TAG`). Guarda las imágenes previas de las tres apps para el rollback
   (la de `pc-web` puede estar vacía en el primer despliegue).
3. Inicia sesión en Docker Hub con `docker login --password-stdin` (el token no
   se imprime) y construye/publica las tres imágenes para `linux/amd64` con
   `docker build`/`docker push` (`server/api`, `Portal` y `Web`).
4. Lee la cadena de Azure SQL desde el secreto propio de Container App
   `db-connection-string` de `pc-api` (`API_DB_SECRET_NAME` permite otro nombre),
   la enmascara con `::add-mask::` y `printf` antes de escribirla en
   `GITHUB_OUTPUT`, y la pasa a `azure/sql-action` para aplicar
   `tools/sqlserver-migrate-current.sql` antes de actualizar la API. No se usa
   Key Vault ni se imprime la cadena.
5. Actualiza `pc-api`, `pc-portal` y `pc-web` (en ese orden) con
   `az containerapp update --image` usando los tags inmutables; si `pc-web` aún
   no existe, la crea con `az containerapp create` usando el mismo Container
   Apps Environment de `pc-api`, ingress externo en el puerto `3000`,
   `minReplicas=0`/`maxReplicas=1`, `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN`,
   `APP_NAME` y los probes de `/api/health`. Espera revisión Healthy y ejecuta el
   smoke test con `scripts/aca-verify-revision.sh` (`/health`, `/login` y
   `/api/health`).
6. Publica el resumen con imágenes y comandos de rollback de las tres apps y
   ejecuta `docker logout` y `az logout`.

Impacto fuera de Azure: el job `web` y el build/push de `pc-web` incrementan
minutos de GitHub Actions (posible costo en repo privado) y pulls/push a Docker
Hub (límites de cuentas gratuitas/anónimas). No se crea ACR ni otro servicio de
pago; revisar
[`infra/README.md`](../infra/README.md#cicd-seguridad-permisos-pendientes-y-recomendaciones).

Variables opcionales del environment `production` para la web pública:
`WEB_APP_NAME` y `WEB_IMAGE_NAME` (por defecto `pc-web`),
`WEB_CONTAINER_NAME` y `WEB_BASE_URL` (si se omite, el smoke usa el FQDN del
ingress). El service principal OIDC necesita permiso para actualizar `pc-web`
(incluido en `Container Apps Contributor`).

**Pendientes de permisos/configuración (no se modifican desde el repo):**
configurar `DOCKERHUB_USERNAME` y `DOCKERHUB_TOKEN` en el environment
`production` de GitHub; verificar que el service principal OIDC tenga permiso
para leer secretos de Container App (`Microsoft.App/containerApps/listSecrets/action`,
habitualmente incluido en `Container Apps Contributor`), actualizar Container
Apps y aplicar migraciones SQL (`SQL Security Manager`/firewall o
`SQL_SKIP_FIREWALL_CHECK=true`). No amplíes roles automáticamente; si falta
alguno, documéntalo y asígnalo con el mínimo privilegio.

## Infraestructura como código actual

`infra/main.bicep` está alineado con la topología
actual y **no crea ACR, Key Vault ni Azure SQL**. Crea/actualiza el workspace de
Log Analytics (cuota diaria `0.1 GB` por defecto), el Container Apps Environment
y las apps `pc-api`/`pc-portal`/`pc-web` con:

- Imágenes públicas de Docker Hub con `imageTag` inmutable **obligatorio** (el
  ejemplo usa `e5acf6c` para la imagen actual; no usar `latest`).
- Secretos propios de Container App `db-connection-string` y
  `jwt-signing-key`, recibidos como parámetros `@secure()` con validación
  (`minLength` 1 y 32) `databaseConnectionString` y `jwtSigningKey` en tiempo de
  despliegue. Desplegar la plantilla sobrescribe los secretos con los valores
  entregados: no usar el ejemplo con campos vacíos ni valores de prueba.
- `minReplicas: 0`, API `maxReplicas: 2`, Portal `maxReplicas: 3`, `pc-web`
  `maxReplicas: 1` (MVP), CPU `0.5`, memoria `1Gi`, `ephemeralStorage: 2Gi`.
- Probes TCP en `8080`/`3000` alineados con las revisiones actuales y, en
  `pc-web`, startup TCP `3000` con liveness/readiness HTTP `GET /api/health`.
- Variables de `pc-web` `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN` y `APP_NAME`
  (`Grieta Café`), sin secretos y sin agregar su origen a CORS de `pc-api`.
- `pc-api` declara identidad administrada de sistema (`identity.type=SystemAssigned`)
  para Storage y variables `Storage__BlobServiceUri`, `Storage__AccountName`,
  `Storage__ContainerName` y `Storage__PublicBaseUrl`; `pc-portal` y `pc-web`
  mantienen `identity.type=None`. La asignación RBAC de Storage no está en la
  plantilla (requiere la cuenta creada y permisos de role assignment).
- Nombres `log-proyectocafe-prod` y `cae-proyectocafe-prod` por defecto en la
  plantilla y en el ejemplo.
- Sin identidades administradas adicionales ni asignaciones de rol ACR/Key Vault.

La única excepción autorizada de costo es `storagecoffedev` (Fase 2, creada y
controlada fuera de esta plantilla con `scripts/setup-storage-web.ps1`):
`StorageV2`/`Standard_LRS`/`Hot`, contenedor `web-media` de lectura pública sin
listado, escritura solo por identidad administrada de `pc-api` con
`Storage Blob Data Contributor` acotado al contenedor, lifecycle/limpieza de
huérfanos, límites de variantes y prohibición de static website, CDN/Front
Door, Defender for Storage, diagnostic settings, private endpoints y claves de
cuenta. Detalle en
[`infra/README.md`](../infra/README.md#excepción-autorizada-de-storage-33).

`infra/main.parameters.example.json` incluye los valores actuales del entorno
salvo los parámetros `@secure()`, que deben completarse en un archivo local no
versionado. Validación local sin desplegar:

```powershell
az bicep build --file infra/main.bicep --stdout > $null
```

## Web pública (`pc-web`)

### Imagen y variables

- Imagen: `index.docker.io/frank12th/pc-web:<sha>` en Docker Hub público (sin
  ACR), multi-etapa `node:22-slim`, salida `standalone`, usuario no root, puerto
  interno `3000`.
- Variables de runtime (misma imagen en local, QA y prod; no `NEXT_PUBLIC_*`):
  - `PC_WEB_API_URL=https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io`
  - `PC_WEB_PUBLIC_ORIGIN=https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io`
  - `APP_NAME=Grieta Café`
- Container App: `pc-web` en `cae-proyectocafe-prod`, ingress externo
  `443 → 3000`, `minReplicas=0`, `maxReplicas=1`, `0.5 CPU / 1Gi`. Probes:
  startup TCP `3000`, liveness/readiness HTTP `GET /api/health` en `3000`.

### BFF, CORS y aislamiento de sesión

- `pc-web` no emite cabeceras CORS y **nunca** se agrega a
  `Cors__AllowedOrigins` de `pc-api` (la allowlist global permanece solo con
  `pc-portal`).
- El navegador público solo habla con su propio origen: lecturas en Server
  Components/ISR y llamadas de cliente por route handlers BFF de Next que
  reenvían desde el servidor a `PC_WEB_API_URL`.
- El BFF no reenvía cookies de administración (`pc_at`/`pc_csrf`) ni la
  cabecera `Cookie` del navegador público. El dominio público no comparte
  cookies con el Portal/API; si se usa dominio propio, debe quedar aislado del
  dominio registrable de administración.
- Verificación rápida de aislamiento tras desplegar `pc-api`/`pc-web`: un
  preflight con `Origin: https://pc-web...` contra un endpoint administrativo de
  `pc-api` no debe devolver `Access-Control-Allow-Origin`; el HTML/JS de
  `pc-web` no debe exponer `PC_WEB_API_URL` ni cookies admin.

### Política de costos §3.3

- `minReplicas=0` obligatorio y `maxReplicas=1` en el MVP; prohibido plan
  dedicado/workload profiles. La concesión gratuita de Container Apps es
  compartida por suscripción (`180 000 vCPU-s`, `360 000 GiB-s`, 2 M
  solicitudes/mes); revisar Cost Management en cada fase.
- Log Analytics `log-proyectocafe-prod`: retención 30 días, cuota `0.1 GB/día`,
  sin Application Insights, diagnostic settings ni logs por request.
- Única excepción autorizada: `storagecoffedev` desde Fase 2 con
  `StorageV2`/`Standard_LRS`/`Hot`, sin versionado/snapshots/replicación,
  lifecycle/limpieza, identidad administrada y RBAC acotado a `web-media`, sin
  CDN/Front Door, Defender, diagnostic settings ni private endpoints.
- Presupuesto mensual del resource group y estado de alertas:
  [`DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`](WEB/ALERTAS-COSTOS-PENDIENTES.md).
- Costos no Azure: minutos de GitHub Actions (repo privado) y límites de pull de
  Docker Hub; no crear ACR como reacción.

### Verificación y rollback

```powershell
$Sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$Rg  = 'rg-proyectocafe-prod'
$WebUrl = 'https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io'

# Revisión Healthy y con tráfico
az containerapp revision list --subscription $Sub -n pc-web -g $Rg `
  --query "[?properties.active].{name:name,provision:properties.provisioningState,running:properties.runningState,health:properties.healthState,traffic:properties.trafficWeight,image:properties.template.containers[0].image}" -o table

# Health propio (no depende de pc-api)
(Invoke-WebRequest "$WebUrl/api/health" -UseBasicParsing -TimeoutSec 120).StatusCode

# Escala 0/1 y CORS de pc-api sin el origen de pc-web
az containerapp show --subscription $Sub -n pc-web -g $Rg `
  --query "{min:properties.template.scale.minReplicas,max:properties.template.scale.maxReplicas}" -o json
az containerapp show --subscription $Sub -n pc-api -g $Rg `
  --query "properties.template.containers[0].env[?starts_with(name,'Cors__AllowedOrigins')].value" -o tsv
```

### Backend Web, esquema `Web` y `storagecoffedev` (Fase 2)

1. **Storage e identidad (idempotente):**

   ```powershell
   pwsh -File scripts/setup-storage-web.ps1 `
     -SubscriptionId fe111718-3dfb-477b-a126-3f492091bf75 `
     -ResourceGroup rg-proyectocafe-prod
   ```

   Crea/actualiza `storagecoffedev` con la configuración mínima, el contenedor
   `web-media`, la política de lifecycle, la identidad de sistema de `pc-api` y
   el rol `Storage Blob Data Contributor` con alcance al contenedor. Requiere
   `Microsoft.Storage/storageAccounts/write`, `Microsoft.App/containerApps/write`
   y `Microsoft.Authorization/roleAssignments/write` (Owner o User Access
   Administrator) sobre el recurso group. Si el tenant no permite asignar el rol,
   el fallback SAS de contenedor con permisos mínimos y rotación requiere
   aprobación explícita; nunca usar la clave completa ni una connection string.

2. **Base de datos:** antes de desplegar una imagen de `pc-api` con la capa Web,
   aplicar `tools/sqlserver-migrate-current.sql` (idempotente; incluye
   `20261222202607_AddWebSchema`). Opcionalmente cargar contenido de prueba con
   `scripts/seed-web-demo.sql` (también idempotente). La oferta gratuita de
   Azure SQL (`coffee.dev`, `GP_S_Gen5_2` serverless, `useFreeLimit=true`,
   `freeLimitExhaustionBehavior=AutoPause`, `autoPauseDelay=60`, `32 GB`) se
   verificó en modo lectura; no crear servidores, bases ni copias adicionales.

3. **Configuración de `pc-api`:** aplicar `infra/main.bicep` (o actualizar las
   variables de entorno de la app) para que reciba `Storage__BlobServiceUri`,
   `Storage__AccountName`, `Storage__ContainerName`, `Storage__PublicBaseUrl` y
   conserve la identidad asignada. La escritura usa `DefaultAzureCredential` con
   la identidad administrada; no agregar secretos de Storage.

4. **Verificación de costos:** revisar `az resource list -g rg-proyectocafe-prod`
   (deben aparecer solo Log Analytics, environment, `pc-api`, `pc-portal` y
   `storagecoffedev`; `pc-web` cuando se despliegue) y Cost Management. El
   almacenamiento actual está en tier `Hot` y no deben existir Defender for
   Storage, diagnostic settings, static website, private endpoints ni alertas
   de Azure Monitor creadas sin aprobación; las reglas de alerta de capacidad,
   transacciones y egress están documentadas en
   [`DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`](WEB/ALERTAS-COSTOS-PENDIENTES.md).

5. **Medios y licencia:** el procesamiento usa Magick.NET (Apache-2.0) porque
   ImageSharp 3.2+/4.x exige una clave de licencia Six Labors no disponible; las
   variantes WebP/AVIF (480/960/1600/2400), JPEG OG 1200×630, blurhash y borrado
   de originales/obsoletos están cubiertos por pruebas. Antes de escalar a más
   réplicas, considerar que Output Caching y rate limiting son en memoria por
   réplica (sin Redis, según §3.3).

Rollback por imagen (guardar la anterior antes de actualizar):

```powershell
$WebPrevious = az containerapp show --subscription $Sub -n pc-web -g $Rg `
  --query "properties.template.containers[0].image" -o tsv
az containerapp update --subscription $Sub -n pc-web -g $Rg --image "<imagen-anterior-guardada>"
```

El resumen del job de deploy imprime la imagen previa de `pc-web`. Para el
primer despliegue no hay imagen anterior: el rollback es devolver la
configuración anterior de la plantilla o eliminar solo la Container App
`pc-web` si se requiere retirar la publicación. No uses `--mode Complete` ni
recrees ACR/Key Vault.

> Las secciones que siguen documentan la topología histórica con ACR y Key
> Vault. Se conservan como referencia para trazabilidad de la migración; no
> forman parte del flujo actual.

## Prerrequisitos y operación de la topología histórica (ACR y Key Vault)

Las secciones siguientes documentan la topología anterior (ACR, Key Vault,
GitHub Actions). Se conservan como referencia histórica para auditoría o para un
entorno nuevo que decida usar ACR/Key Vault; **no aplican al entorno $0 actual**.

### 1. Recursos existentes

Deben existir:

- Un resource group, por ejemplo `rg-proyectocafe-prod`.
- Azure SQL Database existente y su servidor.
- Un network path hacia Azure SQL (firewall o private endpoint). La plantilla de
  `infra/` no crea la base ni reglas de red de SQL.

La plantilla [`infra/`](../infra/README.md) crea, si no existen, ACR, Log
Analytics, el entorno de Azure Container Apps, Key Vault y las apps `pc-api` y
`pc-portal` con su configuración de ingress, probes, identidades y secretos
referenciados. Si prefieres recursos ya creados, conserva los mismos nombres y
ajusta los parámetros.

Configuración esperada en las apps:

- El Portal con ingress externo y target port `3000`.
- La API con target port `8080`. El navegador del Portal consume el BFF
  same-origin `/api/backend/...` de `pc-portal`; el servidor/BFF necesita una URL
  alcanzable a la API (`PROYECTOCAFE_API_URL_INTERNAL`/`PROYECTOCAFE_API_URL`).
  La allowlist CORS se conserva solo con el origen de `pc-portal`. Si usas
  ingress interno, el smoke test necesita un runner self-hosted con acceso a la
  red y `API_BASE_URL` configurada.
- Modo de revisiones con la última revisión recibiendo tráfico (comportamiento
  por defecto de Container Apps). El smoke test espera que la revisión nueva esté
  activa y con `trafficWeight > 0`; si fijas el tráfico a una revisión concreta,
  actualiza también el tráfico en el workflow.

Probes recomendados (ya documentados en [`ENV.md`](ENV.md)):

| App | Target port | Startup / Liveness | Readiness |
| --- | --- | --- | --- |
| `pc-api` | `8080` | HTTP `GET /health` | HTTP `GET /health/ready` |
| `pc-portal` | `3000` | TCP `3000` | TCP `3000` |

### 2. App registration y OIDC federado

Crea una app registration para GitHub Actions y su service principal. El subject
del credential federado debe ser el del **environment** `production`, porque el
job declara `environment: production`.

```powershell
$AppName = "github-proyectocafe-deploy"
$Repo = "<organizacion>/<repositorio>"   # por ejemplo JFrank20th/ProyectoCafe

$AppId = az ad app create --display-name $AppName --query appId -o tsv
az ad sp create --id $AppId | Out-Null
$SpObjectId = az ad sp show --id $AppId --query id -o tsv

@"
{
  "name": "github-environment-production",
  "issuer": "https://token.actions.githubusercontent.com",
  "subject": "repo:$Repo:environment:production",
  "description": "GitHub Actions environment production",
  "audiences": ["api://AzureADTokenExchange"]
}
"@ | Set-Content -Path "$env:TEMP\github-production-fic.json" -Encoding ascii

az ad app federated-credential create `
  --id $AppId `
  --parameters "$env:TEMP\github-production-fic.json"

Remove-Item "$env:TEMP\github-production-fic.json"
```

Guarda `$AppId`, el tenant y la suscripción para las variables del environment.
No guardes contraseñas: OIDC no las necesita.

Si en lugar de un environment usaras una rama, el subject sería
`repo:<org>/<repo>:ref:refs/heads/main`. No mezcles ambos: el job usa el
environment.

### 3. Permisos de base de datos

La cadena de conexión debe usar un login con permisos DDL sobre la base
(`db_owner` o `db_ddladmin`) para aplicar las migraciones. Si usa autenticación
SQL, crea un login dedicado y no reutilices credenciales de administrador. Formato
de referencia, sin valores reales:

```text
Server=tcp:<servidor>.database.windows.net,1433;Database=<base>;
User ID=<usuario>;Password=<password>;Encrypt=True;TrustServerCertificate=False;
```

Si usa Microsoft Entra ID (`Authentication=Active Directory Default`), crea el
usuario contenido para el service principal de despliegue y concédele el rol DDL:

```sql
CREATE USER [<nombre-del-service-principal>] FROM EXTERNAL PROVIDER;
ALTER ROLE db_ddladmin ADD MEMBER [<nombre-del-service-principal>];
```

### 4. Roles del service principal de despliegue

Asigna los roles con el mínimo alcance posible. Sustituye los placeholders.

```powershell
$Rg = "<resource-group>"
$Acr = "<acr-name>"
$Kv = "<key-vault-name>"
$SqlServer = "<sql-server-name>"
$SpObjectId = "<object-id-del-service-principal>"

$RgId = az group show --name $Rg --query id -o tsv
$AcrId = az acr show --name $Acr --resource-group $Rg --query id -o tsv
$KvId = az keyvault show --name $Kv --resource-group $Rg --query id -o tsv
$SqlId = az sql server show --name $SqlServer --resource-group $Rg --query id -o tsv

# Leer apps, ACR, Key Vault y SQL.
az role assignment create --assignee-object-id $SpObjectId --assignee-principal-type ServicePrincipal --role Reader --scope $RgId

# Actualizar pc-api y pc-portal.
az role assignment create --assignee-object-id $SpObjectId --assignee-principal-type ServicePrincipal --role "Container Apps Contributor" --scope $RgId

# az acr build (quick tasks) + push de imágenes.
az role assignment create --assignee-object-id $SpObjectId --assignee-principal-type ServicePrincipal --role AcrPush --scope $AcrId
az role assignment create --assignee-object-id $SpObjectId --assignee-principal-type ServicePrincipal --role "Container Registry Tasks Contributor" --scope $AcrId

# Leer el secreto de conexión de Azure SQL.
az role assignment create --assignee-object-id $SpObjectId --assignee-principal-type ServicePrincipal --role "Key Vault Secrets User" --scope $KvId

# Regla de firewall temporal que agrega y quita azure/sql-action.
az role assignment create --assignee-object-id $SpObjectId --assignee-principal-type ServicePrincipal --role "SQL Security Manager" --scope $SqlId
```

`AcrPush` por sí solo no permite `az acr build`; también hace falta
`Container Registry Tasks Contributor` (o un rol equivalente que incluya
`Microsoft.ContainerRegistry/registries/scheduleRun/action`). Los cambios de RBAC
pueden tardar unos minutos en propagarse.

Si el servidor SQL no admite reglas de firewall temporales (por ejemplo, acceso
privado), ejecuta el workflow en un runner self-hosted dentro de la VNet o
preconfigura el acceso de red. En ese caso define
`SQL_SKIP_FIREWALL_CHECK=true` en el environment tras validar la conectividad.

### 5. Managed identity de las Container Apps

La plantilla de [`infra/`](../infra/README.md) crea cada app con identidad
`SystemAssigned` y asigna `AcrPull` en el ACR a `pc-api` y `pc-portal`, y
`Key Vault Secrets User` solo a `pc-api`. Si las apps se crearon fuera de la
plantilla, replica la configuración:

```powershell
foreach ($App in @("pc-api", "pc-portal")) {
  az containerapp identity assign --name $App --resource-group $Rg --system-assigned | Out-Null
  $PrincipalId = az containerapp identity show --name $App --resource-group $Rg --query principalId -o tsv
  az role assignment create --assignee-object-id $PrincipalId --assignee-principal-type ServicePrincipal --role AcrPull --scope $AcrId
}
```

Limitación importante: con identidad `system-assigned`, el `principalId` no
existe hasta crear la app. Bicep asigna el rol en un recurso separado de la misma
plantilla y el nombre del role assignment se deriva del nombre de la app, no del
`principalId`. El RBAC puede tardar varios minutos en propagarse; la primera
revisión puede fallar al jalar la imagen o leer Key Vault. Vuelve a desplegar o
reinicia la revisión cuando el rol esté activo.

### 6. Secretos de runtime en Key Vault (topología histórica)

> En el entorno $0 actual **no hay Key Vault**; los secretos son secretos propios
> de Container App. Ver «Secretos y rotación en Container Apps» arriba.

El workflow solo lee el secreto de conexión para migrar. La API sigue leyendo sus
secretos en runtime mediante referencias de Key Vault. Nombres de ejemplo:

| Secreto de Key Vault | Uso |
| --- | --- |
| `DatabaseConnectionString` | Cadena de Azure SQL (migraciones y `Database__ConnectionString`). |
| `AuthJwtSigningKey` | Clave HS256 de la API (`Auth__Jwt__SigningKey`). |

La plantilla de `infra/` ya crea la Key Vault con RBAC y configura en `pc-api`
las referencias de Key Vault con la identidad del sistema; no crea los secretos.
El usuario o service principal que los carga necesita `Key Vault Secrets Officer`
sobre el vault. Ver el orden de despliegue en [`infra/README.md`](../infra/README.md).

Configura las referencias en la Container App (ejemplo; ajusta los nombres) si
la app se creó fuera de la plantilla:

```powershell
$KvUri = az keyvault show --name $Kv --resource-group $Rg --query properties.vaultUri -o tsv

az containerapp secret set --name pc-api --resource-group $Rg --secrets `
  "db-conn=keyvaultref:${KvUri}secrets/DatabaseConnectionString,identityref:system" `
  "jwt-key=keyvaultref:${KvUri}secrets/AuthJwtSigningKey,identityref:system"

az containerapp update --name pc-api --resource-group $Rg --set-env-vars `
  "Database__ConnectionString=secretref:db-conn" `
  "Auth__Jwt__SigningKey=secretref:jwt-key" `
  "Auth__Cookie__Secure=true" `
  "Auth__Cookie__SameSite=Lax" `
  "Cors__AllowedOrigins__0=https://<portal-fqdn>"
```

No definas `Auth__Cookie__Domain`: con el BFF same-origin del Portal (Vía A de
CORR-02), `pc_at`/`pc_csrf` deben ser host-only del host de `pc-portal`. Si
quedara un `Domain` heredado, retíralo con
`az containerapp update --name pc-api --resource-group $Rg --remove-env-vars Auth__Cookie__Domain`.
`Secure` debe ser `true` fuera de Development. Consulta la tabla de
[`ENV.md`](ENV.md) y la sección de cookies de este documento.

El Portal no necesita secretos, pero sí las URLs de runtime:

```powershell
az containerapp update --name pc-portal --resource-group $Rg --set-env-vars `
  "PROYECTOCAFE_API_URL=https://<api-fqdn>" `
  "PROYECTOCAFE_API_URL_INTERNAL=https://<api-fqdn>" `
  "PROYECTOCAFE_AUTH_COOKIE_NAME=pc_at" `
  "APP_NAME=Grieta" `
  "PORTAL_PUBLIC_ORIGIN=https://<portal-fqdn>"
```

`PROYECTOCAFE_API_URL_INTERNAL` (o `PROYECTOCAFE_API_URL` como fallback) la usa
solo el servidor/BFF del Portal. El navegador llama a `/api/backend/...` en su
propio origen y no consume directamente `PROYECTOCAFE_API_URL`.

No agregues estos valores como variables del workflow ni como secrets de GitHub.

### 7. Variables del environment `production`

En GitHub: **Settings → Environments → production → Environment variables**.
Crea el environment si no existe (puedes añadir reviewers como protección).

| Variable | Obligatoria | Ejemplo | Descripción |
| --- | --- | --- | --- |
| `AZURE_CLIENT_ID` | Sí | `00000000-0000-0000-0000-000000000000` | Client ID de la app registration. |
| `AZURE_TENANT_ID` | Sí | `00000000-0000-0000-0000-000000000000` | Tenant de Microsoft Entra ID. |
| `AZURE_SUBSCRIPTION_ID` | Sí | `00000000-0000-0000-0000-000000000000` | Suscripción destino. |
| `AZURE_RESOURCE_GROUP` | Sí | `rg-proyectocafe-prod` | Resource group de las apps. |
| `ACR_NAME` | Sí | `acrproyectocafe` | Nombre del registro (sin `.azurecr.io`). |
| `KEY_VAULT_NAME` | Sí | `kv-proyectocafe` | Key Vault con la cadena de SQL. |
| `SQL_CONNECTION_SECRET_NAME` | Sí | `DatabaseConnectionString` | Nombre del secreto de conexión. |
| `API_APP_NAME` | Sí | `pc-api` | Container App de la API. |
| `PORTAL_APP_NAME` | Sí | `pc-portal` | Container App del Portal. |
| `API_IMAGE_NAME` | No | `pc-api` | Repositorio de imagen; por defecto `pc-api`. |
| `PORTAL_IMAGE_NAME` | No | `pc-portal` | Repositorio de imagen; por defecto `pc-portal`. |
| `API_CONTAINER_NAME` | No | vacío | Solo si la app tiene varios contenedores. |
| `PORTAL_CONTAINER_NAME` | No | vacío | Solo si la app tiene varios contenedores. |
| `SQL_SKIP_FIREWALL_CHECK` | No | `false` | `true` solo si el runner ya tiene acceso de red a Azure SQL. |
| `API_BASE_URL` | No | `https://api.tudominio.com` | URL pública de la API para el smoke test y el resumen. |
| `PORTAL_BASE_URL` | No | `https://app.tudominio.com` | URL pública del Portal para el smoke test. |
| `COOKIE_DOMAIN` | No | vacío | Solo para el smoke test opcional de un despliegue heredado; en la arquitectura Vía A las cookies son host-only y debe omitirse. |
| `SMOKE_TEST_ENABLED` | No | `false` | Activa el paso opcional de smoke test con credenciales. |
| `SMOKE_EMAIL` | No | `smoke-admin@tudominio.com` | Usuario dedicado para el smoke test. La contraseña va en el secret `SMOKE_PASSWORD`. |

Si `API_BASE_URL` o `PORTAL_BASE_URL` no se definen, el workflow usa el FQDN del
ingress externo de la app. Con dominios personalizados, defínelas con
`https://` para que el CI valide el mismo origen que usa el navegador. Si el
ingress es interno, el smoke test falla con un mensaje explícito: configura una
URL alcanzable desde el runner o usa un runner self-hosted dentro de la red.

## Dominios personalizados y certificados gestionados

Estos pasos se ejecutan **después** de que `infra/` haya creado las apps y antes
de actualizar CORS y cookies. Usa los mismos nombres en todo el documento:

```powershell
$Rg           = "rg-proyectocafe-prod"
$Environment  = "pc-cae"
$ApiApp       = "pc-api"
$PortalApp    = "pc-portal"
$Kv           = "kv-proyectocafe"
$SqlServer    = "sql-proyectocafe"

$PortalDomain = "app.tudominio.com"
$ApiDomain    = "api.tudominio.com"
$CookieDomain = "tudominio.com"   # dominio registrable común, sin punto inicial
```

### 1. Agregar los hostnames y obtener los valores DNS

El ingress debe ser HTTP externo (la plantilla de `infra/` ya lo configura). El
certificado gestionado exige un CNAME **directo** al FQDN generado de la app; un
CNAME intermedio (proxy, Traffic Manager, Cloudflare naranja) impide la emisión y
la renovación.

```powershell
$Domains = @(
    @{ App = $PortalApp; Host = $PortalDomain },
    @{ App = $ApiApp;    Host = $ApiDomain }
)

$Dns = foreach ($item in $Domains) {
    $existing = az containerapp hostname list -n $item.App -g $Rg `
        --query "[?name=='$($item.Host)'].name" -o tsv

    if ([string]::IsNullOrWhiteSpace($existing)) {
        az containerapp hostname add `
            --name $item.App `
            --resource-group $Rg `
            --hostname $item.Host `
            --output none
    }

    [pscustomobject]@{
        App         = $item.App
        Host        = $item.Host
        CnameTarget = az containerapp show -n $item.App -g $Rg --query "properties.configuration.ingress.fqdn" -o tsv
        TxtName     = "asuid.$($item.Host)"
        TxtValue    = az containerapp show -n $item.App -g $Rg --query "properties.customDomainVerificationId" -o tsv
    }
}

$Dns | Format-Table -AutoSize
```

### 2. Crear los registros DNS

| Tipo | Nombre | Valor | TTL |
| --- | --- | --- | --- |
| `CNAME` | `app` | FQDN de `pc-portal` (`pc-portal.<defaultDomain>`) | 300 |
| `TXT` | `asuid.app` | `customDomainVerificationId` de `pc-portal` | 300 |
| `CNAME` | `api` | FQDN de `pc-api` (`pc-api.<defaultDomain>`) | 300 |
| `TXT` | `asuid.api` | `customDomainVerificationId` de `pc-api` | 300 |

Si el proveedor DNS usa nombres completos, el TXT es
`asuid.app.tudominio.com` y `asuid.api.tudominio.com`. En Cloudflare usa **DNS
only** (nube gris) al menos hasta que el certificado esté `Secured`.

Con Azure DNS (ajusta el resource group de la zona):

```powershell
$DnsRg = "<resource-group-de-la-zona-dns>"
$Zone  = "tudominio.com"

foreach ($row in $Dns) {
    $ShortName = $row.Host.Substring(0, $row.Host.IndexOf('.'))
    az network dns record-set cname set-record `
        -g $DnsRg -z $Zone -n $ShortName -c $row.CnameTarget --ttl 300
    az network dns record-set txt add-record `
        -g $DnsRg -z $Zone -n "asuid.$ShortName" -v $row.TxtValue --ttl 300
}
```

Verifica la propagación antes de enlazar (puede tardar de minutos a una hora):

```powershell
Resolve-DnsName $PortalDomain -Type CNAME
Resolve-DnsName "asuid.$PortalDomain" -Type TXT
Resolve-DnsName $ApiDomain -Type CNAME
Resolve-DnsName "asuid.$ApiDomain" -Type TXT
```

### 3. Enlazar el certificado gestionado

```powershell
foreach ($row in $Dns) {
    az containerapp hostname bind `
        --name $row.App `
        --resource-group $Rg `
        --hostname $row.Host `
        --environment $Environment `
        --validation-method CNAME
}
```

La emisión puede tardar varios minutos. Comprueba el estado:

```powershell
az containerapp hostname list -n $PortalApp -g $Rg -o table
az containerapp hostname list -n $ApiApp -g $Rg -o table
az containerapp env certificate list -n $Environment -g $Rg -o table
```

Debe aparecer el hostname con certificado `Secured` y el certificado gestionado
en estado `Succeeded`. Prueba HTTPS antes de continuar:

```powershell
Invoke-WebRequest "https://$PortalDomain/login" -UseBasicParsing | Select-Object StatusCode
Invoke-WebRequest "https://$ApiDomain/health" -UseBasicParsing | Select-Object StatusCode
```

Los certificados gestionados se renuevan solos mientras el CNAME siga apuntando
directamente a la app y el ingress siga siendo público. El enlace del dominio es
configuración de ingress: sobrevive a las nuevas revisiones.

### 4. Actualizar las URLs de runtime del Portal

Si el Portal se creó con el FQDN por defecto, cámbialo a la API personalizada.
Esto crea una revisión nueva:

```powershell
az containerapp update -n $PortalApp -g $Rg --set-env-vars `
    "PROYECTOCAFE_API_URL=https://$ApiDomain" `
    "PROYECTOCAFE_API_URL_INTERNAL=https://$ApiDomain"
```

`PROYECTOCAFE_API_URL_INTERNAL` (y `PROYECTOCAFE_API_URL` como fallback) la usa
solo el servidor/BFF del Portal; el navegador llama a `/api/backend/...` en su
propio origen. No definas `Auth__Cookie__Domain`: las cookies quedan host-only.

Si más adelante vuelves a aplicar `infra/main.bicep`, pasa
`portalPublicFqdn`, `apiPublicFqdn` y `webPublicFqdn` con estos mismos valores.
La plantilla declara las variables de entorno como estado deseado y ya no define
`cookieDomain`/`Auth__Cookie__Domain`; si omites los FQDN, las apps vuelven a los
FQDN por defecto.

## CORS exacto y nueva revisión

La API es la única autoridad CORS. La allowlist debe contener **solo** el origen
exacto del Portal, en minúsculas, con esquema y sin barra final.

```powershell
$PortalOrigin = "https://$PortalDomain"

az containerapp update -n $ApiApp -g $Rg --set-env-vars `
    "Cors__AllowedOrigins__0=$PortalOrigin" `
    "Auth__Cookie__SameSite=Lax" `
    "Auth__Cookie__Secure=true"
az containerapp update -n $ApiApp -g $Rg --remove-env-vars "Auth__Cookie__Domain"
```

Revisa si quedaron orígenes antiguos (por ejemplo, el FQDN
`*.azurecontainerapps.io` de una puesta en marcha anterior) y elimínalos:

```powershell
az containerapp show -n $ApiApp -g $Rg `
    --query "properties.template.containers[0].env[?starts_with(name, 'Cors__AllowedOrigins')].name" `
    -o tsv

# Solo si existe ese índice:
az containerapp update -n $ApiApp -g $Rg --remove-env-vars "Cors__AllowedOrigins__1"
```

La configuración CORS se resuelve al arrancar. Cualquier cambio de variables de
entorno crea una revisión; espera a que la nueva esté activa, saludable y con
tráfico antes de validar:

```powershell
az containerapp revision list -n $ApiApp -g $Rg -o table
```

Con `activeRevisionsMode: Single` (valor de la plantilla), la revisión nueva
sustituye a la anterior. Puedes reutilizar el script de espera del CI:

```powershell
$ApiImage = az containerapp show -n $ApiApp -g $Rg `
    --query "properties.template.containers[0].image" -o tsv

bash scripts/aca-verify-revision.sh `
    --app $ApiApp `
    --resource-group $Rg `
    --image $ApiImage `
    --label API `
    --path /health `
    --url "https://$ApiDomain"
```

Verifica el preflight y la respuesta real. El origen debe repetirse exactamente y
`Access-Control-Allow-Credentials` debe ser `true`:

```powershell
$Preflight = Invoke-WebRequest -Method Options `
    -Uri "https://$ApiDomain/api/v1/auth/login" `
    -Headers @{
        Origin = $PortalOrigin
        "Access-Control-Request-Method" = "POST"
        "Access-Control-Request-Headers" = "content-type"
    } `
    -UseBasicParsing

$Preflight.StatusCode
$Preflight.Headers["Access-Control-Allow-Origin"]
$Preflight.Headers["Access-Control-Allow-Credentials"]
$Preflight.Headers["Vary"]
```

Esperado: `204`, `https://app.tudominio.com`, `true` y `Origin` en `Vary`. Si el
preflight falla, no sigas: el navegador bloqueará el login aunque la API responda
por `curl`.

## Cookies: SameSite, Secure y aislamiento (decisión CORR-02)

**Decisión vigente (Vía A):** el Portal usa su BFF same-origin
(`/api/backend/...`) y las cookies `pc_at`/`pc_csrf` son **host-only del host de
`pc-portal`**. No se configura `Auth__Cookie__Domain` con un dominio padre común:
en la topología actual `orangemushroom-7496c01d.centralus.azurecontainerapps.io`
también abarca `pc-web` y filtraría la sesión administrativa al dominio público.
El BFF además elimina cualquier `Domain` de `Set-Cookie`.

| Escenario | `SameSite` | `Secure` | `Domain` | Resultado |
| --- | --- | --- | --- | --- |
| **Portal con BFF same-origin + cookies host-only (actual)** | `Lax` | `true` | vacío/ausente | **Configuración elegida.** El navegador solo llama a `/api/backend/...` en el host del Portal; el BFF reenvía `Cookie`/`X-CSRF` a `pc-api` y el middleware lee `pc_at` del host del Portal. `pc_at`/`pc_csrf` no son válidas para `pc-web`. |
| Hosts idénticos (`localhost`, desarrollo) | `Lax` | `false` en Development | vacío | Cookie host-only; funciona porque el host es el mismo. |
| Subdominios de administración sin BFF (heredado) | `Lax` | `true` | dominio común | **No usar en la topología actual** si `pc-web` comparte el dominio padre; solo sería válido con `pc-web` en un dominio registrable distinto aprobado. |

Configuración objetivo en la API:

```text
Auth__Cookie__SameSite=Lax
Auth__Cookie__Secure=true
# Auth__Cookie__Domain ausente/vacío (retirado en producción en CORR-04)
```

### Verificación en el navegador (obligatoria)

1. Abre `https://app.tudominio.com/login` y entra con un usuario real.
2. DevTools → **Network → `POST /api/backend/api/v1/auth/login` → Response Headers**:
   aparecen dos `Set-Cookie` para `pc_at` y `pc_csrf` **sin atributo `Domain`**;
   el cuerpo JSON solo contiene `user` (nunca el JWT). No hay llamadas del
   navegador a `api.tudominio.com`.
3. DevTools → **Application → Storage → Cookies → `https://app.tudominio.com`**:
   - `pc_at`: `HttpOnly` V, `Secure` V, `SameSite=Lax`, `Path=/`, sin `Domain`.
   - `pc_csrf`: `HttpOnly` **desmarcado** (el Portal lo lee por JavaScript),
     `Secure` V, `SameSite=Lax`, sin `Domain`.
4. En un perfil con sesión en el Portal, abre `pc-web` (o el dominio público
   aislado): no deben existir ni enviarse `pc_at`/`pc_csrf` hacia `pc-web`, y
   `pc-web` no responde con cabeceras CORS ni `Set-Cookie` administrativo.
5. Navega a `/dashboard` y recarga con `F5`: debe seguir autenticado, sin
   redirección a `/login`.
6. Network → una petición `POST` del Portal (por ejemplo refrescar sesión) hacia
   `/api/backend/api/v1/auth/refresh`: incluye `Cookie` y `X-CSRF` hacia la API;
   sin `X-CSRF`, la API responde `403`.
7. Verifica que el preflight desde el origen de `pc-web` contra `pc-api` responde
   `204` sin `Access-Control-Allow-Origin`, y que `Cors__AllowedOrigins__*` de
   `pc-api` solo contiene el origen exacto de `pc-portal`.
## Key Vault: secretos, permisos y rotación (topología histórica)

> En el entorno $0 actual no hay Key Vault. Los secretos están en la Container
> App `pc-api` (`db-connection-string` y `jwt-signing-key`). Esta sección se
> conserva como referencia histórica de la topología anterior.

Nombres usados por la plantilla:

| Secreto | Variable de la API | Uso |
| --- | --- | --- |
| `DatabaseConnectionString` | `Database__ConnectionString` | Cadena de Azure SQL. |
| `AuthJwtSigningKey` | `Auth__Jwt__SigningKey` | Clave HS256 de al menos 32 bytes. |

La API los lee con **referencias de Key Vault** y su identidad administrada; no
se copian a variables de entorno en texto plano ni al repositorio.

### Permisos

- La identidad de `pc-api` necesita `Key Vault Secrets User` sobre el vault. La
  plantilla de `infra/` ya lo asigna. Verifica:

```powershell
$ApiPrincipal = az containerapp identity show -n $ApiApp -g $Rg --query principalId -o tsv
$KvId = az keyvault show -n $Kv -g $Rg --query id -o tsv
az role assignment list --assignee $ApiPrincipal --scope $KvId -o table
```

- Quien carga o rota secretos necesita `Key Vault Secrets Officer` sobre el
  vault (el rol de plano de control no basta).
- El service principal de despliegue de GitHub solo necesita
  `Key Vault Secrets User` para leer la cadena durante la migración.
- RBAC puede tardar 5–10 minutos. Si la primera revisión falla con `403`, espera
  y crea una revisión nueva; no cambies la identidad ni el scope.

Comprueba que la app referencia los secretos correctos sin imprimir valores:

```powershell
az containerapp secret list -n $ApiApp -g $Rg -o table
az containerapp show -n $ApiApp -g $Rg `
    --query "properties.template.containers[0].env[?secretRef != null].[name, secretRef]" `
    -o table
```

### Rotación de la clave JWT

1. Genera una clave nueva y créala como **nueva versión** del secreto (no borres
   la anterior todavía):

```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes); $rng.Dispose()
$JwtKey = [Convert]::ToBase64String($bytes)
az keyvault secret set --vault-name $Kv --name AuthJwtSigningKey --value $JwtKey
Remove-Variable JwtKey, rng, bytes
```

2. Fuerza una revisión nueva para que la API resuelva la versión más reciente.
   Las referencias sin versión también se refrescan solas en un plazo de hasta 30
   minutos, pero la revisión nueva es determinista:

```powershell
$Current = az containerapp revision list -n $ApiApp -g $Rg `
    --query "[?properties.active].name | [0]" -o tsv
$Suffix  = "jwt$(Get-Date -Format yyyyMMddHHmm)"

az containerapp revision copy -n $ApiApp -g $Rg `
    --from-revision $Current `
    --revision-suffix $Suffix `
    --set-env-vars "AuthRotation=$Suffix"
```

3. Espera la revisión saludable y ejecuta el smoke test. Al cambiar la clave de
   firma, **todas las sesiones existentes dejan de ser válidas**; avisa a los
   usuarios. Si algo falla, vuelve a la versión anterior del secreto y crea otra
   revisión.
4. Cuando la nueva revisión esté validada, deshabilita la versión anterior si tu
   política lo exige (no la elimines de inmediato):

```powershell
az keyvault secret set-attributes --vault-name $Kv `
    --name AuthJwtSigningKey --version "<version-anterior>" --enabled false
```

### Rotación de la cadena de Azure SQL

1. Crea primero la credencial nueva en SQL (login/usuario o contraseña nueva) sin
   borrar la anterior.
2. Actualiza `DatabaseConnectionString` en Key Vault (nueva versión). No la
   escribas en el historial de la shell:

```powershell
$Secure = Read-Host "Nueva cadena de conexión de Azure SQL" -AsSecureString
$Conn   = [System.Net.NetworkCredential]::new('', $Secure).Password
az keyvault secret set --vault-name $Kv --name DatabaseConnectionString --value $Conn
Remove-Variable Secure, Conn
```

3. Crea una revisión nueva (mismo procedimiento que con JWT), espera
   `GET /health/ready` = `200` y ejecuta el smoke test.
4. Solo entonces elimina la credencial anterior en SQL.

No rotes la contraseña de SQL antes de que la revisión nueva esté lista si la
revisión anterior sigue recibiendo tráfico: sus conexiones agrupadas fallarían.

## Conectividad con Azure SQL

En el entorno actual la base es `coffee.dev` en `databasesqlcoffee` (Resource
Group `AzureSql`) con oferta gratuita y auto-pausa a los 60 s. El servidor tiene
`AllowAllWindowsAzureIps` (`0.0.0.0`–`0.0.0.0`) más reglas de IP de desarrollo.
La API la valida con `GET /health/ready`.

La plantilla de `infra/` **no** crea la base, la red ni reglas de firewall. Elige
una opción y déjala documentada en el runbook del entorno.

### Opción recomendada: private endpoint + VNet

Ventajas: el tráfico de la API a SQL no sale a Internet y se puede deshabilitar
el acceso público del servidor. Requisitos: el Container Apps Environment debe
estar integrado en una VNet **desde su creación**; no se puede convertir un
environment público existente en uno privado sin recrearlo.

1. Crea la VNet y las subredes. La subred del environment necesita delegación a
   `Microsoft.App/environments` y tamaño suficiente (`/23` es una base segura):

```powershell
$Vnet       = "vnet-proyectocafe"
$AcaSubnet  = "snet-aca"
$PeSubnet   = "snet-private-endpoints"

az network vnet create -g $Rg -n $Vnet --address-prefixes 10.40.0.0/16
az network vnet subnet create -g $Rg --vnet-name $Vnet -n $AcaSubnet `
    --address-prefixes 10.40.0.0/23 `
    --delegations Microsoft.App/environments
az network vnet subnet create -g $Rg --vnet-name $Vnet -n $PeSubnet `
    --address-prefixes 10.40.2.0/24
```

2. Crea el environment con esa subred. Si ya existe un environment público, usa un
   nombre nuevo (por ejemplo, `$Environment = "pc-cae-vnet"`) y migra las apps y
   el DNS después de validar; el nombre del environment no se puede reutilizar
   mientras el anterior exista y la integración de VNet no se puede cambiar in
   situ.

```powershell
$AcaSubnetId = az network vnet subnet show -g $Rg --vnet-name $Vnet -n $AcaSubnet --query id -o tsv

az containerapp env create -g $Rg -n $Environment `
    --location "<region>" `
    --infrastructure-subnet-resource-id $AcaSubnetId
```

3. Crea el private endpoint de SQL y la zona DNS privada:

```powershell
$SqlId = az sql server show -n $SqlServer -g $Rg --query id -o tsv

az network private-dns zone create -g $Rg -n privatelink.database.windows.net
az network private-dns link vnet create -g $Rg -n link-sql `
    -z privatelink.database.windows.net -v $Vnet --registration-enabled false

az network private-endpoint create -g $Rg -n pe-sql `
    --vnet-name $Vnet --subnet $PeSubnet `
    --private-connection-resource-id $SqlId `
    --group-id sqlServer `
    --connection-name sql-proyectocafe

az network private-endpoint dns-zone-group create -g $Rg `
    --endpoint-name pe-sql -n sql-dns `
    --private-dns-zone privatelink.database.windows.net `
    --zone-name privatelink.database.windows.net
```

4. Deshabilita el acceso público del servidor SQL (después de validar el private
   endpoint):

```powershell
az sql server update -n $SqlServer -g $Rg --set publicNetworkAccess=Disabled
```

5. Verifica desde la API: `GET /health/ready` debe responder `200`. El health
   check abre una conexión real a SQL; no expone la cadena.

6. **CI:** un runner alojado por GitHub no puede entrar a una base privada. Opciones:
   - runner self-hosted dentro de la VNet y `SQL_SKIP_FIREWALL_CHECK=true`;
   - ejecutar `tools/sqlserver-migrate-current.sql` en un Container Apps Job o
     contenedor dentro de la VNet;
   - mantener acceso público temporal solo durante la migración (no recomendado
     como estado final).

   Con SQL privado, el job actual que usa `azure/sql-action` desde un runner
   público fallará aunque las apps funcionen. Ajusta el entorno antes de
   desplegar.

### Alternativa: Allow Azure services (riesgo documentado)

```powershell
az sql server firewall-rule create -g $Rg -s $SqlServer `
    -n AllowAzureServices `
    --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0
```

La regla `0.0.0.0` es la marca especial de Azure, no una IP de Internet. Aun así,
permite intentos de conexión desde **cualquier** recurso de Azure, no solo desde
tu suscripción o tu environment. Mitiga con autenticación fuerte (idealmente
Microsoft Entra ID), contraseñas rotadas, auditoría, Microsoft Defender for SQL y
alertas. No es equivalente a un private endpoint.

**Nunca** agregues a la allowlist las IP de salida de Container Apps: no son
estables ni exclusivas de tu app y cambian sin aviso. Si necesitas egreso con IP
fija, usa un environment integrado en VNet con NAT Gateway.

## Smoke test automatizado

> En el entorno actual con `minReplicas=0` y `coffee.dev` en auto-pausa, la
> primera petición puede superar los 30 s de timeout por defecto. Precalienta la
> API con `GET /health/ready` usando `-TimeoutSec 120` o ejecuta el script con
> `-TimeoutSec 120` (sin subir `minReplicas` si quieres mantener el costo $0).

[`scripts/smoke-azure.ps1`](../scripts/smoke-azure.ps1) valida el flujo completo
contra las URLs públicas. No necesita Azure CLI; solo PowerShell 5.1+ y HTTPS.

```powershell
$env:PROYECTOCAFE_SMOKE_EMAIL    = "smoke-admin@tudominio.com"
$env:PROYECTOCAFE_SMOKE_PASSWORD = "<contraseña-del-usuario-de-smoke>"

pwsh -File .\scripts\smoke-azure.ps1 `
    -ApiBaseUrl "https://api.tudominio.com" `
    -PortalBaseUrl "https://app.tudominio.com" `
    -ExpectedCookieSameSite Lax
```

No pases `-ExpectedCookieDomain` en la arquitectura Vía A: `pc_at`/`pc_csrf`
deben salir sin `Domain`. Comprueba el `Set-Cookie` y la ausencia de cookies
administrativas en `pc-web` según la verificación de navegador anterior.

El usuario debe ser un usuario real con permisos de lectura para administración,
ventas e inventario. No reutilices el administrador personal: crea un usuario de
smoke con contraseña fuerte y, si es posible, roles acotados. El script no imprime
la contraseña ni los valores de las cookies.

Comprueba, en orden:

1. `GET /health` de la API.
2. Preflight CORS del origen del Portal y credenciales.
3. `POST /api/v1/auth/login`; cookies `pc_at` y `pc_csrf` con `Secure`,
   `SameSite` y `Domain` esperados.
4. `GET /api/v1/auth/me` con la cookie.
5. CSRF: `POST /api/v1/auth/refresh` sin `X-CSRF` → `403`; con `X-CSRF` → `200`.
6. Administración: `GET /api/v1/admin/users` y la pantalla
   `/administracion/usuarios` del Portal.
7. Ventas: `GET /api/v1/ventas/ventas`, `/api/v1/ventas/precios` y la pantalla
   `/dashboard/ventas`.
8. Inventario: `GET /api/v1/inventario/lotes`, `/tipos-cafe` y la pantalla
   `/inventario/CafeTostado`.
9. Portal: `/login`, `/dashboard` y las pantallas protegidas sin redirección a
   `/login`/`acceso-denegado`.

### Verificación manual de Compras y trazabilidad

El smoke automatizado de infraestructura no crea datos de negocio. Después del
despliegue, con un usuario que tenga permisos de Compras e Inventario, valide el
flujo completo:

1. Abra `/compras/cafe` y confirme las pestañas **Compras**, **Inventario**,
   **Caficultores**, **Incentivos**, **Variedades** y **Tipos** según los
   permisos.
2. Cree un caficultor de prueba con identificación única, una variedad y dos
   tipos: uno sin secado y otro con **Requiere secado = Sí**, porcentaje 50 % y
   valor adicional 0.
3. Registre una compra de 100 kg con el tipo sin secado, variedad y precio de
   la carga. Verifique que la pestaña **Inventario** muestra 100 kg disponibles
   y estado **Secado completado**.
4. Registre una compra de 200 kg con el tipo con secado. Verifique saldo 0 y
   pendiente 200 kg. Registre dos etapas (por ejemplo, 120→90 kg y 80→60 kg) y
   confirme saldo 150 kg, pendiente 0 y dos etapas.
5. Registre un ajuste positivo y uno negativo sobre la primera compra. Verifique
   que el saldo cambia y que ambos movimientos quedan auditados con motivo.
6. Cree un lote en **Inventario > Café Tostado** consumiendo parte de una compra
   y agréguele ingresos. Verifique kg de materia prima, kg producidos y
   rendimiento.
7. Cree un segundo lote combinando compras de distinta variedad y tipo.
   Verifique **Mezcla**, las listas de variedades/tipos y el rendimiento.
8. Intente consumir más que el saldo disponible. La API debe responder `400` y
   no debe crear el lote.
9. Inserte o localice un lote histórico sin consumos. Verifique **Sin
   trazabilidad**, intente venderlo (debe rechazarse), regularícelo con saldo
   actual y confirme que después se puede vender.
10. Elimine un lote sin ventas ni movimientos posteriores. Verifique que el
    saldo de materia prima se devuelve y que el historial conserva consumo y
    reversa.
11. Abra el Dashboard y confirme los KPIs de materia prima disponible,
    consumida en el período y pendiente de secado.
12. Repita el acceso con un usuario sin permisos de Compras y confirme que la
    opción no aparece y que la API responde `403` si se invoca directamente.

El procedimiento completo, con backup, ventana de mantenimiento y rollback,
está en [`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md).
La evidencia de la validación está en
[`CIERRE-FASE-6-TRAZABILIDAD.md`](CIERRE-FASE-6-TRAZABILIDAD.md).

Códigos de salida: `0` correcto, `2` argumentos o dependencias, `3` health,
`4` CORS, `5` login, `6` cookies, `7` sesión (`/me`), `8` CSRF, `9`
administración, `10` ventas, `11` inventario, `12` Portal y `13` error
inesperado. Cualquier valor distinto de `0` debe detener la promoción.

Para ejecutarlo desde GitHub Actions, guarda la contraseña como secret del
environment `production` (nunca en el repositorio) y añade un paso opcional tras
el despliegue:

```yaml
- name: Smoke test Azure
  if: ${{ vars.SMOKE_TEST_ENABLED == 'true' }}
  shell: pwsh
  env:
    PROYECTOCAFE_SMOKE_EMAIL: ${{ vars.SMOKE_EMAIL }}
    PROYECTOCAFE_SMOKE_PASSWORD: ${{ secrets.SMOKE_PASSWORD }}
  run: |
    ./scripts/smoke-azure.ps1 `
      -ApiBaseUrl "${{ vars.API_BASE_URL }}" `
      -PortalBaseUrl "${{ vars.PORTAL_BASE_URL }}" `
      -ExpectedCookieSameSite Lax
```



## Probar con `workflow_dispatch`

1. Configura el environment `production`, sus variables y la app registration con
   el credential federado.
2. Verifica que el service principal tenga los roles de la sección 4 y que las
   Container Apps tengan `AcrPull`.
3. Enlaza los dominios personalizados y actualiza CORS/cookies según las secciones
   anteriores. Confirma `https://app.tudominio.com/login` y
   `https://api.tudominio.com/health` con `200`.
4. En GitHub, abre **Actions → CI → Run workflow**.
5. Selecciona la rama `main` o `Development` y marca `deploy` (valor `true`).
6. Sin `deploy` marcado, el workflow ejecuta solo las validaciones de CI.
7. Sin credenciales u OIDC configurados, el job `deploy` fallará en
   `Validate deployment configuration` o en `Azure login (OIDC)`. Eso es lo
   esperado y no modifica Azure.
8. Tras el despliegue, ejecuta `scripts/smoke-azure.ps1` contra los dominios
   personalizados. Si devuelve un código distinto de `0`, no promociones y aplica
   el rollback.

El `push` a `main` o `Development` es el disparador automático. El workflow no despliega
desde `master`, ramas de feature ni `pull_request`.

Validación local útil antes de subir cambios:

```powershell
bash -n scripts/aca-verify-revision.sh
pwsh -NoProfile -Command "`$null = [ScriptBlock]::Create((Get-Content -Raw .\scripts\smoke-azure.ps1))"
```

La sintaxis del workflow se comprueba en el propio CI de GitHub. Si tienes
`actionlint` instalado:

```powershell
actionlint .github/workflows/ci.yml
```

## Rollback de revisiones y configuración

### 1. Guarda el estado anterior antes de desplegar

```powershell
$ApiImagePrevious = az containerapp show -n $ApiApp -g $Rg `
    --query "properties.template.containers[0].image" -o tsv
$PortalImagePrevious = az containerapp show -n $PortalApp -g $Rg `
    --query "properties.template.containers[0].image" -o tsv
$WebImagePrevious = az containerapp show -n pc-web -g $Rg `
    --query "properties.template.containers[0].image" -o tsv 2>$null
$ApiRevisionPrevious = az containerapp revision list -n $ApiApp -g $Rg `
    --query "[?properties.active].name | [0]" -o tsv

Write-Host "API:    $ApiImagePrevious ($ApiRevisionPrevious)"
Write-Host "Portal: $PortalImagePrevious"
Write-Host "Web:    $WebImagePrevious"
```

El resumen del job de CI también imprime las imágenes anteriores. Guárdalas en el
registro del despliegue.

### 2. Volver a la imagen anterior

Con Docker Hub, la imagen anterior se conserva por tag (por ejemplo `v1` o el tag
del commit anterior). Verifica la imagen actual antes de cambiar y aplica la
anterior con `az containerapp update`:

```powershell
$Rg = 'rg-proyectocafe-prod'
$ApiImagePrevious    = az containerapp show -n pc-api -g $Rg --query "properties.template.containers[0].image" -o tsv
$PortalImagePrevious = az containerapp show -n pc-portal -g $Rg --query "properties.template.containers[0].image" -o tsv
$WebImagePrevious    = az containerapp show -n pc-web -g $Rg --query "properties.template.containers[0].image" -o tsv 2>$null
Write-Host "API anterior: $ApiImagePrevious"; Write-Host "Portal anterior: $PortalImagePrevious"; Write-Host "Web anterior: $WebImagePrevious"

# Ejemplo de rollback a v1:
# az containerapp update -n pc-api -g $Rg --image index.docker.io/frank12th/pc-api:v1
# az containerapp update -n pc-portal -g $Rg --image index.docker.io/frank12th/pc-portal:v1
# az containerapp update -n pc-web -g $Rg --image index.docker.io/frank12th/pc-web:<sha-anterior>
```

La plantilla usa `activeRevisionsMode: Single`; al actualizar la imagen se crea
una revisión nueva que sustituye a la anterior:

```powershell
az containerapp update -n $ApiApp -g $Rg --image $ApiImagePrevious
az containerapp update -n $PortalApp -g $Rg --image $PortalImagePrevious
if ($WebImagePrevious) {
  az containerapp update -n pc-web -g $Rg --image $WebImagePrevious
}
```

Espera a que la revisión esté `Provisioned`/`Running`/`Healthy` y repite el smoke
test. No hace falta tocar DNS ni certificados: el dominio personalizado es
configuración de ingress y sigue enlazado.

Si trabajas con `activeRevisionsMode: Multiple`, mueve el tráfico a la revisión
anterior en lugar de crear otra imagen:

```powershell
az containerapp revision activate -n $ApiApp -g $Rg --revision $ApiRevisionPrevious
az containerapp ingress traffic set -n $ApiApp -g $Rg `
    --revision-weight "$ApiRevisionPrevious=100"
```

### 3. Revertir CORS, cookies o URLs

Restaura las variables anteriores y crea una revisión nueva. Ejemplo para volver
al FQDN por defecto:

```powershell
az containerapp update -n $ApiApp -g $Rg --set-env-vars `
    "Cors__AllowedOrigins__0=https://<portal-fqdn-anterior>" `
    "Auth__Cookie__SameSite=Lax" `
    "Auth__Cookie__Secure=true" `
    "Auth__Cookie__Domain="

az containerapp update -n $PortalApp -g $Rg --set-env-vars `
    "PROYECTOCAFE_API_URL=https://<api-fqdn-anterior>" `
    "PROYECTOCAFE_API_URL_INTERNAL=https://<api-fqdn-anterior>"
```

Ojo: en la arquitectura Vía A (BFF same-origin en `pc-portal`) las cookies ya
son host-only y el Portal las recibe en su propio host. Vaciar o retirar
`Auth__Cookie__Domain` es el estado esperado. Si necesitas un rollback completo
a una imagen anterior del Portal sin BFF, restaura primero esa imagen y solo
entonces valora (con aprobación) un `Auth__Cookie__Domain` heredado que no abarque `pc-web`.

### 4. Quitar un dominio personalizado

El certificado gestionado puede quedar en el environment aunque el hostname ya no
esté enlazado. No borres un certificado en uso por otra app:

```powershell
az containerapp hostname delete -n $ApiApp -g $Rg --hostname $ApiDomain --yes
az containerapp hostname list -n $ApiApp -g $Rg -o table
```

### 5. Revertir secretos

No borres versiones antiguas hasta validar la nueva. Para volver atrás:

1. Reactiva o crea una versión con el valor anterior en Key Vault.
2. Crea una revisión nueva para que la API la resuelva.
3. Verifica `/health/ready` y el smoke test.

```powershell
az keyvault secret set-attributes --vault-name $Kv `
    --name AuthJwtSigningKey --version "<version-anterior>" --enabled true
```

### 6. Infraestructura y base de datos

Para revertir ACR, Key Vault, environment, apps y RBAC, aplica la versión anterior
de `infra/` en modo incremental. No uses `--mode Complete` sobre recursos con
datos. Procedimiento detallado: [`infra/README.md`](../infra/README.md#rollback).

Las migraciones son forward-only. No hagas rollback de la imagen si el esquema
nuevo es incompatible con la versión anterior: aplica una migración correctiva o
restaura la base según el procedimiento de Azure SQL.

Para la release de trazabilidad de Compras → Café tostado, el rollback seguro es
**restaurar el backup y desplegar las imágenes anteriores**, porque la migración
retira columnas y endpoints de la versión previa. No ejecutes el `Down` de EF en
producción: elimina inventario de materia prima, consumos, reversas y
regularizaciones. El runbook con la ventana, el backup y los pasos exactos está
en [`PLAN-DESPLIEGUE-TRAZABILIDAD.md`](PLAN-DESPLIEGUE-TRAZABILIDAD.md).


## Troubleshooting

| Síntoma | Causa probable | Solución |
| --- | --- | --- |
| `500` con `Invalid column name 'TipoProcesoCafeId'` en `/api/v1/inventario/lotes` | Imagen de `pc-api` antigua contra `coffee.dev` migrada al esquema actual. | Reconstruir y publicar `pc-api` desde el commit actual (`e5acf6c` o posterior), actualizar la app con el tag inmutable y verificar la revisión. |
| Primer login/request tarda y da timeout con `minReplicas=0` | Cold start de Container Apps + auto-pausa de `coffee.dev` (60 s). | Precalentar `/health/ready` con timeout amplio (p. ej. `Invoke-WebRequest ... -TimeoutSec 120`) o usar `-TimeoutSec 120` en el smoke; mantener `minReplicas=0` si se busca costo $0. |
| `Containerapp must be restarted in order for secret changes to take effect` | Se actualizó un secreto sin crear/reiniciar revisión. | Crear una revisión nueva (`az containerapp revision copy`) o reiniciar; verificar `/health/ready` y el smoke. |
| `storagecoffedev` / `acrproyectocafe` aparecen en documentación antigua | Referencias a la topología anterior con ACR/Storage. | En el entorno actual no existen; usar las secciones «Estado actual» y «Despliegue actual con Docker Hub». |
| `AADSTS70021` / no matching federated identity | El subject OIDC no coincide con el environment. | Crea el credential con `repo:<org>/<repo>:environment:production`. |
| `403` en `az acr build` | Falta `Container Registry Tasks Contributor`. | Asígnalo en el ACR; `AcrPush` solo no alcanza. |
| `403` al leer Key Vault | Falta `Key Vault Secrets User` o RBAC aún no propagó. | Asígnalo en el Key Vault; espera 5–10 min y crea una revisión nueva. |
| `Client with IP address ... is not allowed` | El runner no puede entrar a Azure SQL. | Concede `SQL Security Manager` para la regla temporal, usa un runner en la VNet o un job dentro de ella. |
| La revisión queda `Failed` o `Unhealthy` | Imagen, variables, secretos, puerto o startup. | Revisa `az containerapp logs show`; el script imprime las últimas 100 líneas al fallar. |
| DNS no valida o el certificado queda `Pending`/`Failed` | Falta el TXT `asuid.<subdominio>`, el CNAME no es directo (proxy/Cloudflare naranja) o no propagó. | Verifica con `Resolve-DnsName`; usa CNAME directo al FQDN de la app y TXT con el `customDomainVerificationId` correcto. |
| El hostname aparece `Secured` pero HTTPS da `404`/`502` | El dominio se enlazó a la app equivocada o el target port no es el correcto. | Revisa `az containerapp hostname list` y el ingress; `pc-portal` → `3000`, `pc-api` → `8080`. |
| `No 'Access-Control-Allow-Origin' header` en el navegador | El origen no coincide exactamente (http/https, puerto, barra final) o la revisión con la nueva allowlist no está activa. | Compara `Cors__AllowedOrigins__0` con `window.location.origin`; espera la revisión y prueba el preflight. |
| Preflight `204` sin `Access-Control-Allow-Origin` | Origen no permitido o petición sin `Origin`. | Usa el origen exacto del Portal y `-Headers @{ Origin = ... }` en la prueba. |
| Login responde `200` pero el Portal vuelve a `/login` | El BFF no está desplegado/activo, la cookie no quedó host-only del host del Portal o el middleware no alcanza `PROYECTOCAFE_API_URL_INTERNAL`. | Verifica que el navegador llama a `/api/backend/...`, que `Set-Cookie` no tiene `Domain`, que la cookie existe en el host de `pc-portal` y que la URL interna responde `/api/v1/auth/me`. No configures un dominio padre común con `pc-web`. |
| `pc_at` no aparece en las cookies del host del Portal | `Set-Cookie` bloqueado, `Secure` sobre HTTP o BFF devolviendo error. | Usa HTTPS, revisa la respuesta de `/api/backend/api/v1/auth/login` (debe retransmitir `Set-Cookie` sin `Domain`) y confirma que el BFF tiene `PROYECTOCAFE_API_URL_INTERNAL` correcta. |
| `pc_csrf` no es legible por JavaScript | La cookie quedó `HttpOnly` o el navegador la bloqueó. | La API la emite sin `HttpOnly`; revisa que no haya un proxy que reescriba `Set-Cookie`. |
| `403 CSRF` en una operación del Portal | Falta `X-CSRF`, la cookie `pc_csrf` no está o no coincide. | Comprueba `document.cookie`, que el Portal envíe `X-CSRF` y que el token se haya refrescado tras `refresh`. |
| `401` en `/auth/me` justo después de rotar el JWT | La clave de firma cambió y las cookies antiguas ya no son válidas. | Es esperado: vuelve a iniciar sesión. Si no debe invalidarse, no rotes la clave sin ventana de mantenimiento. |
| `health/ready` responde `503` | SQL inaccesible: private DNS, firewall, credenciales o cadena obsoleta. | Prueba desde la app/VNet; revisa `az containerapp logs show` y la versión del secreto. |
| El CI falla al migrar con SQL privado | El runner alojado no tiene ruta a la VNet. | Usa runner self-hosted en la VNet con `SQL_SKIP_FIREWALL_CHECK=true` o un job dentro de la VNet. |
| Smoke test `000` | URL inalcanzable, DNS sin propagar o ingress interno. | Define `API_BASE_URL`/`PORTAL_BASE_URL`, espera el DNS o usa un runner con acceso. |
| Smoke test `404` | Ruta, target port o ingress incorrectos. | Verifica `/health` en `8080` y `/login` en `3000`. |
| Smoke test falla en cookies | `SameSite`, `Secure` o un `Domain` inesperado. | Ejecuta con `-ExpectedCookieSameSite Lax` y sin `-ExpectedCookieDomain`; revisa DevTools y la revisión activa. |
| El Portal carga pero las pantallas protegidas redirigen | El servidor del Portal no ve la cookie host-only o la URL interna de la API es incorrecta. | Revisa `PROYECTOCAFE_API_URL_INTERNAL`, que `/api/backend/api/v1/auth/login` devuelva `Set-Cookie` sin `Domain` y `/api/v1/auth/me`. |

## Checklist de verificación

### Entorno actual (Docker Hub, costo $0)

- [ ] Imágenes construidas desde el commit actual y publicadas en Docker Hub con tag inmutable (`frank12th/pc-api:e5acf6c`, `frank12th/pc-portal:e5acf6c`).
- [ ] Revisiones activas `pc-api--e5acf6c` y `pc-portal--e5acf6c` en `Provisioned/Running/Healthy` con tráfico 100.
- [ ] `properties.configuration.registries` es `null` en ambas apps y no hay ACR ni Key Vault en la suscripción.
- [ ] `pc-api` tiene secretos `db-connection-string` (apuntando a `coffee.dev`) y `jwt-signing-key` (rotada, ≥32 bytes).
- [ ] `minReplicas=0` en ambas apps; `coffee.dev` conserva `useFreeLimit=true` y auto-pausa.
- [ ] `storagecoffedev` eliminada y backups `.bacpac` resguardados si se necesitan.
- [ ] `log-proyectocafe-prod` con cuota diaria `0.1 GB`.
- [ ] `scripts/smoke-azure.ps1` devuelve `0` (API y Portal), incluyendo login real y todas las pantallas protegidas.
- [ ] Cost Management muestra el gasto esperado dentro de las becas gratuitas.

### Topología histórica (ACR y Key Vault)

Las subsecciones siguientes documentan la topología histórica con ACR/Key Vault
y no aplican al entorno $0 actual ni a la plantilla Bicep/CI ya migrada.

### Dominios y certificados

- [ ] `app.tudominio.com` y `api.tudominio.com` agregados con
      `az containerapp hostname add`.
- [ ] CNAME directo al FQDN de cada app (sin proxy ni CNAME intermedio).
- [ ] TXT `asuid.app`/`asuid.api` con el `customDomainVerificationId` correcto.
- [ ] Certificados gestionados en estado `Secured`/`Succeeded`.
- [ ] `https://app.tudominio.com/login` y `https://api.tudominio.com/health`
      responden `200`.
- [ ] `API_BASE_URL` y `PORTAL_BASE_URL` del environment `production` apuntan a
      los dominios personalizados.

### CORS y cookies

- [ ] `Cors__AllowedOrigins__0=https://app.tudominio.com` (exacto, sin barra
      final, sin comodines).
- [ ] No quedan orígenes antiguos en `Cors__AllowedOrigins__1...`.
- [ ] Preflight `OPTIONS` devuelve `204` con el origen exacto y
      `Access-Control-Allow-Credentials: true`.
- [ ] `Auth__Cookie__SameSite=Lax`, `Auth__Cookie__Secure=true` y
      `Auth__Cookie__Domain` ausente/vacío (cookies host-only; el BFF del Portal
      elimina `Domain` de `Set-Cookie`).
- [ ] `pc_at` es `HttpOnly`, `Secure`, `SameSite=Lax` y visible en el host del
      Portal; `pc_csrf` es legible por JavaScript; `pc-web` no recibe esas cookies.
- [ ] El cuerpo del login no contiene el JWT.
- [ ] `/dashboard` sobrevive a una recarga sin volver a `/login`.

### Key Vault y SQL

- [ ] `DatabaseConnectionString` y `AuthJwtSigningKey` existen en Key Vault.
- [ ] La identidad de `pc-api` tiene `Key Vault Secrets User` sobre el vault.
- [ ] El service principal de despliegue puede leer la cadena para migrar.
- [ ] Las referencias `keyvaultref` de `pc-api` usan `identityref:system`.
- [ ] Rotación de JWT y de cadena probada (o programada) sin exponer valores.
- [ ] Conectividad SQL resuelta: private endpoint + VNet (recomendado) o
      `Allow Azure services` con el riesgo aceptado y documentado.
- [ ] Nunca se agregaron IP de salida de ACA a la allowlist.
- [ ] `/health/ready` responde `200`.

### Despliegue y operación

- [ ] App registration con credential federado para `environment:production`.
- [ ] Environment `production` con las variables obligatorias.
- [ ] Roles del service principal: Reader, Container Apps Contributor, AcrPush,
      Container Registry Tasks Contributor, Key Vault Secrets User, SQL Security
      Manager.
- [ ] Managed identity de `pc-api` y `pc-portal` con `AcrPull`; `pc-api` además
      con `Key Vault Secrets User`.
- [ ] Probes y target ports correctos.
- [ ] `infra/` validado con `az bicep build` y `what-if`; sin `cookieDomain`
      (cookies host-only + BFF same-origin en el Portal).
- [ ] Imagen y revisión anteriores guardadas antes de desplegar.
- [ ] `scripts/smoke-azure.ps1` devuelve `0` en API y Portal.
- [ ] `CI required` marcado como required status check en la rama principal.
- [ ] `workflow_dispatch` probado primero sin `deploy` y luego con `deploy=true`
      en un entorno controlado.
- [ ] Rollback de imagen, configuración y secretos probado o ensayado.
