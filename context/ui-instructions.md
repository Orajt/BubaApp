# UI Instructions — DocumentShop

Wzorzec wizualny oparty na analizie strony referencyjnej (sklep ze szkoleniami sportowymi), dostosowany do naszego stacku (MudBlazor + ASP.NET Blazor SSR) i grupy docelowej (osoby szukające biznesplanów pod dotacje z urzędów pracy).

Kierunek: dynamiczny, wysokokontrastruejący — ciemny charcoal hero, limonkowa zieleń jako akcent, białe karty z subtelnym cieniem.

---

## 1. Paleta kolorów (MudBlazor Theme)

Konfiguruj temat w `Program.cs` przez `AddMudServices(t => ...)`:

```csharp
Primary   = "#1A2030"   // Ciemny charcoal — hero, footer, tło sekcji "ciemnych"
Secondary = "#8CC800"   // Limonkowa zieleń — CTA, ceny, akcenty, badge'y
Tertiary  = "#2E7D32"   // Głęboka zieleń — statusy sukcesu, "opłacono"
Background= "#F4F6FA"   // Bardzo jasny niebieskoszary — tło strony
Surface   = "#FFFFFF"   // Białe karty, MudPaper
AppbarBackground = "#FFFFFF"
AppbarText = "#1A2030"
DrawerBackground = "#1A2030"
DrawerText = "#FFFFFF"
DrawerIcon = "#8CC800"
TextPrimary = "#1A1A2E"
TextSecondary = "#555870"
```

**Zasady użycia kolorów:**
- `#1A2030` (charcoal) → hero sekcja, footer, ciemne paski tła sekcji
- `Color.Secondary` (#8CC800 limonka) → główny CTA, ceny produktów, badge "Polecane", ikony akcentowe
- AppBar → biały z ciemnym tekstem (odwrotność do poprzedniego schematu)
- Topbar (cienki pasek nad AppBar) → tło `#1A2030`, tekst biały, 36px
- `Color.Success` (zieleń) → potwierdzenia, "Opłacono"
- `Color.Error` (czerwień domyślna MudBlazor) → błędy, "Anulowano"
- Tekst na tle limonkowym: zawsze `#1A2030` (ciemny, nie biały — kontrast)

---

## 2. Typografia

```csharp
Typography = new Typography
{
    Default = new DefaultTypography { FontFamily = ["Roboto", "sans-serif"], FontSize = "16px" },
    H1 = new H1Typography { FontSize = "2.5rem", FontWeight = "800", LineHeight = "1.15" },
    H2 = new H2Typography { FontSize = "1.875rem", FontWeight = "700" },
    H3 = new H3Typography { FontSize = "1.4rem", FontWeight = "700" },
    H5 = new H5Typography { FontSize = "1.1rem",  FontWeight = "700" },
    H6 = new H6Typography { FontSize = "0.95rem", FontWeight = "600" },
    Body1 = new Body1Typography { FontSize = "1rem", LineHeight = "1.6" },
    Caption = new CaptionTypography { FontSize = "0.8rem", FontWeight = "400" },
}
```

**Zasady:**
- Nagłówki w hero na ciemnym tle: `Typo.h1`, kolor biały, bardzo grube (`font-weight: 800`)
- Nagłówki sekcji na jasnym tle: `Typo.h2` lub `Typo.h3`, kolor `#1A2030`
- Ceny: `Typo.h5` + `Color.Secondary` (#8CC800), pogrubione
- Body text: `Typo.body1`, max-width 760px (czytelność)
- Wszystkie teksty UI: **po polsku**

---

## 3. Układ globalny (Layout)

### Topbar (ponad AppBar)
- Tło: `#1A2030`, tekst biały, height `36px`
- Lewa: numer telefonu / e-mail
- Prawa: godziny, social linki
- Opcjonalny — pomiń jeśli strona za bardzo się wydłuża

### AppBar
- Tło: **białe** (`#FFFFFF`), tekst ciemny (`#1A2030`) — brak granatowego AppBar
- Lewa strona: logo (tekst + ikona lub grafika)
- Środek/Prawa desktop: linki nawigacyjne (`MudButton Variant="Text" Color="Color.Default"`)
- Prawa strona: ikona koszyka z licznikiem (`MudIconButton`), przycisk "Zaloguj się"
- Mobile: hamburger → `MudDrawer` z ciemnym tłem `#1A2030` i limonkowymi ikonami
- Dolna krawędź AppBar: `border-bottom: 3px solid #8CC800` — akcent oddzielający

### Footer
- Tło: `#1A2030`, tekst biały
- 4 kolumny `MudGrid`: O nas | Menu | Kontakt | Informacje
- Dolny pasek: copyright, linki do polityki prywatności
- Ikony social: `MudIconButton Color="Color.Inherit"`

### Strona główna — sekcje w kolejności

```
1. Hero Banner (ciemny charcoal)
2. Cechy serwisu / trust badges (biały, border-bottom #8CC800)
3. Wyszukiwarka
4. Polecane konspekty / produkty (biała siatka)
5. Wszystkie produkty / popularne (jasne tło #F4F6FA)
6. Sekcja "Nasze usługi" lub "Jak to działa"
7. Sekcja blogowa / aktualności
8. Blok SEO
9. FAQ skrócone
10. Newsletter
11. Pasek USP (ciemny #1A2030)
```

---

## 4. Wzorce komponentów

### Hero Banner
```razor
<section style="background: #1A2030; padding: 80px 0; color: white;">
    <MudContainer MaxWidth="MaxWidth.Large">
        <MudGrid AlignItems="AlignItems.Center">
            <MudItem xs="12" md="7">
                <MudText Typo="Typo.h1"
                         Style="color: white; font-weight: 800; line-height: 1.15;">
                    Konspekty, wiedza i usługi dla każdego
                </MudText>
                <MudText Typo="Typo.h5"
                         Style="color: rgba(255,255,255,0.8); margin: 16px 0 32px; font-weight: 400;">
                    Gotowe biznesplany pod dotacje — pobierz i złóż wniosek już dziś
                </MudText>
                <div style="display: flex; gap: 16px; flex-wrap: wrap;">
                    <MudButton Variant="Variant.Filled"
                               Style="background: #8CC800; color: #1A2030; font-weight: 700; font-size: 1rem;"
                               Size="Size.Large" Href="/oferta">
                        Przeglądaj ofertę
                    </MudButton>
                    <MudButton Variant="Variant.Outlined"
                               Style="border-color: white; color: white; font-weight: 600;"
                               Size="Size.Large" Href="/jak-to-dziala">
                        Jak to działa
                    </MudButton>
                </div>
            </MudItem>
            <MudItem xs="12" md="5" Class="d-none d-md-flex justify-center">
                {{/* Ilustracja lub zdjęcie produktu */}}
            </MudItem>
        </MudGrid>
    </MudContainer>
</section>
```

### Trust Badges (cechy serwisu)
- 5–6 elementów w `MudGrid` (xs=6, sm=4, md=2)
- Każdy: ikona + krótki nagłówek + 1 zdanie
- Tło: białe `MudPaper Elevation="1"`, border-top `3px solid #8CC800`
- Cała sekcja: tło białe, `border-bottom: 4px solid #1A2030`

```razor
<MudPaper Elevation="1" Class="pa-4 text-center"
          Style="border-top: 3px solid #8CC800; height: 100%;">
    <MudIcon Icon="@Icons.Material.Filled.Bolt"
             Style="color: #8CC800;" Size="Size.Large" />
    <MudText Typo="Typo.h6" Class="mt-2" Style="font-weight: 700;">Ekspresowa dostawa</MudText>
    <MudText Typo="Typo.body2" Color="Color.Secondary" Style="color: #555870 !important;">
        Dokument na Twoim mailu nawet w 30 minut
    </MudText>
</MudPaper>
```

### Karta produktu (ProductCard)
- `MudCard Elevation="2"` → `:hover` → `Elevation="6"` (CSS transition)
- Obraz produktu u góry (aspect ratio 4:3, `object-fit: cover`)
- Badge kategorii: mały `MudChip` w lewym górnym rogu, tło `#8CC800`, tekst `#1A2030`
- Nazwa: `Typo.h6`, kolor `#1A2030`
- Krótki opis: `Typo.body2 Color.TextSecondary`
- Cena: `Typo.h5`, kolor `#8CC800`, pogrubiona
- CTA: `MudButton Variant.Filled`, tło `#8CC800`, tekst `#1A2030`, FullWidth

```razor
<MudCard Style="transition: box-shadow .2s ease; cursor: pointer;">
    <div style="position: relative;">
        <MudCardMedia Image="@product.ThumbnailUrl" Height="200" />
        <MudChip Style="position:absolute; top:8px; left:8px;
                        background:#8CC800; color:#1A2030;
                        font-size:.75rem; font-weight:700;"
                 Size="Size.Small">
            @product.Category
        </MudChip>
    </div>
    <MudCardContent>
        <MudText Typo="Typo.h6" Style="font-weight:700;">@product.Name</MudText>
        <MudText Typo="Typo.body2" Color="Color.Secondary"
                 Style="font-size:1.25rem; font-weight:700; color:#8CC800 !important;">
            @product.Price.ToString("C", polishCulture)
        </MudText>
    </MudCardContent>
    <MudCardActions>
        <MudButton Variant="Variant.Filled" FullWidth="true"
                   Style="background:#8CC800; color:#1A2030; font-weight:700;">
            Dodaj do koszyka
        </MudButton>
    </MudCardActions>
</MudCard>
```

### Siatka produktów
- `MudGrid`: xs=12, sm=6, md=4, lg=3 — 4 kolumny na desktopie
- Nagłówek sekcji: `Typo.h2` po lewej, kolor `#1A2030` + link "Zobacz wszystkie" po prawej
- Layout nagłówka: flex row `justify-space-between align-center`
- Podkreślenie nagłówka: `border-bottom: 3px solid #8CC800; padding-bottom: 8px`
- Sekcja w `MudContainer MaxWidth="MaxWidth.ExtraLarge"`

```razor
<section style="padding: 64px 0; background: #F4F6FA;">
    <MudContainer MaxWidth="MaxWidth.ExtraLarge">
        <div style="display:flex; justify-content:space-between; align-items:center;
                    border-bottom: 3px solid #8CC800; padding-bottom:8px; margin-bottom:32px;">
            <MudText Typo="Typo.h2" Style="color:#1A2030; font-weight:700;">
                Polecane konspekty
            </MudText>
            <MudLink Href="/oferta" Style="color:#8CC800; font-weight:600;">
                Zobacz wszystkie →
            </MudLink>
        </div>
        <MudGrid>
            @foreach (var product in products)
            {
                <MudItem xs="12" sm="6" md="4" lg="3">
                    <ProductCard Product="product" />
                </MudItem>
            }
        </MudGrid>
    </MudContainer>
</section>
```

### Karta bloga (ArticleCard)
- `MudCard Elevation="1"` → hover `Elevation="4"`
- Obraz u góry, data `Typo.caption Color.TextSecondary`
- Tytuł: `Typo.h6`, pogrubiony
- Excerpt: `Typo.body2`
- Link "Czytaj więcej": `MudButton Variant.Text`, kolor `#8CC800`
- Siatka: xs=12, sm=6, md=4

### Wyszukiwarka
- Pełna szerokość, tło białe lub `#F4F6FA`, padding pionowy 32px
- `MudTextField Variant="Variant.Outlined"` z `Adornment.End` (ikona lupy)
- Placeholder: "Wpisz branżę, rodzaj działalności lub słowo kluczowe..."
- `Size.Large`, `border-radius: 8px`
- Przycisk wyszukaj: `Style="background:#8CC800; color:#1A2030;"`

### Sekcja "Nasze usługi" / CTA bloki
- 4 karty w `MudGrid` xs=12 sm=6 md=3
- Każda karta: ikona u góry (limonkowa), tytuł, opis, link "Dowiedz się więcej"
- Tło sekcji: białe

### Pasek USP (dolny, przed footer)
- Tło: `#1A2030`, tekst biały
- 4 elementy inline, oddzielone pionową kreską na desktopie
- Każdy: ikona limonkowa + nagłówek biały + 1 zdanie szare

```razor
<section style="background: #1A2030; padding: 32px 0; color: white;">
    <MudContainer MaxWidth="MaxWidth.Large">
        <MudGrid Justify="Justify.Center" AlignItems="AlignItems.Center">
            @foreach (var usp in usps)
            {
                <MudItem xs="12" sm="6" md="3" Class="text-center">
                    <MudIcon Icon="@usp.Icon" Style="color:#8CC800;" Size="Size.Large" />
                    <MudText Typo="Typo.h6" Style="color:white; font-weight:700;">@usp.Title</MudText>
                    <MudText Typo="Typo.body2" Style="color:rgba(255,255,255,0.7);">@usp.Text</MudText>
                </MudItem>
            }
        </MudGrid>
    </MudContainer>
</section>
```

---

## 5. Formularze (Auth i inne)

### Logowanie / Rejestracja
- Wycentrowany `MudCard` max-width 480px
- `MudTextField Variant="Variant.Outlined"` — zawsze Outlined
- Etykiety po polsku: "Adres e-mail", "Hasło", "Zapamiętaj mnie"
- Główny CTA: `MudButton Variant.Filled`, `Style="background:#8CC800; color:#1A2030;"`, FullWidth, Size.Large
- Błędy: `MudAlert Severity="Severity.Error" Dense="true"` — nad formularzem
- Linki pomocnicze: `MudLink` w kolorze `#8CC800`
- Separator: `MudDivider` z tekstem "LUB"

### Koszyk / Checkout
- Dwukolumnowy `MudGrid`: produkty (md=8) | podsumowanie (md=4)
- Podsumowanie: `MudPaper Elevation="3"`, sticky na desktopie
- Przycisk "Zamawiam i płacę": `Style="background:#8CC800; color:#1A2030;"`, FullWidth, Size.Large

### Formularze admina
- `MudTextField Variant="Variant.Outlined"` dla wszystkich pól
- Błędy inline pod polami (MudBlazor `For=` walidacja)
- Akcje: Zapisz `Style="background:#8CC800; color:#1A2030;"` | Anuluj `Color.Default` | Usuń `Color.Error`

---

## 6. Ikonografia

Używaj ikon z `@Icons.Material.Filled` lub `@Icons.Material.Outlined`:

| Kontekst | Ikona |
|----------|-------|
| Koszyk | `ShoppingCart` |
| Zamówienia | `Receipt` |
| Pobieranie | `Download` |
| Artykuły/blog | `Article` |
| Produkty | `Description` |
| Użytkownik | `Person` |
| Admin | `AdminPanelSettings` |
| Wysyłka email | `MarkEmailRead` |
| Bezpieczeństwo | `Lock` |
| Wsparcie | `SupportAgent` |
| Szybka dostawa | `Bolt` |
| FAQ | `QuestionAnswer` |
| Sukces | `CheckCircle` |
| Wyszukiwarka | `Search` |
| Telefon | `Phone` |

**Kolor ikon akcentowych:** zawsze `Style="color: #8CC800;"` lub `Color.Secondary`

---

## 7. Spacing i rytm pionowy

- Marginesy między sekcjami: `padding: 64px 0` (desktop), `40px 0` (mobile)
- Ciemne sekcje (hero, USP, footer): nie kończą się białą linią — używaj wyraźnej granicy kolorów
- `MudContainer MaxWidth="MaxWidth.ExtraLarge"` — siatki produktów
- `MudContainer MaxWidth="MaxWidth.Large"` — sekcje tekstowe, blog
- `MudContainer MaxWidth="MaxWidth.Medium"` — formularze (auth, checkout)
- Wewnątrz kart: `Class="mb-2"`, `Class="mb-4"`

---

## 8. Responsywność

- Breakpointy MudBlazor: xs (<600px) sm (600px) md (960px) lg (1280px) xl (1920px)
- Mobile-first: domyślnie `xs=12` → redukuj na większych ekranach
- AppBar mobile: ukryj nav linki, pokaż hamburger → `MudDrawer` z ciemnym tłem
- Siatka produktów: xs=12, sm=6, md=4, lg=3
- Hero mobile: `font-size: clamp(1.75rem, 6vw, 2.5rem)`, oba przyciski w kolumnie
- Trust badges mobile: xs=6 (2 kolumny)
- Koszyk mobile: jednocolumnowy (md=12)

---

## 9. Komunikaty i stany puste

- Ładowanie: `MudProgressCircular` w kolorze `#8CC800`, wycentrowany
- Brak wyników: `MudAlert Severity="Severity.Info"` z ikoną i zachętą
- Pusty koszyk: duża ikona + tekst po polsku + przycisk do oferty (limonkowy)
- Potwierdzenie operacji: `MudSnackbar` — Success/Error, pozycja `Bottom Center`
- Dialogi usunięcia: `MudDialog`, przycisk usuń `Color.Error`, anuluj `Color.Default`

---

## 10. Teksty UI (język polski)

Wszystkie etykiety i komunikaty **po polsku**:

| Kontekst | Tekst |
|----------|-------|
| Przycisk zakupu | "Dodaj do koszyka" |
| Przejście do płatności | "Zamawiam i płacę" |
| Logowanie | "Zaloguj się" |
| Rejestracja | "Zarejestruj się" |
| Zapomniałem hasła | "Nie pamiętasz hasła?" |
| Potwierdzenie konta | "Potwierdź adres e-mail" |
| Błąd logowania | "Nieprawidłowy e-mail lub hasło" |
| Sukces zamówienia | "Dziękujemy za zamówienie! Link do pobrania wyślemy na Twój e-mail." |
| Wygaśnięty token | "Ten link wygasł lub został już użyty. Skontaktuj się z nami." |
| Koszyk pusty | "Twój koszyk jest pusty. Przeglądaj nasze biznesplany i zacznij działać!" |
| Ładowanie | "Ładowanie..." |
| Zapisano | "Zapisano pomyślnie" |
| Usunięto | "Usunięto" |
| Potwierdź usunięcie | "Czy na pewno chcesz usunąć ten element?" |
| Wyszukaj | "Szukaj" |
| Zobacz wszystkie | "Zobacz wszystkie →" |
