# Complete-Step Action

Use to checkpoint a single step of a multi-step feature on the **same** feature branch — commits the changes but does **not** merge to main and does **not** reset current-feature.md. Use `/feature complete` for the final step that should merge.

1. Verify the current git branch is **not** `main` (and not `master`). If it is, error: "complete-step must run on a feature branch — use /feature complete to finalize work on main".

2. Gather changed files — run `git diff --name-only HEAD` (staged + unstaged) and `git status --short` to build a complete list of modified, added, and deleted files.

3. For each changed file produce a one-to-two sentence description of **what** changed (logic added/removed, new endpoints, schema changes, etc.). Group by type if helpful (Services, Controllers, Tests, Config, …). Output this as a structured **Change summary** to the user before doing anything else:

   ```
   ## Zmienione pliki
   - DocumentShop.Web/Services/FooService.cs — added `DoSomethingAsync` method that …
   - DocumentShop.Web/Controllers/BarController.cs — new controller exposing GET /bar/{id}; validates token, streams file
   - DocumentShop.Tests/Services/FooServiceTests.cs — 3 new xUnit tests covering …
   - DocumentShop.Web/appsettings.json — added FileStorage:BasePath key
   ```

4. Stage all changes and commit with a descriptive message that names this step (e.g. `feat(<feature>): step <N> — <short description>`).

5. **Do not** reset current-feature.md, **do not** append to History, **do not** checkout main, **do not** merge, **do not** push. Stay on the current feature branch so the next step (`/feature load` + `/feature next-step`) can continue.

6. Confirm the checkpoint commit was created and remind the user that `/feature complete` is what merges and pushes the whole feature when all steps are done.
