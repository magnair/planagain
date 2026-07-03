// PlanAgain — backend infrastructure (App Service + PostgreSQL)
targetScope = 'resourceGroup'

@description('Base name used to derive resource names. Must be globally-unique-friendly.')
param appName string

@description('Azure region for all resources.')
param location string = resourceGroup().location

@description('PostgreSQL administrator login.')
param pgAdminLogin string = 'kanbanadmin'

@description('PostgreSQL administrator password.')
@secure()
param pgAdminPassword string

@description('JWT signing secret (min 32 chars).')
@secure()
param jwtSecret string

@description('JWT issuer.')
param jwtIssuer string = 'kanban-api'

@description('JWT audience.')
param jwtAudience string = 'kanban-app'

@description('JWT expiry in minutes.')
param jwtExpiryMinutes string = '60'

@description('Google OAuth client id.')
@secure()
param googleClientId string

@description('Google OAuth client secret.')
@secure()
param googleClientSecret string

@description('Frontend base URL used for OAuth redirects (single URL).')
param frontendBaseUrl string

@description('Allowed CORS origins (scheme+host, no path), e.g. [ \'https://magnair.github.io\' ].')
param corsAllowedOrigins array

var tags = {
  application: 'planagain'
  managedBy: 'bicep'
}

var planName = '${appName}-plan'
var webAppName = appName
var pgServerName = '${appName}-pg'
var databaseName = 'kanban'

var connectionString = 'Host=${postgres.outputs.fqdn};Port=5432;Database=${databaseName};Username=${pgAdminLogin};Password=${pgAdminPassword};SSL Mode=Require;Trust Server Certificate=true'

module appServicePlan 'modules/appServicePlan.bicep' = {
  name: 'appServicePlan'
  params: {
    name: planName
    location: location
    tags: tags
  }
}

module postgres 'modules/postgres.bicep' = {
  name: 'postgres'
  params: {
    name: pgServerName
    location: location
    tags: tags
    administratorLogin: pgAdminLogin
    administratorPassword: pgAdminPassword
    databaseName: databaseName
  }
}

module webApp 'modules/webApp.bicep' = {
  name: 'webApp'
  params: {
    name: webAppName
    location: location
    tags: tags
    appServicePlanId: appServicePlan.outputs.id
    connectionString: connectionString
    jwtSecret: jwtSecret
    jwtIssuer: jwtIssuer
    jwtAudience: jwtAudience
    jwtExpiryMinutes: jwtExpiryMinutes
    googleClientId: googleClientId
    googleClientSecret: googleClientSecret
    frontendBaseUrl: frontendBaseUrl
    corsAllowedOrigins: corsAllowedOrigins
  }
}

output webAppName string = webApp.outputs.name
output webAppHostName string = webApp.outputs.defaultHostName
output webAppUrl string = 'https://${webApp.outputs.defaultHostName}'
