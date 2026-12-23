@description('Nombre de la Container App.')
@minLength(2)
@maxLength(32)
param name string

@description('Region de la Container App.')
param location string

@description('Resource ID del Container Apps Environment.')
param managedEnvironmentId string

@description('Imagen completa del contenedor (registro/repositorio:tag inmutable).')
@minLength(1)
param image string

@description('Puerto interno del contenedor.')
param targetPort int

@description('Expone el ingress a Internet.')
param external bool = true

@description('Permite trafico HTTP ademas de HTTPS.')
param allowInsecure bool = false

@description('Minimo de replicas (0 para escalar a cero y mantener costo bajo).')
@minValue(0)
param minReplicas int = 0

@description('Maximo de replicas.')
@minValue(1)
param maxReplicas int = 1

@description('CPU del contenedor, como valor JSON (ej. 0.5).')
param cpu string = '0.5'

@description('Memoria del contenedor (ej. 1Gi).')
param memory string = '1Gi'

@description('Almacenamiento efimero del contenedor (ej. 2Gi).')
param ephemeralStorage string = '2Gi'

@description('Variables de entorno del contenedor.')
param environmentVariables array = []

@description('Secretos propios de la Container App (nombre/valor); no usa Key Vault.')
param secrets array = []

@description('Probes de startup, liveness y readiness.')
param probes array = []

@description('Asigna identidad administrada de sistema (solo pc-api la usa para Storage).')
param systemAssignedIdentity bool = false

resource app 'Microsoft.App/containerApps@2024-03-01' = {
  name: name
  location: location
  identity: {
    type: systemAssignedIdentity ? 'SystemAssigned' : 'None'
  }
  properties: {
    managedEnvironmentId: managedEnvironmentId
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: external
        targetPort: targetPort
        allowInsecure: allowInsecure
        transport: 'auto'
        traffic: [
          {
            latestRevision: true
            weight: 100
          }
        ]
      }
      secrets: secrets
    }
    template: {
      containers: [
        {
          name: name
          image: image
          resources: {
            cpu: json(cpu)
            memory: memory
            ephemeralStorage: ephemeralStorage
          }
          env: environmentVariables
          probes: probes
        }
      ]
      scale: {
        minReplicas: minReplicas
        maxReplicas: maxReplicas
      }
    }
  }
}

@description('Resource ID de la Container App.')
output id string = app.id

@description('FQDN del ingress de la Container App.')
output fqdn string = app.properties.configuration.ingress.fqdn
