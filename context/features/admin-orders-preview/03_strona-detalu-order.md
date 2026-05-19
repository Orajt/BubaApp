# Podgląd zamówień w panelu admina — Strona detalu `/admin/orders/{id}`

## Objective
Utworzyć stronę admina `/admin/orders/{id:int}` pokazującą wszystkie dane pojedynczego zamówienia: nagłówek (ID, status, data, e-mail klienta, PayU OrderId), tabelę pozycji (nazwa produktu, cena jednostkowa, ilość, suma per pozycja) oraz status tokenu pobrania dla każdej pozycji. Strona konsumuje `IOrderService.GetByIdWithDetailsAsync` z części 01.

## Files
- `Logopedia.Shared.UI/Components/Admin/Pages/OrderDetail.razor` — create — markup szczegółów zamówienia (`@page "/admin/orders/{id:int}"`, `@rendermode InteractiveServer`)
- `Logopedia.Shared.UI/Components/Admin/Pages/OrderDetail.razor.cs` — create — code-behind z DI i ładowaniem danych
- `Logopedia.Shared.UI/Components/Admin/Pages/OrderDetail.razor.css` — create — scoped style dla sekcji nagłówka i kart statusu

## Checklist
- [ ] Utwórz `OrderDetail.razor` z dyrektywami: `@page "/admin/orders/{id:int}"`, `@rendermode InteractiveServer`, `@using Logopedia.Core.Data.Entities`, na górze `<AdminProviders/>`
- [ ] Dodaj górny pasek powrotu: `<MudButton StartIcon="@Icons.Material.Filled.ArrowBack" Variant="Variant.Text" Href="/admin/orders" Class="mb-2">Wróć do listy</MudButton>`
- [ ] Obsłuż trzy stany w markupie: `@if (_isLoading)` → `<MudProgressCircular Color="Color.Primary" Indeterminate="true" />`, `@else if (_errorMessage is not null)` → `<MudAlert Severity="Severity.Error">@_errorMessage</MudAlert>`, `@else if (_order is not null)` → karta z danymi
- [ ] Karta nagłówka: `<MudPaper Elevation="1" Class="pa-4 mb-4">`, `MudText Typo="Typo.h4">Zamówienie #@_order.Id</MudText>`, poniżej `MudGrid` z polami: Status (`MudChip` jak w liście, użyj `GetStatusColor` + `GetStatusLabel`), Data utworzenia (`@_order.CreatedAt.ToString("dd.MM.yyyy HH:mm")`), E-mail klienta (`@(_order.User?.Email ?? "—")`), PayU OrderId (`@(string.IsNullOrEmpty(_order.PayUOrderId) ? "—" : _order.PayUOrderId)`), Suma zamówienia (sformatowana w PLN)
- [ ] Tabela pozycji: `<MudTable Items="_order.OrderItems" Dense="true" Hover="true">` z kolumnami `MudTh`: "Produkt", "Cena jednostkowa", "Ilość", "Suma", "Status pobrania"
- [ ] W `<RowTemplate>` pozycji: `MudTd DataLabel="Produkt">@(context.Product?.Name ?? "—")</MudTd>`, `MudTd DataLabel="Cena jednostkowa">@FormatPln(context.UnitPrice)</MudTd>`, `MudTd DataLabel="Ilość">@context.Quantity</MudTd>`, `MudTd DataLabel="Suma">@FormatPln(context.UnitPrice * context.Quantity)</MudTd>`
- [ ] Kolumna "Status pobrania" renderuje wynik metody `RenderTokenStatus(context.FileAccessToken)`: zwraca `MudChip` z odpowiednim kolorem i etykietą według mapy: `null` → szary `MudChip` "Brak tokenu"; `UsedAt != null` → `Color.Success` "Użyty (`UsedAt:dd.MM.yyyy HH:mm`)"; `UsedAt == null && ExpiresAt < DateTime.UtcNow` → `Color.Error` "Wygasł"; pozostałe → `Color.Info` "Aktywny (do `ExpiresAt:dd.MM.yyyy HH:mm`)"
- [ ] Utwórz `OrderDetail.razor.cs` jako `public partial class OrderDetail : ComponentBase` w namespace `Logopedia.Shared.UI.Components.Admin.Pages`
- [ ] Wstrzyknij `[Inject] private IOrderService OrderService { get; set; } = default!;` i `[Inject] private NavigationManager Nav { get; set; } = default!;`
- [ ] Zadeklaruj `[Parameter] public int Id { get; set; }` — odpowiada parametrowi route'a `{id:int}`
- [ ] Zadeklaruj pola: `private Order? _order;`, `private bool _isLoading = true;`, `private string? _errorMessage;`, `private static readonly CultureInfo _polishCulture = CultureInfo.GetCultureInfo("pl-PL");`
- [ ] Zaimplementuj `OnParametersSetAsync`: ustaw `_isLoading = true`, wywołaj `var result = await OrderService.GetByIdWithDetailsAsync(Id);`, gdy `result.IsSuccess` ustaw `_order = result.Value`, w przeciwnym razie ustaw `_errorMessage = result.ErrorMessage ?? "Nie udało się załadować zamówienia.";`, na końcu `_isLoading = false;`
- [ ] Zaimplementuj `GetStatusColor`, `GetStatusLabel`, `FormatPln(decimal value)`, `RenderTokenStatus(FileAccessToken? token)` — `FormatPln` zwraca `string.Format(_polishCulture, "{0:C}", value)`
- [ ] `RenderTokenStatus` zwraca `RenderFragment` — zbuduj go ręcznie przez `RenderTreeBuilder` LUB alternatywnie umieść logikę chip-a inline w `.razor` w bloku `@switch`; preferuj inline w `.razor`, wtedy w `.cs` zostaw jedynie pomocnicze `GetTokenStatus(...)` zwracające `(Color color, string label)`
- [ ] `OrderDetail.razor.css` — scoped style dla `.order-header` (padding, separator), bez inline `style=` dla nietrywialnych styli
- [ ] Nie wstrzykuj `ApplicationDbContext` ani nie wywołuj EF bezpośrednio z code-behind — cała logika odczytu przez `IOrderService`

## Compliance
Coding standards §Blazor component structure · Coding standards §Rendering modes · Coding standards §Service layer · UI guidelines §9 Komunikaty i stany puste · UI guidelines §10 Teksty UI (język polski)
