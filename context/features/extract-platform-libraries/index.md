# Extract Platform Libraries (Logopedia.Core / Infrastructure / Shared.UI)

## Overview
Wydziela cały backend serwisowy, infrastrukturę, encje, Identity oraz reużywalne komponenty Blazor z `DocumentShop.Web` do trzech bibliotek platformowych (`Logopedia.Core`, `Logopedia.Infrastructure`, `Logopedia.Shared.UI`) oraz robi rename solution + projektu Web na `Logopedia.*`. Dzięki temu kolejne projekty Logopedia (sklep + blog) będą referencjować gotową platformę i implementować tylko warstwę brand-specific (Pages, seed, branding wwwroot).

## Goals
- [ ] Solution `Logopedia.sln` zawiera projekty: `Logopedia.Core`, `Logopedia.Infrastructure`, `Logopedia.Shared.UI`, `Logopedia.Web`, `Logopedia.Tests` (każdy z `TargetFramework=net10.0`, `Nullable=enable`, `ImplicitUsings=enable`)
- [ ] `Logopedia.Core` zawiera wszystkie encje (`Product`, `Article`, `Order`, `OrderItem`, `ProductCategory`, `ArticleCategory`, `ArticleComment`, `ArticleCommentLike`, `FileAccessToken`, `NewsletterSubscriber`, `SentEmail`, `Service`) + `ApplicationDbContext` + `ApplicationUser` + wszystkie migracje EF + folder `Common/` (Result, PagedResult, CartItem, DTO, IconCodeHelper)
- [ ] `Logopedia.Infrastructure` zawiera wszystkie serwisy (`ProductService`, `ArticleService`, `OrderService`, `CartService`, `ArticleCategoryService`, `CategoryService`, `ArticleCommentService`, `AdminArticleService`, `FileDeliveryService`, `SlugService`, `HtmlSanitizationService`, `CartCookieWriter`) + całe `Infrastructure/` (RateLimiting, Hangfire, FileUpload, ImageResize, OrphanFileScanner, ProductFilePathResolver, WwwrootPaths, FileStorageOptions, ArticleAssetService, ProductAssetService) + Email + Payments + 4 Controllers (Cart, Download, Image, Payment)
- [ ] `Logopedia.Shared.UI` (RazorClassLibrary) zawiera: `Components/Layout/` (MainLayout, NavMenu, SiteHeader, SiteFooter, ReconnectModal), `Components/Account/` (Login, Register, IdentityRedirectManager, IdentityRevalidatingAuthStateProvider, IdentityComponentsEndpointRouteBuilderExtensions, IdentityEmailSender, ManageLayout, StatusMessage, ReturnUrl shared), `Components/Admin/` (AdminProviders, Dashboard shell, Dialogs/*, Pages/*, Shared/RichTextEditor + ImageUpload), `Components/Shared/` (ArticleComments, ArticleCommentItem, ArticleItem, FeaturedPlans, ReusableProductCard) i `wwwroot/` z `app.css` + `js/`
- [ ] `Logopedia.Web` zawiera wyłącznie strony brand-specific (`Home.razor`, `Products.razor`, `ProductDetail.razor`, `TrainingPlans.razor`, `MotorTests.razor`, `CustomServices.razor`, `Blog.razor`, `ArticleDetail.razor`, `Contact.razor`, `TooManyRequests.razor`, `NotFound.razor`, `Error.razor`, `Shop/Cart.razor`, `Shop/Checkout.razor`, `Shop/OrderConfirmation.razor`, `Shop/MockEmailDialog.razor`), `Data/Seed/DataSeeder.cs` (football-specific), brand `wwwroot/` (logo, hero gradients, mainpage) i odchudzony `Program.cs`
- [ ] `Program.cs` w `Logopedia.Web` używa extension methods z bibliotek: `builder.Services.AddLogopediaCore(connectionString)`, `AddLogopediaIdentity()`, `AddLogopediaInfrastructure(builder.Configuration)`, `AddLogopediaRateLimiter()`, `AddLogopediaHangfire(connectionString)`, `AddLogopediaEmail(builder.Configuration)`, `AddLogopediaPayments()` — łącznie nie więcej niż ~25 linii setup-u
- [ ] `dotnet build` solution kończy się sukcesem (0 errors, 0 warnings beyond pre-existing)
- [ ] `dotnet test Logopedia.Tests` przechodzi w 100% (wszystkie istniejące testy działają po zmianie namespace'ów i project references)
- [ ] `dotnet run --project Logopedia.Web --launch-profile http` uruchamia aplikację, `curl http://localhost:5085` zwraca HTTP 200, strona Home renderuje się poprawnie z layoutem z `Logopedia.Shared.UI`
- [ ] Logowanie Playwright MCP jako `admin@documentshop.local` na `/Account/Login` działa po przeniesieniu Identity do bibliotek (panel `/admin` dostępny)
- [ ] `grep -r "DocumentShop\." Logopedia.Web Logopedia.Core Logopedia.Infrastructure Logopedia.Shared.UI Logopedia.Tests` zwraca pusty wynik (wszystkie namespacy + using-i zaktualizowane)

## Parts
- [01 — Solution, projekty i project references](01_solution-i-projekty.md) — utworzenie 3 nowych projektów, rename Web/Tests, project references, global usings, Directory.Build.props
- [02 — Logopedia.Core: encje, DbContext, Identity, Common, migracje](02_core-domain.md) — przeniesienie `Data/`, `Common/`, `Components/Admin/Models/` (CreateProductModel itp.) + namespace rename
- [03 — Logopedia.Infrastructure: serwisy, infrastructure, controllers, extension methods](03_infrastructure-serwisy.md) — przeniesienie `Services/`, `Infrastructure/`, `Controllers/` + helper `AddLogopedia*` w `ServiceCollectionExtensions`
- [04 — Logopedia.Shared.UI: layouty, Account, Admin shells, reużywalne komponenty](04_shared-ui-komponenty.md) — RCL z `Components/Layout/`, `Components/Account/`, `Components/Admin/`, `Components/Shared/` + statyki `wwwroot/`
- [05 — Logopedia.Web bootstrap: brand-specific Pages + odchudzony Program.cs](05_web-bootstrap.md) — pozostawienie tylko Pages brand-specific, DataSeeder, brand wwwroot; `Program.cs` przepisany na extension methods
- [06 — Logopedia.Tests: rename + project references + uruchomienie](06_testy.md) — rename `DocumentShop.Tests` → `Logopedia.Tests`, aktualizacja using-ów, dotnet test pass
- [07 — Cleanup: grep weryfikacja, usunięcie pustych folderów, dokumentacja](07_cleanup.md) — usunięcie pozostałości w Web, aktualizacja `CLAUDE.md`, `docker-compose.yml`, `deployment/`, `appsettings.json` paths

## Notes

### Mapowanie plików → biblioteki

**Logopedia.Core** (Class Library z `FrameworkReference Microsoft.AspNetCore.App` — bo `ApplicationDbContext` dziedziczy `IdentityDbContext`):
```
Data/ApplicationDbContext.cs
Data/ApplicationUser.cs
Data/Entities/*.cs                 (14 entities)
Data/Migrations/*.cs               (14 migracji + Designer + Snapshot)
Common/Result.cs
Common/PagedResult.cs
Common/CartItem.cs
Common/IconCodeHelper.cs
Common/ArticleCommentDto.cs
Common/ArticleCommentsPage.cs
Common/CreateArticleCommentInput.cs
Common/UpdateArticleCommentInput.cs
Models/CreateProductModel.cs       (przeniesione z Components/Admin/Models/)
Models/CreateArticleModel.cs
Models/CreateCategoryModel.cs
Models/FeaturedArticleOption.cs
```

**Logopedia.Infrastructure** (Class Library z `FrameworkReference Microsoft.AspNetCore.App`, ref do `Logopedia.Core`):
```
Services/AdminArticleService.cs + IAdminArticleService
Services/ArticleService.cs + IArticleService
Services/ArticleCategoryService.cs + IArticleCategoryService
Services/ArticleCommentService.cs + IArticleCommentService
Services/CartCookieDefaults.cs
Services/CartCookieWriter.cs
Services/CartService.cs + ICartService
Services/CategoryService.cs + ICategoryService
Services/FileDeliveryService.cs + IFileDeliveryService
Services/HtmlSanitizationService.cs + IHtmlSanitizationService
Services/OrderService.cs + IOrderService
Services/ProductService.cs + IProductService
Services/SlugService.cs + ISlugService
Services/Email/*                   (cały folder: EmailService, SmtpEmailSender, EmailAssetProvider, EmailSettings, EmailMessage, EmailInlineAttachment, IEmailSender, IEmailService, IEmailAssetProvider, Templates/*)
Services/Payments/*                (cały folder: IPaymentService, MockPaymentService, PaymentRequest, PaymentNotification, PaymentInitiation)
Infrastructure/ArticleAssetService.cs + IArticleAssetService
Infrastructure/ProductAssetService.cs + IProductAssetService
Infrastructure/FileStorageOptions.cs
Infrastructure/FileUploadService.cs + IFileUploadService
Infrastructure/ImageResizeService.cs + IImageResizeService
Infrastructure/OrphanFileScanner.cs + IOrphanFileScanner
Infrastructure/OrphanFileSweepService.cs
Infrastructure/ProductFilePathResolver.cs + IProductFilePathResolver
Infrastructure/WwwrootPaths.cs
Infrastructure/RateLimiting/*      (cały folder)
Infrastructure/Hangfire/HangfireAdminAuthorizationFilter.cs
Controllers/CartController.cs
Controllers/DownloadController.cs
Controllers/ImageController.cs
Controllers/PaymentController.cs
Extensions/ServiceCollectionExtensions.cs   (NEW — AddLogopediaCore/Identity/Infrastructure/RateLimiter/Hangfire/Email/Payments)
Extensions/ApplicationBuilderExtensions.cs  (NEW — UseLogopediaPipeline opcjonalnie)
```

**Logopedia.Shared.UI** (RazorClassLibrary, ref do `Logopedia.Core` + `Logopedia.Infrastructure`):
```
Components/_Imports.razor          (NEW — using do bibliotek + MudBlazor)
Components/Layout/MainLayout.razor + .cs + .css
Components/Layout/NavMenu.razor + .css
Components/Layout/SiteHeader.razor + .cs + .css
Components/Layout/SiteFooter.razor + .cs + .css
Components/Layout/ReconnectModal.razor + .css + .js
Components/Account/Pages/*         (Login, Register, ConfirmEmail, ExternalLogin, Lockout, RegisterConfirmation, _Imports)
Components/Account/Shared/*        (ManageLayout, ManageNavMenu, PasskeySubmit, RedirectToLogin, StatusMessage)
Components/Account/IdentityComponentsEndpointRouteBuilderExtensions.cs
Components/Account/IdentityEmailSender.cs
Components/Account/IdentityRedirectManager.cs
Components/Account/IdentityRevalidatingAuthenticationStateProvider.cs
Components/Account/PasskeyInputModel.cs
Components/Account/PasskeyOperation.cs
Components/Admin/AdminProviders.razor + .cs
Components/Admin/Dashboard.razor + .cs + .css
Components/Admin/Dialogs/*         (ChangeMainArticleDialog, EditArticleCategoryDialog, FeaturedLimitDialog)
Components/Admin/Pages/*           (ArticleCategoryList, ArticleList, CategoryList, EditArticle, EditCategory, EditProduct, NewArticle, NewCategory, NewProduct, ProductList — z .cs i .css)
Components/Admin/Shared/*          (ArticleImageUpload, ProductImageUpload, RichTextEditor — z .cs, .css, .js)
Components/Admin/_Imports.razor
Components/Shared/ArticleComments.razor + .cs + .css
Components/Shared/ArticleCommentItem.razor + .cs + .css
Components/Shared/ArticleItem.razor + .cs + .css
Components/Shared/FeaturedPlans.razor + .cs + .css
wwwroot/app.css
wwwroot/js/*                       (skrypty współdzielone)
wwwroot/images/                    (tylko platformowe ikony/UI; brand zostaje w Web)
```

**Logopedia.Web** (Blazor Web App — co zostaje):
```
Components/App.razor               (stays — root)
Components/Routes.razor            (stays — router config)
Components/_Imports.razor          (modify — add using do bibliotek)
Components/Pages/Home.razor + .cs + .css
Components/Pages/Products.razor + .cs + .css
Components/Pages/ProductDetail.razor + .cs + .css
Components/Pages/Blog.razor + .cs + .css
Components/Pages/ArticleDetail.razor + .cs + .css
Components/Pages/TrainingPlans.razor + .cs + .css
Components/Pages/MotorTests.razor + .cs + .css
Components/Pages/CustomServices.razor + .cs + .css
Components/Pages/Contact.razor + .cs + .css
Components/Pages/TooManyRequests.razor + .cs + .css
Components/Pages/NotFound.razor
Components/Pages/Error.razor
Components/Shop/Cart.razor + .cs + .css
Components/Shop/Checkout.razor + .cs + .css
Components/Shop/OrderConfirmation.razor + .cs + .css
Components/Shop/MockEmailDialog.razor + .cs + .css
Data/Seed/DataSeeder.cs            (football-specific seed)
wwwroot/                           (brand: logo, mainpage gradients, seed-items, favicon)
Program.cs                         (lean: extension methods only)
appsettings.json + appsettings.local.json
Properties/launchSettings.json
Logopedia.Web.csproj
```

### Konwencja extension methods (kontrakt bootstrap)

`Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` udostępnia API:

```csharp
public static IServiceCollection AddLogopediaCore(this IServiceCollection services, string connectionString);
public static IServiceCollection AddLogopediaIdentity(this IServiceCollection services);
public static IServiceCollection AddLogopediaInfrastructure(this IServiceCollection services, IConfiguration config);
public static IServiceCollection AddLogopediaRateLimiter(this IServiceCollection services, IConfiguration config);
public static IServiceCollection AddLogopediaHangfire(this IServiceCollection services, string connectionString);
public static IServiceCollection AddLogopediaEmail(this IServiceCollection services, IConfiguration config);
public static IServiceCollection AddLogopediaPayments(this IServiceCollection services);
```

Każda metoda enkapsuluje:
- DI registrations (interface → implementation, lifetime jak obecnie w `Program.cs`)
- Options binding (`Configure<XOptions>(config.GetSection("X"))`)
- Pomocnicze rzeczy (`AddHttpContextAccessor`, `AddHostedService<OrphanFileSweepService>`)

`Logopedia.Web/Program.cs` po refaktorze:
```csharp
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddControllersWithViews()
    .AddApplicationPart(typeof(Logopedia.Infrastructure.Controllers.PaymentController).Assembly);
builder.Services.AddLogopediaCore(connectionString);
builder.Services.AddLogopediaIdentity();
builder.Services.AddLogopediaInfrastructure(builder.Configuration);
builder.Services.AddLogopediaRateLimiter(builder.Configuration);
builder.Services.AddLogopediaHangfire(connectionString);
builder.Services.AddLogopediaEmail(builder.Configuration);
builder.Services.AddLogopediaPayments();
builder.Services.AddMudServices(...);
```

### Application Parts dla kontrolerów
Kontrolery przeniesione do `Logopedia.Infrastructure` muszą być rejestrowane przez `AddApplicationPart(typeof(PaymentController).Assembly)` w `Program.cs` Web — inaczej routing ich nie znajdzie.

### MapAdditionalIdentityEndpoints
Metoda `MapAdditionalIdentityEndpoints` (extension w `IdentityComponentsEndpointRouteBuilderExtensions.cs`) jest wywoływana w `Program.cs`. Po przeniesieniu pliku do `Logopedia.Shared.UI` namespace zmienia się — `Program.cs` Web musi mieć `using Logopedia.Shared.UI.Components.Account;`.

### Namespace mapping
| Stary namespace | Nowy namespace |
|---|---|
| `DocumentShop.Web.Data` | `Logopedia.Core.Data` |
| `DocumentShop.Web.Data.Entities` | `Logopedia.Core.Data.Entities` |
| `DocumentShop.Web.Data.Migrations` | `Logopedia.Core.Data.Migrations` |
| `DocumentShop.Web.Common` | `Logopedia.Core.Common` |
| `DocumentShop.Web.Components.Admin.Models` | `Logopedia.Core.Models` |
| `DocumentShop.Web.Services` | `Logopedia.Infrastructure.Services` |
| `DocumentShop.Web.Services.Email` | `Logopedia.Infrastructure.Services.Email` |
| `DocumentShop.Web.Services.Payments` | `Logopedia.Infrastructure.Services.Payments` |
| `DocumentShop.Web.Infrastructure` | `Logopedia.Infrastructure` |
| `DocumentShop.Web.Infrastructure.RateLimiting` | `Logopedia.Infrastructure.RateLimiting` |
| `DocumentShop.Web.Infrastructure.Hangfire` | `Logopedia.Infrastructure.Hangfire` |
| `DocumentShop.Web.Controllers` | `Logopedia.Infrastructure.Controllers` |
| `DocumentShop.Web.Components.*` (Layout/Account/Admin/Shared reusable) | `Logopedia.Shared.UI.Components.*` |
| `DocumentShop.Web.Components.Pages.*` (brand pages) | `Logopedia.Web.Components.Pages.*` |
| `DocumentShop.Web.Components.Shop.*` | `Logopedia.Web.Components.Shop.*` |

### Project references graph
```
Logopedia.Core            (no deps; FrameworkRef Microsoft.AspNetCore.App)
  ↑
Logopedia.Infrastructure  (refs Core; FrameworkRef Microsoft.AspNetCore.App)
  ↑
Logopedia.Shared.UI       (refs Core + Infrastructure; RazorClassLibrary)
  ↑
Logopedia.Web             (refs Core + Infrastructure + Shared.UI; Microsoft.NET.Sdk.Web)
  ↑
Logopedia.Tests           (refs Core + Infrastructure + Shared.UI + Web)
```

### Migracje EF Core — gdzie żyje historia
Migracje przenoszone fizycznie do `Logopedia.Core/Data/Migrations/`. `dotnet ef migrations add` w przyszłości:
```bash
dotnet ef migrations add <Name> --project Logopedia.Core --startup-project Logopedia.Web
```
Po przeniesieniu należy zweryfikować, że `ApplicationDbContextModelSnapshot.cs` ma poprawny namespace `Logopedia.Core.Data.Migrations` — bez tego `dotnet ef` nie wykryje historii.

### Wwwroot RCL — ścieżki
Statyki w `Logopedia.Shared.UI/wwwroot/app.css` są dostępne pod `_content/Logopedia.Shared.UI/app.css` po `app.MapStaticAssets()` w Web. Layouty muszą używać tej ścieżki w `<link rel="stylesheet" href="_content/Logopedia.Shared.UI/app.css">` lub via `Components/App.razor` w Web (App.razor zostaje w Web bo to root template).

### Hangfire dashboard
`UseHangfireDashboard("/hangfire", ...)` z `HangfireAdminAuthorizationFilter` zostaje wywołane w `Program.cs` Web. Filter klasa żyje w `Logopedia.Infrastructure.Hangfire`.

### Identity Account UI w RCL
Pliki w `Components/Account/Pages/*.razor` używają `@layout` directive — po przeniesieniu do RCL muszą referencować layout poprawnym namespacem (`@layout Logopedia.Shared.UI.Components.Account.Shared.ManageLayout`). Routes (`@page "/Account/Login"`) działają z RCL pod warunkiem `AddRazorComponents().AddInteractiveServerComponents()` w Web i poprawnego `App.razor` (Routes.razor) który skanuje wszystkie assemblies — wystarczy dodać `AdditionalAssemblies="new[] { typeof(Logopedia.Shared.UI.Components.Layout.MainLayout).Assembly }"` na `<Router>` w `Routes.razor`.

### Brand-specific vs reusable — kryterium decyzji
- Strona zawiera **football-specific copy / hero / branding** (kolory, gradienty, treść marketingowa) → `Logopedia.Web`
- Strona to **funkcja platformowa** (login, register, admin CRUD, koszyk-Cart, layout shell) → `Logopedia.Shared.UI`
- `Cart.razor`, `Checkout.razor`, `OrderConfirmation.razor` — *zostają w `Logopedia.Web`* bo zawierają tekst PL marketingowy + branding; jeśli okażą się czysto funkcjonalne, można je w przyszłym kroku przesunąć do `Shared.UI` (poza zakresem tego refactora)

### appsettings.json
Sekcje `RateLimiting`, `PayU`, `Email`, `FileStorage`, `ConnectionStrings`, `AdminSeed` zostają w `Logopedia.Web/appsettings.json`. POCO klas opcji (np. `RateLimitingOptions`, `EmailSettings`, `FileStorageOptions`) są w `Logopedia.Infrastructure` i `Configure<>()` jest wołane wewnątrz extension methods.

### docker-compose.yml + deployment
W `cleanup` (07) zaktualizować:
- `docker-compose.yml` (jeśli buduje `DocumentShop.Web` → `Logopedia.Web`)
- `deployment/*.service` (paths do `/var/documentshop/app` → `/var/nextstep/app`? — DECYZJA: na tym etapie zostawić paths `/var/documentshop/files` i `/var/documentshop/app` bez zmian aby nie łamać produkcji; rename dirs to osobny ticket)
- `CLAUDE.md` — aktualizacja sekcji "Project structure", "Commands", "Deployment"

### Etapowanie git
Każda część = osobny commit na branchu `feature/extract-platform-libraries`:
- `/feature load extract-platform-libraries`
- `/feature start` (utworzenie branchu + 01)
- `/feature complete-step` po każdej części 01-07
- `/feature complete` po cleanup (merge do main)

## Acceptance
- [ ] All Goals met
- [ ] Follows coding-standards-quick.md
- [ ] Follows ui-instructions-quick.md
- [ ] xUnit tests pass (`dotnet test Logopedia.Tests`)
