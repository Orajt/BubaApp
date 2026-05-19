// NextStep — demo deployment template
// Provisions: App Service Plan (Linux B1), App Service (.NET 10),
// PostgreSQL Flexible Server (B1ms), database, firewall rule.
// NOT production-ready — see deployment/azure/README.md for the gaps to close before going live.

@description('Azure region for all resources.')
param location string = resourceGroup().location

@description('Short environment name (e.g. demo, dev). Used as a tag.')
param environmentName string = 'demo'

@description('Globally-unique App Service name. Becomes <name>.azurewebsites.net.')
param appServiceName string

@description('Globally-unique PostgreSQL Flexible Server name. Becomes <name>.postgres.database.azure.com.')
param postgresServerName string

@description('PostgreSQL administrator login.')
param postgresAdminLogin string

@description('PostgreSQL administrator password. Pass via env var, never commit.')
@secure()
param postgresAdminPassword string

@description('Application database name created on the server.')
param databaseName string = 'documentshop'

@description('Public base URL of the app (e.g. https://documentshop.example.com). Used in email links.')
param appBaseUrl string

@description('SMTP host for outgoing email (e.g. smtp.gmail.com).')
param emailSmtpHost string

@description('SMTP port for outgoing email.')
param emailSmtpPort int = 587

@description('SMTP login username.')
param emailUsername string

@description('SMTP password. Pass via env var, never commit.')
@secure()
param emailPassword string

@description('From address used in outgoing emails.')
param emailFromAddress string

@description('Display name shown in the From field of outgoing emails.')
param emailFromDisplayName string

@description('Filesystem path where uploaded files are stored on the host. On Azure App Service Linux, /home/* is writable + persistent across restarts and redeploys (managed storage).')
param fileStorageBasePath string = '/home/data/files'

var commonTags = {
  project: 'NextStep'
  environment: environmentName
  managedBy: 'bicep'
}

var appServicePlanName = '${appServiceName}-plan'
var postgresFqdn = '${postgresServerName}.postgres.database.azure.com'
var connectionString = 'Host=${postgresFqdn};Database=${databaseName};Username=${postgresAdminLogin};Password=${postgresAdminPassword};SslMode=Require'

resource appServicePlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: appServicePlanName
  location: location
  tags: commonTags
  kind: 'linux'
  sku: {
    name: 'B1'
    tier: 'Basic'
    size: 'B1'
    family: 'B'
    capacity: 1
  }
  properties: {
    reserved: true
  }
}

resource appService 'Microsoft.Web/sites@2024-04-01' = {
  name: appServiceName
  location: location
  tags: commonTags
  kind: 'app,linux'
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      appCommandLine: 'dotnet NextStep.Web.dll'
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      alwaysOn: false
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'WEBSITE_RUN_FROM_PACKAGE'
          value: '1'
        }
        {
          name: 'ConnectionStrings__DefaultConnection'
          value: connectionString
        }
        {
          name: 'AllowedHosts'
          value: '*'
        }
        {
          name: 'Logging__LogLevel__Default'
          value: 'Information'
        }
        {
          name: 'Logging__LogLevel__Microsoft.AspNetCore'
          value: 'Warning'
        }
        {
          name: 'App__BaseUrl'
          value: appBaseUrl
        }
        {
          name: 'Email__SmtpHost'
          value: emailSmtpHost
        }
        {
          name: 'Email__SmtpPort'
          value: string(emailSmtpPort)
        }
        {
          name: 'Email__Username'
          value: emailUsername
        }
        {
          name: 'Email__Password'
          value: emailPassword
        }
        {
          name: 'Email__FromAddress'
          value: emailFromAddress
        }
        {
          name: 'Email__FromDisplayName'
          value: emailFromDisplayName
        }
        {
          name: 'FileStorage__BasePath'
          value: fileStorageBasePath
        }
        {
          name: 'RateLimiting__Enabled'
          value: 'true'
        }
        {
          name: 'RateLimiting__Global__PermitLimit'
          value: '100'
        }
        {
          name: 'RateLimiting__Global__WindowSeconds'
          value: '60'
        }
        {
          name: 'RateLimiting__Global__QueueLimit'
          value: '0'
        }
        {
          name: 'RateLimiting__Global__SegmentsPerWindow'
          value: '6'
        }
        {
          name: 'RateLimiting__Auth__PermitLimit'
          value: '10'
        }
        {
          name: 'RateLimiting__Auth__WindowSeconds'
          value: '900'
        }
        {
          name: 'RateLimiting__Auth__QueueLimit'
          value: '0'
        }
        {
          name: 'RateLimiting__Auth__SegmentsPerWindow'
          value: '5'
        }
        {
          name: 'RateLimiting__Contact__PermitLimit'
          value: '5'
        }
        {
          name: 'RateLimiting__Contact__WindowSeconds'
          value: '3600'
        }
        {
          name: 'RateLimiting__Contact__QueueLimit'
          value: '0'
        }
        {
          name: 'RateLimiting__Contact__SegmentsPerWindow'
          value: '4'
        }
        {
          name: 'RateLimiting__Comments__PermitLimit'
          value: '10'
        }
        {
          name: 'RateLimiting__Comments__WindowSeconds'
          value: '3600'
        }
        {
          name: 'RateLimiting__Comments__QueueLimit'
          value: '0'
        }
        {
          name: 'RateLimiting__Comments__SegmentsPerWindow'
          value: '4'
        }
      ]
    }
  }
}

resource postgresServer 'Microsoft.DBforPostgreSQL/flexibleServers@2024-08-01' = {
  name: postgresServerName
  location: location
  tags: commonTags
  sku: {
    name: 'Standard_B1ms'
    tier: 'Burstable'
  }
  properties: {
    version: '16'
    administratorLogin: postgresAdminLogin
    administratorLoginPassword: postgresAdminPassword
    storage: {
      storageSizeGB: 32
      autoGrow: 'Disabled'
    }
    backup: {
      backupRetentionDays: 7
      geoRedundantBackup: 'Disabled'
    }
    highAvailability: {
      mode: 'Disabled'
    }
  }
}

resource postgresDatabase 'Microsoft.DBforPostgreSQL/flexibleServers/databases@2024-08-01' = {
  parent: postgresServer
  name: databaseName
  properties: {
    charset: 'UTF8'
    collation: 'en_US.utf8'
  }
}

// Demo-only: opens the server to traffic from any Azure-hosted service.
// Replace with Private Endpoint + VNet integration before production.
resource postgresFirewallAllowAzure 'Microsoft.DBforPostgreSQL/flexibleServers/firewallRules@2024-08-01' = {
  parent: postgresServer
  name: 'AllowAllAzureServicesAndResourcesWithinAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

output appServiceName string = appService.name
output appServiceUrl string = 'https://${appService.properties.defaultHostName}'
output postgresFqdn string = postgresFqdn
