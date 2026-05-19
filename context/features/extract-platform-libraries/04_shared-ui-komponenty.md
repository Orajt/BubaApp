# Extract Platform Libraries — NextStep.Shared.UI: layouty, Account, Admin shells, reużywalne komponenty

## Objective
Przenieść z `NextStep.Web/Components/` reużywalne warstwy UI (layouty platformowe, ASP.NET Identity Account pages, admin CRUD shells, dialogi, RichTextEditor, ImageUpload, komponenty komentarzy i listy artykułów) do RazorClassLibrary `NextStep.Shared.UI`. Po tej części statyki RCL (`_content/NextStep.Shared.UI/app.css`) i komponenty są dostępne z Web.

## Files
- `NextStep.Shared.UI/Components/Layout/MainLayout.razor` — create (move z `NextStep.Web/Components/Layout/MainLayout.razor`) — namespace `NextStep.Shared.UI.Components.Layout`
- `NextStep.Shared.UI/Components/Layout/MainLayout.razor.cs` — create (move) — namespace `NextStep.Shared.UI.Components.Layout`
- `NextStep.Shared.UI/Components/Layout/MainLayout.razor.css` — create (move)
- `NextStep.Shared.UI/Components/Layout/NavMenu.razor` — create (move)
- `NextStep.Shared.UI/Components/Layout/NavMenu.razor.css` — create (move)
- `NextStep.Shared.UI/Components/Layout/SiteHeader.razor` — create (move)
- `NextStep.Shared.UI/Components/Layout/SiteHeader.razor.cs` — create (move)
- `NextStep.Shared.UI/Components/Layout/SiteHeader.razor.css` — create (move)
- `NextStep.Shared.UI/Components/Layout/SiteFooter.razor` — create (move)
- `NextStep.Shared.UI/Components/Layout/SiteFooter.razor.cs` — create (move)
- `NextStep.Shared.UI/Components/Layout/SiteFooter.razor.css` — create (move)
- `NextStep.Shared.UI/Components/Layout/ReconnectModal.razor` — create (move)
- `NextStep.Shared.UI/Components/Layout/ReconnectModal.razor.css` — create (move)
- `NextStep.Shared.UI/Components/Layout/ReconnectModal.razor.js` — create (move)
- `NextStep.Shared.UI/Components/Account/Pages/Login.razor` — create (move z `NextStep.Web/Components/Account/Pages/Login.razor`) + `.razor.cs` jeśli istnieje
- `NextStep.Shared.UI/Components/Account/Pages/Register.razor` — create (move) + `.razor.cs`
- `NextStep.Shared.UI/Components/Account/Pages/ConfirmEmail.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Pages/ExternalLogin.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Pages/Lockout.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Pages/RegisterConfirmation.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Pages/_Imports.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Shared/ManageLayout.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Shared/ManageNavMenu.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Shared/PasskeySubmit.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Shared/RedirectToLogin.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/Shared/StatusMessage.razor` — create (move)
- `NextStep.Shared.UI/Components/Account/IdentityComponentsEndpointRouteBuilderExtensions.cs` — create (move)
- `NextStep.Shared.UI/Components/Account/IdentityEmailSender.cs` — create (move)
- `NextStep.Shared.UI/Components/Account/IdentityRedirectManager.cs` — create (move)
- `NextStep.Shared.UI/Components/Account/IdentityRevalidatingAuthenticationStateProvider.cs` — create (move)
- `NextStep.Shared.UI/Components/Account/PasskeyInputModel.cs` — create (move)
- `NextStep.Shared.UI/Components/Account/PasskeyOperation.cs` — create (move)
- `NextStep.Shared.UI/Components/Admin/AdminProviders.razor` — create (move) + `.razor.cs`
- `NextStep.Shared.UI/Components/Admin/Dashboard.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Dialogs/ChangeMainArticleDialog.razor` — create (move) + `.razor.cs`
- `NextStep.Shared.UI/Components/Admin/Dialogs/EditArticleCategoryDialog.razor` — create (move) + `.razor.cs`
- `NextStep.Shared.UI/Components/Admin/Dialogs/FeaturedLimitDialog.razor` — create (move) + `.razor.cs`
- `NextStep.Shared.UI/Components/Admin/Pages/ArticleCategoryList.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/ArticleList.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/CategoryList.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/EditArticle.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/EditCategory.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/EditProduct.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/NewArticle.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/NewCategory.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/NewProduct.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Pages/ProductList.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Shared/ArticleImageUpload.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Shared/ProductImageUpload.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Admin/Shared/RichTextEditor.razor` — create (move) + `.razor.cs` + `.razor.css` + `.razor.js`
- `NextStep.Shared.UI/Components/Admin/_Imports.razor` — create (move)
- `NextStep.Shared.UI/Components/Shared/ArticleComments.razor` — create (move z `NextStep.Web/Components/Shared/ArticleComments.razor`) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Shared/ArticleCommentItem.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Shared/ArticleItem.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/Components/Shared/FeaturedPlans.razor` — create (move) + `.razor.cs` + `.razor.css`
- `NextStep.Shared.UI/wwwroot/app.css` — create (move z `NextStep.Web/wwwroot/app.css`) — platformowy CSS (MudBlazor overrides, design tokens NextStep)
- `NextStep.Shared.UI/wwwroot/js/` — create (move plików JS współdzielonych z `NextStep.Web/wwwroot/js/` — selektywnie, brand-specific JS zostaje w Web)
- `NextStep.Shared.UI/Components/_Imports.razor` — modify — uzupełnić o `@using NextStep.Shared.UI.Components.Layout`, `@using NextStep.Shared.UI.Components.Admin`, `@using NextStep.Shared.UI.Components.Account.Shared`, `@using NextStep.Shared.UI.Components.Shared`
- `NextStep.Shared.UI/Components/PlatformMarker.cs` — delete — placeholder z części 01

## Checklist
- [ ] Wykonaj `git mv NextStep.Web/Components/Layout NextStep.Shared.UI/Components/Layout` (cały folder)
- [ ] Wykonaj `git mv NextStep.Web/Components/Account NextStep.Shared.UI/Components/Account` (cały folder z Pages/, Shared/ i `.cs` files)
- [ ] Wykonaj `git mv NextStep.Web/Components/Admin NextStep.Shared.UI/Components/Admin` (cały folder z AdminProviders, Dashboard, Dialogs/, Pages/, Shared/, _Imports.razor)
- [ ] Wykonaj `git mv NextStep.Web/Components/Shared/ArticleComments.razor NextStep.Shared.UI/Components/Shared/ArticleComments.razor` + analogicznie dla `.razor.cs`/`.razor.css` jeśli istnieją, oraz `ArticleCommentItem`, `ArticleItem`, `FeaturedPlans`
- [ ] Wykonaj `git mv NextStep.Web/wwwroot/app.css NextStep.Shared.UI/wwwroot/app.css` — jeśli plik zawiera brand-specific reguły (np. logo gradient), wydziel brand reguły do `NextStep.Web/wwwroot/brand.css` (nowy plik) zanim przeniesiesz resztę
- [ ] Wykonaj `git mv NextStep.Web/wwwroot/js NextStep.Shared.UI/wwwroot/js` — jeśli wszystkie JS są platformowe; jeśli niektóre są brand-specific (np. mainpage hero animacja), zostaw te w `NextStep.Web/wwwroot/js/`
- [ ] We wszystkich `.razor.cs` plikach w `NextStep.Shared.UI/Components/` podmień `namespace DocumentShop.Web.Components.Layout;` → `namespace NextStep.Shared.UI.Components.Layout;` (analogicznie dla Account, Account.Pages, Account.Shared, Admin, Admin.Dialogs, Admin.Pages, Admin.Shared, Shared)
- [ ] We wszystkich `.cs` plikach Identity (`IdentityComponentsEndpointRouteBuilderExtensions.cs`, `IdentityEmailSender.cs`, `IdentityRedirectManager.cs`, `IdentityRevalidatingAuthenticationStateProvider.cs`, `PasskeyInputModel.cs`, `PasskeyOperation.cs`) podmień `namespace DocumentShop.Web.Components.Account;` → `namespace NextStep.Shared.UI.Components.Account;`
- [ ] We wszystkich plikach Shared.UI podmień using-i na `using NextStep.Core.Common;`, `using NextStep.Core.Data;`, `using NextStep.Core.Data.Entities;`, `using NextStep.Core.Models;`, `using NextStep.Infrastructure.Services;`, `using NextStep.Infrastructure.Services.Email;`, `using NextStep.Infrastructure;`
- [ ] Sprawdź `IdentityEmailSender.cs` — używa `IEmailService` z Infrastructure; po przeniesieniu using to `using NextStep.Infrastructure.Services.Email;`
- [ ] Sprawdź `IdentityRevalidatingAuthenticationStateProvider.cs` — używa `ApplicationUser` z Core
- [ ] W `Components/Admin/_Imports.razor` i `Components/Account/Pages/_Imports.razor` zaktualizuj `@using` na nowe namespace'y
- [ ] W `Components/Admin/AdminProviders.razor` (lub `.cs`) — sprawdź `[Inject]` directives i upewnij się że typy serwisów są resolveable (np. `IProductService` z `NextStep.Infrastructure.Services`)
- [ ] W `MainLayout.razor.cs` (jeśli istnieje) — sprawdź NavigationManager i inne wstrzyknięcia; route `/admin` definiowane w stronach admin powinno działać out-of-the-box
- [ ] Sprawdź referencje do statyków: pliki `MainLayout.razor` lub `App.razor` w Web ładują CSS — zaktualizuj ścieżkę w stronach które referują CSS Shared.UI na `<link rel="stylesheet" href="_content/NextStep.Shared.UI/app.css" />` (App.razor zostaje w Web, więc tę zmianę robimy tutaj jeśli App.razor referował lokalne `app.css`)
- [ ] W `NextStep.Shared.UI/Components/_Imports.razor` (utworzonym w części 01) dodaj `@using NextStep.Shared.UI.Components.Layout`, `@using NextStep.Shared.UI.Components.Admin`, `@using NextStep.Shared.UI.Components.Account.Shared`, `@using NextStep.Shared.UI.Components.Shared`
- [ ] Każda strona Account w `Components/Account/Pages/*.razor` która używa `@layout AccountLayout` — zaktualizuj jeśli używała plain name na fully qualified (`@layout NextStep.Shared.UI.Components.Account.Shared.ManageLayout`)
- [ ] Strony Admin używają `<AdminProviders />` wewnątrz markupu — sprawdź czy AdminProviders nie odwołuje się do `Components/Layout/MainLayout` przez plain name; jeśli tak, zaktualizuj
- [ ] Zademonstruj izolacyjny build: `dotnet build NextStep.Shared.UI/NextStep.Shared.UI.csproj` — musi przejść z 0 errors. Jeżeli komponent referuje typ z Web (np. brand-specific layout), wynieś ten typ do Core/Infrastructure lub uznaj że komponent powinien być w Web — w takim wypadku przenieś plik z powrotem i odnotuj decyzję w `index.md > Notes`
- [ ] Usuń plik placeholder `NextStep.Shared.UI/Components/PlatformMarker.cs`
- [ ] Wykonaj `dotnet build NextStep.sln` — błędy w `NextStep.Web` są oczekiwane (Program.cs + Routes.razor jeszcze nie zaktualizowane); zweryfikuj że błędy są tylko w `Program.cs`, `Components/App.razor`, `Components/Routes.razor`, `Components/_Imports.razor`, `Components/Pages/*`, `Components/Shop/*` — to znak że część 05 jest przed nami

## Compliance
Coding standards §Blazor component structure (każdy komponent zachowuje 3 pliki `.razor` + `.razor.cs` + `.razor.css`) · Coding standards §Rendering modes (Admin pages zachowują `@rendermode InteractiveServer`; Account Pages zachowują SSR) · Coding standards §SSR forms (Account Pages dalej używają `MudStaticTextField`) · UI guidelines §Auth forms (Login/Register zostają w stylu NextStep — MudCard 480px lime CTA) · UI guidelines §AppBar (MainLayout zachowuje białe AppBar + `border-bottom: 3px solid #8CC800`) · `feedback_reference_designs.md` (jeśli pojawi się referencja designu, nie modyfikuj komponentów w tej części — to refactor strukturalny, nie wizualny)
