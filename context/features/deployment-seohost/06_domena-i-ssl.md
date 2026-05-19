# Deployment SEOHOST.pl — Domena i SSL

## Objective
Skierować ruch HTTPS z domeny produkcyjnej na `documentshop.service` (`localhost:5000`) przez Nginx reverse proxy, wystawić certyfikat Let's Encrypt z auto-renew i włączyć HSTS. Po tym kroku domena publicznie zwraca działającą aplikację po HTTPS; SignalR/WebSocket Blazor Server'a działa przez Nginx upgrade headers.

## Files
- `deploy/seohost/nginx-documentshop.conf` — create — szablon vhostu (komitowany w repo jako referencja, finalna kopia w `/etc/nginx/sites-available/documentshop` na VPS)

## Checklist
- [ ] **Dodaj rekordy DNS w Cloudflare**: w panelu Cloudflare → wybrana domena → `DNS → Records`:
  - `A` `@` → `<IP_VPS>` — Proxy status: **DNS only (grey cloud)** dla pierwszej walidacji LE (proxy włączymy po pierwszym certyfikacie)
  - `A` `www` → `<IP_VPS>` — Proxy status: **DNS only**
  - TTL: Auto
  Poczekaj 5–15 min; zweryfikuj: `dig +short A nextstep.pl` → musi zwrócić `<IP_VPS>`
- [ ] **Vhost Nginx** w `/etc/nginx/sites-available/documentshop` (na VPS) — najpierw tylko HTTP (port 80) do walidacji LE:
  ```nginx
  server {
      listen 80;
      listen [::]:80;
      server_name nextstep.pl www.nextstep.pl;

      # ACME challenge dla certbot
      location /.well-known/acme-challenge/ {
          root /var/www/html;
      }

      location / {
          return 301 https://$host$request_uri;
      }
  }
  ```
  Aktywuj:
  ```bash
  sudo ln -s /etc/nginx/sites-available/documentshop /etc/nginx/sites-enabled/documentshop
  sudo rm -f /etc/nginx/sites-enabled/default
  sudo nginx -t && sudo systemctl reload nginx
  ```
- [ ] **Certbot — wystawienie LE**:
  ```bash
  sudo certbot --nginx -d nextstep.pl -d www.nextstep.pl \
    --non-interactive --agree-tos -m <admin_email> --redirect
  ```
  Certbot **sam dopisze** sekcję `listen 443 ssl` + ścieżki do certów w vhoście. Jeśli kończy się błędem `DNS problem: NXDOMAIN` → poczekaj dłużej na propagację DNS; jeśli `connection refused` → sprawdź UFW (`sudo ufw status` musi mieć 80/443 ALLOW)
- [ ] **Vhost finalny** — `/etc/nginx/sites-available/documentshop` po edycji ręcznej (dodaj WebSocket upgrade + headers; certbot domyślnie tego nie dopisuje):
  ```nginx
  server {
      listen 80;
      listen [::]:80;
      server_name nextstep.pl www.nextstep.pl;
      return 301 https://$host$request_uri;
  }

  server {
      listen 443 ssl http2;
      listen [::]:443 ssl http2;
      server_name nextstep.pl www.nextstep.pl;

      ssl_certificate     /etc/letsencrypt/live/nextstep.pl/fullchain.pem;
      ssl_certificate_key /etc/letsencrypt/live/nextstep.pl/privkey.pem;
      include             /etc/letsencrypt/options-ssl-nginx.conf;
      ssl_dhparam         /etc/letsencrypt/ssl-dhparams.pem;

      # HSTS (po 30 dniach stabilnego HTTPS → max-age=31536000; preload)
      add_header Strict-Transport-Security "max-age=2592000" always;
      add_header X-Frame-Options "SAMEORIGIN" always;
      add_header X-Content-Type-Options "nosniff" always;
      add_header Referrer-Policy "strict-origin-when-cross-origin" always;

      # Limit body — uploady obrazów / PDFów w /admin (CLAUDE.md: ImageUpload)
      client_max_body_size 25M;

      # Blazor Server SignalR — wymaga upgrade headers
      location / {
          proxy_pass         http://127.0.0.1:5000;
          proxy_http_version 1.1;
          proxy_set_header   Upgrade $http_upgrade;
          proxy_set_header   Connection keep-alive;
          proxy_set_header   Host $host;
          proxy_cache_bypass $http_upgrade;
          proxy_set_header   X-Real-IP $remote_addr;
          proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
          proxy_set_header   X-Forwarded-Proto $scheme;
          proxy_read_timeout 100s;
      }

      # /_blazor (SignalR hub) — długie połączenia WebSocket
      location /_blazor {
          proxy_pass         http://127.0.0.1:5000;
          proxy_http_version 1.1;
          proxy_set_header   Upgrade $http_upgrade;
          proxy_set_header   Connection "upgrade";
          proxy_set_header   Host $host;
          proxy_set_header   X-Real-IP $remote_addr;
          proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
          proxy_set_header   X-Forwarded-Proto $scheme;
          proxy_read_timeout 24h;
          proxy_send_timeout 24h;
      }

      # /download/{token} — duży transfer plików; wyłącz buffering
      location ~ ^/download/ {
          proxy_pass         http://127.0.0.1:5000;
          proxy_http_version 1.1;
          proxy_set_header   Host $host;
          proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
          proxy_set_header   X-Forwarded-Proto $scheme;
          proxy_buffering    off;
          proxy_request_buffering off;
      }
  }
  ```
  `sudo nginx -t && sudo systemctl reload nginx`
- [ ] **Skopiuj finalny vhost do repo** jako referencja: `scp deploy@<IP>:/etc/nginx/sites-available/documentshop deploy/seohost/nginx-documentshop.conf` — następnie commituj (bez sekretów — tylko nazwa domeny, którą można zaparametryzować placeholderem `__DOMAIN__` jeśli wstrzykiwana w skrypcie)
- [ ] **Włącz Cloudflare proxy (orange cloud)** dla `@` i `www` — Cloudflare proxy + Let's Encrypt origin cert wymagałby zmiany; przy LE dla origin: w Cloudflare zmień **SSL/TLS mode** na **Full (strict)** (Settings → SSL/TLS → Overview). NIE używaj "Flexible" — łamie HTTPS end-to-end. Po włączeniu proxy: `dig +short A nextstep.pl` zwróci IP Cloudflare zamiast naszego — to prawidłowe
- [ ] **Auto-renew certbot**: zweryfikuj timer: `systemctl list-timers | grep certbot` → musi być `certbot.timer` z `Next: <data>`. Symuluj odnowienie: `sudo certbot renew --dry-run` → "Congratulations, all simulated renewals succeeded"
- [ ] **Smoke HTTPS**: z lokalnej maszyny:
  ```bash
  curl -sI https://nextstep.pl/                                                     # 200 + server: cloudflare (jeśli proxy on) lub nginx
  curl -sI https://nextstep.pl/_blazor/negotiate                                    # 200/204 + upgrade headers
  curl -s  https://nextstep.pl/ | grep -oE '<title>[^<]+</title>'                   # strona Home
  ```
  Wszystkie 3 muszą zwrócić oczekiwany wynik. Jeśli `/_blazor` 502 — wróć do vhostu i sprawdź `Upgrade`/`Connection`
- [ ] **Test logowania z przeglądarki** (Chrome/Firefox, nie Playwright — ta walka będzie w smoke-test części 07): zaloguj się jako admin (`admin@documentshop.local` / `Admin1234!` jeśli seed produkcyjny dał takie dane, albo nowo wygenerowane konto z `AdminSeed__*`); wejdź na `/admin` — musi działać interakcja (kliknięcia, formularze) = SignalR działa przez Nginx + Cloudflare

## Compliance
CLAUDE.md §Deployment (Nginx reverse proxy + Let's Encrypt) · CLAUDE.md §Blazor rendering modes (InteractiveServer wymaga WebSocket — vhost ma upgrade headers) · CLAUDE.md §Licensing constraint (Nginx — BSD-2, certbot — Apache 2.0, Cloudflare Free — komercyjne dozwolone)
