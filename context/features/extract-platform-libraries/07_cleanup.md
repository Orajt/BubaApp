# Extract Platform Libraries — Cleanup: grep weryfikacja, usunięcie pozostałości, dokumentacja

## Objective
Wykonać końcową higienę po refactorze — usunąć puste foldery z `NextStep.Web`, zweryfikować przez grep brak `DocumentShop.*` namespace'ów w kodzie, zaktualizować `CLAUDE.md`, `docker-compose.yml`, deployment scripts, README i `current-feature.md`. Bez nowej funkcjonalności — tylko porządki + dokumentacja.

## Files
- `NextStep.Web/Common/` — delete (pusty folder po części 02)
- `NextStep.Web/Data/Entities/` — delete (pusty folder po części 02)
- `NextStep.Web/Data/Migrations/` — delete (pusty folder po części 02)
- `NextStep.Web/Components/Admin/` — delete (pusty folder po części 04; admin Models przeniesione do Core w 02, reszta do Shared.UI w 04)
- `NextStep.Web/Components/Layout/` — delete (pusty folder po części 04)
- `NextStep.Web/Components/Account/` — delete (pusty folder po części 04)
- `NextStep.Web/Components/Admin/Models/` — delete (pusty folder po części 02)
- `NextStep.Web/Components/Shared/` — modify lub delete (jeśli puste po przeniesieniu ArticleComments/ArticleItem/FeaturedPlans do Shared.UI; jeśli zostały brand-specific komponenty Shared, zostaw)
- `NextStep.Web/Services/` — delete (pusty folder po części 03)
- `NextStep.Web/Controllers/` — delete (pusty folder po części 03)
- `NextStep.Web/Infrastructure/` — delete (pusty folder po części 03)
- `CLAUDE.md` — modify — aktualizacja sekcji "Project structure" + "Commands" (`dotnet test NextStep.Tests`, `dotnet ef ... --project NextStep.Core --startup-project NextStep.Web`, `dotnet watch --project NextStep.Web`) + "Stack" (bez zmian) + "Route map" (bez zmian, ale komponenty teraz z bibliotek)
- `docker-compose.yml` — modify — sprawdzić build paths/service names; jeśli buduje `DocumentShop.Web`, podmień na `NextStep.Web`
- `deployment/*.service` — modify — sprawdzić paths do dll-ki (`DocumentShop.Web.dll` → `NextStep.Web.dll`), `WorkingDirectory` jeśli używa nazwy projektu; pozostawić `/var/documentshop/` paths bez zmian (decyzja z `index.md > Notes`)
- `deployment/*.sh` lub `Dockerfile` — modify — `dotnet publish DocumentShop.Web` → `dotnet publish NextStep.Web` jeśli występuje
- `context/current-feature.md` — modify — po `/feature complete` reset stanu do `Not Started`, dodaj wpis do `History`

## Checklist
- [ ] Wykonaj `grep -rn "DocumentShop\.Web" NextStep.Core NextStep.Infrastructure NextStep.Shared.UI NextStep.Web NextStep.Tests --include="*.cs" --include="*.razor" --include="*.csproj" --include="*.sln" --include="*.json"` — wynik MUSI być pusty (poza ewentualnymi `bin/`/`obj/` które ignorujemy)
- [ ] Wykonaj `grep -rn "DocumentShop\.Tests" NextStep.Core NextStep.Infrastructure NextStep.Shared.UI NextStep.Web NextStep.Tests --include="*.cs" --include="*.csproj"` — wynik MUSI być pusty
- [ ] Wykonaj `grep -rn "namespace DocumentShop" NextStep.Core NextStep.Infrastructure NextStep.Shared.UI NextStep.Web NextStep.Tests --include="*.cs"` — wynik MUSI być pusty
- [ ] Wykonaj `find NextStep.Web -type d -empty -not -path "*/bin/*" -not -path "*/obj/*"` i usuń każdy pusty folder przez `rmdir` (lub `git rm -r` jeśli folder zawiera tracked pliki — folder powinien być pusty po wcześniejszych częściach)
- [ ] Zweryfikuj listę plików w `NextStep.Web/` po cleanup — oczekiwana zawartość: `Components/App.razor`, `Components/Routes.razor`, `Components/_Imports.razor`, `Components/Pages/*` (~12 brand-specific), `Components/Shop/*` (4 brand-specific), `Data/Seed/DataSeeder.cs`, `wwwroot/` (brand), `Program.cs`, `appsettings.json`, `appsettings.local.json`, `appsettings.Development.json`, `NextStep.Web.csproj`, `Properties/launchSettings.json`, `AppData/files/`
- [ ] Otwórz `CLAUDE.md` w katalogu głównym i zaktualizuj sekcję `## Project structure` — podmień drzewo katalogów na nowe (4 projekty: Core/Infrastructure/Shared.UI/Web)
- [ ] W `CLAUDE.md` sekcja `## Commands` — podmień:
  - [ ] `dotnet watch --project DocumentShop.Web` → `dotnet watch --project NextStep.Web`
  - [ ] `dotnet test DocumentShop.Tests` → `dotnet test NextStep.Tests`
  - [ ] `dotnet ef migrations add <MigrationName> --project DocumentShop.Web` → `dotnet ef migrations add <MigrationName> --project NextStep.Core --startup-project NextStep.Web`
  - [ ] `dotnet ef database update --project DocumentShop.Web` → `dotnet ef database update --project NextStep.Core --startup-project NextStep.Web`
  - [ ] `dotnet add DocumentShop.Web package <PackageName>` → komentarz "wybierz właściwy projekt: NextStep.Core (encje/EF), NextStep.Infrastructure (serwisy/integracje), NextStep.Shared.UI (komponenty), NextStep.Web (brand)"
- [ ] W `CLAUDE.md` sekcja `## Playwright MCP browser testing` — `dotnet run --project DocumentShop.Web --launch-profile http` → `dotnet run --project NextStep.Web --launch-profile http`
- [ ] W `CLAUDE.md` sekcja `## Deployment (VPS)` — `dotnet publish -c Release -o /var/documentshop/app` (komendy budujące z `DocumentShop.Web/`) → `dotnet publish NextStep.Web -c Release -o /var/documentshop/app` (path produkcyjny bez zmian — decyzja z index.md)
- [ ] W `CLAUDE.md` dodaj nową sekcję `## Platform libraries` po `## Stack`, opisującą rolę każdej biblioteki: `NextStep.Core` (domain), `NextStep.Infrastructure` (services + integrations), `NextStep.Shared.UI` (reusable Blazor), `NextStep.Web` (brand-specific consumer)
- [ ] Otwórz `docker-compose.yml` w katalogu głównym i sprawdź `build.context` / `build.dockerfile` / `services.<name>` — jeśli ścieżka zawiera `DocumentShop.Web`, podmień na `NextStep.Web`
- [ ] Otwórz wszystkie pliki w `deployment/` — sprawdź czy referują `DocumentShop.Web.dll` lub `DocumentShop.Web/` w `ExecStart=` / `WorkingDirectory=` / scripty publish — podmień na `NextStep.Web.dll` / `NextStep.Web/`
- [ ] Sprawdź `.github/workflows/*.yml` (jeśli istnieją) pod kątem referencji `DocumentShop.Web` / `DocumentShop.Tests` / `DocumentShop.sln` — podmień na `NextStep.*`
- [ ] Wykonaj final smoke test: `dotnet build NextStep.sln` (0 errors), `dotnet test NextStep.Tests` (100% pass), `dotnet run --project NextStep.Web --launch-profile http` (200 na `/`)
- [ ] Sprawdź `git status` — wszystkie zmiany powinny być spójne (renames + modify + delete); brak nieoczekiwanych untracked
- [ ] W `context/current-feature.md` po wykonaniu `/feature complete` zweryfikuj że H1 = `# Current Feature`, sekcje Goals/Notes są wyczyszczone, Status = `Not Started`, a wpis "Extract Platform Libraries" trafił do `## History`
- [ ] **Nie wykonuj** żadnych zmian w bazie danych — schemat się nie zmienia, migracje są tylko przenoszone do innego namespace. `dotnet ef migrations list --project NextStep.Core --startup-project NextStep.Web` musi zwrócić tę samą listę co przed refactorem

## Compliance
Coding standards §File names (potwierdzenie English filenames w bibliotekach) · CLAUDE.md §Feature workflow (cleanup jako ostatnia część, brak nowej funkcjonalności) · `feedback_english_filenames.md` (wszystkie nowe pliki w bibliotekach mają English names)
