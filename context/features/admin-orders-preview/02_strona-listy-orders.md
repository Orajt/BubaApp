# Podgląd zamówień w panelu admina — Strona listy `/admin/orders`

## Objective
Utworzyć stronę admina `/admin/orders` z paginowaną tabelą zamówień (wzór analogiczny do `ArticleList`), z filtrami po fragmencie adresu e-mail klienta i po `OrderStatus`. Strona konsumuje wyłącznie `IOrderService.GetPagedAsync` z części 01 — nie zawiera własnych zapytań do EF.

## Files
- `Logopedia.Shared.UI/Components/Admin/Pages/OrderList.razor` — create — markup listy zamówień (`@page "/admin/orders"`, `@rendermode InteractiveServer`)
- `Logopedia.Shared.UI/Components/Admin/Pages/OrderList.razor.cs` — create — code-behind z DI, ładowaniem danych i obsługą filtrów
- `Logopedia.Shared.UI/Components/Admin/Pages/OrderList.razor.css` — create — scoped style (np. chip statusu, kolumna sumy)

## Checklist
- [ ] Utwórz `OrderList.razor` z dyrektywami: `@page "/admin/orders"`, `@rendermode InteractiveServer`, `@using Logopedia.Core.Data.Entities`, na górze `<AdminProviders/>`
- [ ] Utwórz nagłówek sekcji: `<div class="d-flex justify-space-between align-center mb-4"><MudText Typo="Typo.h4">Zamówienia</MudText></div>` (bez przycisku "Dodaj" — feature jest read-only)
- [ ] Dodaj wiersz filtrów `MudGrid` (`Spacing="2"` `Class="mb-4"`): `MudItem xs="12" sm="6" md="4"` zawiera `MudTextField` (`Label="Szukaj po e-mailu"`, `Variant="Variant.Outlined"`, `Immediate="true"`, `DebounceInterval="300"`, `Adornment="Adornment.End"`, `AdornmentIcon="@Icons.Material.Filled.Search"`, `@bind-Value="_emailQuery"`, `@bind-Value:after="OnFilterChangedAsync"`)
- [ ] Drugi `MudItem xs="12" sm="6" md="4"` zawiera `MudSelect<OrderStatus?>` (`Label="Status"`, `Variant="Variant.Outlined"`, `Clearable="true"`, `@bind-Value="_statusFilter"`, `@bind-Value:after="OnFilterChangedAsync"`) z opcjami: `MudSelectItem Value="@((OrderStatus?)null)">Wszystkie</MudSelectItem>`, `Pending` → "Oczekujące", `Completed` → "Opłacone", `Cancelled` → "Anulowane"
- [ ] Dodaj `MudTable @ref="_table" T="Order" ServerData="LoadOrdersAsync" RowsPerPage="10" Hover="true"` (analogicznie do `ArticleList`)
- [ ] Kolumny w `<HeaderContent>`: `MudTh`: "ID", "Data", "E-mail", "Status", "Suma", "PayU OrderId", pusty `MudTh` na akcję
- [ ] W `<RowTemplate>` wstaw kolejno: `MudTd DataLabel="ID">@context.Id</MudTd>`, `MudTd DataLabel="Data">@context.CreatedAt.ToString("dd.MM.yyyy HH:mm")</MudTd>`, `MudTd DataLabel="E-mail">@(context.User?.Email ?? "—")</MudTd>`
- [ ] Kolumna Status: `MudChip` z `Size="Size.Small"` i `Color` mapowanym przez metodę `GetStatusColor(context.Status)` (Pending → `Color.Warning`, Completed → `Color.Success`, Cancelled → `Color.Error`) oraz etykietą z `GetStatusLabel(context.Status)` (Pending → "Oczekujące", Completed → "Opłacone", Cancelled → "Anulowane")
- [ ] Kolumna Suma: `MudTd DataLabel="Suma">@FormatTotal(context)</MudTd>` — metoda `FormatTotal` zwraca `string.Format(_polishCulture, "{0:C}", context.OrderItems.Sum(oi => oi.UnitPrice * oi.Quantity))`
- [ ] Kolumna PayU OrderId: `MudTd DataLabel="PayU OrderId">@(string.IsNullOrEmpty(context.PayUOrderId) ? "—" : context.PayUOrderId)</MudTd>`
- [ ] Kolumna akcji: `MudButton Size="Size.Small" Color="Color.Primary" StartIcon="@Icons.Material.Filled.Visibility" OnClick="@(() => Nav.NavigateTo($"/admin/orders/{context.Id}"))">Zobacz</MudButton>`
- [ ] Dodaj `<PagerContent><MudTablePager /></PagerContent>` na końcu `MudTable`
- [ ] Utwórz `OrderList.razor.cs` jako `public partial class OrderList : ComponentBase` w namespace `Logopedia.Shared.UI.Components.Admin.Pages`
- [ ] Wstrzyknij `[Inject] private IOrderService OrderService { get; set; } = default!;` i `[Inject] private NavigationManager Nav { get; set; } = default!;`
- [ ] Zadeklaruj pola: `private MudTable<Order> _table = default!;`, `private string? _emailQuery;`, `private OrderStatus? _statusFilter;`, `private static readonly CultureInfo _polishCulture = CultureInfo.GetCultureInfo("pl-PL");`
- [ ] Zaimplementuj `LoadOrdersAsync(TableState state, CancellationToken ct)` zwracające `TableData<Order>`: wywołaj `OrderService.GetPagedAsync(state.Page + 1, state.PageSize, _emailQuery, _statusFilter)`, zmapuj na `new TableData<Order> { Items = result.Value ?? [], TotalItems = result.TotalCount }`
- [ ] Zaimplementuj `OnFilterChangedAsync` jako `private Task OnFilterChangedAsync() => _table.ReloadServerData();`
- [ ] Zaimplementuj `GetStatusColor(OrderStatus status)` i `GetStatusLabel(OrderStatus status)` zgodnie z mapowaniem opisanym wyżej
- [ ] Zaimplementuj `FormatTotal(Order order)` zwracającą sformatowaną sumę w PLN przy użyciu `_polishCulture`
- [ ] Plik `OrderList.razor.css` — zostaw pusty (lub dodaj jedynie `.mud-table { border-radius: 8px; }` jeśli potrzebne); brak inline `style=` dla nietrywialnych styli zgodnie ze standardami
- [ ] Nie wstrzykuj `ApplicationDbContext` ani nie wywołuj EF bezpośrednio z code-behind — cała logika odczytu przez `IOrderService`

## Compliance
Coding standards §Blazor component structure · Coding standards §Rendering modes · Coding standards §Dependency injection placement · UI guidelines §3 Układ globalny · UI guidelines §10 Teksty UI (język polski)
