---
description: Analyse a page or component, propose UX/UI improvements, then turn the selected ones into a feature spec via /create-feature
argument-hint: <url> [opis] | <path-to-screenshot> [opis]
---

## Task

Improve the UI/UX based on: $ARGUMENTS

---

## Instructions

### 1. Validate input

If `$ARGUMENTS` is empty, stop with error:
> "Usage:
> /ux-designer http://localhost:5085/oferta 'karty produktów są za ciemne'
> /ux-designer /tmp/screenshot.png 'nagłówki wymagają poprawy'
>
> Pierwszy argument to URL (http) lub ścieżka do screenshota. Opcjonalny opis (po URL/ścieżce) zawęża zakres analizy."

### 2. Parse input

Split `$ARGUMENTS` into two parts:
- **Target** — first token: URL (starts with `http`) or screenshot path (starts with `/` and ends in `.png`/`.jpg`/`.jpeg`)
- **Focus description** — everything after the first token (may be empty). If provided, use it to prioritise and focus the UX analysis — treat it as "the user already suspects these areas need work".

If the first token is neither a URL nor a valid screenshot path, stop with the usage error from step 1.

**URL normalization:** if the target URL uses `https://localhost:5085`, silently rewrite it to `http://localhost:5085` — the Playwright MCP browser does not trust the ASP.NET dev cert. The dev profile listens on plain HTTP at port 5085 (`launchSettings.json`, profile `http`).

### 3. Pre-flight: ensure dev server is reachable (URL only)

Skip this step entirely for screenshot-path targets.

1. **Ping the server** with a single `curl -sf -o /dev/null -w "%{http_code}" http://localhost:5085 --max-time 3 || true`. If it returns `200`–`399`, the server is up — go to step 4.
2. **Otherwise start it.** Run in background (Bash with `run_in_background: true`):

   ```bash
   dotnet run --project DocumentShop.Web --launch-profile http
   ```

   - **Do NOT use `dotnet watch`** — it consumes inotify instances and reliably fails with `The configured user limit (128) on the number of inotify instances has been reached` on a typical Linux dev box. Plain `dotnet run` is enough; the skill always restarts the process itself when it edits files.
   - **Do NOT pass `--urls https://...`** — the MCP browser cannot validate the dev cert, navigation will fail with `ERR_CERT_AUTHORITY_INVALID`. The `http` launch profile binds `http://localhost:5085` exactly.
3. **Wait for readiness** with a bounded poll loop on the captured output file (use Bash, not `sleep`):

   ```bash
   until grep -q "Now listening on" <output-file>; do sleep 1; done
   ```

   Cap at ~30s — if it does not become ready, stop with: "Nie udało się uruchomić dev servera. Sprawdź `dotnet build DocumentShop.Web` i logi w <output-file>." Remember the background task id; you will stop it in step 13.
4. **Remember to use `http://`** for every subsequent Playwright `mcp__playwright__browser_navigate` call in this skill run.

### 4. Log in as Admin via Playwright (URL only)

1. Navigate to `http://localhost:5085/Account/Login`
2. Run `mcp__playwright__browser_snapshot` to get fresh element refs (the email/password textboxes change ref between sessions — never reuse refs from a previous run).
3. Use `mcp__playwright__browser_fill_form` with the refs from the fresh snapshot:
   - Email field → `admin@documentshop.local`
   - Password field → `Admin1234!`
4. Click the "Zaloguj się" submit button
5. Verify the URL is no longer `/Account/Login`

If login fails after the dev server is confirmed up, stop with: "Logowanie się nie powiodło — sprawdź czy seed danych admina jest aktualny (admin@documentshop.local / Admin1234!)."

### 5. Capture page state (URL only)

1. Navigate to the provided URL (always `http://`)
2. Take a full-page screenshot with `mcp__playwright__browser_take_screenshot` (`fullPage: true`, save under a descriptive name like `ux-<slug>-before.png`)
3. Run `mcp__playwright__browser_snapshot` to capture the accessible element tree

### 6. Read screenshot (screenshot path only)

Read the image at the provided path using the Read tool.

### 7. Find source files

Map the URL path (or derive from screenshot filename) to the route table in CLAUDE.md, then read:
- The `.razor` markup file
- The `.razor.cs` code-behind file (if it exists)
- The `.razor.css` scoped styles file (if it exists)
- `context/ui-instructions.md` if present; otherwise rely on CLAUDE.md design rules

### 8. Deep UX analysis

Examine the screenshot/snapshot AND the source code together. If a **focus description** was provided in step 2, start analysis from that area — but still cover all dimensions below.

**A — Design system compliance** (CLAUDE.md):
- Dark sections `#1A2030`: hero, footer, drawer, newsletter
- Accent `#8CC800`: CTAs, prices, badges — text on lime always `#1A2030`
- Light sections alternate `#F4F6FA` / `#FFFFFF`
- AppBar: white `#FFFFFF`, dark text, `border-bottom: 3px solid #8CC800`
- Polish UI text throughout
- `MudTextField Variant="Variant.Outlined"` in all forms
- CTA buttons: lime fill, `#1A2030` text, `font-weight:700`
- Errors: `MudAlert Severity="Severity.Error"` — never Bootstrap `.text-danger`
- Product grid: `xs=12 sm=6 md=3`

**B — Visual hierarchy & information architecture**:
- Most important action/content visible above the fold?
- Clear H1 → H2 → body font-size/weight ladder?
- Prices, CTAs, trust signals visually prominent?
- Competing focal points or visual noise?

**C — Spacing & rhythm**:
- Consistent padding/margin — no cramped or airy sections
- Vertical rhythm between sections; card/grid alignment

**D — Interaction design & affordances**:
- Clickable elements obviously interactive (cursor, hover, underline/color)?
- Form labels clear — no placeholder-only labels?
- Hover / active / disabled states visible?
- Loading and empty states handled?

**E — Mobile responsiveness** (from markup/CSS):
- Correct MudGrid breakpoints for target layout
- No fixed-width elements breaking on small screens
- Touch targets ≥ 44 px

**F — Accessibility**:
- Sufficient color contrast (WCAG AA)
- Interactive elements have labels (`aria-label`, `alt`, `for`)
- Icons used as standalone actions have tooltips

**G — Polish copy quality**:
- No lorem ipsum, placeholder text, or English copy in Polish UI
- Button labels are action verbs ("Dodaj do koszyka", not "OK")
- Error messages helpful, not generic

### 9. Generate improvement proposals

Output **4 to 8** improvements ordered by **UX impact** (highest first). Every proposal must:
- Identify the exact source location (file + approximate line or component name)
- Describe what is wrong now
- Describe the exact change to make
- Explain the UX benefit
- Be implementable purely in markup / CSS / component parameters (no backend)

If a focus description was given, the proposals most related to it should rank highest.

Format exactly:

---

**Propozycje ulepszeń UX/UI dla [page/component name]:**

**1) [Tytuł — max 8 słów]**
*Plik:* `path/to/File.razor` (lub `.razor.css`)
*Problem:* [1 zdanie — co jest teraz źle]
*Zmiana:* [1–2 zdania — dokładnie co zmienić w kodzie]
*Korzyść UX:* [1 zdanie — dlaczego poprawi doświadczenie]

**2) [Tytuł — max 8 słów]**
...

[...itd.]

---

**Wybierz numery do wdrożenia (np. `1 3 5`) lub `<All>` żeby wszystkie trafiły do feature spec:**

### 10. Wait for user selection

Pause and wait for the user's reply. Do NOT proceed until the user responds.

Accepted inputs:
- Numbers separated by spaces → use only those proposals
- `<All>` → use every proposal
- `<None>` or empty → stop: "Nie wybrano żadnych ulepszeń. Możesz wrócić kiedy będziesz gotowy."

### 11. Hand off to /create-feature

Do NOT edit `.razor`/`.razor.cs`/`.razor.css` files yourself. The selected proposals become a feature spec via the `create-feature` skill, after which the user can run `/feature start` to implement them under the standard feature workflow.

1. **Re-state the selection in chat** (one short paragraph) so the proposal titles, target files, and changes are visible in the active context window — `/create-feature` will read this when decomposing parts. Format:

   > **Wybrane ulepszenia ([N] z [M]):**
   > - **[#K] [Tytuł]** — `path/to/File.razor` — [1-zdaniowy opis zmiany z propozycji]
   > - [...]

2. **Build a slug + title**:
   - Slug: `ux-<page-slug>` where `<page-slug>` is derived from the URL path (e.g. `/oferta` → `ux-oferta`, `/blog/{slug}` → `ux-article-detail`). For screenshot-path targets, derive from the filename stem (`/tmp/koszyk.png` → `ux-koszyk`).
   - Title: `Ulepszenia UX strony <route>` (e.g. `Ulepszenia UX strony /oferta`).

3. **Invoke `/create-feature` via the Skill tool** with the title as the argument:

   ```
   Skill({ skill: "create-feature", args: "Ulepszenia UX strony /oferta" })
   ```

   Because `/create-feature` runs in the same conversation, it sees the proposal list from step 1 above and uses it when decomposing parts.

4. **Coach `/create-feature` to keep the spec presentation-only.** When `/create-feature` decomposes parts, it MUST:
   - Treat this as a UI-only feature — no `model-i-migracja`, no `serwis-i-logika`, no `dto-i-modele-formularzy` parts.
   - Allowed parts: at most one `komponent-reuzywalny-<nazwa>` per genuinely new shared component, then exactly one `integracja-ui` part for direct page edits, then `testy` only if a new shared component is introduced (else skip), then `cleanup` only if a file is being replaced (else skip).
   - For each numbered proposal selected, the matching changes go into the Checklist of the relevant part — keep proposal numbers visible (`- [ ] [#3] Dodaj badge kategorii w lewym górnym rogu …`) so reviewers can trace spec items back to UX proposals.

5. After `/create-feature` finishes (it confirms with the directory + file list), continue to step 12 to verify and enrich the generated spec — do NOT jump straight to wrap up.

### 12. Verify and enrich the generated spec

`/create-feature` writes a spec from the proposal list, but may paraphrase, drop line numbers, or omit exact CSS/copy values. The goal of this step is: **`/feature load` should be able to start implementation purely from `context/features/<slug>/`, without re-running browser analysis or re-deriving what to change.**

1. **List the spec dir** with `ls context/features/<slug>/` to confirm what was created.

2. **Read every spec file** with the Read tool: `index.md` and every `NN_*.md`.

3. **Verify each checklist item satisfies all five constraints.** A good item has all of them; if even one is missing, the item is "vague" and must be enriched in step 4:
   - **`[#N]` tag** — proposal number visible at the start of the item (e.g. `- [ ] [#3] Cena lime…`). This keeps spec items traceable back to the chat output.
   - **Concrete file path with line range** taken from the source you read in step 7 (e.g. `ProductDetail.razor:54–55`). Vague references like "in the hero section" are not enough.
   - **Exact values** — colors as hex codes (`#8CC800`, not "lime"), CSS class definitions with full rule body inline (`.ds-detail-tile { background:#F4F6FA; border-radius:8px; padding:14px 12px; }`), MudBlazor parameters as full `Style="..."` strings, copy quoted verbatim in Polish.
   - **Replacement context for `modify` items** — briefly cite the current code being replaced (e.g. `zamień Style="color:#F5C518" na Style="color:#8CC800; font-weight:800;"`) so the implementer doesn't have to re-read the file to understand the diff.
   - **Polish language** — all UI text and acceptance criteria in Polish.

4. **For any gap, use Edit to fill it in** from the proposal text still in your context window. The proposal you wrote in step 9 has every detail — the spec just may not have surfaced all of it. Common gaps and fixes:
   - Vague item like `- [ ] Popraw kolor ceny` → Edit to `- [ ] [#3] Zamień Style="color:#F5C518; font-weight:700;" (linia 54) na Style="color:#8CC800; font-weight:800;" w MudText z ceną; podnieś Typo do Typo.h3`.
   - Missing line numbers → add them based on the source files you read in step 7.
   - Missing CSS class body → append the full CSS rule inline in the checklist item or in the part's "Files" notes.
   - Missing `[#N]` tag → prepend it.
   - English text → translate to Polish in place.

5. **Augment `index.md` with collected metadata.** Append (or update if already present) two sections after the `## Notes` block — these capture context that came from the analysis, not from the proposal list, and would otherwise be lost:

   ```markdown
   ## Visual reference
   - Pre-change screenshot: `<path-to-screenshot>` (full page, captured during /ux-designer run)
   - Logged in as: admin@documentshop.local

   ## Focus description
   <verbatim repetition of any focus text the user gave in step 2 — or "Brak — pełna analiza UX bez zawężenia." if none>
   ```

   For URL-target runs, `<path-to-screenshot>` is the file you saved in step 5 (e.g. `.playwright-mcp/ux-<slug>-before.png`). For screenshot-target runs, it is the original input path.

6. **Verify file paths in each part's `## Files` section actually exist.** Use Bash `ls` for any path you are unsure about — paths the implementer cannot find force a re-investigation that this skill is supposed to prevent. If a `modify` entry references a non-existent file, Edit it to `create` (or fix the path).

7. **Briefly summarise the verification result** to the user — one or two lines. Examples:
   - "Spec zweryfikowany — bez zmian, wszystkie 8 propozycji ma pełne szczegóły."
   - "Spec zweryfikowany — uzupełniłem 3 checklist itemy o numery linii i pełne style CSS, dodałem sekcję Visual reference w index.md."

### 13. Wrap up

1. **Stop the dev server** if you started it in step 3 (use TaskStop with the captured task id). Do not stop a server you did not start.
2. Reply with:

   ---

   **Feature spec utworzony:** `context/features/<slug>/`

   **Wybrane propozycje, które trafiły do specu:**
   - [#N] [Tytuł]
   - [...]

   **Pominięte:**
   - [#N] [Tytuł] — pominięto na Twoje życzenie

   **Następny krok:** `/feature load <slug>` aby załadować feature, a następnie `/feature start` aby zacząć implementację na osobnym branchu.

   ---

## Rules

- NEVER edit `.razor`, `.razor.cs`, `.razor.css`, service, controller, or data files in this skill — produce a feature spec only; implementation belongs to `/feature start`.
- NEVER add backend logic, new routes, or DI registrations to the spec — UX skill is presentation-only.
- NEVER violate the CLAUDE.md design system in proposals.
- NEVER navigate Playwright to `https://localhost:5085` — the cert is untrusted; always use `http://`.
- NEVER use `dotnet watch` to start the dev server — it crashes on inotify limits; use `dotnet run --launch-profile http`.
- NEVER reuse element refs from a previous Playwright snapshot — refs change between sessions; always re-snapshot before fill/click.
- ALWAYS write proposal descriptions and checklist items in Polish.
- ALWAYS keep proposal numbers ([#N]) traceable from the chat output into the generated spec checklist.
- If a change cannot be implemented purely in `.razor` / `.razor.cs` / `.razor.css` (e.g. requires a new service or entity), drop it from the proposal list and note why — do not smuggle backend work into a UX feature spec.
