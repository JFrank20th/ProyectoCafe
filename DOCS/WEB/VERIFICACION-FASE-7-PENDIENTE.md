# Verificación de Fase 7 — estado bloqueado y procedimiento pendiente

- **Fecha de verificación:** 22–23 de diciembre de 2026 (UTC para GitHub/Azure).
- **Rama y commit verificados:** `Development`, commit `0504ff7df54b2d2e111647313080322e17e6e86a` (`HEAD` = `origin/Development`), árbol de trabajo **limpio** (`git status --porcelain=v1` vacío).
- **Resultado:** **NO VERIFICADA / BLOQUEADA.** La Fase 7 **no** se marcó como completada en `DOCS/PLAN-PC-WEB.md`.
- **Runbook operativo:** [`RUNBOOK-PRODUCCION.md`](RUNBOOK-PRODUCCION.md).
- **Prompts correctivos asociados:** [`PROMPTS-CORRECTIVOS-FASE-7.md`](PROMPTS-CORRECTIVOS-FASE-7.md).

> **Actualización CORR-02 (aislamiento de cookies admin):** se eligió la **Vía A**
> (BFF same-origin en el Portal + cookies `pc_at`/`pc_csrf` host-only). El
> navegador del Portal consume `/api/backend/...` (allowlist estricta de rutas y
> métodos, límites de tamaño/timeout, sin CORS ni reenvío de `Authorization`), el
> BFF elimina `Domain` de cada `Set-Cookie`, y `infra/main.bicep` /
> `infra/main.parameters.example.json` ya no definen `cookieDomain` ni
> `Auth__Cookie__Domain`. Pruebas locales de Portal (incluido el proxy) y de API
> actualizadas en verde. **La configuración de Azure no se tocó en CORR-02:** el
> valor compartido de `pc-api` y la verificación en navegador de producción se
> activan en CORR-04 según el procedimiento de
> [`RUNBOOK-PRODUCCION.md`](RUNBOOK-PRODUCCION.md#01-decisión-corr-02-y-activación-en-producción-se-ejecuta-en-corr-04)
> y [`DESPLIEGUE-AZURE.md`](../DESPLIEGUE-AZURE.md#corr-02--decisión-vía-a-bff-same-origin-en-portal--cookies-host-only).
> Los demás bloqueos (contenido vacío, smoke E2E, costos/KQL, pipeline)
> permanecen pendientes de sus sesiones correctivas.

## 1. Bloqueos y hallazgos

### 1.1 `.github/workflows/ci.yml` sigue violando la política de despliegue (bloqueo)

En el commit actual de `Development` (`0504ff7`) el workflow mantiene:

- `on.push.branches: [main, master, Development]`.
- `deploy.if` permite `push` a `refs/heads/main` **y** a `refs/heads/Development`:
  ```yaml
  (github.event_name == 'push' && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development')) ||
  (github.event_name == 'workflow_dispatch' && inputs.deploy == true && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development'))
  ```
- Descripción del input `deploy`: `"Desplegar a producción (solo desde main o Development)"` y comentarios que mencionan `main`.

Por tanto, un push a `main` y un `workflow_dispatch` con `deploy=true` desde `main` pueden desplegar a producción. **No se editó el workflow** (restricción del prompt). Acción pendiente en un cambio autorizado: restringir el `if` de `deploy` a `refs/heads/Development` para `push` y para `workflow_dispatch` con `inputs.deploy == true`, actualizar descripción/comentarios y validar que `main`, otras ramas y `pull_request` nunca ejecutan `deploy`. Hasta entonces no se autoriza ningún despliegue.

Lo que sí conserva el pipeline: jobs `backend`/`frontend`/`web` → `ci-success` → `deploy`; `pull_request` no despliega; publicación de imágenes `pc-api`, `pc-portal` y `pc-web` con tag SHA y `latest`; migración SQL idempotente (`tools/sqlserver-migrate-current.sql`) antes de actualizar `pc-api`; actualización en orden `pc-api` → `pc-portal` → `pc-web`; verificación con `scripts/aca-verify-revision.sh` y rollback por imagen previa en el resumen.

### 1.2 El pipeline del commit actual no completó el despliegue (bloqueo)

- Ejecución del workflow `CI` para `Development` y `0504ff7…`: **run `51239279571`** (`https://github.com/JFrank20th/ProyectoCafe/actions/runs/51239279571`), evento `push`.
- Resultado: `Frontend (Next.js)`, `Backend (.NET)`, `Web (Next.js)` y `CI required` en **success** (03:38–03:42 UTC del 23/12/2026). El job `Deploy to Azure Container Apps` quedó en estado **`waiting`** (environment `production` con revisor requerido, `current_user_can_approve=true`, sin pasos ejecutados). No se aprobó ni se forzó el despliegue.
- Producción sigue ejecutando la imagen del commit anterior `603cd1dbd4cc3266278a8c89839ff67ceacb7281` en las tres Container Apps:
  - `pc-api`: `index.docker.io/frank12th/pc-api:603cd1d…` (revisión `pc-api--0000006`, Healthy).
  - `pc-portal`: `index.docker.io/frank12th/pc-portal:603cd1d…` (revisión `pc-portal--0000006`, Healthy).
  - `pc-web`: `index.docker.io/frank12th/pc-web:603cd1d…` (revisión `pc-web--0000001`, Healthy).
- La ejecución anterior del commit `603cd1d…` (**run `51232991195`**) terminó en **failure** en el paso `Deploy pc-web image` con `ERROR: The containerapp 'pc-web' does not exist` (la Container App `pc-web` existe en Azure con revisión creada a las 03:22:06 UTC, pero no hay una ejecución exitosa del pipeline que la respalde). No se sustituyó por un despliegue manual.
- Consecuencia: no existen imágenes `0504ff7…` publicadas por el pipeline, no hay evidencia de migración aplicada por esta ejecución y no se puede confirmar el orden de actualización de este commit. Las comprobaciones funcionales se hicieron en modo lectura contra el estado actual (imagen `603cd1d…`) y quedan pendientes de repetir tras un despliegue válido del pipeline.

### 1.3 Aislamiento de cookies admin incumplido en la configuración verificada (corregido en código por CORR-02; activación pendiente en CORR-04)

En la fecha de la verificación, `pc-api` tenía configurado:

```text
Auth__Cookie__Domain = orangemushroom-7496c01d.centralus.azurecontainerapps.io
Auth__Cookie__SameSite = Lax
Auth__Cookie__Secure = true
```

El código (`server/api/ProyectoCafe.API/Endpoints/AuthEndpoints.cs` + `AuthOptions.cs`) aplica `Domain = cookieOptions.ResolveDomain()` a `pc_at` y `pc_csrf`. Ese dominio es el dominio padre común de `pc-api`, `pc-portal` **y** `pc-web`, por lo que un navegador con sesión en el Portal enviaría `pc_at`/`pc_csrf` también a `pc-web`.

**Resolución CORR-02 (Vía A):** se cambió la arquitectura del Portal para consumir la API mediante su BFF same-origin `/api/backend/[...path]` (`Portal/src/lib/server/backend-proxy.ts`) con allowlist estricta de rutas/métodos, límites de tamaño/timeout, sin CORS y sin reenviar `Authorization`; el BFF retransmite `Set-Cookie` eliminando `Domain` para que las cookies queden host-only del host de `pc-portal`. El cliente (`Portal/src/lib/api/client.ts`) usa el prefijo same-origin; el middleware excluye `/api/backend/*` del guard de páginas. `infra/main.bicep` y `infra/main.parameters.example.json` ya no definen `Auth__Cookie__Domain`/`cookieDomain`, mantienen `Auth__Cookie__Secure=true`, `SameSite=Lax` y `Cors__AllowedOrigins__0` solo con `pc-portal`. Pruebas de Portal (proxy, cookies/CSRF, rechazo de rutas/métodos/orígenes, límites) y de API (cookies host-only/Secure/SameSite y CORS sin `pc-web`) añadidas/actualizadas en verde.

**Pendiente de CORR-04 (sin escritura en Azure en CORR-02):** desplegar el commit por el pipeline, confirmar `pc-portal` Healthy con el BFF y retirar `Auth__Cookie__Domain` de `pc-api` sin cambiar la imagen (`az containerapp update --remove-env-vars Auth__Cookie__Domain`), verificar `Set-Cookie` sin `Domain`, y probar en navegador que `pc-web` no recibe ni envía `pc_at`/`pc_csrf` y que login/refresh/logout/CSRF del Portal funcionan con cookies host-only. Hasta esa activación en producción, el bloqueo de seguridad sigue abierto.

### 1.4 Catálogo público de producción vacío: smoke E2E de pedido no ejecutable (bloqueo)

`GET /api/public/v1/products` → `{"items":[],...,"total":0}` y `GET /api/public/v1/stories` → `{"items":[],...,"total":0}`; `GET /api/public/v1/site` responde `200` con ajustes por defecto. Las páginas públicas responden `200`, pero no hay producto publicado con stock ni historia publicada, por lo que no se pudo ejecutar el smoke test de ficha de producto, historia ni crear un pedido de prueba identificable a través del BFF (no se creó ningún pedido). También falta validar el flujo Portal `/web/pedidos` y la cancelación del pedido de prueba tras un despliegue válido con contenido publicado.

## 2. Comprobaciones ejecutadas (solo lectura)

| Comprobación | Resultado real |
| --- | --- |
| Precondición de rama/árbol | Cumple: `Development`, `HEAD` = `origin/Development` = `0504ff7…`, árbol limpio. |
| Revisión estática de `ci.yml` | **No cumple** (permite deploy desde `main` y `workflow_dispatch` desde `main`). |
| Workflow del commit actual | Run `51239279571`: CI en verde; **deploy pendiente (`waiting`) sin ejecutar**. |
| Workflow del commit anterior en producción | Run `51232991195`: **failure** en `Deploy pc-web image` (`containerapp 'pc-web' does not exist`). |
| FQDN de las tres apps | `pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io`, `pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io`, `pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io`; ingress externo, TLS válido. |
| Certificado | `CN=orangemushroom-7496c01d.centralus.azurecontainerapps.io`, emisor `Microsoft TLS G2 RSA CA OCSP 16`, vigente hasta `2027-03-16T13:24:16Z` en los tres FQDN; sin certificados/hostnames personalizados (`certificate list` y `hostname list` vacíos). |
| Probes y revisiones | `pc-api`: Startup/Readiness/Liveness TCP `8080`, revisión `0000006` Provisioned/Running/Healthy, activa, tráfico 100, `min 0 / max 2`. `pc-portal`: probes TCP `3000`, revisión `0000006` Healthy (`ScaledToZero`), activa, tráfico 100, `min 0 / max 3`. `pc-web`: Startup TCP `3000` + Liveness/Readiness HTTP `/api/health` `3000`, revisión `0000001` Provisioned/RunningAtMaxScale/Healthy, activa, tráfico 100, `min 0 / max 1`, `0.5 CPU / 1Gi`. |
| Health checks | `pc-api /health` 200 (0.59 s), `/health/ready` 200 (0.36 s); `pc-portal /login` 200 (20.4 s, cold start); `pc-web /api/health` 200 (0.42 s). |
| Páginas públicas | `/`, `/origen`, `/historias`, `/tienda`, `/legal/privacidad`, `/sitemap.xml`, `/robots.txt` → 200. |
| CORS `pc-api` | Allowlist global solo `Cors__AllowedOrigins__0 = https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io`; sin índice de `pc-web`. Preflight `OPTIONS /api/v1/auth/login` con `Origin: https://pc-web…` → `204` sin `Access-Control-Allow-Origin`; con origen no permitido tampoco devuelve ACAO. Login inválido con `Origin: pc-portal` → 401 con ACAO solo de `pc-portal`. |
| Cabeceras `pc-web` | Sin `Access-Control-*` ni `Set-Cookie`; CSP, `Referrer-Policy: no-referrer`, `X-Frame-Options: DENY`, HSTS `max-age=31536000; includeSubDomains`. |
| Cookies admin en `pc-web` | **En la verificación (pre-CORR-02): no cumple** porque `Auth__Cookie__Domain` era el dominio padre común. **CORR-02 lo corrige en código/infra** (BFF same-origin en Portal + `Set-Cookie` sin `Domain` + Bicep sin `Auth__Cookie__Domain`); la activación en Azure y la prueba en navegador se realizan en CORR-04. |
| Smoke E2E de pedido | **No ejecutado**: catálogo e historias vacíos (`total: 0`); no se creó pedido de prueba. |
| Inventario actual (`az resource list` suscripción) | Recursos esperados: `databasesqlcoffee` (`master`, `coffee.dev`) en RG `AzureSql`; `log-proyectocafe-prod`, `cae-proyectocafe-prod`, `pc-api`, `pc-portal`, `pc-web`, `storagecoffedev` en RG `rg-proyectocafe-prod`. Sin ACR, Key Vault, App Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Private Endpoints ni Azure SQL adicional **activos**. |
| Azure SQL | `coffee.dev` en RG `AzureSql`: `GP_S_Gen5`, capacidad 2, `useFreeLimit=true`, `freeLimit=AutoPause`, `autoPauseDelay=60`, `maxSizeBytes=32 GiB` (34 359 738 368), `zoneRedundant=false`, almacenamiento ~31.3 MB, CPU media ~0.026 %; `proyectcoffee.dev` y `proyectcoffee.dev_backup_20261201` aparecen como **deleted** (18–21/12/2026). |
| Cost Management (ActualCost, mes en curso, suscripción) | `coffee.dev`: USD 0.00; `Log Analytics`: USD 0.00; `storagecoffedev` actual: ~USD 0.00001; `Container Apps`: sin cargos en la consulta; `ACR retirado` (`acrproyectocafe` en RG prod): USD 2.857 histórico; RG `AzureSql`: **USD 37.258** de SQL (y Storage mínimo) correspondientes al mes en curso de las bases ya eliminadas `proyectcoffee.dev` y su backup. Presupuesto `presupuesto-proyectocafe-prod` (ámbito RG `rg-proyectocafe-prod`, importe USD 1, gasto actual USD 2.857, avisos 60/80/100 % activos) **no cubre** los costos del RG `AzureSql`. |
| Log Analytics | `log-proyectocafe-prod`: `PerGB2018`, retención 30 días, cuota diaria `0.1 GB`, `dataIngestionStatus=RespectQuota`; sin Application Insights ni diagnostic settings. Las consultas de la API de Log Analytics (`Usage` y `ContainerAppConsoleLogs_CL`) devolvieron `tables: []` (sin filas); no se pudo validar la ausencia de secretos/PII por KQL. |
| Logs en vivo (últimas 100 líneas por app) | `pc-api`: solo eventos de autorización fallida (sin secretos); `pc-portal` y `pc-web`: sin coincidencias de secretos/PII. `pc-api` usa `secretRef` para `Database__ConnectionString` (`db-connection-string`) y `Auth__Jwt__SigningKey` (`jwt-signing-key`); secretos listados: solo esos dos nombres. |
| Storage `storagecoffedev` | `StorageV2`, `Standard_LRS`, `Hot`, TLS 1.2, HTTPS only, `allowSharedKeyAccess=false`, `allowBlobPublicAccess=true`, `networkRuleSet=Allow`; único contenedor `web-media` con acceso público `blob`; sin versionado, sin soft delete, sin static website, sin CORS; lifecycle activo para `tmp/` (1 día), `orphans/` (7 días) y `obsolete/` (7 días); sin diagnostic settings; `UsedCapacity` 374 bytes; métricas Transactions/Egress/Ingress sin datos en la consulta. Sin features de pago. |

## 3. Acciones pendientes para desbloquear y cerrar Fase 7

1. **Corregir `ci.yml`** en un cambio autorizado (fuera de este prompt) para que solo `Development` pueda desplegar (push y `workflow_dispatch` con `deploy=true`); `main`, otras ramas y `pull_request` bloqueados. Validar la matriz de disparadores.
2. **Activar el aislamiento de cookies admin (CORR-02 ya lo implementó en código/infra)**: en CORR-04, tras desplegar el commit por pipeline y confirmar `pc-portal` Healthy con el BFF, retirar `Auth__Cookie__Domain` de `pc-api` sin cambiar la imagen y verificar en navegador que `pc-web` no recibe `pc_at`/`pc_csrf` ni llamadas directas a `pc-api`, que el Portal funciona con cookies host-only y que `Cors__AllowedOrigins__*` sigue solo con `pc-portal`.
3. **Aprobar/ejecutar el despliegue del pipeline** del commit corregido en `Development` (no manual) y confirmar: CI verde, imágenes `<SHA>` y `latest`, migración SQL idempotente aplicada, orden `pc-api` → `pc-portal` → `pc-web`, revisiones Healthy y smoke `/health`, `/login`, `/api/health`.
4. **Publicar contenido de prueba/real y ejecutar smoke E2E completo** en producción: home, origen, historia, tienda, ficha, pedido identificable `SMOKE-FASE7-…` vía BFF, consulta con token, verificación en Portal y cancelación para liberar stock; comprobar cold start real.
5. **Revisar Cost Management** con el ámbito correcto (suscripción y RG `AzureSql`, no solo `rg-proyectocafe-prod`): confirmar consumo de Container Apps contra la concesión gratuita compartida, cuota/franquicia de Log Analytics, operaciones/egress de Storage, vCore-s/32 GB de SQL y ausencia de recursos de pago no aprobados. Aclarar con el owner los USD 37.26 históricos del RG `AzureSql` y el alcance del presupuesto.
6. **Volver a verificar logs sin secretos/PII** (KQL/portal) cuando la consulta de Log Analytics devuelva datos.
7. **Solo cuando todo lo anterior esté confirmado**, marcar Fase 7 como `- [x]` en `DOCS/PLAN-PC-WEB.md`.

No se ejecutaron acciones de escritura en Azure, migraciones, `az containerapp update/create/delete`, `docker push`, `workflow_dispatch`, commits, cambios de rama ni modificaciones a código, infraestructura o workflows. Las únicas escrituras fueron documentación en `DOCS/WEB/`.
