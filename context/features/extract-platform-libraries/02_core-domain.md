# Extract Platform Libraries — NextStep.Core: encje, DbContext, Identity, Common, migracje

## Objective
Fizycznie przenieść warstwę domeny i Identity (encje, `ApplicationDbContext`, `ApplicationUser`, wszystkie migracje, `Common/`, modele formularzy admina) z `NextStep.Web/Data/` + `NextStep.Web/Common/` + `NextStep.Web/Components/Admin/Models/` do `NextStep.Core/`, aktualizując namespace na `NextStep.Core.*`. Po tej części pozostałe biblioteki mogą referować typy domenowe.

## Files
- `NextStep.Core/Data/ApplicationDbContext.cs` — create (move z `NextStep.Web/Data/ApplicationDbContext.cs`) — namespace `NextStep.Core.Data`
- `NextStep.Core/Data/ApplicationUser.cs` — create (move z `NextStep.Web/Data/ApplicationUser.cs`) — namespace `NextStep.Core.Data`
- `NextStep.Core/Data/Entities/Article.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/ArticleCategory.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/ArticleComment.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/ArticleCommentLike.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/EmailType.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/FileAccessToken.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/NewsletterSubscriber.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/Order.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/OrderItem.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/OrderStatus.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/Product.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/ProductCategory.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/SentEmail.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/SentEmailStatus.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Entities/Service.cs` — create (move) — namespace `NextStep.Core.Data.Entities`
- `NextStep.Core/Data/Migrations/*.cs` — create (move 27 plików migracji + Designer + Snapshot) — namespace `NextStep.Core.Data.Migrations`
- `NextStep.Core/Common/Result.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Common/PagedResult.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Common/CartItem.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Common/IconCodeHelper.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Common/ArticleCommentDto.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Common/ArticleCommentsPage.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Common/CreateArticleCommentInput.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Common/UpdateArticleCommentInput.cs` — create (move) — namespace `NextStep.Core.Common`
- `NextStep.Core/Models/CreateProductModel.cs` — create (move z `NextStep.Web/Components/Admin/Models/CreateProductModel.cs`) — namespace `NextStep.Core.Models`
- `NextStep.Core/Models/CreateArticleModel.cs` — create (move) — namespace `NextStep.Core.Models`
- `NextStep.Core/Models/CreateCategoryModel.cs` — create (move) — namespace `NextStep.Core.Models`
- `NextStep.Core/Models/FeaturedArticleOption.cs` — create (move) — namespace `NextStep.Core.Models`
- `NextStep.Core/PlatformMarker.cs` — delete — placeholder z części 01 niepotrzebny

## Checklist
- [ ] Wykonaj `git mv NextStep.Web/Data/ApplicationDbContext.cs NextStep.Core/Data/ApplicationDbContext.cs`
- [ ] Wykonaj `git mv NextStep.Web/Data/ApplicationUser.cs NextStep.Core/Data/ApplicationUser.cs`
- [ ] Wykonaj `git mv NextStep.Web/Data/Entities NextStep.Core/Data/Entities` (cały folder z 14 plikami)
- [ ] Wykonaj `git mv NextStep.Web/Data/Migrations NextStep.Core/Data/Migrations` (cały folder z 14 migracjami + Designer + Snapshot — 27 plików)
- [ ] Wykonaj `git mv NextStep.Web/Common NextStep.Core/Common` (cały folder — 8 plików)
- [ ] Utwórz folder `NextStep.Core/Models/` i wykonaj `git mv NextStep.Web/Components/Admin/Models/CreateProductModel.cs NextStep.Core/Models/CreateProductModel.cs`, analogicznie dla `CreateArticleModel.cs`, `CreateCategoryModel.cs`, `FeaturedArticleOption.cs`
- [ ] Po przeniesieniu sprawdź czy `NextStep.Web/Components/Admin/Models/` jest pusty — jeśli tak, `rmdir NextStep.Web/Components/Admin/Models`
- [ ] W każdym pliku `.cs` zmień deklarację `namespace DocumentShop.Web.Data;` → `namespace NextStep.Core.Data;` (analogicznie dla Entities, Migrations, Common, Models — użyj sed lub IDE refactor); konkretnie: `namespace DocumentShop.Web.Data.Entities;` → `namespace NextStep.Core.Data.Entities;`, `namespace DocumentShop.Web.Data.Migrations` → `namespace NextStep.Core.Data.Migrations`, `namespace DocumentShop.Web.Common;` → `namespace NextStep.Core.Common;`, `namespace DocumentShop.Web.Components.Admin.Models;` → `namespace NextStep.Core.Models;`
- [ ] W `NextStep.Core/Data/ApplicationDbContext.cs` zmień `using DocumentShop.Web.Data.Entities;` → `using NextStep.Core.Data.Entities;` (lub usuń jeśli dodane do `GlobalUsings.cs`)
- [ ] W każdym pliku migracji w `NextStep.Core/Data/Migrations/` zaktualizuj atrybut `[DbContext(typeof(ApplicationDbContext))]` — jeżeli używa fully qualified, podmień `DocumentShop.Web.Data.ApplicationDbContext` na `NextStep.Core.Data.ApplicationDbContext`
- [ ] W `ApplicationDbContextModelSnapshot.cs` zmień namespace i wszystkie wystąpienia `DocumentShop.Web.Data.Entities.X` na `NextStep.Core.Data.Entities.X`
- [ ] Sprawdź czy `Result.cs` zawiera `ErrorType.RateLimited` (dodany w feature in-memory-rate-limiter) — jeśli nie, dodaj wartość do enuma `ErrorType`
- [ ] Sprawdź pliki w `NextStep.Core/Common/` pod kątem `using DocumentShop.Web.*` — zamień na `using NextStep.Core.*` lub usuń jeśli wystarczają global usings
- [ ] Sprawdź pliki w `NextStep.Core/Models/` (CreateProductModel itp.) pod kątem `using DocumentShop.Web.Data.Entities;` — zamień na `using NextStep.Core.Data.Entities;`
- [ ] Usuń plik placeholder `NextStep.Core/PlatformMarker.cs` z części 01 — projekt ma teraz prawdziwe pliki
- [ ] Wykonaj `dotnet build NextStep.Core/NextStep.Core.csproj` — musi przejść z 0 errors (samodzielnie, bez zależności od Web)
- [ ] Wykonaj `dotnet build NextStep.sln` — błędy kompilacji w `NextStep.Web` są oczekiwane (jeszcze nie zaktualizowane using-i + Services/ w Web używa Common/Data); zweryfikuj że błędy są typu `CS0246: The type or namespace 'X' could not be found` w plikach Web — to znak że część 02 zrobiła swoje, a części 03-05 są przed nami
- [ ] Sprawdź czy `app.db` (SQLite — jeśli istnieje) i `bin/`, `obj/` folder nie zostały przeniesione przez przypadek; jeśli tak, przywróć je w `NextStep.Web/Data/` lub usuń (są w `.gitignore`)

## Compliance
Coding standards §DbContext in services — IDbContextFactory pattern (DbContext zostaje bez zmian — używa już factory pattern) · Coding standards §Naming conventions (PascalCase, English) · Coding standards §External dependencies behind interfaces (encje + DbContext + Common są typami domenowymi, nie wymagają interfejsów)
