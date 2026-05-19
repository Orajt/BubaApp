# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

**Logopedia** — e-commerce + content platform for football coaches and enthusiasts. The offer covers: training scenario packs (konspekty), motor tests, sports equipment, coaching services, and books/e-books. Customers browse the offer, register, purchase digital products, and receive a time-limited download link via email after payment confirmation from PayU.

## Coding standards

**All newly created files must follow the conventions defined in [context/coding-standards.md](context/coding-standards.md).**

Key rules at a glance:
- Blazor components: markup in `.razor`, logic in `.razor.cs` (partial class), scoped styles in `.razor.css`
- All `[Inject]` directives go in `.razor.cs` — never in `.razor`
- No direct calls to EF Core, HttpClient, or external libs from components — always via a service
- External dependencies injected through interfaces (`IEmailService`, `IProductService`, etc.)
- Actions encapsulated in `<Domain>Service.cs` classes registered in `Program.cs`

## UI design instructions

**Every UI change must follow the design system defined in [context/ui-instructions.md](context/ui-instructions.md).**

Key rules at a glance:
- Dark sections color: `#1A2030` (charcoal) — hero, footer, drawer background, newsletter section
- Accent color: `#8CC800` (lime green) — CTAs, prices, badges, accents; text on lime is always `#1A2030`
- Light section background: `#F4F6FA` — alternates with `#FFFFFF` between sections
- AppBar: **white background** (`#FFFFFF`), dark text, `border-bottom: 3px solid #8CC800`
- Hero section: `background: #1A2030`, H1 white weight 800, two buttons (filled lime + outlined white)
- All UI text in **Polish**
- Use `MudTextField Variant="Variant.Outlined"` in all forms
- CTA buttons: `Style="background:#8CC800; color:#1A2030; font-weight:700;"`
- Product grid: `xs=12 sm=6 md=3` (4 columns desktop, as in Home.razor featured section)
- Auth forms: centered `MudCard` max-width 480px
- Errors: `MudAlert Severity="Severity.Error"` — never Bootstrap `.text-danger`
- Section headers: flex row `justify-space-between`, title H2 + "Zobacz wszystkie →" lime link

**Product card structure** (MudCard Elevation=2, class `ds-product-card`):
1. Image div with `background: @product.ImageGradient` — centered MudIcon + category badge (top-right)
2. MudCardContent: H6 title (bold), body2 description, price in H5 lime + star rating caption
3. MudCardActions: full-width "Dodaj do koszyka" lime button with ShoppingCart icon

**Blog card structure** (MudCard Elevation=1, class `ds-blog-card`):
1. Image div with `background: @post.ImageGradient` — centered MudIcon
2. MudCardContent: caption `Category · Date` in lime, H6 title, body2 excerpt
3. MudCardActions: "Czytaj więcej" text button with ArrowForward icon, links to `/blog/{slug}`

**Service card structure** (MudCard Elevation=1, class `ds-service-card`, text-center):
- Centered icon in circle, H6 title, body2 description, "Dowiedz się więcej" text button → service Url

**Trust badge tile** (class `ds-trust-tile`): large lime icon + H6 bold label + body2 subtitle; grid `xs=6 sm=4 md=2`

## Feature workflow

**Every new feature must follow the workflow defined in [skills/feature/single-file-with-test.md](skills/feature/single-file-with-test.md).**

The workflow uses `context/current-feature.md` to track state. Steps in order:

| Command | What happens |
|---------|-------------|
| `/feature load <spec>` | Load feature goals from `context/features/<name>.md` or inline description → sets Status to "Not Started" |
| `/feature start` | Set Status to "In Progress", create & checkout feature branch, implement goals one by one |
| `/feature next-step` | Like `start`, but stays on the current feature branch — for the next step of a multi-step feature |
| `/feature test` | Write xUnit tests for new/modified services and domain logic; run `dotnet test Logopedia.Tests` |
| `/feature review` | Check goals met, code quality, scope creep, test coverage — verdict: ready or needs changes |
| `/feature explain` | List all changed files with 1-2 sentence explanation each |
| `/feature complete-step` | Like `complete`, but only commits on the current branch — no merge to main, no reset. Use to checkpoint one step of a multi-step feature |
| `/feature complete` | Final review → commit → push branch → merge to main → reset `current-feature.md` |

For complex features split across several steps, use `start` once at the very beginning and `complete` only at the very end; in between, cycle `load` → `next-step` → `complete-step` so the whole feature lands on `main` as a single merge.

**Adaptations for this .NET project** (overrides anything in the skill file):
- Tests use **xUnit**, not Vitest
- Run tests with `dotnet test Logopedia.Tests`, not `npm test`
- Test `Services/` and domain logic — do not test Blazor components directly
- Feature branches pushed to GitHub remote (`origin`)

## Licensing constraint

**All libraries and dependencies must be free for commercial use.** Before adding any NuGet package, npm package, or tool, verify its license permits commercial use (MIT, Apache 2.0, BSD, LGPL are generally fine; GPL, SSPL, or "non-commercial only" are not). Check nuget.org or the package's GitHub repo for license details.

## Stack

| Layer | Technology |
|-------|-----------|
| Framework | ASP.NET Core 10 — Blazor Web App |
| Rendering | SSR (public pages, SEO) + Interactive Server (cart, admin) |
| UI | MudBlazor (MIT license) |
| Database | PostgreSQL + Entity Framework Core 9 (code-first migrations) |
| Auth | ASP.NET Core Identity (roles: `Admin`, `Customer`) |
| Payments | PayU REST API v2.1 — manual `HttpClient` integration, no SDK |
| Email | MailKit (MIT license) + Gmail SMTP (App Password) |
| File delivery | Local filesystem, served via controller behind one-time token |
| Hosting | Hetzner CAX11 VPS — systemd + Nginx reverse proxy + Let's Encrypt |

## Platform libraries

The solution is split into 4 projects so the platform (Core/Infrastructure/Shared.UI) can be reused across multiple brand-specific consumer apps:

| Project | Role | Contents |
|---------|------|----------|
| **Logopedia.Core** | Domain | `Data/` (`ApplicationDbContext`, `ApplicationUser`, EF migrations), `Data/Entities/` (15 entities), `Common/` (Result, PagedResult, CartItem, IconCodeHelper, comments DTOs), `Models/` (admin form models). No external services. |
| **Logopedia.Infrastructure** | Services + integrations | `Services/` (Article/Product/Category/Cart/Order/Slug/Html sanitization), `Services/Email/` (MailKit + templates + asset provider), `Services/Payments/` (Mock/PayU), `Controllers/` (Cart/Download/Image/Payment), `Infrastructure/RateLimiting/` + `Infrastructure/Hangfire/`, `Extensions/ServiceCollectionExtensions.cs` (`AddLogopedia*` registration helpers). References Core only. |
| **Logopedia.Shared.UI** | Reusable Blazor (RCL) | `Components/Layout/` (MainLayout/SiteHeader/SiteFooter/NavMenu/ReconnectModal), `Components/Account/` (full ASP.NET Identity UI + helpers), `Components/Admin/` (CRUD + Dialogs + RichTextEditor + ImageUpload), `Components/Shared/` (ArticleComments/ArticleCommentItem/ArticleItem/FeaturedPlans), `wwwroot/app.css` + `wwwroot/js/`, `Extensions/AddLogopediaIdentityEmail()`. References Core + Infrastructure. |
| **Logopedia.Web** | Brand-specific consumer | `Components/Pages/` (brand pages — Home/Products/ProductDetail/Blog/ArticleDetail/Contact/etc.), `Components/Shop/` (Cart/Checkout/OrderConfirmation/MockEmailDialog), `Data/Seed/DataSeeder.cs` (football-specific seed data), `Program.cs` (composition root + middleware pipeline), `wwwroot/` (brand assets — logo PNG, hero images). References all 3 platform libraries. |

When adding code, place it in the lowest project that satisfies the dependency: domain types in Core, services/integrations in Infrastructure, reusable UI in Shared.UI, brand-specific pages and seed data in Web.

## Commands

```bash
# Run locally (hot reload)
dotnet watch --project Logopedia.Web

# Build whole solution
dotnet build Logopedia.sln

# Run tests
dotnet test Logopedia.Tests

# Run single test
dotnet test Logopedia.Tests --filter "FullyQualifiedName~TestClassName.MethodName"

# Add EF Core migration (entities live in Logopedia.Core, runtime starts in Logopedia.Web)
dotnet ef migrations add <MigrationName> --project Logopedia.Core --startup-project Logopedia.Web

# Apply migrations
dotnet ef database update --project Logopedia.Core --startup-project Logopedia.Web

# Add NuGet package — pick the project by responsibility:
#   Logopedia.Core           — entity / EF / domain helpers
#   Logopedia.Infrastructure — services, integrations (HTTP, MailKit, PayU, Hangfire, etc.)
#   Logopedia.Shared.UI      — reusable Blazor components, MudBlazor add-ons
#   Logopedia.Web            — brand-only deps (rare; most additions belong in a platform library)
dotnet add <ProjectName> package <PackageName>
```

## Route map

All routes used in navigation and footer — every route listed here must have a corresponding Blazor page or redirect:

| Route | Page | Notes |
|-------|------|-------|
| `/` | Home.razor | Hero, featured konspekty, services, blog preview, newsletter |
| `/oferta` | Oferta.razor | Product grid — all konspekty with filters |
| `/oferta/{slug}` | ProductDetail.razor | Single product detail + add to cart |
| `/uslugi` | Uslugi.razor | Services listing (non-purchasable) |
| `/blog` | Blog.razor | Article list |
| `/blog/{slug}` | ArticleDetail.razor | Single article |
| `/o-nas` | ONas.razor | About page |
| `/kontakt` | Kontakt.razor | Contact form + contact data |
| `/koszyk` | Shop/Koszyk.razor | Cart (InteractiveServer) |
| `/checkout` | Shop/Checkout.razor | Order summary + PayU redirect (InteractiveServer) |
| `/zamowienie/{id}` | Shop/OrderConfirmation.razor | Post-payment confirmation |
| `/regulamin` | Regulamin.razor | Terms of service |
| `/polityka-prywatnosci` | PolitykaPrywatnosci.razor | Privacy policy |
| `/zwroty` | Zwroty.razor | Returns & complaints |
| `/faq` | Faq.razor | FAQ |
| `/admin` | Admin/* | Admin panel (role: Admin, InteractiveServer) |
| `/Account/Login` | Account/Login | ASP.NET Identity UI |
| `/Account/Register` | Account/Register | ASP.NET Identity UI |
| `/Account/Logout` | Account/Logout | ASP.NET Identity UI |
| `/Account/Manage` | Account/Manage | ASP.NET Identity UI |
| `/download/{token}` | DownloadController | File streaming — not a Blazor page |

## Project structure

```
Logopedia.sln
├── Logopedia.Core/                       # Domain — entities, DbContext, Common, Models
│   ├── Data/
│   │   ├── ApplicationDbContext.cs
│   │   ├── ApplicationUser.cs
│   │   ├── Entities/                   # 15 EF entities (Product, Article, Order, …)
│   │   └── Migrations/                 # 13 EF migrations + ModelSnapshot
│   ├── Common/                         # Result, PagedResult, CartItem, IconCodeHelper, comments DTOs
│   └── Models/                         # Admin form models (CreateProduct/Article/Category, FeaturedArticleOption)
│
├── Logopedia.Infrastructure/             # Services + integrations
│   ├── Services/                       # ArticleService, ProductService, CategoryService, OrderService, …
│   │   ├── Email/                      # IEmailService, SmtpEmailSender, EmailAssetProvider, templates
│   │   └── Payments/                   # IPaymentService, MockPaymentService (PayU integration belongs here)
│   ├── Controllers/                    # Cart / Download / Image / Payment (PayU webhook)
│   ├── Infrastructure/
│   │   ├── RateLimiting/               # 4 named policies + IRateLimiterGate for SignalR
│   │   └── Hangfire/                   # HangfireAdminAuthorizationFilter
│   └── Extensions/                     # AddLogopediaCore/Identity/Infrastructure/RateLimiter/Hangfire/Email/Payments
│
├── Logopedia.Shared.UI/                  # Reusable Blazor (RazorClassLibrary)
│   ├── Components/
│   │   ├── Layout/                     # MainLayout, NavMenu, SiteHeader, SiteFooter, ReconnectModal
│   │   ├── Account/                    # ASP.NET Identity UI (Login/Register/Manage/Passkey/…)
│   │   ├── Admin/                      # AdminProviders, Dashboard, CRUD pages, Dialogs, RichTextEditor, ImageUpload
│   │   └── Shared/                     # ArticleComments, ArticleCommentItem, ArticleItem, FeaturedPlans
│   ├── wwwroot/                        # app.css + js/ — served as `_content/Logopedia.Shared.UI/...`
│   └── Extensions/                     # AddLogopediaIdentityEmail()
│
├── Logopedia.Web/                        # Brand-specific consumer (Logopedia football coaching)
│   ├── Components/
│   │   ├── App.razor, Routes.razor, _Imports.razor
│   │   ├── Pages/                      # Brand pages — Home, Products, ProductDetail, Blog, ArticleDetail, Contact, TooManyRequests, NotFound, …
│   │   └── Shop/                       # Cart, Checkout, OrderConfirmation, MockEmailDialog (InteractiveServer)
│   ├── Data/Seed/DataSeeder.cs         # Football-specific seed data (categories, articles, products)
│   ├── Program.cs                      # Composition root: builds AddLogopedia* + middleware pipeline
│   ├── wwwroot/                        # Brand assets — logo PNG, favicon, hero images
│   ├── AppData/files/                  # Local dev file storage (articles/products uploads)
│   ├── appsettings.json                # ConnectionStrings, PayU, Email, FileStorage, RateLimiting
│   └── Properties/launchSettings.json  # http://localhost:5085 (dev)
│
└── Logopedia.Tests/                      # xUnit tests for Core + Infrastructure services
    ├── Services/                       # ArticleService, ArticleCommentService, …
    ├── Controllers/                    # ImageController
    ├── Infrastructure/                 # RateLimiting, asset services
    └── Helpers/                        # TestDbContextFactory, fakes, TempWebRoot
```

## Key domain concepts

### Entities
- **Product** — konspekt/product for sale. Fields: `Name`, `Description`, `Price` (PLN), `FilePath`, `Category` (badge label), `ImageGradient` (CSS gradient string for card background), `Icon` (MudBlazor icon name), `Rating` (decimal, displayed on card)
- **Service** — coaching service offered (not purchased online). Fields: `Title`, `Description`, `Icon`, `Url` (link to detail page). Displayed as icon cards on `/uslugi` and homepage
- **Order** — links User + Product, holds PayU `orderId`, status (`Pending` → `Completed` → `Cancelled`)
- **Article** — blog post. Fields: `Title`, `ContentMarkdown`, `Slug`, `PublishedDate`, `Category`, `Excerpt`, `ImageGradient`, `Icon`, `IsFeatured`, `ViewCount`
- **FileAccessToken** — GUID token valid 24h, one-to-one with a completed Order
- **NewsletterSubscriber** — stores `Name` + `Email` from homepage newsletter form (no purchase required)

### Purchase flow
1. Checkout creates `Order` (status `Pending`) → calls `POST /api/v2_1/orders` on PayU → redirect to PayU's `redirectUri`
2. PayU POSTs to `/api/payu/notify` → verify SHA-256 signature from `OpenPayu-Signature` header
3. On `COMPLETED` status: set Order to `Completed`, generate `FileAccessToken`, send email with `/download/{token}`
4. `/download/{token}` validates token (exists + not expired + not used), streams file, marks token used

### PayU integration notes
- Base URL sandbox: `https://secure.snd.payu.com` / production: `https://secure.payu.com`
- Auth: OAuth2 client credentials (`/pl/standard/user/oauth/authorize`)
- Webhook: always respond HTTP 200 immediately — process async if needed
- Signature header format: `algorithm=MD5;signature=<hash>` — verify before trusting any notification

### Blazor rendering modes
- Public pages (Home, Blog, ArticleDetail, ProductDetail) → `@rendermode` omitted = **SSR** (SEO-friendly)
- Interactive components (cart, checkout, admin CRUD) → `@rendermode InteractiveServer`
- Never use InteractiveWebAssembly — no WASM deployment target

## Configuration (appsettings)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=documentshop;Username=...;Password=..."
  },
  "PayU": {
    "ClientId": "",
    "ClientSecret": "",
    "MerchantPosId": "",
    "SecondKey": "",
    "BaseUrl": "https://secure.snd.payu.com"
  },
  "Email": {
    "SmtpHost": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "",
    "Password": ""
  },
  "FileStorage": {
    "BasePath": "/var/documentshop/files"
  }
}
```

Secrets go in `appsettings.local.json` (git-ignored) or environment variables — never in committed config files.

## Playwright MCP browser testing

### Dev server

- Local dev URL: **`http://localhost:5085`** — always `http://`, never `https://`. The Playwright MCP browser does not trust the ASP.NET dev cert (`ERR_CERT_AUTHORITY_INVALID`).
- Start the server with:
  ```bash
  dotnet run --project Logopedia.Web --launch-profile http
  ```
  **NEVER use `dotnet watch`** — it consumes inotify instances and fails with `The configured user limit (128) on the number of inotify instances has been reached` on Linux.
- Check if the server is already running before starting it:
  ```bash
  curl -sf -o /dev/null -w "%{http_code}" http://localhost:5085 --max-time 3 || true
  ```
  If the response is `200`–`399`, the server is already up — do not start another instance.
- When starting in background, wait for readiness with a bounded poll:
  ```bash
  until grep -q "Now listening on" <output-file>; do sleep 1; done
  ```
  Cap at ~30s. Stop the background task when done if you started it.

### Logging in via Playwright

1. Navigate to `http://localhost:5085/Account/Login`
2. Run `mcp__playwright__browser_snapshot` to get **fresh element refs** — refs change between sessions; never reuse refs from a previous run.
3. Use `mcp__playwright__browser_fill_form` with refs from the fresh snapshot:
   - Email field → `admin@documentshop.local`
   - Password field → `Admin1234!`
4. Click the "Zaloguj się" submit button
5. Verify the URL changed away from `/Account/Login`

### Screenshots

- Use `mcp__playwright__browser_take_screenshot` with `fullPage: true`
- Save under a descriptive, slug-based name (e.g. `ux-blog-before.png`)

### Rules

- **NEVER** navigate to `https://localhost:5085` — always `http://`
- **NEVER** reuse element refs from a previous Playwright snapshot — always re-snapshot before fill/click
- **NEVER** use `dotnet watch` to start the server

## Test credentials (local dev)

Used for Playwright MCP browser testing against the local dev server (`http://localhost:5085`):

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@documentshop.local` | `Admin1234!` |

## Deployment (VPS)

- Runtime: `dotnet publish Logopedia.Web -c Release -o /var/documentshop/app`
- Systemd service: `/etc/systemd/system/documentshop.service` (`ExecStart=/usr/bin/dotnet /var/documentshop/app/Logopedia.Web.dll`)
- Nginx config: `/etc/nginx/sites-available/documentshop` — proxy to `http://localhost:5000`
- SSL: `certbot --nginx -d <domain>`
- Files stored in `/var/documentshop/files/` — outside web root, accessible only via `DownloadController`

The `/var/documentshop/` paths and `documentshop` service/Nginx names are kept brand-independent (operational naming, not user-facing); only the published DLL changed name to `Logopedia.Web.dll` after the platform extraction.
