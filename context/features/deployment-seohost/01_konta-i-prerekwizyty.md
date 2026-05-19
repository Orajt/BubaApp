# Deployment SEOHOST.pl — Konta i prerekwizyty

## Objective
Założyć konta i potwierdzić warunki techniczne, zanim ruszy zamówienie VPS — w SEOHOST.pl część rzeczy (port SMTP, brak limitu długich połączeń, dostęp do repo Microsoftu) trzeba potwierdzić mailowo z supportem, bo nie są opisane w publicznej ofercie. Bez tego ryzykujemy zamówienie planu, na którym aplikacja nie zadziała.

## Files
*(brak zmian w repo — krok zewnętrzny; sekrety idą do password managera, **nie** do plików projektu)*

## Checklist
- [ ] **SEOHOST.pl — pre-flight z supportem (PRZED zamówieniem)**: wyślij maila na `sprzedaz@seohost.pl` (lub `pomoc@seohost.pl`) z 3 pytaniami:
  1. Czy na planie VPS **2C_4G_50GB** outbound port **587 (SMTP submission)** jest otwarty bez throttlingu (planowane wysyłanie 200–500 maili transakcyjnych/dzień przez Gmail SMTP relay)?
  2. Czy są limity na długie połączenia HTTP/WebSocket po stronie sieci/anty-DDoS (Blazor Server używa stałego SignalR per user, połączenie potrafi żyć godzinami)?
  3. Czy z VPS jest dostęp do `packages.microsoft.com` (instalacja .NET 10 runtime z oficjalnego repo Microsoft) — bez filtra na poziomie sieci dostawcy?
  Zapisz odpowiedź — jeśli #1 = NIE, trzeba dodać do scope'a feature `migrate-smtp-to-https-api` (Mailgun/Brevo/Resend) **przed** częścią 05.
- [ ] **SEOHOST.pl konto**: na `https://seohost.pl/` zarejestruj konto firmowe (NIP — faktura VAT 23%); doładuj saldo lub podepnij kartę; w panelu klienta dodaj publiczny klucz SSH `~/.ssh/id_ed25519.pub` (jeśli brak: `ssh-keygen -t ed25519 -C "Logopedia-seohost"`); zapisz login + 2FA recovery codes w password managerze
- [ ] **Domena `.pl`**: dwa warianty —
  - **Wariant A (taniej, jedno konto):** zarejestruj domenę bezpośrednio w SEOHOST.pl (`https://seohost.pl/domeny`) — `.pl` ~50–80 PLN/rok; **NIE** konfiguruj jeszcze DNS w panelu SEOHOST — przeniesiemy na Cloudflare w części 06
  - **Wariant B (rejestrar niezależny od hostingu):** OVH.pl jak w hetzner-deployment — zapisz w password managerze decyzję, którą wybrałeś
- [ ] **Cloudflare**: na `https://dash.cloudflare.com/sign-up` załóż konto Free; `Add a Site → Free Plan`, podaj zakupioną domenę; Cloudflare wygeneruje 2 nameservery — **zapisz oba**; w panelu rejestrara (SEOHOST lub OVH) zmień nameservery domeny na otrzymane od Cloudflare; **NIE** dodawaj jeszcze rekordów A — to w części 06 po przydzieleniu IP VPS
- [ ] **Gmail App Password** (skopiowane z hetzner-deployment — jeśli już zrobione i działa, pomiń): na koncie Gmail wysyłającym maile wejdź `https://myaccount.google.com/security`, włącz **2-Step Verification**, następnie `Security → 2-Step Verification → App passwords`, wygeneruj App Password dla "Mail" — zapisz 16 znaków jako `Email__Password`
- [ ] **PayU sandbox** (jeśli nie istnieje z hetzner-deployment): `https://developers.payu.com/pl/sandbox.html` → konto → punkt płatności; zapisz w password managerze: `ClientId`, `ClientSecret`, `MerchantPosId`, `SecondKey` (zostaną wstrzyknięte przez env vars w części 04)
- [ ] **PayU produkcja**: jeśli jeszcze nie złożony wniosek na `https://www.payu.pl/dla-biznesu` — wymaga NIP/REGON, numer konta, regulamin sklepu (`/regulamin`), polityka prywatności (`/polityka-prywatnosci`); ~3–5 dni roboczych; produkcja używa `https://secure.payu.com` zamiast sandboxowego URL
- [ ] **Backblaze B2 (offsite backup)**: `https://www.backblaze.com/cloud-storage` → konto → Application Key z uprawnieniem `Read and Write` do bucketu `nextstep-seohost-backups`; zapisz `keyID`, `applicationKey`, `endpoint` (z postaci `s3.<region>.backblazeb2.com`) — użyje ich `rclone` w części 07
- [ ] **UptimeRobot Free** (lub Uptime Kuma na osobnym hoście): `https://uptimerobot.com/signUp` Free Plan — pingowanie co 5 min na 50 monitorów; jeszcze nie dodawaj monitorów (URL nie istnieje), zapisz tylko login
- [ ] **Generacja silnych haseł**: dwa hasła min. 32 znaki — `openssl rand -base64 32` — jedno do PostgreSQL `documentshop_app` (do `ConnectionStrings__DefaultConnection`), drugie do `postgres` superuser; zapisz w password managerze w folderze `Logopedia — SEOHOST production`
- [ ] **Sprawdź licencje wszystkich dodatkowych usług**: SEOHOST.pl (komercyjne, OK), Cloudflare Free (komercyjne dozwolone), UptimeRobot Free (komercyjne dozwolone), Backblaze B2 (komercyjne), Let's Encrypt (komercyjne) — zgodnie z `CLAUDE.md §Licensing constraint` wszystko free-for-commercial — OK

## Compliance
Coding standards §Configuration (sekrety wyłącznie w password managerze i env vars, nigdy w repo) · CLAUDE.md §Configuration (appsettings) · CLAUDE.md §Licensing constraint (wszystkie usługi free dla komercyjnego użytku — zweryfikowane)
