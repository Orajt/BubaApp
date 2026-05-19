# Integracja z PayU — `PayUPaymentService`

## Objective
Zaimplementować `PayUPaymentService` realizujący kontrakt `IPaymentService` (`InitiateAsync` + `VerifyNotificationAsync`) przeciwko PayU REST API v2.1: OAuth client_credentials → `POST /api/v2_1/orders` → wyciągnięcie `redirectUri` z odpowiedzi (302 Location lub JSON, w zależności od `Accept`). Kontrakt `IPaymentService` jest stabilny od part 03 `MockPaymentService` i NIE zmieniamy go — wszystkie zmiany są wewnątrz nowej implementacji.

## Files
- `Logopedia.Infrastructure/Services/Payments/PayUPaymentService.cs` — create — implementacja `IPaymentService` używająca `HttpClient` (typed client)
- `Logopedia.Infrastructure/Services/Payments/PayUDtos.cs` — create — DTO-y dla zapytań i odpowiedzi PayU (TokenResponse, OrderRequest, OrderResponse, Buyer, OrderProduct, OrderNotifyDto)

## Checklist
- [ ] Utwórz `PayUDtos.cs` z rekordami w namespace `Logopedia.Infrastructure.Services.Payments`:
  - `record PayUTokenResponse(string access_token, string token_type, int expires_in, string grant_type)`
  - `record PayUOrderRequest(string notifyUrl, string continueUrl, string customerIp, string merchantPosId, string description, string currencyCode, int totalAmount, string extOrderId, PayUBuyer buyer, IReadOnlyList<PayUProduct> products)`
  - `record PayUBuyer(string email, string language)` (`language: "pl"`)
  - `record PayUProduct(string name, int unitPrice, int quantity)` (amount w groszach, jako int)
  - `record PayUOrderResponse(PayUOrderResponseStatus status, string redirectUri, string orderId, string extOrderId)`
  - `record PayUOrderResponseStatus(string statusCode, string? statusDesc)`
  - `record PayUNotifyEnvelope(PayUOrderNotifyDto order)` z `record PayUOrderNotifyDto(string orderId, string extOrderId, string status)`
- [ ] Utwórz `PayUPaymentService : IPaymentService` w `Logopedia.Infrastructure.Services.Payments`:
  - Konstruktor: `HttpClient httpClient`, `IOptions<PayUOptions> options`, `IHttpContextAccessor httpContextAccessor` (do pobrania `customerIp`), `ILogger<PayUPaymentService> logger`
  - `BaseAddress` ustawiany przy rejestracji DI (part 04), nie w konstruktorze
- [ ] `InitiateAsync(PaymentRequest request)`:
  1. Walidacja `request.OrderId` / `request.Amount > 0` analogicznie do `MockPaymentService` (zwróć `Result<PaymentInitiation>.ValidationFailure(errors)`)
  2. Pobierz token OAuth: `POST /pl/standard/user/oauth/authorize` body `application/x-www-form-urlencoded`: `grant_type=client_credentials&client_id={ClientId}&client_secret={ClientSecret}` → deserialize do `PayUTokenResponse`
  3. Zbuduj `PayUOrderRequest`: `notifyUrl = options.NotifyUrl`, `continueUrl = options.ContinueUrl`, `customerIp = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1"`, `merchantPosId = options.MerchantPosId`, `currencyCode = "PLN"`, `totalAmount = (int)Math.Round(request.Amount * 100)` (PLN → grosze), `extOrderId = request.OrderId`, `description = request.Description`, `buyer = new(request.BuyerEmail, "pl")`, `products` jako jednoelementowa lista (jedno zamówienie = jedna „pozycja" PayU po stronie integracji — paragon dla wielu produktów wciąż wystawiamy w naszym mailu)
  4. `POST /api/v2_1/orders` z `Authorization: Bearer {access_token}` i `Content-Type: application/json`. Czytaj odpowiedź — przy `statusCode == "SUCCESS"` zwróć `Result<PaymentInitiation>.Success(new(orderId, redirectUri))`
  5. Przy błędzie HTTP / `statusCode != "SUCCESS"` → `_logger.LogError(...)` + `Result<PaymentInitiation>.Failure(ErrorType.Conflict, "Nie udało się zainicjować płatności w PayU")`
- [ ] `VerifyNotificationAsync(string externalPaymentId, string rawStatus)`:
  - Mapowanie statusów PayU → `PaymentNotificationStatus`:
    - `"COMPLETED"` → `Completed`
    - `"CANCELED"` / `"CANCELLED"` → `Cancelled`
    - `"REJECTED"` → `Cancelled`
    - `"WAITING_FOR_CONFIRMATION"` / `"PENDING"` / `"NEW"` → `Result.Failure(ErrorType.Conflict, $"Status pośredni: {rawStatus}")` (kontroler zignoruje, zwróci 200 ok:true bez zmiany stanu zamówienia)
    - inne → `Result.Failure(ErrorType.Conflict, $"Nieobsługiwany status: {rawStatus}")`
  - Sama weryfikacja podpisu zostaje **w kontrolerze** (potrzebuje raw body) — `VerifyNotificationAsync` zakłada, że podpis był poprawny i tylko mapuje status
- [ ] Brak nowych zależności NuGet — używamy `System.Net.Http.Json` (BCL) do `ReadFromJsonAsync` / `PostAsJsonAsync`

## Compliance
Coding standards §External dependencies behind interfaces (PayU API ukryte za `IPaymentService`) · §Service Layer (zwraca `Result<T>`, nie rzuca wyjątków) · §Decision table (integracyjny adapter HTTP → `Logopedia.Infrastructure/Services/Payments/`) · §Namespace mapping
