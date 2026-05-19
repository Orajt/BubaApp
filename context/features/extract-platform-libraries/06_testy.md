# Extract Platform Libraries — NextStep.Tests: rename + project references + uruchomienie

## Objective
Po rename `DocumentShop.Tests` → `NextStep.Tests` (część 01) zaktualizować namespace + using-i + project references w testach, żeby `dotnet test NextStep.Tests` przechodził 100% bez zmian w logice testów. Testy są platformowe (testują serwisy/infrastructure), więc po refactorze referują bezpośrednio do bibliotek `NextStep.Core` + `NextStep.Infrastructure`.

## Files
- `NextStep.Tests/AdminArticleServiceTests.cs` — modify — namespace `NextStep.Tests` + using-i `NextStep.Infrastructure.Services`, `NextStep.Core.Data`, `NextStep.Core.Data.Entities`
- `NextStep.Tests/CartCookieWriterTests.cs` — modify — analogicznie
- `NextStep.Tests/CartServiceTests.cs` — modify — analogicznie
- `NextStep.Tests/CategoryServiceTests.cs` — modify — analogicznie
- `NextStep.Tests/FileDeliveryServiceTests.cs` — modify — analogicznie
- `NextStep.Tests/MockPaymentServiceTests.cs` — modify — analogicznie
- `NextStep.Tests/OrderServiceTests.cs` — modify — analogicznie
- `NextStep.Tests/OrphanFileScannerTests.cs` — modify — analogicznie
- `NextStep.Tests/ProductFilePathResolverTests.cs` — modify — analogicznie
- `NextStep.Tests/ProductServiceTests.cs` — modify — analogicznie
- `NextStep.Tests/UnitTest1.cs` — delete (jeśli to placeholder z `dotnet new xunit`)
- `NextStep.Tests/Common/*.cs` — modify — namespace + using-i
- `NextStep.Tests/Controllers/*.cs` — modify — namespace + using-i (testy kontrolerów)
- `NextStep.Tests/Helpers/TestDbContextFactory.cs` — modify — `namespace NextStep.Tests.Helpers;` + `using NextStep.Core.Data;`
- `NextStep.Tests/Infrastructure/*.cs` — modify — namespace + using-i (testy RateLimiting, ImageResize, OrphanScanner)
- `NextStep.Tests/Services/*.cs` — modify — namespace + using-i (jeśli istnieją)
- `NextStep.Tests/NextStep.Tests.csproj` — modify (już po części 01 ma 4 ProjectReference); zweryfikować że `InternalsVisibleTo` w `NextStep.Core.csproj` i `NextStep.Infrastructure.csproj` referuje `NextStep.Tests` (jeśli testy używają internal types)

## Checklist
- [ ] Wykonaj `grep -rln "namespace DocumentShop\.Tests" NextStep.Tests/` → dla każdego pliku zmień `namespace DocumentShop.Tests` → `namespace NextStep.Tests` (zachowaj sufix `.Common`, `.Helpers`, `.Infrastructure`, `.Services`, `.Controllers` z subfolderów)
- [ ] Wykonaj `grep -rln "DocumentShop\.Web" NextStep.Tests/` → dla każdego pliku podmień:
  - [ ] `using DocumentShop.Web.Common;` → `using NextStep.Core.Common;`
  - [ ] `using DocumentShop.Web.Data;` → `using NextStep.Core.Data;`
  - [ ] `using DocumentShop.Web.Data.Entities;` → `using NextStep.Core.Data.Entities;`
  - [ ] `using DocumentShop.Web.Components.Admin.Models;` → `using NextStep.Core.Models;`
  - [ ] `using DocumentShop.Web.Services;` → `using NextStep.Infrastructure.Services;`
  - [ ] `using DocumentShop.Web.Services.Email;` → `using NextStep.Infrastructure.Services.Email;`
  - [ ] `using DocumentShop.Web.Services.Payments;` → `using NextStep.Infrastructure.Services.Payments;`
  - [ ] `using DocumentShop.Web.Infrastructure;` → `using NextStep.Infrastructure;`
  - [ ] `using DocumentShop.Web.Infrastructure.RateLimiting;` → `using NextStep.Infrastructure.RateLimiting;`
  - [ ] `using DocumentShop.Web.Controllers;` → `using NextStep.Infrastructure.Controllers;`
- [ ] Sprawdź `Helpers/TestDbContextFactory.cs` (oczekiwany istniejący) — zmień namespace na `NextStep.Tests.Helpers` i `using NextStep.Core.Data;`
- [ ] Sprawdź czy `UnitTest1.cs` jest placeholderem (dotnet new template) — jeśli zawiera tylko `public class UnitTest1 { [Fact] public void Test1() { } }`, usuń plik
- [ ] W `NextStep.Core/NextStep.Core.csproj` dodaj atrybut: `<ItemGroup><AssemblyAttribute Include="System.Runtime.CompilerServices.InternalsVisibleTo"><_Parameter1>NextStep.Tests</_Parameter1></AssemblyAttribute></ItemGroup>` (jeśli któryś test używa `internal` typu z Core)
- [ ] W `NextStep.Infrastructure/NextStep.Infrastructure.csproj` dodaj analogiczny `InternalsVisibleTo` dla `NextStep.Tests` (jeśli któryś test używa `internal` typu)
- [ ] W `NextStep.Web/NextStep.Web.csproj` zweryfikuj że `InternalsVisibleTo` ma już `NextStep.Tests` (zmienione w części 01)
- [ ] Wykonaj `dotnet build NextStep.Tests/NextStep.Tests.csproj` — musi przejść z 0 errors
- [ ] Wykonaj `dotnet test NextStep.Tests` — wszystkie testy muszą zielono przechodzić (zero failed); jeśli któryś test sprawdza obecność `DocumentShop` w stringu (np. asserting na nazwę assembly), zaktualizuj asercje na `NextStep`
- [ ] Wykonaj `grep -rn "DocumentShop" NextStep.Tests/` — wynik MUSI być pusty (poza historycznymi snapshotami w `obj/`/`bin/` — te ignorujemy)
- [ ] Sprawdź liczność testów: `dotnet test NextStep.Tests --list-tests | wc -l` — porównaj z liczbą testów przed refactorem (zachowaj parzystość; nie ubywaj testów)

## Compliance
Coding standards §File names (wszystkie pliki testowe pozostają w English) · CLAUDE.md §Adaptations for this .NET project (xUnit, `dotnet test NextStep.Tests`, testować Services/domain — nie komponenty Blazor)
