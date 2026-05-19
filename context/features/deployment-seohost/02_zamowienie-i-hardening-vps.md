# Deployment SEOHOST.pl — Zamówienie i hardening VPS

## Objective
Zamówić plan VPS **2C_4G_50GB** z Ubuntu 24.04 LTS, zabezpieczyć system (SSH key-only, root lock, UFW, fail2ban, swap, timezone) i włączyć codzienny snapshot dostawcy — żeby na kolejnych krokach pracować na utwardzonym hoście, a nie na świeżo postawionym VPS z domyślnymi ustawieniami.

## Files
*(brak zmian w repo — całość po stronie infrastruktury; konfiguracje SSH/UFW/fail2ban dokumentujemy w `deploy/seohost/README.md` w części 05)*

## Checklist
- [ ] **Zamówienie VPS** w panelu SEOHOST.pl → `VPS` → wybierz plan **2C_4G_50GB** (80 PLN net/mies., faktura VAT); system operacyjny: **Ubuntu 24.04 LTS** (jeśli niedostępny w kreatorze — zaznacz Ubuntu 22.04 LTS i zaplanuj upgrade do 24.04 w pierwszym `apt full-upgrade`); lokalizacja: PL DC; włącz codzienny snapshot dostawcy (jeśli opcja platna — zaakceptuj koszt, ~10–15 PLN/mies.); poczekaj na maila z IP + hasłem roota
- [ ] **Pierwsze logowanie po haśle** (tymczasowe, **tylko** żeby ustawić SSH key): `ssh root@<IP>` z hasłem z maila; zaraz po wejściu utwórz konto `deploy`:
  ```bash
  adduser --gecos "" deploy
  usermod -aG sudo deploy
  mkdir -p /home/deploy/.ssh && chmod 700 /home/deploy/.ssh
  ```
  Z lokalnej maszyny: `ssh-copy-id deploy@<IP>` (lub ręcznie wklej `~/.ssh/id_ed25519.pub` do `/home/deploy/.ssh/authorized_keys`, `chmod 600 authorized_keys`, `chown -R deploy:deploy /home/deploy/.ssh`)
- [ ] **Weryfikacja SSH key-login**: z lokalnej maszyny `ssh deploy@<IP>` — musi zalogować **bez pytania o hasło**; `sudo whoami` → `root` (sprawdzenie sudo); jeśli zadziałało — zostań w sesji i lecimy z hardeningiem
- [ ] **Wyłączenie root SSH i password auth**: edytuj `/etc/ssh/sshd_config` (`sudo nano /etc/ssh/sshd_config`):
  ```
  PermitRootLogin no
  PasswordAuthentication no
  PubkeyAuthentication yes
  ChallengeResponseAuthentication no
  UsePAM no
  ```
  Sprawdź czy nie ma override w `/etc/ssh/sshd_config.d/*.conf` (cloud-init często tam pisze): `sudo grep -r "PasswordAuthentication\|PermitRootLogin" /etc/ssh/`; `sudo systemctl restart ssh`; **w nowym terminalu** (nie zamykając obecnej sesji!) zweryfikuj: `ssh root@<IP>` → "Permission denied (publickey)" — OK
- [ ] **UFW (firewall)**:
  ```bash
  sudo apt update && sudo apt install -y ufw
  sudo ufw default deny incoming
  sudo ufw default allow outgoing
  sudo ufw allow 22/tcp     # SSH
  sudo ufw allow 80/tcp     # HTTP (certbot + redirect → HTTPS)
  sudo ufw allow 443/tcp    # HTTPS
  sudo ufw enable
  sudo ufw status verbose
  ```
- [ ] **fail2ban (ochrona SSH)**:
  ```bash
  sudo apt install -y fail2ban
  sudo tee /etc/fail2ban/jail.local <<'EOF'
  [sshd]
  enabled  = true
  port     = ssh
  maxretry = 5
  findtime = 10m
  bantime  = 1h
  EOF
  sudo systemctl enable --now fail2ban
  sudo fail2ban-client status sshd
  ```
- [ ] **Swap 2 GB** (PostgreSQL + .NET na 4 GB RAM lubi mieć buforek):
  ```bash
  sudo fallocate -l 2G /swapfile
  sudo chmod 600 /swapfile
  sudo mkswap /swapfile
  sudo swapon /swapfile
  echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab
  sudo sysctl vm.swappiness=10
  echo 'vm.swappiness=10' | sudo tee -a /etc/sysctl.conf
  ```
- [ ] **Timezone + lokal**:
  ```bash
  sudo timedatectl set-timezone Europe/Warsaw
  timedatectl                                    # zweryfikuj
  sudo apt install -y locales
  sudo locale-gen pl_PL.UTF-8 en_US.UTF-8
  sudo update-locale LANG=en_US.UTF-8 LC_TIME=pl_PL.UTF-8
  ```
- [ ] **Aktualizacja systemu + auto-security-updates**:
  ```bash
  sudo apt update && sudo apt full-upgrade -y
  sudo apt install -y unattended-upgrades
  sudo dpkg-reconfigure --priority=low unattended-upgrades   # potwierdź "Yes"
  ```
  W `/etc/apt/apt.conf.d/50unattended-upgrades` upewnij się, że `Unattended-Upgrade::Automatic-Reboot "false";` (nie chcemy nocnego reboota bez kontroli)
- [ ] **Sprawdzenie panelu SEOHOST.pl**: w autorskim panelu VPS dostawcy zweryfikuj, że codzienny snapshot jest **enabled** i widać harmonogram (np. 03:00); zrób pierwszy ręczny snapshot **przed** kolejną częścią — żeby mieć punkt powrotu, jeśli setup PostgreSQL się sypnie
- [ ] **Reboot test**: `sudo reboot`; poczekaj 60s; `ssh deploy@<IP>` — musi zadziałać bez interwencji (świadectwo, że SSH key, UFW, fail2ban wstają z systemem)

## Compliance
CLAUDE.md §Deployment (VPS) (utwardzenie hosta przed instalacją aplikacji) · CLAUDE.md §Licensing constraint (UFW, fail2ban, unattended-upgrades — wszystko Open Source z licencjami komercyjnie zgodnymi)
