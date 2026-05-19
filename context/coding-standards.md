# Coding Standards

These conventions apply to **all newly created files**. Existing files are not required to be refactored unless touched as part of a feature.

## Platform library hierarchy

After the `extract-platform-libraries` refactor the solution is split into 4 projects + 1 test project. **Every new file must be placed in the correct project** — wrong placement breaks reusability across consumer projects (sklep + blog).

### Projects and their roles

| Project | SDK | Role | Contains |
|---------|-----|------|----------|
| `Logopedia.Core` | `Microsoft.NET.Sdk` + `FrameworkReference Microsoft.AspNetCore.App` | Domain model — bez logiki, bez I/O | Encje EF (`Data/Entities/*`), `ApplicationDbContext`, `ApplicationUser`, migracje, `Common/` (Result, DTO, PagedResult), `Models/` (request/form models) |
| `Logopedia.Infrastructure` | `Microsoft.NET.Sdk` + `FrameworkReference Microsoft.AspNetCore.App` | Logika biznesowa + integracje | `Services/*`, `Controllers/*`, Email/Payments/RateLimiting/Hangfire/FileUpload/ImageResize/Asset services, extension methods `AddLogopedia*` |
| `Logopedia.Shared.UI` | `Microsoft.NET.Sdk.Razor` (RazorClassLibrary) | Reużywalne Blazor UI | Layouty (MainLayout, NavMenu, SiteHeader, SiteFooter), Identity Account pages, panel `/admin/*`, dialogs, RichTextEditor, ImageUpload, `ArticleComments` itd. + statyki `wwwroot/` |
| `Logopedia.Web` | `Microsoft.NET.Sdk.Web` | Konkretny konsument (brand) | Tylko strony brand-specific (`Components/Pages/*` z marketingowym copy), `Components/Shop/*`, `Data/Seed/DataSeeder.cs`, brand `wwwroot/` (logo, hero gradients), `Program.cs` bootstrap przez `AddLogopedia*` |
| `Logopedia.Tests` | `Microsoft.NET.Sdk` | xUnit testy serwisów + domain | Wszystkie testy platformowe i brand |

### Reference graph — kierunek zależności

```
Logopedia.Core            ──┐
  ↑                        │ (Logopedia.Core nigdy nie referuje nic poza frameworkiem)
Logopedia.Infrastructure  ──┘
  ↑                          (Logopedia.Infrastructure referuje tylko Core)
Logopedia.Shared.UI       ──┐
  ↑                        │ (Shared.UI referuje Core + Infrastructure)
Logopedia.Web             ──┘ (Web referuje wszystko)
```

**Reguły niezmienne**:
- `Logopedia.Core` **nie** referuje żadnego z pozostałych projektów platformy
- `Logopedia.Infrastructure` **nie** referuje `Logopedia.Shared.UI` ani `Logopedia.Web` (jeśli serwis potrzebuje UI callback, definiuj interfejs w Infrastructure, implementuj go w Shared.UI/Web)
- `Logopedia.Shared.UI` **nie** referuje `Logopedia.Web` (Shared.UI musi działać samodzielnie z mock-danymi)
- `Logopedia.Web` może referować wszystkie 3 biblioteki

Każdy ProjectReference w przeciwnym kierunku = błąd, do odrzucenia w review.

### Decision table — "Dodaję X, gdzie idzie?"

| Typ zmiany | Projekt | Folder |
|------------|---------|--------|
| Nowa encja EF | `Logopedia.Core` | `Data/Entities/` |
| Migracja EF | `Logopedia.Core` | `Data/Migrations/` (komenda: `dotnet ef migrations add <Name> --project Logopedia.Core --startup-project Logopedia.Web`) |
| Nowy `DbSet<>` lub fluent config | `Logopedia.Core` | `Data/ApplicationDbContext.cs` |
| Nowy DTO / ViewModel / form model | `Logopedia.Core` | `Common/` (DTO) lub `Models/` (form-bound) |
| Nowy serwis domeny (`XyzService` + `IXyzService`) | `Logopedia.Infrastructure` | `Services/` |
| Nowy integracyjny adapter (HTTP, SMTP, payment gateway) | `Logopedia.Infrastructure` | `Services/<Domain>/` (np. `Services/Payments/`) lub root `Infrastructure/` |
| Nowy Hangfire job | `Logopedia.Infrastructure` | `Hangfire/` |
| Nowy controller API (`/api/...`) | `Logopedia.Infrastructure` | `Controllers/` — wymagany `AddApplicationPart` w Web's `Program.cs` |
| Nowy reużywalny komponent Blazor (admin CRUD shell, layout, login form, listingi) | `Logopedia.Shared.UI` | `Components/Admin/` lub `Components/Shared/` lub `Components/Layout/` |
| Nowa strona brand-specific (Home, Blog, ProductDetail z marketingowym copy) | `Logopedia.Web` | `Components/Pages/` |
| Nowa strona koszyka/checkout zawierająca brand copy | `Logopedia.Web` | `Components/Shop/` |
| Seed danych | `Logopedia.Web` | `Data/Seed/` (każdy konsument ma własny seed) |
| Sekcja `appsettings` | `Logopedia.Web/appsettings.json` | POCO `XOptions` mieszka w `Logopedia.Infrastructure` lub `Logopedia.Core`, sekcja JSON tylko w Web |
| Test xUnit | `Logopedia.Tests` | Folder mirroruje strukturę projektu testowanego |

### Heurystyka brand-specific vs reusable

Komponent jest **brand-specific** (→ `Logopedia.Web`) jeśli spełnia którykolwiek warunek:
- Zawiera marketingowy copy w polskim (slogan, treść hero, opisy oferty)
- Używa brand-specific gradientów / kolorów / ikonek wprost w markupie (poza CSS custom properties z `app.css`)
- Renderuje konkretne dane brandowe (np. listę nazw konspektów piłkarskich, listę usług trenera)
- Linkuje do konkretnych route'ów brandowych jako stała (np. `/motor-tests`)

Komponent jest **reusable** (→ `Logopedia.Shared.UI`) jeśli:
- Pobiera dane przez `[Parameter]` (nie ma stałych danych w kodzie)
- Branding pochodzi z `_content/Logopedia.Shared.UI/app.css` lub CSS custom properties (`--brand-accent`)
- Logika kontroli (uprawnienia, walidacje, lifecycle) jest niezależna od konkretnego brandu

**Wątpliwości** → trzymaj w `Logopedia.Web` (przeniesienie do Shared.UI później jest tańsze niż wyciąganie brand-leaków z Shared.UI).

### Namespace mapping

| Klasa typu | Namespace prefix |
|------------|------------------|
| Encja, DbContext, ApplicationUser | `Logopedia.Core.Data` lub `Logopedia.Core.Data.Entities` |
| Migracja EF | `Logopedia.Core.Data.Migrations` |
| Result, DTO, PagedResult | `Logopedia.Core.Common` |
| Form model | `Logopedia.Core.Models` |
| Serwis domeny | `Logopedia.Infrastructure.Services` |
| Email/Payments integracja | `Logopedia.Infrastructure.Services.Email` / `Services.Payments` |
| RateLimiting / Hangfire / FileUpload | `Logopedia.Infrastructure.RateLimiting` / `Hangfire` (lub root `Logopedia.Infrastructure`) |
| Controller API | `Logopedia.Infrastructure.Controllers` |
| Reusable komponent | `Logopedia.Shared.UI.Components.<Folder>` |
| Brand strona | `Logopedia.Web.Components.Pages` / `Components.Shop` |

`namespace` w pliku **musi** odpowiadać folderowi w obrębie projektu (zgodnie z `<RootNamespace>` w csproj). Niezgodność = błąd compile-time z file-scoped namespaces od .NET 6+.

### DI registration — extension methods only

Nowy serwis w `Logopedia.Infrastructure` rejestruje się **wyłącznie** w odpowiedniej metodzie w `Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` — nigdy bezpośrednio w `Logopedia.Web/Program.cs`.

```csharp
// ✅ Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs
public static IServiceCollection AddLogopediaInfrastructure(this IServiceCollection services, IConfiguration config)
{
    services.AddScoped<IProductService, ProductService>();
    services.AddScoped<INewlyAddedService, NewlyAddedService>();  // ← dodajesz tu
    // …
    return services;
}
```

```csharp
// ❌ Logopedia.Web/Program.cs — nie dodawaj tutaj rejestracji serwisów platformowych
builder.Services.AddScoped<INewlyAddedService, NewlyAddedService>();  // nope
```

Jeśli serwis jest brand-specific (działa tylko z danymi konkretnego konsumenta — np. `FootballPlanRecommendationService`), rejestracja idzie do `Program.cs` Web bezpośrednio. Linia kategorii: czy ten serwis miałby sens w drugim projekcie Logopedia?

#### Mapowanie domeny → extension method

| Domena | Extension method |
|--------|------------------|
| EF Core + DbContext factory + scoped wrapper | `AddLogopediaCore(connectionString)` |
| ASP.NET Identity (role Admin/Customer, policy "AdminOnly") | `AddLogopediaIdentity()` |
| Wszystkie `IXyzService` z `Services/` + asset services + `HttpContextAccessor` + `OrphanFileSweepService` | `AddLogopediaInfrastructure(config)` |
| RateLimiter (`RateLimitingOptions`, partition resolver, policies, ForwardedHeaders) | `AddLogopediaRateLimiter(config)` |
| Hangfire + Hangfire.PostgreSql | `AddLogopediaHangfire(connectionString)` |
| `SmtpEmailSender`, `EmailService`, `IdentityEmailSender`, `EmailAssetProvider` | `AddLogopediaEmail(config)` |
| `IPaymentService` (Mock w dev, PayU w prod) | `AddLogopediaPayments()` |

### EF Core migrations po refactorze

```bash
# Dodanie migracji
dotnet ef migrations add <Name> --project Logopedia.Core --startup-project Logopedia.Web

# Apply migracji
dotnet ef database update --project Logopedia.Core --startup-project Logopedia.Web

# Lista migracji
dotnet ef migrations list --project Logopedia.Core --startup-project Logopedia.Web
```

`--project` wskazuje gdzie ŻYJĄ migracje (Core), `--startup-project` wskazuje gdzie żyje `Program.cs` + connection string (Web). Pomięcie któregoś = `Unable to create a 'DbContext'`.

### Statyki Razor Class Library

`Logopedia.Shared.UI/wwwroot/app.css` jest dostępne pod `_content/Logopedia.Shared.UI/app.css` w runtime — link w `Logopedia.Web/Components/App.razor`:

```html
<link rel="stylesheet" href="_content/Logopedia.Shared.UI/app.css" />
<link rel="stylesheet" href="brand.css" />   <!-- brand overrides z Logopedia.Web/wwwroot -->
```

Skrypty z RCL referuj analogicznie: `<script src="_content/Logopedia.Shared.UI/js/foo.js"></script>`.

### Routing — Components/Account/* i Components/Admin/* z RCL

Aby router `Logopedia.Web/Components/Routes.razor` znalazł strony `@page "/Account/Login"` i `@page "/admin/products"` zdefiniowane w RCL, dodaj `AdditionalAssemblies` do `<Router>`:

```razor
<Router AppAssembly="typeof(Program).Assembly"
        AdditionalAssemblies="new[] { typeof(Logopedia.Shared.UI.Components.Layout.MainLayout).Assembly }">
    …
</Router>
```

Bez tego strony z RCL zwracają 404.

### Controllers z `Logopedia.Infrastructure`

Kontrolery żyją w innym assembly niż Web — wymagana rejestracja Application Part w `Program.cs`:

```csharp
builder.Services.AddControllersWithViews()
    .AddApplicationPart(typeof(Logopedia.Infrastructure.Controllers.PaymentController).Assembly);
```

Pomięcie = routing nie znajdzie `[Route("api/...")]` w kontrolerach z Infrastructure.

### `Program.cs` Web — wzorzec docelowy

```csharp
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddControllersWithViews()
    .AddApplicationPart(typeof(Logopedia.Infrastructure.Controllers.PaymentController).Assembly);

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();
builder.Services.AddAuthentication(o => { … }).AddIdentityCookies();

builder.Services.AddLogopediaCore(connectionString);
builder.Services.AddLogopediaIdentity();
builder.Services.AddLogopediaInfrastructure(builder.Configuration);
builder.Services.AddLogopediaRateLimiter(builder.Configuration);
builder.Services.AddLogopediaHangfire(connectionString);
builder.Services.AddLogopediaEmail(builder.Configuration);
builder.Services.AddLogopediaPayments();
builder.Services.AddMudServices(…);

// Web-only / brand-only registrations (np. specyficzny seeder, brand recommender)
builder.Services.AddScoped<IFootballSeasonPlanner, FootballSeasonPlanner>();
```

Jakikolwiek `services.AddScoped<IXyzService, XyzService>()` pochodzący z `Logopedia.Infrastructure` poza extension method = wskazówka, że metoda extension powinna być uzupełniona, nie `Program.cs`.

### Forbidden patterns

| Wzorzec | Dlaczego źle |
|---------|--------------|
| Klasa w `Logopedia.Core` używa `Microsoft.AspNetCore.Mvc.Controller` lub `Microsoft.AspNetCore.Components.ComponentBase` | Core jest domain-only, bez UI i bez HTTP |
| `Logopedia.Infrastructure` referuje `Logopedia.Web` | Cykl — Web używa Infrastructure, nie odwrotnie |
| `.razor` plik w `Logopedia.Core` lub `Logopedia.Infrastructure` | UI należy do `Logopedia.Shared.UI` lub `Logopedia.Web` |
| Rejestracja `AddScoped<I…, …>()` dla serwisu platformowego w `Logopedia.Web/Program.cs` | Powinna być w `AddLogopediaInfrastructure` extension method |
| Brand-specific copy / route hardcoded w `Logopedia.Shared.UI` | Łamie reużywalność — drugi konsument dostanie cudze marketingowe teksty |
| Brand-specific encja (np. `FootballMatch`) w `Logopedia.Core` | Core trzyma tylko encje generyczne (Product/Article/Order/…); brand entities idą do `Logopedia.Web/Data/Entities/` |
| `using DocumentShop.*` w nowym pliku | Wszystkie nowe pliki używają namespace'ów `Logopedia.*` |

### Brand-extension w konsumencie

Jeśli konkretny konsument Logopedia potrzebuje dodatkowej encji (np. `FootballMatch` tylko w jednym projekcie):

1. Encja → `Logopedia.Web/Data/Entities/FootballMatch.cs` (namespace `Logopedia.Web.Data.Entities`)
2. Konfiguracja w `OnModelCreating` → `Logopedia.Web/Data/ConsumerModelConfiguration.cs` + wywołanie w extension method `OnConsumerModelCreating(builder)` zarejestrowanym przez consumer's `ApplicationDbContext` override (lub partial class)
3. Migracje konsumenta są dodawane do `Logopedia.Web/Data/Migrations/` (osobno od platformowych) — wymaga osobnego `DbContext` lub second migrations assembly: `options.UseNpgsql(cs, b => b.MigrationsAssembly("Logopedia.Web"))`
4. Serwis konsumenta → `Logopedia.Web/Services/FootballSeasonService.cs` + rejestracja w `Program.cs` (nie w extension method bibliotek)

---

## Blazor component structure

Every Blazor component is split into three files:

| File | Purpose |
|------|---------|
| `ComponentName.razor` | Template only — HTML markup, MudBlazor components, data bindings |
| `ComponentName.razor.cs` | Code-behind — `partial class`, DI, lifecycle methods, event handlers |
| `ComponentName.razor.css` | Scoped CSS — component-specific styles |

### `.razor` — template rules
- No `@code { }` blocks.
- No `@inject` directives — all injections live in the code-behind.
- No business logic — only bindings, conditionals, and loops driven by properties/methods exposed by the code-behind.

### `.razor.cs` — code-behind rules
- Declare as `public partial class ComponentName : ComponentBase`.
- All `[Inject]` attributes go here, never in `.razor`.
- Keep lifecycle methods (`OnInitializedAsync`, `OnParametersSetAsync`, etc.) here.
- Event handlers (button clicks, form submits) belong here.
- Do not call EF Core, HttpClient, or any external library directly — delegate to a service.

### `.razor.css`
- Scoped styles only.
- Kept separate as today; no inline `style=` attributes for non-trivial styling.

---

## Rendering modes

| Component location | Rendering mode | How to declare |
|-------------------|---------------|----------------|
| `Components/Pages/` — public pages (Home, Blog, ProductDetail, ArticleDetail) | SSR | omit `@rendermode` |
| `Components/Admin/` — all admin components | Interactive Server | `@rendermode InteractiveServer` | each component containst <AdminProviders/> at the top
| `Components/Shop/` — cart, checkout, order confirmation | Interactive Server | `@rendermode InteractiveServer` |

Rules:
- Admin components **must** declare `@rendermode InteractiveServer` — they are never SSR.
- Never use `InteractiveWebAssembly` — no WASM deployment target.
- SSR components must not use event handlers (`@onclick`, `@oninput`, etc.) — route interactions through SSR forms instead.

---

## SSR forms

SSR (non-interactive) forms must use the `MudBlazor.StaticInput` variants. Standard MudBlazor components (`MudTextField`, `MudCheckBox`) do **not** support SSR form binding and must not be used.

### `.razor` — form markup

```razor
<EditForm Model="Input" method="post" OnValidSubmit="HandleSubmit" FormName="myForm">
    <DataAnnotationsValidator />

    <MudStaticTextField Label="Email" @bind-Value="Input.Email" For="() => Input.Email"
                        InputType="InputType.Email" Variant="Variant.Outlined" Class="mb-3" />

    <MudStaticTextField Label="Hasło" @bind-Value="Input.Password" For="() => Input.Password"
                        InputType="InputType.Password" Variant="Variant.Outlined" Class="mb-3" />

    <MudStaticCheckBox Label="Zapamiętaj mnie" @bind-Value="Input.RememberMe" Class="mb-4" />

    <MudButton Variant="Variant.Filled" Color="Color.Primary" FullWidth="true"
               ButtonType="ButtonType.Submit">
        Wyślij
    </MudButton>
</EditForm>
```

Rules:
- Always `Model="Input"` (the bound model property) — never `EditContext`.
- `method="post"` and `FormName` are required for SSR POST handling.
- Use `MudStaticTextField` and `MudStaticCheckBox` (from `MudBlazor.StaticInput`) — not `MudTextField` / `MudCheckBox`.
- Provide `For="() => Input.Property"` on every field so validation messages render correctly.

### `.razor.cs` — InputModel binding

The `InputModel` property **must** carry `[SupplyParameterFromForm(FormName = "...")]` with a value that exactly matches the `FormName` on `EditForm`. The property must use a `null!` placeholder + initialization in `OnInitialized`, **not** an inline `= new()` initializer:

```csharp
[SupplyParameterFromForm(FormName = "myForm")]
private InputModel Input { get; set; } = null!;

protected override void OnInitialized() => Input ??= new();

private sealed class InputModel
{
    [Required(ErrorMessage = "Pole jest wymagane.")]
    [EmailAddress(ErrorMessage = "Nieprawidłowy format adresu e-mail.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Hasło jest wymagane.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public bool RememberMe { get; set; }
}
```

- `FormName` on `[SupplyParameterFromForm]` and on `<EditForm>` must be **identical**.
- Mismatched names silently break form submission (posted values are not bound).
- **Never** use `= new()` on a `[SupplyParameterFromForm]` property — triggers warning **BL0008** ("Property has [SupplyParameterFromForm] and a property initializer. This can be overwritten with null during form posts."). The form-post pipeline assigns `null` to the property before binding, then assigns the bound model — an inline initializer is wiped out and never wins. Use the `null!` + `Input ??= new()` pattern instead.

---

## MudBlazor 9 component API — parameter pitfalls

MudBlazor 9.x renamed or removed several parameters from earlier versions. Each of the patterns below triggers the **MUD0002** analyzer ("Illegal Attribute … using pattern 'LowerCase'") and the attribute does nothing at runtime. Build must stay at **0 warnings** — if MUD0002 fires, fix it using the table below before merging.

| Wrong (silently dead in v9.4) | Correct in v9.4 | Why |
|-------------------------------|-----------------|-----|
| `<MudFileUpload>` with implicit child `<MudButton Slot="Trigger">` | `<CustomContent>` render fragment + `OnClick="@(() => context.OpenFilePickerAsync())"` | `MudFileUpload` no longer has `ChildContent`/`ActivatorContent` — the v9 hook is `CustomContent` (RenderFragment<MudFileUpload<T>>). `Slot` is not a MudButton parameter at all. |
| `<MudStack Direction="Row">` | `<MudStack Row="true">` (or just `Row`) | `Direction` was replaced by the boolean `Row` parameter in v9. |
| `<MudGrid AlignItems="AlignItems.Center">` | `<MudGrid Class="align-center">` (or `align-stretch`, `align-start`, `align-end`, `align-baseline`) | `AlignItems` is not a `MudGrid` parameter in v9 — only `Spacing`, `Justify`, `Class`, `Style`. Use the MudBlazor flex helper class instead (defined in `MudBlazor.min.css`). |
| `<MudIconButton Title="...">` | Wrap in `<MudTooltip Text="...">` + use `aria-label="..."` on the button | `Title` (PascalCase) is parsed as a parameter, but `MudIconButton` has no `Title` parameter. For tooltip behavior wrap in `MudTooltip`; for screen-reader text use `aria-label`. |

### Custom trigger for MudFileUpload — the v9 pattern

```razor
<MudFileUpload T="IBrowserFile" FilesChanged="HandleUpload" Accept="image/*">
    <CustomContent>
        <MudButton Variant="Variant.Outlined"
                   StartIcon="@Icons.Material.Filled.CloudUpload"
                   Disabled="IsUploading"
                   OnClick="@(() => context.OpenFilePickerAsync())">
            Wybierz plik
        </MudButton>
    </CustomContent>
</MudFileUpload>
```

The `context` variable inside `<CustomContent>` is the `MudFileUpload<T>` instance itself — call `context.OpenFilePickerAsync()` from a custom button to open the native picker.

### Verifying a MudBlazor parameter exists

If unsure whether a parameter is supported, do **not** guess from older docs. The current parameter list for any MudBlazor type can be confirmed with reflection against the installed assembly:

```bash
# Replace TYPE_NAME and walk the parameter list
dotnet run --project <tiny-test-app>  # using Assembly.LoadFrom on
# ~/.nuget/packages/mudblazor/<version>/lib/net10.0/MudBlazor.dll
```

A parameter only counts if it's declared with `[Parameter]` on the type or one of its base types (`MudComponentBase`, `MudFormComponent<T,U>`).

---

## MudBlazor utility classes

MudBlazor 9.4.0 (the version used in this project) does **not** define Bootstrap-style utility classes like `w-100`, `h-100`, `m-*`, `p-*`. Adding `Class="w-100"` to a MudComponent silently does nothing — there is no CSS rule attached.

Use MudBlazor's own utility class names instead:

| Wrong (silently dead) | Correct |
|-----------------------|---------|
| `Class="w-100"` | `Class="mud-width-full"` |
| `Class="h-100"` | `Class="mud-height-full"` |

Symptom of using the wrong class: a `MudCard` inside `<MudItem Class="d-flex">` shrinks to its content width when the description is short, because the parent flex row only stretches the cross axis (height). Without a real `width: 100%` rule, the card has nothing forcing it to fill the column.

**Verification**: grep `MudBlazor.min.css` from the NuGet package — only `.mud-width-full` / `.mud-height-full` exist, never `.w-100`. There is no fallback in `wwwroot/app.css`.

Belt-and-suspenders rule for product/blog cards: also add `width: 100%` in the scoped `.razor.css` for the card root class (e.g. `.ds-product-card { width: 100%; }`) so the layout survives even if the utility class is misspelled in markup.

---

## Service layer

All user-facing actions and data access are encapsulated in dedicated service classes:

- `AuthService` — login, logout, register, password management
- `ProductService` — product CRUD, listing, detail fetch
- `OrderService` — order creation, status queries
- `ArticleService` — blog CRUD, slug lookup, view count increment
- `FileDeliveryService` — token generation and file streaming (already exists)
- `PayUService` — PayU API calls and webhook verification (already exists)
- `EmailService` — email sending (already exists)

New platform domains get a corresponding `<Domain>Service.cs` in `Logopedia.Infrastructure/Services/`. Brand-specific domains (rare — most things belong in the platform) live in `Logopedia.Web/Services/`.

Services are registered in `Program.cs` and injected via `[Inject]` in the code-behind.

### Return `Result<T>` from service methods

**All service methods must return `Result<T>` (success with value) or `Result` (success only), never throw exceptions or return null for errors.**

Use the `Result` types defined in `Logopedia.Core/Common/Result.cs`:

```csharp
// Success with value
public async Task<Result<Product>> GetProductByIdAsync(int id)
{
    var product = await _context.Products.FindAsync(id);
    if (product == null)
        return Result<Product>.Failure(ErrorType.NotFound, "Produkt nie znaleziony");
    return Result<Product>.Success(product);
}

// Success without value
public async Task<Result> DeleteProductAsync(int id)
{
    var product = await _context.Products.FindAsync(id);
    if (product == null)
        return Result.Failure(ErrorType.NotFound, "Produkt nie znaleziony");
    _context.Products.Remove(product);
    await _context.SaveChangesAsync();
    return Result.Success();
}

// Validation errors
public Result<Order> CreateOrder(OrderInput input)
{
    var errors = new List<ValidationError>();
    if (input.Quantity <= 0)
        errors.Add(new ValidationError { Field = "Quantity", Message = "Ilość musi być większa od 0" });
    if (errors.Count > 0)
        return Result<Order>.ValidationFailure(errors);
    // ... create and return
}
```

Rules:
- Return `Result<T>` when the method produces a value on success
- Return `Result` when the method only signals success/failure (e.g., Delete, Create without returning the entity)
- Use `Result.Failure(ErrorType, message)` for business logic errors (`NotFound`, `Conflict`, `Unauthorized`, etc.)
- Use `Result.ValidationFailure(errors)` for input validation failures
- Never throw exceptions from service methods for expected errors — let the caller decide how to handle them
- Component code-behind checks `result.IsSuccess` and handles errors via `result.ErrorType` or `result.ValidationErrors`

---

## External dependencies behind interfaces

Every external dependency (HTTP clients, email, file I/O, payment gateway) must be accessed through an interface:

```csharp
// Correct
public interface IEmailService { Task SendAsync(...); }
public class EmailService : IEmailService { ... }

// Wrong — concrete class injected directly into a component
[Inject] EmailService EmailService { get; set; }
```

- Define the interface in the same file as the implementation, or in a dedicated `Interfaces/` folder for shared contracts.
- Register as `services.AddScoped<IEmailService, EmailService>()`.
- Inject the interface, never the concrete class, in components and other services.
- This rule applies to all new services. EF Core's `ApplicationDbContext` must **not** be injected directly into services — use `IDbContextFactory<ApplicationDbContext>` instead (see §DbContext in services below).

---

## DbContext in services — IDbContextFactory pattern

Blazor Server keeps a SignalR circuit alive for the entire user session. A scoped `ApplicationDbContext` lives for the same duration, so when two components run `OnInitializedAsync` in parallel (e.g. `Home` + `PolecaneKonspekty`), they share the same context instance and trigger:

> `InvalidOperationException: A second operation was started on this context instance before a previous operation completed`

**Rule**: All services must inject `IDbContextFactory<ApplicationDbContext>` and create a fresh, isolated context per method call using `await using var db = await _factory.CreateDbContextAsync();`.

```csharp
// ✅ Correct
public class ProductService : IProductService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;

    public ProductService(IDbContextFactory<ApplicationDbContext> factory)
        => _factory = factory;

    public async Task<Result<Product>> GetByIdAsync(int id)
    {
        await using var db = await _factory.CreateDbContextAsync();
        var product = await db.Products.FindAsync(id);
        if (product == null)
            return Result<Product>.Failure(ErrorType.NotFound, "Produkt nie znaleziony");
        return Result<Product>.Success(product);
    }
}

// ❌ Wrong — shared scoped context causes concurrency errors in Blazor Server
public class ProductService : IProductService
{
    private readonly ApplicationDbContext _db;
    public ProductService(ApplicationDbContext db) => _db = db;
}
```

### Registration in Program.cs

```csharp
// Factory — replaces AddDbContext
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// Scoped wrapper so Identity (EntityFrameworkStores) still gets a scoped instance
builder.Services.AddScoped<ApplicationDbContext>(sp =>
    sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
```

Rules:
- Use `AddDbContextFactory`, **not** `AddDbContext`.
- Add the scoped wrapper immediately after — Identity requires a scoped `ApplicationDbContext`.
- Service DI lifetime stays `AddScoped`; the factory handles context freshness per operation.

### Tests

Create a `TestDbContextFactory` helper so unit tests can pass a factory instead of a bare context:

```csharp
// Logopedia.Tests/Helpers/TestDbContextFactory.cs
public sealed class TestDbContextFactory(DbContextOptions<ApplicationDbContext> options)
    : IDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext() => new(options);
}
```

Use it in test constructors:

```csharp
var factory = new TestDbContextFactory(options);
var service = new ProductService(factory);
```

---

## Dependency injection placement

```csharp
// ComponentName.razor.cs
public partial class ComponentName : ComponentBase
{
    [Inject] private IProductService ProductService { get; set; } = default!;
    [Inject] private NavigationManager Nav { get; set; } = default!;
}
```

- Use `[Inject]` attribute, not constructor injection, for Blazor components.
- Services used by other services use constructor injection.
- Mark injected properties `private` unless a subcomponent needs access.

---

## Naming conventions

| Artifact | Convention | Example |
|----------|-----------|---------|
| Interface | `I` prefix + PascalCase | `IProductService` |
| Service class | PascalCase + `Service` suffix | `ProductService` |
| Code-behind class | Same name as component | `ProductDetail` |
| Event handlers | `On` + action | `OnAddToCartClick` |
| Async methods | `Async` suffix | `LoadProductsAsync` |

### File names

All file names (`.razor`, `.razor.cs`, `.razor.css`, `.cs`, migrations, etc.) must be in **English**.
Polish names are not permitted in newly created files — even when the UI text is in Polish.

| Wrong | Correct |
|-------|---------|
| `Koszyk.razor` | `Cart.razor` |
| `PolecaneKonspekty.razor` | `FeaturedTrainingPlans.razor` |
| `DodajProdukt.razor` | `AddProduct.razor` |

> This rule applies to **new files only**. Existing Polish-named files are not required to be renamed unless touched as part of a deliberate rename task.

---

## Build hygiene — zero warnings

**`dotnet build Logopedia.sln` must finish with `Ostrzeżenia: 0` / `Warnings: 0`.** Warnings are not informational — each one tracked here was an actual bug (broken API, security advisory, or dead markup). When CI surfaces a new warning, fix it before merging; do not silence it with `<NoWarn>` unless the rule is genuinely inapplicable.

Patterns that have bitten the build before and the recipes that prevent them:

| Warning | Trigger | Fix recipe |
|---------|---------|------------|
| **NU1903** | Transitive dependency pulls in `Newtonsoft.Json` < 13.0.1 (Hangfire 1.8.x and Markdig 1.1.3 both bring in 11.0.1) | Pin a direct `<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />` in `Logopedia.Infrastructure.csproj`. NuGet's "highest version wins" rule then overrides the transitive 11.0.1 across the whole graph. |
| **BL0008** | `[SupplyParameterFromForm] Input { get; set; } = new();` with inline `= new()` initializer | Replace the initializer with `= null!;` and add `Input ??= new();` in `OnInitialized`. See §SSR forms. |
| **MUD0002** | Unknown attribute on a MudBlazor component (`Slot`, `Title`, `Direction`, `AlignItems` on `MudGrid`, etc.) | Look up the real v9 API in §"MudBlazor 9 component API — parameter pitfalls" before adding the attribute. The analyzer message ("Illegal Attribute X on Y") names the exact offender — fix it, don't suppress. |

### When adding a new NuGet package

1. Run `dotnet list <Project> package --include-transitive` after `dotnet add package`.
2. If any transitive dep has a known CVE (`NU1903` / `NU1902`), pin a safe version of that transitive package as a direct `PackageReference` in the lowest project in the graph that uses it.
3. Re-run `dotnet build` and confirm `Ostrzeżenia: 0` before committing.

---

## Summary checklist for new files

- [ ] `.razor` contains only markup — no `@code`, no `@inject`
- [ ] `.razor.cs` is a `partial class` with all `[Inject]` and logic
- [ ] No direct calls to EF Core, HttpClient, or external libs from components
- [ ] External dependencies are injected via their interface (`IXxx`)
- [ ] Action logic lives in a `<Domain>Service.cs`, not inline in the component
- [ ] New service has a matching interface registered in `Program.cs`
- [ ] Services inject `IDbContextFactory<ApplicationDbContext>`, not `ApplicationDbContext` directly
- [ ] Every service method opens its own context: `await using var db = await _factory.CreateDbContextAsync();`
- [ ] `Program.cs` uses `AddDbContextFactory` + scoped wrapper (not `AddDbContext`)
- [ ] Service methods return `Result<T>` or `Result`, never throw exceptions for expected errors
- [ ] Component code-behind checks `result.IsSuccess` and handles failures via `result.ErrorType`
- [ ] SSR forms use `MudStaticTextField` / `MudStaticCheckBox`, not `MudTextField` / `MudCheckBox`
- [ ] SSR forms use `EditForm Model="Input"`, not `EditContext`
- [ ] `[SupplyParameterFromForm(FormName = "...")]` on `InputModel` matches `<EditForm FormName="...">`
- [ ] `[SupplyParameterFromForm]` properties use `= null!` + `Input ??= new()` in `OnInitialized` — never `= new()` inline (BL0008)
- [ ] Use `mud-width-full` / `mud-height-full` on MudBlazor components, not `w-100` / `h-100` (the Bootstrap-style classes don't exist in MudBlazor 9.4.0)
- [ ] No `Slot="..."`, `Direction="..."`, `Title="..."` on MudBlazor components, no `AlignItems="..."` on `MudGrid` — see §"MudBlazor 9 component API — parameter pitfalls"
- [ ] Custom `MudFileUpload` trigger uses `<CustomContent>` + `context.OpenFilePickerAsync()`, not the legacy `Slot="Trigger"` pattern
- [ ] `dotnet build Logopedia.sln` reports `Ostrzeżenia: 0` / `Warnings: 0`
