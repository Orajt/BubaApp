# Deployment SEOHOST.pl — Production Go-Live (PL data center)

## Overview
Wdrożenie aplikacji Logopedia (`Logopedia.Web`) na polskim VPS w SEOHOST.pl (KVM, x86_64, plan **2C_4G_50GB** za 80 PLN net/mies. — Tier 3 DC w Polsce) wraz z self-hostowanym PostgreSQL 17, Nginx + Let's Encrypt, manualnym pipelinem deploy oraz monitoringiem zewnętrznym. Spec to alternatywa dla [hetzner-deployment](../hetzner-deployment/index.md) — wybierana, gdy priorytetem jest polska lokalizacja (latencja PL ≈ 5–15 ms, RODO bez transferu poza PL, faktura PL VAT, polskie wsparcie, anty-DDoS w cenie). Część zmian w kodzie (auto-migracja EF, ForwardedHeaders, `appsettings.Production.json`) jest współdzielona z hetzner-deployment — w tym specu **tylko weryfikujemy**, że są zastosowane.

## Goals
- [ ] Konta i sekrety: SEOHOST.pl (z aktywnym VPS), Cloudflare, OVH (lub w SEOHOST) domena `.pl`, Gmail App Password, PayU sandbox + produkcja — wszystko w password managerze
- [ ] **Pre-flight z supportem SEOHOST.pl** potwierdza: port 587 SMTP otwarty bez throttlingu, brak limitu długich połączeń HTTP/WebSocket (SignalR), brak filtrowania repo `packages.microsoft.com` (instalacja .NET 10)
- [ ] VPS **2C_4G_50GB** zamówiony, Ubuntu 24.04 LTS, dostęp tylko po SSH key, root zablokowany, UFW (22, 80, 443) + fail2ban, swap 2 GB, strefa czasowa `Europe/Warsaw`, codzienny backup techniczny dostawcy włączony
- [ ] PostgreSQL 17 + ASP.NET Core 10 runtime + Nginx zainstalowane; baza `documentshop` z dedykowanym użytkownikiem `documentshop_app`; katalogi `/var/documentshop/{app,files,backup}/` poza web rootem
- [ ] Weryfikacja: `Program.cs` ma auto-migrate + ForwardedHeaders, `appsettings.Production.json` istnieje, wszystkie sekrety podawane przez env vary w systemd unicie (`/etc/documentshop/env.conf`)
- [ ] Skrypt `deploy/deploy-seohost.sh` (lokalny `dotnet publish -c Release -r linux-x64` → `rsync` → `ssh systemctl restart documentshop`) działa idempotentnie
- [ ] Domena wskazuje na SEOHOST.pl IP (DNS w Cloudflare jako proxy lub bezpośrednio na rekordy A); certbot wystawił LE; HTTPS wymuszony; Cloudflare w trybie Full (strict) jeśli używany
- [ ] Strategia backupów: `pg_dump` cron 24h + sync na Backblaze B2 (`rclone`) z rotacją 14 dni; tarball plików `/var/documentshop/files/` co 24h offsite
- [ ] Monitoring zewnętrzny (UptimeRobot Free lub Uptime Kuma na osobnej maszynie) pinguje `/` i `/oferta` co 5 min; smoke-test checklist przeszedł 100% (login admina, lista produktów, zakup PayU sandbox, mail z linkiem, pobranie pliku przez `/download/{token}`)

## Parts
- [01 — Konta i prerekwizyty](01_konta-i-prerekwizyty.md) — założenie konta SEOHOST.pl, potwierdzenie warunków technicznych w supporcie, domena `.pl`, Cloudflare, Gmail App Password, PayU sandbox + produkcja
- [02 — Zamówienie i hardening VPS](02_zamowienie-i-hardening-vps.md) — zamówienie planu **2C_4G_50GB**, reinstalacja Ubuntu 24.04 LTS, user `deploy`, SSH key only, root lock, UFW, fail2ban, swap, timezone, codzienny snapshot dostawcy
- [03 — Setup systemowy](03_setup-systemowy.md) — instalacja PostgreSQL 17, ASP.NET Core 10 runtime, Nginx, certbot; utworzenie bazy `documentshop` + użytkownika; katalogi `/var/documentshop/{app,files,backup}/`
- [04 — Weryfikacja konfiguracji aplikacji](04_weryfikacja-konfiguracji-aplikacji.md) — sprawdzenie, że `Program.cs` ma migracje + ForwardedHeaders (już dodane w hetzner-deployment), `appsettings.Production.json` istnieje, env vars `/etc/documentshop/env.conf` przygotowane z SEOHOST-specific values
- [05 — Build i deploy](05_build-i-deploy.md) — skrypt `deploy/deploy-seohost.sh`, systemd unit `documentshop.service`, weryfikacja przez `journalctl`, idempotentność (drugie uruchomienie skryptu = restart)
- [06 — Domena i SSL](06_domena-i-ssl.md) — DNS w Cloudflare (lub w SEOHOST DNS), Nginx vhost z `proxy_pass http://localhost:5000` + WebSocket upgrade headers, certbot Let's Encrypt, HSTS, wymuszenie HTTPS
- [07 — Backupy i monitoring](07_backupy-i-monitoring.md) — pg_dump cron + offsite na Backblaze B2 przez `rclone`, tarball `/var/documentshop/files/`, UptimeRobot na `/` + `/oferta`, pełny smoke-test produkcyjny (zakup w PayU sandbox)

## Notes

### Założenia infrastrukturalne
- **VPS**: SEOHOST.pl **2C_4G_50GB** (x86_64, 2 vCPU, 4 GB RAM, 50 GB NVMe), Ubuntu 24.04 LTS, polski Tier 3 DC — ~5–15 ms latencji do PL
- **Baza**: PostgreSQL 17 self-hosted na tym samym VPS przez UNIX socket (latencja ≈ 0 ms)
- **Pliki**: lokalny FS w `/var/documentshop/files/` poza web rootem (zgodnie z CLAUDE.md), serwowane wyłącznie przez `DownloadController` z tokenem
- **Email**: Gmail SMTP + App Password (potwierdzić port 587 z SEOHOST.pl support — niektórzy polscy dostawcy filtrują outbound SMTP)
- **Płatności**: PayU REST v2.1 — sandbox (`secure.snd.payu.com`) na start, produkcja (`secure.payu.com`) po podpisaniu umowy
- **Domena**: rejestracja w SEOHOST.pl (`.pl` często w pakiecie z VPS) lub OVH; DNS przeniesiony na Cloudflare (Free CDN + DDoS w cenie)

### Kosztorys miesięczny (PLN, brutto)

| Pozycja | Kwota (brutto) |
|---------|---------------:|
| SEOHOST.pl VPS 2C_4G_50GB (80 PLN netto × 1,23) | ~98 |
| Backblaze B2 offsite backups (~5 GB pierwszy rok ≈ 0,03 USD/mies.) | ~0,15 |
| **Razem mies.** | **~98** |

Plus jednorazowo/rocznie:
- Domena `.pl`: ~50 PLN/rok (lub w pakiecie z SEOHOST)
- Certyfikat SSL: 0 PLN (Let's Encrypt)
- UptimeRobot Free / Uptime Kuma: 0 PLN
- Cloudflare DNS + Free CDN: 0 PLN

**Porównanie z hetzner-deployment**: SEOHOST jest ~4× droższy (98 PLN vs ~31 PLN dla CX22 wariant A). Premium za PL lokalizację, x86 (zamiast ARM), faktura PL, anty-DDoS w cenie.

### Decyzje techniczne
- **Architektura**: x86 (KVM) — uniwersalna kompatybilność, brak ryzyka z native dependencies (vs ARM w Hetzner CAX11)
- **Deployment**: manualny `deploy/deploy-seohost.sh` (rsync + SSH) — identyczny mechanizm jak hetzner-deployment, tylko inny host docelowy
- **Migracje EF Core**: automatyczne na starcie (zachowane z hetzner-deployment)
- **Monitoring**: zewnętrzny ping (UptimeRobot Free / Uptime Kuma na Oracle Cloud Free Tier) — żeby nie zależeć od tego samego VPS
- **Współdzielenie kodu**: `Program.cs`, `appsettings.Production.json`, `deploy/`, systemd unit — większość pochodzi z hetzner-deployment, dla SEOHOST powstaje **drugi wariant skryptu deploy** (`deploy-seohost.sh`) i osobny env file

### Punkty integracyjne wymagające uwagi
- **SMTP outbound port 587** — MUSI być potwierdzony z SEOHOST.pl supportem **przed zamówieniem VPS**; jeśli filtrowany, zamiana `SmtpEmailSender` na HTTPS-API provider (Mailgun/Brevo/Resend) — wymaga nowego adaptera w `Logopedia.Infrastructure/Services/Email/`
- **PayU webhook** (`POST /api/payu/notify`) — musi być publicznie dostępny przez HTTPS i odpowiadać 200; sprawdzić, czy SEOHOST anty-DDoS nie blokuje IP PayU (przed produkcją: whitelistowanie IP serwerów PayU w UFW/anty-DDoS)
- **DownloadController** (`GET /download/{token}`) — pliki poza wwwroot, dostarczane przez controller; Nginx vhost nie może mieć `try_files` na ścieżkę `/download/`
- **Forwarded headers** — Blazor + Identity wymagają znajomości oryginalnego scheme (HTTPS) zza Nginx; `UseForwardedHeaders` musi być przed `UseAuthentication` (już skonfigurowane w hetzner-deployment — tylko weryfikacja)
- **SignalR / WebSocket** — Blazor Server wymaga `Upgrade`/`Connection` headers w Nginx; potwierdzić z SEOHOST że nie ma timeoutu na długie połączenia HTTP po stronie firewalla/anty-DDoS

### Czego TEN spec NIE obejmuje
- Migracji danych z Hetzner do SEOHOST.pl — jeśli prod już działa na Hetzner, potrzebny osobny spec `migrate-hetzner-to-seohost` (pg_dump → restore + sync `/var/documentshop/files/` + DNS cutover + monitoring obu na czas pivotu)
- Zmian w kodzie aplikacji — kod jest identyczny jak dla Hetzner; SEOHOST jest tylko innym targetem deploymentu
- Zarządzanej bazy PostgreSQL — SEOHOST nie oferuje managed DB; PG self-hosted na tym samym VPS

## Acceptance
- [ ] All Goals met
- [ ] Follows coding-standards-quick.md (zmiany w kodzie n/d — większość pracy to ops; ewentualny nowy adapter SMTP, jeśli port 587 zablokowany, zgodny ze standardem `IEmailService`)
- [ ] Follows ui-instructions-quick.md (n/d — brak zmian UI)
- [ ] xUnit tests pass (jeśli powstanie nowy email-adapter → wymagany test w `Logopedia.Tests/Services/Email/`)
- [ ] Smoke-test produkcyjny na SEOHOST.pl zaliczony 100% (część 07)
