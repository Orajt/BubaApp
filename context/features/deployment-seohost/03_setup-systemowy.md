# Deployment SEOHOST.pl — Setup systemowy

## Objective
Zainstalować na utwardzonym VPS wszystkie zależności środowiskowe: PostgreSQL 17 (z bazą i użytkownikiem aplikacji), ASP.NET Core 10 runtime, Nginx, certbot — oraz przygotować strukturę katalogów `/var/documentshop/{app,files,backup}/` z poprawnymi uprawnieniami. Bez tego kroku `dotnet` nie wystartuje, Nginx nie ma czego proxować, a aplikacja nie ma gdzie zapisać konspektów.

## Files
*(brak zmian w repo — operacje wyłącznie na VPS; finalna lista pakietów i komend skopiowana do `deploy/seohost/README.md` w części 05)*

## Checklist
- [ ] **PostgreSQL 17 z oficjalnego repo PGDG** (Ubuntu domyślnie ma starszą wersję):
  ```bash
  sudo apt install -y curl ca-certificates
  sudo install -d /usr/share/postgresql-common/pgdg
  sudo curl -fsSL https://www.postgresql.org/media/keys/ACCC4CF8.asc \
    -o /usr/share/postgresql-common/pgdg/apt.postgresql.org.asc
  echo "deb [signed-by=/usr/share/postgresql-common/pgdg/apt.postgresql.org.asc] \
    https://apt.postgresql.org/pub/repos/apt $(lsb_release -cs)-pgdg main" \
    | sudo tee /etc/apt/sources.list.d/pgdg.list
  sudo apt update
  sudo apt install -y postgresql-17 postgresql-client-17
  sudo systemctl enable --now postgresql
  sudo -u postgres psql -c "SELECT version();"
  ```
- [ ] **Utwórz bazę i użytkownika aplikacji** (hasła z password managera z części 01):
  ```bash
  sudo -u postgres psql <<'EOF'
  CREATE USER documentshop_app WITH PASSWORD '<HASLO_APP_Z_PWMGR>';
  CREATE DATABASE documentshop OWNER documentshop_app TEMPLATE template0 LC_COLLATE 'en_US.UTF-8' LC_CTYPE 'en_US.UTF-8';
  GRANT ALL PRIVILEGES ON DATABASE documentshop TO documentshop_app;
  \c documentshop
  GRANT ALL ON SCHEMA public TO documentshop_app;
  EOF
  ```
  Ustaw hasło superusera `postgres`:
  ```bash
  sudo -u postgres psql -c "ALTER USER postgres WITH PASSWORD '<HASLO_POSTGRES_Z_PWMGR>';"
  ```
  Połącz się testowo z konta `deploy` przez UNIX socket: `PGPASSWORD='<HASLO_APP>' psql -U documentshop_app -d documentshop -h localhost -c "SELECT 1;"` — musi zwrócić `1`
- [ ] **Konfiguracja `pg_hba.conf`** (`/etc/postgresql/17/main/pg_hba.conf`): pozostaw `local all all peer` dla supera, dla `documentshop_app` ustaw `host documentshop documentshop_app 127.0.0.1/32 scram-sha-256`; `sudo systemctl reload postgresql`
- [ ] **Tuning PostgreSQL** (`/etc/postgresql/17/main/postgresql.conf`) — 4 GB RAM, ~25% na shared_buffers:
  ```
  shared_buffers = 1GB
  effective_cache_size = 2GB
  work_mem = 16MB
  maintenance_work_mem = 256MB
  wal_buffers = 16MB
  max_connections = 50
  random_page_cost = 1.1        # NVMe
  ```
  `sudo systemctl restart postgresql`; `sudo -u postgres psql -c "SHOW shared_buffers;"` zweryfikuj
- [ ] **ASP.NET Core 10 runtime z packages.microsoft.com** (potwierdzone w pre-flight w części 01):
  ```bash
  wget https://packages.microsoft.com/config/ubuntu/$(lsb_release -rs)/packages-microsoft-prod.deb -O /tmp/pmprod.deb
  sudo dpkg -i /tmp/pmprod.deb
  sudo apt update
  sudo apt install -y aspnetcore-runtime-10.0
  dotnet --info     # zweryfikuj że runtime 10.0.x jest widoczny
  ```
  **Uwaga**: instalujemy `aspnetcore-runtime`, nie `dotnet-sdk` (build odbywa się lokalnie, na serwerze tylko `dotnet Logopedia.Web.dll`)
- [ ] **Nginx + certbot**:
  ```bash
  sudo apt install -y nginx python3-certbot-nginx
  sudo systemctl enable --now nginx
  curl -I http://localhost            # 200 / 80 — Nginx welcome
  ```
  Nie tworzymy jeszcze vhostu dla aplikacji — to w części 06 po przyznaniu DNS
- [ ] **Struktura katalogów `/var/documentshop/`** (zgodnie z CLAUDE.md §Deployment):
  ```bash
  sudo mkdir -p /var/documentshop/{app,files,backup}
  sudo chown -R deploy:deploy /var/documentshop/app /var/documentshop/files /var/documentshop/backup
  sudo chmod 750 /var/documentshop/files                  # tylko deploy + www (po dodaniu nginx do grupy w 06)
  sudo chmod 755 /var/documentshop/app /var/documentshop/backup
  ```
- [ ] **Katalog na sekrety** `/etc/documentshop/`:
  ```bash
  sudo mkdir -p /etc/documentshop
  sudo chown root:deploy /etc/documentshop
  sudo chmod 750 /etc/documentshop
  ```
  Plik `env.conf` z sekretami doda część 04
- [ ] **Logrotate dla journald** (Blazor + Hangfire potrafią logować dużo; bez rotacji 50 GB dysku pójdzie pod logi):
  ```bash
  sudo sed -i 's/^#SystemMaxUse=.*/SystemMaxUse=500M/' /etc/systemd/journald.conf
  sudo systemctl restart systemd-journald
  journalctl --disk-usage
  ```
- [ ] **Smoke-test PostgreSQL z konta deploy**: `sudo -u deploy bash -c "PGPASSWORD='<HASLO_APP>' psql -h localhost -U documentshop_app -d documentshop -c '\\\\dt'"` → musi zwrócić "No relations found" (baza pusta — EF zrobi migracje przy starcie aplikacji w części 05)
- [ ] **Smoke-test dotnet**: `dotnet --list-runtimes` → musi zawierać linijkę `Microsoft.AspNetCore.App 10.0.x [/usr/share/dotnet/shared/Microsoft.AspNetCore.App]`

## Compliance
CLAUDE.md §Deployment (struktura `/var/documentshop/`, PostgreSQL self-hosted, ASP.NET Core runtime) · CLAUDE.md §Licensing constraint (PostgreSQL — PostgreSQL License, ASP.NET Core — MIT, Nginx — BSD-2, certbot — Apache 2.0 — wszystko OK dla komercyjnego użytku)
