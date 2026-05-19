# Complete Action

1. Gather changed files — run `git diff --name-only HEAD` (staged + unstaged) and `git status --short` to build a complete list of modified, added, and deleted files.

2. For each changed file produce a one-to-two sentence description of **what** changed (logic added/removed, new endpoints, schema changes, etc.). Group by type if helpful (Services, Controllers, Tests, Config, …). Output this as a structured **Change summary** to the user before doing anything else:

   ```
   ## Zmienione pliki
   - DocumentShop.Web/Services/FooService.cs — added `DoSomethingAsync` method that …
   - DocumentShop.Web/Controllers/BarController.cs — new controller exposing GET /bar/{id}; validates token, streams file
   - DocumentShop.Tests/Services/FooServiceTests.cs — 3 new xUnit tests covering …
   - DocumentShop.Web/appsettings.json — added FileStorage:BasePath key
   ```

3. Reset current-feature.md:
   - Change H1 back to `# Current Feature`
   - Clear Status, Goals, and Notes sections (leave the headings, remove content)
   - Append the feature summary as a new bullet at the **bottom** of the `## History` list — never prepend or insert above existing entries

4. Stage all changes and commit with a descriptive message.

5. Checkout to main and merge branch.