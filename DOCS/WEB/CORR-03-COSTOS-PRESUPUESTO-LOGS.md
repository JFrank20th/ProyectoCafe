# CORR-03 — Cerrar brechas de costos, presupuesto y verificación de logs

**Sesión:** correctiva 3 de 6 · **Depende de:** verificación Prompt 14 · **Habilita:** CORR-06
**Permisos de escritura de esta sesión:** configuración de **Azure Budgets** (recurso de gestión sin costo de recurso) si se confirma que no genera cargos; documentación en `DOCS/WEB/`. Todo lo demás en Azure es **solo lectura**. No desplegar aplicaciones ni cambiar configuración de Container Apps/SQL/Storage/Log Analytics.

## Contexto verificado (22–23/12/2026)

- Suscripción `fe111718-3dfb-477b-a126-3f492091bf75`, RG `rg-proyectocafe-prod` y RG `AzureSql`.
- Inventario activo esperado: `databasesqlcoffee` (`master`, `coffee.dev`) en `AzureSql`; `log-proyectocafe-prod`, `cae-proyectocafe-prod`, `pc-api`, `pc-portal`, `pc-web`, `storagecoffedev` en `rg-proyectocafe-prod`.
- Hallazgo Cost Management (ActualCost, MonthToDate):
  - `coffee.dev`: USD 0.00.
  - Log Analytics: USD 0.00.
  - `storagecoffedev` actual: ~USD 0.00001 (y registro residual ~USD 0.0000004 en RG `AzureSql`).
  - Container Apps: sin cargos en la consulta.
  - `acrproyectocafe` (RG `rg-proyectocafe-prod`, retirado): USD 2.857 histórico.
  - RG `AzureSql`: **USD 37.258** de `microsoft.sql/servers` en el mes en curso, correspondiente a `proyectcoffee.dev` (USD 36.411) y `proyectcoffee.dev_backup_20261201` (USD 0.847), figuran como **deleted** el 18–21/12/2026 (gasto histórico del mes, no recursos activos).
- El presupuesto `presupuesto-proyectocafe-prod` tiene ámbito RG `rg-proyectocafe-prod`, importe USD 1, gasto actual USD 2.857 y avisos 60/80/100 % activos; **no cubre** el RG `AzureSql` ni el resto de la suscripción.
- Log Analytics `log-proyectocafe-prod`: `PerGB2018`, retención 30 días, cuota diaria `0.1 GB`, `dataIngestionStatus=RespectQuota`; sin Application Insights ni diagnostic settings. La API de consulta devolvió `tables: []` para `Usage` y `ContainerAppConsoleLogs_CL`; los logs en vivo de las últimas 100 líneas por app no mostraron secretos/PII.
- Storage `storagecoffedev`: `UsedCapacity` 374 bytes; `Transactions`/`Egress`/`Ingress` devolvieron series vacías en la consulta CLI.

## Objetivo

Dejar evidencia verificable de cumplimiento de §3.3 de `DOCS/PLAN-PC-WEB.md`, cerrar la brecha de cobertura del presupuesto y confirmar la ausencia de secretos/PII en logs sin habilitar features de pago.

## Pasos

1. Comprobar rama `Development` limpia y sincronizada con `origin/Development` (solo para dejar evidencia y docs; no modificar código ni infraestructura).
2. **Cost Management e inventario (solo lectura):**
   - Ejecutar consultas de `ActualCost` (`MonthToDate`) a nivel suscripción, RG `rg-proyectocafe-prod` y RG `AzureSql`, con reintentos espaciados si Azure devuelve `429`.
   - Verificar `az resource list` en la suscripción y en ambos RG; confirmar que no hay ACR, Key Vault, App Insights, Front Door/CDN, WAF, Redis, Functions, Logic Apps, Container Apps Jobs, Private Endpoints ni Azure SQL adicional activos.
   - Confirmar en `az sql db list-deleted --subscription ... -g AzureSql -s databasesqlcoffee` que `proyectcoffee.dev` y `proyectcoffee.dev_backup_20261201` están eliminadas y que `coffee.dev` sigue siendo la única base no sistema, en oferta gratuita (`GP_S_Gen5`, `useFreeLimit=true`, `freeLimit=AutoPause`, `autoPauseDelay=60`, 32 GiB). No restaurar ni copiar bases.
3. **Presupuesto (escritura permitida solo en Azure Budgets):**
   - Confirmar con el usuario/owner en la sesión que se autoriza crear/ajustar un presupuesto de Azure (Azure Budgets no crea recursos facturables; no crear Action Groups, alertas de Azure Monitor, diagnostic settings ni Log Analytics).
   - Verificar el presupuesto existente:
     ```powershell
     $Sub = 'fe111718-3dfb-477b-a126-3f492091bf75'
     $Rg  = 'rg-proyectocafe-prod'
     az rest --method get --url "https://management.azure.com/subscriptions/$Sub/resourceGroups/$Rg/providers/Microsoft.Consumption/budgets/presupuesto-proyectocafe-prod?api-version=2023-05-01" -o json
     ```
   - Si el ámbito no se puede cambiar en el presupuesto existente, crear un presupuesto adicional de **ámbito suscripción** (por ejemplo nombre `presupuesto-proyectocafe-sub`, importe razonable acordado, periodicidad mensual, notificaciones Actual 60/80/100 % al correo del owner, sin Action Groups) usando `az rest --method put` sobre `Microsoft.Consumption/budgets/...` a nivel suscripción. Si el usuario no autoriza la escritura, documentar el hallazgo y dejarlo pendiente sin inventar resultado.
   - Verificar por `GET` que el presupuesto resultante cubre el RG `AzureSql` y la suscripción; registrar importe, umbrales y fecha.
4. **Log Analytics y logs sin secretos/PII (solo lectura):**
   - Verificar configuración del workspace (`PerGB2018`, retención 30, cuota `0.1 GB`), `appLogsConfiguration` del environment apuntando al workspace y ausencia de `microsoft.insights/components` y `diagnosticsettings` en Storage/Container Apps/SQL.
   - Reintentar consultas KQL (`Usage` 30d/24h y búsqueda de secretos/PII en `ContainerAppConsoleLogs_CL` 7d) por REST de Log Analytics y, si la API sigue devolviendo `tables: []`, investigar la causa en solo lectura (metadatos de tablas/permisos/ingesta, portal de Azure Monitor si el usuario lo aporta) sin habilitar diagnostic settings, Application Insights ni cambiar cuota/plan.
   - Revisar en vivo `az containerapp logs show --tail 200` por app (filtrar localmente por patrones de secretos/PII sin volcar valores sensibles en la respuesta) y comprobar variables/secretos de `pc-api` (solo nombres/`secretRef`, nunca valores).
   - No crear alertas de métricas de Storage/Log Analytics (posible cargo de Azure Monitor); mantenerlas documentadas en `DOCS/WEB/ALERTAS-COSTOS-PENDIENTES.md`.
5. **Storage y métricas (solo lectura):**
   - Revisar `UsedCapacity`, `Transactions`, `Egress`, `Ingress` con `--interval PT24H` y, si no hay series, consultar métricas por portal/REST o documentar que no hay actividad en el periodo; confirmar `StorageV2`, `Standard_LRS`, `Hot`, `allowSharedKeyAccess=false`, contenedor `web-media` público blob, lifecycle, sin versionado/soft delete/static website/CORS/diagnostic settings.
6. **Documentar:**
   - Actualizar `DOCS/WEB/RUNBOOK-PRODUCCION.md` y `DOCS/WEB/VERIFICACION-FASE-7-PENDIENTE.md` con cifras reales, fecha, resultados de presupuesto, hallazgos de logs/métricas y cualquier acción pendiente. No crear ni modificar código, workflows ni infraestructura.

## Criterios de aceptación

- [ ] Evidencia actualizada de Cost Management (suscripción, RG prod y RG AzureSql) con cifras reales y explicación del gasto histórico de bases eliminadas.
- [ ] Inventario activo sin recursos de pago no aprobados; SQL `coffee.dev` en oferta gratuita, sin bases/copias adicionales.
- [ ] Presupuesto con cobertura de suscripción/`AzureSql` creado o verificado (si hubo autorización) o brecha reportada con claridad; sin crear recursos de pago.
- [ ] Resultado documentado de KQL/logs en vivo, cuota de Log Analytics y métricas de Storage; sin habilitar features pagas.
- [ ] Documentación en `DOCS/WEB/` actualizada.

## Restricciones

- No crear ni habilitar Application Insights, diagnostic settings, Action Groups, alertas de Azure Monitor, Azure Monitor workspace, DCR, Storage extra, Azure SQL adicional/copias, ni modificar tier/configuración de SQL/Storage/Container Apps/Log Analytics.
- No borrar recursos de Azure ni tomar acciones sobre las bases eliminadas; si aparece un recurso activo no esperado, reportarlo sin tocarlo.
- No imprimir secretos, cadenas de conexión, tokens ni PII en la salida o en documentos.
- No hacer commit/push salvo que el usuario lo pida expresamente; si se permite, solo documentación.
