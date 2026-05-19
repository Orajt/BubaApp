# Integracja z PayU — Weryfikacja podpisu MD5

## Objective
Wyodrębnić w osobnym serwisie logikę weryfikacji podpisu z nagłówka `OpenPayu-Signature` (algorithm=MD5). Robimy to przed implementacją `PayUPaymentService` i przed modyfikacją kontrolera, żeby logika kryptograficzna była testowalna w izolacji (pure function) i odseparowana od HTTP/JSON.

## Files
- `Logopedia.Infrastructure/Services/Payments/IPayUSignatureVerifier.cs` — create — interfejs z metodą `bool Verify(string rawBody, string? openPayuSignatureHeader)`
- `Logopedia.Infrastructure/Services/Payments/PayUSignatureVerifier.cs` — create — implementacja: parsowanie nagłówka, obliczenie MD5(rawBody + SecondKey), porównanie czasowo-stałe

## Checklist
- [ ] Utwórz `IPayUSignatureVerifier` w `Logopedia.Infrastructure.Services.Payments` — pojedyncza metoda `bool Verify(string rawBody, string? openPayuSignatureHeader)` (synchroniczna, bez `Result<T>` — to czysta walidacja, nie operacja domenowa)
- [ ] Utwórz `PayUSignatureVerifier` z konstruktorem przyjmującym `IOptions<PayUOptions>` — sekret czytany z `_options.Value.SecondKey`
- [ ] W `Verify(...)`: gdy `rawBody` jest pusty lub `openPayuSignatureHeader` jest null/empty → `false`
- [ ] Parsowanie nagłówka: format `sender=checkout;signature=<hash>;algorithm=MD5;content=DOCUMENT` — rozbij po `;` i `=`, znajdź pary `signature` i `algorithm`. Gdy `algorithm != "MD5"` → `false`
- [ ] Gdy `_options.Value.SecondKey` jest pusty → `false` (defensywa: bez sekretu nie da się zweryfikować, więc nie wpuszczamy nic)
- [ ] Oblicz `MD5(rawBody + SecondKey)` przez `System.Security.Cryptography.MD5.HashData(Encoding.UTF8.GetBytes(rawBody + secondKey))`, zamień na hex lowercase (np. `Convert.ToHexString(...).ToLowerInvariant()`)
- [ ] Porównaj wynik z `signature` z nagłówka przez `CryptographicOperations.FixedTimeEquals(...)` — odporne na timing attacks
- [ ] Rejestracja DI: nie tutaj — `services.AddScoped<IPayUSignatureVerifier, PayUSignatureVerifier>()` dodajemy w part 04 razem z resztą rejestracji PayU (rejestrujemy zawsze, niezależnie od providera — verifier po prostu odrzuca wszystko gdy `SecondKey` pusty)
- [ ] Brak nowych zależności NuGet — `System.Security.Cryptography` jest częścią BCL

## Compliance
Coding standards §External dependencies behind interfaces (dostęp do operacji kryptograficznej przez interfejs `IPayUSignatureVerifier`) · §Service Layer (klasa w `Services/Payments/`, namespace `Logopedia.Infrastructure.Services.Payments`)
