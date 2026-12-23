# CORR-01 — Corregir la política de despliegue en `.github/workflows/ci.yml`

**Sesión:** correctiva 1 de 6 · **Depende de:** verificación Prompt 14 · **Habilita:** CORR-02, CORR-04
**Permisos de escritura de esta sesión:** `.github/workflows/ci.yml`; documentación en `DOCS/WEB/` si hace falta para registrar la corrección; **commit y push a `Development` autorizados** para que el pipeline valide el cambio. No se permite escritura en Azure en esta sesión.

## Contexto verificado (22–23/12/2026)

En `Development` (`0504ff7df54b2d2e111647313080322e17e6e86a`) `.github/workflows/ci.yml` todavía contiene:

```yaml
on:
  push:
    branches: [main, master, Development]
  workflow_dispatch:
    inputs:
      deploy:
        description: "Desplegar a producción (solo desde main o Development)"
...
  deploy:
    needs: [ci-success]
    if: >-
      (github.event_name == 'push' && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development')) ||
      (github.event_name == 'workflow_dispatch' && inputs.deploy == true && (github.ref == 'refs/heads/main' || github.ref == 'refs/heads/Development'))
```

Esto viola la política: `main` no debe desplegar y `workflow_dispatch` solo debe desplegar seleccionando `Development` con `deploy=true`. El resto del pipeline debe conservarse: jobs `backend`, `frontend`, `web`, `ci-success`, publicación de imágenes con tag SHA y `latest` de `pc-api`/`pc-portal`/`pc-web`, migración SQL idempotente, actualización en orden `pc-api` → `pc-portal` → `pc-web`, verificación con `scripts/aca-verify-revision.sh` y rollback por imagen previa.

## Objetivo

Dejar `ci.yml` cumpliendo estrictamente la política de ramas y matriz de disparadores, sin alterar el resto de la funcionalidad del pipeline.

## Pasos

1. Comprobar rama y estado:
   ```powershell
   Set-Location C:\ProyectoCafe
   git branch --show-current          # Debe ser Development
   git status --porcelain=v1          # Debe estar vacío
   git fetch origin
   git rev-parse HEAD
   git rev-parse origin/Development   # Deben coincidir
   ```
   Si la rama no es `Development` o hay cambios sin confirmar ajenos a este prompt, detenerse y reportar el bloqueo.
2. Editar `.github/workflows/ci.yml`:
   - Cambiar el `if` del job `deploy` para que solo sea verdadero en:
     - `github.event_name == 'push' && github.ref == 'refs/heads/Development'`, o
     - `github.event_name == 'workflow_dispatch' && inputs.deploy == true && github.ref == 'refs/heads/Development'`.
   - Eliminar toda mención a `main`/`master` en la condición de `deploy`, en la descripción del input `deploy` y en comentarios del job `deploy`. La descripción debe indicar que solo despliega desde `Development` y con `deploy=true` en ejecución manual.
   - Mantener `deploy` con `needs: [ci-success]`, `environment: production`, concurrencia, permisos, pasos de build/push, migración SQL, orden de actualización `pc-api` → `pc-portal` → `pc-web`, verificación y resumen de rollback sin cambios funcionales.
   - `push.branches` puede conservar `main`/`master` solo para ejecutar CI (sin deploy); si se simplifica, documentar que `main` no despliega. `pull_request` no debe tener condición de deploy.
3. Verificar la política de ramas del environment `production` en GitHub (solo lectura; si requiere admin y no hay permisos, reportar):
   ```powershell
   Remove-Item Env:GITHUB_TOKEN -ErrorAction SilentlyContinue
   gh api repos/JFrank20th/ProyectoCafe/environments/production/deployment-branch-policies
   ```
   Debe permitir únicamente la rama `Development`. Si la política del environment permite otras ramas, reportarlo como acción pendiente; no cambiar ajustes de protección sin autorización explícita.
4. Validar estáticamente:
   - Parsear el YAML (por ejemplo con Python/PowerShell) y confirmar que no hay errores de sintaxis.
   - Comprobar con búsquedas que `deploy` no contiene `refs/heads/main` ni `refs/heads/master`.
   - Revisar el diff completo: solo debe cambiar lo relativo a la política de disparadores/descripción/comentarios; no tocar pasos de build, migración, despliegue ni `scripts/aca-verify-revision.sh`.
5. Si la validación es correcta, hacer **un commit** en `Development` con mensaje claro (por ejemplo `fix(ci): restringir deploy a Development tras ci-success`) y **push a `origin/Development`** (sin force push). Esto disparará el pipeline; **no aprobar** la revisión del environment `production`, no usar `workflow_dispatch` y no ejecutar comandos de despliegue.
6. Consultar en solo lectura la ejecución disparada:
   ```powershell
   Remove-Item Env:GITHUB_TOKEN -ErrorAction SilentlyContinue
   gh run list --workflow ci.yml --branch Development --limit 5
   ```
   Confirmar que el SHA del commit es el nuevo, que `backend`/`frontend`/`web`/`ci-success` terminan en `success` y que `deploy` queda en `waiting` por revisión del environment `production` (comportamiento esperado hasta CORR-04). Si `deploy` falla por otra causa, reportar el error sin sustituirlo por despliegue manual.

## Criterios de aceptación

- [ ] El `if` de `deploy` solo permite `push` a `Development` o `workflow_dispatch` con `deploy=true` en `Development`; `main`, `master`, otras ramas y `pull_request` nunca cumplen la condición de deploy.
- [ ] La descripción del input y comentarios ya no mencionan despliegue desde `main`.
- [ ] El resto del pipeline permanece intacto (revisar diff).
- [ ] Si se hizo push a `Development`: CI del nuevo SHA en verde y job `deploy` en `waiting` (no aprobado).
- [ ] Informe final con SHA del commit, run de GitHub Actions (ID/URL/estado) y confirmación de que no hubo escrituras en Azure ni despliegues.

## Restricciones

- No modificar pasos del pipeline ajenos a la política de disparadores.
- No ejecutar `workflow_dispatch`, no aprobar el environment `production`, no ejecutar `az containerapp *`, no aplicar migraciones, no hacer `docker push`.
- No crear recursos de Azure ni tocar presupuesto, cookies, Portal, API, Web o infraestructura en esta sesión.
- No exponer secretos ni tokens de GitHub en la salida.
