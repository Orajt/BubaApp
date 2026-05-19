# Logopedia — Azure deployment (demo)

Bicep template + step-by-step commands to provision Logopedia on Azure and publish `Logopedia.Web` to App Service.

## ⚠️ Demo only

This template is a **direction-of-travel** artifact for the client, not a production blueprint. Before any real launch, the gaps listed in [Before going to production](#before-going-to-production) must be closed.

What is intentionally missing:

- **No Azure Key Vault** — DB password is passed via env var into a Bicep parameter
- **No Application Insights / Log Analytics**
- **No deployment slots** (no zero-downtime deploys, no staging slot)
- **Public PostgreSQL endpoint** with a permissive `Allow Azure services` firewall rule (no Private Endpoint, no VNet integration)
- **No custom domain / managed certificate**
- **No autoscale rules, no HA, no geo-redundant backup**

## What gets provisioned

| Resource | SKU | Notes |
|----------|-----|-------|
| App Service Plan (Linux) | `B1` Basic | 1 instance, no autoscale |
| App Service (.NET 10)    | — | `linuxFxVersion: DOTNETCORE\|10.0`, HTTPS-only, run-from-package |
| PostgreSQL Flexible Server | `Standard_B1ms` Burstable | Postgres 16, 32 GB storage, 7-day backups |
| PostgreSQL database `documentshop` | — | UTF8 / `en_US.utf8` |
| Firewall rule `AllowAllAzureServicesAndResourcesWithinAzureIps` | — | Allows traffic from any Azure-hosted resource (demo convenience) |

## Requirements

- Azure CLI ≥ 2.60 — `az version`
- .NET SDK 10.0 — `dotnet --list-sdks`
- Active Azure subscription with rights to create resource groups

All commands below assume the **repo root** as the working directory.

---

## Step 1 — Sign in and select subscription

```bash
az login
az account set --subscription "<subscription-id-or-name>"
```

## Step 2 — Set the PostgreSQL admin password (env var, never committed)

bash / zsh:

```bash
export PG_ADMIN_PASSWORD='<silne-haslo-co-najmniej-12-znakow>'
```

PowerShell:

```powershell
$env:PG_ADMIN_PASSWORD = '<silne-haslo-co-najmniej-12-znakow>'
```

> Azure Postgres Flexible Server requires the password to be 8–128 characters and contain characters from at least three of: uppercase, lowercase, digits, non-alphanumeric.

## Step 3 — Create the resource group

```bash
az group create \
  --name documentshop-demo-rg \
  --location polandcentral
```

## Step 4 — Deploy the Bicep template

```bash
az deployment group create \
  --resource-group documentshop-demo-rg \
  --name documentshop-demo \
  --template-file deployment/azure/main.bicep \
  --parameters deployment/azure/main.bicepparam
```

> First run takes ~5–8 minutes (PostgreSQL provisioning is the slow step).

## Step 5 — Read the App Service name from the deployment outputs

```bash
APP_NAME=$(az deployment group show \
  --resource-group documentshop-demo-rg \
  --name documentshop-demo \
  --query properties.outputs.appServiceName.value \
  -o tsv)

echo "App Service: $APP_NAME"
```

PowerShell:

```powershell
$APP_NAME = az deployment group show `
  --resource-group documentshop-demo-rg `
  --name documentshop-demo `
  --query properties.outputs.appServiceName.value `
  -o tsv
```

## Step 6 — Publish Logopedia.Web

Always clean `./publish` first. `dotnet publish` does **not** clear the output directory, so leftover files from previous builds (e.g. an older project name like `DocumentShop.Web.*`) will be packed alongside the new ones — App Service Linux then finds two `*.runtimeconfig.json` files, gives up, and serves the default `hostingstart` placeholder page.

bash / zsh:

```bash
rm -rf ./publish ./app.zip
dotnet publish Logopedia.Web/Logopedia.Web.csproj -c Release -o ./publish
```

PowerShell:

```powershell
Remove-Item -Recurse -Force ./publish, ./app.zip -ErrorAction SilentlyContinue
dotnet publish Logopedia.Web/Logopedia.Web.csproj -c Release -o ./publish
```

## Step 7 — Pack the publish output into a ZIP

bash / zsh:

```bash
cd publish && zip -r ../app.zip . && cd ..
```

PowerShell:

```powershell
Compress-Archive -Path publish/* -DestinationPath app.zip -Force
```

> Sanity check before deploying — exactly one runtimeconfig should appear, named `Logopedia.Web.runtimeconfig.json`:
> ```bash
> unzip -l app.zip | grep runtimeconfig
> ```

## Step 8 — Deploy the ZIP to App Service

```bash
az webapp deploy \
  --resource-group documentshop-demo-rg \
  --name "$APP_NAME" \
  --src-path app.zip \
  --type zip

az webapp restart \
  --resource-group documentshop-demo-rg \
  --name "$APP_NAME"
```

> The explicit `restart` is intentional: with `WEBSITE_RUN_FROM_PACKAGE=1`, App Service usually swaps the mounted package on its own, but the swap occasionally lags. Restarting forces it to pick up the new ZIP immediately.

## Step 9 — Apply EF Core migrations (run once from a trusted machine)

```bash
PG_FQDN=$(az deployment group show \
  --resource-group documentshop-demo-rg \
  --name documentshop-demo \
  --query properties.outputs.postgresFqdn.value \
  -o tsv)

dotnet ef database update \
  --project Logopedia.Web \
  --connection "Host=$PG_FQDN;Database=documentshop;Username=dsadmin;Password=$PG_ADMIN_PASSWORD;SslMode=Require"
```

> Your machine's public IP must be allowed on the Postgres server. The `AllowAllAzureServicesAndResourcesWithinAzureIps` rule does **not** cover laptops. Add a temporary client-IP rule:
> ```bash
> MY_IP=$(curl -s https://api.ipify.org)
> az postgres flexible-server firewall-rule create \
>   --resource-group documentshop-demo-rg \
>   --name documentshop-demo-pg \
>   --rule-name dev-laptop \
>   --start-ip-address $MY_IP --end-ip-address $MY_IP
> ```
> Remove it when you are done: `az postgres flexible-server firewall-rule delete --resource-group documentshop-demo-rg --name documentshop-demo-pg --rule-name dev-laptop --yes`

## Step 10 — Smoke test

```bash
curl -I "https://$APP_NAME.azurewebsites.net"
```

Expect `HTTP/2 200`. App cold-start may take 30–60 s on B1 — retry once if you get a 503.

---

## Persistent files

Files uploaded by an admin (product PDFs and images attached via the admin panel) land in `/home/data/files/products/{id}/` on the App Service host. The path is set by the Bicep parameter `fileStorageBasePath` (`main.bicepparam`) and propagated to the application as the `FileStorage__BasePath` App Setting (read by `FileStorageOptions`).

- **Persistence**: `/home` on Azure App Service Linux is a **managed storage** mount — it survives restarts, redeploys (`az webapp deploy`), and ZIP package swaps. Only the package contents (`/home/site/wwwroot`) are replaced on deploy; everything else under `/home` is retained.
- **Backups**: nothing automated. This is the operator's responsibility. Suggested ad-hoc backup:
  ```bash
  az webapp ssh --resource-group documentshop-demo-rg --name "$APP_NAME"
  # inside the SSH session:
  tar czf /tmp/files-$(date +%F).tar.gz -C /home/data files
  # then exit and pull it down via az webapp deployment, kudu, or similar
  ```
  For demo purposes this is acceptable. For production, the bullet in [Before going to production](#before-going-to-production) outlines the right move.
- **Seed files** (`wwwroot/seed-items/DoPobrania.pdf`, cover images) are served straight from the deployed package — they do **not** live under `/home/data/files` and therefore do not need persistent storage.

## Cleanup — tear down the demo in one command

```bash
az group delete --name documentshop-demo-rg --yes --no-wait
```

---

## Troubleshooting

### You see the default "Your web app is up and running" page

Symptom: the browser shows the Azure placeholder (`Twoja aplikacja internetowa jest uruchomiona i oczekuje na Twoją zawartość`) instead of the app.

Cause: App Service's Oryx startup builder cannot pick a DLL to launch and falls back to `/defaulthome/hostingstart/hostingstart.dll`.

Check the log stream:

```bash
az webapp log tail --resource-group documentshop-demo-rg --name "$APP_NAME"
```

Look for either:

- `WARNING: Expected to find only one file with extension '.runtimeconfig.json' but found 2` → leftover files in `./publish` from a previous build. **Fix:** rerun Steps 6–8 after `rm -rf ./publish app.zip`.
- `Could not find startup file` → the ZIP was packed from the wrong directory. **Fix:** ensure `unzip -l app.zip` shows `Logopedia.Web.dll` at the root, not inside a `publish/` subfolder.

The Bicep template already sets `appCommandLine: 'dotnet Logopedia.Web.dll'` as a belt-and-braces guard, so once the deployment package contains a valid `Logopedia.Web.dll`, the app starts regardless of how many other DLLs are next to it.

### Database migrations fail with `connection refused`

Your laptop's IP is not in the Postgres firewall. Add a temporary rule as shown in Step 9.

---

## Before going to production

- **Move secrets to Azure Key Vault** — reference DB password as `@Microsoft.KeyVault(...)` in App Settings instead of inlining it
- **Add Application Insights** — wire it to the App Service via `APPLICATIONINSIGHTS_CONNECTION_STRING`
- **Enable deployment slots** — at minimum `staging` + slot swap on the `B1`-or-higher plan (slots require Standard tier or above)
- **Replace public Postgres firewall rule with Private Endpoint + VNet integration on App Service**
- **Custom domain + managed certificate** — `az webapp config hostname add` + `az webapp config ssl create`
- **Autoscale rules and HA** — bump App Service Plan to S1+, enable Postgres HA mode `ZoneRedundant`
- **Backup policy** — increase `backupRetentionDays`, enable `geoRedundantBackup`
- **Storage for uploaded files** — the demo stores admin uploads in `/home/data/files`, which is persistent across restarts and redeploys but tied to the App Service instance and not geo-redundant. For production, mount Azure Files (SMB) at `/home/data/files` (`az webapp config storage-account add`) or move the storage layer to Blob Storage and update `FileDeliveryService` accordingly
