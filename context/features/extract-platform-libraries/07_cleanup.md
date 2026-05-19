# Extract Platform Libraries — Cleanup: grep weryfikacja, usunięcie pozostałości, dokumentacja

## Objective
Wykonać końcową higienę po refactorze — usunąć puste foldery z `Logopedia.Web`, zweryfikować przez grep brak `DocumentShop.*` namespace'ów w kodzie, zaktualizować `CLAUDE.md`, `docker-compose.yml`, deployment scripts, README i `current-feature.md`. Bez nowej funkcjonalności — tylko porządki + dokumentacja.

## Files
- `Logopedia.Web/Common/` — delete (pusty folder po części 02)
- `Logopedia.Web/Data/Entities/` — delete (pusty folder po części 02)
- `Logopedia.Web/Data/Migrations/` — delete (pusty folder po części 02)
- `Logopedia.Web/Components/Admin/` — delete (pusty folder po części 04; admin Models przeniesione do Core w 02, reszta do Shared.UI w 04)
- `Logopedia.Web/Components/Layout/` — delete (pusty folder po części 04)
- `Logopedia.Web/Components/Account/` — delete (pusty folder po części 04)
- `Logopedia.Web/Components/Admin/Models/` — delete (pusty folder po części 02)
- `Logopedia.Web/Components/Shared/` — modify lub delete (jeśli puste po przeniesieniu ArticleComments/ArticleItem/FeaturedPlans do Shared.UI; jeśli zostały brand-specific komponenty Shared, zostaw)
- `Logopedia.Web/Services/` — delete (pusty folder po części 03)
- `Logopedia.Web/Controllers/` — delete (pusty folder po części 03)
- `Logopedia.Web/Infrastructure/` — delete (pusty folder po części 03)
- `CLAUDE.md` — modify — aktualizacja sekcji "Project structure" + "Commands" (`dotnet test Logopedia.Tests`, `dotnet ef ... --project Logopedia.Core --startup-project Logopedia.Web`, `dotnet watch --project Logopedia.Web`) + "Stack" (bez zmian) + "Route map" (bez zmian, ale komponenty teraz z bibliotek)
- `docker-compose.yml` — modify — sprawdzić build paths/service names; jeśli buduje `DocumentShop.Web`, podmień na `Logopedia.Web`
- `deployment/*.service` — modify — sprawdzić paths do dll-ki (`DocumentShop.Web.dll` → `Logopedia.Web.dll`), `WorkingDirectory` jeśli używa nazwy projektu; pozostawić `/var/documentshop/` paths bez zmian (decyzja z `index.md > Notes`)
- `deployment/*.sh` lub `Dockerfile` — modify — `dotnet publish DocumentShop.Web` → `dotnet publish Logopedia.Web` jeśli występuje
- `context/current-feature.md` — modify — po `/feature complete` reset stanu do `Not Started`, dodaj wpis do `History`

## Checklist
- [ ] Wykonaj `grep -rn "DocumentShop\.Web" Logopedia.Core Logopedia.Infrastructure Logopedia.Shared.UI Logopedia.Web Logopedia.Tests --include="*.cs" --include="*.razor" --include="*.csproj" --include="*.sln" --include="*.json"` — wynik MUSI być pusty (poza ewentualnymi `bin/`/`obj/` które ignorujemy)
- [ ] Wykonaj `grep -rn "DocumentShop\.Tests" Logopedia.Core Logopedia.Infrastructure Logopedia.Shared.UI Logopedia.Web Logopedia.Tests --include="*.cs" --include="*.csproj"` — wynik MUSI być pusty
- [ ] Wykonaj `grep -rn "namespace DocumentShop" Logopedia.Core Logopedia.Infrastructure Logopedia.Shared.UI Logopedia.Web Logopedia.Tests --include="*.cs"` — wynik MUSI być pusty
- [ ] Wykonaj `find Logopedia.Web -type d -empty -not -path "*/bin/*" -not -path "*/obj/*"` i usuń każdy pusty folder przez `rmdir` (lub `git rm -r` jeśli folder zawiera tracked pliki — folder powinien być pusty po wcześniejszych częściach)
- [ ] Zweryfikuj listę plików w `Logopedia.Web/` po cleanup — oczekiwana zawartość: `Components/App.razor`, `Components/Routes.razor`, `Components/_Imports.razor`, `Components/Pages/*` (~12 brand-specific), `Components/Shop/*` (4 brand-specific), `Data/Seed/DataSeeder.cs`, `wwwroot/` (brand), `Program.cs`, `appsettings.json`, `appsettings.local.json`, `appsettings.Development.json`, `Logopedia.Web.csproj`, `Properties/launchSettings.json`, `AppData/files/`
- [ ] Otwórz `CLAUDE.md` w katalogu głównym i zaktualizuj sekcję `## Project structure` — podmień drzewo katalogów na nowe (4 projekty: Core/Infrastructure/Shared.UI/Web)
- [ ] W `CLAUDE.md` sekcja `## Commands` — podmień:
  - [ ] `dotnet watch --project DocumentShop.Web` → `dotnet watch --project Logopedia.Web`
  - [ ] `dotnet test DocumentShop.Tests` → `dotnet test Logopedia.Tests`
  - [ ] `dotnet ef migrations add <MigrationName> --project DocumentShop.Web` → `dotnet ef migrations add <MigrationName> --project Logopedia.Core --startup-project Logopedia.Web`
  - [ ] `dotnet ef database update --project DocumentShop.Web` → `dotnet ef database update --project Logopedia.Core --startup-project Logopedia.Web`
  - [ ] `dotnet add DocumentShop.Web package <PackageName>` → komentarz "wybierz właściwy projekt: Logopedia.Core (encje/EF), Logopedia.Infrastructure (serwisy/integracje), Logopedia.Shared.UI (komponenty), Logopedia.Web (brand)"
- [ ] W `CLAUDE.md` sekcja `## Playwright MCP browser testing` — `dotnet run --project DocumentShop.Web --launch-profile http` → `dotnet run --project Logopedia.Web --launch-profile http`
- [ ] W `CLAUDE.md` sekcja `## Deployment (VPS)` — `dotnet publish -c Release -o /var/documentshop/app` (komendy budujące z `DocumentShop.Web/`) → `dotnet publish Logopedia.Web -c Release -o /var/documentshop/app` (path produkcyjny bez zmian — decyzja z index.md)
- [ ] W `CLAUDE.md` dodaj nową sekcję `## Platform libraries` po `## Stack`, opisującą rolę każdej biblioteki: `Logopedia.Core` (domain), `Logopedia.Infrastructure` (services + integrations), `Logopedia.Shared.UI` (reusable Blazor), `Logopedia.Web` (brand-specific consumer)
- [ ] Otwórz `docker-compose.yml` w katalogu głównym i sprawdź `build.context` / `build.dockerfile` / `services.<name>` — jeśli ścieżka zawiera `DocumentShop.Web`, podmień na `Logopedia.Web`
- [ ] Otwórz wszystkie pliki w `deployment/` — sprawdź czy referują `DocumentShop.Web.dll` lub `DocumentShop.Web/` w `ExecStart=` / `WorkingDirectory=` / scripty publish — podmień na `Logopedia.Web.dll` / `Logopedia.Web/`
- [ ] Sprawdź `.github/workflows/*.yml` (jeśli istnieją) pod kątem referencji `DocumentShop.Web` / `DocumentShop.Tests` / `DocumentShop.sln` — podmień na `Logopedia.*`
- [ ] Wykonaj final smoke test: `dotnet build Logopedia.sln` (0 errors), `dotnet test Logopedia.Tests` (100% pass), `dotnet run --project Logopedia.Web --launch-profile http` (200 na `/`)
- [ ] Sprawdź `git status` — wszystkie zmiany powinny być spójne (renames + modify + delete); brak nieoczekiwanych untracked
- [ ] W `context/current-feature.md` po wykonaniu `/feature complete` zweryfikuj że H1 = `# Current Feature`, sekcje Goals/Notes są wyczyszczone, Status = `Not Started`, a wpis "Extract Platform Libraries" trafił do `## History`
- [ ] **Nie wykonuj** żadnych zmian w bazie danych — schemat się nie zmienia, migracje są tylko przenoszone do innego namespace. `dotnet ef migrations list --project Logopedia.Core --startup-project Logopedia.Web` musi zwrócić tę samą listę co przed refactorem

## Compliance
Coding standards §File names (potwierdzenie English filenames w bibliotekach) · CLAUDE.md §Feature workflow (cleanup jako ostatnia część, brak nowej funkcjonalności) · `feedback_english_filenames.md` (wszystkie nowe pliki w bibliotekach mają English names)
