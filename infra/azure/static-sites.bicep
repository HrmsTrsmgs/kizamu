targetScope = 'resourceGroup'

param portalSiteName string
param portalLocation string
param documentationSiteName string
param documentationLocation string

var freeSku = {
  name: 'Free'
  tier: 'Free'
}

resource portalSite 'Microsoft.Web/staticSites@2022-09-01' = {
  name: portalSiteName
  location: portalLocation
  sku: freeSku
  properties: {}
}

resource documentationSite 'Microsoft.Web/staticSites@2022-09-01' = {
  name: documentationSiteName
  location: documentationLocation
  sku: freeSku
  properties: {}
}
