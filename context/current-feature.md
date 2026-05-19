# Current Feature

## Status
<!-- Not Started | In Progress | Complete -->

## Goals
<!-- Bullet points of what success looks like -->

## Notes
<!-- Additional context, constraints, or details from spec -->

## History
- **PayU Integration (sandbox + production) z przełącznikiem providera** (2026-05-17) — Real PayU REST API v2.1 integration as second IPaymentService next to MockPaymentService, switched at runtime via `Payments:Provider` flag. Includes MD5 signature verification (`OpenPayu-Signature`), status mapping, full xUnit test coverage (45 new tests, 332 total). E2E verified against sandbox: order #6 went `Pending → Completed` via real webhook. Goldenpath bug found+fixed during testing: `continueUrl` now built from `request.ContinueUrl` + HttpContext scheme+host (not from appsettings template) so the post-payment redirect lands on `/zamowienie/{orderId}` with the real ID.
- **Admin Orders Preview** (2026-05-19) — Read-only admin orders surface: `OrderService.GetPagedAsync` (email/status filter, `CreatedAt DESC`, page size 10) and `GetByIdWithDetailsAsync` (order + items + download token state). New pages `/admin/orders` (MudTable ServerData with filters and "Zobacz" action) and `/admin/orders/{id:int}` (header + items table + token status: Wygenerowany / Użyty / Wygasły / Brak). "Zamówienia" tile added to Admin Dashboard. Both pages restricted to `Admin` role. Covered by 10 new xUnit tests; full suite 342 green. No DB schema changes.
