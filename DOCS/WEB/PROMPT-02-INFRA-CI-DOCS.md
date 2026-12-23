# Prompt 02 — Infraestructura, CI/CD, Compose y documentación

**Fase:** 1 (parte B) · **Depende de:** Prompt 01.

```text
Trabajas en C:\ProyectoCafe (monorepo, rama actual ya actualizada). Lee DOCS/PLAN-PC-WEB.md completo, en especial §1, §3.2, §3.3 y Fase 1, y revisa `Web/` creado en la tarea anterior.

Objetivo: dejar `pc-web` desplegable en `cae-proyectocafe-prod` con pipeline, documentación y ADR, sin tocar `server/api/` ni `Portal/`.

Haz lo siguiente:
1. Crea `DOCS/WEB/ADR-001-arquitectura-pc-web.md` con las decisiones de §1, la política de costos §3.3, el aislamiento CORS/sesión admin y el alcance de `pc-web`.
2. Extiende `infra/main.bicep`: parámetros `webAppName`, `webImageName`, `webPublicFqdn`, `webImage`; Container App `pc-web` (`minReplicas: 0`, `maxReplicas: 1`, `0.5 CPU / 1 Gi`, puerto 3000, probes HTTP `/api/health` + TCP 3000); variables `PC_WEB_API_URL`, `PC_WEB_PUBLIC_ORIGIN`, `APP_NAME`; outputs de `pc-web`. NO agregues `pc-web` a `Cors__AllowedOrigins` de `pc-api`. Actualiza `infra/main.parameters.example.json` e `infra/README.md`, incluida la excepción autorizada de Storage y sus límites.
3. Configura o documenta las alertas de presupuesto/consumo (§3.3). Si la sesión no tiene credenciales/permisos de Azure, no inventes resultados: deja los comandos exactos pendientes documentados en `DOCS/WEB/` y repórtalo como bloqueo.
4. Extiende `.github/workflows/ci.yml`: job `web` (lint, type-check, test, build en `Web/`) incluido en `ci-success`; en `deploy`, construir/publicar `frank12th/pc-web:${GITHUB_SHA}` y `:latest`, guardar imagen previa, actualizar `pc-web` después de `pc-api`/`pc-portal` y verificar `/api/health`. No crees ACR ni otros servicios de pago; documenta el impacto en minutos de Actions y límites de pulls de Docker Hub.
5. Agrega el servicio `web` a `compose.yaml` (build `./Web`, `3020:3000`, variables de API y healthcheck).
6. Documenta `pc-web` en `README.md`, `DOCS/ENV.md` y `DOCS/DESPLIEGUE-AZURE.md` (variables, imagen, BFF/CORS, política de costos §3.3, verificación y rollback).

Restricciones: política de costo $0 estricta (§3.3); no crees recursos/servicios de pago; no hagas commit, no cambies de rama ni hagas push.

Verifica: build de `Web/`, `az bicep build --file infra/main.bicep --stdout > $null`, `az deployment group what-if` si hay acceso (solo `pc-web` y cambios de configuración, sin recursos de pago), `docker build` si hay Docker, y `git status`/`git diff` sin secretos. Marca los ítems de Fase 1 completados y reporta bloqueos.
```
