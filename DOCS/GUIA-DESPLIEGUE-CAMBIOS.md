# Guía rápida: desplegar cambios en Azure

Flujo operativo para publicar cambios de código en ProyectoCafe desde el commit
local hasta la verificación en producción (Azure Container Apps, Docker Hub y
GitHub Actions OIDC).

## 1. Revisa los cambios locales

```powershell
git status
```

Añade solo los archivos de tu cambio. No uses `git add .` para evitar incluir
archivos ajenos al despliegue (por ejemplo `tools/README.md` o
`tools/sqlserver-reset-datos-operativos.sql` si están modificados).

## 2. Crea el commit y súbelo a `Development`

```powershell
git add -- <archivos-del-cambio>
git commit -m "descripción del cambio"
git push origin Development
```

El `push` a `Development` dispara automáticamente el workflow `CI`:

- Backend (.NET)
- Frontend (Next.js)
- CI required
- Deploy to Azure Container Apps

Alternativa manual: **GitHub → Actions → CI → Run workflow**, rama
`Development`, `deploy=true`.

## 3. Espera a que pasen las validaciones

En **GitHub → Actions → CI**, verifica que estén en verde:

- Backend
- Frontend
- CI required

## 4. Aprueba el despliegue

El job **Deploy to Azure Container Apps** queda en espera por el environment
`production` (reviewer requerido `JFrank20th`). Entra en el run y pulsa
**Review deployments → Approve and deploy**.

## 5. Verifica que el workflow termine en `success`

El job Deploy ejecuta en orden:

1. Login en Azure con OIDC.
2. Resolución de imágenes y build/push en Docker Hub con el SHA del commit.
3. Lectura de la cadena SQL del secreto `db-connection-string` de `pc-api`.
4. Migraciones SQL sobre `coffee.dev` (`tools/sqlserver-migrate-current.sql`).
5. Actualización de `pc-api` y `pc-portal` con las imágenes del commit.
6. Espera de revisiones Healthy y smoke test de `/health` y `/login`.

## 6. Verifica el estado en Azure

```powershell
az containerapp revision list -n pc-api -g rg-proyectocafe-prod --query "[?properties.active].{name:name, provisioning:properties.provisioningState, running:properties.runningState, health:properties.healthState, traffic:properties.trafficWeight, image:properties.template.containers[0].image}" -o table

az containerapp revision list -n pc-portal -g rg-proyectocafe-prod --query "[?properties.active].{name:name, provisioning:properties.provisioningState, running:properties.runningState, health:properties.healthState, traffic:properties.trafficWeight, image:properties.template.containers[0].image}" -o table
```

Esperado para ambas apps:

- `Provisioned`
- `Running`
- `Healthy`
- `traffic = 100`
- Imagen con el SHA del commit desplegado

## 7. Ejecuta el smoke test funcional

Define el usuario smoke en tu terminal, sin pegar la contraseña en el chat ni en
el repositorio:

```powershell
$env:PROYECTOCAFE_SMOKE_EMAIL = Read-Host "Email smoke"
$env:PROYECTOCAFE_SMOKE_PASSWORD = Read-Host "Password smoke" -MaskInput
```

Ejecuta:

```powershell
& 'C:\ProyectoCafe\scripts\smoke-azure.ps1' -ApiBaseUrl 'https://pc-api.orangemushroom-7496c01d.centralus.azurecontainerapps.io' -PortalBaseUrl 'https://pc-portal.orangemushroom-7496c01d.centralus.azurecontainerapps.io' -ExpectedCookieSameSite Lax -ExpectedCookieDomain 'orangemushroom-7496c01d.centralus.azurecontainerapps.io' -TimeoutSec 120
```

Debe terminar con **SMOKE TEST OK** (código de salida `0`).

## Notas

- **Auto-pausa de Azure SQL:** si el deploy falla en migraciones con
  *“Database 'coffee.dev' ... is not currently available”*, la base estaba en
  `Resuming` por la oferta gratuita. Espera a que pase a `Online` y relanza el
  job fallido (**Re-run failed jobs**) con aprobación.
- **Rollback:** si el smoke test falla, no promociones. El resumen del workflow
  muestra las imágenes anteriores; restáuralas con:
  ```powershell
  az containerapp update -n pc-api -g rg-proyectocafe-prod --image "<imagen-anterior-api>"
  az containerapp update -n pc-portal -g rg-proyectocafe-prod --image "<imagen-anterior-portal>"
  ```
- **Costo $0:** no crear ACR, Key Vault, Storage ni recursos adicionales;
  mantener `minReplicas=0`, la cuota de Log Analytics y la oferta gratuita de
  Azure SQL.
