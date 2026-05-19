# Deployment SEOHOST.pl — Weryfikacja konfiguracji aplikacji

## Objective
Potwierdzić, że zmiany w kodzie aplikacji wymagane do działania za reverse proxy (auto-migracja EF, `UseForwardedHeaders`, `appsettings.Production.json`) są **już** w repo z [hetzner-deployment](../hetzner-deployment/index.md). SEOHOST.pl jest tylko innym targetem deploymentu — kod jest identyczny. Jeśli któryś element brakuje (np. hetzner-deployment nie zostało jeszcze zaaplikowane), trzeba go dodać teraz; jeśli wszystko jest — przygotowujemy plik `/etc/documentshop/env.conf` z konkretnymi wartościami dla SEOHOST.

## Files
- `Logopedia.Web/Program.cs` — verify — `db.Database.MigrateAsync()` w scope-startup + `app.UseForwardedHeaders()` przed `UseAuthentication`
- `Logopedia.Web/appsettings.Production.json` — verify — istnieje, defaulty są bezpieczne, sekrety puste (uzupełnia env)
- `Logopedia.Web/.gitignore` — verify — `appsettings.local.json` ignored, `appsettings.Production.json` **nie**
- `/etc/documentshop/env.conf` (na VPS, nie w repo) — create — wszystkie env vary dla `documentshop.service`

## Checklist
- [ ] **Audyt `Logopedia.Web/Program.cs`** — uruchom lokalnie:
  ```bash
  grep -n "MigrateAsync\|UseForwardedHeaders\|ForwardedHeadersOptions" Logopedia.Web/Program.cs
  ```
  Oczekiwany wynik: minimum 3 dopasowania — `Configure<ForwardedHeadersOptions>`, `MigrateAsync` w scope startup, `app.UseForwardedHeaders()` jako pierwszy middleware po `builder.Build()`. Jeśli wynik pusty → wykonaj zadania z [hetzner-deployment/04_konfiguracja-aplikacji.md](../hetzner-deployment/04_konfiguracja-aplikacji.md) **najpierw**, potem wróć do tego specu
- [ ] **Audyt `Logopedia.Web/appsettings.Production.json`**:
  ```bash
  test -f Logopedia.Web/appsettings.Production.json && jq '. | keys' Logopedia.Web/appsettings.Production.json
  ```
  Oczekiwane klucze: `Logging`, `ConnectionStrings`, `PayU`, `Email`, `FileStorage`, `AllowedHosts`. Wartości sekretów (`ConnectionStrings.DefaultConnection`, `PayU.ClientSecret`, `Email.Password`) muszą być **puste stringi** — wartości realne podaje env. Jeśli pliku brak → dodaj według wzorca z `hetzner-deployment/04_konfiguracja-aplikacji.md`
- [ ] **Audyt `.gitignore`**:
  ```bash
  grep -E "appsettings\.(local|Production)\.json" Logopedia.Web/.gitignore .gitignore 2>/dev/null
  ```
  Oczekiwane: `appsettings.local.json` w `.gitignore`; `appsettings.Production.json` **NIE** w `.gitignore` (commitujemy bo bez sekretów). Jeśli `Production` jest w gitignore → usuń wpis
- [ ] **Build w trybie Release lokalnie**: `dotnet build Logopedia.sln -c Release` — musi się skompilować z `Ostrzeżenia: 0` (zgodnie z `coding-standards.md §Build hygiene`). Jeśli warningi — napraw przed pójściem dalej
- [ ] **Przygotowanie `/etc/documentshop/env.conf` na VPS** (SSH'em jako `deploy@<IP>`, plik z `chmod 640 root:deploy`). Wartości pobierz z password managera z części 01. Format (każda linia `KEY=VALUE`, **bez** `export`, bez spacji wokół `=`, bez cudzysłowów):
  ```
  ASPNETCORE_ENVIRONMENT=Production
  ASPNETCORE_URLS=http://localhost:5000
  ConnectionStrings__DefaultConnection=Host=localhost;Database=documentshop;Username=documentshop_app;Password=<HASLO_APP>
  PayU__ClientId=<sandbox_pos_id>
  PayU__ClientSecret=<sandbox_secret>
  PayU__MerchantPosId=<sandbox_merchant_pos>
  PayU__SecondKey=<sandbox_second_key>
  PayU__BaseUrl=https://secure.snd.payu.com
  Email__SmtpHost=smtp.gmail.com
  Email__SmtpPort=587
  Email__Username=<gmail_address>
  Email__Password=<16_znakowy_app_password>
  FileStorage__BasePath=/var/documentshop/files
  AdminSeed__Email=<admin_email>
  AdminSeed__Password=<admin_password>
  ```
  Komendy na VPS:
  ```bash
  sudo nano /etc/documentshop/env.conf      # wklej zawartość
  sudo chown root:deploy /etc/documentshop/env.conf
  sudo chmod 640 /etc/documentshop/env.conf
  ```
- [ ] **Weryfikacja env-loadingu**: na VPS spróbuj wczytać plik bezpiecznie i sprawdzić, że wartości są poprawne:
  ```bash
  set -a; source /etc/documentshop/env.conf; set +a
  echo "DB host: $(echo $ConnectionStrings__DefaultConnection | grep -oP 'Host=\K[^;]+')"
  echo "PayU env: $PayU__BaseUrl"
  unset $(grep -oE '^[A-Za-z_]+' /etc/documentshop/env.conf)
  ```
  Oczekiwane: `DB host: localhost`, `PayU env: https://secure.snd.payu.com`
- [ ] **Notatka o tymczasowości PayU sandbox**: w `/etc/documentshop/env.conf` na górze dodaj komentarz dokumentujący, że `PayU__BaseUrl` aktualnie sandbox; po podpisaniu umowy produkcyjnej zmiana → `https://secure.payu.com` + nowy zestaw `ClientId/ClientSecret/MerchantPosId/SecondKey`

## Compliance
Coding standards §Configuration (sekrety wyłącznie w env, nigdy w repo) · Coding standards §Logging (Program.cs używa `ILogger<Program>`) · Coding standards §Build hygiene (`Ostrzeżenia: 0` w `dotnet build`) · CLAUDE.md §Configuration (struktura appsettings zachowana)
