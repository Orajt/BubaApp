# Podgląd zamówień w panelu admina — Testy

## Objective
Pokryć xUnit testami nowe metody `OrderService.GetPagedAsync` i `OrderService.GetByIdWithDetailsAsync` z części 01. Warstwa Blazor nie jest testowana (zgodnie z `CLAUDE.md > Adaptations`).

## Files
- `Logopedia.Tests/Services/OrderServicePagedTests.cs` — create — testy paginacji, filtrów e-mail i statusu
- `Logopedia.Tests/Services/OrderServiceDetailTests.cs` — create — testy `GetByIdWithDetailsAsync` (load relations, NotFound)

## Checklist
- [ ] Utwórz `OrderServicePagedTests` z konstruktorem budującym `DbContextOptionsBuilder<ApplicationDbContext>` z `UseInMemoryDatabase($"orders-paged-{Guid.NewGuid()}")` i `TestDbContextFactory` z `Logopedia.Tests/Helpers/`
- [ ] W każdym teście utwórz `OrderService` z fake'ami: `Mock<ICartService>`, `Mock<IFileDeliveryService>`, `Mock<IEmailService>`, `Mock<ILogger<OrderService>>` (te zależności nie są używane w czytaniu, ale wymagane przez konstruktor)
- [ ] Test `GetPagedAsync_returns_orders_sorted_by_createdat_desc`: seeduj 3 zamówienia z różnymi `CreatedAt`, wywołaj `GetPagedAsync(1, 10, null, null)`, sprawdź że `Value[0].CreatedAt > Value[1].CreatedAt > Value[2].CreatedAt` i `TotalCount == 3`
- [ ] Test `GetPagedAsync_filters_by_email_substring_case_insensitive`: seeduj 3 użytkowników (`alice@a.com`, `bob@b.com`, `Alicja@c.com`), 1 zamówienie per użytkownik, wywołaj `GetPagedAsync(1, 10, "ali", null)`, sprawdź że `TotalCount == 2` i wszystkie wyniki mają e-mail zawierający "ali" (case-insensitive)
- [ ] Test `GetPagedAsync_filters_by_status`: seeduj 3 zamówienia ze statusami `Pending`, `Completed`, `Cancelled`, wywołaj `GetPagedAsync(1, 10, null, OrderStatus.Completed)`, sprawdź że `Value.Count == 1` i `Value[0].Status == OrderStatus.Completed`
- [ ] Test `GetPagedAsync_combines_email_and_status_filters`: seeduj 4 zamówienia (2 dla `alice@a.com` ze statusami Pending+Completed, 2 dla `bob@b.com` ze statusami Pending+Completed), wywołaj `GetPagedAsync(1, 10, "alice", OrderStatus.Pending)`, sprawdź `TotalCount == 1`
- [ ] Test `GetPagedAsync_paginates_results`: seeduj 25 zamówień, wywołaj `GetPagedAsync(2, 10, null, null)`, sprawdź `Value.Count == 10`, `TotalCount == 25`, `Page == 2`, `PageSize == 10`
- [ ] Test `GetPagedAsync_returns_validation_failure_when_page_less_than_one`: wywołaj `GetPagedAsync(0, 10, null, null)`, sprawdź `IsFailure == true` i `ErrorType == ErrorType.Validation`
- [ ] Test `GetPagedAsync_returns_validation_failure_when_pagesize_out_of_range`: wywołaj `GetPagedAsync(1, 0, null, null)` i `GetPagedAsync(1, 101, null, null)`, oba mają zwrócić `IsFailure == true` z `ErrorType.Validation`
- [ ] Utwórz `OrderServiceDetailTests` z analogicznym setupem (InMemory + `TestDbContextFactory`)
- [ ] Test `GetByIdWithDetailsAsync_returns_order_with_user_items_products_and_tokens`: seeduj 1 zamówienie z 2 `OrderItem` (każdy z `Product`), do jednej pozycji dołącz `FileAccessToken`, wywołaj `GetByIdWithDetailsAsync(orderId)`, sprawdź że `Value.User != null`, `Value.OrderItems.Count == 2`, każda pozycja ma `Product != null`, dokładnie jedna pozycja ma `FileAccessToken != null`
- [ ] Test `GetByIdWithDetailsAsync_returns_not_found_for_missing_order`: wywołaj `GetByIdWithDetailsAsync(999)` na pustej bazie, sprawdź `IsFailure == true`, `ErrorType == ErrorType.NotFound`, `ErrorMessage` zawiera id 999
- [ ] Test `GetByIdWithDetailsAsync_returns_order_without_token_when_none_generated`: seeduj zamówienie bez `FileAccessToken`, wywołaj metodę, sprawdź że `Value.OrderItems[0].FileAccessToken == null`
- [ ] Uruchom `dotnet test Logopedia.Tests --filter "FullyQualifiedName~OrderServicePagedTests"` i `dotnet test Logopedia.Tests --filter "FullyQualifiedName~OrderServiceDetailTests"` — oba muszą przejść
- [ ] Implementacja serwisu (część 01) używa `o.User.Email.ToLower().Contains(q)` — kompatybilne zarówno z InMemory jak i z Npgsql, więc test `case_insensitive` można uruchomić bez dodatkowych przełączników providera

## Compliance
Coding standards §Tests · CLAUDE.md §Adaptations for this .NET project (xUnit, `dotnet test Logopedia.Tests`)
