#requires -Version 5.1
<#
.SYNOPSIS
    Crea o actualiza de forma idempotente la cuenta storagecoffedev para pc-web.

.DESCRIPTION
    Implementa la única excepción aprobada de costo de la política §3.3 de
    DOCS/PLAN-PC-WEB.md:
      - StorageV2 / Standard_LRS / Hot, sin replicación adicional.
      - AllowBlobPublicAccess=true solo para el contenedor web-media con
        publicAccess=Blob (lectura anónima de blobs, sin listado del contenedor).
      - AllowSharedKeyAccess=false (sin claves de cuenta ni connection string).
      - Sin versionado, snapshots, change feed, restore ni soft delete.
      - Lifecycle para temporales/huérfanos/variantes obsoletas.
      - Identidad administrada de sistema en pc-api y rol
        Storage Blob Data Contributor acotado al contenedor web-media.
      - No crea recursos adicionales ni alertas facturables.

    Permisos requeridos para ejecutarlo:
      - Microsoft.Storage/storageAccounts/write y read
      - Microsoft.App/containerApps/write y read (identidad de pc-api)
      - Microsoft.Authorization/roleAssignments/write (Owner o User Access
        Administrator) para asignar el rol acotado al contenedor.
      - Microsoft.Authorization/roleAssignments/read

    No imprime secretos ni claves. Usa Azure CLI con el contexto actual.

.PARAMETER SubscriptionId
    Suscripción de Azure. Por defecto la del entorno productivo.

.PARAMETER ResourceGroup
    Resource group de los recursos.

.PARAMETER Location
    Región de la cuenta de Storage (centralus para este entorno).

.PARAMETER StorageAccountName
    Nombre de la cuenta. Única excepción aprobada: storagecoffedev.

.PARAMETER ContainerName
    Contenedor de medios públicos sin listado: web-media.

.PARAMETER ApiAppName
    Container App que recibe la identidad administrada de sistema.
#>
[CmdletBinding()]
param(
    [string]$SubscriptionId = 'fe111718-3dfb-477b-a126-3f492091bf75',
    [string]$ResourceGroup = 'rg-proyectocafe-prod',
    [string]$Location = 'centralus',
    [string]$StorageAccountName = 'storagecoffedev',
    [string]$ContainerName = 'web-media',
    [string]$ApiAppName = 'pc-api'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Assert-AzCli {
    if (-not (Get-Command az -ErrorAction SilentlyContinue)) {
        throw "Azure CLI ('az') no está instalado o no está en PATH."
    }
}

function Invoke-AzRestJson {
    param(
        [Parameter(Mandatory = $true)][string]$Method,
        [Parameter(Mandatory = $true)][string]$Url,
        [Parameter(Mandatory = $true)][object]$Body
    )

    $json = $Body | ConvertTo-Json -Depth 20 -Compress
    $tempFile = Join-Path $PSScriptRoot (".pc-storage-body-{0}.json" -f [Guid]::NewGuid().ToString('N'))
    try {
        [System.IO.File]::WriteAllText($tempFile, $json, [System.Text.Encoding]::ASCII)
        $result = az rest --method $Method --url $Url --body "@$tempFile" --only-show-errors -o json
        if ($LASTEXITCODE -ne 0) {
            throw "Fallo az rest $Method $Url (código $LASTEXITCODE)."
        }

        if ([string]::IsNullOrWhiteSpace($result)) {
            return $null
        }

        return $result | ConvertFrom-Json
    }
    finally {
        Remove-Item -LiteralPath $tempFile -Force -ErrorAction SilentlyContinue
    }
}

function Get-ArmResource {
    param([Parameter(Mandatory = $true)][string]$Url)

    $result = az rest --method get --url $Url --only-show-errors -o json
    if ($LASTEXITCODE -ne 0) {
        return $null
    }

    return $result | ConvertFrom-Json
}

Assert-AzCli
az account set --subscription $SubscriptionId | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "No se pudo seleccionar la suscripción '$SubscriptionId'."
}

$accountBaseUrl = "https://management.azure.com/subscriptions/$SubscriptionId/resourceGroups/$ResourceGroup/providers/Microsoft.Storage/storageAccounts/${StorageAccountName}"
$accountUrl = "$accountBaseUrl`?api-version=2023-01-01"
$blobServiceUrl = "$accountBaseUrl/blobServices/default?api-version=2023-01-01"
$containerUrl = "$accountBaseUrl/blobServices/default/containers/${ContainerName}?api-version=2023-01-01"
$lifecycleUrl = "$accountBaseUrl/managementPolicies/default?api-version=2023-01-01"

Write-Host "==> Verificando cuenta de Storage '$StorageAccountName' en '$ResourceGroup' ($Location)..."

$existing = $null
try {
    $existing = az storage account show --subscription $SubscriptionId --resource-group $ResourceGroup --name $StorageAccountName --only-show-errors -o json 2>$null | ConvertFrom-Json
}
catch {
    $existing = $null
}

if ($null -eq $existing) {
    Write-Host "    Creando cuenta (StorageV2, Standard_LRS, Hot, sin claves compartidas)..."
    az storage account create `
        --subscription $SubscriptionId `
        --resource-group $ResourceGroup `
        --name $StorageAccountName `
        --location $Location `
        --kind StorageV2 `
        --sku Standard_LRS `
        --access-tier Hot `
        --allow-blob-public-access true `
        --allow-shared-key-access false `
        --https-only true `
        --min-tls-version TLS1_2 `
        --public-network-access Enabled `
        --default-action Allow `
        --only-show-errors -o none
    if ($LASTEXITCODE -ne 0) {
        throw "No se pudo crear la cuenta de Storage '$StorageAccountName'."
    }
}
else {
    if ($existing.kind -ne 'StorageV2') {
        throw "La cuenta existente '$StorageAccountName' tiene kind '$($existing.kind)'; se requiere StorageV2. No se modifica automáticamente."
    }

    if ($existing.sku.name -ne 'Standard_LRS') {
        throw "La cuenta existente '$StorageAccountName' tiene SKU '$($existing.sku.name)'; se requiere Standard_LRS."
    }

    Write-Host "    Actualizando configuración de la cuenta existente..."
}

# Estado deseado de la cuenta (idempotente). No se cambia el kind ni el SKU.
az storage account update `
    --subscription $SubscriptionId `
    --resource-group $ResourceGroup `
    --name $StorageAccountName `
    --access-tier Hot `
    --allow-blob-public-access true `
    --allow-shared-key-access false `
    --https-only true `
    --min-tls-version TLS1_2 `
    --public-network-access Enabled `
    --default-action Allow `
    --yes `
    --only-show-errors -o none
if ($LASTEXITCODE -ne 0) {
    throw "No se pudo actualizar la cuenta de Storage '$StorageAccountName'."
}

Write-Host "==> Deshabilitando versionado, soft delete, change feed y restore..."
$blobServiceBody = @{
    properties = @{
        isVersioningEnabled = $false
        deleteRetentionPolicy = @{ enabled = $false }
        containerDeleteRetentionPolicy = @{ enabled = $false }
        changeFeed = @{ enabled = $false }
        restorePolicy = @{ enabled = $false }
        lastAccessTimeTrackingPolicy = @{ enable = $false }
    }
}
Invoke-AzRestJson -Method 'put' -Url $blobServiceUrl -Body $blobServiceBody | Out-Null

Write-Host "==> Asegurando contenedor '$ContainerName' con lectura pública de blobs (sin listado)..."
$containerBody = @{
    properties = @{
        publicAccess = 'Blob'
    }
}
Invoke-AzRestJson -Method 'put' -Url $containerUrl -Body $containerBody | Out-Null

Write-Host "==> Aplicando política de lifecycle (temporales/huérfanos/variantes obsoletas)..."
# Las variantes activas se borran de forma síncrona por MediaService al
# reemplazar/despublicar/eliminar. Las reglas de lifecycle son la red de
# seguridad para prefijos de trabajo:
#   tmp/       -> borrar a los 1 día (cargas abandonadas)
#   orphans/   -> borrar a los 7 días (variantes antiguas u huérfanas)
#   obsolete/  -> borrar a los 7 días (variantes retiradas)
$lifecycleBody = @{
    properties = @{
        policy = @{
            rules = @(
                @{
                    name = 'web-media-limpiar-temporales'
                    enabled = $true
                    type = 'Lifecycle'
                    definition = @{
                        filters = @{
                            blobTypes = @('blockBlob')
                            prefixMatch = @('tmp/')
                        }
                        actions = @{
                            baseBlob = @{
                                delete = @{ daysAfterModificationGreaterThan = 1 }
                            }
                        }
                    }
                }
                @{
                    name = 'web-media-limpiar-huerfanos'
                    enabled = $true
                    type = 'Lifecycle'
                    definition = @{
                        filters = @{
                            blobTypes = @('blockBlob')
                            prefixMatch = @('orphans/')
                        }
                        actions = @{
                            baseBlob = @{
                                delete = @{ daysAfterModificationGreaterThan = 7 }
                            }
                        }
                    }
                }
                @{
                    name = 'web-media-limpiar-variantes-obsoletas'
                    enabled = $true
                    type = 'Lifecycle'
                    definition = @{
                        filters = @{
                            blobTypes = @('blockBlob')
                            prefixMatch = @('obsolete/')
                        }
                        actions = @{
                            baseBlob = @{
                                delete = @{ daysAfterModificationGreaterThan = 7 }
                            }
                        }
                    }
                }
            )
        }
    }
}
Invoke-AzRestJson -Method 'put' -Url $lifecycleUrl -Body $lifecycleBody | Out-Null

Write-Host "==> Asignando identidad administrada de sistema a '$ApiAppName'..."
$identityType = (az containerapp show --subscription $SubscriptionId --resource-group $ResourceGroup --name $ApiAppName --query "identity.type" --only-show-errors -o tsv 2>$null)
$principalId = (az containerapp show --subscription $SubscriptionId --resource-group $ResourceGroup --name $ApiAppName --query "identity.principalId" --only-show-errors -o tsv 2>$null)
if ($null -eq $identityType) { $identityType = 'None' }
if ($null -eq $principalId) { $principalId = '' }

if ([string]$identityType -notmatch 'SystemAssigned' -or [string]::IsNullOrWhiteSpace([string]$principalId)) {
    az containerapp identity assign `
        --subscription $SubscriptionId `
        --resource-group $ResourceGroup `
        --name $ApiAppName `
        --system-assigned `
        --only-show-errors -o none
    if ($LASTEXITCODE -ne 0) {
        throw "No se pudo asignar la identidad administrada de sistema a '$ApiAppName'."
    }

    $principalId = (az containerapp identity show `
        --subscription $SubscriptionId `
        --resource-group $ResourceGroup `
        --name $ApiAppName `
        --query "principalId" `
        --only-show-errors -o tsv)
}

if ([string]::IsNullOrWhiteSpace($principalId)) {
    throw "La identidad administrada de '$ApiAppName' no tiene principalId."
}

$containerScope = "/subscriptions/$SubscriptionId/resourceGroups/$ResourceGroup/providers/Microsoft.Storage/storageAccounts/$StorageAccountName/blobServices/default/containers/$ContainerName"
$roleName = 'Storage Blob Data Contributor'

Write-Host "==> Verificando asignación '$roleName' acotada al contenedor..."
$assignments = az role assignment list `
    --subscription $SubscriptionId `
    --assignee-object-id $principalId `
    --scope $containerScope `
    --role $roleName `
    --include-inherited `
    --only-show-errors -o json 2>$null | ConvertFrom-Json

$hasAssignment = $false
if ($null -ne $assignments) {
    $list = @($assignments)
    $hasAssignment = $list.Count -gt 0
}

if (-not $hasAssignment) {
    az role assignment create `
        --subscription $SubscriptionId `
        --assignee-object-id $principalId `
        --assignee-principal-type ServicePrincipal `
        --role $roleName `
        --scope $containerScope `
        --only-show-errors -o none
    if ($LASTEXITCODE -ne 0) {
        throw "No se pudo crear la asignación de rol '$roleName' en '$containerScope'. Se requieren permisos Microsoft.Authorization/roleAssignments/write (Owner o User Access Administrator)."
    }
}

Write-Host "==> Verificando estado final..."
$finalAccount = az storage account show --subscription $SubscriptionId --resource-group $ResourceGroup --name $StorageAccountName --only-show-errors -o json | ConvertFrom-Json
$finalBlobService = Get-ArmResource -Url $blobServiceUrl
$finalContainer = Get-ArmResource -Url $containerUrl
$finalLifecycle = Get-ArmResource -Url $lifecycleUrl
$finalIdentityType = (az containerapp identity show --subscription $SubscriptionId --resource-group $ResourceGroup --name $ApiAppName --query "type" --only-show-errors -o tsv)

if ($finalAccount.kind -ne 'StorageV2' -or $finalAccount.sku.name -ne 'Standard_LRS') {
    throw "Verificación fallida: kind/SKU inesperados ($($finalAccount.kind)/$($finalAccount.sku.name))."
}
if ($finalAccount.accessTier -ne 'Hot') {
    throw "Verificación fallida: accessTier no es Hot ($($finalAccount.accessTier))."
}
if ($finalAccount.allowBlobPublicAccess -ne $true) {
    throw "Verificación fallida: allowBlobPublicAccess debe ser true para web-media."
}
if ($finalAccount.allowSharedKeyAccess -ne $false) {
    throw "Verificación fallida: allowSharedKeyAccess debe ser false."
}
if ($finalContainer.properties.publicAccess -ne 'Blob') {
    throw "Verificación fallida: el contenedor '$ContainerName' debe tener publicAccess=Blob."
}
if ($finalBlobService.properties.isVersioningEnabled -eq $true) {
    throw "Verificación fallida: versionado debe estar deshabilitado."
}
if ($null -ne $finalBlobService.properties.deleteRetentionPolicy -and $finalBlobService.properties.deleteRetentionPolicy.enabled -eq $true) {
    throw "Verificación fallida: soft delete de blobs debe estar deshabilitado."
}
if ($null -eq $finalLifecycle.properties.policy.rules -or @($finalLifecycle.properties.policy.rules).Count -lt 1) {
    throw "Verificación fallida: no se encontró la política de lifecycle."
}

$summary = [pscustomobject]@{
    storageAccount = $finalAccount.name
    resourceGroup = $finalAccount.resourceGroup
    kind = $finalAccount.kind
    sku = $finalAccount.sku.name
    accessTier = $finalAccount.accessTier
    allowBlobPublicAccess = $finalAccount.allowBlobPublicAccess
    allowSharedKeyAccess = $finalAccount.allowSharedKeyAccess
    httpsOnly = $finalAccount.enableHttpsTrafficOnly
    minimumTlsVersion = $finalAccount.minimumTlsVersion
    container = $ContainerName
    containerPublicAccess = $finalContainer.properties.publicAccess
    versioning = $finalBlobService.properties.isVersioningEnabled
    softDeleteBlob = $finalBlobService.properties.deleteRetentionPolicy.enabled
    softDeleteContainer = $finalBlobService.properties.containerDeleteRetentionPolicy.enabled
    lifecycleRules = @($finalLifecycle.properties.policy.rules | ForEach-Object { $_.name })
    apiAppIdentityType = $finalIdentityType
    apiAppPrincipalId = $principalId
    roleScope = $containerScope
    role = $roleName
}

$summary | ConvertTo-Json -Depth 6
