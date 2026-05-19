# Extract Platform Libraries — NextStep.Infrastructure: serwisy, infrastructure, controllers, extension methods

## Objective
Przenieść wszystkie serwisy biznesowe (Services/), kompleks Infrastructure (RateLimiting, Hangfire, FileUpload, ImageResize, OrphanFileScanner, FilePathResolver), integracje (Email, Payments) oraz 4 kontrolery API z `NextStep.Web` do `NextStep.Infrastructure`. Dodatkowo udostępnić w `Extensions/ServiceCollectionExtensions.cs` kontrakt extension methods `AddNextStep*`, żeby `Program.cs` Web mogło bootstrapować platformę w ~25 liniach.

## Files
- `NextStep.Infrastructure/Services/AdminArticleService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/ArticleCategoryService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/IArticleCategoryService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/ArticleCommentService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/IArticleCommentService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/ArticleService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/CartCookieDefaults.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/CartCookieWriter.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/CartService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/CategoryService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/FileDeliveryService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/HtmlSanitizationService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/OrderService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/ProductService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/SlugService.cs` — create (move) — namespace `NextStep.Infrastructure.Services`
- `NextStep.Infrastructure/Services/Email/*` — create (move cały folder: EmailService, IEmailService, SmtpEmailSender, IEmailSender, EmailSettings, EmailMessage, EmailInlineAttachment, EmailAssetProvider, IEmailAssetProvider, Templates/EmailConfirmationEmailTemplate.cs, Templates/OrderCompletionEmailTemplate.cs) — namespace `NextStep.Infrastructure.Services.Email`
- `NextStep.Infrastructure/Services/Payments/*` — create (move cały folder: IPaymentService, MockPaymentService, PaymentInitiation, PaymentNotification, PaymentRequest) — namespace `NextStep.Infrastructure.Services.Payments`
- `NextStep.Infrastructure/ArticleAssetService.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/IArticleAssetService.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/ProductAssetService.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/IProductAssetService.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/FileStorageOptions.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/FileUploadService.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/ImageResizeService.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/OrphanFileScanner.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/IOrphanFileScanner.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/OrphanFileSweepService.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/ProductFilePathResolver.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/WwwrootPaths.cs` — create (move) — namespace `NextStep.Infrastructure`
- `NextStep.Infrastructure/RateLimiting/*` — create (move cały folder 8 plików) — namespace `NextStep.Infrastructure.RateLimiting`
- `NextStep.Infrastructure/Hangfire/HangfireAdminAuthorizationFilter.cs` — create (move) — namespace `NextStep.Infrastructure.Hangfire`
- `NextStep.Infrastructure/Controllers/CartController.cs` — create (move z `NextStep.Web/Controllers/CartController.cs`) — namespace `NextStep.Infrastructure.Controllers`
- `NextStep.Infrastructure/Controllers/DownloadController.cs` — create (move) — namespace `NextStep.Infrastructure.Controllers`
- `NextStep.Infrastructure/Controllers/ImageController.cs` — create (move) — namespace `NextStep.Infrastructure.Controllers`
- `NextStep.Infrastructure/Controllers/PaymentController.cs` — create (move) — namespace `NextStep.Infrastructure.Controllers`
- `NextStep.Infrastructure/Extensions/ServiceCollectionExtensions.cs` — create — extension methods `AddNextStepCore`, `AddNextStepIdentity`, `AddNextStepInfrastructure`, `AddNextStepRateLimiter`, `AddNextStepHangfire`, `AddNextStepEmail`, `AddNextStepPayments`
- `NextStep.Infrastructure/PlatformMarker.cs` — delete — placeholder z części 01

## Checklist
- [ ] Wykonaj `git mv NextStep.Web/Services NextStep.Infrastructure/Services` (cały folder — 15 plików + podfolderowe Email/ i Payments/)
- [ ] Wykonaj `git mv NextStep.Web/Controllers NextStep.Infrastructure/Controllers` (cały folder — 4 pliki)
- [ ] Wykonaj `git mv NextStep.Web/Infrastructure/RateLimiting NextStep.Infrastructure/RateLimiting`
- [ ] Wykonaj `git mv NextStep.Web/Infrastructure/Hangfire NextStep.Infrastructure/Hangfire`
- [ ] Pojedyncze pliki z `NextStep.Web/Infrastructure/`: `git mv NextStep.Web/Infrastructure/ArticleAssetService.cs NextStep.Infrastructure/ArticleAssetService.cs` — i analogicznie dla `IArticleAssetService.cs`, `ProductAssetService.cs`, `IProductAssetService.cs`, `FileStorageOptions.cs`, `FileUploadService.cs`, `ImageResizeService.cs`, `OrphanFileScanner.cs`, `IOrphanFileScanner.cs`, `OrphanFileSweepService.cs`, `ProductFilePathResolver.cs`, `WwwrootPaths.cs`
- [ ] Po przeniesieniu sprawdź czy `NextStep.Web/Infrastructure/` jest pusty — jeśli tak, `rmdir NextStep.Web/Infrastructure`
- [ ] We wszystkich `.cs` plikach w `NextStep.Infrastructure/` podmień namespace: `namespace DocumentShop.Web.Services` → `namespace NextStep.Infrastructure.Services`, `namespace DocumentShop.Web.Services.Email` → `namespace NextStep.Infrastructure.Services.Email`, `namespace DocumentShop.Web.Services.Payments` → `namespace NextStep.Infrastructure.Services.Payments`, `namespace DocumentShop.Web.Infrastructure` → `namespace NextStep.Infrastructure`, `namespace DocumentShop.Web.Infrastructure.RateLimiting` → `namespace NextStep.Infrastructure.RateLimiting`, `namespace DocumentShop.Web.Infrastructure.Hangfire` → `namespace NextStep.Infrastructure.Hangfire`, `namespace DocumentShop.Web.Controllers` → `namespace NextStep.Infrastructure.Controllers`
- [ ] We wszystkich plikach Services/Infrastructure podmień using-i: `using DocumentShop.Web.Data;` → `using NextStep.Core.Data;`, `using DocumentShop.Web.Data.Entities;` → `using NextStep.Core.Data.Entities;`, `using DocumentShop.Web.Common;` → `using NextStep.Core.Common;`, `using DocumentShop.Web.Components.Admin.Models;` → `using NextStep.Core.Models;`, `using DocumentShop.Web.Infrastructure;` → `using NextStep.Infrastructure;`
- [ ] Utwórz `NextStep.Infrastructure/Extensions/ServiceCollectionExtensions.cs` z klasą `public static class NextStepServiceCollectionExtensions` i metodami:
  - [ ] `public static IServiceCollection AddNextStepCore(this IServiceCollection services, string connectionString)` — rejestruje `AddDbContextFactory<ApplicationDbContext>(opt => opt.UseNpgsql(connectionString))` + scoped wrapper `AddScoped<ApplicationDbContext>(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext())` + `AddDatabaseDeveloperPageExceptionFilter()`
  - [ ] `public static IServiceCollection AddNextStepIdentity(this IServiceCollection services)` — rejestruje `AddIdentityCore<ApplicationUser>` z opcjami `SignIn.RequireConfirmedAccount=true`, `Stores.SchemaVersion=IdentitySchemaVersions.Version3`, `.AddRoles<IdentityRole>()`, `.AddEntityFrameworkStores<ApplicationDbContext>()`, `.AddSignInManager()`, `.AddDefaultTokenProviders()` + `AddAuthorization(options => options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin")))`
  - [ ] `public static IServiceCollection AddNextStepInfrastructure(this IServiceCollection services, IConfiguration config)` — rejestruje wszystkie serwisy z odpowiednimi lifetime jak w obecnym `Program.cs`: `AddScoped<IArticleService, ArticleService>()`, `AddScoped<IAdminArticleService, AdminArticleService>()`, `AddScoped<IArticleCommentService, ArticleCommentService>()`, `AddScoped<IProductService, ProductService>()`, `AddScoped<ICategoryService, CategoryService>()`, `AddScoped<IArticleCategoryService, ArticleCategoryService>()`, `AddScoped<ICartService, CartService>()`, `AddScoped<CartCookieWriter>()`, `AddScoped<IOrderService, OrderService>()`, `AddScoped<ISlugService, SlugService>()`, `AddSingleton<IHtmlSanitizationService, HtmlSanitizationService>()`, `Configure<FileStorageOptions>(config.GetSection("FileStorage"))`, `AddSingleton<IProductFilePathResolver, ProductFilePathResolver>()`, `AddSingleton<IFileUploadService, FileUploadService>()`, `AddScoped<IImageResizeService, ImageResizeService>()`, `AddScoped<IArticleAssetService, ArticleAssetService>()`, `AddScoped<IProductAssetService, ProductAssetService>()`, `AddScoped<IOrphanFileScanner, OrphanFileScanner>()`, `AddHostedService<OrphanFileSweepService>()`, `AddScoped<IFileDeliveryService, FileDeliveryService>()`, `AddHttpContextAccessor()`
  - [ ] `public static IServiceCollection AddNextStepRateLimiter(this IServiceCollection services, IConfiguration config)` — rejestruje `AddOptions<RateLimitingOptions>().Bind(config.GetSection(RateLimitingOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart()` + `Configure<ForwardedHeadersOptions>(...)` + `AddSingleton<IRateLimitPartitionResolver, RateLimitPartitionResolver>()` + `AddSingleton<IRateLimiterGate, RateLimiterGate>()` + `AddDocumentShopRateLimiter()` (zmień nazwę extension method na `AddNextStepRateLimiterPolicies()` w `RateLimiterServiceCollectionExtensions.cs`)
  - [ ] `public static IServiceCollection AddNextStepHangfire(this IServiceCollection services, string connectionString)` — rejestruje `AddHangfire(cfg => cfg.UsePostgreSqlStorage(opts => opts.UseNpgsqlConnection(connectionString)))` + `AddHangfireServer()`
  - [ ] `public static IServiceCollection AddNextStepEmail(this IServiceCollection services, IConfiguration config)` — rejestruje `Configure<EmailSettings>(config.GetSection("Email"))` + `AddScoped<IEmailSender, SmtpEmailSender>()` + `AddSingleton<IEmailAssetProvider, EmailAssetProvider>()` + `AddScoped<IEmailService, EmailService>()` + `AddScoped<IEmailSender<ApplicationUser>, IdentityEmailSender>()` (IdentityEmailSender żyje w Shared.UI po części 04 — `using NextStep.Shared.UI.Components.Account;`)
  - [ ] `public static IServiceCollection AddNextStepPayments(this IServiceCollection services)` — rejestruje `AddScoped<IPaymentService, MockPaymentService>()`
- [ ] W `NextStep.Infrastructure/RateLimiting/RateLimiterServiceCollectionExtensions.cs` zmień nazwę publicznej metody `AddDocumentShopRateLimiter` na `AddNextStepRateLimiterPolicies` i wywołaj ją z `AddNextStepRateLimiter` w `ServiceCollectionExtensions.cs`
- [ ] W controllers (`CartController.cs`, `DownloadController.cs`, `ImageController.cs`, `PaymentController.cs`) sprawdź `using DocumentShop.Web.*` i zaktualizuj na nowe namespace'y; również sprawdź czy nie używają typów z `Components/Shop/` (sprzężenie warstw) — jeśli tak, wynieś użycia (np. ViewModele) do DTO w `NextStep.Core/Common/`
- [ ] Sprawdź `OrderService.cs` — czy używa `IdentityEmailSender` lub typów z `Components/Account/` Web — jeśli tak, wprowadź interfejs `IIdentityEmailDispatcher` w `NextStep.Infrastructure.Services.Email` żeby zerwać zależność cykliczną Infrastructure → Shared.UI (Shared.UI implementuje interfejs, Infrastructure go używa)
- [ ] Sprawdź czy `EmailService.cs` lub `OrderService.cs` korzysta z `Components/Shop/MockEmailDialog.razor` lub innego UI — jeśli tak, ten przepływ musi być reorganizowany (jest tylko UI dialog w Web, więc raczej nie powinno występować)
- [ ] Sprawdź `Components/Shop/MockEmailDialog.razor` i `MockPaymentService.cs` — jeśli MockPayment pokazuje dialog, prawdopodobnie używa `IDialogService` lub callback do UI. Cienkie sprzężenie — zachować kontrakt eventu (Action/Func) w Infrastructure; faktyczny dialog renderowany w Web
- [ ] Usuń plik placeholder `NextStep.Infrastructure/PlatformMarker.cs` z części 01
- [ ] Wykonaj `dotnet build NextStep.Infrastructure/NextStep.Infrastructure.csproj` — musi przejść z 0 errors (samodzielnie, z zależnością tylko od Core)
- [ ] Wykonaj `dotnet build NextStep.sln` — błędy w `NextStep.Web` są oczekiwane (Program.cs i Components/ jeszcze nie zaktualizowane); zweryfikuj że błędy są w `Program.cs` / `Components/Pages/` / `Components/Shop/` — to znak że części 04-05 są przed nami

## Compliance
Coding standards §Service layer (każdy serwis zachowuje swój interface + lifetime) · Coding standards §DbContext in services — IDbContextFactory pattern (bez zmian) · Coding standards §External dependencies behind interfaces (wszystkie integracje już za interfejsami `IEmailService`, `IPaymentService`, `IFileDeliveryService` — zachowane) · Coding standards §Return `Result<T>` from service methods (bez zmian) · `feedback_question_spec_di_lifetimes.md` — jeśli przy migracji któreś lifetime wygląda nieoptymalnie, sygnalizuj zanim zmienisz
