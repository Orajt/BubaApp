# Coding Standards — Quick Reference

**Full docs**: [coding-standards.md](coding-standards.md)

## Blazor Component Structure (3 files)

| File | Contains |
|------|----------|
| `*.razor` | Template only: markup, bindings, loops — no `@code`, no `@inject` |
| `*.razor.cs` | `public partial class X : ComponentBase` — all `[Inject]`, logic, handlers |
| `*.razor.css` | Scoped styles only |

**Rule**: Code-behind does NOT call EF Core/HttpClient directly → delegate to service.

---

## Rendering Modes

| Location | Mode | Declare |
|----------|------|---------|
| `Pages/` | SSR | omit `@rendermode` |
| `Admin/`, `Shop/` | Interactive Server | `@rendermode InteractiveServer` |

**SSR forms**: Use `MudStaticTextField` + `MudStaticCheckBox`, not `MudTextField`.

---

## Dependency Injection

```csharp
// In code-behind only
[Inject] private IProductService ProductService { get; set; } = default!;
```

**Rule**: Inject interfaces, never concrete classes. Services use `IDbContextFactory<ApplicationDbContext>`, not `ApplicationDbContext` directly.

---

## Service Layer

Create `<Domain>Service.cs` for every domain (Auth, Product, Order, Article, etc.):
- Register in `Program.cs`: `services.AddScoped<IDomainService, DomainService>()`
- Call from components via `[Inject] IDomainService Service`
- **Return `Result<T>` (with value) or `Result` (success only)** — never throw exceptions for expected errors
- Use `Result<T>.Success(value)`, `Result.Failure(ErrorType, message)`, or `Result.ValidationFailure(errors)`
- Component checks `if (result.IsSuccess)` and handles `result.ErrorType` / `result.ValidationErrors`

## DbContext in services — IDbContextFactory

Blazor Server runs parallel `OnInitializedAsync` calls in the same circuit — a shared scoped `ApplicationDbContext` will throw a concurrency exception. Always use the factory pattern:

```csharp
// Constructor
public ProductService(IDbContextFactory<ApplicationDbContext> factory) => _factory = factory;

// Every method opens its own context
public async Task<Result<Product>> GetByIdAsync(int id)
{
    await using var db = await _factory.CreateDbContextAsync();
    // ...
}
```

**Program.cs** — use factory + scoped wrapper (Identity needs the scoped instance):

```csharp
builder.Services.AddDbContextFactory<ApplicationDbContext>(options => options.UseNpgsql(conn));
builder.Services.AddScoped<ApplicationDbContext>(sp =>
    sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
```

**Tests** — use `TestDbContextFactory(options)` helper instead of a raw `ApplicationDbContext`.

---

## Naming

| Artifact | Pattern |
|----------|---------|
| Interface | `I` + PascalCase |
| Service | PascalCase + `Service` |
| Event handler | `On` + Action |
| Async method | `Async` suffix |

---

## SSR Forms (EditForm)

```csharp
[SupplyParameterFromForm(FormName = "myForm")]
private InputModel Input { get; set; } = new();

private sealed class InputModel
{
    [Required] public string Email { get; set; } = "";
}
```

**Critical**: `FormName` on `[SupplyParameterFromForm]` must match `<EditForm FormName="...">` exactly.
