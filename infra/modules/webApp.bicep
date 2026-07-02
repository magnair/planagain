// Web App — ASP.NET Core 9 on Linux App Service
@description('Name of the web app (must be globally unique).')
param name string

@description('Azure region for the web app.')
param location string

@description('Tags applied to the resource.')
param tags object = {}

@description('Resource id of the App Service Plan.')
param appServicePlanId string

@description('PostgreSQL connection string (ConnectionStrings__Default).')
@secure()
param connectionString string

@description('JWT signing secret.')
@secure()
param jwtSecret string

@description('JWT issuer.')
param jwtIssuer string

@description('JWT audience.')
param jwtAudience string

@description('JWT expiry in minutes.')
param jwtExpiryMinutes string

@description('Google OAuth client id.')
@secure()
param googleClientId string

@description('Google OAuth client secret.')
@secure()
param googleClientSecret string

@description('Allowed frontend origin(s), comma-separated.')
param frontendBaseUrl string

resource webApp 'Microsoft.Web/sites@2024-04-01' = {
  name: name
  location: location
  tags: tags
  kind: 'app,linux'
  properties: {
    serverFarmId: appServicePlanId
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|9.0'
      alwaysOn: true
      webSocketsEnabled: true // required for SignalR
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      healthCheckPath: '/health'
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'ConnectionStrings__Default'
          value: connectionString
        }
        {
          name: 'Jwt__Secret'
          value: jwtSecret
        }
        {
          name: 'Jwt__Issuer'
          value: jwtIssuer
        }
        {
          name: 'Jwt__Audience'
          value: jwtAudience
        }
        {
          name: 'Jwt__ExpiryMinutes'
          value: jwtExpiryMinutes
        }
        {
          name: 'Google__ClientId'
          value: googleClientId
        }
        {
          name: 'Google__ClientSecret'
          value: googleClientSecret
        }
        {
          name: 'Frontend__BaseUrl'
          value: frontendBaseUrl
        }
      ]
    }
  }
}

output defaultHostName string = webApp.properties.defaultHostName
output name string = webApp.name
