# Load-Many Action

Loads goals from multiple part files of a multi-step feature directory into `current-feature.md`.

## Syntax

```
/feature load-many <slug> @<part> [@<part> ...]
```

Examples:
```
/feature load-many registration-email-confirmation @01 @03
/feature load-many registration-email-confirmation @02 @04 @05
```

## Steps

1. Parse $ARGUMENTS (after "load-many"):
   - First token = slug (feature directory name)
   - Remaining tokens starting with `@` = part numbers to include (e.g. `@01`, `@02`)
   - If no slug → Error: "load-many requires a slug and at least one @part"
   - If no `@` tokens → Error: "load-many requires at least one part reference like @01"

2. Resolve the feature directory: `context/features/{slug}/`
   - Must exist and contain `index.md` → Error if not found
   - Read `index.md` for the feature title (H1) and overall Goals section

3. For each `@NN` reference:
   - Expand to the matching file: first file in the directory whose name starts with `NN_` (e.g. `@01` → `01_serwis-i-logika.md`)
   - If no matching file → Error: "No part file starting with '{NN}_' found in context/features/{slug}/"
   - Read the full file to extract its goals/objectives

4. Merge goals from all selected parts:
   - Use the overall feature title from `index.md` as the H1 heading
   - Merge Goals sections from all selected part files into one flat bullet list under `## Goals`
   - Prefix each goal bullet with `[PartNN]` so origin is traceable, e.g.:
     ```
     - [01] Zarejestrowany użytkownik dostaje email z linkiem potwierdzającym
     - [03] Strona /Account/ConfirmEmail wyświetla komunikat sukcesu
     ```

5. Update `context/current-feature.md`:
   - `# Current Feature: <feature title>`
   - `## Status`: Not Started
   - `## Goals`: merged bullet list from step 4
   - `## Notes`:
     ```
     **Spec**: context/features/{slug}/index.md
     **Parts (selected)**:
     - [01 — <title>](context/features/{slug}/01_....md)
     - [03 — <title>](context/features/{slug}/03_....md)
     ```

6. Load history context — read the `## History` section of `context/current-feature.md`. If it contains entries, display them under a **Historia** heading.

7. Confirm and show summary:
   - Feature title and status
   - Which parts were loaded (with paths)
   - Total number of goals

8. **Always finish a `load-many` batch with `/feature complete-step`, never with `/feature complete`.** `load-many` is by definition used inside a multi-step feature where more parts may still be loaded later — `complete` would merge to main and reset `current-feature.md`, which is wrong while the broader feature is still in progress. Use `complete` only after the very last part of the whole feature has been implemented and reviewed.
