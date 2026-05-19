# Podgląd zamówień w panelu admina — Serwis i logika

## Objective
Rozszerzyć `IOrderService` o dwie metody odczytu wymagane przez panel admina: paginowane wyszukiwanie zamówień z filtrami (e-mail + status) oraz pobranie pojedynczego zamówienia z pełnymi szczegółami (pozycje, produkty, tokeny pobrania, użytkownik). Ta część musi być gotowa zanim powstaną strony Blazora — strony konsumują wyłącznie publiczne API serwisu.

## Files
- `Logopedia.Infrastructure/Services/OrderService.cs` — modify — dodanie sygnatur w interfejsie `IOrderService` i implementacji w `OrderService`

## Checklist
- [ ] Dodaj do interfejsu `IOrderService` sygnaturę `Task<PagedResult<Order>> GetPagedAsync(int page, int pageSize, string? emailQuery, OrderStatus? statusFilter)` (zwraca zamówienia posortowane po `CreatedAt DESC`)
- [ ] Dodaj do interfejsu `IOrderService` sygnaturę `Task<Result<Order>> GetByIdWithDetailsAsync(int id)` (zwraca zamówienie z dołączonymi `User`, `OrderItems → Product`, `OrderItems → FileAccessToken`)
- [ ] Zaimplementuj `OrderService.GetPagedAsync`: walidacja `page >= 1` i `pageSize` w zakresie `[1, 100]` (przy naruszeniu zwróć `PagedResult<Order>.Failure(ErrorType.Validation, "...")`)
- [ ] W `GetPagedAsync` zbuduj `IQueryable<Order>` z `db.Orders.Include(o => o.User).AsNoTracking()`; dla `emailQuery` nie-pustego znormalizuj `var q = emailQuery.Trim().ToLower();` i dodaj `Where(o => o.User.Email != null && o.User.Email.ToLower().Contains(q))` (działa na PostgreSQL przez `LOWER(...) LIKE` oraz na InMemory w testach); dla `statusFilter != null` dodaj `Where(o => o.Status == statusFilter.Value)`
- [ ] W `GetPagedAsync` wykonaj `CountAsync()` na zfiltrowanym zapytaniu, posortuj `OrderByDescending(o => o.CreatedAt)`, zastosuj `Skip((page - 1) * pageSize).Take(pageSize)` i `ToListAsync()`, zwróć `PagedResult<Order>.Success(items, page, pageSize, totalCount)`
- [ ] W `GetPagedAsync` dołącz `Include(o => o.OrderItems)` aby umożliwić wyliczenie sumy zamówienia w widoku listy
- [ ] Zaimplementuj `OrderService.GetByIdWithDetailsAsync`: `await using var db = await _factory.CreateDbContextAsync();` następnie `db.Orders.Include(o => o.User).Include(o => o.OrderItems).ThenInclude(oi => oi.Product).Include(o => o.OrderItems).ThenInclude(oi => oi.FileAccessToken).AsNoTracking().FirstOrDefaultAsync(o => o.Id == id)`
- [ ] Gdy `GetByIdWithDetailsAsync` nie znajdzie zamówienia, zwróć `Result<Order>.Failure(ErrorType.NotFound, $"Nie odnaleziono zamówienia o id {id}.")`
- [ ] Sprawdź że istniejąca metoda `GetByIdAsync` pozostaje bez zmian (używana jest przez `OrderConfirmation`) — `GetByIdWithDetailsAsync` to nowa, osobna metoda
- [ ] Nie zmieniaj rejestracji DI — `OrderService` jest już zarejestrowany w `Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` (`AddLogopediaInfrastructure`) jako `services.AddScoped<IOrderService, OrderService>()`; zweryfikuj polecenie `grep -n "IOrderService" Logopedia.Infrastructure/Extensions/ServiceCollectionExtensions.cs` i potwierdź obecność wpisu

## Compliance
Coding standards §Service layer · Coding standards §DbContext in services — IDbContextFactory pattern · Coding standards §External dependencies behind interfaces
