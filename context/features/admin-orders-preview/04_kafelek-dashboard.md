# Podgląd zamówień w panelu admina — Kafelek w Dashboardzie

## Objective
Dodać do `Dashboard.razor` nowy kafelek "Zamówienia" linkujący do `/admin/orders`, spójny z istniejącymi kafelkami (Artykuły, Produkty, Kategorie, Kategorie artykułów). Część świadomie zostaje na końcu — integracja UI po dostarczeniu strony listy z części 02.

## Files
- `Logopedia.Shared.UI/Components/Admin/Dashboard.razor` — modify — dopisanie kolejnego `MudItem` z kafelkiem prowadzącym do nowej strony

## Checklist
- [ ] Otwórz `Logopedia.Shared.UI/Components/Admin/Dashboard.razor`
- [ ] W `MudGrid Class="mt-6"` dopisz piąty `MudItem xs="12" sm="6" md="4"` po istniejącym kafelku "Kategorie artykułów" (linia po `</MudItem>` w okolicach linii 56)
- [ ] Markup nowego kafelka 1:1 wg wzoru pozostałych kafelków: `<MudCard Class="ds-card-hover" Style="cursor: pointer;">` z `MudCardContent` zawierającym `<MudText Typo="Typo.h6">Zamówienia</MudText>` i `<MudText Typo="Typo.body2">Przeglądaj zamówienia użytkowników</MudText>`
- [ ] `MudCardActions` zawiera `<MudButton Color="Color.Primary" StartIcon="@Icons.Material.Filled.Receipt" Href="/admin/orders">Zarządzaj zamówieniami</MudButton>` (ikona `Receipt` zgodnie z UI guidelines §6 dla kontekstu "Zamówienia")
- [ ] Nie zmieniaj istniejących czterech kafelków — to dodatek, nie modyfikacja
- [ ] Po zmianie zweryfikuj wizualnie w przeglądarce (`dotnet run --project Logopedia.Web --launch-profile http`, `http://localhost:5085/admin`) że nowy kafelek pojawił się w siatce i prowadzi do `/admin/orders`

## Compliance
UI guidelines §6 Ikonografia · UI guidelines §10 Teksty UI (język polski)
