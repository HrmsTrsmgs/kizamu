targetScope = 'resourceGroup'

param config object

resource databaseAccount 'Microsoft.Storage/storageAccounts@2025-01-01' = {
  name: 'kizamudemo${uniqueString(resourceGroup().id)}'
  location: config.location
  kind: 'StorageV2'
  sku: { name: 'Standard_LRS' }
  properties: { allowSharedKeyAccess: true }
}

resource fileService 'Microsoft.Storage/storageAccounts/fileServices@2025-01-01' = {
  parent: databaseAccount
  name: 'default'
}

var databaseApps = [config.apps.aspnetApi.name, config.apps.nodeApi.name]

resource shares 'Microsoft.Storage/storageAccounts/fileServices/shares@2025-01-01' = [for app in databaseApps: {
  parent: fileService
  name: app
  properties: { enabledProtocols: 'SMB' }
}]

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: config.logsName
  location: config.location
  properties: {
    sku: { name: 'PerGB2018' }
    retentionInDays: 30
  }
}

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: config.environmentName
  location: config.location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
    workloadProfiles: [
      { name: 'Consumption', workloadProfileType: 'Consumption' }
    ]
    zoneRedundant: false
    peerAuthentication: { mtls: { enabled: false } }
    peerTrafficConfiguration: { encryption: { enabled: false } }
  }
}

resource databaseStorage 'Microsoft.App/managedEnvironments/storages@2025-01-01' = [for (app, index) in databaseApps: {
  parent: environment
  name: app
  properties: {
    azureFile: {
      accountName: databaseAccount.name
      accountKey: databaseAccount.listKeys().keys[0].value
      shareName: shares[index].name
      accessMode: 'ReadWrite'
    }
  }
}]

output environmentId string = environment.id
