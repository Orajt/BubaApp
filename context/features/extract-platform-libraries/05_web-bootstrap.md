# Extract Platform Libraries — NextStep.Web bootstrap: brand-specific Pages + odchudzony Program.cs

## Objective
Po przeniesieniu Core/Infrastructure/Shared.UI z `NextStep.Web` zostają tylko strony brand-specific (Pages + Shop) i seed danych football-specific. `Program.cs` zostaje przepisany na wywołania `AddNextStep*` extension methods. `App.razor`/`Routes.razor` referuje assemblies z bibliotek żeby strony Account/Admin były routowalne.

## Files
- `NextStep.Web/Program.cs` — modify — przepisać na extension methods bootstrap (~25 linii setup-u)
- `NextStep.Web/Components/_Imports.razor` — modify — dodaj `@using` dla namespace'ów z 3 bibliotek
- `NextStep.Web/Components/App.razor` — modify — zaktualizuj `<link rel="stylesheet" href="_content/NextStep.Shared.UI/app.css" />` + brand CSS Web
- `NextStep.Web/Components/Routes.razor` — modify — dodaj `AdditionalAssemblies` do `<Router>` dla typów z Shared.UI
- `NextStep.Web/Components/Pages/Home.razor.cs` — modify — using-i podmienić na nowe namespace'y
- `NextStep.Web/Components/Pages/Products.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/ProductDetail.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/Blog.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/ArticleDetail.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/TrainingPlans.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/MotorTests.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/CustomServices.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/Contact.razor.cs` — modify — using-i
- `NextStep.Web/Components/Pages/TooManyRequests.razor.cs` — modify — using-i
- `NextStep.Web/Components/Shop/Cart.razor.cs` — modify — using-i
- `NextStep.Web/Components/Shop/Checkout.razor.cs` — modify — using-i
- `NextStep.Web/Components/Shop/OrderConfirmation.razor.cs` — modify — using-i
- `NextStep.Web/Components/Shop/MockEmailDialog.razor.cs` — modify — using-i
- `NextStep.Web/Data/Seed/DataSeeder.cs` — modify — namespace zostaje `NextStep.Web.Data.Seed` (Web-specific seed); using-i podmienić na nowe namespace'y
- `NextStep.Web/appsettings.json` — modify — bez zmian sekcji (RateLimiting/PayU/Email/FileStorage zostają), tylko jeśli były referencje do `DocumentShop.Web.*` w `Logging.LogLevel` filtrach — podmień

## Checklist
- [ ] Otwórz `NextStep.Web/Program.cs` i zastąp całą sekcję rejestracji serwisów (linie 24-108 obecnie) wywołaniami extension methods:
  ```csharp
  var builder = WebApplication.CreateBuilder(args);
  builder.Configuration.AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: false);
  
  var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
      ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
  
  builder.Services.AddRazorComponents().AddInteractiveServerComponents();
  builder.Services.AddControllersWithViews()
      .AddApplicationPart(typeof(NextStep.Infrastructure.Controllers.PaymentController).Assembly);
  
  builder.Services.AddCascadingAuthenticationState();
  builder.Services.AddScoped<IdentityRedirectManager>();
  builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
  builder.Services.AddAuthentication(options =>
  {
      options.DefaultScheme = IdentityConstants.ApplicationScheme;
      options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
  }).AddIdentityCookies();
  
  builder.Services.AddNextStepCore(connectionString);
  builder.Services.AddNextStepIdentity();
  builder.Services.AddNextStepInfrastructure(builder.Configuration);
  builder.Services.AddNextStepRateLimiter(builder.Configuration);
  builder.Services.AddNextStepHangfire(connectionString);
  builder.Services.AddNextStepEmail(builder.Configuration);
  builder.Services.AddNextStepPayments();
  builder.Services.AddMudServices(config => { config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter; });
  ```
- [ ] Pozostaw seed roli/usera (`Admin`/`Customer` + admin seed) oraz `await DataSeeder.SeedAsync(scope.ServiceProvider);` w `Program.cs` Web — to brand-specific logic
- [ ] Pozostaw middleware pipeline w `Program.cs`: `UseForwardedHeaders`, `UseExceptionHandler`, `UseHsts`, `UseStatusCodePagesWithReExecute`, `UseHttpsRedirection`, `UseStaticFiles`, `UseAuthentication`, `UseAuthorization`, `UseWhen(...UseRateLimiter)`, `UseHangfireDashboard("/hangfire", new DashboardOptions { Authorization = [new HangfireAdminAuthorizationFilter()] })`, `UseAntiforgery`, `MapStaticAssets`, `MapRazorComponents<App>().AddInteractiveServerRenderMode()`, `MapControllers`, `MapAdditionalIdentityEndpoints` — bez zmian
- [ ] Dodaj `using` na początku `Program.cs`: `using NextStep.Core.Data;`, `using NextStep.Infrastructure;`, `using NextStep.Infrastructure.Extensions;`, `using NextStep.Infrastructure.Hangfire;`, `using NextStep.Shared.UI.Components.Account;`, `using NextStep.Web.Components;`, `using NextStep.Web.Data.Seed;`
- [ ] W `NextStep.Web/Components/_Imports.razor` zamień: `@using DocumentShop.Web.Components.Layout` → `@using NextStep.Shared.UI.Components.Layout`; `@using DocumentShop.Web.Components.Account.Shared` → `@using NextStep.Shared.UI.Components.Account.Shared`; `@using DocumentShop.Web.Components.Admin` → `@using NextStep.Shared.UI.Components.Admin`; `@using DocumentShop.Web.Components.Shared` → `@using NextStep.Shared.UI.Components.Shared`; dodaj `@using NextStep.Core.Common`, `@using NextStep.Core.Data.Entities`, `@using NextStep.Core.Models`, `@using NextStep.Infrastructure.Services`
- [ ] W `NextStep.Web/Components/App.razor` zaktualizuj `<link>` na CSS — dodaj `<link rel="stylesheet" href="_content/NextStep.Shared.UI/app.css" />` przed lokalnym brand CSS (jeśli istnieje); zachowaj `<HeadOutlet @rendermode="..." />`, `<Routes @rendermode="..." />`, `<script src="_framework/blazor.web.js"></script>`
- [ ] W `NextStep.Web/Components/Routes.razor` zaktualizuj `<Router>` dodając `AdditionalAssemblies="new[] { typeof(NextStep.Shared.UI.Components.Layout.MainLayout).Assembly }"` — żeby router znalazł strony Account/Admin z RCL
- [ ] W każdym `.razor.cs` w `Components/Pages/` podmień using-i: `using DocumentShop.Web.Services;` → `using NextStep.Infrastructure.Services;`; `using DocumentShop.Web.Data.Entities;` → `using NextStep.Core.Data.Entities;`; `using DocumentShop.Web.Common;` → `using NextStep.Core.Common;`; `using DocumentShop.Web.Components.Admin.Models;` → `using NextStep.Core.Models;`
- [ ] Powtórz aktualizację using-ów dla `Components/Shop/Cart.razor.cs`, `Checkout.razor.cs`, `OrderConfirmation.razor.cs`, `MockEmailDialog.razor.cs`
- [ ] Zaktualizuj namespace w plikach Pages i Shop: `namespace DocumentShop.Web.Components.Pages;` → `namespace NextStep.Web.Components.Pages;` (analogicznie `Components.Shop`)
- [ ] W `NextStep.Web/Data/Seed/DataSeeder.cs` zmień `namespace DocumentShop.Web.Data.Seed;` → `namespace NextStep.Web.Data.Seed;` i using-i na `using NextStep.Core.Data;`, `using NextStep.Core.Data.Entities;`
- [ ] Sprawdź `NextStep.Web/Properties/launchSettings.json` — jeśli zawiera referencję do `DocumentShop.Web` w `applicationUrl` lub `commandName`, zaktualizuj (zwykle nie zawiera tych nazw — tylko `applicationUrl` z portami)
- [ ] Wykonaj `dotnet build NextStep.sln` — musi przejść z **0 errors**. Jeśli są błędy `CS0246`, sprawdź using-i w plikach które jeszcze nie zostały zaktualizowane (`grep -rn "DocumentShop\." NextStep.Web/Components/` powinno zwrócić pusty wynik)
- [ ] Uruchom `dotnet run --project NextStep.Web --launch-profile http` w tle, poczekaj na `Now listening on`, potem `curl -sf http://localhost:5085 -o /dev/null -w "%{http_code}"` — musi zwrócić `200`
- [ ] Otwórz `http://localhost:5085` w Playwright MCP browser (`mcp__playwright__browser_navigate`), zrób `mcp__playwright__browser_snapshot` i zweryfikuj że renderuje się `SiteHeader` z białym AppBar + lime border-bottom (czyli layout z `NextStep.Shared.UI` działa)
- [ ] Zaloguj się jako `admin@documentshop.local`/`Admin1234!` przez Playwright (`/Account/Login` → `browser_snapshot` → `browser_fill_form` → `browser_click` submit) i potwierdź że `/admin` ładuje się (sprawdza routing Admin pages z RCL)
- [ ] Zatrzymaj proces dev server po weryfikacji

## Compliance
Coding standards §Service layer (DI rejestracje przeniesione, lifetimes zachowane) · Coding standards §External dependencies behind interfaces (Program.cs nadal odwołuje się tylko do interfejsów / extension methods) · CLAUDE.md §Playwright MCP browser testing (login flow + screenshot weryfikacja) · `feedback_question_spec_di_lifetimes.md` (jeśli przy ostatecznym Program.cs jakieś lifetime wygląda inaczej niż było, sygnalizuj)
