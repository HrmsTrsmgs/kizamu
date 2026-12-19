targetScope = 'resourceGroup'

param config object
param images object
param googleClientId string

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' existing = {
  name: config.environmentName
}
resource registry 'Microsoft.ContainerRegistry/registries@2025-11-01' existing = {
  name: config.registryName
}
resource pullIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: config.pullIdentityName
}

var blazor = {
  image: images.blazor
  port: 8080
  external: true
  env: []
  proxyKey: 'ReverseProxy__Clusters__backend__Destinations__backend__Address'
}

var react = {
  image: images.react
  port: 3000
  external: true
  env: [{ name: 'PORT', value: '3000' }]
  proxyKey: 'API_BASE_URL'
}

var publicDefinitions = [
  union(config.apps.blazorAspnet, blazor, { backendName: config.apps.aspnetApi.name })
  union(config.apps.blazorNode, blazor, { backendName: config.apps.nodeApi.name })
  union(config.apps.reactAspnet, react, { backendName: config.apps.aspnetApi.name })
  union(config.apps.reactNode, react, { backendName: config.apps.nodeApi.name })
]

var definitions = concat([
  union(config.apps.aspnetApi, {
    image: images.aspnetApi
    port: 8080
    external: false
    env: [{ name: 'GOOGLE_CLIENT_ID', value: googleClientId }]
  })
  union(config.apps.nodeApi, {
    image: images.nodeApi
    port: 5213
    external: false
    env: [{ name: 'HOST', value: '0.0.0.0' }, { name: 'PORT', value: '5213' }, { name: 'GOOGLE_CLIENT_ID', value: googleClientId }]
  })
], publicDefinitions)

module services './container-app.bicep' = [for (app, index) in definitions: {
  name: 'service-${index}'
  params: {
    location: config.location
    environmentId: environment.id
    registryServer: registry.properties.loginServer
    pullIdentityId: toLower(pullIdentity.id)
    app: union(app, {
      env: app.external ? concat(app.env, [{
        name: app.proxyKey
        value: 'https://${app.backendName}.internal.${environment.properties.defaultDomain}'
      }]) : app.env
    })
  }
}]

resource healthRoutes 'Microsoft.App/managedEnvironments/httpRouteConfigs@2025-07-01' = [for route in [
  { name: 'kizamuaspnethealth', appName: config.apps.aspnetApi.name }
  { name: 'kizamunodehealth', appName: config.apps.nodeApi.name }
]: {
  parent: environment
  name: route.name
  properties: {
    rules: [
      {
        routes: [
          {
            match: {
              path: '/api/health'
            }
          }
        ]
        targets: [{ containerApp: route.appName }]
      }
    ]
  }
  dependsOn: [services]
}]
output publicUrls array = [for app in publicDefinitions: 'https://${app.name}.${environment.properties.defaultDomain}']
