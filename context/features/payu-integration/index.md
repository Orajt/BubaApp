# Integracja z PayU (sandbox + production) z przełącznikiem providera

## Overview
Wdrażamy realną integrację z PayU REST API v2.1 jako drugą implementację `IPaymentService` (`PayUPaymentService`) obok istniejącej `MockPaymentService`. Wybór providera odbywa się w runtime przez flagę `Payments:Provider` w `appsettings`, dzięki czemu developer może lokalnie pracować na mocku, a środowisko produkcyjne używać PayU bez zmian w kodzie. Webhook `POST /api/payment/notify` otrzymuje weryfikację podpisu MD5 z nagłówka `OpenPayu-Signature`.

## Goals
- [ ] `Payments:Provider` w `appsettings` przełącza rejestrację `IPaymentService` między `Mock` a `PayU` — bez restartu wymaga restartu procesu, ale bez rekompilacji
- [ ] `MockPaymentService` pozostaje w repo i działa identycznie jak dziś po ustawieniu `Payments:Provider = "Mock"`
- [ ] `PayUPaymentService` poprawnie inicjuje płatność w sandboxie PayU: OAuth client_credentials → `POST /api/v2_1/orders` → zwraca `RedirectUri` ze stroną PayU
- [ ] Webhook `POST /api/payment/notify` weryfikuje podpis MD5 z nagłówka `OpenPayu-Signature` i odrzuca request z błędnym/brakującym podpisem (HTTP 200 + `{ok:false}` — PayU wymaga zawsze 200)
- [ ] Statusy PayU (`COMPLETED`, `CANCELED`, `REJECTED`, `WAITING_FOR_CONFIRMATION`, `PENDING`) są poprawnie mapowane na `PaymentNotificationStatus` (Completed/Cancelled lub ignorowane)
- [ ] Po pozytywnej autoryzacji kartą sandbox `4444 3333 2222 1111` status zamówienia w bazie zmienia się na `Completed`, generowane są `FileAccessToken` i kolejkowany jest e-mail z linkiem `/download/{token}` (istniejący flow z `OrderService.MarkCompletedAsync`)
- [ ] Testy xUnit pokrywają: mapowanie statusów PayU, weryfikację podpisu MD5 (znany input → znany hash + odporność na manipulację body), rejestrację Mock vs PayU w zależności od flagi

## Parts
- [01 — Konfiguracja i opcje](01_konfiguracja-i-opcje.md) — `PayUOptions`, `PaymentsOptions` (z enum providera), sekcje `appsettings.json` + `appsettings.local.json`
- [02 — Weryfikacja podpisu MD5](02_weryfikacja-podpisu.md) — `IPayUSignatureVerifier` + `PayUSignatureVerifier` (MD5 hex, parsowanie nagłówka)
- [03 — `PayUPaymentService`](03_serwis-payu.md) — OAuth, `POST /api/v2_1/orders`, mapowanie statusów, `HttpClient` z `AllowAutoRedirect = false`
- [04 — DI: przełącznik providera](04_di-przelacznik-providera.md) — modyfikacja `AddLogopediaPayments(IConfiguration)` — czyta `Payments:Provider` i rejestruje Mock albo PayU
- [05 — Webhook z weryfikacją podpisu](05_kontroler-webhook.md) — modyfikacja `PaymentController.Notify` — raw body + weryfikacja podpisu + deserializacja PayU DTO + istniejący flow `Mark*Async`
- [06 — Testy](06_testy.md) — xUnit dla `PayUSignatureVerifier`, `PayUPaymentService` (mock `HttpMessageHandler`), test rejestracji DI

## Notes
- **Dane dostępowe pobierane ręcznie z panelu PayU sandbox** — `pos_id` (= `client_id`), `client_secret`, drugi klucz MD5 (`SecondKey`). Rejestracja sandbox: https://registration-merch-prod.snd.payu.com/boarding/#/form?lang=en. Login do panelu: https://merch-prod.snd.payu.com/user/login.
- **Sekrety** trafiają WYŁĄCZNIE do `appsettings.local.json` (już w `.gitignore` od linii 485) lub do zmiennych środowiskowych w `systemd` na VPS. `appsettings.json` zawiera tylko klucze ze stringami pustymi jako szablon.
- **Webhook lokalnie** wymaga publicznego URL — sandbox PayU nie dosięgnie `localhost`. Przed testami E2E uruchom `ngrok http 5085`, wstaw URL do `PayU:NotifyUrl` w `appsettings.local.json` oraz do pola „URL powiadomień" w panelu PayU.
- **PayU oczekuje HTTP 200 nawet przy błędnym podpisie** — inaczej będzie ponawiał notyfikacje. Kontroler zawsze zwraca `Ok({ok:false})` zamiast 401/400 przy nieprawidłowym podpisie.
- **Brak migracji DB i brak zmian w domenie** — `Order.ExternalPaymentId` już istnieje, flow `MarkCompletedAsync`/`MarkCancelledAsync` z `OrderService` jest pokryty testami i nie wymaga zmian.
- **Brak nowych komponentów Blazor** — `Checkout.razor` już dziś wywołuje `IPaymentService.InitiateAsync` i robi `NavigateTo(redirectUri, forceLoad: true)`; podmiana implementacji jest niewidoczna dla UI.
- **Integracja z file delivery i e-mail jest gotowa** — `IFileDeliveryService.GenerateTokensForOrderAsync` i `IEmailService.QueueOrderCompletionAsync` są wołane z `OrderService.MarkCompletedAsync`.
- Karty testowe sandbox (CVV 123, expiry 12/29): `4444 3333 2222 1111` (autoryzacja pozytywna), `5000 1050 1812 6595` (autoryzacja negatywna).

## Acceptance
- [ ] All Goals met
- [ ] Follows coding-standards-quick.md
- [ ] Follows ui-instructions-quick.md
- [ ] xUnit tests pass
