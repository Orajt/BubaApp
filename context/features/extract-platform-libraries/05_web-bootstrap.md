# Extract Platform Libraries — Logopedia.Web bootstrap: brand-specific Pages + odchudzony Program.cs

## Objective
Po przeniesieniu Core/Infrastructure/Shared.UI z `Logopedia.Web` zostają tylko strony brand-specific (Pages + Shop) i seed danych football-specific. `Program.cs` zostaje przepisany na wywołania `AddLogopedia*` extension methods. `App.razor`/`Routes.razor` referuje assemblies z bibliotek żeby strony Account/Admin były routowalne.

## Files
- `Logopedia.Web/Program.cs` — modify — przepisać na extension methods bootstrap (~25 linii setup-u)
- `Logopedia.Web/Components/_Imports.razor` — modify — dodaj `@using` dla namespace'ów z 3 bibliotek
- `Logopedia.Web/Components/App.razor` — modify — zaktualizuj `<link rel="stylesheet" href="_content/Logopedia.Shared.UI/app.css" />` + brand CSS Web
- `Logopedia.Web/Components/Routes.razor` — modify — dodaj `AdditionalAssemblies` do `<Router>` dla typów z Shared.UI
- `Logopedia.Web/Components/Pages/Home.razor.cs` — modify — using-i podmienić na nowe namespace'y
- `Logopedia.Web/Components/Pages/Products.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/ProductDetail.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/Blog.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/ArticleDetail.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/TrainingPlans.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/MotorTests.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/CustomServices.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/Contact.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Pages/TooManyRequests.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Shop/Cart.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Shop/Checkout.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Shop/OrderConfirmation.razor.cs` — modify — using-i
- `Logopedia.Web/Components/Shop/MockEmailDialog.razor.cs` — modify — using-i
- `Logopedia.Web/Data/Seed/DataSeeder.cs` — modify — namespace zostaje `Logopedia.Web.Data.Seed` (Web-specific seed); using-i podmienić na nowe namespace'y
- `Logopedia.Web/appsettings.json` — modify — bez zmian sekcji (RateLimiting/PayU/Email/FileStorage zostają), tylko jeśli były referencje do `DocumentShop.Web.*` w `Logging.LogLevel` filtrach — podmień

## Checklist
- [ ] Otwórz `Logopedia.Web/Program.cs` i zastąp całą sekcję rejestracji serwisów (linie 24-108 obecnie) wywołaniami extension methods:
  ```csharp
  var builder = WebApplication.CreateBuilder(args);
  builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: false);
  
  var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
      ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
  
  builder.Services.AddRazorComponents().AddInteractiveServerComponents();
  builder.Services.AddControllersWithViews()
      .AddApplicationPart(typeof(Logopedia.Infrastructure.Controllers.PaymentController).Assembly);
  
  builder.Services.AddCascadingAuthenticationState();
  builder.Services.AddScoped<IdentityRedirectManager>();
  builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
  builder.Services.AddAuthentication(options =>
  {
      options.DefaultScheme = IdentityConstants.ApplicationScheme;
      options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
  }).AddIdentityCookies();
  
  builder.Services.AddLogopediaCore(connectionString);
  builder.Services.AddLogopediaIdentity();
  builder.Services.AddLogopediaInfrastructure(builder.Configuration);
  builder.Services.AddLogopediaRateLimiter(builder.Configuration);
  builder.Services.AddLogopediaHangfire(connectionString);
  builder.Services.AddLogopediaEmail(builder.Configuration);
  builder.Services.AddLogopediaPayments();
  builder.Services.AddMudServices(config => { config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter; });
  ```
- [ ] Pozostaw seed roli/usera (`Admin`/`Customer` + admin seed) oraz `await DataSeeder.SeedAsync(scope.ServiceProvider);` w `Program.cs` Web — to brand-specific logic
- [ ] Pozostaw middleware pipeline w `Program.cs`: `UseForwardedHeaders`, `UseExceptionHandler`, `UseHsts`, `UseStatusCodePagesWithReExecute`, `UseHttpsRedirection`, `UseStaticFiles`, `UseAuthentication`, `UseAuthorization`, `UseWhen(...UseRateLimiter)`, `UseHangfireDashboard("/hangfire", new DashboardOptions { Authorization = [new HangfireAdminAuthorizationFilter()] })`, `UseAntiforgery`, `MapStaticAssets`, `MapRazorComponents<App>().AddInteractiveServerRenderMode()`, `MapControllers`, `MapAdditionalIdentityEndpoints` — bez zmian
- [ ] Dodaj `using` na początku `Program.cs`: `using Logopedia.Core.Data;`, `using Logopedia.Infrastructure;`, `using Logopedia.Infrastructure.Extensions;`, `using Logopedia.Infrastructure.Hangfire;`, `using Logopedia.Shared.UI.Components.Account;`, `using Logopedia.Web.Components;`, `using Logopedia.Web.Data.Seed;`
- [ ] W `Logopedia.Web/Components/_Imports.razor` zamień: `@using DocumentShop.Web.Components.Layout` → `@using Logopedia.Shared.UI.Components.Layout`; `@using DocumentShop.Web.Components.Account.Shared` → `@using Logopedia.Shared.UI.Components.Account.Shared`; `@using DocumentShop.Web.Components.Admin` → `@using Logopedia.Shared.UI.Components.Admin`; `@using DocumentShop.Web.Components.Shared` → `@using Logopedia.Shared.UI.Components.Shared`; dodaj `@using Logopedia.Core.Common`, `@using Logopedia.Core.Data.Entities`, `@using Logopedia.Core.Models`, `@using Logopedia.Infrastructure.Services`
- [ ] W `Logopedia.Web/Components/App.razor` zaktualizuj `<link>` na CSS — dodaj `<link rel="stylesheet" href="_content/Logopedia.Shared.UI/app.css" />` przed lokalnym brand CSS (jeśli istnieje); zachowaj `<HeadOutlet @rendermode="..." />`, `<Routes @rendermode="..." />`, `<script src="_framework/blazor.web.js"></script>`
- [ ] W `Logopedia.Web/Components/Routes.razor` zaktualizuj `<Router>` dodając `AdditionalAssemblies="new[] { typeof(Logopedia.Shared.UI.Components.Layout.MainLayout).Assembly }"` — żeby router znalazł strony Account/Admin z RCL
- [ ] W każdym `.razor.cs` w `Components/Pages/` podmień using-i: `using DocumentShop.Web.Services;` → `using Logopedia.Infrastructure.Services;`; `using DocumentShop.Web.Data.Entities;` → `using Logopedia.Core.Data.Entities;`; `using DocumentShop.Web.Common;` → `using Logopedia.Core.Common;`; `using DocumentShop.Web.Components.Admin.Models;` → `using Logopedia.Core.Models;`
- [ ] Powtórz aktualizację using-ów dla `Components/Shop/Cart.razor.cs`, `Checkout.razor.cs`, `OrderConfirmation.razor.cs`, `MockEmailDialog.razor.cs`
- [ ] Zaktualizuj namespace w plikach Pages i Shop: `namespace DocumentShop.Web.Components.Pages;` → `namespace Logopedia.Web.Components.Pages;` (analogicznie `Components.Shop`)
- [ ] W `Logopedia.Web/Data/Seed/DataSeeder.cs` zmień `namespace DocumentShop.Web.Data.Seed;` → `namespace Logopedia.Web.Data.Seed;` i using-i na `using Logopedia.Core.Data;`, `using Logopedia.Core.Data.Entities;`
- [ ] Sprawdź `Logopedia.Web/Properties/launchSettings.json` — jeśli zawiera referencję do `DocumentShop.Web` w `applicationUrl` lub `commandName`, zaktualizuj (zwykle nie zawiera tych nazw — tylko `applicationUrl` z portami)
- [ ] Wykonaj `dotnet build Logopedia.sln` — musi przejść z **0 errors**. Jeśli są błędy `CS0246`, sprawdź using-i w plikach które jeszcze nie zostały zaktualizowane (`grep -rn "DocumentShop\." Logopedia.Web/Components/` powinno zwrócić pusty wynik)
- [ ] Uruchom `dotnet run --project Logopedia.Web --launch-profile http` w tle, poczekaj na `Now listening on`, potem `curl -sf http://localhost:5085 -o /dev/null -w "%{http_code}"` — musi zwrócić `200`
- [ ] Otwórz `http://localhost:5085` w Playwright MCP browser (`mcp__playwright__browser_navigate`), zrób `mcp__playwright__browser_snapshot` i zweryfikuj że renderuje się `SiteHeader` z białym AppBar + lime border-bottom (czyli layout z `Logopedia.Shared.UI` działa)
- [ ] Zaloguj się jako `admin@documentshop.local`/`Admin1234!` przez Playwright (`/Account/Login` → `browser_snapshot` → `browser_fill_form` → `browser_click` submit) i potwierdź że `/admin` ładuje się (sprawdza routing Admin pages z RCL)
- [ ] Zatrzymaj proces dev server po weryfikacji

## Compliance
Coding standards §Service layer (DI rejestracje przeniesione, lifetimes zachowane) · Coding standards §External dependencies behind interfaces (Program.cs nadal odwołuje się tylko do interfejsów / extension methods) · CLAUDE.md §Playwright MCP browser testing (login flow + screenshot weryfikacja) · `feedback_question_spec_di_lifetimes.md` (jeśli przy ostatecznym Program.cs jakieś lifetime wygląda inaczej niż było, sygnalizuj)
