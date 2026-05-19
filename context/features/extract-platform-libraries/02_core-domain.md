# Extract Platform Libraries — Logopedia.Core: encje, DbContext, Identity, Common, migracje

## Objective
Fizycznie przenieść warstwę domeny i Identity (encje, `ApplicationDbContext`, `ApplicationUser`, wszystkie migracje, `Common/`, modele formularzy admina) z `Logopedia.Web/Data/` + `Logopedia.Web/Common/` + `Logopedia.Web/Components/Admin/Models/` do `Logopedia.Core/`, aktualizując namespace na `Logopedia.Core.*`. Po tej części pozostałe biblioteki mogą referować typy domenowe.

## Files
- `Logopedia.Core/Data/ApplicationDbContext.cs` — create (move z `Logopedia.Web/Data/ApplicationDbContext.cs`) — namespace `Logopedia.Core.Data`
- `Logopedia.Core/Data/ApplicationUser.cs` — create (move z `Logopedia.Web/Data/ApplicationUser.cs`) — namespace `Logopedia.Core.Data`
- `Logopedia.Core/Data/Entities/Article.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/ArticleCategory.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/ArticleComment.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/ArticleCommentLike.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/EmailType.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/FileAccessToken.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/NewsletterSubscriber.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/Order.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/OrderItem.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/OrderStatus.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/Product.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/ProductCategory.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/SentEmail.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/SentEmailStatus.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Entities/Service.cs` — create (move) — namespace `Logopedia.Core.Data.Entities`
- `Logopedia.Core/Data/Migrations/*.cs` — create (move 27 plików migracji + Designer + Snapshot) — namespace `Logopedia.Core.Data.Migrations`
- `Logopedia.Core/Common/Result.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Common/PagedResult.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Common/CartItem.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Common/IconCodeHelper.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Common/ArticleCommentDto.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Common/ArticleCommentsPage.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Common/CreateArticleCommentInput.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Common/UpdateArticleCommentInput.cs` — create (move) — namespace `Logopedia.Core.Common`
- `Logopedia.Core/Models/CreateProductModel.cs` — create (move z `Logopedia.Web/Components/Admin/Models/CreateProductModel.cs`) — namespace `Logopedia.Core.Models`
- `Logopedia.Core/Models/CreateArticleModel.cs` — create (move) — namespace `Logopedia.Core.Models`
- `Logopedia.Core/Models/CreateCategoryModel.cs` — create (move) — namespace `Logopedia.Core.Models`
- `Logopedia.Core/Models/FeaturedArticleOption.cs` — create (move) — namespace `Logopedia.Core.Models`
- `Logopedia.Core/PlatformMarker.cs` — delete — placeholder z części 01 niepotrzebny

## Checklist
- [ ] Wykonaj `git mv Logopedia.Web/Data/ApplicationDbContext.cs Logopedia.Core/Data/ApplicationDbContext.cs`
- [ ] Wykonaj `git mv Logopedia.Web/Data/ApplicationUser.cs Logopedia.Core/Data/ApplicationUser.cs`
- [ ] Wykonaj `git mv Logopedia.Web/Data/Entities Logopedia.Core/Data/Entities` (cały folder z 14 plikami)
- [ ] Wykonaj `git mv Logopedia.Web/Data/Migrations Logopedia.Core/Data/Migrations` (cały folder z 14 migracjami + Designer + Snapshot — 27 plików)
- [ ] Wykonaj `git mv Logopedia.Web/Common Logopedia.Core/Common` (cały folder — 8 plików)
- [ ] Utwórz folder `Logopedia.Core/Models/` i wykonaj `git mv Logopedia.Web/Components/Admin/Models/CreateProductModel.cs Logopedia.Core/Models/CreateProductModel.cs`, analogicznie dla `CreateArticleModel.cs`, `CreateCategoryModel.cs`, `FeaturedArticleOption.cs`
- [ ] Po przeniesieniu sprawdź czy `Logopedia.Web/Components/Admin/Models/` jest pusty — jeśli tak, `rmdir Logopedia.Web/Components/Admin/Models`
- [ ] W każdym pliku `.cs` zmień deklarację `namespace DocumentShop.Web.Data;` → `namespace Logopedia.Core.Data;` (analogicznie dla Entities, Migrations, Common, Models — użyj sed lub IDE refactor); konkretnie: `namespace DocumentShop.Web.Data.Entities;` → `namespace Logopedia.Core.Data.Entities;`, `namespace DocumentShop.Web.Data.Migrations` → `namespace Logopedia.Core.Data.Migrations`, `namespace DocumentShop.Web.Common;` → `namespace Logopedia.Core.Common;`, `namespace DocumentShop.Web.Components.Admin.Models;` → `namespace Logopedia.Core.Models;`
- [ ] W `Logopedia.Core/Data/ApplicationDbContext.cs` zmień `using DocumentShop.Web.Data.Entities;` → `using Logopedia.Core.Data.Entities;` (lub usuń jeśli dodane do `GlobalUsings.cs`)
- [ ] W każdym pliku migracji w `Logopedia.Core/Data/Migrations/` zaktualizuj atrybut `[DbContext(typeof(ApplicationDbContext))]` — jeżeli używa fully qualified, podmień `DocumentShop.Web.Data.ApplicationDbContext` na `Logopedia.Core.Data.ApplicationDbContext`
- [ ] W `ApplicationDbContextModelSnapshot.cs` zmień namespace i wszystkie wystąpienia `DocumentShop.Web.Data.Entities.X` na `Logopedia.Core.Data.Entities.X`
- [ ] Sprawdź czy `Result.cs` zawiera `ErrorType.RateLimited` (dodany w feature in-memory-rate-limiter) — jeśli nie, dodaj wartość do enuma `ErrorType`
- [ ] Sprawdź pliki w `Logopedia.Core/Common/` pod kątem `using DocumentShop.Web.*` — zamień na `using Logopedia.Core.*` lub usuń jeśli wystarczają global usings
- [ ] Sprawdź pliki w `Logopedia.Core/Models/` (CreateProductModel itp.) pod kątem `using DocumentShop.Web.Data.Entities;` — zamień na `using Logopedia.Core.Data.Entities;`
- [ ] Usuń plik placeholder `Logopedia.Core/PlatformMarker.cs` z części 01 — projekt ma teraz prawdziwe pliki
- [ ] Wykonaj `dotnet build Logopedia.Core/Logopedia.Core.csproj` — musi przejść z 0 errors (samodzielnie, bez zależności od Web)
- [ ] Wykonaj `dotnet build Logopedia.sln` — błędy kompilacji w `Logopedia.Web` są oczekiwane (jeszcze nie zaktualizowane using-i + Services/ w Web używa Common/Data); zweryfikuj że błędy są typu `CS0246: The type or namespace 'X' could not be found` w plikach Web — to znak że część 02 zrobiła swoje, a części 03-05 są przed nami
- [ ] Sprawdź czy `app.db` (SQLite — jeśli istnieje) i `bin/`, `obj/` folder nie zostały przeniesione przez przypadek; jeśli tak, przywróć je w `Logopedia.Web/Data/` lub usuń (są w `.gitignore`)

## Compliance
Coding standards §DbContext in services — IDbContextFactory pattern (DbContext zostaje bez zmian — używa już factory pattern) · Coding standards §Naming conventions (PascalCase, English) · Coding standards §External dependencies behind interfaces (encje + DbContext + Common są typami domenowymi, nie wymagają interfejsów)
