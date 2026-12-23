# Runbook de producción — `pc-web`, `pc-api` y `pc-portal`

- **Fecha de revisión:** 22–23 de diciembre de 2026 (actualización CORR-06 final: 23/12/2026, ~05:32–05:43 UTC; CORR-05: 23/12/2026, ~05:21–05:30 UTC; CORR-04: 23/12/2026, ~04:57 UTC; CORR-03: 23/12/2026 ~04:40 UTC)
- **Fase:** 7 del plan [`DOCS/PLAN-PC-WEB.md`](../PLAN-PC-WEB.md)
- **Entorno:** suscripción `fe111718-3dfb-477b-a126-3f492091bf75`, resource group `rg-proyectocafe-prod`, Container Apps Environment `cae-proyectocafe-prod`, SQL Server `databasesqlcoffee` / base `coffee.dev` en RG `AzureSql`, Storage `storagecoffedev`, Log Analytics `log-proyectocafe-prod`.
- **Política de costos:** Azure $0 estricto con única excepción aprobada `storagecoffedev` (§3.3 del plan).
- **Estado de la verificación de esta sesión:** **CORR-06 FINAL EJECUTADA CON EVIDENCIA REAL; Fase 7 COMPLETADA.** Verificación integral en solo lectura sobre `Development` @ `0b9b19f…`: run `51247694563` en `success`, imágenes `<SHA>` publicadas/desplegadas, revisiones Healthy, cert/TLS/probes/health `200`, CORS/cookies aislados, navegador limpio y cookie host-only aislada, smoke E2E CORR-05 confirmado por logs KQL, costos/inventario/presupuesto/Log Analytics/Storage/SQL verificados y documentación/checklist cerrados. Detalle completo en [`VERIFICACION-FASE-7-PENDIENTE.md`](VERIFICACION-FASE-7-PENDIENTE.md).

> Este documento es el procedimiento operativo. Los comandos de verificación son de solo lectura salvo donde se indique expresamente. Ningún paso de este runbook autoriza a crear recursos de pago, desplegar manualmente fuera del pipeline, aplicar migraciones a mano ni ejecutar `az containerapp create/update/delete` fuera de un rollback aprobado.

---

## 0. Estado verificado el 22–23/12/2026 (resumen)

- Checkout verificado: rama `Development`, `HEAD` = `origin/Development` = `0b9b19fe08fb301e7a1a624385026e352389702b` (reconfirmado con `git fetch origin` en CORR-06). El árbol de trabajo conservaba solo cambios de documentación de CORR-03/CORR-04/CORR-05/CORR-06 sin commit; no se modificó código, workflow ni infraestructura.
- **Actualización CORR-06 FINAL (23/12/2026, ~05:32–05:43 UTC):** verificación integral en solo lectura con evidencia real: `ci.yml` en `HEAD` solo permite `deploy` desde `Development` (push o `workflow_dispatch` con `deploy=true`; environment `production` con política de rama solo `Development` y revisor requerido); run `51247694563` en `success` con jobs `backend`/`frontend`/`web`/`ci-success`/`deploy` verdes, migración idempotente antes de `pc-api`, orden y revisiones `pc-api--0000009`/`pc-portal--0000008`/`pc-web--0000003` Healthy tráfico `100` con imagen `<SHA>`; imágenes SHA publicadas en Docker Hub con `latest` como referencia; FQDN/certificado vigente hasta `2027-03-16`/probes/health `200`; allowlist CORS solo `pc-portal`, preflight `pc-web` sin ACAO, `pc-web` sin CORS/`Set-Cookie`, `Auth__Cookie__Domain` ausente y `Set-Cookie` sin `Domain`; navegador Chrome limpio (172 peticiones solo a `pc-web`, sin cookies/CORS/llamadas directas a `pc-api`) y cookie host-only sintética en Portal aislada; KQL 7 d de auth con login/refresh/logout/me funcionando; smoke E2E CORR-05 confirmado en logs (productos/stories `201`, pedido `201` + reintento `200`, consulta `200`, cancelación `204`, limpieza `204`, marcas `SMOKE-FASE7` 22 y código 5); Cost Management suscripción **USD 40.115010** (histórico bases eliminadas + ACR retirado), RG prod **USD 2.857011**, RG `AzureSql` **USD 37.257999**, `coffee.dev`/Log Analytics/Container Apps USD 0, presupuesto de suscripción USD 5 con `currentSpend` USD 40.115010 y avisos 60/80/100 activos; inventario de 9 recursos esperados sin recursos prohibidos; Log Analytics `PerGB2018`/30 d/`0.1 GB/día`/`RespectQuota`, `Usage` 30 d 22.1584 MB y 24 h 2.5487 MB; KQL 7 d 49 587 filas sin secretos/PII; Storage mínimo con lifecycle y métricas reales (`UsedCapacity` 374 B, `Transactions` 3, `Egress` 3 087 B, `Ingress` 3 570 B); SQL `coffee.dev` `GP_S_Gen5`/`useFreeLimit=true`/`AutoPause` 60 s/32 GiB, CPU media 0.0208 % y storage máximo 33 292 288 B (~31.7 MiB). Fase 7 marcada como completada en `DOCS/PLAN-PC-WEB.md` (dominio personalizado opcional no ejecutado).
- **Actualización CORR-04 (23/12/2026, ~04:57 UTC):** run `51247694563` (push a `Development`, SHA `0b9b19fe08fb301e7a1a624385026e352389702b`, environment `production` aprobado por el revisor autorizado `JFrank20th`) con `conclusion=success`. Imágenes desplegadas `index.docker.io/frank12th/pc-api:0b9b19f…`, `pc-portal:0b9b19f…` y `pc-web:0b9b19f…` (tag SHA completo; `:latest` solo referencia). Logs del pipeline: migración SQL idempotente sobre `coffee.dev` (`sqlcmd ... -d coffee.dev -i ./tools/sqlserver-migrate-current.sql -b`, `Successfully executed SQL file on target database.` a las 04:49:57 UTC) antes de actualizar `pc-api` (04:49:57), `pc-portal` (04:50:54) y `pc-web` (04:51:32). Revisiones activas Healthy, tráfico 100: `pc-api--0000008`, `pc-portal--0000008`, `pc-web--0000003` (`minReplicas=0`, `maxReplicas=1`, `0.5 CPU / 1Gi`). Tras activar cookies, `pc-api--0000009` (misma imagen `<SHA>`) quedó Healthy, tráfico 100.
- **Política del workflow (CORR-01, `fe8bca5`):** `.github/workflows/ci.yml` ya solo permite `deploy` con `push` a `refs/heads/Development` o `workflow_dispatch` con `deploy=true` desde `refs/heads/Development`; `main`, otras ramas y `pull_request` no despliegan. El environment `production` tiene política de rama personalizada que solo admite `Development` y revisor requerido `JFrank20th`.
- **Aislamiento de cookies admin (CORR-02/CORR-04, Vía A):** `pc-portal` desplegó el BFF same-origin; se retiró `Auth__Cookie__Domain` de `pc-api` con `az containerapp update --remove-env-vars Auth__Cookie__Domain` sin cambiar la imagen. `Auth__Cookie__Domain` está ausente; `Auth__Cookie__Secure=true`, `Auth__Cookie__SameSite=Lax`, `Cors__AllowedOrigins__0` solo `pc-portal`. `Set-Cookie` de `pc_at`/`pc_csrf` (API directa y BFF) sin atributo `Domain`. Detalle en §0.1.
- **CORR-05 ejecutado — contenido QA retirado y pedido cancelado (23/12/2026 ~05:21–05:30 UTC):** producto QA `SMOKE-FASE7 Café QA` (`smoke-fase7-cafe-qa`, `Publicado`, variante 250 g `GranoEntero`, SKU `SMOKE-FASE7-250-GRANO`, 42 000 COP, stock 10) e historia QA `smoke-fase7-historia-qa` (`Publicado`) publicados por API administrativa del Portal; API pública/BFF `total: 1`; páginas y health `200`; pedido `GRT-BEC789672E2CCEB1` (`SMOKE-FASE7-20261223T052232Z`) creado vía BFF de `pc-web`, reintento idempotente sin duplicar, consulta con `X-Order-Token` por cabecera, `Referrer-Policy: no-referrer`, token fuera de HTML/`wa.me`/logs, stock Portal 10→9→9, visible en `/web/pedidos`, cancelado por Portal (stock 10, pendientes 0, consulta `Cancelado`), producto `Archivado`, historia eliminada, 0 medios, API pública/BFF `total: 0`. Navegador perfil limpio (47 peticiones solo a `pc-web`, 0 cookies/CORS/`Set-Cookie`) y tras login real en Portal (39 peticiones solo a `pc-web`, sin cookies admin; Portal `/auth/me` sigue `200`; logout `204`). Logs KQL 2 h sin JWT/Bearer/secretos/emails/teléfonos/`pc_at`/`pc_csrf`/`X-Order-Token`/token exacto; solo marcas esperadas `SMOKE-FASE7` (16) y código público (5). **Observación:** la lectura pública de catálogo mostró stock 10 por caché de salida tras crear el pedido, aunque Portal/API administrativa mostró 9; revisar en CORR-06/cambio autorizado. Fase 7 no se marca como completada (CORR-06).
- **Verificado OK en lectura (CORR-04):** FQDN de las tres apps, certificado gestionado vigente hasta `2027-03-16`, probes/revisiones Healthy (revisión activa, tráfico 100; `pc-web` `min 0 / max 1`, `0.5 CPU / 1Gi`), health checks `pc-api /health` y `/health/ready` `200`, `pc-portal /login` `200`, `pc-web /api/health` `200`; allowlist CORS de `pc-api` solo con `pc-portal`, preflight desde `pc-web` `204` sin `Access-Control-Allow-Origin`, `pc-web` sin cabeceras CORS ni `Set-Cookie`; inventario sin recursos de pago nuevos (9 recursos esperados), SQL `coffee.dev` en oferta gratuita, Storage mínimo, presupuestos activos.
- **Hallazgos de costo:** Cost Management del mes en la suscripción muestra USD 37.258 en RG `AzureSql` por las bases **ya eliminadas** `proyectcoffee.dev` y backup (deleted 18-21/12/2026) más Storage mínimo; USD 2.857 histórico del ACR retirado en RG `rg-proyectocafe-prod`; `coffee.dev`, Log Analytics y Container Apps sin cargos en la consulta. El presupuesto `presupuesto-proyectocafe-prod` está limitado al RG `rg-proyectocafe-prod` y **no cubre** el RG `AzureSql`. **Resuelto en CORR-03 (23/12/2026):** con autorización explícita del owner en sesión se creó el presupuesto de ámbito suscripción `presupuesto-proyectocafe-sub` (USD 5/mes, avisos Actual 60/80/100 % por correo, sin Action Groups), que cubre `rg-proyectocafe-prod`, RG `AzureSql` y el resto de la suscripción. El presupuesto existente `presupuesto-proyectocafe-prod` se mantuvo sin cambios. Detalle y cifras en §4.2 y §0.
- **Actualización CORR-03 (23/12/2026, 04:40 UTC; `Development` @ `0b9b19f`, árbol limpio y sincronizado con `origin/Development`):**
  - **Cost Management (ActualCost, MonthToDate, reintentos ante 429):** suscripción **USD 40.115010** = `proyectcoffee.dev` USD 36.411174 + `proyectcoffee.dev_backup_20261201` USD 0.846825 (bases eliminadas, gasto histórico del mes) + ACR retirado USD 2.856998 + `storagecoffedev` RG prod USD 0.0000124 + registro residual Storage en RG `AzureSql` USD 0.000000436; `coffee.dev`, Log Analytics y Container Apps: USD 0.00 / sin filas. RG `rg-proyectocafe-prod`: USD 2.857011; RG `AzureSql`: USD 37.257999.
  - **Presupuesto:** `presupuesto-proyectocafe-sub` creado con `PUT` a nivel suscripción y verificado por `GET`: importe USD 5.00 mensual, vigencia `2026-12-01`–`2031-12-31`, notificaciones `actual_60`, `actual_80`, `actual_100` habilitadas a `joya1028@gmail.com`, `contactGroups: []` y sin Action Groups; `currentSpend` devuelto por la API al crearse: USD 0.00 (evaluación asíncrona de Consumption; el gasto del mes según Cost Management es USD 40.115 y puede disparar avisos hasta el próximo ciclo). Sin recursos de pago nuevos.
  - **Inventario y SQL:** solo los 9 recursos esperados activos (suscripción y ambos RG); sin ACR, Key Vault, App Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Private Endpoints ni SQL adicional. `coffee.dev` única base no sistema: `GP_S_Gen5`, capacidad 2, `useFreeLimit=true`, `freeLimit=AutoPause`, `autoPauseDelay=60`, 32 GiB (`34359738368`), estado `Paused`, redundancia Local; CPU media 0.0 % y storage 14 483 456 bytes (~13.8 MiB) al corte. `list-deleted` confirma `proyectcoffee.dev` (entradas 18/12 y 21/12) y `proyectcoffee.dev_backup_20261201` (18/12) eliminadas.
  - **Log Analytics y logs:** workspace `PerGB2018`, retención 30 días, cuota `0.1 GB/día`, `dataIngestionStatus=RespectQuota`; `appLogsConfiguration` del environment con `destination=log-analytics` y `customerId` del workspace; sin `microsoft.insights/components`, sin `scheduledQueryRules`/`metricAlerts`/`actionGroups` y diagnostic settings vacíos en Storage, environment/apps y SQL Server (la consulta de diagnostic settings de la base devolvió error porque `Microsoft.Insights` está `NotRegistered`, sin cambios). **KQL funciona por REST directo autenticado** (`az rest --body` con JSON que contiene `|` devolvía falsamente `tables: []` en Windows por el paso de argumentos; usar `Invoke-WebRequest`/token o archivo de body): `Usage` 30 d = 53 filas / **21.0476 MB** totales (`ContainerAppConsoleLogs_CL` 20.6248 MB en 21 filas, `ContainerAppSystemLogs_CL` 0.4226 MB en 31 filas, `Operation` 0.0002 MB); 24 h = **1.4379 MB** (~0.00144 GB frente a cuota diaria 0.1 GB); logs 7 d = `pc-api` 45 657 filas, `pc-portal` 222, `pc-web` 24. Búsqueda de secretos/PII 7 d: 0 coincidencias de JWT, Bearer con token, `clave=valor`, cadenas de conexión, emails o teléfonos; 979 coincidencias del patrón amplio en `pc-api`, todas falsos positivos/texto de consulta EF Core (602 `CancellationToken`, 187 nombres de parámetros en stack traces, 94 fallos de autorización, 49 textos SQL, 47 `Bearer was challenged`), sin valores de secretos ni PII. Logs en vivo `--tail 200`: `pc-api` 89 líneas (1 línea de texto SQL con nombres de columnas `EmailNormalizado`/`PasswordHash`, 3 eventos de autorización fallida, sin valores), `pc-portal` y `pc-web` 17 líneas cada una sin coincidencias. Secretos de `pc-api`: solo `db-connection-string` y `jwt-signing-key` referenciados con `secretRef`; sin `storage-connection-string`.
  - **Storage:** métricas con series reales en la ventana `2026-12-23T03:34Z–04:34Z` (`--interval PT24H`): `UsedCapacity` 374 bytes, `Transactions` 4, `Egress` 4 292 bytes, `Ingress` 4 007 bytes. Configuración reconfirmada (`StorageV2`, `Standard_LRS`, `Hot`, TLS 1.2, HTTPS only, `allowSharedKeyAccess=false`, `allowBlobPublicAccess=true`, contenedor `web-media` público blob, lifecycle de `tmp/`/`orphans/`/`obsolete/`, sin versionado/soft delete/static website/CORS/diagnostic settings). Defender no consultable: `Microsoft.Security` no registrado y no se registró.
  - **Pendientes:** alertas de Log Analytics (60/80 % de cuota) y Storage (capacidad/transacciones/egress) siguen bloqueadas por política $0 (posible cargo de Azure Monitor) y documentadas en [`ALERTAS-COSTOS-PENDIENTES.md`](ALERTAS-COSTOS-PENDIENTES.md). Los logs de `pc-api` registran texto de consultas EF Core a nivel INFO (nombres de columnas, sin valores); reducir ese nivel sería un cambio de código/configuración fuera de CORR-03.

### 0.1 Decisión CORR-02 y activación en producción (ejecutada en CORR-04)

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

**Activación en producción (ejecutada en CORR-04 el 23/12/2026, ~04:54 UTC):**

1. Confirmado `pc-portal--0000008` Healthy con la imagen `0b9b19f…` y el BFF same-origin operativo: `GET /api/backend/api/v1/auth/me` sin sesión devuelve `401` desde `pc-portal` (sin llamada del navegador a `pc-api`), ruta no permitida devuelve `404`, y `POST /api/backend/api/v1/auth/login` inválido devuelve `401` sin cabeceras CORS.
2. Retirada únicamente la variable de dominio de `pc-api` sin tocar la imagen (método puntual documentado; no se aplicó Bicep):
   ```powershell
   az containerapp update --subscription fe111718-3dfb-477b-a126-3f492091bf75 `
     -g rg-proyectocafe-prod -n pc-api --remove-env-vars Auth__Cookie__Domain --output none
   ```
   Nueva revisión `pc-api--0000009` `Provisioned`/`Running`/`Healthy`, tráfico `100`, misma imagen `index.docker.io/frank12th/pc-api:0b9b19fe08fb301e7a1a624385026e352389702b`; secretos `db-connection-string` y `jwt-signing-key` intactos con `secretRef`.
3. Verificado en Azure: `Auth__Cookie__Domain` ausente; `Auth__Cookie__Secure=true`; `Auth__Cookie__SameSite=Lax`; `Cors__AllowedOrigins__0` solo `https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io` (sin otros índices).
4. Verificado en HTTP: `POST /api/v1/auth/logout` directo y `POST /api/backend/api/v1/auth/logout` vía Portal devuelven `204` con `Set-Cookie: pc_at=; ... path=/; secure; samesite=lax; httponly` y `pc_csrf=; ... path=/; secure; samesite=lax` **sin atributo `Domain`**.
5. Verificado en navegador con perfil limpio: el Portal solo llama a `pc-portal` (incluido `/api/backend/api/v1/auth/me`), `pc-web` no hace peticiones externas ni envía/almacena `pc_at`/`pc_csrf`; con una cookie sintética host-only en `pc-portal` el navegador la envía al Portal y ninguna petición a `pc-web` lleva `Cookie` (cookie sintética eliminada al terminar).
6. **Nota CORR-06 (23/12/2026):** `scripts/smoke-azure.ps1` no se re-ejecutó en CORR-06 por no disponer de credenciales administrativas en la sesión (utilidad operativa opcional); sus comprobaciones equivalentes de solo lectura sí se ejecutaron (CORS/cookies/BFF/health) y los logs KQL confirman login `200`/`204`/`401`, refresh `200`/`403`/`401`, logout `204` y me `200`/`401` de la sesión real de CORR-05. No se crearon usuarios ni se expusieron tokens/cookies.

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

**Corrección aplicada en `fe8bca5` (CORR-01), verificada en `0b9b19f`:** el job `deploy` usa:

```yaml
if: >-
  (github.event_name == 'push' && github.ref == 'refs/heads/Development') ||
  (github.event_name == 'workflow_dispatch' && inputs.deploy == true && github.ref == 'refs/heads/Development')
```

y la descripción del input `deploy` indica que solo se despliega desde `Development` con `deploy=true`. `main`, otras ramas y `pull_request` no cumplen la condición; el environment `production` tiene política de rama personalizada solo para `Development`. No editar el workflow desde tareas de verificación ni usar `workflow_dispatch` para saltar el bloqueo.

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
- **Cookies admin aisladas (activado en CORR-04):** `Auth__Cookie__Domain` está ausente en `pc-api` (retirado en revisión `pc-api--0000009`, misma imagen `<SHA>`); `Auth__Cookie__Secure=true`, `Auth__Cookie__SameSite=Lax`, `Set-Cookie` de `pc_at`/`pc_csrf` sin `Domain` tanto en API directa como en el BFF de `pc-portal`. Verificado en navegador con perfil limpio que `pc-web` no almacena ni envía esas cookies y que el Portal consume `/api/backend/...` same-origin. Pendiente prueba interactiva con credenciales reales del responsable para login/refresh/logout/CSRF.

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

> **Estado actual (CORR-05 final, 23/12/2026 ~05:21–05:30 UTC):** smoke ejecutado con contenido QA temporal `SMOKE-FASE7` y retirado al finalizar; pedido `GRT-BEC789672E2CCEB1` cancelado y stock liberado; `products`/`stories` públicos y BFF volvieron a `total: 0`. Observación: la lectura pública de catálogo mostró stock 10 por caché de salida tras crear el pedido mientras el Portal/API administrativa mostró 9.
>
> **Rutas BFF observadas en producción:** el navegador público consume `pc-web` en `GET /api/public/products` (catálogo) y `POST /api/public/orders` / `GET /api/public/orders/{code}` (pedidos); `pc-web` no expone `/api/public/v1/*` (devuelve `404`). La configuración `GET /api/public/v1/site` se consulta en `pc-api` para validar `habilitarRecogida` (en la verificación devolvió `true`) y el backend público `pc-api` expone `/api/public/v1/products`, `/api/public/v1/stories` y `/api/public/v1/site`. Las llamadas del navegador deben ir solo a `pc-web`; nunca directamente a `pc-api`.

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

**Cold start:** medir el primer acceso tras inactividad (`curl -w "%{time_total}"` o DevTools) a `/api/health`, `/` y `/health/ready`; documentar tiempos reales. Es esperable que el primer acceso sea lento por `minReplicas=0` + auto-pausa de SQL; no cambiar réplicas para “mejorar” esto sin aprobación. Referencia medida el 23/12/2026: `/login` 20.4 s; `/health` 0.59 s; `/api/health` 0.42 s (con réplicas ya despiertas). Medición CORR-05 sin contenido (23/12/2026 ~05:03 UTC, réplicas ya activas): `pc-web /` 2.084 s, `/origen` 0.960 s, `/historias` 1.706 s, `/tienda` 1.422 s, `/legal/privacidad` 0.752 s, `/sitemap.xml` 0.544 s, `/robots.txt` 0.424 s, `/api/health` 0.412 s; `pc-api /health` 0.417 s, `/health/ready` 0.441 s; `pc-portal /login` 1.002 s; todos `200`. Medición con contenido QA (~05:25 UTC): `/` 0.925 s, `/origen` 0.644 s, `/historias` 0.752 s, `/historias/smoke-fase7-historia-qa` 0.843 s, `/tienda` 0.791 s, `/tienda/smoke-fase7-cafe-qa` 0.863 s, `/legal/privacidad` 0.657 s, `/sitemap.xml` 0.410 s, `/robots.txt` 0.434 s, `/api/health` 0.418 s; `pc-api /health` 0.405 s, `/health/ready` 0.433 s; `pc-portal /login` 1.247 s; todos `200`.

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

# Presupuesto adicional de ámbito suscripción (cubre RG AzureSql y toda la suscripción):
az rest --method get `
  --url "https://management.azure.com/subscriptions/$Sub/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-sub?api-version=2023-05-01" -o json
```

Revisar en **Cost Management → Análisis de costos** (suscripción, RG `rg-proyectocafe-prod` y RG `AzureSql`):

- **Container Apps:** consumo combinado de `pc-api`, `pc-portal` y `pc-web` contra la concesión gratuita compartida por suscripción (`180 000 vCPU-s`, `360 000 GiB-s`, `2 000 000` solicitudes/mes). Con `pc-web` en `0.5 CPU / 1 GiB`, `minReplicas=0`, `maxReplicas=1`, confirmar que el consumo permanece dentro de la concesión y que no hay cargos nuevos (en la consulta del 23/12/2026 no aparecen cargos de Container Apps).
- **Log Analytics:** `0.1 GB/día` de cuota diaria y franquicia de `5 GB/mes` por cuenta de facturación; sin Application Insights ni diagnostic settings de Storage. En la consulta del 23/12/2026 el costo es USD 0.00 y `dataIngestionStatus=RespectQuota`.
- **`storagecoffedev`:** operaciones/transacciones y egress; egress gratuito ~100 GB/mes a nivel de suscripción. Costo actual ~USD 0.00001; `UsedCapacity` 374 bytes; sin features de pago.
- **Azure SQL:** `coffee.dev` dentro de la oferta gratuita (`100 000 vCore-s/mes`, `32 GB` datos/backup), costo USD 0.00 en la consulta del 23/12/2026. **Hallazgo:** el RG `AzureSql` muestra USD 37.257999 en el mes en curso por las bases **eliminadas** `proyectcoffee.dev` (USD 36.411174) y `proyectcoffee.dev_backup_20261201` (USD 0.846825), más un registro residual de Storage de USD 0.000000436 — gasto histórico del mes, no recursos activos (ambas bases figuran en `az sql db list-deleted` con fechas 18 y 21/12/2026). **Resuelto en CORR-03 (23/12/2026):** la brecha de cobertura se cerró con el presupuesto de suscripción `presupuesto-proyectocafe-sub` (importe USD 5.00/mes, vigencia 2026-12-01 a 2031-12-31, avisos `Actual` 60/80/100 % a `joya1028@gmail.com`, sin `contactGroups` ni Action Groups), creado con autorización explícita del owner y verificado por `GET`; su ámbito `/subscriptions/fe111718-.../providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-sub` cubre `rg-proyectocafe-prod`, RG `AzureSql` y el resto de la suscripción. El presupuesto `presupuesto-proyectocafe-prod` permanece sin cambios (ámbito RG prod, importe USD 1, gasto actual USD 2.857 del ACR retirado, avisos 60/80/100 % + Forecasted 100 %). Al crearse, `currentSpend` del presupuesto de suscripción devolvió USD 0.00 (evaluación asíncrona); Cost Management MonthToDate de la suscripción suma **USD 40.115010** = 36.411174 + 0.846825 + 2.856998 + 0.0000124 + 0.000000436. **Verificado de nuevo en CORR-06 (23/12/2026 ~05:36 UTC):** Cost Management devuelve las mismas cifras (suscripción **USD 40.115010**, RG prod **USD 2.857011**, RG `AzureSql` **USD 37.257999**; `coffee.dev`, Log Analytics y Container Apps USD 0/sin filas); el presupuesto `presupuesto-proyectocafe-sub` ya muestra `currentSpend` **USD 40.115010** con avisos `actual_60`/`80`/`100` habilitados; `presupuesto-proyectocafe-prod` sigue en USD 1 con `currentSpend` **USD 2.856998** y `forecastSpend` **USD 4.328509**; no existe presupuesto con ámbito propio en RG `AzureSql` (consulta 404), cubierto por el presupuesto de suscripción.
- **Histórico:** `microsoft.containerregistry/registries` ~USD 2.857 en RG `rg-proyectocafe-prod` corresponde al ACR retirado antes de Fase 2; no es un recurso nuevo. Cualquier cargo nuevo de ACR, Storage distinto, Container Apps fuera de concesión, Log Analytics o SQL es bloqueo. En la consulta del 23/12/2026 Container Apps no devolvió filas (sin cargos), `coffee.dev` y Log Analytics USD 0.00, `storagecoffedev` RG prod USD 0.0000124 y el registro residual en RG `AzureSql` USD 0.000000436.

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

Criterios: SKU `PerGB2018`, retención 30 días, `dailyQuotaGb=0.1`, `dataIngestionStatus=RespectQuota`; consumo diario por debajo de `0.1 GB`; sin Application Insights ni diagnostic settings. **Verificado el 23/12/2026 (CORR-03):** el workspace y el environment apuntan al mismo `customerId` (`524b698f-f3ae-4fd7-af8b-be8b9ed44bae`, `destination=log-analytics`); sin `microsoft.insights/components`, sin `scheduledQueryRules`/`metricAlerts`/`actionGroups`, diagnostic settings vacíos en Storage/environment/apps/SQL Server (la base devolvió error porque `Microsoft.Insights` está `NotRegistered`; no se registró). Las consultas KQL **sí devuelven datos** por REST directo autenticado con token (`Invoke-WebRequest` o archivo de body); `az rest --body` con JSON que contiene `|` devolvía falsamente `tables: []` en Windows. `Usage` 30 d (CORR-03): 53 filas, **21.0476 MB** totales (`ContainerAppConsoleLogs_CL` 20.6248 MB / 21 filas; `ContainerAppSystemLogs_CL` 0.4226 MB / 31 filas; `Operation` 0.0002 MB). **Re-verificado en CORR-06 (23/12/2026 ~05:38 UTC):** `Usage` 30 d **22.1584 MB** (`ContainerAppConsoleLogs_CL` 21.6844 MB, `ContainerAppSystemLogs_CL` 0.4738 MB, `Operation` 0.0002 MB), `Usage` 24 h **2.5487 MB** (~0.0025 GB, muy por debajo de 0.1 GB/día); `ContainerAppConsoleLogs_CL` 7 d: **49 587** filas (`pc-api` 49 290, `pc-portal` 234, `pc-web` 42); estado `dataIngestionStatus=RespectQuota`. La columna con contenido es `Log_s`; `RawData` está vacío en esta tabla (usar `Log_s` en las consultas).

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

Criterios verificados: `StorageV2`, `Standard_LRS`, `Hot`, TLS 1.2, HTTPS only, `allowSharedKeyAccess=false`, `allowBlobPublicAccess=true` (solo para permitir `publicAccess: blob` en `web-media`); único contenedor `web-media` con acceso `blob` (lectura pública sin listado); sin versionado, sin snapshots, sin soft delete (`enabled: false`), sin static website, sin CORS, sin diagnostic settings ni Defender; lifecycle activo para `tmp/` (1 día), `orphans/` (7 días) y `obsolete/` (7 días). **Métricas verificadas el 23/12/2026 (CORR-03, ventana `2026-12-23T03:34Z–04:34Z`, `--interval PT24H`):** `UsedCapacity` **374 bytes**, `Transactions` **4**, `Egress` **4 292 bytes**, `Ingress` **4 007 bytes**; las cuatro devolvieron series con datos. **Re-verificado en CORR-06 (~05:38 UTC, ventana `04:42Z–04:43Z`):** `UsedCapacity` **374 bytes**, `Transactions` **3**, `Egress` **3 087 bytes**, `Ingress` **3 570 bytes**; configuración y lifecycle sin cambios. Defender no consultable (`Microsoft.Security` no registrado; no se registró). Sin features de pago.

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

Verificado el 23/12/2026 (CORR-03 ~04:37 UTC): `coffee.dev` es `GP_S_Gen5` (`GP_S_Gen5_2` serverless), capacidad 2, `useFreeLimit=true`, `freeLimit=AutoPause`, `autoPauseDelay=60`, `maxSizeBytes=34359738368` (32 GiB), `zoneRedundant=false`, `backupRedundancy=Local`, estado `Paused`, servidor SQL `12.0` / TLS 1.2. Métricas: CPU media 0.0 %, almacenamiento máximo 14 483 456 bytes (~13.8 MiB) en la ventana 03:37–04:37 UTC. **Re-verificado en CORR-06 (23/12/2026 ~05:38 UTC):** `coffee.dev` `Online` (despertada por la actividad de verificación), mismas propiedades `GP_S_Gen5_2`/`useFreeLimit=true`/`AutoPause` 60 s/32 GiB/`backupRedundancy=Local`; CPU media **0.0208 %**, almacenamiento máximo **33 292 288 bytes (~31.7 MiB)**, conexiones **20 exitosas / 0 fallidas**. `list-deleted` mantiene `proyectcoffee.dev` (18/12 y 21/12) y `proyectcoffee.dev_backup_20261201` (18/12) eliminadas. `list` devuelve solo `master` y `coffee.dev`; `list-deleted` muestra `proyectcoffee.dev` (entradas 18/12 y 21/12) y `proyectcoffee.dev_backup_20261201` (18/12) eliminadas. Sin servidor/base/copia adicional activa. **Mantener** el consumo mensual dentro de `100 000 vCore-s/mes` y `32 GB` de datos/backup; no escalar de tier ni crear bases/copias sin aprobación. Las bases eliminadas del RG `AzureSql` aparecen en `list-deleted` y en el gasto histórico del mes (ver §4.2).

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

Criterios: ningún log contiene contraseñas, cadenas de conexión, tokens, cabeceras de autorización, cookies `pc_at`/`pc_csrf`, tokens de consulta ni PII de clientes. Secretos de `pc-api`: solo `db-connection-string` y `jwt-signing-key` referenciados con `secretRef`; sin `storage-connection-string` ni valores en texto plano; `storagecoffedev` con `allowSharedKeyAccess=false`. **Verificado el 23/12/2026 (CORR-03):** KQL 7 d en `ContainerAppConsoleLogs_CL` (45 903 filas entre las tres apps) sin coincidencias de JWT, Bearer con token, `clave=valor`, cadenas de conexión, emails, teléfonos, `pc_at=`, `pc_csrf=`, `X-Order-Token:` ni hashes tipo Identity. El patrón amplio del runbook encontró 979 filas en `pc-api`, clasificadas como falsos positivos/texto de consulta EF Core (602 `CancellationToken`, 187 parámetros de stack trace SqlClient, 94 fallos de autorización, 49 textos SQL de columnas, 47 `Bearer was challenged`), sin valores sensibles. En vivo `--tail 200`: `pc-api` 89 líneas (1 texto SQL con nombres de columnas `EmailNormalizado`/`PasswordHash`, 3 eventos de autenticación fallida, sin valores), `pc-portal` 17 y `pc-web` 17 sin coincidencias. No volcar valores de secretos ni logs completos con PII. Observación de endurecimiento (fuera de alcance): `pc-api` registra texto de consultas EF Core a nivel INFO; bajar ese nivel sería un cambio de código/configuración. **Re-verificado en CORR-06 (23/12/2026 ~05:39 UTC):** escaneo KQL de 7 d sobre `Log_s` (49 587 filas) con 0 JWT, 0 Bearer con token, 0 `clave=valor` sensible, 0 `Password=`/`Server=`/`User ID=`/`AccountKey=`/`SharedAccessKey`/`Authorization:`, 0 emails, 0 teléfonos, 0 `pc_at=`, 0 `pc_csrf=` y 0 `X-Order-Token`; solo 22 marcas esperadas `SMOKE-FASE7` y 5 del código público del pedido cancelado. Nota: `RawData` está vacío; la búsqueda debe hacerse sobre `Log_s`. Secretos de `pc-api` reconfirmados: solo `db-connection-string` y `jwt-signing-key` con `secretRef`.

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

## 9. Checklist de cierre de Fase 7 (estado final 23/12/2026, CORR-06)

- [x] `Development` sincronizado con `origin/Development` en `0b9b19f…` (`HEAD` = `origin/Development`, reconfirmado con `git fetch origin` en CORR-06; solo documentación CORR-03/CORR-04/CORR-05/CORR-06 sin commit en el árbol de trabajo).
- [x] `ci.yml` corregido en `fe8bca5` (CORR-01): `deploy` solo desde `Development` (push o `workflow_dispatch` con `deploy=true`); `main`, otras ramas y `pull_request` bloqueados; environment `production` solo permite `Development`.
- [x] Ejecución del workflow del SHA actual en verde y desplegada (CORR-04): run `51247694563` (`push` a `Development`, SHA `0b9b19f…`, `conclusion=success`, aprobado por el revisor `JFrank20th`), imágenes `<SHA>` en `pc-api`, `pc-portal` y `pc-web`, migración idempotente sobre `coffee.dev` antes de `pc-api`, orden `pc-api` → `pc-portal` → `pc-web`, revisiones `pc-api--0000008`/`pc-api--0000009`, `pc-portal--0000008`, `pc-web--0000003` Healthy tráfico 100.
- [x] FQDN, certificado gestionado vigente (`hasta 2027-03-16`), probes/estado Healthy y health checks de las tres apps verificados el 23/12/2026 sobre las imágenes `<SHA>`: `pc-api /health` y `/health/ready` `200`, `pc-portal /login` `200`, `pc-web /api/health` `200`; `pc-web` `min 0 / max 1`, `0.5 CPU / 1Gi`.
- [x] CORS de `pc-api` solo con `pc-portal`; preflight desde `pc-web` `204` sin `Access-Control-Allow-Origin`; `pc-web` sin cabeceras CORS ni `Set-Cookie`.
- [x] Aislamiento de cookies activado en producción (CORR-04, Vía A): `Auth__Cookie__Domain` retirado de `pc-api` sin cambiar la imagen; `Set-Cookie` de `pc_at`/`pc_csrf` sin `Domain`; navegador perfil limpio con `pc-web` sin cookies `pc_at`/`pc_csrf` ni llamadas directas a `pc-api`, y Portal consumiendo `/api/backend/...` same-origin. Reconfirmado en CORR-05 (23/12/2026) con login real en `pc-portal` y navegación por `pc-web` con carrito/checkout: `pc-web` solo llamó a `pc-web`, sin `Cookie: pc_at`/`pc_csrf` ni CORS/`Set-Cookie`; Portal `/auth/me` siguió `200` y logout `204`. **Re-verificado en CORR-06:** Chrome headless limpio (172 peticiones solo a `pc-web`, 0 cookies/CORS/llamadas directas a `pc-api`, `document.cookie` vacío), cookie host-only sintética en Portal aislada (27 peticiones solo a `pc-portal`, `pc-web` en el mismo contexto con 40 peticiones sin `Cookie`), KQL 7 d con login `200`/`204`/`401`, refresh `200`/`403`/`401`, logout `204`, me `200`/`401`. `scripts/smoke-azure.ps1` no se re-ejecutó por falta de credenciales administrativas en la sesión (utilidad operativa opcional).
- [x] Smoke E2E real en producción (home, historia, tienda, ficha, pedido identificable, health checks, cold start) ejecutado, cancelado y con contenido QA retirado (CORR-05, 23/12/2026 ~05:21–05:30 UTC): producto/historia `SMOKE-FASE7` publicados por API administrativa del Portal, pedido `GRT-BEC789672E2CCEB1` (`SMOKE-FASE7-20261223T052232Z`) creado vía BFF con idempotencia verificada, consultado con `X-Order-Token` por cabecera, visible en `/web/pedidos`, cancelado con stock liberado (Portal 10→9→10) y contenido retirado (producto `Archivado`, historia eliminada, 0 medios, API pública/BFF `total: 0`). **Re-verificado en CORR-06:** logs KQL de la ventana confirman `POST /api/v1/web/products` `201`, `POST /api/v1/web/stories` `201`, `POST /api/public/v1/orders` `201` + reintento `200`, consulta `200`, cancelación `204`, limpieza `204`, marcas esperadas `SMOKE-FASE7` (22) y código (5); estado público actual `total: 0`, páginas/health `200`, `/pedido/GRT-BEC789672E2CCEB1` `200` con `Referrer-Policy: no-referrer` y `Cache-Control: no-store`. Observación residual no bloqueante: la lectura pública de catálogo sirvió stock 10 por caché de salida tras crear el pedido mientras Portal/API administrativa mostró 9; requiere cambio autorizado futuro.
- [x] Cost Management, presupuesto y logs (CORR-03, 23/12/2026): revisado ActualCost mes en suscripción (USD 40.115010), RG prod (USD 2.857011) y RG `AzureSql` (USD 37.257999, bases eliminadas); inventario limpio, SQL `coffee.dev` en oferta gratuita; presupuesto de suscripción `presupuesto-proyectocafe-sub` (USD 5/mes, Actual 60/80/100 %, sin Action Groups) creado con autorización del owner y verificado; KQL/logs en vivo sin secretos/PII; cuota Log Analytics dentro de límite (`Usage` 24 h 1.4379 MB vs 0.1 GB/día); Storage métricas reales (`UsedCapacity` 374 B, `Transactions` 4, `Egress` 4 292 B, `Ingress` 4 007 B). **Re-verificado en CORR-06 (23/12/2026):** mismas cifras de costo (suscripción USD 40.115010; RG prod USD 2.857011; RG `AzureSql` USD 37.257999; `coffee.dev`/Log Analytics/Container Apps USD 0), presupuesto de suscripción con `currentSpend` USD 40.115010 y avisos 60/80/100 activos; inventario 9 recursos esperados sin prohibidos; Log Analytics `PerGB2018`/30 d/`0.1 GB/día`/`RespectQuota`, `Usage` 30 d 22.1584 MB y 24 h 2.5487 MB; KQL 7 d 49 587 filas sin secretos/PII; Storage `UsedCapacity` 374 B, `Transactions` 3, `Egress` 3 087 B, `Ingress` 3 570 B; SQL `coffee.dev` CPU media 0.0208 %, storage máximo 33 292 288 B (~31.7 MiB), conexiones 20/0. Pendientes solo las alertas de Azure Monitor de Log Analytics/Storage bloqueadas por política $0 en `ALERTAS-COSTOS-PENDIENTES.md`.
- [x] Runbook, rollback por imagen previa y backup verificado sin costo documentados en este archivo.
- [ ] Opcional no ejecutado por decisión del negocio: dominio personalizado + certificado gestionado + DNS fuera de Azure; no se modificó DNS, ACA ni cookies/URLs por este motivo.
- [x] Fase 7 marcada como `- [x]` en `DOCS/PLAN-PC-WEB.md` en CORR-06 (23/12/2026), con el ítem opcional de dominio personalizado mantenido como `- [ ]`.
