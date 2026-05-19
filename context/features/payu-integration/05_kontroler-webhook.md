# Integracja z PayU — Webhook z weryfikacją podpisu

## Objective
Zmodyfikować `PaymentController.Notify(...)` żeby (1) czytał surowy body request-a (nie przez `[FromBody]`), (2) weryfikował podpis MD5 z `OpenPayu-Signature` przez `IPayUSignatureVerifier` z part 02, (3) deserializował body PayU (envelope `{ "order": { "orderId", "extOrderId", "status" } }`) i wołał istniejący flow `MarkCompletedAsync`/`MarkCancelledAsync`. Endpoint `MockConfirm` zostaje bez zmian (działa tylko dla `Provider = "Mock"`). Zawsze odpowiadamy HTTP 200 — PayU wymaga tego, inaczej ponawia notyfikacje.

## Files
- `Logopedia.Infrastructure/Controllers/PaymentController.cs` — modify — `Notify` z surowym body + signature verify + PayU envelope DTO

## Checklist
- [ ] Wstrzyknij `IPayUSignatureVerifier` do `PaymentController` (dodaj parametr konstruktora i pole)
- [ ] W metodzie `Notify(...)` zamień atrybut `[FromBody] PaymentNotifyRequest request` na czytanie surowego body:
  ```csharp
  Request.EnableBuffering();  // pozwala czytać ponownie w razie potrzeby
  using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
  var rawBody = await reader.ReadToEndAsync(ct);
  Request.Body.Position = 0;
  ```
- [ ] Wyciągnij nagłówek: `var signatureHeader = Request.Headers["OpenPayu-Signature"].FirstOrDefault();`
- [ ] Wywołaj `_signatureVerifier.Verify(rawBody, signatureHeader)`. Gdy `false` → `_logger.LogWarning(...)` + `return Ok(new { ok = false });` (HTTP 200, PayU nie ponawia)
- [ ] Deserializuj `rawBody` do `PayUNotifyEnvelope` (DTO z part 03): `var envelope = JsonSerializer.Deserialize<PayUNotifyEnvelope>(rawBody, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });`. Gdy `envelope?.Order is null` → `Ok(new { ok = false })`
- [ ] Wywołaj istniejący flow: `var verification = await _paymentService.VerifyNotificationAsync(envelope.Order.OrderId, envelope.Order.Status, ct);` — `VerifyNotificationAsync` mapuje status PayU na enum (logika w `PayUPaymentService`/`MockPaymentService`)
- [ ] Gdy `verification.IsFailure` (np. status pośredni `WAITING_FOR_CONFIRMATION`) → `Ok(new { ok = true })` (PayU dostaje potwierdzenie, ale stan zamówienia bez zmian — czekamy na finalną notyfikację)
- [ ] Gdy `Completed` → `await _orderService.MarkCompletedAsync(envelope.Order.OrderId)`; gdy `Cancelled` → `await _orderService.MarkCancelledAsync(envelope.Order.OrderId)`. Klucz lookup-u zamówienia to `ExternalPaymentId = PayU orderId` — to **już ustawiane** w `Checkout.razor.cs` przez `OrderService.SetExternalPaymentIdAsync` (bez zmian)
- [ ] Końcowy `return Ok(new { ok = update?.IsSuccess == true });` zostaje zachowany
- [ ] Endpoint `MockConfirm` (GET `payment/mock-confirm/{orderId}`) zostaje bez zmian — używany tylko gdy `Provider = "Mock"`. Pozostawiamy go w kontrolerze nawet gdy aktywny jest PayU (nieużywany w prod, ale niegroźny)
- [ ] Usuń lokalny record `PaymentNotifyRequest` z dołu klasy (nie używamy już `[FromBody]`)
- [ ] Wstrzyknij `ILogger<PaymentController> logger` do logowania nieudanej weryfikacji podpisu (przyda się przy debugowaniu sandbox)
- [ ] Nie zmieniaj `[Route("")]` ani `[HttpPost("api/payment/notify")]` — adres URL endpointa pozostaje stabilny (był już zarejestrowany w panelu PayU jako `NotifyUrl`)

## Compliance
Coding standards §Controllers z `Logopedia.Infrastructure` (kontroler żyje w `Logopedia.Infrastructure.Controllers`, wymaga `AddApplicationPart` w `Program.cs` — już istniejące) · §External dependencies behind interfaces (kryptografia przez `IPayUSignatureVerifier`)
