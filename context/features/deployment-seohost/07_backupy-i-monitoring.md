# Deployment SEOHOST.pl — Backupy i monitoring

## Objective
Zabezpieczyć dane (DB + pliki konspektów) backupem offsite na Backblaze B2, ustawić zewnętrzny monitoring uptime'u i przeprowadzić pełny smoke-test produkcji (login → zakup PayU sandbox → mail z linkiem → pobranie pliku). Po tym kroku można powiedzieć, że deployment jest "go-live ready" — nie tylko działa, ale jest też odporny na utratę VPS i obserwowany.

## Files
- `deploy/seohost/backup-db.sh` — create — `pg_dump` z gzip + retencja 14 dni lokalnie + sync na B2
- `deploy/seohost/backup-files.sh` — create — `tar` katalogu `/var/documentshop/files/` + sync na B2
- `deploy/seohost/rclone.conf.example` — create — przykładowa konfiguracja `rclone` dla Backblaze B2 (bez sekretów — z placeholderami)
- `deploy/seohost/crontab.example` — create — przykładowy crontab dla użytkownika `deploy` (commitowany jako referencja)
- `deploy/seohost/README.md` — modify — dodaj sekcję "Backupy" i "Smoke-test"

## Checklist
### Backupy DB i plików
- [ ] **Instalacja `rclone` na VPS**:
  ```bash
  sudo apt install -y rclone
  rclone version          # min. 1.60+
  ```
- [ ] **Konfiguracja `rclone` dla Backblaze B2**: jako użytkownik `deploy`:
  ```bash
  rclone config           # n) new → name: "b2" → type: 16 (Backblaze B2) → wklej keyID i applicationKey z części 01
  rclone lsd b2:          # potwierdzenie — listing bucketów
  rclone mkdir b2:nextstep-seohost-backups
  ```
  Skopiuj `~/.config/rclone/rclone.conf` do `deploy/seohost/rclone.conf.example` (anonimizując sekrety placeholderami `<B2_KEY_ID>` / `<B2_APP_KEY>`) i commituj do repo
- [ ] **Skrypt `deploy/seohost/backup-db.sh`**:
  ```bash
  #!/usr/bin/env bash
  set -euo pipefail
  TS=$(date +%F_%H%M)
  LOCAL_DIR=/var/documentshop/backup/db
  REMOTE=b2:nextstep-seohost-backups/db
  mkdir -p "$LOCAL_DIR"

  source /etc/documentshop/env.conf      # ConnectionStrings__DefaultConnection
  PG_PASS=$(echo "$ConnectionStrings__DefaultConnection" | grep -oP 'Password=\K[^;]+')

  PGPASSWORD="$PG_PASS" pg_dump \
    -h localhost -U documentshop_app -d documentshop -F c -Z 6 \
    -f "$LOCAL_DIR/db-${TS}.dump"

  # Retencja lokalna — 14 dni
  find "$LOCAL_DIR" -name 'db-*.dump' -mtime +14 -delete

  # Offsite — sync na B2 (z retencją 30 dni B2-side)
  rclone copy "$LOCAL_DIR/db-${TS}.dump" "$REMOTE/" --b2-hard-delete
  rclone delete "$REMOTE/" --min-age 30d --b2-hard-delete

  echo "[$(date)] DB backup OK — $LOCAL_DIR/db-${TS}.dump ($(du -h $LOCAL_DIR/db-${TS}.dump | cut -f1))"
  ```
  Deploy na VPS: `scp deploy/seohost/backup-db.sh deploy@<IP>:/var/documentshop/backup/`; `chmod +x /var/documentshop/backup/backup-db.sh`
- [ ] **Skrypt `deploy/seohost/backup-files.sh`**:
  ```bash
  #!/usr/bin/env bash
  set -euo pipefail
  TS=$(date +%F)
  LOCAL_DIR=/var/documentshop/backup/files
  REMOTE=b2:nextstep-seohost-backups/files
  mkdir -p "$LOCAL_DIR"

  tar -czf "$LOCAL_DIR/files-${TS}.tar.gz" -C /var/documentshop files

  # Retencja lokalna — 7 dni (pliki mogą być duże)
  find "$LOCAL_DIR" -name 'files-*.tar.gz' -mtime +7 -delete

  # Offsite — sync + retencja 30 dni
  rclone copy "$LOCAL_DIR/files-${TS}.tar.gz" "$REMOTE/" --b2-hard-delete
  rclone delete "$REMOTE/" --min-age 30d --b2-hard-delete

  echo "[$(date)] FILES backup OK — $LOCAL_DIR/files-${TS}.tar.gz"
  ```
  Deploy analogicznie
- [ ] **Crontab `deploy/seohost/crontab.example`** (na VPS: `crontab -e` jako `deploy`):
  ```cron
  # DB dump co 6h
  0 */6 * * * /var/documentshop/backup/backup-db.sh >> /var/log/documentshop-backup.log 2>&1
  # Pliki — raz dziennie 03:30
  30 3 * * * /var/documentshop/backup/backup-files.sh >> /var/log/documentshop-backup.log 2>&1
  ```
  Sprawdź `/var/log/documentshop-backup.log` — wymaga `sudo touch /var/log/documentshop-backup.log && sudo chown deploy:deploy /var/log/documentshop-backup.log`
- [ ] **Test restore z B2 (DRY RUN)**: pobierz **najstarszy** dump z B2 do `/tmp` i odtwórz do bazy testowej:
  ```bash
  rclone copy b2:nextstep-seohost-backups/db/$(rclone lsf b2:nextstep-seohost-backups/db | head -1) /tmp/
  sudo -u postgres createdb documentshop_restore_test
  PGPASSWORD='<HASLO_POSTGRES>' pg_restore -h localhost -U postgres -d documentshop_restore_test -c /tmp/db-*.dump
  PGPASSWORD='<HASLO_POSTGRES>' psql -h localhost -U postgres -d documentshop_restore_test -c "SELECT count(*) FROM \"AspNetUsers\";"
  sudo -u postgres dropdb documentshop_restore_test
  ```
  **Backup który nie jest przetestowany nie istnieje** — ten krok jest non-skipable

### Monitoring zewnętrzny
- [ ] **UptimeRobot Free** (z konta założonego w części 01) → `Add Monitor`:
  - Monitor 1: HTTP(s) → `https://nextstep.pl/` → 5 min interval → "Domain Up" alert
  - Monitor 2: HTTP(s) → `https://nextstep.pl/oferta` → 5 min interval → alert
  - (opcjonalnie) Monitor 3: HTTP(s) → `https://nextstep.pl/api/payu/notify` z metodą POST + body `{}` — oczekiwany 400/422 (nie crash) — wykrywa, kiedy webhook handler padnie
  - Alerty: email admina + telefon SMS (Free ma limit; w razie potrzeby push do Telegrama via webhook)
- [ ] **Healthcheck endpoint** (opcjonalnie, jeśli jeszcze nie ma): w `Logopedia.Web/Program.cs` dodaj `app.MapGet("/healthz", () => Results.Ok("ok"));` przed `app.Run()`; UptimeRobot Monitor 4 na `/healthz` (szybszy niż renderowanie Home)

### Pełny smoke-test produkcyjny
Każdy punkt **musi** przejść — to ostateczna definicja go-live'u. Notuj wynik w PR description.

- [ ] **Login admina** przez przeglądarkę: `https://nextstep.pl/Account/Login` → admin credentials → `/` (dashboard); brak `Permission denied` w `journalctl -u documentshop`
- [ ] **Przegląd publicznych stron**: `/`, `/oferta`, `/blog`, `/uslugi`, `/o-nas`, `/kontakt`, `/regulamin`, `/polityka-prywatnosci`, `/zwroty`, `/faq` — wszystko 200, brak 500
- [ ] **Lista produktów w `/admin/products`** — InteractiveServer renderuje listę, klik "Edit" otwiera formularz, klik "Save" zapisuje (test SignalR + Identity + EF wszystkie naraz)
- [ ] **Pełna ścieżka zakupowa (PayU sandbox)**:
  1. Rejestracja nowego użytkownika `test+seohost@example.com`
  2. Dodanie produktu do koszyka z `/oferta/<slug>`
  3. `/checkout` → przekierowanie do PayU sandbox
  4. Płatność testową kartą PayU sandbox (`4444 3333 2222 1111` + dowolne CVV/expiry)
  5. Powrót do `/zamowienie/<id>` ze statusem `Completed`
  6. W skrzynce odbiorczej (`test+seohost@example.com`) — mail z `https://nextstep.pl/download/{token}`
  7. Klik linka → pobranie pliku PDF; powtórny klik → 410 Gone (token zużyty) — **istotne dla bezpieczeństwa**
- [ ] **Weryfikacja w bazie**: `ssh deploy@<IP> 'sudo -u postgres psql -d documentshop -c "SELECT id, status, \"UserId\", \"PayUOrderId\" FROM \"Orders\" ORDER BY \"CreatedAt\" DESC LIMIT 3;"'` → status `Completed`, `PayUOrderId` nie null
- [ ] **Weryfikacja `FileAccessToken`**: `... -c "SELECT \"Token\", \"ExpiresAt\", \"UsedAt\" FROM \"FileAccessTokens\" ORDER BY \"CreatedAt\" DESC LIMIT 3;"` → token z części powyżej ma `UsedAt` ustawione
- [ ] **Logi po 24h**: po dobie produkcji `journalctl -u documentshop --since "24 hours ago" | grep -E "Error|Critical|Exception"` — albo pusto, albo tylko znane false-positive (np. anti-bot rate-limit) — szybko zdiagnozuj **każdy** wynik
- [ ] **Reset `current-feature.md`** po `/feature complete` (zgodnie z workflow)

## Compliance
CLAUDE.md §Deployment (Files stored in `/var/documentshop/files/` — backup obejmuje cały katalog) · CLAUDE.md §Configuration (sekrety z `env.conf`, nigdy w skryptach) · CLAUDE.md §Licensing constraint (`rclone` — MIT, Backblaze B2 — komercyjne dozwolone, UptimeRobot Free — komercyjne dozwolone)
