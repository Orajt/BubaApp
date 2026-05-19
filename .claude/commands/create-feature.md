---
description: Create a new feature spec as multiple numbered files in context/features/<slug>/
argument-hint: <feature-name-or-description>
---

## Task

Create a feature spec directory based on the arguments: $ARGUMENTS

---

## Instructions

### 1. Validate input

If `$ARGUMENTS` is empty, stop with an error:
> "Usage: /create-feature <name or description>  
> Example: /create-feature product-category  
> Example: /create-feature 'Admin może filtrować produkty po kategorii'"

### 2. Determine directory name and feature title

- If `$ARGUMENTS` is a **single word or hyphenated slug** (no spaces): use it directly as the slug and convert to a human-readable title (e.g. `product-category` → "Product Category").
- If `$ARGUMENTS` is a **multi-word description**: convert to a slug by lowercasing and replacing spaces with hyphens (e.g. `Admin filtruje produkty` → `admin-filtruje-produkty`), use the original description as the feature title.

Target directory: `context/features/<slug>/`

If the directory already exists, stop with an error:
> "Directory context/features/<slug>/ already exists. Edit it directly or choose a different name."

### 3. Analyse the project context

Read the following files to understand the domain, architecture, and design rules before generating the spec:

- `context/coding-standards.md` (or `coding-standards-quick.md`)
- `context/ui-instructions.md` (or `ui-instructions-quick.md`)
- `CLAUDE.md` — for stack, entity definitions, and existing services

Use this context to:
- Identify which **existing files** are likely to be modified (Services/, Components/Pages/, Data/, etc.)
- Identify whether **new files** are needed
- Map changes to **logical areas** within the .NET / Blazor / MudBlazor stack

### 4. Decompose into logical parts

Analyse the feature scope and split it into **3–7 self-contained parts**, each covering one architectural layer. Parts must be **ordered strictly from foundational to presentational, with cleanup last** — a later part may depend on an earlier one, never the reverse.

**Hard layering rules** (these override convenience):

1. **Backend before frontend.** Services, repositories, DTOs, sanitizers, validators, EF entities/migrations, DI registrations — all of these go in their own backend part(s). A backend part must NOT contain Blazor markup, `.razor` / `.razor.css` files, or JS interop.
2. **Reusable UI components before integration.** If the feature introduces a new shared/reusable Blazor component (e.g. `RichTextEditor`, `ProductCard`, `FilterPanel`), it gets its **own dedicated part** that creates the component in isolation — three files (`*.razor`, `*.razor.cs`, `*.razor.css`) and any matching JS — with mock/sample data only. The component must be self-contained: no edits to existing pages or forms in this part.
3. **Integration after the reusable component exists.** A separate later part wires the reusable component into existing pages/forms (replacing old controls, passing real data, hooking up events). This part may modify existing `.razor` / `.razor.cs` files but must NOT define new shared components.
4. **Cleanup is always the last part.** If the feature replaces or supersedes any existing component, file, service, or DB column, the **final** numbered part is `NN_cleanup.md` and contains ONLY deletions/removals/grep-verifications. Never mix cleanup with implementation.
5. **Tests** (`testy`) sit just before cleanup, after all implementation parts are done.

Typical parts for this stack — pick the ones that apply, in this order:

| # | Area slug | When to include |
|---|-----------|-----------------|
| 01 | `model-i-migracja` | any new/changed entity or EF migration |
| 02 | `serwis-i-logika` | new/changed service, repository, domain logic, sanitizer/validator, DI registrations — **backend only** |
| 03 | `dto-i-modele-formularzy` | new DTOs, view models, request/response shapes — **no markup** |
| 04 | `komponent-reuzywalny-<nazwa>` | a single shared Blazor component built in isolation (one part per reusable component; add 04, 05, ... as needed) |
| 0X | `integracja-ui` | wire reusable components into existing pages/forms; modify existing pages |
| 0X | `integracje-zewnetrzne` | PayU / email / file-delivery hooks (only when feature touches them) |
| 0X | `testy` | xUnit tests for services/domain — second-to-last |
| 0X | `cleanup` | delete superseded files/components, remove dead code — **always last, deletions only** |

Choose the set of parts that matches **this specific feature**. Do not include parts that are not needed. Skip cleanup if nothing is being replaced. If multiple distinct reusable components are introduced, give each one its own `komponent-reuzywalny-<nazwa>` part.

Name each file `NN_<area-slug>.md` (lowercase, Polish or mixed, matching the area content).
Examples: `01_model-i-migracja.md`, `02_serwis-i-logika.md`, `03_komponent-reuzywalny-rich-text-editor.md`, `04_integracja-ui.md`, `05_testy.md`, `06_cleanup.md`

**Self-check before writing files** — for each part you planned, confirm:
- Does any backend part touch a `.razor` file? → move that work to an integration part.
- Does any reusable-component part edit an existing page or form? → move those edits to integration.
- Does any implementation part contain a "delete" / "usuń" item? → move it to cleanup.
- Is cleanup anywhere except the last position? → reorder.

### 5. Write the index file

Write `context/features/<slug>/index.md` with this structure:

```
# <Feature Title>

## Overview
[1-2 sentences describing exactly what this feature does and the user value it delivers]

## Goals
- [ ] [Concrete, verifiable goal]
- [ ] [...]

## Parts
- [01 — <Part title>](01_<area-slug>.md) — [one-line scope summary]
- [02 — <Part title>](02_<area-slug>.md) — [one-line scope summary]
- [...]

## Notes
[Database schema changes, new API endpoints, edge cases, integration points, PayU/email/file-delivery hooks if relevant — leave blank if none]

## Acceptance
- [ ] All Goals met
- [ ] Follows coding-standards-quick.md
- [ ] Follows ui-instructions-quick.md
- [ ] xUnit tests pass
```

### 6. Write each part file

For each part write `context/features/<slug>/NN_<area-slug>.md` using this template:

```
# <Feature Title> — <Part Title>

## Objective
[One sentence: what this part achieves and why it must be done before the next part]

## Files
- `path/to/File.cs` — [create / modify] — [one-line reason]
- `path/to/Component.razor` — [create / modify] — [one-line reason]

## Checklist
- [ ] [Specific, actionable sub-task — not "implement logic"]
- [ ] [...]

## Compliance
Coding standards §[relevant section] · UI guidelines §[relevant section if UI]
```

Rules for all part files:
- **Files** must use real paths that exist (or are expected to exist) in the project — verify against CLAUDE.md structure
- **Checklist items** must be specific and verifiable (e.g. "Dodaj kolumnę `Category` (string, max 64) do tabeli `Products` i wygeneruj migrację EF")
- **Compliance** must name the correct section (e.g. "Coding standards §Services", "UI guidelines §Forms")
- All UI-facing text in checklist items must be in **Polish**
- If the feature touches PayU, email, or file delivery — mention the integration in the relevant part's checklist and in `index.md` Notes

Layer-specific rules:
- **Backend parts** (`serwis-i-logika`, `model-i-migracja`, `dto-i-modele-formularzy`, `integracje-zewnetrzne`):
  - Files list contains only `.cs` files (entities, services, interfaces, DTOs, DI registration in `Program.cs`, EF migrations).
  - No `.razor`, `.razor.cs`, `.razor.css`, or `.js` paths allowed.
  - Checklist must include DI registration if a new service is introduced.
- **Reusable-component parts** (`komponent-reuzywalny-<nazwa>`):
  - Files list contains exactly the three component files (`.razor`, `.razor.cs`, `.razor.css`) plus optional companion JS / model files for that component, all marked `create`.
  - No edits to existing pages or forms — those belong to integration.
  - Checklist must define the component's `[Parameter]` API (inputs/outputs) explicitly.
  - Component must be demonstrable in isolation (sample/mock values, no consumer wiring).
- **Integration parts** (`integracja-ui`):
  - Files list contains only `modify` entries on existing `.razor` / `.razor.cs` pages or shells.
  - Checklist describes replacing old controls with the reusable component, binding real data, handling events. No new shared components defined here.
- **Cleanup parts** (`cleanup`):
  - Always the highest-numbered file.
  - Files list contains only `delete` entries (or `modify` to remove a now-dead reference/registration).
  - Checklist starts with a grep verification step (e.g. "`grep -r MarkdownEditor DocumentShop.Web` — confirm no remaining usages") before any deletion.
  - No new functionality, no behavioral changes.

### 7. Confirm

Reply with:
- The directory path created and a list of all files written
- A brief summary: how many parts, what each covers, key files touched
- A reminder: "Run `/feature load <slug>` to start working on this feature."
