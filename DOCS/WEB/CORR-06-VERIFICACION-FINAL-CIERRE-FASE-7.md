# CORR-06 — Verificación final integral y cierre de Fase 7

**Sesión:** correctiva 6 de 6 · **Depende de:** CORR-01 a CORR-05 completados y verificados
**Permisos de escritura de esta sesión:** documentación en `DOCS/WEB/` y, solo si todas las verificaciones se ejecutaron realmente y el despliegue del pipeline está confirmado, la marca de Fase 7 en `DOCS/PLAN-PC-WEB.md`. No modificar código, workflows ni infraestructura; no escribir en Azure (solo lectura); no hacer commit/push salvo instrucción expresa del usuario.

## Contexto

Fase 7 quedó bloqueada el 22–23/12/2026 por: workflow que permitía deploy desde `main`; run del commit actual en `waiting` y producción en SHA anterior con run fallido en `pc-web`; `Auth__Cookie__Domain` compartido con `pc-web`; catálogo/stories vacíos sin smoke E2E de pedido; brecha de presupuesto RG `AzureSql` y consulta KQL vacía. Los prompts CORR-01 a CORR-05 deben haber resuelto y documentado cada punto.

## Objetivo

Re-verificar de forma integral y real el estado de producción y de la gobernanza de costos; actualizar la evidencia documental; y marcar Fase 7 como completada en `DOCS/PLAN-PC-WEB.md` únicamente si todo está confirmado.

## Precondiciones

1. Checkout limpio de `Development` sincronizado con `origin/Development`:
   ```powershell
   Set-Location C:\ProyectoCafe
   git branch --show-current          # Development
   git status --porcelain=v1          # vacío (salvo cambios documentales de esta sesión)
   git fetch origin
   git rev-parse HEAD
   git rev-parse origin/Development   # deben coincidir
   ```
2. Revisar `DOCS/WEB/VERIFICACION-FASE-7-PENDIENTE.md`, `DOCS/WEB/RUNBOOK-PRODUCCION.md` y los informes de CORR-01 a CORR-05. Si falta evidencia de alguna corrección, no marcar Fase 7; reportar el bloqueo.

## Verificaciones obligatorias (todas reales, solo lectura en Azure/GitHub)

1. **Política de workflow:** `ci.yml` en `HEAD` solo permite `deploy` desde `refs/heads/Development` (push o `workflow_dispatch` con `deploy=true`); `main`/`master`/otras ramas/`pull_request` no despliegan; environment `production` restringido a `Development`; pipeline conserva validaciones, build/push de imágenes SHA+latest, migración idempotente, orden `pc-api` → `pc-portal` → `pc-web`, verificación Healthy y rollback por imagen previa.
2. **Pipeline y despliegue:** localizar el run de `ci.yml` del SHA actual de `Development`; confirmar `conclusion=success`, jobs `backend`/`frontend`/`web`/`ci-success`/`deploy` en verde (sin `workflow_dispatch` desde otra rama ni despliegue manual de imagen); confirmar imágenes `pc-api:<SHA>`, `pc-portal:<SHA>`, `pc-web:<SHA>` publicadas y desplegadas; migración aplicada antes de actualizar `pc-api`; revisiones activas `Healthy` con tráfico `100` e imagen `<SHA>` en las tres apps; `pc-web` con `minReplicas=0`/`maxReplicas=1`, `0.5 CPU / 1Gi`.
3. **FQDN, certificado y probes:** FQDN de las tres apps, certificado gestionado vigente, probes configurados, health checks `200` (`/health`, `/health/ready`, `/login`, `/api/health`).
4. **CORS y aislamiento de sesión:** allowlist `Cors__AllowedOrigins__*` de `pc-api` solo con `pc-portal`; preflight desde `pc-web` y desde un origen no permitido sin `Access-Control-Allow-Origin`; `pc-web` sin cabeceras CORS ni `Set-Cookie`; `Auth__Cookie__Domain` ausente/vacío o dominio público en dominio registrable distinto aprobado; prueba de navegador (perfil limpio, con login previo en Portal) sin cookies `pc_at`/`pc_csrf` ni llamadas directas a `pc-api`; login/refresh/logout/CSRF del Portal funcionando.
5. **Smoke E2E y contenido:** confirmar producto(s) e historia(s) publicados; páginas home/origen/historias/tienda/ficha en `200`; pedido identificable `SMOKE-FASE7-…` creado vía BFF, consultado con token por cabecera, visible en Portal y cancelado con stock liberado; `Referrer-Policy: no-referrer`, token ausente de logs/URLs; cold start documentado. Si en esta sesión se requiere re-ejecutar un pedido de prueba, hacerlo de forma identificable y cancelarlo en la misma sesión; no dejar pedidos pendientes.
6. **Costos, inventario y logs:**
   - Cost Management en suscripción, RG `rg-proyectocafe-prod` y RG `AzureSql`: sin cargos nuevos atribuibles a Container Apps/Log Analytics/Storage/SQL gratuitos; explicación documentada de costos históricos de bases eliminadas/ACR retirado; presupuesto existente cubriendo suscripción/RG `AzureSql` (creado o verificado en CORR-03) y avisos 60/80/100 % activos.
   - `az resource list` en suscripción y ambos RG sin ACR, Key Vault, App Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Private Endpoints ni Azure SQL adicional activos.
   - Log Analytics: SKU `PerGB2018`, retención 30 días, cuota `0.1 GB/día`, `RespectQuota`; sin Application Insights ni diagnostic settings; consulta KQL/registros revisados sin secretos ni PII (o limitación documentada si la API no devuelve datos, sin marcarla como OK falsa).
   - `storagecoffedev`: configuración mínima verificada, lifecycle, contenedor `web-media`, sin versionado/soft delete/static website/CORS/diagnostic settings; operaciones/egress revisados.
   - `coffee.dev`: `GP_S_Gen5`, `useFreeLimit=true`, `AutoPause`, 60 s, 32 GiB, almacenamiento/CPU dentro de límites; sin bases/copias activas adicionales.
7. **Documentación y consistencia:** actualizar `DOCS/WEB/VERIFICACION-FASE-7-PENDIENTE.md` (o crear acta final si se prefiere, enlazada desde el índice) y `DOCS/WEB/RUNBOOK-PRODUCCION.md` con el estado final, evidencia, run ID, SHA, fecha, resultados de costos/seguridad/smoke y pendientes residuales permitidos (por ejemplo dominio personalizado opcional no ejecutado).

## Cierre de Fase 7 en `DOCS/PLAN-PC-WEB.md`

- Solo si **todas** las verificaciones obligatorias anteriores se ejecutaron realmente y el despliegue del pipeline del SHA desplegado está confirmado, actualizar la sección **Fase 7 — Producción** de `DOCS/PLAN-PC-WEB.md`:
  - Marcar `- [x]` los ítems obligatorios de la Fase 7 cuya verificación esté evidenciada (migración/orden despliegue, FQDN/CORS/certificado/probes, smoke E2E y cookies, Cost Management/inventario, runbook/rollback/backup).
  - Para el ítem opcional de dominio personalizado + certificado gestionado: no simular que se ejecutó. Dejarlo `- [ ]` con una nota breve de que es opcional y no ejecutado por decisión del negocio, o marcarlo `- [x]` solo si realmente se implementó y verificó; mantener la redacción del plan.
  - En el ítem “Actualizar checklist de Fase 7 a `- [x]`”, marcarlo `- [x]` cuando el resto de la Fase 7 obligatoria esté completo y documentado.
- Si alguna verificación falla, queda pendiente o no se pudo ejecutar por permisos/credenciales: **no** marcar Fase 7; actualizar el documento de verificación con el bloqueo y las acciones pendientes concretas.

## Criterios de aceptación

- [ ] Verificación integral ejecutada y documentada con evidencia real (sin resultados inventados).
- [ ] Todos los bloqueos de CORR-01 a CORR-05 confirmados como resueltos en producción.
- [ ] `DOCS/PLAN-PC-WEB.md` actualizado solo si corresponde, de forma coherente con la evidencia.
- [ ] Sin escrituras en Azure, sin cambios de código/infraestructura/workflow y sin commit/push salvo instrucción expresa.

## Restricciones

- No marcar Fase 7 si el despliegue del pipeline no está confirmado o si algún ítem obligatorio carece de evidencia ejecutada.
- No crear recursos de pago, no desplegar manualmente, no aplicar migraciones, no ejecutar `workflow_dispatch` ni aprobar runs que no correspondan al SHA actual de `Development` durante esta sesión.
- No exponer secretos, tokens, cookies reales ni PII en documentos o respuesta final.
