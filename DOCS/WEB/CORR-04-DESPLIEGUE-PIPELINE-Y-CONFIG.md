# CORR-04 — Desplegar por pipeline y activar el aislamiento de cookies en producción

**Sesión:** correctiva 4 de 6 · **Depende de:** CORR-01 y CORR-02 integrados en `Development` · **Habilita:** CORR-05
**Permisos de escritura de esta sesión:**
- Aprobar (solo el revisor autorizado del environment `production`) el despliegue del run de GitHub Actions de `Development`; **nunca** desplegar imágenes manualmente.
- Aplicar **únicamente** el cambio de configuración aprobado de cookies en `pc-api` (retirar/anular `Auth__Cookie__Domain`) mediante el mecanismo documentado en CORR-02, con `what-if`/verificación previa y sin cambiar la imagen desplegada por el pipeline.
- Documentación en `DOCS/WEB/` y `DOCS/` relacionada.
- No modificar código, workflows ni infraestructura adicional en esta sesión.

## Contexto verificado (22–23/12/2026)

- Run `51239279571` del commit `0504ff7…` en `Development`: `backend`, `frontend`, `web`, `ci-success` en `success`; `deploy` en `waiting` por revisión requerida del environment `production` (`current_user_can_approve=true` para el owner). No se aprobó.
- Producción sigue con imágenes `603cd1d…` en `pc-api`, `pc-portal` y `pc-web`; run `51232991195` del commit `603cd1d…` falló en `Deploy pc-web image` (`The containerapp 'pc-web' does not exist`), por lo que el despliegue por pipeline no está confirmado.
- `pc-api` en producción tiene actualmente `Auth__Cookie__Domain = orangemushroom-7496c01d.centralus.azurecontainerapps.io`, que comparte dominio padre con `pc-web` y hace que `pc_at`/`pc_csrf` puedan llegar al dominio público. CORR-02 debe haber implementado y pusheado la solución (Vía A BFF same-origin en Portal + cookies host-only, o Vía B dominio público aislado aprobado).

## Objetivo

Ejecutar el despliegue real mediante GitHub Actions desde `Development`, verificar el orden y las revisiones Healthy de las tres apps, activar el cambio de configuración de cookies que aísla `pc-web` y confirmar en producción FQDN/TLS/CORS/aislamiento sin desplegar manualmente imágenes.

## Pasos

1. Comprobar precondiciones:
   ```powershell
   Set-Location C:\ProyectoCafe
   git branch --show-current          # Debe ser Development
   git status --porcelain=v1          # Debe estar vacío
   git fetch origin
   git rev-parse HEAD
   git rev-parse origin/Development   # Deben coincidir
   ```
   Confirmar que `HEAD` incluye los cambios de CORR-01 (`ci.yml` corregido) y CORR-02 (aislamiento de cookies). Si falta alguno o el árbol no está limpio, detenerse y reportar.
2. Revisar estáticamente `ci.yml` en `HEAD`: el job `deploy` solo puede ejecutarse desde `refs/heads/Development` (push o `workflow_dispatch` con `deploy=true`); `main`, otras ramas y `pull_request` no deben cumplir la condición. Confirmar también que el environment `production` solo permite la rama `Development`.
3. Localizar el run del workflow `ci.yml` para el SHA exacto `HEAD` en `Development`:
   ```powershell
   Remove-Item Env:GITHUB_TOKEN -ErrorAction SilentlyContinue
   $Sha = (git rev-parse HEAD).Trim()
   gh run list --workflow ci.yml --branch Development --commit $Sha --limit 5
   ```
   Debe ser un run `push` de `Development` con el SHA actual. Validar que los jobs de CI (`backend`, `frontend`, `web`, `ci-success`) están en `success`; si no, detenerse y reportar.
4. **Aprobación del despliegue:** el revisor requerido del environment `production` (con instrucción explícita del responsable del proyecto) aprueba el despliegue del run identificado. El agente no debe aprobar por sí mismo si no es el revisor autorizado. No usar `workflow_dispatch` ni forzar runs de otras ramas. Esperar a que el job `deploy` termine.
5. **Verificación del despliegue del pipeline:**
   - `deploy` en `success`; revisar el resumen del job con imágenes `pc-api:<SHA>`, `pc-portal:<SHA>`, `pc-web:<SHA>` y `:latest` como referencia.
   - Confirmar en logs (sin volcar secretos) que la migración SQL idempotente se aplicó sobre `coffee.dev` antes de actualizar `pc-api`, y que el orden fue `pc-api` → `pc-portal` → `pc-web`.
   - Confirmar con Azure (solo lectura):
     ```powershell
     $Sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
     $Rg  = 'rg-proyectocafe-prod'
     foreach ($app in 'pc-api','pc-portal','pc-web') {
       az containerapp revision list --subscription $Sub -g $Rg -n $app `
         --query "[?properties.active].{app:'$app',name:name,image:properties.template.containers[0].image,provisioning:properties.provisioningState,running:properties.runningState,health:properties.healthState,traffic:properties.trafficWeight}" -o table
     }
     ```
     Las tres revisiones activas deben ser `Healthy`, con tráfico `100`, imagen `...:<SHA>` del commit desplegado; `pc-web` con `minReplicas=0`, `maxReplicas=1`, `0.5 CPU / 1Gi`; FQDN y certificado gestionado válidos.
   - Health checks: `pc-api /health` y `/health/ready`, `pc-portal /login`, `pc-web /api/health` → `200` (timeouts amplios por cold start).
6. **Activar el aislamiento de cookies en producción (solo si CORR-02 lo requiere):**
   - Si CORR-02 eligió Vía A (cookies host-only + BFF en Portal): una vez confirmado que la nueva imagen de `pc-portal` con BFF está Healthy, retirar `Auth__Cookie__Domain` de `pc-api` mediante el mecanismo documentado en CORR-02. Si se usa Bicep, ejecutar `az deployment group what-if` primero y confirmar que no crea recursos de pago ni cambia nada ajeno; aplicar solo el cambio aprobado. Si se usa actualización puntual autorizada, usar `az containerapp update` únicamente para la variable de entorno (por ejemplo `--remove-env-vars Auth__Cookie__Domain` o valor vacío según CORR-02), **sin cambiar la imagen** y conservando el tag SHA del pipeline.
   - Verificar que la nueva revisión de `pc-api` queda `Healthy`, con la misma imagen `<SHA>`, y que `Auth__Cookie__Domain` ya no tiene el dominio padre común.
   - Probar login/logout/refresco/CSRF en el Portal en administración (con credenciales proporcionadas por el responsable; no crear usuarios ni exponer credenciales) para confirmar que el BFF/cookies host-only funcionan.
   - Si CORR-02 eligió Vía B (dominio público aislado ya aprobado), verificar hostname/certificado gestionado `Succeeded`/`Secured`, DNS externo y que `PC_WEB_PUBLIC_ORIGIN`/`WEB_BASE_URL` apuntan al nuevo dominio.
7. **Verificación de seguridad y CORS en producción:**
   ```powershell
   $ApiUrl    = 'https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io'
   $PortalUrl = 'https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io'
   $WebUrl    = 'https://pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io'  # o dominio aislado aprobado
   # Allowlist CORS: solo pc-portal
   $api = az containerapp show --subscription $Sub -g $Rg -n pc-api -o json | ConvertFrom-Json
   $api.properties.template.containers[0].env | Where-Object { $_.name -like 'Cors__AllowedOrigins*' -or $_.name -like 'Auth__Cookie*' } | Format-Table name,value
   curl.exe -sS -i -X OPTIONS "$ApiUrl/api/v1/auth/login" -H "Origin: $WebUrl" -H "Access-Control-Request-Method: POST" -H "Access-Control-Request-Headers: content-type"
   curl.exe -sS -D - -o NUL "$WebUrl/" | Select-String -Pattern 'HTTP/|access-control|set-cookie|referrer-policy|strict-transport-security|content-security-policy'
   ```
   Criterios: `Cors__AllowedOrigins__*` solo contiene `pc-portal`; preflight desde `pc-web` responde `204`/sin `Access-Control-Allow-Origin`; `pc-web` sin `Access-Control-*` ni `Set-Cookie`; `Auth__Cookie__Domain` vacío/ausente o dominio no coincidente con el público según la vía elegida.
   - **Prueba de navegador (perfil limpio):** iniciar sesión en `pc-portal`, luego abrir `pc-web` con DevTools → Network/Application. Confirmar que las peticiones de `pc-web` no llevan `Cookie: pc_at`/`pc_csrf`, que el navegador no almacena esas cookies para el host público, que no hay llamadas directas del navegador a `pc-api` y que el Portal sigue autenticando correctamente. Documentar evidencia (sin tokens ni cookies reales).
8. Actualizar `DOCS/WEB/RUNBOOK-PRODUCCION.md` y `DOCS/WEB/VERIFICACION-FASE-7-PENDIENTE.md` con run ID, SHA, revisiones, resultado de la activación de cookies y pendientes (contenido/smoke E2E de CORR-05). No marcar Fase 7 como completada todavía.

## Criterios de aceptación

- [ ] Run de `Development` para el SHA actual desplegado por el pipeline con `conclusion=success`; sin despliegues manuales de imagen, sin `workflow_dispatch` desde otra rama.
- [ ] Imágenes `<SHA>` en las tres apps y revisiones activas Healthy con tráfico 100; migración aplicada y orden `pc-api` → `pc-portal` → `pc-web` evidenciados.
- [ ] `pc-web` con `minReplicas=0`/`maxReplicas=1`, `0.5 CPU / 1Gi`; FQDN/certificado gestionado vigentes.
- [ ] CORS de `pc-api` solo con `pc-portal`; preflight desde `pc-web` sin ACAO; `pc-web` sin CORS ni `Set-Cookie`.
- [ ] Aislamiento de cookies activo en producción: navegador con sesión en Portal no envía `pc_at`/`pc_csrf` a `pc-web`; Portal funciona con BFF/cookies host-only o dominio aislado aprobado.
- [ ] Documentación actualizada; sin recursos de pago nuevos. Fase 7 aún sin marcar (pendiente CORR-05/CORR-06).

## Restricciones

- No aplicar migraciones manuales, no `docker push`, no `az containerapp update --image`, no `workflow_dispatch` para desplegar.
- La única escritura permitida en Azure en esta sesión es el cambio de configuración de cookies aprobado en CORR-02 (y solo tras el despliegue Healthy del pipeline), con `what-if` previo si es Bicep; no crear recursos ni features de pago.
- No crear usuarios, no exponer credenciales/tokens/cookies reales, no deshabilitar `HttpOnly`/`Secure`/`SameSite`/CSRF ni agregar `pc-web` a CORS.
- Si la aprobación del environment no ocurre o el pipeline falla, detenerse y reportar el bloqueo; no sustituirlo con despliegue manual.
