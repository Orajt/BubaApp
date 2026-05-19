# Extract Platform Libraries — Solution, projekty i project references

## Objective
Utworzyć fizyczną strukturę solution (3 nowe biblioteki + rename Web/Tests + project references + Directory.Build.props), żeby kolejne części miały gdzie wkładać pliki. Po tej części `dotnet build` całego solution musi przejść z pustymi (lub szkieletowymi) bibliotekami.

## Files
- `Logopedia.sln` — create — nowy plik solution (rename z `DocumentShop.sln`)
- `Logopedia.Core/Logopedia.Core.csproj` — create — Class Library net10.0 z FrameworkReference `Microsoft.AspNetCore.App`
- `Logopedia.Infrastructure/Logopedia.Infrastructure.csproj` — create — Class Library net10.0 z FrameworkReference + NuGet packages backend
- `Logopedia.Shared.UI/Logopedia.Shared.UI.csproj` — create — RazorClassLibrary net10.0 z MudBlazor + StaticInput
- `Logopedia.Web/Logopedia.Web.csproj` — create (rename z `DocumentShop.Web/DocumentShop.Web.csproj`) — Microsoft.NET.Sdk.Web odchudzony o pakiety przeniesione do bibliotek
- `Logopedia.Tests/Logopedia.Tests.csproj` — create (rename z `DocumentShop.Tests/DocumentShop.Tests.csproj`) — referencje do wszystkich 4 projektów
- `Directory.Build.props` — create — wspólne propsy (`TargetFramework=net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `LangVersion=latest`) dla wszystkich projektów
- `Logopedia.Core/GlobalUsings.cs` — create — globalne usingi (`System.ComponentModel.DataAnnotations`, `Microsoft.EntityFrameworkCore`)
- `Logopedia.Infrastructure/GlobalUsings.cs` — create — globalne usingi (`Logopedia.Core.Common`, `Logopedia.Core.Data`, `Logopedia.Core.Data.Entities`, `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.Configuration`, `Microsoft.Extensions.Logging`)
- `Logopedia.Shared.UI/_Imports.razor` — create — `@using` dla MudBlazor, Microsoft.AspNetCore.Components.*, Logopedia.Core.*

## Checklist
- [ ] Wykonaj `git mv DocumentShop.sln Logopedia.sln` (przenieś solution file, zachowując git history)
- [ ] Utwórz folder `Logopedia.Core/` w katalogu głównym (obok `DocumentShop.Web/`)
- [ ] Utwórz `Logopedia.Core/Logopedia.Core.csproj` z `<Project Sdk="Microsoft.NET.Sdk">`, sekcją `<FrameworkReference Include="Microsoft.AspNetCore.App" />` oraz PackageReference do: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.5, `Microsoft.EntityFrameworkCore.Design` 10.0.7 (PrivateAssets=all), `Microsoft.EntityFrameworkCore.Tools` 10.0.5, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.1
- [ ] Utwórz folder `Logopedia.Infrastructure/` i plik `Logopedia.Infrastructure/Logopedia.Infrastructure.csproj` z `<Project Sdk="Microsoft.NET.Sdk">`, FrameworkReference `Microsoft.AspNetCore.App` oraz PackageReference do: `Hangfire.AspNetCore` 1.8.23, `Hangfire.Core` 1.8.23, `Hangfire.PostgreSql` 1.21.1, `HtmlSanitizer` 9.0.892, `MailKit` 4.16.0, `Markdig` 1.1.3, `SkiaSharp` 3.119.2, `SkiaSharp.NativeAssets.Linux` 3.119.2
- [ ] Dodaj do `Logopedia.Infrastructure.csproj` `<ProjectReference Include="..\Logopedia.Core\Logopedia.Core.csproj" />`
- [ ] Utwórz folder `Logopedia.Shared.UI/` i plik `Logopedia.Shared.UI/Logopedia.Shared.UI.csproj` z `<Project Sdk="Microsoft.NET.Sdk.Razor">`, `<TargetFramework>net10.0</TargetFramework>`, PackageReference do `MudBlazor` 9.4.0, `Extensions.MudBlazor.StaticInput` 4.1.0, `Microsoft.AspNetCore.Components.Authorization` (10.0.x), `Microsoft.AspNetCore.Components.Web` (10.0.x)
- [ ] Dodaj do `Logopedia.Shared.UI.csproj` ProjectReference do `Logopedia.Core` i `Logopedia.Infrastructure`
- [ ] Wykonaj `git mv DocumentShop.Web Logopedia.Web` (rename folderu projektu Web zachowując git history)
- [ ] Wykonaj `git mv Logopedia.Web/DocumentShop.Web.csproj Logopedia.Web/Logopedia.Web.csproj`
- [ ] W `Logopedia.Web/Logopedia.Web.csproj`: usuń PackageReference do `Hangfire.*`, `HtmlSanitizer`, `MailKit`, `Markdig`, `MudBlazor` (zostają w bibliotekach); zachowaj `Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.EntityFrameworkCore.Tools`, `Npgsql.EntityFrameworkCore.PostgreSQL`
- [ ] W `Logopedia.Web/Logopedia.Web.csproj` zaktualizuj `<AssemblyAttribute Include="System.Runtime.CompilerServices.InternalsVisibleTo">` z `DocumentShop.Tests` na `Logopedia.Tests`
- [ ] Dodaj do `Logopedia.Web.csproj` ProjectReference do `Logopedia.Core`, `Logopedia.Infrastructure`, `Logopedia.Shared.UI`
- [ ] Wykonaj `git mv DocumentShop.Tests Logopedia.Tests`
- [ ] Wykonaj `git mv Logopedia.Tests/DocumentShop.Tests.csproj Logopedia.Tests/Logopedia.Tests.csproj`
- [ ] W `Logopedia.Tests/Logopedia.Tests.csproj` zamień `<ProjectReference Include="..\DocumentShop.Web\DocumentShop.Web.csproj" />` na 4 ProjectReference do: `Logopedia.Core`, `Logopedia.Infrastructure`, `Logopedia.Shared.UI`, `Logopedia.Web`
- [ ] Utwórz `Directory.Build.props` w katalogu głównym z `<TargetFramework>net10.0</TargetFramework>`, `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<LangVersion>latest</LangVersion>` — usuń duplikujące się ustawienia z csprojów po dodaniu
- [ ] Otwórz `Logopedia.sln` i podmień wszystkie wystąpienia `DocumentShop.Web` → `Logopedia.Web`, `DocumentShop.Tests` → `Logopedia.Tests` w sekcji `Project(...)`; dodaj nowe wpisy `Project(...) = "Logopedia.Core"`, `"Logopedia.Infrastructure"`, `"Logopedia.Shared.UI"` z nowymi GUID-ami (wygeneruj przez `uuidgen` lub użyj VS)
- [ ] Zaktualizuj sekcję `GlobalSection(ProjectConfigurationPlatforms)` w `Logopedia.sln` o entry Debug/Release dla 3 nowych projektów
- [ ] Utwórz `Logopedia.Core/GlobalUsings.cs` z `global using System.ComponentModel.DataAnnotations;` `global using Microsoft.EntityFrameworkCore;`
- [ ] Utwórz `Logopedia.Infrastructure/GlobalUsings.cs` z `global using Logopedia.Core.Common;` `global using Logopedia.Core.Data;` `global using Logopedia.Core.Data.Entities;` `global using Microsoft.Extensions.DependencyInjection;` `global using Microsoft.Extensions.Configuration;` `global using Microsoft.Extensions.Logging;` `global using Microsoft.Extensions.Options;`
- [ ] Utwórz `Logopedia.Shared.UI/_Imports.razor` z `@using Microsoft.AspNetCore.Components` `@using Microsoft.AspNetCore.Components.Authorization` `@using Microsoft.AspNetCore.Components.Forms` `@using Microsoft.AspNetCore.Components.Routing` `@using Microsoft.AspNetCore.Components.Web` `@using MudBlazor` `@using Logopedia.Core.Common` `@using Logopedia.Core.Data.Entities` `@using Logopedia.Core.Models`
- [ ] Dodaj do `Logopedia.Core/Logopedia.Core.csproj` `<RootNamespace>Logopedia.Core</RootNamespace>` i `<AssemblyName>Logopedia.Core</AssemblyName>` — analogicznie dla pozostałych projektów
- [ ] Utwórz placeholder klasę `Logopedia.Core/PlatformMarker.cs` z `namespace Logopedia.Core; public static class PlatformMarker { public const string Name = "Logopedia.Core"; }` żeby projekt skompilował się bez plików treściowych (placeholder usuwany w części 02 po przeniesieniu pierwszego pliku)
- [ ] Analogiczne placeholdery: `Logopedia.Infrastructure/PlatformMarker.cs`, `Logopedia.Shared.UI/Components/PlatformMarker.cs`
- [ ] Wykonaj `dotnet build Logopedia.sln` — musi przejść z 0 errors. Jeżeli `Logopedia.Web` nie kompiluje się (bo czeka na faktyczne przeniesienie kodu w częściach 02-04), w tym kroku ZAKOMENTUJ tymczasowo te części `Program.cs` które wymagają przeniesionych typów — odznacz w komentarzu `// TODO 02_core-domain: re-enable after migration` (komentarze będą usuwane w częściach 02-05)
- [ ] Sprawdź `git status` i potwierdź że git wykrył `R` (renames) dla `DocumentShop.sln→Logopedia.sln`, `DocumentShop.Web→Logopedia.Web`, `DocumentShop.Tests→Logopedia.Tests` — jeśli zamiast tego widzisz D + A, użyj `git mv` zamiast plain `mv`

## Compliance
Coding standards §Naming conventions (PascalCase project names, suffix `Core`/`Infrastructure`/`Shared.UI`) · Coding standards §File names (English file names — `Logopedia.*` zamiast polskich) · Licensing constraint (wszystkie PackageReference już zweryfikowane jako MIT/Apache 2.0 — bez zmian w stosunku do obecnego csproj)
