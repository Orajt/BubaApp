# Deployment SEOHOST.pl — Build i deploy

## Objective
Zbudować artefakty publish lokalnie, wgrać je na VPS przez `rsync`, uruchomić aplikację jako `documentshop.service` (systemd) i potwierdzić, że proces wstaje, ładuje env vary, wykonuje migracje EF i nasłuchuje na `127.0.0.1:5000`. Skrypt `deploy/seohost/deploy-seohost.sh` musi być idempotentny — drugie uruchomienie tylko restartuje usługę z nowymi binarkami.

## Files
- `deploy/seohost/deploy-seohost.sh` — create — skrypt: `dotnet publish` → `rsync` → `ssh systemctl restart`
- `deploy/seohost/documentshop.service` — create — systemd unit dla SEOHOST (analog `hetzner-deployment/05_build-i-deploy.md`, z `EnvironmentFile=/etc/documentshop/env.conf`)
- `deploy/seohost/README.md` — create — krótka instrukcja: jak uruchomić deploy, jak sprawdzić logi, jak rollback
- `.gitignore` — modify — dodaj `deploy/seohost/*.local` (lokalne overridy host/user)

## Checklist
- [ ] **Utwórz katalog `deploy/seohost/` w repo**:
  ```bash
  mkdir -p deploy/seohost
  ```
- [ ] **Skrypt `deploy/seohost/deploy-seohost.sh`** (executable, `chmod +x`):
  ```bash
  #!/usr/bin/env bash
  set -euo pipefail
  HOST="${SEOHOST_HOST:-deploy@<IP_VPS_LUB_DOMENA>}"
  REMOTE_DIR="/var/documentshop/app"
  PROJECT="Logopedia.Web"

  echo "==> dotnet publish $PROJECT (Release, linux-x64)"
  rm -rf out/seohost
  dotnet publish "$PROJECT" -c Release -r linux-x64 --self-contained false -o out/seohost

  echo "==> rsync → $HOST:$REMOTE_DIR"
  rsync -az --delete --exclude='appsettings.local.json' out/seohost/ "$HOST:$REMOTE_DIR/"

  echo "==> systemctl restart documentshop on $HOST"
  ssh "$HOST" "sudo systemctl restart documentshop && sleep 2 && sudo systemctl is-active documentshop"

  echo "==> tail journal (15 lines)"
  ssh "$HOST" "sudo journalctl -u documentshop -n 15 --no-pager"
  echo "==> done"
  ```
  Wartość `<IP_VPS_LUB_DOMENA>` zostaw jako placeholder; każdy operator nadpisuje przez `SEOHOST_HOST=deploy@1.2.3.4 ./deploy/seohost/deploy-seohost.sh`. Zapisz host w `deploy/seohost/host.local` (git-ignored — patrz krok poniżej) — w skrypcie dodaj `[[ -f deploy/seohost/host.local ]] && source deploy/seohost/host.local`
- [ ] **Systemd unit `deploy/seohost/documentshop.service`**:
  ```ini
  [Unit]
  Description=Logopedia (DocumentShop) — Blazor Web App on SEOHOST.pl
  After=network.target postgresql.service
  Requires=postgresql.service

  [Service]
  Type=notify
  WorkingDirectory=/var/documentshop/app
  ExecStart=/usr/bin/dotnet /var/documentshop/app/Logopedia.Web.dll
  Restart=on-failure
  RestartSec=10
  User=deploy
  Group=deploy
  EnvironmentFile=/etc/documentshop/env.conf
  SyslogIdentifier=documentshop

  # Hardening
  PrivateTmp=true
  NoNewPrivileges=true
  ProtectSystem=strict
  ProtectHome=true
  ReadWritePaths=/var/documentshop/files /var/documentshop/backup
  ProtectKernelTunables=true
  ProtectKernelModules=true
  ProtectControlGroups=true
  RestrictAddressFamilies=AF_INET AF_INET6 AF_UNIX
  LockPersonality=true

  [Install]
  WantedBy=multi-user.target
  ```
  **Uwaga**: `Type=notify` wymaga `Microsoft.Extensions.Hosting.Systemd` + `builder.Host.UseSystemd()` w `Program.cs`. Jeśli nieobecne → zmień na `Type=simple` lub dodaj pakiet — sprawdź `grep -n UseSystemd Logopedia.Web/Program.cs` (jeśli brak, dodaj `builder.Host.UseSystemd()` przed `var app = builder.Build();` i `dotnet add Logopedia.Web package Microsoft.Extensions.Hosting.Systemd`)
- [ ] **README `deploy/seohost/README.md`** — krótka instrukcja (3 sekcje):
  - **Pierwszy deploy**: skopiuj `documentshop.service` na VPS (`scp deploy/seohost/documentshop.service deploy@<IP>:/tmp/`), `sudo mv /tmp/documentshop.service /etc/systemd/system/`, `sudo systemctl daemon-reload`, `sudo systemctl enable documentshop`, potem lokalnie `./deploy/seohost/deploy-seohost.sh`
  - **Kolejne deploye**: tylko `./deploy/seohost/deploy-seohost.sh`
  - **Rollback**: `ssh deploy@<IP> "cd /var/documentshop && sudo systemctl stop documentshop && sudo rm -rf app.bad && sudo mv app app.bad && sudo mv app.previous app && sudo systemctl start documentshop"` (zakłada, że skrypt deploy robi kopię `app.previous` — **dodaj** do skryptu krok `rsync` z `--backup --backup-dir=../app.previous`)
- [ ] **Aktualizacja skryptu o backup poprzedniej wersji**: w `deploy-seohost.sh` zamień linijkę rsync na:
  ```bash
  ssh "$HOST" "test -d $REMOTE_DIR && sudo rm -rf $REMOTE_DIR.previous && sudo cp -al $REMOTE_DIR $REMOTE_DIR.previous || true"
  rsync -az --delete --exclude='appsettings.local.json' out/seohost/ "$HOST:$REMOTE_DIR/"
  ```
  (hardlink-copy → poprzednia wersja zajmuje ~0 dodatkowych GB)
- [ ] **`.gitignore`** — dodaj na końcu pliku:
  ```
  # SEOHOST deployment — local-only overrides
  deploy/seohost/host.local
  deploy/seohost/*.local
  out/seohost/
  ```
- [ ] **Pierwszy deploy** (zgodnie z README): skopiuj unit, enable, uruchom `deploy-seohost.sh`; oczekuj w terminalu sekwencji:
  - `dotnet publish` kończy się sukcesem (`Build succeeded.`)
  - `rsync` wgrywa pliki (`sent X bytes received Y bytes`)
  - `systemctl is-active documentshop` zwraca `active`
  - `journalctl -u documentshop -n 15` pokazuje: `Applying EF Core migrations...`, `EF Core migrations applied successfully.`, `Now listening on: http://localhost:5000`
- [ ] **Smoke z VPS**: `ssh deploy@<IP> "curl -sI http://localhost:5000/"` → `HTTP/1.1 200 OK` lub `301/302` (redirect do HTTPS — w porządku, w pełni działa po części 06)
- [ ] **Smoke logów (5 min observation)**: `ssh deploy@<IP> "sudo journalctl -u documentshop -f"` — pozostaw na 5 min, NIE może być żadnych `Exception`, `Error`, `Critical`; jeśli są — diagnozuj **zanim** przejdziesz do części 06 (typowe winowajce: zły connection string, brak migracji, brak uprawnień do `/var/documentshop/files`)
- [ ] **Test restartu**: `ssh deploy@<IP> "sudo systemctl restart documentshop && sleep 5 && sudo systemctl is-active documentshop"` → `active`. Drugie uruchomienie `deploy-seohost.sh` nie powinno robić nic kontrowersyjnego (nowy publish = nowe pliki + restart)

## Compliance
Coding standards §`Program.cs` Web — wzorzec docelowy (composition root przez `AddLogopedia*`, niezmieniony) · CLAUDE.md §Deployment (`dotnet publish` + systemd + Nginx) · CLAUDE.md §Licensing constraint (rsync — GPL ale używamy jako narzędzie, nie linkujemy; systemd — LGPL — OK dla unitu)
