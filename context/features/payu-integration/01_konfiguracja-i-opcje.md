# Integracja z PayU — Konfiguracja i opcje

## Objective
Wprowadzić strongly-typed opcje `PayUOptions` (dane dostępowe + URL-e) i `PaymentsOptions` (flaga providera) oraz odpowiednie sekcje w `appsettings.json`. Ten krok wykonujemy pierwszy, bo wszystkie kolejne (signature verifier, payment service, DI switch, webhook) konsumują te opcje przez `IOptions<...>`.

## Files
- `Logopedia.Infrastructure/Services/Payments/PayUOptions.cs` — create — POCO dla sekcji `PayU` (`BaseUrl`, `ClientId`, `ClientSecret`, `MerchantPosId`, `SecondKey`, `NotifyUrl`, `ContinueUrl`)
- `Logopedia.Infrastructure/Services/Payments/PaymentsOptions.cs` — create — POCO dla sekcji `Payments` z polem `Provider` (string `Mock` | `PayU`)
- `Logopedia.Web/appsettings.json` — modify — dodać sekcje `"Payments": { "Provider": "Mock" }` i `"PayU": { ... }` z pustymi wartościami jako szablon
- `Logopedia.Web/appsettings.local.json` — modify — wstawić realne sekrety z panelu PayU sandbox (plik nie jest w gicie)

## Checklist
- [ ] Utwórz `PayUOptions.cs` w namespace `Logopedia.Infrastructure.Services.Payments` z polami: `BaseUrl` (string, default `"https://secure.snd.payu.com"`), `ClientId`, `ClientSecret`, `MerchantPosId`, `SecondKey`, `NotifyUrl`, `ContinueUrl` (wszystkie `string = ""`)
- [ ] Utwórz `PaymentsOptions.cs` w tym samym namespace z polem `Provider` (string, default `"Mock"`) — bez enum-a, żeby konfiguracja JSON pozostała czytelna; walidacja wartości („Mock"/„PayU") odbywa się przy rejestracji DI w part 04
- [ ] W `appsettings.json` dodaj sekcję `"Payments": { "Provider": "Mock" }` na poziomie root (analogicznie do `"Email"`, `"FileStorage"`)
- [ ] W `appsettings.json` dodaj sekcję `"PayU"` z **pustymi** stringami dla `ClientId`/`ClientSecret`/`MerchantPosId`/`SecondKey` (jako szablon), `BaseUrl: "https://secure.snd.payu.com"`, `NotifyUrl: ""`, `ContinueUrl: "http://localhost:5085/zamowienie"`
- [ ] W `appsettings.local.json` (git-ignored) wstaw rzeczywiste sekrety pobrane z panelu sandbox PayU (POS tab) — `ClientId` = `pos_id`, `ClientSecret`, `SecondKey` = drugi klucz MD5, `MerchantPosId` = `pos_id`
- [ ] Nie rejestruj jeszcze opcji w `AddLogopediaPayments` — rejestracja `services.Configure<PayUOptions>(...)` i `services.Configure<PaymentsOptions>(...)` przyjdzie w part 04
- [ ] Brak nowych zależności NuGet — `Microsoft.Extensions.Options` jest tranzytywnie obecne przez `Microsoft.AspNetCore.App` framework reference

## Compliance
Coding standards §Decision table (`Sekcja appsettings` → POCO w `Logopedia.Infrastructure`, JSON tylko w `Logopedia.Web`) · §Namespace mapping (`Services/Payments/*` → `Logopedia.Infrastructure.Services.Payments`)
