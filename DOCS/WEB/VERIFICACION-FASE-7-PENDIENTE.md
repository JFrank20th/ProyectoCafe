# Verificación de Fase 7 — estado bloqueado y procedimiento pendiente

- **Fecha:** 22 de diciembre de 2026
- **Rama actual:** `Development` (`HEAD` = `origin/Development` = `603cd1dbd4cc3266278a8c89839ff67ceacb7281`, commit `Add web schema and related entities for public orders and multimedia resources`).
- **Resultado de esta ejecución:** **NO VERIFICADA / BLOQUEADA.** La Fase 7 **no** se marcó como completada en `DOCS/PLAN-PC-WEB.md`.
- **Documento operativo asociado:** [`RUNBOOK-PRODUCCION.md`](RUNBOOK-PRODUCCION.md).

## 1. Bloqueos detectados

### 1.1 Precondición de checkout limpio incumplida (bloquea verificaciones)

`git status --porcelain=v1` devolvió cambios sin confirmar en 5 archivos:

```text
 M .github/workflows/ci.yml
 M DOCS/DESPLIEGUE-AZURE.md
 M README.md
 M infra/README.md
 M scripts/aca-verify-revision.sh
```

La precondición del Prompt 14 exige un checkout **limpio** de `Development` sincronizado con `origin/Development` y prohíbe cambiar de rama, hacer stash, reset o checkout automáticamente. Al haber cambios sin confirmar:

- No se ejecutaron verificaciones dependientes del commit actual.
- No se ejecutaron acciones de solo lectura ni de escritura sobre Azure (inventario, revisiones, Cost Management, SQL, logs, etc.).
- No se consultó el historial de ejecuciones de GitHub Actions ni se ejecutó `gh run view` para el commit actual.
- No se ejecutaron smoke tests de producción ni se creó ningún pedido de prueba.
- No se aplicaron migraciones ni se hizo ningún despliegue o cambio de infraestructura.
- No se pudo confirmar el despliegue del pipeline, por lo que no se cumple la condición para marcar Fase 7 como completada.

> Nota: aunque `HEAD` coincide con `origin/Development`, los cambios locales sin confirmar modifican el workflow (creación automática de `pc-web` si no existe), documentación y `scripts/aca-verify-revision.sh`; el estado actual del árbol no es el commit sincronizado que exige la precondición.

### 1.2 `.github/workflows/ci.yml` no cumple la política de despliegue (bloqueo de acción pendiente)

Revisión estática del workflow (tanto en `HEAD` como en el árbol de trabajo, ya que el diff local no cambia los disparadores):

- `on.push.branches: [main, master, Development]`.
- El job `deploy` tiene la condición:
  ```yaml
  (github.event_name == 'push' && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development')) ||
  (github.event_name == 'workflow_dispatch' && inputs.deploy == true && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development'))
  ```
  Por tanto **un push/merge a `main` despliega a producción** y **`workflow_dispatch` con `deploy=true` desde `main` también despliega**, lo que viola la política del Prompt 14.
- La descripción del input `deploy` dice `"Desplegar a producción (solo desde main o Development)"` y hay comentarios que mencionan despliegue desde `main`.
- Lo que sí se conserva: `deploy` depende de `ci-success`; `pull_request` no despliega; los jobs `backend`, `frontend` y `web` existen; se publican imágenes con tag SHA y `latest`; se aplica migración SQL idempotente; se actualiza en orden `pc-api` → `pc-portal` → `pc-web` con `aca-verify-revision.sh`; el resumen incluye comandos de rollback por imagen previa.

**Acción pendiente (no realizada en esta tarea por restricción expresa de no editar workflows):** en un cambio autorizado, restringir el `if` de `deploy` a `github.ref == 'refs/heads/Development'` para `push` y para `workflow_dispatch` con `inputs.deploy == true`, actualizar la descripción/comentarios y validar que `main`, otras ramas y `pull_request` nunca ejecuten `deploy`. Hasta entonces no se debe ejecutar ningún despliegue ni `workflow_dispatch`.

## 2. Comprobaciones que quedan pendientes (no ejecutadas)

Todas deben ejecutarse cuando exista un checkout limpio de `Development`, el commit esté en `origin/Development` y el workflow haya sido corregido y ejecutado desde `Development`. Los comandos exactos están en [`RUNBOOK-PRODUCCION.md`](RUNBOOK-PRODUCCION.md) §3–§4.

- [ ] **Workflow:** localizar la ejecución de `.github/workflows/ci.yml` asociada al SHA actual de `Development`; confirmar `conclusion=success`, `ci-success` y `deploy` en verde, imágenes `pc-api`/`pc-portal`/`pc-web` con el SHA del commit, migración aplicada sobre `coffee.dev`, orden `pc-api` → `pc-portal` → `pc-web` y smoke tests del pipeline en `200`.
- [ ] **Azure Container Apps:** FQDN de las tres apps, certificado gestionado/TLS, probes, revisión activa `Healthy` con tráfico `100` e imagen `<SHA>`; `pc-web` con `minReplicas=0`/`maxReplicas=1`, `0.5 CPU / 1 GiB`.
- [ ] **CORS y sesión:** allowlist `Cors__AllowedOrigins__*` de `pc-api` solo con el origen de `pc-portal`; preflight desde `Origin` de `pc-web` a endpoint administrativo sin `Access-Control-Allow-Origin`; navegador en `pc-web` sin cookies `pc_at`/`pc_csrf` (probar también tras login en `pc-portal` en el mismo perfil, por si el dominio común de cookies las comparte) y sin llamadas directas del navegador a `pc-api`.
- [ ] **Smoke E2E en producción:** home, `/origen`, `/historias`, `/tienda`, ficha de producto e historia, health checks, cold start real y creación/consulta/cancelación de un pedido identificable `SMOKE-FASE7-...` a través del BFF.
- [ ] **Cost Management:** consumo de Container Apps frente a la concesión gratuita compartida (`180 000 vCPU-s`, `360 000 GiB-s`, `2 000 000` solicitudes/mes); Log Analytics con cuota diaria `0.1 GB` y franquicia de cuenta de facturación, sin Application Insights ni diagnostic settings; operaciones/egress de `storagecoffedev`; Azure SQL `coffee.dev` dentro de `100 000 vCore-s/mes`, `32 GB` de datos/backup, `useFreeLimit=true` y `AutoPause`; presupuesto y alertas existentes.
- [ ] **Logs y seguridad:** búsqueda de secretos/PII en logs de Container Apps; secretos de `pc-api` solo por nombre/referencia; `storagecoffedev` sin claves compartidas ni features de pago.
- [ ] **Inventario:** `az resource list` sin ACR, Key Vault, Application Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Private Endpoints, Azure SQL adicional ni Storage distinto de `storagecoffedev`; documentar cualquier excepción.
- [ ] **Backup sin costo:** antes de ejecutar cualquier backup, confirmar que el método elegido no crea recursos facturables; el procedimiento recomendado es exportación local con `SqlPackage`/`sqlcmd` y verificación de restauración en SQL Server local, sin `az sql db copy` ni Azure SQL adicional.
- [ ] **Rollback:** documentar imágenes previas del resumen del pipeline y confirmar que el rollback por imagen no revierte migraciones SQL.
- [ ] **Cierre:** solo tras completar todo lo anterior, actualizar los checkboxes de Fase 7 en `DOCS/PLAN-PC-WEB.md`.

## 3. Evidencia de las comprobaciones realizadas en esta sesión

| Comprobación | Resultado |
| --- | --- |
| Rama actual | `Development` |
| `HEAD` vs `origin/Development` | Coinciden (`603cd1d…`) |
| Árbol de trabajo | **Sucio** (5 archivos modificados sin confirmar) |
| Revisión estática de `ci.yml` | **No cumple** política (permite deploy desde `main` y `workflow_dispatch` desde `main`) |
| Ejecución de workflow/Azure/smoke/costos | **No ejecutada** por bloqueo de precondición; sin resultados inventados |
| Escrituras realizadas | Solo documentación en `DOCS/WEB/`; sin cambios a código, infraestructura, workflows ni `DOCS/PLAN-PC-WEB.md` |
