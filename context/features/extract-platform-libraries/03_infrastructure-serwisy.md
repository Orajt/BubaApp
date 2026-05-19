# Extract Platform Libraries — Logopedia.Infrastructure: serwisy, infrastructure, controllers, extension methods

## Objective
Przenieść wszystkie serwisy biznesowe (Services/), kompleks Infrastructure (RateLimiting, Hangfire, FileUpload, ImageResize, OrphanFileScanner, FilePathResolver), integracje (Email, Payments) oraz 4 kontrolery API z `Logopedia.Web` do `Logopedia.Infrastructure`. Dodatkowo udostępnić w `Extensions/ServiceCollectionExtensions.cs` kontrakt extension methods `AddLogopedia*`, żeby `Program.cs` Web mogło bootstrapować platformę w ~25 liniach.

## Files
- `Logopedia.Infrastructure/Services/AdminArticleService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/ArticleCategoryService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/IArticleCategoryService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/ArticleCommentService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/IArticleCommentService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/ArticleService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/CartCookieDefaults.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/CartCookieWriter.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/CartService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/CategoryService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/FileDeliveryService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/HtmlSanitizationService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/OrderService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/ProductService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/SlugService.cs` — create (move) — namespace `Logopedia.Infrastructure.Services`
- `Logopedia.Infrastructure/Services/Email/*` — create (move cały folder: EmailService, IEmailService, SmtpEmailSender, IEmailSender, EmailSettings, EmailMessage, EmailInlineAttachment, EmailAssetProvider, IEmailAssetProvider, Templates/EmailConfirmationEmailTemplate.cs, Templates/OrderCompletionEmailTemplate.cs) — namespace `Logopedia.Infrastructure.Services.Email`
- `Logopedia.Infrastructure/Services/Payments/*` — create (move cały folder: IPaymentService, MockPaymentService, PaymentInitiation, PaymentNotification, PaymentRequest) — namespace `Logopedia.Infrastructure.Services.Payments`
- `Logopedia.Infrastructure/ArticleAssetService.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/IArticleAssetService.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/ProductAssetService.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/IProductAssetService.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/FileStorageOptions.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/FileUploadService.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/ImageResizeService.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/OrphanFileScanner.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/IOrphanFileScanner.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/OrphanFileSweepService.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/ProductFilePathResolver.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/WwwrootPaths.cs` — create (move) — namespace `Logopedia.Infrastructure`
- `Logopedia.Infrastructure/RateLimiting/*` — create (move cały folder 8 plików) — namespace `Logopedia.Infrastructure.RateLimiting`
- `Logopedia.Infrastructure/Hangfire/HangfireAdminAuthorizationFilter.cs` — create (move) — namespace `Logopedia.Infrastructure.Hangfire`
- `Logopedia.Infrastructure/Controllers/CartController.cs` — create (move z `Logopedia.Web/Controllers/CartController.cs`) — namespace `Logopedia.Infrastructure.Controllers`
- `Logopedia.Infrastructure/Controllers/DownloadController.cs` — create (move) — namespace `Logopedia.Infrastructure.Controllers`
- `Logopedia.Infrastructure/Controllers/ImageController.cs` — create (move) — namespace `Logopedia.Infrastructure.Controllers`
- `Logopedia.Infrastructure/Controllers/PaymentController.cs` — create (move) — namespace `Logopedia.Infrastructure.Controllers`
- `Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` — create — extension methods `AddLogopediaCore`, `AddLogopediaIdentity`, `AddLogopediaInfrastructure`, `AddLogopediaRateLimiter`, `AddLogopediaHangfire`, `AddLogopediaEmail`, `AddLogopediaPayments`
- `Logopedia.Infrastructure/PlatformMarker.cs` — delete — placeholder z części 01

## Checklist
- [ ] Wykonaj `git mv Logopedia.Web/Services Logopedia.Infrastructure/Services` (cały folder — 15 plików + podfolderowe Email/ i Payments/)
- [ ] Wykonaj `git mv Logopedia.Web/Controllers Logopedia.Infrastructure/Controllers` (cały folder — 4 pliki)
- [ ] Wykonaj `git mv Logopedia.Web/Infrastructure/RateLimiting Logopedia.Infrastructure/RateLimiting`
- [ ] Wykonaj `git mv Logopedia.Web/Infrastructure/Hangfire Logopedia.Infrastructure/Hangfire`
- [ ] Pojedyncze pliki z `Logopedia.Web/Infrastructure/`: `git mv Logopedia.Web/Infrastructure/ArticleAssetService.cs Logopedia.Infrastructure/ArticleAssetService.cs` — i analogicznie dla `IArticleAssetService.cs`, `ProductAssetService.cs`, `IProductAssetService.cs`, `FileStorageOptions.cs`, `FileUploadService.cs`, `ImageResizeService.cs`, `OrphanFileScanner.cs`, `IOrphanFileScanner.cs`, `OrphanFileSweepService.cs`, `ProductFilePathResolver.cs`, `WwwrootPaths.cs`
- [ ] Po przeniesieniu sprawdź czy `Logopedia.Web/Infrastructure/` jest pusty — jeśli tak, `rmdir Logopedia.Web/Infrastructure`
- [ ] We wszystkich `.cs` plikach w `Logopedia.Infrastructure/` podmień namespace: `namespace DocumentShop.Web.Services` → `namespace Logopedia.Infrastructure.Services`, `namespace DocumentShop.Web.Services.Email` → `namespace Logopedia.Infrastructure.Services.Email`, `namespace DocumentShop.Web.Services.Payments` → `namespace Logopedia.Infrastructure.Services.Payments`, `namespace DocumentShop.Web.Infrastructure` → `namespace Logopedia.Infrastructure`, `namespace DocumentShop.Web.Infrastructure.RateLimiting` → `namespace Logopedia.Infrastructure.RateLimiting`, `namespace DocumentShop.Web.Infrastructure.Hangfire` → `namespace Logopedia.Infrastructure.Hangfire`, `namespace DocumentShop.Web.Controllers` → `namespace Logopedia.Infrastructure.Controllers`
- [ ] We wszystkich plikach Services/Infrastructure podmień using-i: `using DocumentShop.Web.Data;` → `using Logopedia.Core.Data;`, `using DocumentShop.Web.Data.Entities;` → `using Logopedia.Core.Data.Entities;`, `using DocumentShop.Web.Common;` → `using Logopedia.Core.Common;`, `using DocumentShop.Web.Components.Admin.Models;` → `using Logopedia.Core.Models;`, `using DocumentShop.Web.Infrastructure;` → `using Logopedia.Infrastructure;`
- [ ] Utwórz `Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` z klasą `public static class LogopediaServiceCollectionExtensions` i metodami:
  - [ ] `public static IServiceCollection AddLogopediaCore(this IServiceCollection services, string connectionString)` — rejestruje `AddDbContextFactory<ApplicationDbContext>(opt => opt.UseNpgsql(connectionString))` + scoped wrapper `AddScoped<ApplicationDbContext>(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext())` + `AddDatabaseDeveloperPageExceptionFilter()`
  - [ ] `public static IServiceCollection AddLogopediaIdentity(this IServiceCollection services)` — rejestruje `AddIdentityCore<ApplicationUser>` z opcjami `SignIn.RequireConfirmedAccount=true`, `Stores.SchemaVersion=IdentitySchemaVersions.Version3`, `.AddRoles<IdentityRole>()`, `.AddEntityFrameworkStores<ApplicationDbContext>()`, `.AddSignInManager()`, `.AddDefaultTokenProviders()` + `AddAuthorization(options => options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin")))`
  - [ ] `public static IServiceCollection AddLogopediaInfrastructure(this IServiceCollection services, IConfiguration config)` — rejestruje wszystkie serwisy z odpowiednimi lifetime jak w obecnym `Program.cs`: `AddScoped<IArticleService, ArticleService>()`, `AddScoped<IAdminArticleService, AdminArticleService>()`, `AddScoped<IArticleCommentService, ArticleCommentService>()`, `AddScoped<IProductService, ProductService>()`, `AddScoped<ICategoryService, CategoryService>()`, `AddScoped<IArticleCategoryService, ArticleCategoryService>()`, `AddScoped<ICartService, CartService>()`, `AddScoped<CartCookieWriter>()`, `AddScoped<IOrderService, OrderService>()`, `AddScoped<ISlugService, SlugService>()`, `AddSingleton<IHtmlSanitizationService, HtmlSanitizationService>()`, `Configure<FileStorageOptions>(config.GetSection("FileStorage"))`, `AddSingleton<IProductFilePathResolver, ProductFilePathResolver>()`, `AddSingleton<IFileUploadService, FileUploadService>()`, `AddScoped<IImageResizeService, ImageResizeService>()`, `AddScoped<IArticleAssetService, ArticleAssetService>()`, `AddScoped<IProductAssetService, ProductAssetService>()`, `AddScoped<IOrphanFileScanner, OrphanFileScanner>()`, `AddHostedService<OrphanFileSweepService>()`, `AddScoped<IFileDeliveryService, FileDeliveryService>()`, `AddHttpContextAccessor()`
  - [ ] `public static IServiceCollection AddLogopediaRateLimiter(this IServiceCollection services, IConfiguration config)` — rejestruje `AddOptions<RateLimitingOptions>().Bind(config.GetSection(RateLimitingOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart()` + `Configure<ForwardedHeadersOptions>(...)` + `AddSingleton<IRateLimitPartitionResolver, RateLimitPartitionResolver>()` + `AddSingleton<IRateLimiterGate, RateLimiterGate>()` + `AddDocumentShopRateLimiter()` (zmień nazwę extension method na `AddLogopediaRateLimiterPolicies()` w `RateLimiterServiceCollectionExtensions.cs`)
  - [ ] `public static IServiceCollection AddLogopediaHangfire(this IServiceCollection services, string connectionString)` — rejestruje `AddHangfire(cfg => cfg.UsePostgreSqlStorage(opts => opts.UseNpgsqlConnection(connectionString)))` + `AddHangfireServer()`
  - [ ] `public static IServiceCollection AddLogopediaEmail(this IServiceCollection services, IConfiguration config)` — rejestruje `Configure<EmailSettings>(config.GetSection("Email"))` + `AddScoped<IEmailSender, SmtpEmailSender>()` + `AddSingleton<IEmailAssetProvider, EmailAssetProvider>()` + `AddScoped<IEmailService, EmailService>()` + `AddScoped<IEmailSender<ApplicationUser>, IdentityEmailSender>()` (IdentityEmailSender żyje w Shared.UI po części 04 — `using Logopedia.Shared.UI.Components.Account;`)
  - [ ] `public static IServiceCollection AddLogopediaPayments(this IServiceCollection services)` — rejestruje `AddScoped<IPaymentService, MockPaymentService>()`
- [ ] W `Logopedia.Infrastructure/RateLimiting/RateLimiterServiceCollectionExtensions.cs` zmień nazwę publicznej metody `AddDocumentShopRateLimiter` na `AddLogopediaRateLimiterPolicies` i wywołaj ją z `AddLogopediaRateLimiter` w `ServiceCollectionExtensions.cs`
- [ ] W controllers (`CartController.cs`, `DownloadController.cs`, `ImageController.cs`, `PaymentController.cs`) sprawdź `using DocumentShop.Web.*` i zaktualizuj na nowe namespace'y; również sprawdź czy nie używają typów z `Components/Shop/` (sprzężenie warstw) — jeśli tak, wynieś użycia (np. ViewModele) do DTO w `Logopedia.Core/Common/`
- [ ] Sprawdź `OrderService.cs` — czy używa `IdentityEmailSender` lub typów z `Components/Account/` Web — jeśli tak, wprowadź interfejs `IIdentityEmailDispatcher` w `Logopedia.Infrastructure.Services.Email` żeby zerwać zależność cykliczną Infrastructure → Shared.UI (Shared.UI implementuje interfejs, Infrastructure go używa)
- [ ] Sprawdź czy `EmailService.cs` lub `OrderService.cs` korzysta z `Components/Shop/MockEmailDialog.razor` lub innego UI — jeśli tak, ten przepływ musi być reorganizowany (jest tylko UI dialog w Web, więc raczej nie powinno występować)
- [ ] Sprawdź `Components/Shop/MockEmailDialog.razor` i `MockPaymentService.cs` — jeśli MockPayment pokazuje dialog, prawdopodobnie używa `IDialogService` lub callback do UI. Cienkie sprzężenie — zachować kontrakt eventu (Action/Func) w Infrastructure; faktyczny dialog renderowany w Web
- [ ] Usuń plik placeholder `Logopedia.Infrastructure/PlatformMarker.cs` z części 01
- [ ] Wykonaj `dotnet build Logopedia.Infrastructure/Logopedia.Infrastructure.csproj` — musi przejść z 0 errors (samodzielnie, z zależnością tylko od Core)
- [ ] Wykonaj `dotnet build Logopedia.sln` — błędy w `Logopedia.Web` są oczekiwane (Program.cs i Components/ jeszcze nie zaktualizowane); zweryfikuj że błędy są w `Program.cs` / `Components/Pages/` / `Components/Shop/` — to znak że części 04-05 są przed nami

## Compliance
Coding standards §Service layer (każdy serwis zachowuje swój interface + lifetime) · Coding standards §DbContext in services — IDbContextFactory pattern (bez zmian) · Coding standards §External dependencies behind interfaces (wszystkie integracje już za interfejsami `IEmailService`, `IPaymentService`, `IFileDeliveryService` — zachowane) · Coding standards §Return `Result<T>` from service methods (bez zmian) · `feedback_question_spec_di_lifetimes.md` — jeśli przy migracji któreś lifetime wygląda nieoptymalnie, sygnalizuj zanim zmienisz
