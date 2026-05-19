# UI Instructions — Quick Reference

**Full docs**: [ui-instructions.md](ui-instructions.md)

Kierunek: ciemny charcoal + limonkowa zieleń — dynamiczny, wysokokontrastowy (wzorzec ze strony referencyjnej sportowej).

## Color Palette (MudBlazor Theme)

| Use | Color | Hex |
|-----|-------|-----|
| Dark sections (hero, footer, drawer) | Charcoal | `#1A2030` |
| Accent / CTA / prices / badges | Lime green | `#8CC800` |
| AppBar background | White | `#FFFFFF` |
| AppBar text | Dark | `#1A2030` |
| Success | Deep green | `#2E7D32` |
| Error | Red | MudBlazor default |
| Background | Light gray-blue | `#F4F6FA` |
| Surface / cards | White | `#FFFFFF` |

**Tekst na tle limonkowym**: zawsze `#1A2030` (ciemny), nigdy biały.

---

## Typography Rules

- **Hero heading** (`H1`): `font-weight: 800`, kolor biały, na ciemnym tle
- **Section headings** (`H2`, `H3`): kolor `#1A2030`, pogrubione
- **Prices**: Typo.h5, kolor `#8CC800`, bold
- **Body text**: Typo.body1, max-width 760px
- **All text**: **Polish only**

---

## Grid & Spacing

- **Product grid**: `xs=12 sm=6 md=4 lg=3` (4 cols on desktop)
- **Trust badges**: `xs=6 sm=4 md=2` (more compact)
- **Forms**: centered `MudCard`, max-width 480px
- **Sections dark** (hero, USP): `padding: 80px 0` / `40px 0` mobile
- **Sections light**: `padding: 64px 0` / `40px 0` mobile
- **Containers**:
  - ExtraLarge (product grids)
  - Large (text, blog, hero)
  - Medium (forms, checkout)

---

## Common Components

### AppBar
- **White background**, dark text — NIE granatowy AppBar
- `border-bottom: 3px solid #8CC800` — akcentowa linia dolna
- Mobile: hamburger → `MudDrawer` tło `#1A2030`, ikony `#8CC800`

### Hero
- Tło: `background: #1A2030`
- H1 biały, font-weight 800
- Dwa przyciski: filled (lime `#8CC800` + ciemny tekst) + outlined (biały border)

### Forms
- `MudTextField Variant="Variant.Outlined"` — zawsze
- CTA button: `Style="background:#8CC800; color:#1A2030; font-weight:700;"`
- Errors: `MudAlert Severity="Severity.Error"`

### Product Cards
- `MudCard Elevation="2"` → hover `Elevation="6"`
- Badge kategorii: `background:#8CC800; color:#1A2030`, lewy górny róg
- Cena: `color:#8CC800; font-weight:700; font-size:1.25rem`
- CTA button: `background:#8CC800; color:#1A2030; font-weight:700;`

### Section Headers
- Flex row: nagłówek + link "Zobacz wszystkie →" po prawej
- Podkreślenie: `border-bottom: 3px solid #8CC800; padding-bottom: 8px;`

### Trust Badges
- `MudPaper Elevation="1"`, `border-top: 3px solid #8CC800`
- Ikona: `Style="color: #8CC800;"`

### USP Bar (przed footer)
- Tło `#1A2030`, ikony limonkowe, tekst biały
- `padding: 32px 0`

---

## Key Phrases (Polish)

| Action | Text |
|--------|------|
| Add to cart | "Dodaj do koszyka" |
| Checkout | "Zamawiam i płacę" |
| Login | "Zaloguj się" |
| See all | "Zobacz wszystkie →" |
| Search | "Szukaj" |
| Success | "Zapisano pomyślnie" |
| Confirm delete | "Czy na pewno chcesz usunąć?" |

---

## Responsive Breakpoints

- xs (<600px) — full width, single column, hero buttons in column
- sm (600px) — 2-col layouts begin
- md (960px) — standard desktop layout, AppBar full nav
- lg (1280px) — 4-col product grid
- xl (1920px) — extra wide

**Mobile-first**: xs=12, redukuj na większych ekranach.
