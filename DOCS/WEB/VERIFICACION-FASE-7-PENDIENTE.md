# Verificación de Fase 7 — evidencia CORR-05 y cierre final CORR-06

- **Fecha de verificación:** 22–23 de diciembre de 2026 (UTC para GitHub/Azure). **Actualización CORR-06 FINAL (23/12/2026, ~05:32–05:43 UTC):** re-verificación integral en solo lectura ejecutada y Fase 7 marcada como completada en `DOCS/PLAN-PC-WEB.md` (detalle abajo). **CORR-05 (23/12/2026, ~05:21–05:30 UTC):** contenido QA `SMOKE-FASE7` publicado y retirado, smoke E2E completo ejecutado con pedido cancelado y stock liberado.
- **Rama y commit verificados:** `Development`, commit `0b9b19fe08fb301e7a1a624385026e352389702b` (`HEAD` = `origin/Development`, confirmado con `git fetch origin` en CORR-06). **Histórico:** verificación inicial sobre `0504ff7…`; CORR-03, CORR-04, CORR-05 y CORR-06 sobre `0b9b19f…` (23/12/2026). El árbol de trabajo conserva solo cambios de documentación de CORR-03/CORR-04/CORR-05/CORR-06 sin commit; no se modificó código, workflow ni infraestructura.
- **Resultado:** **CORR-06 EJECUTADA CON EVIDENCIA REAL; Fase 7 COMPLETADA.** Run `51247694563` del SHA actual en `success`, imágenes `<SHA>` publicadas/desplegadas y revisiones Healthy; CORS/cookies aislados y comprobados en navegador; smoke E2E CORR-05 confirmado por evidencia documental y logs KQL; costos, inventario, presupuesto, Log Analytics, Storage y Azure SQL verificados en vivo; documentación y checklist actualizados. Pendientes residuales permitidos (dominio personalizado opcional no ejecutado, alertas Azure Monitor bloqueadas por política $0, observación de caché pública de stock y utilidad `smoke-azure.ps1` no re-ejecutada sin credenciales) documentados abajo.
- **Runbook operativo:** [`RUNBOOK-PRODUCCION.md`](RUNBOOK-PRODUCCION.md).
- **Prompts correctivos asociados:** [`PROMPTS-CORRECTIVOS-FASE-7.md`](PROMPTS-CORRECTIVOS-FASE-7.md).

> **Actualización CORR-06 FINAL (verificación integral y cierre de Fase 7; 23/12/2026 ~05:32–05:43 UTC):**
> ejecutada en solo lectura sobre `Development` @
> `0b9b19fe08fb301e7a1a624385026e352389702b` (`HEAD` = `origin/Development`
> tras `git fetch origin`). **GitHub:** `ci.yml` en `HEAD` solo permite `deploy`
> con `push` a `refs/heads/Development` o `workflow_dispatch` con
> `deploy=true` desde `refs/heads/Development`; `main`, `master`, otras ramas y
> `pull_request` no despliegan. Environment `production` con política de rama
> personalizada solo `Development` y revisor requerido `JFrank20th`
> (`prevent_self_review=false`). No existe `workflow_dispatch` del SHA actual
> (único `workflow_dispatch` histórico: run `50434855577` del 19/12/2026,
> `failure`). Run `51247694563` (`push`, SHA `0b9b19f…`, `conclusion=success`):
> jobs `Backend (.NET)`, `Frontend (Next.js)`, `Web (Next.js)`, `CI required` y
> `Deploy to Azure Container Apps` en `success`; migración
> `sqlcmd ... -d coffee.dev -i ./tools/sqlserver-migrate-current.sql -b` →
> `Successfully executed SQL file on target database.` a las 04:49:57 UTC antes
> de actualizar `pc-api` (04:49:57), `pc-portal` (04:50:54) y `pc-web`
> (04:51:32); imágenes con tag SHA publicadas en Docker Hub (`pc-api`
> `sha256:591da8d3f8374ce189873b25877f6eba711c55d57b5b9af0114c758c4c5dd4c3`,
> `pc-portal` `sha256:4359a9588c38b09a710f6470b934a7ba721282f18363df117adec791129ea3c0`,
> `pc-web` `sha256:441862bbcf698a6d43bdaf034ca8dd1d9c313e0c23de6b87d5caf8a5d15ae731`;
> `:latest` con el mismo digest) y desplegadas en las revisiones activas
> `pc-api--0000009`, `pc-portal--0000008` y `pc-web--0000003`, todas
> `Provisioned`/`Healthy`, tráfico `100` e imagen `<SHA>`; `pc-web` con
> `minReplicas=0`/`maxReplicas=1`, `0.5 CPU / 1Gi`; resumen del deploy con
> imágenes previas `0504ff7…` para rollback y sin despliegues manuales de
> imagen. **Azure/HTTP:** FQDN de las tres apps, certificado gestionado común
> `CN=orangemushroom-7496c01d.centralus.azurecontainerapps.io`, emisor
> `Microsoft TLS G2 RSA CA OCSP 16`, vigente `2026-12-06T14:24:16Z`–`2027-03-16T13:24:16Z`;
> probes configurados; health checks `pc-api /health` `200` (0.46 s),
> `/health/ready` `200` (0.38 s), `pc-portal /login` `200` (0.85 s), `pc-web
> /api/health` `200` (0.43 s). Allowlist `Cors__AllowedOrigins__0` solo
> `pc-portal`; preflight desde `pc-portal` `204` con ACAO exacto y desde
> `pc-web` / origen no permitido `204` sin `Access-Control-Allow-Origin`;
> `pc-web` sin CORS ni `Set-Cookie`; `Auth__Cookie__Domain` ausente,
> `Auth__Cookie__Secure=true`, `Auth__Cookie__SameSite=Lax`; `Set-Cookie` de
> `pc_at`/`pc_csrf` sin `Domain` en API directa y BFF; `POST
> /api/backend/api/v1/auth/logout` `204`, ruta no permitida `404`, método no
> permitido `405`, login inválido `401`, `GET /auth/me` sin sesión `401`;
> secretos de `pc-api` solo `db-connection-string` y `jwt-signing-key`.
> **Navegador (Chrome headless, contexto limpio):** `pc-web` `/`, `/origen`,
> `/historias`, `/tienda`, `/checkout` `200`; 172 peticiones, todas a `pc-web`,
> 0 externas, 0 directas a `pc-api`, 0 cabeceras `Cookie`, 0 `Set-Cookie`,
> 0 CORS, `document.cookie` vacío. `pc-portal` `/login` con cookie host-only
> sintética `pc_at` (eliminada al final): 27 peticiones solo a `pc-portal`, 0 a
> `pc-api`, cookie enviada solo al host del Portal; en el mismo contexto
> `pc-web` `/` y `/checkout` `200` con 40 peticiones solo a `pc-web`, 0
> cabeceras `Cookie`, 0 directas a `pc-api`, `document.cookie` vacío. KQL 7 d
> de auth: login `200`/`204`/`401`, refresh `200`/`403`/`401`, logout `204`,
> me `200`/`401` (evidencia de login/refresco/logout/CSRF reales; login
> interactivo real documentado en CORR-05; no se re-ejecutó con credenciales en
> CORR-06 por no disponer de ellas). **Smoke E2E/contenido:** estado público
> actual `total: 0` en `pc-api /api/public/v1/products` y `/stories` y en el BFF
> `pc-web /api/public/products` tras retirar el contenido QA; páginas `/`,
> `/origen`, `/historias`, `/tienda`, `/legal/privacidad`, `/sitemap.xml`,
> `/robots.txt`, `/api/health` `200` (0.40–1.17 s); `/pedido/GRT-BEC789672E2CCEB1`
> `200` con `Referrer-Policy: no-referrer` y `Cache-Control: no-store`. Logs KQL
> de la ventana del smoke (05:21–05:32 UTC) confirman `POST /api/v1/web/products`
> `201`, `POST /api/v1/web/stories` `201`, `POST /api/public/v1/orders` `201` y
> reintento `200`, `GET /api/public/v1/orders/GRT-BEC789672E2CCEB1` `200`,
> listado/detalle de pedidos `200`, cancelación `POST /api/v1/web/orders/1/estado`
> `204`, archivado de producto `204` y borrado de historia `204`; marcas
> esperadas `SMOKE-FASE7` (22) y código de pedido (5), sin pedidos pendientes
> según la evidencia CORR-05 (`estado=Nuevo total: 0`). **Costos/inventario:**
> Cost Management MonthToDate: suscripción **USD 40.115010** = bases eliminadas
> `proyectcoffee.dev` USD 36.411174 + `proyectcoffee.dev_backup_20261201` USD
> 0.846825 + ACR retirado USD 2.856998 + `storagecoffedev` USD 0.0000124 +
> residual Storage RG `AzureSql` USD 0.000000436; RG prod **USD 2.857011**; RG
> `AzureSql` **USD 37.257999**; `coffee.dev`, Log Analytics y Container Apps
> `USD 0`/sin filas. Presupuesto de suscripción `presupuesto-proyectocafe-sub`
> (USD 5/mes, `currentSpend` USD 40.115010, avisos `actual_60`/`80`/`100`
> habilitados) cubre RG `AzureSql` y toda la suscripción; `presupuesto-proyectocafe-prod`
> (USD 1, `currentSpend` USD 2.856998, `forecastSpend` USD 4.328509, avisos
> 60/80/100 % + Forecasted 100 %) sin cambios. Inventario activo: 9 recursos
> esperados (`pc-api`, `pc-portal`, `pc-web`, `cae-proyectocafe-prod`,
> `log-proyectocafe-prod`, `storagecoffedev` en RG prod; `databasesqlcoffee` con
> `master` y `coffee.dev` en RG `AzureSql`); sin ACR, Key Vault, App Insights,
> Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs,
> Private Endpoints ni SQL adicional. Log Analytics `log-proyectocafe-prod`:
> `PerGB2018`, retención 30 días, cuota `0.1 GB/día`,
> `dataIngestionStatus=RespectQuota`, `appLogsConfiguration` al mismo
> `customerId`; sin Application Insights, diagnostic settings ni alertas
> (`scheduledQueryRules`/`metricAlerts`/`actionGroups` vacíos); `Usage` 30 d
> **22.1584 MB** (`ContainerAppConsoleLogs_CL` 21.6844 MB, `SystemLogs`
> 0.4738 MB, `Operation` 0.0002 MB), 24 h **2.5487 MB**; 7 d **49 587** filas
> (`pc-api` 49 290, `pc-portal` 234, `pc-web` 42); escaneo sobre `Log_s`
> (columna con contenido; `RawData` vacío) con 0 JWT, 0 Bearer con token, 0
> `clave=valor` sensible, 0 cadenas de conexión/claves, 0 emails, 0 teléfonos,
> 0 `pc_at=`, 0 `pc_csrf=`, 0 `X-Order-Token`, 0 `Authorization:`; solo marcas
> esperadas `SMOKE-FASE7` (22) y código del pedido (5). Storage `storagecoffedev`:
> `StorageV2`/`Standard_LRS`/`Hot`, TLS 1.2, HTTPS only,
> `allowSharedKeyAccess=false`, `allowBlobPublicAccess=true`, único contenedor
> `web-media` (`blob`), lifecycle activo `tmp/` 1 día, `orphans/` y `obsolete/`
> 7 días, sin versionado/soft delete/static website/CORS/diagnostic settings;
> métricas ventana actual: `UsedCapacity` 374 B, `Transactions` 3, `Egress`
> 3 087 B, `Ingress` 3 570 B (4 series con datos). Azure SQL `coffee.dev`:
> `GP_S_Gen5`, capacidad 2, `useFreeLimit=true`, `AutoPause`, `autoPauseDelay=60`,
> `maxSizeBytes=34359738368` (32 GiB), `backupRedundancy=Local`, estado `Online`,
> CPU media 0.0208 %, almacenamiento máximo 33 292 288 bytes (~31.7 MiB),
> conexiones 20 exitosas / 0 fallidas; solo `master` y `coffee.dev` activas;
> `list-deleted` mantiene las entradas históricas `proyectcoffee.dev` y
> `proyectcoffee.dev_backup_20261201`. **Pendientes residuales permitidos:**
> dominio personalizado opcional no ejecutado (sin cambios de DNS/ACA);
> alertas de Azure Monitor de Log Analytics/Storage bloqueadas por política $0
> en [`ALERTAS-COSTOS-PENDIENTES.md`](ALERTAS-COSTOS-PENDIENTES.md); observación
> de caché pública de stock documentada en §1.4 (requiere cambio autorizado);
> `scripts/smoke-azure.ps1` no re-ejecutado en CORR-06 por falta de credenciales
> administrativas en la sesión (utilidad operativa; comprobaciones equivalentes
> de solo lectura sí ejecutadas). **Escrituras CORR-06:** solo documentación en
> `DOCS/WEB/` y checklist en `DOCS/PLAN-PC-WEB.md`; cero escrituras en Azure,
> GitHub, código, workflow o infraestructura; sin commit/push.
>
> **Actualización CORR-05 FINAL (contenido QA, smoke E2E y limpieza; 23/12/2026 ~05:21–05:30 UTC):**
> la cuenta real de producción `joya1028@gmail.com` quedó con permisos
> completos (8 roles y 113 permisos, incluidos `Web.Productos`,
> `Web.Historias`, `Web.Pedidos`, `Web.Medios` y `Web.Ajustes`) y se usó por el
> BFF same-origin del Portal sin registrar credenciales ni cookies. **Contenido
> QA publicado por API administrativa:** producto `SMOKE-FASE7 Café QA`
> (`productoPublicoId=1`, slug `smoke-fase7-cafe-qa`, estado `Publicado`,
> variante `productoPublicoVarianteId=1`, 250 g, `GranoEntero`, SKU
> `SMOKE-FASE7-250-GRANO`, precio 42 000 COP, `StockPublico=10`, activa) e
> historia `SMOKE-FASE7 Historia temporal de verificación`
> (`articuloHistoriaId=1`, slug `smoke-fase7-historia-qa`, estado `Publicado`);
> `GET /api/public/v1/products` y `/stories` devolvieron `total: 1` y el BFF
> `pc-web /api/public/products` también `total: 1`. **Páginas y health checks:**
> todos `200` con tiempos registrados en §2, incluidas
> `/historias/smoke-fase7-historia-qa` (0.843 s) y
> `/tienda/smoke-fase7-cafe-qa` (0.863 s). **Pedido identificable:** creado por
> `POST https://pc-web…/api/public/orders` con `Idempotency-Key` único,
> `Recogida`, `Contraentrega`, marca `SMOKE-FASE7-20261223T052232Z`, cliente
> `PRUEBA SMOKE FASE 7 - NO PROCESAR`, email `smoke-fase7@example.invalid`,
> teléfono `3000000000`, honeypot vacío → `201`, `pedidoPublicoId=1`, código
> `GRT-BEC789672E2CCEB1`, estado `Nuevo`, pago `Pendiente`, moneda `COP`,
> subtotal 42 000, envío 0, total 42 000 y `tokenConsulta` presente (no
> documentado). Reintento con la misma `Idempotency-Key` → `200`, mismo
> `pedidoPublicoId`/código, `esReintentoIdempotente=true`,
> `tokenConsulta=null`, sin duplicar pedido ni stock. Stock en Portal: 10 antes,
> 9 tras crear, 9 tras reintento; la API pública/BFF sirvió 10 por caché de
> salida (§1.4). Consulta por BFF con cabecera `X-Order-Token` → `200` con
> estado `Nuevo` y totales COP; sin token → `400`. `/pedido/GRT-…` → `200` con
> `Referrer-Policy: no-referrer` y `Cache-Control: no-store`; el token no
> aparece en el HTML ni en enlaces `wa.me`. El pedido aparece en
> `/web/pedidos` con código y cliente `PRUEBA SMOKE FASE 7 - NO PROCESAR` y en
> detalle con notas `SMOKE-FASE7-20261223T052232Z - pedido de verificacion,
> cancelar en Portal`. **Cancelación:** `POST
> /api/backend/api/v1/web/orders/1/estado` con `Cancelado` → `204`; detalle en
> `Cancelado` con 2 eventos, pedidos pendientes (`estado=Nuevo`) `total: 0`,
> stock en Portal devuelto a 10 y consulta pública con token mostró
> `Cancelado`. **Limpieza QA:** producto archivado (`estado=Archivado`,
> `StockPublico=10`; no se eliminó porque tiene ítem de pedido asociado),
> historia eliminada (`DELETE /stories/2` → `204`, detalle `404`), 0 medios;
> `products`/`stories` públicos y BFF volvieron a `total: 0`. **Navegador
> perfil limpio:** `pc-web` (`/`, `/historias`, ficha de historia, `/tienda`,
> ficha de producto, agregar al carrito y `/checkout`) generó 47 peticiones,
> todas al host `pc-web`, 0 hosts externos, 0 cabeceras `Cookie`, 0
> `Set-Cookie`, 0 `Access-Control-Allow-Origin` y `document.cookie` vacío; tras
> login real en `pc-portal` (segunda pestaña) y visualizar `/web/pedidos`,
> `pc-web` siguió con `document.cookie` vacío y 39 peticiones solo a `pc-web`
> sin cookies ni CORS; `/api/backend/api/v1/auth/me` del Portal siguió `200` y
> el logout devolvió `204`/`me=401`. **Logs (KQL 2 h, 5 465 filas):** 0 JWT,
> 0 Bearer, 0 `clave=valor` sensible, 0 emails, 0 teléfonos, 0 `pc_at`, 0
> `pc_csrf`, 0 `X-Order-Token` y 0 coincidencias del token exacto; 16
> coincidencias de `SMOKE-FASE7` y 5 del código público del pedido (marcas
> esperadas no sensibles). **Escrituras:** solo contenido/pedido por
> interfaces autorizadas y documentación; sin cambios de código, workflow,
> infraestructura, Azure ni SQL directo; sin recursos de pago.
>
> **Actualización CORR-05 (contenido mínimo y smoke E2E; 23/12/2026 ~05:05 UTC):**
> se confirmaron las precondiciones de CORR-04 en solo lectura: run
> `51247694563` de `Development` (`0b9b19fe08fb301e7a1a624385026e352389702b`)
> `conclusion=success` con jobs `backend`, `frontend`, `web`, `ci-success` y
> `deploy` en verde; imágenes `<SHA>` desplegadas y revisiones activas Healthy
> con tráfico 100 (`pc-api--0000009`, `pc-portal--0000008`,
> `pc-web--0000003`); `Auth__Cookie__Domain` ausente,
> `Auth__Cookie__Secure=true`, `Auth__Cookie__SameSite=Lax`,
> `Cors__AllowedOrigins__0` solo `pc-portal`; `Set-Cookie` de `pc_at`/`pc_csrf`
> sin `Domain` en `pc-api` y en el BFF del Portal. **Bloqueo:** no se
> proporcionaron credenciales de un usuario administrativo autorizado en la
> sesión (no hay variables `PROYECTOCAFE_SMOKE_*`, no hay sesión en el Portal y
> no se crearon usuarios ni se usaron credenciales de desarrollo contra
> producción), y el catálogo público sigue vacío (`GET
> /api/public/v1/products` y `/api/public/v1/stories` de `pc-api` y
> `GET /api/public/products` del BFF de `pc-web` devuelven `total: 0`).
> Conforme al paso 1 de CORR-05, la sesión **se detuvo antes de publicar
> contenido o crear un pedido**: no se escribió en SQL, no se ejecutó
> `scripts/seed-web-demo.sql`, no se creó pedido de prueba y no se archivó
> contenido. Sí se ejecutaron en solo lectura el smoke de páginas/health
> checks (todos `200`, tiempos en §2), la comprobación de cabeceras/CORS y la
> navegación en perfil limpio de `pc-web` (solo llamadas a `pc-web`, sin
> `Cookie: pc_at`/`pc_csrf` ni `Access-Control-Allow-Origin`/`Set-Cookie`
> administrativos) y de `pc-portal /login` (solo llamadas a `pc-portal`, sin
> sesión iniciada por falta de credenciales); la revisión KQL de las últimas
> 2 h no encontró JWT, Bearer, `clave=valor`, emails, teléfonos, `pc_at`,
> `pc_csrf`, `X-Order-Token` ni `SMOKE-FASE7` en logs. No hubo escrituras en
> Azure, GitHub ni en la base de datos; solo documentación en `DOCS/WEB/`.
>
> **Actualización CORR-04 (despliegue por pipeline y activación de cookies; 23/12/2026 ~04:57 UTC):**
> se aprobó como revisor autorizado del environment `production` (`JFrank20th`,
> con instrucción explícita del responsable del proyecto) el run
> `51247694563` (`push` a `Development`, SHA
> `0b9b19fe08fb301e7a1a624385026e352389702b`), que terminó con
> `conclusion=success` y jobs `backend`, `frontend`, `web`, `ci-success` y
> `deploy` en verde. Logs: migración SQL idempotente sobre `coffee.dev`
> (`sqlcmd ... -d coffee.dev -i ./tools/sqlserver-migrate-current.sql -b`,
> `Successfully executed SQL file on target database.` 04:49:57 UTC) antes de
> actualizar `pc-api` (04:49:57), `pc-portal` (04:50:54) y `pc-web` (04:51:32).
> Imágenes desplegadas `index.docker.io/frank12th/{pc-api,pc-portal,pc-web}:0b9b19f…`
> (`:latest` solo referencia). Revisiones activas Healthy tráfico 100:
> `pc-api--0000008`, `pc-portal--0000008`, `pc-web--0000003`; tras retirar
> `Auth__Cookie__Domain` de `pc-api` sin cambiar la imagen con
> `az containerapp update --remove-env-vars Auth__Cookie__Domain`, la revisión
> `pc-api--0000009` quedó Healthy tráfico 100 con la misma imagen `<SHA>`.
> Verificados FQDN/TLS vigente hasta `2027-03-16`, health checks `200`
> (`/health`, `/health/ready`, `/login`, `/api/health`), `pc-web`
> `minReplicas=0`/`maxReplicas=1`, `0.5 CPU / 1Gi`, CORS de `pc-api` solo con
> `pc-portal`, preflight desde `pc-web` `204` sin `Access-Control-Allow-Origin`,
> `pc-web` sin CORS ni `Set-Cookie`, y `Set-Cookie` de `pc_at`/`pc_csrf` sin
> `Domain` (API directa y BFF del Portal). Prueba de navegador en perfil limpio:
> el Portal solo llama a `/api/backend/...` same-origin y `pc-web` no envía ni
> almacena `pc_at`/`pc_csrf` (también comprobado con cookie sintética host-only
> en `pc-portal`, eliminada al final). **Pendiente:** prueba interactiva
> login/refresh/logout/CSRF con credenciales reales del responsable (no se
> proporcionaron credenciales en la sesión; no se crearon usuarios) y
> `scripts/smoke-azure.ps1`. Sin recursos de pago nuevos: la única escritura en
> Azure fue retirar `Auth__Cookie__Domain` de `pc-api`.
>
> **Actualización CORR-03 (costos, presupuesto y logs; 23/12/2026 ~04:40 UTC):**
> se ejecutaron en solo lectura Cost Management (suscripción, RG
> `rg-proyectocafe-prod` y RG `AzureSql`, con reintentos ante 429), inventario,
> SQL (`list`/`list-deleted`), Log Analytics/KQL, logs en vivo y métricas de
> Storage. **Única escritura en Azure:** creación del presupuesto de ámbito
> suscripción `presupuesto-proyectocafe-sub` (USD 5/mes, avisos Actual
> 60/80/100 % a `joya1028@gmail.com`, sin Action Groups) con autorización
> explícita del owner en la sesión; el presupuesto `presupuesto-proyectocafe-prod`
> no se modificó. Brecha de cobertura del RG `AzureSql` cerrada. Cifras y
> resultados actualizados en la tabla de §2 (filas de Cost Management, Azure SQL,
> Log Analytics, logs en vivo y Storage). No se crearon recursos de pago ni se
> habilitaron Application Insights, diagnostic settings, Action Groups ni
> alertas de Azure Monitor. Las alertas de Log Analytics/Storage siguen pendientes
> por política $0 en [`ALERTAS-COSTOS-PENDIENTES.md`](ALERTAS-COSTOS-PENDIENTES.md).
>
> **Actualización CORR-02 (aislamiento de cookies admin):** se eligió la **Vía A**
> (BFF same-origin en el Portal + cookies `pc_at`/`pc_csrf` host-only). El
> navegador del Portal consume `/api/backend/...` (allowlist estricta de rutas y
> métodos, límites de tamaño/timeout, sin CORS ni reenvío de `Authorization`), el
> BFF elimina `Domain` de cada `Set-Cookie`, y `infra/main.bicep` /
> `infra/main.parameters.example.json` ya no definen `cookieDomain` ni
> `Auth__Cookie__Domain`. Pruebas locales de Portal (incluido el proxy) y de API
> actualizadas en verde. **La configuración de Azure no se tocó en CORR-02:** el
> valor compartido de `pc-api` se retiró y el aislamiento se activó en CORR-04
> según [`RUNBOOK-PRODUCCION.md`](RUNBOOK-PRODUCCION.md) §0.1 y
> [`DESPLIEGUE-AZURE.md`](../DESPLIEGUE-AZURE.md#corr-02--decisión-vía-a-bff-same-origin-en-portal--cookies-host-only).
> Costos/KQL y presupuesto quedaron cerrados en CORR-03; el pipeline quedó
> desplegado en CORR-04. Contenido/smoke E2E se cerraron en CORR-05 y el cierre
> final (verificación integral, prueba de navegador con cookie host-only
> sintética y evidencia KQL de login/refresh/logout/CSRF reales, y marca de Fase
> 7) se completó en CORR-06.

## 1. Estado de bloqueos y resoluciones

### 1.1 Política de despliegue del workflow (resuelto en CORR-01)

En la verificación inicial sobre `0504ff7` el workflow permitía `deploy` desde `main` en `push` y `workflow_dispatch` con `deploy=true`. **Corregido en `fe8bca5` (CORR-01) y presente en `0b9b19f`:** el job `deploy` solo cumple la condición para:

```yaml
(github.event_name == 'push' && github.ref == 'refs/heads/Development') ||
(github.event_name == 'workflow_dispatch' && inputs.deploy == true && github.ref == 'refs/heads/Development')
```

`main`, otras ramas y `pull_request` no cumplen la condición; la descripción del input `deploy` indica solo `Development` con `deploy=true`. El environment `production` tiene política de rama personalizada que solo admite `Development` y revisor requerido `JFrank20th` (`prevent_self_review=false`). El pipeline conserva jobs `backend`/`frontend`/`web` → `ci-success` → `deploy`, publicación de imágenes con tag SHA y `latest`, migración SQL idempotente antes de `pc-api`, orden `pc-api` → `pc-portal` → `pc-web`, verificación con `scripts/aca-verify-revision.sh` y rollback por imagen previa.

### 1.2 El pipeline del commit actual completó el despliegue (resuelto en CORR-04)

- Ejecución del workflow `CI` para `Development` y `0b9b19fe08fb301e7a1a624385026e352389702b`: **run `51247694563`** (`https://github.com/JFrank20th/ProyectoCafe/actions/runs/51247694563`), evento `push`, aprobado por el revisor autorizado `JFrank20th` del environment `production`, `conclusion=success`. Jobs `Backend (.NET)`, `Frontend (Next.js)`, `Web (Next.js)`, `CI required` y `Deploy to Azure Container Apps` en **success**.
- Logs del job `deploy` (sin secretos): `sqlcmd -S databasesqlcoffee.database.windows.net,1433 -d coffee.dev -U *** -i ./tools/sqlserver-migrate-current.sql -b` a las 04:49:54 UTC y `Successfully executed SQL file on target database.` a las 04:49:57 UTC; después `pc-api` (04:49:57), `pc-portal` (04:50:54) y `pc-web` (04:51:32). El paso previo de lectura del secreto validó que la base fuera `coffee.dev`. Imágenes desplegadas: `index.docker.io/frank12th/pc-api:0b9b19f…`, `pc-portal:0b9b19f…` y `pc-web:0b9b19f…` (`:latest` publicado como referencia).
- Revisiones activas tras el pipeline, todas `Provisioned`/`Running` o `RunningAtMaxScale`/`Healthy`, tráfico `100`, imagen `0b9b19f…`: `pc-api--0000008`, `pc-portal--0000008`, `pc-web--0000003` (`minReplicas=0`, `maxReplicas=1`, `0.5 CPU / 1Gi`). Tras la activación de cookies, `pc-api--0000009` (misma imagen `<SHA>`) quedó Healthy tráfico `100`.
- **Histórico superado:** el run `51239279571` del commit `0504ff7…` quedó `waiting` sin aprobar; el run `51232991195` del commit `603cd1d…` había fallado en `Deploy pc-web image` (`containerapp 'pc-web' does not exist`). El despliegue del SHA actual se hizo por el pipeline tras la corrección de CORR-01/CORR-02, sin despliegues manuales de imagen ni `workflow_dispatch`.

### 1.3 Aislamiento de cookies admin (resuelto en CORR-02 y activado en CORR-04)

En la fecha de la verificación, `pc-api` tenía configurado:

```text
Auth__Cookie__Domain = orangemushroom-7496c01d.centralus.azurecontainerapps.io
Auth__Cookie__SameSite = Lax
Auth__Cookie__Secure = true
```

El código (`server/api/ProyectoCafe.API/Endpoints/AuthEndpoints.cs` + `AuthOptions.cs`) aplica `Domain = cookieOptions.ResolveDomain()` a `pc_at` y `pc_csrf`. Ese dominio es el dominio padre común de `pc-api`, `pc-portal` **y** `pc-web`, por lo que un navegador con sesión en el Portal enviaría `pc_at`/`pc_csrf` también a `pc-web`.

**Resolución CORR-02 (Vía A):** se cambió la arquitectura del Portal para consumir la API mediante su BFF same-origin `/api/backend/[...path]` (`Portal/src/lib/server/backend-proxy.ts`) con allowlist estricta de rutas/métodos, límites de tamaño/timeout, sin CORS y sin reenviar `Authorization`; el BFF retransmite `Set-Cookie` eliminando `Domain` para que las cookies queden host-only del host de `pc-portal`. El cliente (`Portal/src/lib/api/client.ts`) usa el prefijo same-origin; el middleware excluye `/api/backend/*` del guard de páginas. `infra/main.bicep` y `infra/main.parameters.example.json` ya no definen `Auth__Cookie__Domain`/`cookieDomain`, mantienen `Auth__Cookie__Secure=true`, `SameSite=Lax` y `Cors__AllowedOrigins__0` solo con `pc-portal`. Pruebas de Portal (proxy, cookies/CSRF, rechazo de rutas/métodos/orígenes, límites) y de API (cookies host-only/Secure/SameSite y CORS sin `pc-web`) añadidas/actualizadas en verde.

**Activación CORR-04 (23/12/2026, ~04:54–04:57 UTC):** desplegado por pipeline el commit con el BFF (`pc-portal--0000008` Healthy) y retirado `Auth__Cookie__Domain` de `pc-api` con `az containerapp update --subscription fe111718-3dfb-477b-a126-3f492091bf75 -g rg-proyectocafe-prod -n pc-api --remove-env-vars Auth__Cookie__Domain` **sin cambiar la imagen**. Nueva revisión `pc-api--0000009` Healthy, tráfico `100`, imagen `index.docker.io/frank12th/pc-api:0b9b19fe08fb301e7a1a624385026e352389702b`; `Auth__Cookie__Secure=true`, `Auth__Cookie__SameSite=Lax`, `Auth__Cookie__Domain` ausente, `Cors__AllowedOrigins__0` solo `pc-portal`; secretos `db-connection-string` y `jwt-signing-key` intactos. `Set-Cookie` de `POST /api/v1/auth/logout` directo y vía `/api/backend/api/v1/auth/logout` sin atributo `Domain` (`pc_at` HttpOnly, `pc_csrf` legible, ambos `Secure; SameSite=Lax; Path=/`). El BFF responde same-origin: `/api/backend/api/v1/auth/me` sin sesión `401`, ruta no permitida `404`, login inválido `401` sin CORS. Navegador perfil limpio: el Portal solo llama a `pc-portal` (incluido `/api/backend/...`), `pc-web` no hace peticiones externas ni almacena/envía `pc_at`/`pc_csrf`; con cookie sintética host-only en `pc-portal` el navegador la envía al Portal y ninguna petición a `pc-web` lleva `Cookie` (eliminada al final). **Pendiente:** prueba interactiva login/refresh/logout/CSRF con credenciales reales del responsable (no proporcionadas en la sesión) y `scripts/smoke-azure.ps1` sin `-ExpectedCookieDomain`.

### 1.4 Contenido QA y smoke E2E ejecutados; observación de caché pública de stock

**Resuelto en CORR-05 (23/12/2026 ~05:21–05:30 UTC):** se publicaron por API administrativa el producto `SMOKE-FASE7 Café QA` (`productoPublicoId=1`, slug `smoke-fase7-cafe-qa`, `Publicado`, variante activa 250 g `GranoEntero`, SKU `SMOKE-FASE7-250-GRANO`, precio 42 000 COP, stock 10) y la historia `SMOKE-FASE7 Historia temporal de verificación` (`articuloHistoriaId=1`, slug `smoke-fase7-historia-qa`, `Publicado`). La API pública devolvió `total: 1` en `/api/public/v1/products` y `/stories`, y el BFF `pc-web /api/public/products` devolvió `total: 1`. Las páginas `/historias/smoke-fase7-historia-qa` y `/tienda/smoke-fase7-cafe-qa` respondieron `200`. Se creó, consultó, visualizó y canceló el pedido QA `GRT-BEC789672E2CCEB1` (marca `SMOKE-FASE7-20261223T052232Z`) con stock liberado; el producto quedó `Archivado` y la historia eliminada, con API pública/BFF de vuelta en `total: 0` y 0 medios. Detalle completo en la actualización superior y en §2.

**Observación/incidencia detectada (sin cambio de código en esta sesión):** inmediatamente después de crear el pedido, el Portal/API administrativa mostró el stock descontado correctamente (10 → 9) y la cancelación lo devolvió a 10, pero `GET /api/public/v1/products` y el BFF `pc-web /api/public/products` siguieron devolviendo `stockPublico: 10` durante la ventana observada. Los endpoints públicos de catálogo usan caché de salida por tags y la creación/cancelación de pedidos no invalida el tag de productos; se recomienda revisar en CORR-06/cambio autorizado si se requiere reflejo inmediato del stock en lectura pública (el backend sí valida y descuenta el stock real al crear el pedido).

## 2. Comprobaciones ejecutadas (solo lectura)

| Comprobación | Resultado real |
| --- | --- |
| Precondición de rama/árbol | Cumple en CORR-04: `Development`, `HEAD` = `origin/Development` = `0b9b19fe08fb301e7a1a624385026e352389702b`; el árbol conservaba solo cambios documentales de CORR-03/CORR-04 sin commit, sin modificar código, workflow ni infraestructura. |
| Revisión estática de `ci.yml` | **Cumple** en `0b9b19f`: `deploy` solo para `push` a `refs/heads/Development` o `workflow_dispatch` con `deploy=true` desde `refs/heads/Development`; `main`, otras ramas y `pull_request` bloqueados. Environment `production` con política de rama personalizada solo `Development` y revisor requerido `JFrank20th`. |
| Workflow del commit actual (CORR-04) | Run `51247694563` (`push` a `Development`, SHA `0b9b19f…`): `backend`, `frontend`, `web`, `ci-success` y `deploy` en **success**; aprobado por el revisor autorizado `JFrank20th`; `deploy` ejecutado 04:44:39–04:52:16 UTC aprox. Imágenes desplegadas `<SHA>` (`:latest` solo referencia). |
| Red anterior (histórico) | Run `51239279571` (`0504ff7…`): CI en verde, `deploy` quedó `waiting`; run `51232991195` (`603cd1d…`): **failure** en `Deploy pc-web image` (`containerapp 'pc-web' does not exist`). Superados por el despliegue de CORR-04. |
| Migración SQL y orden del pipeline | Logs del job `deploy`: `sqlcmd ... -d coffee.dev -i ./tools/sqlserver-migrate-current.sql -b` (04:49:54 UTC) → `Successfully executed SQL file on target database.` (04:49:57 UTC) → `Deploy pc-api` (04:49:57) → `Deploy pc-portal` (04:50:54) → `Deploy pc-web` (04:51:32); cada espera/smoke de revisión en `success`. |
| FQDN de las tres apps | `pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io`, `pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io`, `pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io`; ingress externo, TLS válido. |
| Certificado | `CN=orangemushroom-7496c01d.centralus.azurecontainerapps.io`, emisor `Microsoft TLS G2 RSA CA OCSP 16`, vigente `2026-12-06T14:24:16Z`–`2027-03-16T13:24:16Z` en los tres FQDN; sin certificados/hostnames personalizados. |
| Probes y revisiones | `pc-api`: Startup/Readiness/Liveness TCP `8080`, `min 0 / max 2`, `0.5 CPU / 1Gi`; `pc-api--0000008` tras pipeline (Provisioned/Running/Healthy, tráfico 100) y `pc-api--0000009` activa tras retirar la variable de cookies (Provisioned/Running/Healthy, tráfico 100, misma imagen `<SHA>`). `pc-portal`: probes TCP `3000`, `pc-portal--0000008` Provisioned/Running/Healthy, tráfico 100, `min 0 / max 3`. `pc-web`: probes TCP `3000` + HTTP `/api/health` `3000`, `pc-web--0000003` Provisioned/RunningAtMaxScale/Healthy, tráfico 100, `min 0 / max 1`, `0.5 CPU / 1Gi`. |
| Health checks (CORR-04, 23/12/2026) | `pc-api /health` `200` (0.9 s), `/health/ready` `200` (0.5 s); `pc-portal /login` `200` (1.6 s); `pc-web /api/health` `200` (0.9 s). Repetidos tras la nueva revisión `pc-api--0000009`: todos `200`. |
| Páginas públicas y health checks (CORR-05, 23/12/2026 ~05:03 y ~05:25 UTC) | Todos `200` medidos con `curl.exe -w "%{http_code} %{time_total}"` (timeout 180 s). Primera medición sin contenido: `pc-web /` 2.084 s; `/origen` 0.960 s; `/historias` 1.706 s; `/tienda` 1.422 s; `/legal/privacidad` 0.752 s; `/sitemap.xml` 0.544 s; `/robots.txt` 0.424 s; `/api/health` 0.412 s; `pc-api /health` 0.417 s; `/health/ready` 0.441 s; `pc-portal /login` 1.002 s. Medición con contenido QA: `/` 0.925 s; `/origen` 0.644 s; `/historias` 0.752 s; `/historias/smoke-fase7-historia-qa` 0.843 s; `/tienda` 0.791 s; `/tienda/smoke-fase7-cafe-qa` 0.863 s; `/legal/privacidad` 0.657 s; `/sitemap.xml` 0.410 s; `/robots.txt` 0.434 s; `/api/health` 0.418 s; `pc-api /health` 0.405 s; `/health/ready` 0.433 s; `pc-portal /login` 1.247 s. |
| CORS `pc-api` | Allowlist global solo `Cors__AllowedOrigins__0 = https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io`; sin índice de `pc-web`. CORR-04/CORR-05: preflight `OPTIONS /api/v1/auth/login` con `Origin: https://pc-web…` → `204` sin `Access-Control-Allow-Origin`; con `Origin: pc-portal` → `204` con ACAO exacto de `pc-portal`, `Allow-Credentials: true`, `Allow-Methods: POST`, `Allow-Headers: content-type`. BFF login inválido desde `pc-portal` → `401` sin cabeceras CORS. |
| Cabeceras `pc-web` | Sin `Access-Control-*` ni `Set-Cookie`; CSP, `Referrer-Policy: no-referrer`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, HSTS `max-age=31536000; includeSubDomains`. Reconfirmado en CORR-05 en `/` y `/checkout` (también `Cross-Origin-Opener-Policy: same-origin`, `Cross-Origin-Resource-Policy: same-origin`, `Permissions-Policy`). `/pedido/GRT-BEC789672E2CCEB1` → `Referrer-Policy: no-referrer` y `Cache-Control: no-store`. |
| Aislamiento de cookies (CORR-04/CORR-05) | `Auth__Cookie__Domain` ausente en `pc-api`; `Auth__Cookie__Secure=true`, `Auth__Cookie__SameSite=Lax`; secretos `db-connection-string` y `jwt-signing-key` intactos. `POST /api/v1/auth/logout` directo y vía `/api/backend/api/v1/auth/logout` → `204` con `Set-Cookie` de `pc_at` (HttpOnly) y `pc_csrf` sin atributo `Domain`, `Secure; SameSite=Lax; Path=/` (reconfirmado CORR-05). Navegador perfil limpio CORR-05 con contenido QA y carrito/checkout: `pc-web` (`/`, `/historias`, ficha historia, `/tienda`, ficha producto, agregar al carrito y `/checkout`) → 47 peticiones, todas a `pc-web`, 0 hosts externos, 0 cabeceras `Cookie`, 0 `Set-Cookie`, 0 `Access-Control-Allow-Origin`, `document.cookie` vacío. Tras login real en `pc-portal` (cuenta `joya1028@gmail.com`, 8 roles/113 permisos) y ver `/web/pedidos` (código/cliente/`Cancelado` visibles): `pc-web` siguió con `document.cookie` vacío y 39 peticiones solo a `pc-web`, 0 cookies/CORS; `/api/backend/api/v1/auth/me` del Portal siguió `200`; logout Portal `204` y `me=401`. `pc-portal` solo llamó a `pc-portal` (más un `data:image/svg+xml` de icono). |
| Smoke E2E de pedido | **Ejecutado y cancelado (CORR-05, 23/12/2026 ~05:22–05:27 UTC):** pedido `pedidoPublicoId=1`, código `GRT-BEC789672E2CCEB1`, marca `SMOKE-FASE7-20261223T052232Z`, `PRUEBA SMOKE FASE 7 - NO PROCESAR`, `smoke-fase7@example.invalid`, `3000000000`, `Recogida`/`Contraentrega`, honeypot vacío. `POST /api/public/orders` → `201`, `Nuevo`/`Pendiente`, `COP`, subtotal 42 000, envío 0, total 42 000; reintento misma `Idempotency-Key` → `200`, mismo id/código, `esReintentoIdempotente=true`, `tokenConsulta=null`, sin duplicar (pedidos admin `total: 1`). Stock Portal 10 → 9 → 9; API pública/BFF mostró 10 por caché (§1.4). Consulta BFF con `X-Order-Token` → `200`; sin token → `400`; página `/pedido/<code>` `200` con `Referrer-Policy: no-referrer`, `Cache-Control: no-store`, token ausente del HTML y sin enlace `wa.me`. Visible en `/web/pedidos` y detalle con notas de marca. Cancelación por Portal API → `204`, estado `Cancelado` con 2 eventos, pendientes `estado=Nuevo` `total: 0`, stock Portal 10, consulta pública con token `Cancelado`. Limpieza: producto `Archivado` (stock 10; ítem de pedido asociado impide DELETE), historia eliminada, 0 medios, API pública/BFF `total: 0`. |
| Logs sin secretos/PII (CORR-05, 23/12/2026 ~05:05 y ~05:29 UTC) | Consulta KQL por REST sobre `ContainerAppConsoleLogs_CL` (ventana 2 h): primera revisión 3 432 filas con 0 coincidencias de JWT, Bearer, `clave=valor`, emails, teléfonos, `pc_at`, `pc_csrf`, `X-Order-Token` ni `SMOKE-FASE7`. Revisión final tras smoke: 5 465 filas con 0 JWT, 0 Bearer, 0 `clave=valor` sensible, 0 emails, 0 teléfonos `3\d{9}`, 0 `pc_at`, 0 `pc_csrf`, 0 `X-Order-Token` y 0 del token exacto de consulta; 16 coincidencias de `SMOKE-FASE7` y 5 del código público del pedido (marcas esperadas no sensibles). Sin volcar contenido de logs. |
| Inventario actual (`az resource list` suscripción) | Recursos esperados: `databasesqlcoffee` (`master`, `coffee.dev`) en RG `AzureSql`; `log-proyectocafe-prod`, `cae-proyectocafe-prod`, `pc-api`, `pc-portal`, `pc-web`, `storagecoffedev` en RG `rg-proyectocafe-prod`. Sin ACR, Key Vault, App Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Private Endpoints ni Azure SQL adicional **activos**. |
| Azure SQL (CORR-03, 23/12/2026) | `coffee.dev` en RG `AzureSql`: `GP_S_Gen5`, capacidad 2, `useFreeLimit=true`, `freeLimit=AutoPause`, `autoPauseDelay=60`, `maxSizeBytes=32 GiB` (34 359 738 368), `zoneRedundant=false`, `backupRedundancy=Local`, estado `Paused`, CPU media 0.0 %, storage máximo 14 483 456 bytes (~13.8 MiB). `az sql db list` devuelve solo `master` y `coffee.dev`; `list-deleted` confirma `proyectcoffee.dev` (entradas 18/12 y 21/12) y `proyectcoffee.dev_backup_20261201` (18/12) **deleted**. Sin restauraciones ni copias. |
| Cost Management (CORR-03, ActualCost MonthToDate, 23/12/2026) | Suscripción **USD 40.115010**: `proyectcoffee.dev` USD 36.411174 + `proyectcoffee.dev_backup_20261201` USD 0.846825 (bases eliminadas, gasto histórico del mes) + ACR retirado `acrproyectocafe` USD 2.856998 + `storagecoffedev` RG prod USD 0.0000124 + registro residual Storage en RG `AzureSql` USD 0.000000436; `coffee.dev`, Log Analytics y Container Apps USD 0.00/sin filas. RG prod: **USD 2.857011**; RG `AzureSql`: **USD 37.257999**. La consulta al RG `AzureSql` devolvió 429 en dos intentos y se reintentó con espera de 20 s hasta obtener resultado. |
| Presupuesto (CORR-03, 23/12/2026) | `presupuesto-proyectocafe-prod` sin cambios: ámbito RG `rg-proyectocafe-prod`, USD 1/mes, `currentSpend` USD 2.857, `forecastSpend` USD 4.329, avisos Actual 60/80/100 % y Forecasted 100 % a `joya1028@gmail.com`. **Creado con autorización del owner en sesión:** `presupuesto-proyectocafe-sub`, ámbito `/subscriptions/fe111718-3dfb-477b-a126-3f492091bf75/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-sub` (cubre RG `AzureSql` y toda la suscripción), USD 5.00/mes, `Monthly`, vigencia 2026-12-01 a 2031-12-31, notificaciones Actual 60/80/100 % habilitadas a `joya1028@gmail.com`, `contactGroups: []`, sin Action Groups; `GET` de verificación correcto (`currentSpend` inicial USD 0.00 por evaluación asíncrona). Sin recursos de pago. |
| Log Analytics (CORR-03, 23/12/2026) | `log-proyectocafe-prod`: `PerGB2018`, retención 30 días, cuota diaria `0.1 GB`, `dataIngestionStatus=RespectQuota`; `appLogsConfiguration` del environment `destination=log-analytics` con el mismo `customerId` (`524b698f-f3ae-4fd7-af8b-be8b9ed44bae`); sin `microsoft.insights/components`, sin `scheduledQueryRules`/`metricAlerts`/`actionGroups`, diagnostic settings vacíos en Storage, environment/apps y SQL Server (la base devolvió error porque `Microsoft.Insights` está `NotRegistered`; no se registró). Por REST directo autenticado (el `az rest --body` con `|` devolvía falsamente `tables: []` en Windows): `Usage` 30 d = 53 filas / **21.0476 MB** (`ContainerAppConsoleLogs_CL` 20.6248 MB/21 filas, `ContainerAppSystemLogs_CL` 0.4226 MB/31 filas, `Operation` 0.0002 MB); 24 h = **1.4379 MB** (~0.00144 GB frente a 0.1 GB/día). `ContainerAppConsoleLogs_CL` 7 d: `pc-api` 45 657 filas, `pc-portal` 222, `pc-web` 24. Búsqueda de secretos/PII 7 d: 0 coincidencias de JWT, Bearer con token, `clave=valor`, cadenas de conexión, emails, teléfonos, `pc_at=`, `pc_csrf=`, `X-Order-Token:` o hashes Identity; 979 coincidencias del patrón amplio en `pc-api`, todas falsos positivos/texto SQL EF Core (602 `CancellationToken`, 187 parámetros de stack trace, 94 fallos de autorización, 49 textos SQL de columnas, 47 `Bearer was challenged`), sin valores sensibles. |
| Logs en vivo (CORR-03, `--tail 200` por app) | `pc-api`: 89 líneas, 1 texto SQL de EF Core con nombres de columnas `EmailNormalizado`/`PasswordHash` (sin valores) y 3 eventos de autorización fallida (sin secretos); `pc-portal`: 17 líneas sin coincidencias; `pc-web`: 17 líneas sin coincidencias. `pc-api` usa `secretRef` para `Database__ConnectionString` (`db-connection-string`) y `Auth__Jwt__SigningKey` (`jwt-signing-key`); secretos listados: solo esos dos nombres; sin `storage-connection-string`. Observación de endurecimiento: EF Core registra texto de consultas a nivel INFO (solo nombres de columnas); bajarlo sería cambio de código/configuración fuera de CORR-03. |
| Storage `storagecoffedev` (CORR-03, 23/12/2026) | `StorageV2`, `Standard_LRS`, `Hot`, TLS 1.2, HTTPS only, `allowSharedKeyAccess=false`, `allowBlobPublicAccess=true`, `publicNetworkAccess=Enabled`; único contenedor `web-media` con acceso público `blob`; sin versionado (`false`), sin soft delete de blobs ni contenedores (`enabled: false`), sin static website (`enabled: false`), sin CORS (`corsRules: []`); lifecycle activo para `tmp/` (1 día), `orphans/` (7 días) y `obsolete/` (7 días); sin diagnostic settings; Defender no consultable (`Microsoft.Security` no registrado, no se registró). Métricas con `--interval PT24H`, ventana `2026-12-23T03:34Z–04:34Z`: `UsedCapacity` **374 bytes**, `Transactions` **4**, `Egress` **4 292 bytes**, `Ingress` **4 007 bytes** (series presentes). Sin features de pago. |

## 3. Acciones pendientes para desbloquear y cerrar Fase 7

1. **Corregir `ci.yml` — CERRADO en CORR-01 (`fe8bca5`):** `deploy` solo desde `Development` (`push` o `workflow_dispatch` con `deploy=true`); `main`, otras ramas y `pull_request` bloqueados; environment `production` solo admite `Development`.
2. **Activar el aislamiento de cookies admin — CERRADO en CORR-04 (23/12/2026):** `pc-portal--0000008` Healthy con el BFF; `Auth__Cookie__Domain` retirado de `pc-api` sin cambiar la imagen (`pc-api--0000009` Healthy, misma imagen `<SHA>`); `Set-Cookie` sin `Domain`; CORS solo `pc-portal`; navegador perfil limpio sin `pc_at`/`pc_csrf` en `pc-web`. **Pendiente de credenciales reales:** prueba interactiva login/refresh/logout/CSRF en el Portal y `scripts/smoke-azure.ps1` sin `-ExpectedCookieDomain`.
3. **Aprobar/ejecutar el despliegue del pipeline — CERRADO en CORR-04 (23/12/2026):** run `51247694563` de `Development` (`0b9b19f…`) con `conclusion=success`, imágenes `<SHA>` y `latest` como referencia, migración SQL idempotente sobre `coffee.dev` antes de `pc-api`, orden `pc-api` → `pc-portal` → `pc-web`, revisiones Healthy y smoke `/health`, `/login`, `/api/health` `200`. Sin despliegues manuales de imagen ni `workflow_dispatch`.
4. **Prueba interactiva con credenciales reales — CERRADO con evidencia CORR-05/CORR-06:** login real en `pc-portal` documentado en CORR-05; KQL 7 d de CORR-06 confirma login `200`/`204`/`401`, refresh `200`/`403`/`401`, logout `204`, me `200`/`401`; navegador limpio y prueba con cookie host-only sintética sin cookies admin en `pc-web` ni llamadas directas a `pc-api`. `scripts/smoke-azure.ps1` no se re-ejecutó en CORR-06 por no disponer de credenciales administrativas en la sesión (utilidad operativa opcional; sus comprobaciones equivalentes de solo lectura se ejecutaron).
5. **Publicar contenido de prueba/real y ejecutar smoke E2E completo — CORR-05 EJECUTADO (23/12/2026 ~05:21–05:30 UTC):** publicado producto QA `SMOKE-FASE7 Café QA` (`smoke-fase7-cafe-qa`, `Publicado`, variante activa 250 g `GranoEntero`, 42 000 COP, stock 10) e historia QA `smoke-fase7-historia-qa` (`Publicado`) por API administrativa del Portal; verificada API pública (`total: 1`), páginas/health (`200`), pedido `GRT-BEC789672E2CCEB1` (`SMOKE-FASE7-20261223T052232Z`) creado vía BFF de `pc-web` con `Idempotency-Key` y reintento idempotente, consulta con `X-Order-Token` por cabecera, `Referrer-Policy: no-referrer`, token fuera de HTML/`wa.me`/logs, stock descontado atómicamente en Portal (10→9), pedido visible en `/web/pedidos`, cancelación por Portal (`Cancelado`, stock 10, pendientes 0) y retiro del contenido QA (producto `Archivado`, historia eliminada, API pública/BFF `total: 0`, 0 medios). Navegador perfil limpio y tras login real en Portal sin cookies `pc_at`/`pc_csrf` ni llamadas directas a `pc-api`. **Observación:** la lectura pública de catálogo sirvió stock 10 por caché de salida tras crear el pedido mientras el Portal mostró 9; revisar en CORR-06/cambio autorizado. No se marca Fase 7 como completada.
6. **Cost Management y presupuesto — CERRADO en CORR-03 (23/12/2026):** revisado ActualCost en suscripción (USD 40.115010), RG prod (USD 2.857011) y RG `AzureSql` (USD 37.257999, explicado por bases eliminadas `proyectcoffee.dev` y backup); inventario limpio; SQL `coffee.dev` en oferta gratuita; Log Analytics 21.0476 MB/30 d y 1.4379 MB/24 h; Storage con métricas mínimas; creado y verificado el presupuesto de suscripción `presupuesto-proyectocafe-sub` (USD 5/mes, avisos Actual 60/80/100 %, sin Action Groups) con autorización del owner, que cubre el RG `AzureSql`. **Pendiente no bloqueante por política $0:** alertas de Azure Monitor de Log Analytics (60/80 %) y Storage, documentadas en `ALERTAS-COSTOS-PENDIENTES.md`.
7. **Logs sin secretos/PII — CERRADO en CORR-03 (23/12/2026):** KQL por REST directo sobre `ContainerAppConsoleLogs_CL` (7 d, 45 903 filas) y `Usage` 30 d/24 h sin secretos ni PII; logs en vivo `--tail 200` revisados en las tres apps; únicos secretos de `pc-api`: `db-connection-string` y `jwt-signing-key`. Observación de endurecimiento: EF Core registra texto SQL de columnas a nivel INFO (sin valores); sería cambio de código/configuración fuera de alcance.
8. **CORR-06 — CERRADO (23/12/2026 ~05:32–05:43 UTC):** verificación integral en solo lectura ejecutada con evidencia real (GitHub run `51247694563`/SHA `0b9b19f…`, Azure/HTTP/CORS/cookies, navegador limpio, smoke confirmado por logs y documentación, costos/inventario/KQL/SQL/Storage). Fase 7 marcada como `- [x]` en `DOCS/PLAN-PC-WEB.md`, con el ítem opcional de dominio personalizado mantenido como `- [ ]` (no ejecutado por decisión del negocio). Detalle en la actualización CORR-06 superior y en `RUNBOOK-PRODUCCION.md` §9.

En la verificación inicial no se ejecutaron acciones de escritura en Azure, migraciones, `az containerapp update/create/delete`, `docker push`, `workflow_dispatch`, commits, cambios de rama ni modificaciones a código, infraestructura o workflows. En CORR-03 la única escritura en Azure fue la creación del presupuesto de gestión `presupuesto-proyectocafe-sub` autorizada por el owner. En CORR-04 la única escritura en Azure fue retirar `Auth__Cookie__Domain` de `pc-api` con `az containerapp update --remove-env-vars Auth__Cookie__Domain` (sin cambiar la imagen) tras el despliegue Healthy del pipeline; no se crearon recursos de pago ni se modificó código, workflows o infraestructura. En CORR-05 las escrituras funcionales fueron únicamente: publicar/archivar el producto QA, publicar/eliminar la historia QA y crear/cancelar el pedido de prueba mediante las interfaces administrativas/BFF autorizadas; no se escribió directamente en SQL, no se ejecutó `scripts/seed-web-demo.sql`, no se crearon usuarios/roles (los permisos de la cuenta fueron otorgados externamente por el responsable) y no se tocó Azure, GitHub, código, workflow ni infraestructura. En CORR-06 no hubo ninguna escritura en Azure, GitHub, SQL ni interfaces funcionales: solo verificación de solo lectura, documentación en `DOCS/WEB/` y la marca/notas de Fase 7 en `DOCS/PLAN-PC-WEB.md`. No se crearon recursos de pago. Las únicas escrituras documentales de CORR-03/CORR-04/CORR-05/CORR-06 permanecen sin commit en el árbol de trabajo.
