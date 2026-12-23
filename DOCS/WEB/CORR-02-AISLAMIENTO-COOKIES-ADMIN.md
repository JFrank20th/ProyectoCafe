# CORR-02 — Aislar las cookies de administración del dominio público (`pc-web`)

**Sesión:** correctiva 2 de 6 · **Depende de:** CORR-01 · **Habilita:** CORR-04, CORR-05
**Permisos de escritura de esta sesión:** código y tests de `Portal/`, `server/api/` y `Web/` si aplica; `infra/main.bicep` y parámetros de infraestructura; `DOCS/WEB/`, `DOCS/ENV.md`, `DOCS/DESPLIEGUE-AZURE.md`; **commit y push a `Development` autorizados** una vez validado en local. **No** aplicar cambios de configuración en Azure ni aprobar despliegues en esta sesión (se activan en CORR-04).

## Contexto verificado (22–23/12/2026)

- En producción `pc-api` tiene `Auth__Cookie__Domain = orangemushroom-7496c01d.centralus.azurecontainerapps.io`, dominio padre común de `pc-api`, `pc-portal` y `pc-web` (`pc-web.orangemushroom-7496c01d.centralus.azurecontainerapps.io`).
- `server/api/ProyectoCafe.API/Endpoints/AuthEndpoints.cs` aplica `Domain = cookieOptions.ResolveDomain()` a las cookies `pc_at` y `pc_csrf`; `AuthOptions.cs` documenta que el dominio compartido existe para que el Portal reciba las cookies desde otro subdominio.
- El navegador del Portal llama directamente a `pc-api` con `credentials: 'include'` (`Portal/src/lib/api/client.ts`) y lee `pc_csrf` con `document.cookie`; el middleware/server del Portal lee `pc_at`. Por eso un navegador con sesión en `pc-portal` enviaría también `pc_at`/`pc_csrf` a `pc-web` si el atributo `Domain` sigue siendo el dominio padre común.
- Requisito de seguridad: el navegador en `pc-web` **no** debe recibir CORS administrativo ni enviar/almacenar cookies `pc_at`/`pc_csrf`; `pc-api` conserva su allowlist CORS global **solo** con el origen de `pc-portal`; `pc-web` nunca se agrega a `Cors__AllowedOrigins`.

## Objetivo

Corregir la arquitectura/configuración de sesión administrativa para que `pc_at` y `pc_csrf` queden aisladas del dominio público sin romper login, CSRF, refresh/logout ni el Portal en administración.

## Enfoque permitido

Elegir **una** de estas dos vías, documentando la decisión:

- **Vía A (recomendada, sin costo ni dependencia de DNS externo): BFF same-origin en Portal + cookies host-only.**
  - Hacer que el navegador del Portal consuma la API a través de route handlers same-origin de Next (por ejemplo `Portal/src/app/api/backend/[...path]/route.ts` o equivalente), con allowlist estricta de rutas/métodos, límites de tamaño/timeout, sin proxy abierto.
  - El route handler reenvía al backend (`PROYECTOCAFE_API_URL_INTERNAL`/`PROYECTOCAFE_API_URL`) las cabeceras necesarias (`Cookie`, `X-CSRF`, content-type, etc.), sin exponer secretos, y retransmite `Set-Cookie` al navegador **eliminando el atributo `Domain`** para que `pc_at`/`pc_csrf` queden host-only del host del Portal.
  - Adaptar `Portal/src/lib/api/client.ts` (u otra capa central) para usar el prefijo same-origin; mantener lectura de `pc_csrf`, envío de `X-CSRF`, `credentials: 'include'`/same-origin, redirecciones 401, caché y manejo de errores. Ajustar tests existentes y añadir pruebas del proxy (reenvío de cookies/CSRF, `Set-Cookie` sin `Domain`, rechazo de rutas no permitidas, sin CORS añadido).
  - En `infra/main.bicep` y parámetros: dejar `Auth__Cookie__Domain` vacío o eliminarlo de las variables de entorno de `pc-api` (cookies host-only); revisar `AuthOptionsValidator`/tests de API para el caso sin dominio. Mantener `Auth__Cookie__Secure=true`, `SameSite=Lax` y `Cors__AllowedOrigins__0` solo con `portalOrigin`.
  - Verificar que el middleware/session del Portal sigue funcionando con cookie host-only en el host del Portal y que `pc-web` no comparte host ni dominio de cookie con `pc-portal`.
- **Vía B (solo si el negocio ya aprobó un dominio público en un dominio registrable distinto):**
  - Publicar `pc-web` en un dominio personalizado aislado del dominio de administración (DNS fuera de Azure o zona existente; **no crear Azure DNS, CDN ni Front Door**), con certificado gestionado de ACA.
  - Actualizar `infra/main.bicep`/parámetros/variables de despliegue (`webPublicFqdn`, `WEB_BASE_URL`, `PC_WEB_PUBLIC_ORIGIN`) y documentar la aprobación del dominio. No crear recursos de pago; si no hay dominio/DNS aprobado, no usar esta vía.

## Pasos

1. Comprobar rama `Development` limpia y sincronizada con `origin/Development`. Si hay cambios ajenos sin confirmar, detenerse y reportar.
2. Implementar la vía elegida con cambios mínimos y pruebas:
   - Revisar `Portal/src/lib/api/client.ts`, `Portal/src/middleware.ts`, `Portal/src/lib/auth/server-session.ts`, `Portal/src/lib/auth/AuthProvider.tsx`, `server/api/ProyectoCafe.API/Endpoints/AuthEndpoints.cs`, `server/api/ProyectoCafe.API/Auth/*`, `infra/main.bicep` e `infra/main.parameters.example.json`.
   - Si se elige Vía A, comprobar que el BFF del Portal no introduce un open proxy ni reenvía `Authorization`/cookies a hosts no configurados; límites de body/tiempo; respuestas sin CORS para orígenes externos.
   - Conservar la allowlist CORS global de `pc-api` solo con `pc-portal`; no agregar `pc-web` ni comodines.
   - Actualizar pruebas de Portal (unitarias y, si existe harness local/Playwright, flujo login→refresh→logout y CSRF) y de API (cookie host-only, atributos Secure/SameSite, CORS).
3. Validar en local (sin desplegar a Azure):
   ```powershell
   Set-Location C:\ProyectoCafe\Portal
   npm ci
   npm run lint
   npm run type-check
   npm test
   npm run build
   ```
   Y en backend si se tocó:
   ```powershell
   Set-Location C:\ProyectoCafe\server\api
   dotnet build ProyectoCafe.sln -c Release -warnaserror
   dotnet test ProyectoCafe.sln -c Release --no-build
   ```
   Si el entorno local no permite ejecutar alguna suite, documentar el motivo y no inventar resultados.
4. Validar infraestructura en seco: `az bicep build --file infra/main.bicep --stdout > $null` y, si hay credenciales y el prompt del usuario lo permite solo en lectura, `what-if` sin aplicar; no ejecutar despliegues Bicep en esta sesión.
5. Actualizar documentación: `DOCS/ENV.md`, `DOCS/DESPLIEGUE-AZURE.md`, `DOCS/WEB/RUNBOOK-PRODUCCION.md` y `DOCS/WEB/VERIFICACION-FASE-7-PENDIENTE.md` con la decisión y el procedimiento de activación en producción (que se ejecutará en CORR-04).
6. Hacer commit en `Development` y push a `origin/Development` (sin force push) con un mensaje claro. No aprobar el environment `production`, no aplicar el cambio de variable de entorno en Azure y no hacer `workflow_dispatch`.
7. Consultar en solo lectura que el run del nuevo SHA tiene CI en verde y `deploy` en `waiting` (o el estado que corresponda sin aprobarlo).

## Criterios de aceptación

- [ ] `pc_at` y `pc_csrf` ya no se emiten con un `Domain` que abarque `pc-web` (o `pc-web` queda en un dominio registrable distinto aprobado).
- [ ] Login, refresh, logout, CSRF y navegación del Portal funcionan en pruebas locales con la nueva arquitectura; pruebas añadidas/actualizadas en verde.
- [ ] `Cors__AllowedOrigins__*` de `pc-api` sigue solo con `pc-portal`; sin CORS en `pc-web`.
- [ ] Cambios de infraestructura compilan; sin nuevos recursos de pago.
- [ ] Documentación actualizada con la decisión y los pasos de activación en producción.
- [ ] Commit y push a `Development` realizados (o reporte de bloqueo si la validación local falla). Sin escrituras en Azure en esta sesión.

## Restricciones

- No desplegar a producción ni aplicar cambios de entorno en Azure en esta sesión; eso se hace en CORR-04 tras el pipeline.
- No crear ACR, Key Vault, App Insights, Front Door/CDN, Azure DNS, WAF, Redis, Functions, Logic Apps, Azure SQL adicional, ni recursos/features de pago.
- No agregar `pc-web` a CORS de `pc-api` ni debilitar `HttpOnly`/`Secure`/`SameSite`/CSRF.
- No incluir secretos reales en tests, docs ni commits.
