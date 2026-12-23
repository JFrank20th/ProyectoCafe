# Alertas de presupuesto y consumo — estado y comandos pendientes

- **Fecha de verificación:** 22 de diciembre de 2026 (actualización CORR-03: 23/12/2026, ~04:40 UTC)
- **Suscripción:** `Azure subscription 1` (`fe111718-3dfb-477b-a126-3f492091bf75`)
- **Resource group:** `rg-proyectocafe-prod` (y RG `AzureSql`)
- **Política:** costo Azure $0 estricto (`DOCS/PLAN-PC-WEB.md` §3.3). Las
  alertas de presupuesto **no bloquean ni limitan el gasto**: solo notifican.

## 1. Presupuesto mensual — CONFIGURADO

Se creó un presupuesto mensual a nivel de resource group mediante
`Microsoft.Consumption/budgets` (recurso sin cargo):

| Campo | Valor |
| --- | --- |
| Nombre | `presupuesto-proyectocafe-prod` |
| Ámbito | `/subscriptions/fe111718-3dfb-477b-a126-3f492091bf75/resourceGroups/rg-proyectocafe-prod` |
| Importe | `1.00 USD` al mes (umbral de aviso, no de corte) |
| Periodicidad | `Monthly` |
| Vigencia | `2026-12-01` a `2031-12-31` |
| Notificaciones | `60 %` actual, `80 %` actual, `100 %` actual y `100 %` previsto |
| Destinatario | `joya1028@gmail.com` (usuario propietario de la suscripción) |

Verificación (solo lectura):

```powershell
az rest --method get `
  --url "https://management.azure.com/subscriptions/fe111718-3dfb-477b-a126-3f492091bf75/resourceGroups/rg-proyectocafe-prod/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-prod?api-version=2023-05-01" `
  -o json
```

Actualizar el destinatario o los umbrales (volver a ejecutar el `PUT` con el
mismo JSON cambiando `contactEmails`/`threshold`):

```powershell
$sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$url = "https://management.azure.com/subscriptions/$sub/resourceGroups/rg-proyectocafe-prod/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-prod?api-version=2023-05-01"
$body = @{
  properties = @{
    category   = 'Cost'
    amount     = 1.0
    timeGrain  = 'Monthly'
    timePeriod = @{ startDate = '2026-12-01T00:00:00Z'; endDate = '2031-12-31T23:59:59Z' }
    notifications = @{
      Actual_60     = @{ enabled = $true; operator = 'GreaterThanOrEqualTo'; threshold = 60;  thresholdType = 'Actual';     contactEmails = @('joya1028@gmail.com') }
      Actual_80     = @{ enabled = $true; operator = 'GreaterThanOrEqualTo'; threshold = 80;  thresholdType = 'Actual';     contactEmails = @('joya1028@gmail.com') }
      Actual_100    = @{ enabled = $true; operator = 'GreaterThanOrEqualTo'; threshold = 100; thresholdType = 'Actual';     contactEmails = @('joya1028@gmail.com') }
      Forecasted_100 = @{ enabled = $true; operator = 'GreaterThanOrEqualTo'; threshold = 100; thresholdType = 'Forecasted'; contactEmails = @('joya1028@gmail.com') }
    }
  }
} | ConvertTo-Json -Depth 8
$body | az rest --method put --url $url --body '@-' -o json
```

### 1.1 Presupuesto de ámbito suscripción (CORR-03) — CONFIGURADO

Creado el **23/12/2026 (~04:39 UTC)** con autorización explícita del owner en
sesión, porque el presupuesto de RG no cubría el RG `AzureSql` ni el resto de
la suscripción. `PUT` sobre `Microsoft.Consumption/budgets` a nivel
suscripción (recurso de gestión sin cargo; sin Action Groups, sin alertas de
Azure Monitor, sin diagnostic settings):

| Campo | Valor |
| --- | --- |
| Nombre | `presupuesto-proyectocafe-sub` |
| Ámbito | `/subscriptions/fe111718-3dfb-477b-a126-3f492091bf75` (cubre `rg-proyectocafe-prod`, RG `AzureSql` y toda la suscripción) |
| Importe | `5.00 USD` al mes (acordado con el owner) |
| Periodicidad | `Monthly` |
| Vigencia | `2026-12-01` a `2031-12-31` |
| Notificaciones | `Actual` 60 %, 80 % y 100 % (operador `GreaterThanOrEqualTo`) |
| Destinatario | `joya1028@gmail.com` |
| Grupos/acciones | `contactGroups: []`, `contactRoles: []`; sin Action Groups |

Verificación (solo lectura):

```powershell
az rest --method get `
  --url "https://management.azure.com/subscriptions/fe111718-3dfb-477b-a126-3f492091bf75/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-sub?api-version=2023-05-01" `
  -o json
```

Resultado del `GET` de verificación (23/12/2026 ~04:40 UTC): ámbito de
suscripción correcto, importe `5.0`, notificaciones `actual_60`, `actual_80`,
`actual_100` habilitadas a `joya1028@gmail.com`, `contactGroups: []`.
`currentSpend` devolvió `0.0 USD` al crearse (evaluación asíncrona de
Consumption); Cost Management MonthToDate de la suscripción suma
**USD 40.115010** (histórico del mes: ACR retirado USD 2.856998 + bases
eliminadas en RG `AzureSql` USD 37.257999 + Storage mínimo), por lo que los
avisos pueden dispararse hasta el siguiente ciclo mensual. No se modificó
`presupuesto-proyectocafe-prod`.

## 2. Log Analytics — configuración verificada, alertas pendientes

Verificación de solo lectura del workspace `log-proyectocafe-prod`:

- SKU `PerGB2018`
- Retención `30` días
- Cuota diaria `0.1 GB` (`workspaceCapping.dailyQuotaGb = 0.1`)
- Sin Application Insights ni diagnostic settings de Storage.

**Pendiente / bloqueado por política $0:** alertas al `60 %` (`0.06 GB/día`) y
`80 %` (`0.08 GB/día`) de la cuota diaria. Las reglas de alerta de búsqueda de
registros de Azure Monitor (`scheduledQueryRules`) y/o los grupos de acción
pueden generar cargos de Azure Monitor fuera de la concesión gratuita de
Container Apps; la política §3.3 prohíbe crear servicios/configuraciones
facturables sin aprobación explícita. No se crearon para no violar el costo $0.
Al alcanzar la cuota diaria, Log Analytics deja de ingerir datos (no factura
automáticamente el exceso de cuota configurada).

Si se aprueba el posible cargo de Azure Monitor (o se confirma que las reglas
quedan dentro de una franquicia aplicable), los comandos exactos son:

```powershell
$sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$rg  = 'rg-proyectocafe-prod'
$ws  = 'log-proyectocafe-prod'

# 1) Grupo de acción con notificación por correo (sin SMS/voz).
az monitor action-group create `
  --subscription $sub --resource-group $rg `
  --name ag-proyectocafe-costos `
  --short-name pcCostos `
  --action email costos-email joya1028@gmail.com

$actionGroupId = az monitor action-group show `
  --subscription $sub --resource-group $rg `
  --name ag-proyectocafe-costos --query id -o tsv

$workspaceId = az monitor log-analytics workspace show `
  --subscription $sub --resource-group $rg `
  --workspace-name $ws --query id -o tsv

# 2) Alerta al 60 % de la cuota diaria (0.1 GB * 0.6 = 0.06 GB).
#    Requiere la extensión scheduled-query:
#      az extension add --name scheduled-query
#    La consulta suma los MB ingeridos desde el inicio del día UTC;
#    valida el resultado en el workspace antes de activar.
$query60 = @'
Usage
| where TimeGenerated >= startofday(now())
| summarize IngestedGB = sum(Quantity) / 1024.0
| where IngestedGB >= 0.06
'@
az monitor scheduled-query create `
  --subscription $sub --resource-group $rg `
  --name alerta-log-analytics-60 `
  --scopes $workspaceId `
  --condition "count 'toremove' > 0" `
  --condition-query toremove=$query60 `
  --evaluation-frequency 1h --window-size 1h `
  --severity 2 --action $actionGroupId `
  --description "Log Analytics supera el 60% de la cuota diaria (0.06 GB)."

# 3) Alerta al 80 % de la cuota diaria (0.1 GB * 0.8 = 0.08 GB).
$query80 = @'
Usage
| where TimeGenerated >= startofday(now())
| summarize IngestedGB = sum(Quantity) / 1024.0
| where IngestedGB >= 0.08
'@
az monitor scheduled-query create `
  --subscription $sub --resource-group $rg `
  --name alerta-log-analytics-80 `
  --scopes $workspaceId `
  --condition "count 'toremove' > 0" `
  --condition-query toremove=$query80 `
  --evaluation-frequency 1h --window-size 1h `
  --severity 1 --action $actionGroupId `
  --description "Log Analytics supera el 80% de la cuota diaria (0.08 GB)."
```

> Nota: la sintaxis exacta de `Usage.Quantity` (unidad) puede variar según el
> esquema del workspace; antes de activar una regla, ejecuta la consulta en
> Log Analytics y confirma que `IngestedGB` coincide con `workspaceCapping`.
> En cuanto exista `storagecoffedev` (Fase 2), añade también alertas de
> capacidad, transacciones, egress y presupuesto con los mismos criterios de
> aprobación.

## 3. Verificación de Cost Management e inventario

Antes y después de cada despliegue:

```powershell
$sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$rg  = 'rg-proyectocafe-prod'

# Inventario: no deben aparecer ACR, Key Vault, Application Insights, Front Door,
# Storage distinto de la excepción aprobada, ni réplicas dedicadas.
az resource list --subscription $sub --resource-group $rg -o table

# Configuración de escala de las tres apps (pc-web debe seguir en 0/1).
foreach ($app in 'pc-api','pc-portal','pc-web') {
  az containerapp show --subscription $sub --resource-group $rg --name $app `
    --query "{app:'$app',min:properties.template.scale.minReplicas,max:properties.template.scale.maxReplicas,cpu:properties.template.containers[0].resources.cpu,mem:properties.template.containers[0].resources.memory}" -o table
}
```

También revisar **Cost Management → Análisis de costos** (suscripción,
`rg-proyectocafe-prod` y RG `AzureSql`) y confirmar que el consumo de Container
Apps, Log Analytics y Azure SQL se mantiene dentro de las concesiones gratuitas.

**CORR-03 (23/12/2026, ActualCost MonthToDate):** suscripción USD 40.115010
(RG prod USD 2.857011 por ACR retirado + Storage USD 0.0000124; RG `AzureSql`
USD 37.257999 por `proyectcoffee.dev` USD 36.411174, su backup USD 0.846825 y
residual Storage USD 0.000000436; `coffee.dev`, Log Analytics y Container Apps
USD 0.00 / sin filas). El gasto del RG `AzureSql` es histórico de bases
eliminadas (18 y 21/12/2026). El presupuesto de suscripción
`presupuesto-proyectocafe-sub` cubre desde ahora todos esos ámbitos.

## 4. Storage `storagecoffedev` — estado y alertas pendientes (Fase 2)

- **Fecha de verificación:** 22 de diciembre de 2026.
- **Estado:** cuenta recreada con `scripts/setup-storage-web.ps1`:
  `StorageV2` / `Standard_LRS` / `Hot`, `AllowSharedKeyAccess=false`,
  `AllowBlobPublicAccess=true`, `enableHttpsTrafficOnly=true`,
  `minimumTlsVersion=TLS1_2`, `publicNetworkAccess=Enabled`.
- **Contenedor:** solo `web-media` con `publicAccess=Blob` (lectura pública de
  blobs sin listado). No hay static website ni CORS configurado.
- **Sin features de pago:** no se habilitaron Defender for Storage, diagnostic
  settings, CDN/Front Door, private endpoints, versionado, snapshots ni soft
  delete. `Microsoft.Security` no está registrado en la suscripción, por lo que
  `az security pricing show -n StorageAccounts` devuelve “Subscription Not
  Registered”; no se registró ni configuró Defender.
- **Lifecycle:** activo con reglas `web-media-limpiar-temporales` (`tmp/`, 1
  día), `web-media-limpiar-huerfanos` (`orphans/`, 7 días) y
  `web-media-limpiar-variantes-obsoletas` (`obsolete/`, 7 días). Las variantes
  activas se borran de forma síncrona desde `MediaService` al reemplazar,
  despublicar o eliminar productos/historias.
- **Identidad/RBAC:** `pc-api` tiene identidad administrada `SystemAssigned`
  (principal `c5c530e5-ed3a-43cd-9f2e-520a40127faa`) con rol
  `Storage Blob Data Contributor` únicamente en el scope del contenedor
  `/subscriptions/.../storageAccounts/storagecoffedev/blobServices/default/containers/web-media`.
  Sin Key Vault, sin clave de cuenta, sin `storage-connection-string`.
- **Inventario verificado en `rg-proyectocafe-prod`:** `log-proyectocafe-prod`,
  `cae-proyectocafe-prod`, `pc-api`, `pc-portal` y `storagecoffedev` (sin ACR,
  Key Vault, Application Insights, Front Door, WAF, Redis, Functions, Logic
  Apps, Container Apps Jobs ni otras cuentas de Storage). `pc-api` mantiene
  `minReplicas=0`/`maxReplicas=2`; `pc-web` se despliega con 0/1.
- **Cost Management (consulta REST `Microsoft.CostManagement/query`,
  `MonthToDate` en `rg-proyectocafe-prod`):** el resultado del 22/12/2026
  muestra un cargo histórico de **USD 2.8569982434** en
  `microsoft.containerregistry/registries` (ACR retirado antes de Fase 2) y
  **USD 0.0** en Log Analytics; `storagecoffedev` aún no presenta consumo
  facturable (recién creado). No hay recursos de pago nuevos por la Fase 2.
- **Azure SQL verificado en modo lectura:** base `coffee.dev`,
  `GP_S_Gen5_2` serverless, `useFreeLimit=true`,
  `freeLimitExhaustionBehavior=AutoPause`, `autoPauseDelay=60`,
  `maxSizeBytes=34359738368` (32 GiB); estado actual `Paused`. No crear copias
  ni escalar tiers.

**Métricas verificadas en CORR-03 (23/12/2026, `--interval PT24H`, ventana
2026-12-23T03:34Z–04:34Z):** `UsedCapacity` 374 bytes, `Transactions` 4,
`Egress` 4 292 bytes, `Ingress` 4 007 bytes. Configuración sin cambios:
`StorageV2`, `Standard_LRS`, `Hot`, TLS 1.2, HTTPS only,
`allowSharedKeyAccess=false`, contenedor único `web-media` público `blob`,
lifecycle activo, sin versionado/soft delete/static website/CORS/diagnostic
settings/Defender (Microsoft.Security no registrado).

**Pendiente / bloqueado por política $0:** reglas de alerta de métricas de
Storage (`UsedCapacity`, `Transactions`, `Egress`/`Ingress`) mediante
`Microsoft.Insights/metricAlerts`, porque las alertas de Azure Monitor pueden
generar cargos fuera de la concesión gratuita y requieren aprobación explícita.
El presupuesto `presupuesto-proyectocafe-prod` (60/80/100 %) cubre el RG prod y
el nuevo presupuesto `presupuesto-proyectocafe-sub` (Actual 60/80/100 %) cubre
toda la suscripción, incluido `storagecoffedev` y RG `AzureSql`. Si se aprueba
el gasto o se confirma que las alertas quedan dentro de una franquicia
aplicable, los comandos de referencia son:

```powershell
$sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
$rg  = 'rg-proyectocafe-prod'
$storageId = az storage account show -n storagecoffedev -g $rg --subscription $sub --query id -o tsv

# Grupo de acción por correo (reutilizar si ya existe; sin SMS/voz).
az monitor action-group create `
  --subscription $sub --resource-group $rg `
  --name ag-proyectocafe-costos --short-name pcCostos `
  --action email costos-email joya1028@gmail.com

$actionGroupId = az monitor action-group show `
  --subscription $sub --resource-group $rg `
  --name ag-proyectocafe-costos --query id -o tsv

# Capacidad (ejemplo: avisar si supera 2 GiB; ajustar el umbral aprobado).
az monitor metrics alert create `
  --subscription $sub --resource-group $rg `
  --name alerta-storage-capacidad --scopes $storageId `
  --condition "total UsedCapacity > 2147483648" `
  --window-size 1h --evaluation-frequency 1h --severity 2 `
  --action $actionGroupId `
  --description "storagecoffedev supera el umbral de capacidad acordado."

# Transacciones por hora (ejemplo: 100.000 operaciones/hora).
az monitor metrics alert create `
  --subscription $sub --resource-group $rg `
  --name alerta-storage-transacciones --scopes $storageId `
  --condition "total Transactions > 100000" `
  --window-size 1h --evaluation-frequency 1h --severity 2 `
  --action $actionGroupId `
  --description "storagecoffedev supera el umbral de transacciones acordado."

# Egress por hora (ejemplo: 1 GiB/hora; el egress gratuito es ~100 GB/mes por suscripción).
az monitor metrics alert create `
  --subscription $sub --resource-group $rg `
  --name alerta-storage-egress --scopes $storageId `
  --condition "total Egress > 1073741824" `
  --window-size 1h --evaluation-frequency 1h --severity 2 `
  --action $actionGroupId `
  --description "storagecoffedev supera el umbral de salida de datos acordado."
```

## 5. Verificación Fase 6 (22 de diciembre de 2026, solo lectura)

- Presupuesto `presupuesto-proyectocafe-prod` verificado vía REST:
  notificaciones `Actual 60/80/100 %` y `Forecasted 100 %` habilitadas a
  `joya1028@gmail.com`. `currentSpend` = 2.857 USD y `forecastSpend` = 4.329 USD
  por el cargo histórico de Container Registry (ACR retirado); no hay cargos
  nuevos de `pc-web`.
- Log Analytics `log-proyectocafe-prod`: cuota diaria `0.1 GB`,
  `RespectQuota`, retención 30 días. Consumo `Usage` de 30 días:
  **20,994 MB (49 filas)**, muy por debajo de la cuota; sin Application
  Insights ni diagnostic settings. No hay `scheduledQueryRules` ni
  `actionGroups` (alertas 60/80 % siguen pendientes de aprobación por política
  $0).
- Cost Management (MonthToDate): `Container Registry 2.856998 USD` (histórico)
  y `Log Analytics 0.0 USD`; `storagecoffedev` sin cargo facturable al corte.
- Inventario sin recursos de pago nuevos; `pc-web` aún no desplegada (Fase 7).
- Detalle y comandos reproducibles en `DOCS/WEB/QA-FASE-6.md`.

## 6. Actualización CORR-03 (23 de diciembre de 2026, solo lectura salvo presupuesto)

- **Presupuesto de suscripción:** creado y verificado
  `presupuesto-proyectocafe-sub` (USD 5.00/mes, avisos Actual 60/80/100 % a
  `joya1028@gmail.com`, sin Action Groups); cubre RG `AzureSql` y toda la
  suscripción. Ver §1.1.
- **Log Analytics:** `PerGB2018`, retención 30 días, cuota diaria `0.1 GB`,
  `dataIngestionStatus=RespectQuota`, mismo `customerId` en el environment.
  KQL por REST directo autenticado: `Usage` 30 d = 53 filas / 21.0476 MB;
  24 h = 1.4379 MB (~0.00144 GB, muy por debajo de 0.1 GB/día). Sin
  Application Insights, diagnostic settings, Action Groups ni alertas de Azure
  Monitor. Búsqueda de secretos/PII en `ContainerAppConsoleLogs_CL` 7 d:
  sin secretos/PII (patrón amplio con falsos positivos de `CancellationToken`,
  stack traces, fallos de autorización y texto SQL de columnas EF Core).
- **Logs en vivo (`--tail 200`):** `pc-api` 89 líneas (1 texto SQL con nombres
  de columnas, sin valores; 3 fallos de autorización sin secretos),
  `pc-portal`/`pc-web` 17 líneas cada una sin coincidencias. Secretos de
  `pc-api`: solo `db-connection-string` y `jwt-signing-key` con `secretRef`.
- **Alertas aún pendientes por política $0:** reglas de búsqueda de Log
  Analytics (60/80 % de cuota) y alertas de métricas de Storage; no se crearon.
- **Nota operativa:** en Windows, `az rest --body` con JSON que contiene `|`
  puede devolver falsamente `tables: []`; usar REST directo autenticado
  (`Invoke-WebRequest` con token) o archivo de body para KQL.
