# Load Action

1. Check $ARGUMENTS (after "load"):
   - If it looks like a filename (single word, no spaces): resolve the spec (see step 2)
   - If it's multiple words: Use as inline feature description, generate goals
   - If empty: Error — "load" requires a spec filename or feature description

2. Resolve the spec from a slug argument — check in this order:

   a. **Multi-file directory** (new format): `context/features/{slug}/index.md` exists
      → Read `index.md` for Overview and Goals
      → List all `NN_*.md` files in the directory (sorted by name)
      → For each part file read its Objective line only (first paragraph under `## Objective`)
      → This is the primary format going forward

   b. **Single-file** (legacy format): `context/features/{slug}.md` exists
      → Read as before

   c. **Fixes**: `context/fixes/{slug}.md` exists
      → Read as before

   d. None found → Error: "No spec found for '{slug}'. Create one with /create-feature {slug}"

3. Update current-feature.md:
   - Update H1 heading: `# Current Feature: <feature title>`
   - Write goals as bullet points under `## Goals` (from spec Goals section)
   - Under `## Notes` write:
     - For **multi-file format**: a "Parts" block listing each part file with its path and one-line objective, e.g.:
       ```
       ## Notes
       **Spec**: context/features/{slug}/index.md
       **Parts**:
       - [01 — Model i migracja](context/features/{slug}/01_model-i-migracja.md)
       - [02 — Serwis i logika](context/features/{slug}/02_serwis-i-logika.md)
       - [03 — Komponenty UI](context/features/{slug}/03_komponenty-ui.md)
       ```
     - For **single-file format**: `**Spec**: context/features/{slug}.md` and any Notes from the spec
   - Set Status to "Not Started"

4. Load history context — read the `## History` section of `context/current-feature.md`. If it contains any entries, display them under a **Historia** heading so the user has full context of what was previously completed in this project.

5. Confirm spec loaded and show the feature summary:
   - Feature title and status
   - Number of goals
   - For multi-file: list parts with their paths
   - For single-file: show goals directly
