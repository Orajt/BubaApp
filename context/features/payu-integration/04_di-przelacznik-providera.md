# Integracja z PayU — DI: przełącznik providera

## Objective
Rozszerzyć `AddLogopediaPayments` o czytanie konfiguracji (`IConfiguration`) i rejestrację `IPaymentService` jako `MockPaymentService` lub `PayUPaymentService` w zależności od `Payments:Provider`. Zarejestrować też zawsze `IPayUSignatureVerifier` (kontroler używa go bezwarunkowo) i opcje (`PayUOptions`, `PaymentsOptions`). Ten krok musi nastąpić po implementacji `PayUPaymentService` (part 03) i przed modyfikacją kontrolera (part 05), bo kontroler korzysta z `IPayUSignatureVerifier` zarejestrowanego tutaj.

## Files
- `Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` — modify — zmiana sygnatury `AddLogopediaPayments` na przyjmującą `IConfiguration` oraz logika wyboru implementacji
- `Logopedia.Web/Program.cs` — modify — przekazanie `builder.Configuration` do `AddLogopediaPayments(...)` (obecnie wywołanie bezargumentowe, linia 46)

## Checklist
- [ ] W `Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` zmień sygnaturę z `AddLogopediaPayments(this IServiceCollection services)` na `AddLogopediaPayments(this IServiceCollection services, IConfiguration config)`
- [ ] W body metody:
  - `services.Configure<PaymentsOptions>(config.GetSection("Payments"));`
  - `services.Configure<PayUOptions>(config.GetSection("PayU"));`
  - `services.AddScoped<IPayUSignatureVerifier, PayUSignatureVerifier>();` (zawsze rejestrowany — gdy `SecondKey` pusty, verifier i tak zwraca `false`)
  - Odczyt providera: `var provider = config.GetSection("Payments").GetValue<string>("Provider") ?? "Mock";`
  - Dla `provider == "PayU"` (case-insensitive):
    ```csharp
    services.AddHttpClient<IPaymentService, PayUPaymentService>((sp, client) =>
    {
        var opts = sp.GetRequiredService<IOptions<PayUOptions>>().Value;
        client.BaseAddress = new Uri(opts.BaseUrl);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
    ```
  - Dla `provider == "Mock"` (default): `services.AddScoped<IPaymentService, MockPaymentService>();` (zachowane obecne zachowanie)
  - Dla nieznanej wartości: `throw new InvalidOperationException($"Unknown Payments:Provider value '{provider}' — expected 'Mock' or 'PayU'");` (fail fast przy starcie aplikacji)
  - `IHttpContextAccessor` jest już rejestrowany przez `AddLogopediaInfrastructure` w istniejącej metodzie — nie powielaj
- [ ] W `Logopedia.Web/Program.cs` linia 46 zmień `builder.Services.AddLogopediaPayments();` na `builder.Services.AddLogopediaPayments(builder.Configuration);`
- [ ] Nie usuwaj `MockPaymentService` — pozostaje aktywny dla `Provider = "Mock"` (lokalnie i w testach)

## Compliance
Coding standards §DI registration — extension methods only (rejestracje serwisów platformowych żyją w `ServiceCollectionExtensions`, nie w `Program.cs` Web) · §Mapowanie domeny → extension method (`AddLogopediaPayments` jest wskazaną metodą dla `IPaymentService`)
