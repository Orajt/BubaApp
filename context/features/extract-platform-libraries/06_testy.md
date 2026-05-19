# Extract Platform Libraries — Logopedia.Tests: rename + project references + uruchomienie

## Objective
Po rename `DocumentShop.Tests` → `Logopedia.Tests` (część 01) zaktualizować namespace + using-i + project references w testach, żeby `dotnet test Logopedia.Tests` przechodził 100% bez zmian w logice testów. Testy są platformowe (testują serwisy/infrastructure), więc po refactorze referują bezpośrednio do bibliotek `Logopedia.Core` + `Logopedia.Infrastructure`.

## Files
- `Logopedia.Tests/AdminArticleServiceTests.cs` — modify — namespace `Logopedia.Tests` + using-i `Logopedia.Infrastructure.Services`, `Logopedia.Core.Data`, `Logopedia.Core.Data.Entities`
- `Logopedia.Tests/CartCookieWriterTests.cs` — modify — analogicznie
- `Logopedia.Tests/CartServiceTests.cs` — modify — analogicznie
- `Logopedia.Tests/CategoryServiceTests.cs` — modify — analogicznie
- `Logopedia.Tests/FileDeliveryServiceTests.cs` — modify — analogicznie
- `Logopedia.Tests/MockPaymentServiceTests.cs` — modify — analogicznie
- `Logopedia.Tests/OrderServiceTests.cs` — modify — analogicznie
- `Logopedia.Tests/OrphanFileScannerTests.cs` — modify — analogicznie
- `Logopedia.Tests/ProductFilePathResolverTests.cs` — modify — analogicznie
- `Logopedia.Tests/ProductServiceTests.cs` — modify — analogicznie
- `Logopedia.Tests/UnitTest1.cs` — delete (jeśli to placeholder z `dotnet new xunit`)
- `Logopedia.Tests/Common/*.cs` — modify — namespace + using-i
- `Logopedia.Tests/Controllers/*.cs` — modify — namespace + using-i (testy kontrolerów)
- `Logopedia.Tests/Helpers/TestDbContextFactory.cs` — modify — `namespace Logopedia.Tests.Helpers;` + `using Logopedia.Core.Data;`
- `Logopedia.Tests/Infrastructure/*.cs` — modify — namespace + using-i (testy RateLimiting, ImageResize, OrphanScanner)
- `Logopedia.Tests/Services/*.cs` — modify — namespace + using-i (jeśli istnieją)
- `Logopedia.Tests/Logopedia.Tests.csproj` — modify (już po części 01 ma 4 ProjectReference); zweryfikować że `InternalsVisibleTo` w `Logopedia.Core.csproj` i `Logopedia.Infrastructure.csproj` referuje `Logopedia.Tests` (jeśli testy używają internal types)

## Checklist
- [ ] Wykonaj `grep -rln "namespace DocumentShop\.Tests" Logopedia.Tests/` → dla każdego pliku zmień `namespace DocumentShop.Tests` → `namespace Logopedia.Tests` (zachowaj sufix `.Common`, `.Helpers`, `.Infrastructure`, `.Services`, `.Controllers` z subfolderów)
- [ ] Wykonaj `grep -rln "DocumentShop\.Web" Logopedia.Tests/` → dla każdego pliku podmień:
  - [ ] `using DocumentShop.Web.Common;` → `using Logopedia.Core.Common;`
  - [ ] `using DocumentShop.Web.Data;` → `using Logopedia.Core.Data;`
  - [ ] `using DocumentShop.Web.Data.Entities;` → `using Logopedia.Core.Data.Entities;`
  - [ ] `using DocumentShop.Web.Components.Admin.Models;` → `using Logopedia.Core.Models;`
  - [ ] `using DocumentShop.Web.Services;` → `using Logopedia.Infrastructure.Services;`
  - [ ] `using DocumentShop.Web.Services.Email;` → `using Logopedia.Infrastructure.Services.Email;`
  - [ ] `using DocumentShop.Web.Services.Payments;` → `using Logopedia.Infrastructure.Services.Payments;`
  - [ ] `using DocumentShop.Web.Infrastructure;` → `using Logopedia.Infrastructure;`
  - [ ] `using DocumentShop.Web.Infrastructure.RateLimiting;` → `using Logopedia.Infrastructure.RateLimiting;`
  - [ ] `using DocumentShop.Web.Controllers;` → `using Logopedia.Infrastructure.Controllers;`
- [ ] Sprawdź `Helpers/TestDbContextFactory.cs` (oczekiwany istniejący) — zmień namespace na `Logopedia.Tests.Helpers` i `using Logopedia.Core.Data;`
- [ ] Sprawdź czy `UnitTest1.cs` jest placeholderem (dotnet new template) — jeśli zawiera tylko `public class UnitTest1 { [Fact] public void Test1() { } }`, usuń plik
- [ ] W `Logopedia.Core/Logopedia.Core.csproj` dodaj atrybut: `<ItemGroup><AssemblyAttribute Include="System.Runtime.CompilerServices.InternalsVisibleTo"><_Parameter1>Logopedia.Tests</_Parameter1></AssemblyAttribute></ItemGroup>` (jeśli któryś test używa `internal` typu z Core)
- [ ] W `Logopedia.Infrastructure/Logopedia.Infrastructure.csproj` dodaj analogiczny `InternalsVisibleTo` dla `Logopedia.Tests` (jeśli któryś test używa `internal` typu)
- [ ] W `Logopedia.Web/Logopedia.Web.csproj` zweryfikuj że `InternalsVisibleTo` ma już `Logopedia.Tests` (zmienione w części 01)
- [ ] Wykonaj `dotnet build Logopedia.Tests/Logopedia.Tests.csproj` — musi przejść z 0 errors
- [ ] Wykonaj `dotnet test Logopedia.Tests` — wszystkie testy muszą zielono przechodzić (zero failed); jeśli któryś test sprawdza obecność `DocumentShop` w stringu (np. asserting na nazwę assembly), zaktualizuj asercje na `Logopedia`
- [ ] Wykonaj `grep -rn "DocumentShop" Logopedia.Tests/` — wynik MUSI być pusty (poza historycznymi snapshotami w `obj/`/`bin/` — te ignorujemy)
- [ ] Sprawdź liczność testów: `dotnet test Logopedia.Tests --list-tests | wc -l` — porównaj z liczbą testów przed refactorem (zachowaj parzystość; nie ubywaj testów)

## Compliance
Coding standards §File names (wszystkie pliki testowe pozostają w English) · CLAUDE.md §Adaptations for this .NET project (xUnit, `dotnet test Logopedia.Tests`, testować Services/domain — nie komponenty Blazor)
