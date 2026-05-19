# Podgląd zamówień w panelu admina

## Overview
Admin otrzymuje w panelu nowy kafelek "Zamówienia" prowadzący do listy zamówień użytkowników z filtrowaniem po adresie e-mail klienta i po statusie zamówienia oraz osobny widok szczegółów, w którym widać wszystkie dane zamówienia, listę zakupionych produktów i status tokenów pobrania.

## Goals
- [ ] Nowy kafelek "Zamówienia" w `Dashboard.razor` linkujący do `/admin/orders`
- [ ] Strona `/admin/orders` z `MudTable` (ServerData, paginacja po 10) i kolumnami: ID, Data, E-mail, Status, Suma, PayU OrderId, akcja "Zobacz"
- [ ] Filtrowanie listy po fragmencie adresu e-mail kupującego (case-insensitive)
- [ ] Filtrowanie listy po pojedynczym `OrderStatus` (Wszystkie / Pending / Completed / Cancelled)
- [ ] Sortowanie domyślne po `CreatedAt DESC`
- [ ] Strona `/admin/orders/{id:int}` z pełnymi danymi zamówienia (ID, status, data, e-mail klienta, PayU OrderId) i tabelą pozycji (nazwa produktu, cena jednostkowa, ilość, suma per pozycja, status tokenu pobrania)
- [ ] Status tokenu w detalu pokazuje: Wygenerowany (z `ExpiresAt`), Użyty (z `UsedAt`), Wygasły, lub Brak (gdy token jeszcze nie został wygenerowany)
- [ ] Lista i detal są dostępne tylko dla użytkowników z rolą `Admin`
- [ ] xUnit testy `OrderService.GetPagedAsync` i `OrderService.GetByIdWithDetailsAsync` przechodzą

## Parts
- [01 — Serwis i logika](01_serwis-i-logika.md) — rozszerzenie `IOrderService` o paginowane wyszukiwanie i pobranie detalu z tokenami
- [02 — Strona listy `/admin/orders`](02_strona-listy-orders.md) — nowa strona `OrderList.razor` z `MudTable`, filtrami e-mail i status
- [03 — Strona detalu `/admin/orders/{id}`](03_strona-detalu-order.md) — nowa strona `OrderDetail.razor` pokazująca dane zamówienia + pozycje + status tokenów
- [04 — Kafelek w Dashboardzie](04_kafelek-dashboard.md) — dodanie kafelka "Zamówienia" w `Dashboard.razor`
- [05 — Testy](05_testy.md) — xUnit testy dla nowych metod `OrderService`

## Notes
- Zamówienia są read-only w panelu admina — żadnych akcji edycji/anulowania/usuwania w tej iteracji.
- `ApplicationUser` to czyste `IdentityUser`, brak pola "imię i nazwisko" — wyszukiwanie i wyświetlanie używa `Email`.
- Encje: `Order` (Id, UserId, Status, PayUOrderId, CreatedAt) → `OrderItem` (ProductId, UnitPrice, Quantity) → `FileAccessToken` (1:1 z `OrderItem`, pola `ExpiresAt`, `UsedAt`).
- `Suma` zamówienia liczona w pamięci jako `OrderItems.Sum(oi => oi.UnitPrice * oi.Quantity)`.
- Brak zmian w schemacie bazy — feature wyłącznie odczytuje istniejące dane.
- Brak integracji z PayU / e-mail / file delivery (poza odczytem `FileAccessToken.ExpiresAt`/`UsedAt`).
- Routing: nowe strony to `.razor` z `@page "/admin/orders"` i `@page "/admin/orders/{id:int}"`, w `Logopedia.Shared.UI/Components/Admin/Pages/`. Router w `Logopedia.Web/Components/Routes.razor` już ma `AdditionalAssemblies` wskazujące na `Logopedia.Shared.UI` (zgodnie ze standardami) — żadna dodatkowa konfiguracja nie jest potrzebna.
- Autoryzacja: panel `/admin/*` ma już zabezpieczenia (rolą `Admin`), egzekwowane przez `<AdminProviders/>` na każdej stronie admin.

## Acceptance
- [ ] All Goals met
- [ ] Follows coding-standards-quick.md
- [ ] Follows ui-instructions-quick.md
- [ ] xUnit tests pass
