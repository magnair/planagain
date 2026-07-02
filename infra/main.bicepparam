using './main.bicep'

// Non-secret values. Secrets are supplied at deploy time from GitHub Actions secrets.
// See .github/workflows/infra.yml.
param appName = readEnvironmentVariable('APP_NAME', 'planagain-api')
param location = readEnvironmentVariable('AZURE_LOCATION', 'westeurope')
param frontendBaseUrl = readEnvironmentVariable('FRONTEND_BASE_URL', 'https://magnair.github.io/planagain')

// Secrets (sourced from environment variables set by the workflow).
param pgAdminPassword = readEnvironmentVariable('PG_ADMIN_PASSWORD', '')
param jwtSecret = readEnvironmentVariable('JWT_SECRET', '')
param googleClientId = readEnvironmentVariable('GOOGLE_CLIENT_ID', '')
param googleClientSecret = readEnvironmentVariable('GOOGLE_CLIENT_SECRET', '')
