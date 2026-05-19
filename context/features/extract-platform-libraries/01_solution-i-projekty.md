# Extract Platform Libraries — Solution, projekty i project references

## Objective
Utworzyć fizyczną strukturę solution (3 nowe biblioteki + rename Web/Tests + project references + Directory.Build.props), żeby kolejne części miały gdzie wkładać pliki. Po tej części `dotnet build` całego solution musi przejść z pustymi (lub szkieletowymi) bibliotekami.

## Files
- `NextStep.sln` — create — nowy plik solution (rename z `DocumentShop.sln`)
- `NextStep.Core/NextStep.Core.csproj` — create — Class Library net10.0 z FrameworkReference `Microsoft.AspNetCore.App`
- `NextStep.Infrastructure/NextStep.Infrastructure.csproj` — create — Class Library net10.0 z FrameworkReference + NuGet packages backend
- `NextStep.Shared.UI/NextStep.Shared.UI.csproj` — create — RazorClassLibrary net10.0 z MudBlazor + StaticInput
- `NextStep.Web/NextStep.Web.csproj` — create (rename z `DocumentShop.Web/DocumentShop.Web.csproj`) — Microsoft.NET.Sdk.Web odchudzony o pakiety przeniesione do bibliotek
- `NextStep.Tests/NextStep.Tests.csproj` — create (rename z `DocumentShop.Tests/DocumentShop.Tests.csproj`) — referencje do wszystkich 4 projektów
- `Directory.Build.props` — create — wspólne propsy (`TargetFramework=net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `LangVersion=latest`) dla wszystkich projektów
- `NextStep.Core/GlobalUsings.cs` — create — globalne usingi (`System.ComponentModel.DataAnnotations`, `Microsoft.EntityFrameworkCore`)
- `NextStep.Infrastructure/GlobalUsings.cs` — create — globalne usingi (`NextStep.Core.Common`, `NextStep.Core.Data`, `NextStep.Core.Data.Entities`, `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Configuration`, `Microsoft.Extensions.Logging`)
- `NextStep.Shared.UI/_Imports.razor` — create — `@using` dla MudBlazor, Microsoft.AspNetCore.Components.*, NextStep.Core.*

## Checklist
- [ ] Wykonaj `git mv DocumentShop.sln NextStep.sln` (przenieś solution file, zachowując git history)
- [ ] Utwórz folder `NextStep.Core/` w katalogu głównym (obok `DocumentShop.Web/`)
- [ ] Utwórz `NextStep.Core/NextStep.Core.csproj` z `<Project Sdk="Microsoft.NET.Sdk">`, sekcją `<FrameworkReference Include="Microsoft.AspNetCore.App" />` oraz PackageReference do: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.5, `Microsoft.EntityFrameworkCore.Design` 10.0.7 (PrivateAssets=all), `Microsoft.EntityFrameworkCore.Tools` 10.0.5, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.1
- [ ] Utwórz folder `NextStep.Infrastructure/` i plik `NextStep.Infrastructure/NextStep.Infrastructure.csproj` z `<Project Sdk="Microsoft.NET.Sdk">`, FrameworkReference `Microsoft.AspNetCore.App` oraz PackageReference do: `Hangfire.AspNetCore` 1.8.23, `Hangfire.Core` 1.8.23, `Hangfire.PostgreSql` 1.21.1, `HtmlSanitizer` 9.0.892, `MailKit` 4.16.0, `Markdig` 1.1.3, `SkiaSharp` 3.119.2, `SkiaSharp.NativeAssets.Linux` 3.119.2
- [ ] Dodaj do `NextStep.Infrastructure.csproj` `<ProjectReference Include="..\NextStep.Core\NextStep.Core.csproj" />`
- [ ] Utwórz folder `NextStep.Shared.UI/` i plik `NextStep.Shared.UI/NextStep.Shared.UI.csproj` z `<Project Sdk="Microsoft.NET.Sdk.Razor">`, `<TargetFramework>net10.0</TargetFramework>`, PackageReference do `MudBlazor` 9.4.0, `Extensions.MudBlazor.StaticInput` 4.1.0, `Microsoft.AspNetCore.Components.Authorization` (10.0.x), `Microsoft.AspNetCore.Components.Web` (10.0.x)
- [ ] Dodaj do `NextStep.Shared.UI.csproj` ProjectReference do `NextStep.Core` i `NextStep.Infrastructure`
- [ ] Wykonaj `git mv DocumentShop.Web NextStep.Web` (rename folderu projektu Web zachowując git history)
- [ ] Wykonaj `git mv NextStep.Web/DocumentShop.Web.csproj NextStep.Web/NextStep.Web.csproj`
- [ ] W `NextStep.Web/NextStep.Web.csproj`: usuń PackageReference do `Hangfire.*`, `HtmlSanitizer`, `MailKit`, `Markdig`, `MudBlazor` (zostają w bibliotekach); zachowaj `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.EntityFrameworkCore.Tools`, `Npgsql.EntityFrameworkCore.PostgreSQL`
- [ ] W `NextStep.Web/NextStep.Web.csproj` zaktualizuj `<AssemblyAttribute Include="System.Runtime.CompilerServices.InternalsVisibleTo">` z `DocumentShop.Tests` na `NextStep.Tests`
- [ ] Dodaj do `NextStep.Web.csproj` ProjectReference do `NextStep.Core`, `NextStep.Infrastructure`, `NextStep.Shared.UI`
- [ ] Wykonaj `git mv DocumentShop.Tests NextStep.Tests`
- [ ] Wykonaj `git mv NextStep.Tests/DocumentShop.Tests.csproj NextStep.Tests/NextStep.Tests.csproj`
- [ ] W `NextStep.Tests/NextStep.Tests.csproj` zamień `<ProjectReference Include="..\DocumentShop.Web\DocumentShop.Web.csproj" />` na 4 ProjectReference do: `NextStep.Core`, `NextStep.Infrastructure`, `NextStep.Shared.UI`, `NextStep.Web`
- [ ] Utwórz `Directory.Build.props` w katalogu głównym z `<TargetFramework>net10.0</TargetFramework>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<LangVersion>latest</LangVersion>` — usuń duplikujące się ustawienia z csprojów po dodaniu
- [ ] Otwórz `NextStep.sln` i podmień wszystkie wystąpienia `DocumentShop.Web` → `NextStep.Web`, `DocumentShop.Tests` → `NextStep.Tests` w sekcji `Project(...)`; dodaj nowe wpisy `Project(...) = "NextStep.Core"`, `"NextStep.Infrastructure"`, `"NextStep.Shared.UI"` z nowymi GUID-ami (wygeneruj przez `uuidgen` lub użyj VS)
- [ ] Zaktualizuj sekcję `GlobalSection(ProjectConfigurationPlatforms)` w `NextStep.sln` o entry Debug/Release dla 3 nowych projektów
- [ ] Utwórz `NextStep.Core/GlobalUsings.cs` z `global using System.ComponentModel.DataAnnotations;` `global using Microsoft.EntityFrameworkCore;`
- [ ] Utwórz `NextStep.Infrastructure/GlobalUsings.cs` z `global using NextStep.Core.Common;` `global using NextStep.Core.Data;` `global using NextStep.Core.Data.Entities;` `global using Microsoft.Extensions.DependencyInjection;` `global using Microsoft.Extensions.Configuration;` `global using Microsoft.Extensions.Logging;` `global using Microsoft.Extensions.Options;`
- [ ] Utwórz `NextStep.Shared.UI/_Imports.razor` z `@using Microsoft.AspNetCore.Components` `@using Microsoft.AspNetCore.Components.Authorization` `@using Microsoft.AspNetCore.Components.Forms` `@using Microsoft.AspNetCore.Components.Routing` `@using Microsoft.AspNetCore.Components.Web` `@using MudBlazor` `@using NextStep.Core.Common` `@using NextStep.Core.Data.Entities` `@using NextStep.Core.Models`
- [ ] Dodaj do `NextStep.Core/NextStep.Core.csproj` `<RootNamespace>NextStep.Core</RootNamespace>` i `<AssemblyName>NextStep.Core</AssemblyName>` — analogicznie dla pozostałych projektów
- [ ] Utwórz placeholder klasę `NextStep.Core/PlatformMarker.cs` z `namespace NextStep.Core; public static class PlatformMarker { public const string Name = "NextStep.Core"; }` żeby projekt skompilował się bez plików treściowych (placeholder usuwany w części 02 po przeniesieniu pierwszego pliku)
- [ ] Analogiczne placeholdery: `NextStep.Infrastructure/PlatformMarker.cs`, `NextStep.Shared.UI/Components/PlatformMarker.cs`
- [ ] Wykonaj `dotnet build NextStep.sln` — musi przejść z 0 errors. Jeżeli `NextStep.Web` nie kompiluje się (bo czeka na faktyczne przeniesienie kodu w częściach 02-04), w tym kroku ZAKOMENTUJ tymczasowo te części `Program.cs` które wymagają przeniesionych typów — odznacz w komentarzu `// TODO 02_core-domain: re-enable after migration` (komentarze będą usuwane w częściach 02-05)
- [ ] Sprawdź `git status` i potwierdź że git wykrył `R` (renames) dla `DocumentShop.sln→NextStep.sln`, `DocumentShop.Web→NextStep.Web`, `DocumentShop.Tests→NextStep.Tests` — jeśli zamiast tego widzisz D + A, użyj `git mv` zamiast plain `mv`

## Compliance
Coding standards §Naming conventions (PascalCase project names, suffix `Core`/`Infrastructure`/`Shared.UI`) · Coding standards §File names (English file names — `NextStep.*` zamiast polskich) · Licensing constraint (wszystkie PackageReference już zweryfikowane jako MIT/Apache 2.0 — bez zmian w stosunku do obecnego csproj)
