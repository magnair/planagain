// App Service Plan — Linux, Basic B1
@description('Name of the App Service Plan.')
param name string

@description('Azure region for the plan.')
param location string

@description('Tags applied to the resource.')
param tags object = {}

resource plan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: 'B1'
    tier: 'Basic'
  }
  kind: 'linux'
  properties: {
    reserved: true // required for Linux
  }
}

output id string = plan.id
output name string = plan.name
