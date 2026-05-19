# Integracja z PayU — Testy

## Objective
Pokryć xUnit testami trzy kluczowe obszary: (1) `PayUSignatureVerifier` — odporność weryfikacji MD5 na manipulacje body i błędne nagłówki, (2) `PayUPaymentService` — mapowanie statusów + zachowanie wobec błędów HTTP/JSON (przez mock `HttpMessageHandler`), (3) rejestrację DI — że flaga `Payments:Provider` faktycznie przełącza zarejestrowaną implementację `IPaymentService`. Testy są ostatnią częścią — wszystkie pliki produkcyjne istnieją.

## Files
- `Logopedia.Tests/Services/Payments/PayUSignatureVerifierTests.cs` — create — testy weryfikacji podpisu MD5
- `Logopedia.Tests/Services/Payments/PayUPaymentServiceTests.cs` — create — testy mapowania statusów i odpowiedzi PayU (z mock `HttpMessageHandler`)
- `Logopedia.Tests/Services/Payments/AddLogopediaPaymentsTests.cs` — create — testy że `Payments:Provider` poprawnie przełącza rejestrowaną implementację

## Checklist
- [ ] `PayUSignatureVerifierTests`:
  - [ ] `Verify_ReturnsTrue_ForValidMd5Signature` — input `rawBody = "{\"test\":1}"`, `SecondKey = "secret"`, oczekiwany hash policzony osobno (np. przez `md5sum` w bashu) — wstaw stałą wartość w teście
  - [ ] `Verify_ReturnsFalse_WhenBodyTampered` — ten sam podpis + zmodyfikowany body → `false`
  - [ ] `Verify_ReturnsFalse_WhenAlgorithmNotMd5` — nagłówek z `algorithm=SHA256` → `false`
  - [ ] `Verify_ReturnsFalse_WhenHeaderMissing` — `openPayuSignatureHeader = null` → `false`
  - [ ] `Verify_ReturnsFalse_WhenSecondKeyEmpty` — `PayUOptions.SecondKey = ""` → `false` nawet dla poprawnie wyglądającego nagłówka
  - [ ] `Verify_ParsesHeaderInArbitraryOrder` — `"algorithm=MD5;signature=<hash>"` i `"signature=<hash>;algorithm=MD5;sender=checkout"` oba akceptowane
- [ ] `PayUPaymentServiceTests`:
  - [ ] Helper `FakeHttpMessageHandler` z kolejką oczekiwanych odpowiedzi (token + create-order) — lub `Moq.Protected().Setup<Task<HttpResponseMessage>>("SendAsync", ...)`
  - [ ] `InitiateAsync_ReturnsRedirectUri_OnSuccessfulPayUResponse` — mock zwraca token + `statusCode=SUCCESS` + `redirectUri="https://secure.snd.payu.com/pay/..."` → `Result.Success` z poprawnym `RedirectUri` i `ExternalPaymentId`
  - [ ] `InitiateAsync_ReturnsFailure_WhenPayUReturnsErrorStatus` — `statusCode != "SUCCESS"` → `Result.Failure(Conflict, ...)`
  - [ ] `InitiateAsync_ReturnsValidationFailure_WhenAmountIsZero` — kontrakt z `MockPaymentService` (walidacja przed HTTP)
  - [ ] `InitiateAsync_ConvertsPlnToGrosze` — `Amount = 49.99m` → `totalAmount` w body JSON-a = `4999`
  - [ ] `VerifyNotificationAsync_MapsCompleted` — `"COMPLETED"` → `PaymentNotificationStatus.Completed`
  - [ ] `VerifyNotificationAsync_MapsCanceledAndRejected` — `"CANCELED"`, `"CANCELLED"`, `"REJECTED"` → `Cancelled`
  - [ ] `VerifyNotificationAsync_FailsOnIntermediateStatus` — `"WAITING_FOR_CONFIRMATION"`, `"PENDING"`, `"NEW"` → `Result.Failure(Conflict, ...)`
- [ ] `AddLogopediaPaymentsTests`:
  - [ ] `Provider_Mock_RegistersMockPaymentService` — zbuduj `ServiceCollection`, dodaj konfigurację `{ "Payments:Provider": "Mock" }`, wywołaj `AddLogopediaPayments(config)`, sprawdź że `BuildServiceProvider().GetRequiredService<IPaymentService>()` jest `MockPaymentService`
  - [ ] `Provider_PayU_RegistersPayUPaymentService` — analogicznie dla `"PayU"` → `PayUPaymentService`
  - [ ] `Provider_Unknown_Throws` — `"Provider": "Stripe"` → `InvalidOperationException` przy `BuildServiceProvider().GetRequiredService<IPaymentService>()` lub przy samym `AddLogopediaPayments` (zależnie od zaimplementowanego fail-fast w part 04)
  - [ ] `Provider_Missing_DefaultsToMock` — brak klucza `Payments:Provider` → fallback do `Mock`
- [ ] Wszystkie nowe pliki testów w namespace `Logopedia.Tests.Services.Payments` (struktura folderów mirroruje testowany projekt, zgodnie z coding standards §Decision table)
- [ ] Uruchom `dotnet test Logopedia.Tests` — wszystkie nowe testy zielone, żaden istniejący test nie regresuje (`MockPaymentServiceTests` musi działać dalej bez zmian)

## Compliance
Coding standards §Decision table (`Test xUnit → Logopedia.Tests, folder mirroruje strukturę projektu testowanego`) · §Service Layer (testy weryfikują `Result<T>` i typy błędów, nie wyjątki)
