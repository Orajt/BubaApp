// Demo parameters for NextStep Azure deployment.
// Adjust appServiceName / postgresServerName so they are globally unique before deploying.
// Set the PG_ADMIN_PASSWORD env var BEFORE running az deployment — never commit secrets.

using './main.bicep'

param environmentName = 'demo'

// Pick the region closest to the client. Common choices:
//   westeurope, polandcentral, germanywestcentral
param location = 'polandcentral'

param appServiceName = 'documentshop-demo-app'
param postgresServerName = 'documentshop-demo-pg'

param postgresAdminLogin = 'dsadmin'
param postgresAdminPassword = readEnvironmentVariable('PG_ADMIN_PASSWORD')

param databaseName = 'documentshop'

param appBaseUrl = 'https://documentshop-demo-app.azurewebsites.net'

param emailSmtpHost = 'smtp.gmail.com'
param emailSmtpPort = 587
param emailUsername = 'nextstepmddm@gmail.com'
param emailPassword = readEnvironmentVariable('EMAIL_PASSWORD', '')
param emailFromAddress = 'nextstepmddm@gmail.com'
param emailFromDisplayName = 'NextStep'

param fileStorageBasePath = '/home/data/files'
