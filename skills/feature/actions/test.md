# Test Action

1. Read current-feature.md to understand what was implemented
2. Identify Services and domain logic added/modified for this feature
3. Check if tests already exist for these classes in DocumentShop.Tests
4. For classes without tests that have testable logic, write unit tests:
   - Create unit tests using xUnit
   - Focus on Services/ and domain logic — do not test Blazor components directly
   - Test happy path and error cases
   - Do not write tests just to write them. Use your best judgement
5. Run `dotnet test DocumentShop.Tests` to verify all tests pass
6. Report test coverage for the new feature code
