// =============================================================================
// ProyectoCafe - infraestructura base en Azure Container Apps (costo $0)
// =============================================================================
// Alcance: resource group. Crea Log Analytics, Container Apps Environment y
// las Container Apps pc-api / pc-portal. NO crea Azure SQL: la base coffee.dev
// ya existe y se configura fuera de esta plantilla (firewall o private endpoint).
// Tampoco crea ACR ni Key Vault: las imagenes se publican en Docker Hub publico
// y los secretos se configuran como secretos propios de la Container App.
//
// No hay secretos versionados: databaseConnectionString y jwtSigningKey se
// pasan como parametros @secure() en tiempo de despliegue.
//
// Despliegue y orden recomendado: infra/README.md
// =============================================================================

targetScope = 'resourceGroup'

@description('Region de Azure para todos los recursos.')
param location string = resourceGroup().location

@description('Prefijo corto para nombres generados (minusculas, numeros y guiones).')
@minLength(2)
@maxLength(6)
param namePrefix string = 'pc'

@description('Nombre del workspace de Log Analytics. Vacio usa <prefijo>-logs.')
param logAnalyticsName string = 'log-proyectocafe-prod'

@description('Nombre del Container Apps Environment. Vacio usa <prefijo>-cae.')
param containerAppsEnvironmentName string = 'cae-proyectocafe-prod'

@description('Nombre de la Container App de la API.')
@minLength(2)
@maxLength(30)
param apiAppName string = 'pc-api'

@description('Nombre de la Container App del Portal.')
@minLength(2)
@maxLength(30)
param portalAppName string = 'pc-portal'

@description('Namespace/usuario de Docker Hub para las imagenes publicas.')
@minLength(1)
param dockerHubNamespace string = 'frank12th'

@description('Nombre del repositorio de la imagen de la API en Docker Hub.')
@minLength(1)
param apiImageName string = 'pc-api'

@description('Nombre del repositorio de la imagen del Portal en Docker Hub.')
@minLength(1)
param portalImageName string = 'pc-portal'

@description('Tag inmutable de despliegue (por ejemplo, el commit actual o un SHA completo). Obligatorio; no usar latest para desplegar.')
@minLength(1)
param imageTag string

@description('Imagen completa de la API (registro/repositorio:tag). Vacia usa Docker Hub + dockerHubNamespace + apiImageName + imageTag.')
param apiImage string = ''

@description('Imagen completa del Portal (registro/repositorio:tag). Vacia usa Docker Hub + dockerHubNamespace + portalImageName + imageTag.')
param portalImage string = ''

@description('FQDN publico del Portal para CORS, sin esquema (ej. portal.example.com). Vacio usa el FQDN del ingress.')
param portalPublicFqdn string = ''

@description('FQDN publico de la API para las variables del Portal, sin esquema. Vacio usa el FQDN del ingress.')
param apiPublicFqdn string = ''

@description('SKU del workspace de Log Analytics.')
@allowed([
  'PerGB2018'
])
param logAnalyticsSku string = 'PerGB2018'

@description('Retencion de logs en dias (30-730).')
@minValue(30)
@maxValue(730)
param logAnalyticsRetentionInDays int = 30

@description('Cuota diaria de ingesta de Log Analytics en GB como cadena decimal (ej. "0.1").')
param logAnalyticsDailyQuotaGb string = '0.1'

@description('SameSite de las cookies de sesion. Usa None solo si Portal y API estan en sitios distintos.')
@allowed([
  'Lax'
  'Strict'
  'None'
])
param cookieSameSite string = 'Lax'

@description('Dominio de las cookies (atributo Domain), sin esquema ni punto inicial (ej. example.com). Vacio = host-only.')
param cookieDomain string = ''

@description('Nombre visible de la marca en pc-portal (APP_NAME).')
param portalBrandName string = 'ProyectoCafe'

@secure()
@minLength(1)
@description('Cadena de conexion completa a Azure SQL (secreto db-connection-string de pc-api). Obligatoria; no usar valores vacios ni de ejemplo.')
param databaseConnectionString string

@secure()
@minLength(32)
@description('Clave HS256 de al menos 32 bytes (secreto jwt-signing-key de pc-api). Obligatoria y nunca debe versionarse.')
param jwtSigningKey string

@description('Crea las Container Apps. Usa false en la primera fase, antes de cargar imagenes y secretos.')
param deployApps bool = true

// -----------------------------------------------------------------------------
// Nombres resueltos
// -----------------------------------------------------------------------------

var resolvedLogAnalyticsName = empty(logAnalyticsName) ? '${namePrefix}-logs' : logAnalyticsName
var resolvedEnvironmentName = empty(containerAppsEnvironmentName) ? '${namePrefix}-cae' : containerAppsEnvironmentName

var resolvedApiImage = empty(apiImage) ? 'index.docker.io/${dockerHubNamespace}/${apiImageName}:${imageTag}' : apiImage
var resolvedPortalImage = empty(portalImage) ? 'index.docker.io/${dockerHubNamespace}/${portalImageName}:${imageTag}' : portalImage

// -----------------------------------------------------------------------------
// Recursos base
// -----------------------------------------------------------------------------

module logAnalytics 'modules/log-analytics.bicep' = {
  name: 'proyectocafe-log-analytics'
  params: {
    name: resolvedLogAnalyticsName
    location: location
    sku: logAnalyticsSku
    retentionInDays: logAnalyticsRetentionInDays
    dailyQuotaGb: logAnalyticsDailyQuotaGb
  }
}

module environment 'modules/container-apps-environment.bicep' = {
  name: 'proyectocafe-container-apps-environment'
  params: {
    name: resolvedEnvironmentName
    location: location
    logAnalyticsWorkspaceName: logAnalytics.outputs.name
  }
}

// -----------------------------------------------------------------------------
// FQDNs
// -----------------------------------------------------------------------------
// El FQDN por defecto de una Container App es <nombre>.<defaultDomain> del
// environment. Se calcula sin referenciar el recurso de la app para evitar una
// dependencia circular entre la CORS de la API y la URL de la API en el Portal.

var defaultDomain = environment.outputs.defaultDomain
var apiFqdn = empty(apiPublicFqdn) ? '${apiAppName}.${defaultDomain}' : apiPublicFqdn
var portalFqdn = empty(portalPublicFqdn) ? '${portalAppName}.${defaultDomain}' : portalPublicFqdn
var portalOrigin = 'https://${portalFqdn}'
var apiOrigin = 'https://${apiFqdn}'

// -----------------------------------------------------------------------------
// Variables de entorno y secretos
// -----------------------------------------------------------------------------

var apiEnvironmentVariables = [
  {
    name: 'Database__ConnectionString'
    secretRef: 'db-connection-string'
  }
  {
    name: 'Auth__Jwt__SigningKey'
    secretRef: 'jwt-signing-key'
  }
  {
    name: 'Auth__Cookie__Secure'
    value: 'true'
  }
  {
    name: 'Auth__Cookie__SameSite'
    value: cookieSameSite
  }
  {
    name: 'Auth__Cookie__Domain'
    value: cookieDomain
  }
  {
    name: 'Cors__AllowedOrigins__0'
    value: portalOrigin
  }
]

var portalEnvironmentVariables = [
  {
    name: 'PROYECTOCAFE_API_URL'
    value: apiOrigin
  }
  {
    name: 'PROYECTOCAFE_API_URL_INTERNAL'
    value: apiOrigin
  }
  {
    name: 'PROYECTOCAFE_AUTH_COOKIE_NAME'
    value: 'pc_at'
  }
  {
    name: 'APP_NAME'
    value: portalBrandName
  }
]

var apiSecrets = [
  {
    name: 'db-connection-string'
    value: databaseConnectionString
  }
  {
    name: 'jwt-signing-key'
    value: jwtSigningKey
  }
]

// -----------------------------------------------------------------------------
// Probes (TCP, alineados con el entorno desplegado actual)
// -----------------------------------------------------------------------------

var apiProbes = [
  {
    type: 'Startup'
    tcpSocket: {
      port: 8080
    }
    initialDelaySeconds: 1
    periodSeconds: 1
    timeoutSeconds: 3
    failureThreshold: 240
    successThreshold: 1
  }
  {
    type: 'Liveness'
    tcpSocket: {
      port: 8080
    }
    initialDelaySeconds: 0
    periodSeconds: 10
    timeoutSeconds: 5
    failureThreshold: 3
    successThreshold: 1
  }
  {
    type: 'Readiness'
    tcpSocket: {
      port: 8080
    }
    initialDelaySeconds: 0
    periodSeconds: 5
    timeoutSeconds: 5
    failureThreshold: 48
    successThreshold: 1
  }
]

var portalProbes = [
  {
    type: 'Startup'
    tcpSocket: {
      port: 3000
    }
    initialDelaySeconds: 1
    periodSeconds: 1
    timeoutSeconds: 3
    failureThreshold: 240
    successThreshold: 1
  }
  {
    type: 'Liveness'
    tcpSocket: {
      port: 3000
    }
    initialDelaySeconds: 0
    periodSeconds: 10
    timeoutSeconds: 5
    failureThreshold: 3
    successThreshold: 1
  }
  {
    type: 'Readiness'
    tcpSocket: {
      port: 3000
    }
    initialDelaySeconds: 0
    periodSeconds: 5
    timeoutSeconds: 5
    failureThreshold: 48
    successThreshold: 1
  }
]

// -----------------------------------------------------------------------------
// Container Apps
// -----------------------------------------------------------------------------

module apiApp 'modules/container-app.bicep' = if (deployApps) {
  name: 'proyectocafe-container-app-api'
  params: {
    name: apiAppName
    location: location
    managedEnvironmentId: environment.outputs.id
    image: resolvedApiImage
    targetPort: 8080
    minReplicas: 0
    maxReplicas: 2
    cpu: '0.5'
    memory: '1Gi'
    environmentVariables: apiEnvironmentVariables
    secrets: apiSecrets
    probes: apiProbes
  }
}

module portalApp 'modules/container-app.bicep' = if (deployApps) {
  name: 'proyectocafe-container-app-portal'
  params: {
    name: portalAppName
    location: location
    managedEnvironmentId: environment.outputs.id
    image: resolvedPortalImage
    targetPort: 3000
    minReplicas: 0
    maxReplicas: 3
    cpu: '0.5'
    memory: '1Gi'
    environmentVariables: portalEnvironmentVariables
    probes: portalProbes
  }
}

// -----------------------------------------------------------------------------
// Salidas
// -----------------------------------------------------------------------------

@description('Nombre del workspace de Log Analytics.')
output logAnalyticsName string = logAnalytics.outputs.name

@description('Nombre del Container Apps Environment.')
output containerAppsEnvironmentName string = environment.outputs.name

@description('Dominio por defecto del Container Apps Environment.')
output containerAppsDefaultDomain string = environment.outputs.defaultDomain

@description('Nombre de la Container App de la API.')
output apiAppName string = apiAppName

@description('Nombre de la Container App del Portal.')
output portalAppName string = portalAppName

@description('FQDN publico de la API (vacio si deployApps=false).')
output apiFqdn string = deployApps ? apiFqdn : ''

@description('FQDN publico del Portal (vacio si deployApps=false).')
output portalFqdn string = deployApps ? portalFqdn : ''

@description('FQDN real del ingress de pc-api, para verificar el valor calculado.')
output apiIngressFqdn string = deployApps ? apiApp!.outputs.fqdn : ''

@description('FQDN real del ingress de pc-portal, para verificar el valor calculado.')
output portalIngressFqdn string = deployApps ? portalApp!.outputs.fqdn : ''

@description('URL publica de la API (vacia si deployApps=false).')
output apiUrl string = deployApps ? apiOrigin : ''

@description('URL publica del Portal (vacia si deployApps=false).')
output portalUrl string = deployApps ? portalOrigin : ''

@description('Imagen de la API configurada en la plantilla.')
output apiImage string = resolvedApiImage

@description('Imagen del Portal configurada en la plantilla.')
output portalImage string = resolvedPortalImage
