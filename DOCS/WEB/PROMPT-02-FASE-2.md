# Prompt 02 — Fase 2: backend, datos, almacenamiento y endpoints

**Fase:** 2 · **Depende de:** Fase 1 completada (`Web/` base, `pc-web` en
infraestructura, CI, Compose y documentación).

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee
DOCS/PLAN-PC-WEB.md completo, en especial §1 (Almacenamiento, Pagos MVP,
Pedidos), §3.3, §5 y la Fase 2, además del ADR
DOCS/WEB/ADR-001-arquitectura-pc-web.md. Revisa `Web/`, `infra/main.bicep`,
`.github/workflows/ci.yml` y `DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`.

Objetivo: completar la Fase 2 del plan — `storagecoffedev` y sus controles,
el modelo de datos y servicios del esquema `Web`, los endpoints públicos y
administrativos, caché/rate limiting/seguridad y sus pruebas — sin tocar
`Portal/` y sin crear recursos de pago distintos de la excepción aprobada.

Los prompts detallados de esta fase ya están en `DOCS/WEB/` y deben ejecutarse
en orden:
1. `DOCS/WEB/PROMPT-03-STORAGE-AZURE.md` — recrear `storagecoffedev` con costo
   mínimo, `StorageV2`/`Standard_LRS`/`Hot`, contenedor `web-media`, lifecycle,
   identidad administrada de `pc-api` y rol `Storage Blob Data Contributor`
   acotado, alertas y revisión de Cost Management.
2. `DOCS/WEB/PROMPT-04-BACKEND-DATOS-APLICACION.md` — entidades `Web`, DTOs,
   servicios de Application, configuraciones EF y migración.
3. `DOCS/WEB/PROMPT-05-BACKEND-ENDPOINTS-SEGURIDAD.md` — endpoints públicos y
   administrativos, Output Caching, rate limiting, idempotencia, stock atómico,
   token de pedido, permisos y pruebas de seguridad.

Restricciones de la fase:
- No agregues `pc-web` ni su origen a `Cors__AllowedOrigins` de `pc-api` (solo
  `pc-portal`); el navegador público usa el BFF del mismo origen.
- Política de costo $0 estricta (§3.3): la única excepción es `storagecoffedev`;
  prohibidos ACR, Key Vault, Application Insights, Front Door/CDN, WAF, API
  Management, Redis, Azure DNS, ACS/SendGrid/WhatsApp API, Logic Apps, Functions,
  Container Apps Jobs, Defender for Storage, diagnostic settings de Storage,
  static website y private endpoints.
- Sin `storage-connection-string` ni `AllowSharedKeyAccess`; sin originales de
  imágenes ni features no aprobadas.
- No hagas commit, no cambies de rama ni hagas push.
- Verifica build `-warnaserror`, pruebas, migración idempotente y, si hay acceso
  Azure, inventario/Cost Management sin recursos de pago nuevos. Marca solo los
  ítems de Fase 2 realmente completados y reporta bloqueos.
```
