# Runbook de producción — `pc-web`, `pc-api` y `pc-portal`

- **Fecha de revisión:** 22–23 de diciembre de 2026
- **Fase:** 7 del plan [`DOCS/PLAN-PC-WEB.md`](../PLAN-PC-WEB.md)
- **Entorno:** suscripción `fe111718-3dfb-477b-a126-3f492091bf75`, resource group `rg-proyectocafe-prod`, Container Apps Environment `cae-proyectocafe-prod`, SQL Server `databasesqlcoffee` / base `coffee.dev` en RG `AzureSql`, Storage `storagecoffedev`, Log Analytics `log-proyectocafe-prod`.
- **Política de costos:** Azure $0 estricto con única excepción aprobada `storagecoffedev` (§3.3 del plan).
- **Estado de la verificación de esta sesión:** **BLOQUEADA; Fase 7 NO marcada como completada.** Detalle completo en [`VERIFICACION-FASE-7-PENDIENTE.md`](VERIFICACION-FASE-7-PENDIENTE.md).

> Este documento es el procedimiento operativo. Los comandos de verificación son de solo lectura salvo donde se indique expresamente. Ningún paso de este runbook autoriza a crear recursos de pago, desplegar manualmente fuera del pipeline, aplicar migraciones a mano ni ejecutar `az containerapp create/update/delete` fuera de un rollback aprobado.

---

## 0. Estado verificado el 22–23/12/2026 (resumen)

- Checkout verificado: rama `Development`, `HEAD` = `origin/Development` = `0504ff7df54b2d2e111647313080322e17e6e86a`, árbol limpio.
- **Bloqueo 1 — política del workflow:** `.github/workflows/ci.yml` en `HEAD` todavía permite `deploy` desde `main` en `push` y `workflow_dispatch` con `deploy=true`, y la descripción del input menciona `main`. No se editó el workflow.
- **Bloqueo 2 — pipeline del commit actual:** el run `51239279571` (push a `Development`, SHA `0504ff7…`) tiene `backend`, `frontend`, `web` y `ci-success` en **success**, pero `deploy` quedó **`waiting`** por revisión requerida del environment `production` (no se aprobó ni se forzó). Producción sigue con imagen `603cd1d…` en las tres apps. El run anterior `51232991195` del commit `603cd1d…` falló en `Deploy pc-web image` (`containerapp 'pc-web' does not exist`), por lo que no hay despliegue confirmado por pipeline del SHA actual ni del anterior.
- **Bloqueo 3 - aislamiento de cookies admin:** `Auth__Cookie__Domain` de `pc-api` es `orangemushroom-7496c01d.centralus.azurecontainerapps.io`, dominio padre común de `pc-api`, `pc-portal` y `pc-web`; el código aplica `Domain` a `pc_at` y `pc_csrf`. El navegador en `pc-web` recibiría esas cookies (se enviarían al dominio público). No se cambió configuración en la verificación. **Corrección preparada en CORR-02 (Vía A: BFF same-origin en Portal + cookies host-only); activación en producción pendiente en CORR-04 (ver §0.1).**
- **Bloqueo 4 — contenido vacío:** `GET /api/public/v1/products` y `/stories` devuelven `total: 0`; no se pudo ejecutar el smoke E2E de producto/historia/pedido ni crear pedido de prueba identificable. Las páginas y health checks responden `200`.
- **Verificado OK en lectura:** FQDN de las tres apps, TLS gestionado válido hasta `2027-03-16`, probes/revisiones Healthy (revisión activa, tráfico 100; `pc-web` `min 0 / max 1`), allowlist CORS de `pc-api` solo con `pc-portal`, preflight desde `pc-web` sin `Access-Control-Allow-Origin`, cabeceras de seguridad de `pc-web` sin CORS ni `Set-Cookie`, inventario actual sin recursos de pago no aprobados, SQL `coffee.dev` dentro de oferta gratuita, Storage mínimo, presupuesto existente.
- **Hallazgos de costo:** Cost Management del mes en la suscripción muestra USD 37.258 en RG `AzureSql` por las bases **ya eliminadas** `proyectcoffee.dev` y backup (deleted 18-21/12/2026) más Storage mínimo; USD 2.857 histórico del ACR retirado en RG `rg-proyectocafe-prod`; `coffee.dev`, Log Analytics y Container Apps sin cargos en la consulta. El presupuesto `presupuesto-proyectocafe-prod` está limitado al RG `rg-proyectocafe-prod` y **no cubre** el RG `AzureSql`. Revisar con el owner.

### 0.1 Decisión CORR-02 y activación en producción (se ejecuta en CORR-04)

**Decisión: Vía A — BFF same-origin en `pc-portal` + cookies `pc_at`/`pc_csrf`
host-only.** No requiere DNS externo ni recursos de pago.

- El navegador del Portal llama a `/api/backend/...` en el mismo origen
  (`Portal/src/app/api/backend/[...path]/route.ts` +
  `Portal/src/lib/server/backend-proxy.ts`). El route handler aplica allowlist
  estricta de rutas/métodos, límites de tamaño/timeout y no emite CORS; reenvía
  `Cookie`/`X-CSRF`/`Content-Type` a `PROYECTOCAFE_API_URL_INTERNAL` (o
  `PROYECTOCAFE_API_URL`) y nunca `Authorization` a hosts no configurados.
- Cada `Set-Cookie` de la API se retransmite **sin el atributo `Domain`**, por lo
  que `pc_at`/`pc_csrf` quedan limitadas al host de `pc-portal`.
- `Portal/src/lib/api/client.ts` usa el prefijo relativo `/api/backend` y conserva
  `pc_csrf`, `X-CSRF`, `credentials: 'include'`, caché, manejo de errores y
  redirección 401. El middleware excluye `/api/backend/*` de su guard de páginas;
  la API sigue validando sesión/permisos/CSRF.
- `infra/main.bicep` y `infra/main.parameters.example.json` eliminaron
  `cookieDomain`/`Auth__Cookie__Domain`. `Cors__AllowedOrigins__0` sigue solo con
  `https://pc-portal...`; `pc-web` nunca se agrega.
- Pruebas locales añadidas/actualizadas en `Portal/src/tests/backend-proxy.test.ts`,
  `api-client.test.ts` y pruebas de API para cookies host-only/CORS.

**Activación en producción (solo CORR-04, después del despliegue del pipeline):**

1. Confirmar que el run de `Development` desplegó `pc-portal` con el BFF y que la
   revisión está Healthy (login/refresh/logout/CSRF funcionando desde el Portal).
2. Retirar únicamente la variable de dominio de `pc-api` sin tocar la imagen:
   ```powershell
   az containerapp update -n pc-api -g rg-proyectocafe-prod `
     --remove-env-vars Auth__Cookie__Domain
   ```
   (Si se aplica Bicep, ejecutar antes `what-if` y confirmar que no hay recursos
   de pago ni cambios ajenos; el estado deseado ya no incluye la variable.)
3. Verificar `Auth__Cookie__Domain` ausente, `Auth__Cookie__Secure=true`,
   `Auth__Cookie__SameSite=Lax`, `Cors__AllowedOrigins__*` solo con `pc-portal`,
   revisión Healthy con la misma imagen `<SHA>` y `Set-Cookie` sin `Domain`.
4. Ejecutar `scripts/smoke-azure.ps1` con `-ExpectedCookieSameSite Lax` **sin**
   `-ExpectedCookieDomain`; completar la prueba de navegador de §3.3 confirmando
   `pc_at`/`pc_csrf` en el host de `pc-portal` y ausencia total en `pc-web`.

---

## 1. Política de ramas y matriz de disparadores

Regla objetivo (debe cumplirse en `.github/workflows/ci.yml`):

- Solo un **push o merge a `Development`** puede activar el despliegue automático a producción, y únicamente después de que el job `ci-success` quede en verde.
- Los cambios en **`main` no despliegan** a producción (solo pueden ejecutar CI si se mantiene en `push.branches`).
- **`pull_request` no despliega** nunca.
- **`workflow_dispatch`** solo despliega si se selecciona la rama **`Development`** y `deploy=true`. Cualquier otra rama queda bloqueada para desplegar.
- El pipeline conserva: validaciones backend/frontend/web, compilación y publicación de imágenes Docker (tag SHA completo y `latest` como referencia), migración SQL idempotente, actualización en orden `pc-api` → `pc-portal` → `pc-web`, verificación de revisiones/health checks y rollback por imagen previa.

| Evento / rama | ¿Ejecuta CI (`backend`, `frontend`, `web`)? | ¿Ejecuta `deploy`? | Condición esperada |
| --- | --- | --- | --- |
| `push` a `Development` | Sí | **Sí**, tras `ci-success` en verde | `github.event_name == 'push' && github.ref == 'refs/heads/Development'` |
| `push` a `main` / `master` | Sí (si están en `on.push.branches`) | **No** | El job `deploy` no debe incluir `main` ni `master` |
| `pull_request` (cualquier rama) | Sí | **No** | `deploy` no tiene condición para `pull_request` |
| `workflow_dispatch` en `Development` con `deploy=true` | Sí | **Sí**, tras `ci-success` en verde | `github.event_name == 'workflow_dispatch' && github.ref == 'refs/heads/Development' && inputs.deploy == true` |
| `workflow_dispatch` en `Development` con `deploy=false` (o vacío) | Sí | **No** | `inputs.deploy` falso |
| `workflow_dispatch` en `main` con `deploy=true` | Sí | **No** | Rama distinta de `Development` bloqueada |
| `workflow_dispatch` en cualquier otra rama | Sí | **No** | Rama distinta de `Development` bloqueada |

**Hallazgo vigente en `0504ff7`:** el job `deploy` todavía usa:

```yaml
if: >-
  (github.event_name == 'push' && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development')) ||
  (github.event_name == 'workflow_dispatch' && inputs.deploy == true && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development'))
```

y la descripción del input `deploy` dice `"Desplegar a producción (solo desde main o Development)"`. **No cumple la política**; la corrección debe hacerse en un cambio autorizado y validarse antes de cualquier despliegue. No editar el workflow desde tareas de verificación ni usar `workflow_dispatch` para saltar el bloqueo.

---

## 2. Pasos del pipeline y orden de despliegue

El job `deploy` depende de `ci-success`, que depende de `backend`, `frontend` y `web`.

1. **Validaciones (jobs de CI):**
   - `backend` (`server/api`): `dotnet restore`, `dotnet build -c Release -warnaserror`, SQL Server de servicio, base de integración inicializada con `tools/sqlserver-migrate-current.sql`, `dotnet test` y artefactos de resultados.
   - `frontend` (`Portal/`): `npm ci`, `lint`, `type-check`, `test`, `build`.
   - `web` (`Web/`): `npm ci`, `lint`, `type-check`, `test`, `build`.
   - `ci-success`: falla si cualquiera de los tres jobs no terminó en `success`.
2. **Inicio del despliegue:** solo si la condición de rama/evento es la permitida (§1), con `environment: production` (revisión requerida en GitHub), `concurrency: deploy-production` y OIDC de Azure.
3. **Validación de configuración:** variables requeridas del environment (`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`, `AZURE_RESOURCE_GROUP`, `DOCKERHUB_USERNAME`, `API_APP_NAME`, `PORTAL_APP_NAME`, etc.); secreto `DOCKERHUB_TOKEN` solo en el paso de login.
4. **Resolución de imágenes y revisión previa:**
   - Tag inmutable = `GITHUB_SHA` (SHA completo del commit desplegado).
   - Imágenes objetivo: `index.docker.io/<DOCKERHUB_USERNAME>/pc-api:<SHA>`, `pc-portal:<SHA>`, `pc-web:<SHA>`.
   - `:latest` se publica solo como referencia; el despliegue usa siempre el tag SHA.
   - Se guardan las imágenes previas de las tres apps para el rollback. `pc-web` puede no tener imagen previa en el primer despliegue.
5. **Login a Docker Hub** con `--password-stdin`.
6. **Build y push de imágenes** (`linux/amd64`, Docker Hub público, sin ACR):
   - `server/api/Dockerfile` → `pc-api:<SHA>` y `:latest`.
   - `Portal/Dockerfile` → `pc-portal:<SHA>` y `:latest`.
   - `Web/Dockerfile` → `pc-web:<SHA>` y `:latest`.
7. **Migración SQL idempotente:** lee `db-connection-string` del secreto propio de Container App `pc-api` (enmascarado en logs), verifica que la base sea `coffee.dev` y aplica `tools/sqlserver-migrate-current.sql` con `azure/sql-action` antes de actualizar `pc-api`.
8. **Actualización y verificación en orden estricto:**
   1. `pc-api` → `az containerapp update --image ...` → `scripts/aca-verify-revision.sh` espera revisión `Provisioned/Succeeded`, `Running`/`RunningAtMaxScale`, `Healthy`, activa y con tráfico; smoke `/health`.
   2. `pc-portal` → actualización → verificación equivalente y smoke `/login`.
   3. `pc-web` → actualización con la imagen SHA (si la Container App no existe, el pipeline la crea con `az containerapp create` usando el mismo Environment, ingress externo `443 → 3000`, `minReplicas=0`, `maxReplicas=1`, `0.5 CPU / 1 GiB`, variables `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN`, `APP_NAME` y probes de salud) → verificación equivalente y smoke `/api/health`.
9. **Resumen del despliegue:** publica commit, tag, imágenes y comandos de rollback con las imágenes previas. Cierra sesiones al final (`docker logout`, `az logout`).

**Guardrails que el pipeline debe conservar:** sin ACR, sin Key Vault, sin Application Insights, `pc-web` con `minReplicas=0`/`maxReplicas=1`, `pc-web` nunca agregado a `Cors__AllowedOrigins` de `pc-api`, y sin recursos de pago nuevos.

---

## 3. Procedimiento de verificación post-despliegue

Ejecutar únicamente desde un **checkout limpio de `Development` sincronizado con `origin/Development`**, con el commit ya desplegado por el pipeline. No hacer push, merge, migraciones manuales ni `workflow_dispatch` para sustituir un despliegue fallido.

### 3.1 Confirmar la ejecución del workflow para el commit actual

```powershell
Set-Location C:\ProyectoCafe
git branch --show-current                     # Debe ser Development
git status --porcelain=v1                     # Debe estar vacío
git fetch origin
git rev-parse HEAD
git rev-parse origin/Development              # Deben coincidir
$Sha = (git rev-parse HEAD).Trim()

# Con GitHub CLI autenticado (solo lectura de historial/resultados):
gh run list --workflow ci.yml --branch Development --commit $Sha --limit 10
gh run view <RUN_ID> --json event,headBranch,headSha,status,conclusion,jobs,url
gh run view <RUN_ID> --log | Select-String -Pattern "IMAGE_TAG=|pc-api:|pc-portal:|pc-web:|Revisión|Smoke test|sqlserver-migrate|## Despliegue completado"
```

Debe verificarse:

- [ ] La ejecución corresponde exactamente al SHA actual de `Development`.
- [ ] `conclusion` global = `success`; jobs `backend`, `frontend`, `web`, `ci-success` y `deploy` en verde (el environment `production` debe estar aprobado por el revisor requerido; no aprobar por cuenta propia si no corresponde al procedimiento).
- [ ] Las imágenes publicadas usan el SHA completo del commit (`pc-api:<SHA>`, `pc-portal:<SHA>`, `pc-web:<SHA>`); `latest` es solo referencia.
- [ ] La migración SQL idempotente se aplicó sobre `coffee.dev` antes de actualizar `pc-api` (revisar logs sin secretos).
- [ ] El orden observado en logs es `pc-api` → `pc-portal` → `pc-web`.
- [ ] Cada `aca-verify-revision.sh` reportó revisión saludable y smoke test `200` (`/health`, `/login`, `/api/health`).
- [ ] El resumen del job `deploy` muestra las imágenes SHA y los comandos de rollback con imágenes previas.

Si el pipeline no se ejecutó, quedó `waiting`, falló o no corresponde al commit actual: **detenerse y reportar el bloqueo**; no desplegar manualmente.

### 3.2 FQDN, certificado gestionado, probes y revisiones Healthy

```powershell
$Sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$Rg  = 'rg-proyectocafe-prod'
$Env = 'cae-proyectocafe-prod'

foreach ($app in 'pc-api','pc-portal','pc-web') {
  az containerapp show --subscription $Sub -g $Rg -n $app --query "{app:'$app',fqdn:properties.configuration.ingress.fqdn,external:properties.configuration.ingress.external,targetPort:properties.configuration.ingress.targetPort,min:properties.template.scale.minReplicas,max:properties.template.scale.maxReplicas,cpu:properties.template.containers[0].resources.cpu,memory:properties.template.containers[0].resources.memory,image:properties.template.containers[0].image,probes:properties.template.containers[0].probes}" -o json
}

foreach ($app in 'pc-api','pc-portal','pc-web') {
  az containerapp revision list --subscription $Sub -g $Rg -n $app --query "[?properties.active].{app:'$app',name:name,image:properties.template.containers[0].image,provisioning:properties.provisioningState,running:properties.runningState,health:properties.healthState,traffic:properties.trafficWeight,created:properties.createdTime}" -o table
}

# Certificados/hostnames personalizados (si no hay, listas vacías; el FQDN por defecto usa certificado gestionado por ACA):
az containerapp env certificate list --subscription $Sub -g $Rg -n $Env -o table
az containerapp hostname list --subscription $Sub -g $Rg -n pc-web -o table

# Inspección TLS real del FQDN (PowerShell/.NET):
$hosts = 'pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io','pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io','pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io'
foreach ($h in $hosts) {
  $tcp = [System.Net.Sockets.TcpClient]::new($h,443)
  $ssl = [System.Net.Security.SslStream]::new($tcp.GetStream(),$false,{param($s,$c,$ch,$e) $true})
  $ssl.AuthenticateAsClient($h)
  $cert = [System.Security.Cryptography.X509Certificates.X509Certificate2]$ssl.RemoteCertificate
  "$h | subject=$($cert.Subject) | issuer=$($cert.Issuer) | notAfter=$($cert.NotAfter.ToUniversalTime().ToString('o'))"
  $ssl.Dispose(); $tcp.Dispose()
}
```

Criterios esperados:

- `pc-api`, `pc-portal`, `pc-web` con FQDN externo, revisión activa `Healthy` y tráfico `100`; imagen de la revisión = `...:<SHA_actual>` en las tres apps.
- `pc-web` con `min=0`, `max=1`, `0.5 CPU / 1Gi`; probes startup TCP `3000` y liveness/readiness HTTP `GET /api/health` en `3000` (o los probes equivalentes ya definidos en la configuración vigente).
- Certificado válido para el FQDN (gestionado por ACA; en la verificación vigente `CN=orangemushroom-7496c01d.centralus.azurecontainerapps.io`, emisor Microsoft TLS G2 RSA CA OCSP 16, vigente hasta `2027-03-16`; si hay dominio personalizado, hostname `Secured` y certificado gestionado `Succeeded`).

### 3.3 Health checks y CORS / aislamiento de sesión

```powershell
$ApiUrl    = 'https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io'
$PortalUrl = 'https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io'
$WebUrl    = 'https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io'

curl.exe -sS -o NUL -w "API /health -> %{http_code} (%{time_total}s)`n" --max-time 180 "$ApiUrl/health"
curl.exe -sS -o NUL -w "API /health/ready -> %{http_code} (%{time_total}s)`n" --max-time 180 "$ApiUrl/health/ready"
curl.exe -sS -o NUL -w "Portal /login -> %{http_code} (%{time_total}s)`n" --max-time 180 "$PortalUrl/login"
curl.exe -sS -o NUL -w "Web /api/health -> %{http_code} (%{time_total}s)`n" --max-time 180 "$WebUrl/api/health"

# Allowlist CORS global de pc-api: SOLO el origen exacto de pc-portal.
$api = az containerapp show --subscription $Sub -g $Rg -n pc-api -o json | ConvertFrom-Json
$api.properties.template.containers[0].env | Where-Object { $_.name -like 'Cors__AllowedOrigins*' } | Format-Table name,value

# Config de cookies de administración (debe permitir aislamiento respecto del dominio público):
$api.properties.template.containers[0].env | Where-Object { $_.name -like 'Auth__Cookie*' } | Format-Table name,value

# Preflight desde el origen público de pc-web contra un endpoint administrativo:
# NO debe devolver Access-Control-Allow-Origin.
curl.exe -sS -i -X OPTIONS --max-time 120 "$ApiUrl/api/v1/auth/login" `
  -H "Origin: $WebUrl" `
  -H "Access-Control-Request-Method: POST" `
  -H "Access-Control-Request-Headers: content-type"

# Cabeceras de la web pública: sin ACAO, sin Set-Cookie de administración.
curl.exe -sS -D - -o NUL --max-time 180 "$WebUrl/" | Select-String -Pattern 'HTTP/|access-control|set-cookie|referrer-policy|strict-transport-security|content-security-policy|x-frame'
```

Resultado esperado:

- Health checks `200` (el primer acceso puede tardar por cold start de Container Apps + auto-pausa de SQL; usar timeout amplio y medir).
- `Cors__AllowedOrigins__*` contiene únicamente `https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io`; no existe ningún índice con `pc-web`.
- Preflight administrativo con `Origin` de `pc-web` sin `Access-Control-Allow-Origin` (y sin `Access-Control-Allow-Credentials`).
- `pc-web` no emite cabeceras CORS ni `Set-Cookie` de sesión administrativa.
- **Cookies admin aisladas:** `Auth__Cookie__Domain` no debe ser un dominio padre compartido con `pc-web`. El código de CORR-02 (BFF same-origin en Portal + cookies host-only) y la plantilla Bicep ya lo garantizan; en producción debe retirarse `Auth__Cookie__Domain` en CORR-04 (ver §0.1) y confirmar en navegador que `pc_at`/`pc_csrf` no llegan a `pc-web` y que el Portal funciona con cookies host-only. Hasta completar esa activación, la configuración compartida observada sigue siendo bloqueo de seguridad.

**Comprobación en navegador (obligatoria, perfil limpio/incógnito):**

1. Abrir `$WebUrl/` con DevTools → **Network** y **Application → Cookies**.
2. Navegar por `/`, `/historias`, `/tienda`, abrir ficha y añadir al carrito.
3. Confirmar que las peticiones de navegador van solo a `pc-web` (route handlers BFF `/api/public/...`), nunca directamente a `pc-api`.
4. En **Application → Cookies** para el dominio de `pc-web`, confirmar que **no** existen `pc_at` ni `pc_csrf`; en los request headers de las peticiones a `pc-web`, confirmar que no se envían esas cookies.
5. Repetir la comprobación después de iniciar sesión en `pc-portal` en el mismo perfil (si llegan `pc_at`/`pc_csrf` a `pc-web`, es **bloqueo de seguridad**; requiere cambio aprobado de configuración/aislamiento de dominio).
6. Confirmar que el HTML/JS de `pc-web` no expone `PC_WEB_API_URL` ni valores de configuración administrativa.

### 3.4 Smoke test E2E de producción

Los datos de prueba deben ser **identificables** y no usar datos reales de clientes. No crear usuarios, no usar correos reales y no dejar pedidos de prueba activos.

```powershell
# 1) Páginas públicas (incluye cold start; timeout amplio en la primera petición)
$rutas = @('/', '/origen', '/historias', '/tienda', '/legal/privacidad', '/sitemap.xml', '/robots.txt')
foreach ($r in $rutas) {
  curl.exe -sS -o NUL -L --max-time 180 -w "$r -> %{http_code} (%{time_total}s)`n" "$WebUrl$r"
}

# 2) Obtener un producto publicado y una historia publicada (lectura pública)
$catalogo = Invoke-RestMethod -Uri "$ApiUrl/api/public/v1/products" -TimeoutSec 180
$producto = $catalogo.items | Where-Object { $_.variantes | Where-Object { $_.activo -and $_.stockPublico -gt 0 } } | Select-Object -First 1
$historias = Invoke-RestMethod -Uri "$ApiUrl/api/public/v1/stories" -TimeoutSec 180
$historia = $historias.items | Select-Object -First 1

if (-not $producto) { throw 'No hay producto publicado con stock para el smoke test.' }
if (-not $historias.items) { throw 'No hay historia publicada para el smoke test.' }

curl.exe -sS -o NUL -L --max-time 180 -w "producto -> %{http_code}`n" "$WebUrl/tienda/$($producto.slug)"
curl.exe -sS -o NUL -L --max-time 180 -w "historia -> %{http_code}`n" "$WebUrl/historias/$($historia.slug)"
```

> **Estado actual:** `products` y `stories` devuelven `total: 0`; este bloqueo impide continuar con el pedido identificable hasta que exista contenido publicado en producción.

**Pedido de prueba identificable** (se crea a través del BFF de `pc-web`; el backend recalcula precios y descuenta stock):

```powershell
$variante = $producto.variantes | Where-Object { $_.activo -and $_.stockPublico -gt 0 } | Select-Object -First 1
$marca = "SMOKE-FASE7-" + (Get-Date -Format 'yyyyMMdd-HHmmss')
$idem  = [guid]::NewGuid().ToString('N')

$pedido = @{
  items = @(
    @{
      productoSlug       = $producto.slug
      presentacionGramos = $variante.presentacionGramos
      molienda           = $variante.molienda
      cantidad           = 1
    }
  )
  clienteNombre    = "PRUEBA SMOKE FASE 7 - NO PROCESAR"
  clienteEmail     = "smoke-fase7@example.invalid"
  clienteTelefono  = "3000000000"
  metodoEntrega    = 'Recogida'
  metodoPago       = 'Contraentrega'
  notas            = "$marca - pedido de verificacion, cancelar en Portal"
  aceptaHabeasData = $true
  honeypot         = ''
} | ConvertTo-Json -Depth 6

if (-not (Invoke-RestMethod -Uri "$ApiUrl/api/public/v1/site" -TimeoutSec 180).habilitarRecogida) {
  throw 'Recogida no está habilitada; ajustar el smoke a Envio con dirección de prueba y no usar datos reales.'
}

$creado = Invoke-RestMethod -Method Post -Uri "$WebUrl/api/public/orders" `
  -Headers @{ 'Idempotency-Key' = $idem } `
  -ContentType 'application/json' -Body $pedido -TimeoutSec 180

$creado | Select-Object codigoPublico, estado, estadoPago, moneda, subtotal, envio, total
$code  = $creado.codigoPublico
$token = $creado.tokenConsulta

# Consulta del pedido por BFF con token en cabecera (nunca en URL):
$consulta = Invoke-RestMethod -Uri "$WebUrl/api/public/orders/$code" `
  -Headers @{ 'X-Order-Token' = $token } -TimeoutSec 180
$consulta | Select-Object codigoPublico, estado, estadoPago, total

# Página pública de seguimiento:
curl.exe -sS -o NUL -L -w "pedido -> %{http_code}`n" "$WebUrl/pedido/$code"
```

Verificar además:

- [ ] `POST /api/public/orders` responde con `codigoPublico`, `tokenConsulta` y totales en COP; el reintento con la misma `Idempotency-Key` no duplica el pedido.
- [ ] El pedido aparece en Portal `/web/pedidos` con la marca `SMOKE-FASE7-...`.
- [ ] **Limpieza:** desde Portal `/web/pedidos`, cambiar el pedido de prueba a estado `Cancelado` para liberar el stock reservado. Si no se puede cancelar, registrar el código y reportarlo; no dejarlo como pedido pendiente.
- [ ] El token de consulta no aparece en la URL, en logs ni en enlaces `wa.me`.
- [ ] No hay peticiones del navegador público directamente a `pc-api` ni cabeceras `Cookie`/`Authorization` en las llamadas del BFF.

**Cold start:** medir el primer acceso tras inactividad (`curl -w "%{time_total}"` o DevTools) a `/api/health`, `/` y `/health/ready`; documentar tiempos reales. Es esperable que el primer acceso sea lento por `minReplicas=0` + auto-pausa de SQL; no cambiar réplicas para “mejorar” esto sin aprobación. Referencia medida el 23/12/2026: `/login` 20.4 s; `/health` 0.59 s; `/api/health` 0.42 s (con réplicas ya despiertas).

---

## 4. Verificación de costos, logs e inventario

Todas las consultas son de solo lectura. No habilitar Application Insights, diagnostic settings, alertas de Azure Monitor ni recursos adicionales.

### 4.1 Inventario sin recursos de pago no aprobados

```powershell
$Sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$Rg  = 'rg-proyectocafe-prod'

# Inventario completo de la suscripción (incluye RG AzureSql donde vive coffee.dev):
az resource list --subscription $Sub --query "[].{name:name,type:type,rg:resourceGroup,location:location}" -o table

# Inventario por RG:
az resource list --subscription $Sub -g $Rg --query "[].{name:name,type:type,location:location}" -o table
az resource list --subscription $Sub -g AzureSql --query "[].{name:name,type:type,location:location}" -o table

# Búsqueda de tipos potencialmente facturables:
az resource list --subscription $Sub --query "[?contains(type,'microsoft.insights') || contains(type,'microsoft.security') || contains(type,'microsoft.cdn') || contains(type,'microsoft.containerregistry') || contains(type,'microsoft.cache') || contains(type,'microsoft.web') || contains(type,'microsoft.logic')].{name:name,type:type,rg:resourceGroup}" -o table
```

Criterios: solo los recursos esperados (`databasesqlcoffee` con `master` y `coffee.dev` en RG `AzureSql`; `log-proyectocafe-prod`, `cae-proyectocafe-prod`, `pc-api`, `pc-portal`, `pc-web`, `storagecoffedev` en RG `rg-proyectocafe-prod`). No deben existir ACR, Key Vault, Application Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Private Endpoints ni Azure SQL adicional **activos**. En la verificación del 23/12/2026 el inventario activo cumple; las bases `proyectcoffee.dev` y `proyectcoffee.dev_backup_20261201` figuran como eliminadas (ver costos abajo).

### 4.2 Cost Management y presupuesto

```powershell
$Sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$costBody = @{
  type = 'ActualCost'
  timeframe = 'MonthToDate'
  dataset = @{
    granularity = 'None'
    aggregation = @{ totalCost = @{ function = 'Sum'; name = 'PreTaxCost' } }
    grouping = @(
      @{ type = 'Dimension'; name = 'ResourceType' }
      @{ type = 'Dimension'; name = 'ResourceId' }
    )
  }
} | ConvertTo-Json -Depth 8
$bodyFile = Join-Path $env:TEMP 'cost-query.json'
$costBody | Set-Content -Path $bodyFile -Encoding UTF8

# Suscripción (incluye todos los RG):
az rest --method post `
  --url "https://management.azure.com/subscriptions/$Sub/providers/Microsoft.CostManagement/query?api-version=2023-11-01" `
  --body "@$bodyFile" -o json

# Por RG (rg-proyectocafe-prod y AzureSql):
az rest --method post `
  --url "https://management.azure.com/subscriptions/$Sub/resourceGroups/$Rg/providers/Microsoft.CostManagement/query?api-version=2023-11-01" `
  --body "@$bodyFile" -o json
az rest --method post `
  --url "https://management.azure.com/subscriptions/$Sub/resourceGroups/AzureSql/providers/Microsoft.CostManagement/query?api-version=2023-11-01" `
  --body "@$bodyFile" -o json
Remove-Item $bodyFile

# Presupuesto y notificaciones (ámbito RG rg-proyectocafe-prod):
az rest --method get `
  --url "https://management.azure.com/subscriptions/$Sub/resourceGroups/$Rg/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-prod?api-version=2023-05-01" -o json
```

Revisar en **Cost Management → Análisis de costos** (suscripción, RG `rg-proyectocafe-prod` y RG `AzureSql`):

- **Container Apps:** consumo combinado de `pc-api`, `pc-portal` y `pc-web` contra la concesión gratuita compartida por suscripción (`180 000 vCPU-s`, `360 000 GiB-s`, `2 000 000` solicitudes/mes). Con `pc-web` en `0.5 CPU / 1 GiB`, `minReplicas=0`, `maxReplicas=1`, confirmar que el consumo permanece dentro de la concesión y que no hay cargos nuevos (en la consulta del 23/12/2026 no aparecen cargos de Container Apps).
- **Log Analytics:** `0.1 GB/día` de cuota diaria y franquicia de `5 GB/mes` por cuenta de facturación; sin Application Insights ni diagnostic settings de Storage. En la consulta del 23/12/2026 el costo es USD 0.00 y `dataIngestionStatus=RespectQuota`.
- **`storagecoffedev`:** operaciones/transacciones y egress; egress gratuito ~100 GB/mes a nivel de suscripción. Costo actual ~USD 0.00001; `UsedCapacity` 374 bytes; sin features de pago.
- **Azure SQL:** `coffee.dev` dentro de la oferta gratuita (`100 000 vCore-s/mes`, `32 GB` datos/backup), costo USD 0.00 en la consulta del 23/12/2026. **Hallazgo:** el RG `AzureSql` muestra USD 37.258 en el mes en curso por las bases **eliminadas** `proyectcoffee.dev` (USD 36.411) y `proyectcoffee.dev_backup_20261201` (USD 0.847) — gasto histórico del mes, no recursos activos; coordinar con el owner. **Nota de gobernanza:** el presupuesto `presupuesto-proyectocafe-prod` está limitado al RG `rg-proyectocafe-prod` (gasto actual USD 2.857 del ACR retirado; avisos 60/80/100 % activos), por lo que no incluye los costos del RG `AzureSql`. No ampliar ni crear presupuestos/alertas sin aprobación; reportar la brecha.
- **Histórico:** `microsoft.containerregistry/registries` ~USD 2.857 en RG `rg-proyectocafe-prod` corresponde al ACR retirado antes de Fase 2; no es un recurso nuevo. Cualquier cargo nuevo de ACR, Storage distinto, Container Apps fuera de concesión, Log Analytics o SQL es bloqueo.

Las alertas de Log Analytics y Storage siguen **pendientes por política $0** (posible cargo de Azure Monitor); ver [`ALERTAS-COSTOS-PENDIENTES.md`](ALERTAS-COSTOS-PENDIENTES.md). No crearlas sin aprobación explícita.

### 4.3 Log Analytics: configuración y consumo

```powershell
az monitor log-analytics workspace show --subscription $Sub -g $Rg -n log-proyectocafe-prod `
  --query "{sku:sku.name,retention:retentionInDays,quota:workspaceCapping,publicIngestion:publicNetworkAccessForIngestion,publicQuery:publicNetworkAccessForQuery}" -o json

$ws = az monitor log-analytics workspace show --subscription $Sub -g $Rg -n log-proyectocafe-prod --query customerId -o tsv
$body = '{"query":"Usage | where TimeGenerated > ago(30d) | summarize MB=round(sum(Quantity),2) by DataType"}'
az rest --method post --resource https://api.loganalytics.io `
  --url "https://api.loganalytics.io/v1/workspaces/$ws/query" --body $body -o json

az monitor log-analytics workspace show --subscription $Sub -g $Rg -n log-proyectocafe-prod `
  --query "{appLogs:properties.appLogsConfiguration}" -o json
az containerapp env show --subscription $Sub -g $Rg -n cae-proyectocafe-prod `
  --query "{appLogs:properties.appLogsConfiguration,destination:properties.appLogsConfiguration.destination,workspace:properties.appLogsConfiguration.logAnalyticsConfiguration.customerId}" -o json
```

Criterios: SKU `PerGB2018`, retención 30 días, `dailyQuotaGb=0.1`, `dataIngestionStatus=RespectQuota`; consumo diario por debajo de `0.1 GB`; sin Application Insights ni diagnostic settings. En la verificación del 23/12/2026 la API de consulta devolvió `tables: []` tanto para `Usage` como para `ContainerAppConsoleLogs_CL`; confirmar en el portal de Azure Monitor cuando haya ingestión antes de dar por válida la ausencia de PII/secretos por KQL.

### 4.4 Storage `storagecoffedev`: operaciones y egress

```powershell
az storage account show --subscription $Sub -g $Rg -n storagecoffedev `
  --query "{name:name,kind:kind,sku:sku.name,tier:accessTier,allowSharedKeyAccess:allowSharedKeyAccess,allowBlobPublicAccess:allowBlobPublicAccess,minimumTlsVersion:minimumTlsVersion,enableHttpsTrafficOnly:enableHttpsTrafficOnly}" -o json

az storage account blob-service-properties show -n storagecoffedev -g $Rg --subscription $Sub `
  --query "{versioning:isVersioningEnabled,deleteRetention:deleteRetentionPolicy,containerDeleteRetention:containerDeleteRetentionPolicy,staticWebsite:staticWebsite,cors:cors}" -o json

az storage container list --account-name storagecoffedev --auth-mode login --subscription $Sub `
  --query "[].{name:name,publicAccess:properties.publicAccess}" -o table

az storage account management-policy show --account-name storagecoffedev -g $Rg --subscription $Sub `
  --query "policy.rules[].{name:name,enabled:enabled,prefix:definition.filters.prefixMatch,days:definition.actions.baseBlob.delete.daysAfterModificationGreaterThan}" -o json

$storageId = az storage account show --subscription $Sub -g $Rg -n storagecoffedev --query id -o tsv
foreach ($metric in 'UsedCapacity','Transactions','Egress','Ingress') {
  az monitor metrics list --subscription $Sub --resource $storageId --metric $metric --interval PT24H --aggregation Total -o json
}

# Diagnóstico y features prohibidas:
az monitor diagnostic-settings list --resource $storageId --subscription $Sub -o json
```

Criterios verificados: `StorageV2`, `Standard_LRS`, `Hot`, TLS 1.2, HTTPS only, `allowSharedKeyAccess=false`, `allowBlobPublicAccess=true` (solo para permitir `publicAccess: blob` en `web-media`); único contenedor `web-media` con acceso `blob` (lectura pública sin listado); sin versionado, sin snapshots, sin soft delete (`enabled: false`), sin static website, sin CORS, sin diagnostic settings ni Defender; lifecycle activo para `tmp/` (1 día), `orphans/` (7 días) y `obsolete/` (7 días). Revisar operaciones/egress en el portal si la métrica no devuelve datos (en la consulta del 23/12/2026 `Transactions`/`Egress`/`Ingress` devolvieron series vacías y `UsedCapacity` = 374 bytes).

### 4.5 Azure SQL: límites de la oferta gratuita

```powershell
az sql db show --subscription $Sub -g AzureSql -s databasesqlcoffee -n coffee.dev `
  --query "{name:name,status:status,sku:sku.name,tier:sku.tier,capacity:sku.capacity,maxSizeBytes:maxSizeBytes,zoneRedundant:zoneRedundant,autoPauseDelay:autoPauseDelay,useFreeLimit:useFreeLimit,freeLimit:freeLimitExhaustionBehavior,backupRedundancy:requestedBackupStorageRedundancy}" -o json

az sql db list --subscription $Sub -g AzureSql -s databasesqlcoffee -o table
az sql db list-deleted --subscription $Sub -g AzureSql -s databasesqlcoffee -o table

$dbId = az sql db show --subscription $Sub -g AzureSql -s databasesqlcoffee -n coffee.dev --query id -o tsv
az monitor metrics list --subscription $Sub --resource $dbId --metric 'cpu_percent' --interval PT1H --aggregation Average -o json
az monitor metrics list --subscription $Sub --resource $dbId --metric 'storage' --interval PT1H --aggregation Maximum -o json
```

Verificado el 23/12/2026: `coffee.dev` es `GP_S_Gen5`, capacidad 2, `useFreeLimit=true`, `freeLimit=AutoPause`, `autoPauseDelay=60`, `maxSizeBytes=34359738368` (32 GiB), `zoneRedundant=false`, `backupRedundancy=Local`; CPU media ~0.026 %, almacenamiento ~31.3 MB. Sin servidor/base/copia adicional activa. **Mantener** el consumo mensual dentro de `100 000 vCore-s/mes` y `32 GB` de datos/backup; no escalar de tier ni crear bases/copias sin aprobación. Las bases eliminadas del RG `AzureSql` aparecen en `list-deleted` y en el gasto histórico del mes (ver §4.2).

### 4.6 Ausencia de secretos/PII en logs

```powershell
$ws = az monitor log-analytics workspace show --subscription $Sub -g $Rg -n log-proyectocafe-prod --query customerId -o tsv
$kusto = @'
ContainerAppConsoleLogs_CL
| where TimeGenerated > ago(7d)
| where Log_s matches regex @"(?i)(password|passwd|pwd|secret|token|bearer|authorization|connection string|Server=tcp|User ID=|AccountKey=|SharedAccessSignature|pc_at|pc_csrf|X-Order-Token)"
| project TimeGenerated, ContainerAppName_s, RevisionName_s, Log_s
| take 100
'@
$body = @{ query = $kusto } | ConvertTo-Json
az rest --method post --resource https://api.loganalytics.io `
  --url "https://api.loganalytics.io/v1/workspaces/$ws/query" --body $body -o json

# Últimas líneas en vivo por app (revisar sin volcar secretos/PII a tickets o chat):
foreach ($app in 'pc-api','pc-portal','pc-web') {
  az containerapp logs show --subscription $Sub -g $Rg -n $app --tail 100 --format text
}

# Variables/secretos de pc-api (solo nombres/referencias, no imprimir valores sensibles):
$api = az containerapp show --subscription $Sub -g $Rg -n pc-api -o json | ConvertFrom-Json
$api.properties.template.containers[0].env | Select-Object name,secretRef,value
az containerapp secret list --subscription $Sub -g $Rg -n pc-api --query "[].name" -o table
```

Criterios: ningún log contiene contraseñas, cadenas de conexión, tokens, cabeceras de autorización, cookies `pc_at`/`pc_csrf`, tokens de consulta ni PII de clientes. Secretos de `pc-api`: solo `db-connection-string` y `jwt-signing-key` referenciados con `secretRef`; sin `storage-connection-string` ni valores en texto plano; `storagecoffedev` con `allowSharedKeyAccess=false`. En la verificación del 23/12/2026 la consulta KQL devolvió `tables: []` (sin filas; repetir cuando haya datos) y la revisión de las últimas 100 líneas por app no mostró coincidencias de secretos/PII (solo eventos de autenticación fallida en `pc-api`). No volcar valores de secretos ni logs completos con PII.

---

## 5. Rollback por imagen previa

El pipeline guarda las imágenes previas antes de actualizar y las imprime en el resumen del job `deploy`. El rollback por imagen **no revierte migraciones SQL** por sí solo. Las migraciones son idempotentes/aditivas, pero si una versión anterior es incompatible con el esquema aplicado o hay datos nuevos que deban recuperarse, se requiere backup verificado/restauración con aprobación explícita.

Pasos (solo tras decisión de rollback aprobada; no ejecutar como parte de esta verificación):

1. Obtener las imágenes previas del resumen del workflow o consultar el historial de revisiones:

```powershell
az containerapp revision list --subscription $Sub -g $Rg -n pc-api `
  --query "[].{name:name,image:properties.template.containers[0].image,created:properties.createdTime,active:properties.active,health:properties.healthState}" -o table
# Repetir para pc-portal y pc-web.
```

2. Si la imagen anterior está identificada, actualizar en orden que preserve compatibilidad de API/Portal/Web (normalmente `pc-web` → `pc-portal` → `pc-api`, o el orden inverso al despliegue; coordinar para no dejar el Portal/Web llamando a una API incompatible):

```powershell
az containerapp update --subscription $Sub -g $Rg -n pc-web --image "<imagen-previa-pc-web>"
# Luego pc-portal y pc-api si corresponde, con sus imágenes previas.
```

3. Verificar cada revisión con el script del CI y smoke tests:

```bash
bash scripts/aca-verify-revision.sh \
  --app pc-web --resource-group rg-proyectocafe-prod \
  --image "<imagen-previa-pc-web>" --label Web \
  --path /api/health --url "https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io"
```

Para un primer despliegue de `pc-web` sin imagen previa: el rollback es retirar la publicación de `pc-web` solo con aprobación (no usar `--mode Complete` ni borrar recursos compartidos; idealmente desactivar tráfico/revisión o eliminar únicamente la Container App `pc-web` creada en ese despliegue, verificando antes que no tenga otros recursos asociados). Nunca recrear ACR/Key Vault ni hacer `--mode Complete` sobre el resource group.

**Si se requiere revertir datos/esquema:** detener el tráfico, usar un backup verificado (§6) y restaurar según aprobación; no ejecutar migraciones `Down` de EF ni scripts destructivos en producción.

---

## 6. Backup verificado sin costo (procedimiento pendiente de aprobación)

**Regla:** no crear Azure SQL adicional, servidores, bases, copias (`az sql db copy`), ni exportar a Storage sin confirmar antes que no genere cargos/recursos facturables. No ejecutar ningún backup durante una tarea bloqueada. Antes de ejecutar un backup real, confirmar con FinOps/owner que el método elegido no crea recursos facturables y que el volumen de egress es aceptable.

Opciones seguras sin recursos facturables nuevos:

1. **Exportación local `.bacpac` con `SqlPackage` (recomendada para verificación sin crear recursos Azure):**
   - `SqlPackage` es una herramienta cliente gratuita que escribe el archivo `.bacpac` en el disco local; no crea bases, servidores, storage ni recursos en Azure.
   - Confirmar antes: `SqlPackage` instalado localmente, archivo destino fuera del repositorio y del historial de git, y que no se usa `az sql db export` (que requiere Storage y operaciones de escritura).
   - Obtener la cadena de conexión desde el secreto de `pc-api` sin mostrarla ni guardarla en el historial; pasarla por variable de entorno o solicitud interactiva (no por argumento de línea de comandos visible). Confirmar que apunta a `coffee.dev` en `databasesqlcoffee.database.windows.net`.
   - Ejecutar `sqlpackage /Action:Export /SourceConnectionString:"<cadena-no-impresa>" /TargetFile:"<ruta-local>\coffee.dev-pre-fase7.bacpac"` (o autenticación interactiva de Entra ID si está disponible).
   - Verificar el archivo local (tamaño, fecha, hash SHA-256) y restaurar en un **SQL Server local/contenedor de desarrollo**, nunca en Azure SQL adicional, para comprobar que abre y que contiene las tablas del esquema `Web`.
   - Registrar en el log de despliegue: fecha/hora UTC, ruta local, hash, resultado de la verificación de restauración local y responsable. No versionar el `.bacpac` ni incluir datos personales en repositorios/tickets.

2. **Backup lógico local con `sqlcmd`/`bcp` (alternativa):** exportar esquema y datos a archivos locales fuera del repo, verificar restauración en SQL Server local/contenedor. No usar `BACKUP DATABASE ... TO URL` ni `az sql db export` sin aprobación.

3. **Backups automáticos de Azure SQL:** la oferta gratuita incluye hasta `32 GB` de backup; consultar en el portal que el consumo esté dentro del límite. **No** probar `Restore`/point-in-time restore en producción porque crea una base nueva (recurso adicional, posible cargo/cuota) y está prohibido por esta tarea; cualquier restauración requiere aprobación explícita y coordinar con el owner.

No hacer: `az sql db copy`, crear base de ensayo en Azure SQL, exportar a una cuenta de Storage nueva, habilitar versionado/snapshots/soft delete de Storage para backups, ni escalar el tier de SQL para respaldar.

---

## 7. Procedimiento ante fallos o bloqueos

1. **Si el árbol no está limpio, la rama no es `Development` o no está sincronizada con `origin/Development`:** no ejecutar verificaciones dependientes del commit ni acciones Azure/GitHub; no cambiar de rama, no hacer stash/reset/checkout, no forzar push. Documentar el bloqueo en `DOCS/WEB/` y esperar a que el responsable confirme el commit.
2. **Si `ci.yml` no cumple la política de ramas** (por ejemplo, permite desplegar desde `main` o `workflow_dispatch` desde otra rama): reportar como bloqueo y acción pendiente; no editar el workflow desde esta tarea ni ejecutar despliegues. La corrección se hace en un cambio autorizado y debe validarse en revisión.
3. **Si el pipeline del commit no se ejecutó, quedó `waiting`, falló o es de otro commit:** no sustituirlo por un despliegue manual (`az containerapp update/create/delete`), ni por migración SQL manual, ni por `docker push`, ni por `workflow_dispatch` desde fuera de `Development`. Reportar el run con enlace/ID y logs relevantes (sin secretos) y esperar corrección en `Development`. Si el job está `waiting` por revisión requerida del environment `production`, no aprobarlo como sustituto de la corrección; documentar el estado y escalar al revisor autorizado.
4. **Si una revisión queda `Unhealthy` o el smoke falla:** no escalar recursos ni cambiar configuración de pago. Revisar logs de la revisión (sin volcar secretos/PII), aplicar rollback por imagen previa solo con aprobación si corresponde, y registrar el incidente. Si la falla es de esquema SQL, detenerse y evaluar backup/restauración con aprobación; no ejecutar `Down` ni scripts destructivos.
5. **Si falla el preflight CORS, se detectan cookies admin en `pc-web` o `Auth__Cookie__Domain` comparte el dominio padre con `pc-web`:** tratar como bloqueo de seguridad; no agregar `pc-web` a la allowlist CORS de `pc-api`, no relajar cookies, no continuar con la promoción. Documentar la configuración exacta observada y escalar para corrección.
6. **Si se crea o detecta un recurso de pago no aprobado (o costos fuera del presupuesto):** detener el despliegue, no seguir tocando Azure, reportar el recurso/ID y coordinar su eliminación con el responsable (sin borrar recursos compartidos por error). Revisar también costos en RG distintos al del presupuesto (caso RG `AzureSql`).
7. **Si no hay credenciales/permisos de Azure o acceso al historial de Actions:** no inventar ejecuciones ni resultados. Entregar el runbook, los comandos exactos y el estado “pendiente de verificación” con la lista de comprobaciones bloqueadas.
8. **Si el catálogo público está vacío en producción:** no inventar pedidos ni forzar productos de prueba sin autorización; reportar que no se puede ejecutar el smoke E2E de producto/historia/pedido y coordinar la publicación de contenido con el equipo del Portal.

**Qué no hacer nunca en esta fase:**

- No desplegar manualmente fuera del pipeline.
- No ejecutar `az containerapp update/create/delete`, migraciones SQL manuales, `docker push` ni `workflow_dispatch` para desplegar.
- No crear o habilitar ACR, Key Vault, Application Insights, Front Door/CDN, WAF, Redis, Azure DNS, ACS Email/SMS, Logic Apps/Functions, Container Apps Jobs, Defender for Storage, diagnostic settings, private endpoints, réplicas dedicadas ni Azure SQL adicional/copias.
- No cambiar `minReplicas`/`maxReplicas` de `pc-web` (`0/1`) ni el tier de SQL sin aprobación.
- No hacer commit, push, PR, cambio de rama, stash, reset ni checkout en esta tarea.
- No modificar código de aplicación, infraestructura ni workflows fuera del alcance documental autorizado.

---

## 8. Dominio personalizado + certificado gestionado (opcional, no ejecutar)

Solo ejecutar con **instrucción explícita** del negocio. Por defecto se usa el FQDN de Azure con certificado gestionado por ACA (gratuito); la verificación actual usa solo ese FQDN. Si se decide dominio propio:

- Usar DNS **fuera de Azure** o una zona ya existente; crear Azure DNS requiere aprobación por costo. No usar CDN/Front Door.
- El certificado gestionado de ACA es gratuito, pero el CNAME debe apuntar **directamente** al FQDN de la Container App (sin proxy naranja de Cloudflare ni CNAME intermedio); el TXT `asuid.<host>` debe existir para la validación.
- Mantener el dominio público (`pc-web`) **aislado del dominio registrable del Portal/API de administración** para que las cookies `pc_at`/`pc_csrf` no se compartan. Con la Vía A de CORR-02 las cookies admin ya son host-only del host de `pc-portal` (independientes del dominio público) y no se debe reactivar `Auth__Cookie__Domain` con el dominio padre común.
- Pasos de referencia (no ejecutar en esta tarea):
  1. Agregar hostname a `pc-web` y obtener FQDN objetivo y `customDomainVerificationId`:
     ```powershell
     az containerapp hostname add -n pc-web -g rg-proyectocafe-prod --hostname web.<dominio>
     az containerapp show -n pc-web -g rg-proyectocafe-prod `
       --query "{fqdn:properties.configuration.ingress.fqdn,txt:properties.customDomainVerificationId}" -o json
     ```
  2. Crear en el proveedor DNS externo (o zona existente) un `CNAME` `web` → FQDN de `pc-web` y un `TXT` `asuid.web` → `customDomainVerificationId`. Esperar propagación (`Resolve-DnsName web.<dominio> -Type CNAME`, `Resolve-DnsName asuid.web.<dominio> -Type TXT`).
  3. Enlazar hostname con certificado gestionado:
     ```powershell
     az containerapp hostname bind -n pc-web -g rg-proyectocafe-prod `
       --hostname web.<dominio> --environment cae-proyectocafe-prod --validation-method CNAME
     az containerapp hostname list -n pc-web -g rg-proyectocafe-prod -o table
     az containerapp env certificate list -n cae-proyectocafe-prod -g rg-proyectocafe-prod -o table
     ```
     Confirmar hostname `Secured` y certificado gestionado `Succeeded`.
  4. Actualizar variables de runtime de `pc-web` (crea nueva revisión; no cambia la imagen):
     - `PC_WEB_PUBLIC_ORIGIN=https://web.<dominio>`
     - `PC_WEB_API_URL` sigue apuntando a la URL de `pc-api` (no se agrega `pc-web` a CORS de `pc-api`).
     - Verificar health checks y smoke E2E con el nuevo dominio; verificar de nuevo que el navegador en el dominio público no recibe CORS administrativo ni envía `pc_at`/`pc_csrf`.
  5. Registrar en el runbook de operación los cambios de DNS, URLs y revisión; no modificar `Cors__AllowedOrigins` ni reactivar `Auth__Cookie__Domain` con un dominio padre compartido con `pc-web` (la Vía A mantiene las cookies host-only en el host de `pc-portal`).

---

## 9. Checklist de cierre de Fase 7 (estado 23/12/2026)

- [x] Working tree limpio en `Development` sincronizado con `origin/Development` (`0504ff7…`).
- [ ] `ci.yml` corregido para desplegar solo desde `Development` (push o `workflow_dispatch` con `deploy=true`); `main` y otras ramas bloqueadas. **Pendiente** (sigue permitiendo `main`).
- [ ] Ejecución del workflow del SHA actual en verde y desplegada, con imágenes `<SHA>`, migración aplicada, orden `pc-api` → `pc-portal` → `pc-web` y revisiones Healthy. **Bloqueado**: run `51239279571` con deploy `waiting`; producción sigue en `603cd1d…` y su run `51232991195` falló en `Deploy pc-web image`.
- [x] FQDN, certificado gestionado vigente (`hasta 2027-03-16`), probes/estado Healthy de las tres apps verificados (sobre imagen `603cd1d…`; repetir tras despliegue válido).
- [x] CORS de `pc-api` solo con `pc-portal`; preflight desde `pc-web` sin `Access-Control-Allow-Origin`; `pc-web` sin cabeceras CORS ni `Set-Cookie`.
- [ ] Navegador en `pc-web` sin cookies `pc_at`/`pc_csrf` ni llamadas directas a `pc-api`. **Pendiente de activación en CORR-04**: CORR-02 dejó listo el BFF same-origin del Portal, las cookies host-only y la infraestructura sin `Auth__Cookie__Domain`; falta desplegar por pipeline y retirar la variable compartida en `pc-api` según §0.1, y verificarlo en navegador.
- [ ] Smoke E2E real en producción (home, historia, tienda, pedido identificable, health checks, cold start) ejecutado y pedido cancelado. **Parcial/Bloqueado**: páginas y health `200`; catálogo e historias vacíos (`total: 0`), no se creó pedido.
- [ ] Cost Management: revisar consumo Container Apps/Log Analytics/Storage/SQL en ámbito suscripción y RG `AzureSql`; aclarar USD 37.258 históricos de bases eliminadas y alcance del presupuesto; confirmar logs sin secretos/PII en KQL cuando haya datos. **Parcial**: inventario activo limpio, SQL `coffee.dev` en oferta gratuita, Storage mínimo, presupuesto activo; KQL devolvió `tables: []`; hallazgo de costos del RG `AzureSql`.
- [x] Runbook, rollback por imagen previa y backup verificado sin costo documentados en este archivo.
- [ ] Solo cuando todo lo anterior esté confirmado, marcar Fase 7 como `- [x]` en `DOCS/PLAN-PC-WEB.md`. **No realizado.**
