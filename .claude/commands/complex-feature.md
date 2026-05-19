---
description: Interaktywny kreator feature spec — dopytuje o wymagania, tworzy szczegółowe pliki w context/features/, weryfikuje jakość
argument-hint: <opis funkcjonalności>
---

## Cel

Przeprowadź trójfazowy proces: **Odkrycie → Tworzenie → Audyt**.

Nigdy nie zacznij pisać plików bez zakończenia fazy Odkrycia. Nigdy nie kończ bez przeprowadzenia Audytu.

---

## Faza 1 — Odkrycie

### 1.1 Wstępny opis

Jeśli `$ARGUMENTS` jest pusty, zatrzymaj się z komunikatem:
> "Podaj opis funkcjonalności. Przykład: `/complex-feature filtrowanie produktów po kategorii w panelu admina`"

Przeczytaj opis z `$ARGUMENTS`. Następnie przeczytaj te pliki kontekstowe, aby rozumieć domenę przed zadaniem pytań:

- `CLAUDE.md` — stack, encje, struktura plików, trasy
- `context/coding-standards.md` (lub `coding-standards-quick.md`)
- `context/ui-instructions.md` (lub `ui-instructions-quick.md`)

### 1.2 Analiza luk

Na podstawie opisu i kontekstu projektu zidentyfikuj, które z poniższych aspektów są **niejasne lub nieujawnione**. Pytaj **tylko o te**, które faktycznie są niejasne — nie zadawaj pytań, na które odpowiedź jest oczywista z opisu.

Dziedziny do zbadania:

**Baza danych / backend**
- Czy potrzebna jest nowa encja lub zmiana istniejącej? Jakie pola?
- Jakie są reguły walidacji (wymagane, max długość, unikalność)?
- Czy relacje między encjami są nowe (1:N, N:M)?
- Czy istniejące dane wymagają migracji / seedowania?

**Serwisy i logika**
- Czy powinna powstać nowa klasa serwisu czy rozszerzenie istniejącego?
- Jakie operacje CRUD są potrzebne? Czy są ograniczenia (np. nie można usunąć gdy powiązane rekordy)?
- Czy potrzebna jest integracja z PayU / email / dostarczaniem plików?

**UI i strony**
- Które strony/formularze są modyfikowane?
- Czy potrzebna jest nowa strona (admin / publiczna)?
- Czy potrzebny jest nowy reużywalny komponent Blazor?
- Jak wygląda happy path z perspektywy użytkownika (krok po kroku)?

**Uprawnienia i role**
- Czy funkcja jest dostępna tylko dla Admin, tylko dla Customer, czy dla obu?
- Czy widoczność elementu UI zależy od roli?

**Przypadki brzegowe**
- Co się dzieje gdy lista jest pusta?
- Co się dzieje gdy użytkownik spróbuje usunąć rekord powiązany z innymi?
- Czy wymagany jest jakiś rollback lub transakcja?

### 1.3 Zadaj pytania

Sformułuj maksymalnie **5–7 zwięzłych pytań** (mniej jeśli opis jest wyczerpujący).

Format:
```
Muszę doprecyzować kilka rzeczy przed tworzeniem spec:

1. [pytanie]
2. [pytanie]
...

Odpowiedz na wszystkie naraz — potem od razu przejdę do tworzenia spec.
```

**Poczekaj na odpowiedź użytkownika.** Nie twórz żadnych plików zanim nie dostaniesz odpowiedzi.

### 1.4 Potwierdzenie rozumienia

Po otrzymaniu odpowiedzi napisz krótkie podsumowanie (3–8 punktorów) tego, co zostanie zbudowane, np.:

```
Rozumiem. Oto co zbuduję:

- Nowa encja `XYZ` z polami: …
- Serwis `IXYZService` z operacjami: lista, tworzenie, edycja, usuwanie (z blokadą gdy …)
- Panel admina: strona `/admin/xyz` (lista + modal tworzenia/edycji)
- Formularz `EditProduct.razor` — nowy MudSelect zamiast …
- xUnit testy dla `XYZService`
- Cleanup: usunięcie pola `OldField` z encji + migracja

Tworzę spec...
```

Jeśli podsumowanie wygląda poprawnie, **od razu przejdź do Fazy 2** — nie czekaj na dodatkowe potwierdzenie.

---

## Faza 2 — Tworzenie spec

Wykonaj dokładnie instrukcje z kroku 2 do 7 pliku `.claude/commands/create-feature.md`, używając jako `$ARGUMENTS` slug + tytuł wynikający z opisu użytkownika.

Zastosuj wszystkie zebrane informacje z Fazy 1 przy pisaniu plików spec — każdy szczegół z odpowiedzi użytkownika musi trafić do odpowiedniego pliku części lub do `index.md > Notes`.

**Dodatkowe wymagania względem standardowego `/create-feature`:**

Dla każdego elementu checklisty w plikach części:
- Musi być **konkretna nazwa klasy, pola, pliku lub metody** (nie "dodaj logikę walidacji" — tylko "dodaj walidację: `Name` wymagane, max 64 znaki, unikalność sprawdź przez `IArticleCategoryService.ExistsAsync`")
- Musi być **czasownik czynności** (Utwórz, Dodaj, Zaimplementuj, Wygeneruj, Zastąp, Usuń, Sprawdź)
- Musi być **weryfikowalna** — junior developer może obiektywnie zaznaczyć jako zrobione
- Jeśli element konfiguruje DI — podaj dokładne miejsce w `Program.cs` i interfejs
- Jeśli element dotyczy UI — podaj konkretny komponent MudBlazor, wariant i styl

---

## Faza 3 — Audyt

Po zapisaniu wszystkich plików przeprowadź audyt jakości. Dla każdego pliku części sprawdź:

### Kryteria audytu

**Ogólne (każda część)**
- [ ] Każdy element checklisty ma konkretną nazwę klasy/pola/metody
- [ ] Każdy element checklisty ma czasownik czynności
- [ ] Żaden element nie brzmi jak "zaimplementuj logikę X" bez szczegółów
- [ ] Sekcja `Files` zawiera realne ścieżki zgodne ze strukturą z `CLAUDE.md`

**Backend (`serwis-i-logika`, `model-i-migracja`, `dto-i-modele-formularzy`)**
- [ ] Brak jakichkolwiek ścieżek `.razor` w sekcji `Files`
- [ ] Rejestracja DI w `Program.cs` jest wymieniona wprost (interfejs → implementacja)
- [ ] Sygnatura metod serwisu jest opisana (np. `Task<List<XYZ>> GetAllAsync()`)

**Reużywalny komponent (`komponent-reuzywalny-*`)**
- [ ] Lista `[Parameter]` jest wyczerpująca — każdy atrybut z typem i opisem
- [ ] Checklist zawiera "Zademonstruj komponent z mock-danymi" lub analogiczny krok izolacyjny
- [ ] Brak edycji istniejących stron w sekcji `Files`

**Integracja UI (`integracja-ui`)**
- [ ] Tylko `modify` w sekcji `Files` — brak `create` nowych shared komponentów
- [ ] Każda strona do modyfikacji ma opisany konkretny element do zamiany

**Cleanup (`cleanup`)**
- [ ] Jest najwyżej numerowanym plikiem
- [ ] Pierwszy element checklisty to `grep -r <OldName> DocumentShop.Web` — weryfikacja braku użyć
- [ ] Brak nowej funkcjonalności

### Wynik audytu

Jeśli audyt wykryje braki:
1. Wymień je konkretnie (plik, element, co jest niejasne)
2. **Natychmiast popraw** te elementy — nie pytaj o pozwolenie
3. Zapisz zaktualizowane pliki

Jeśli wszystko jest w porządku, napisz:
```
Audyt OK — spec gotowa.

Następny krok: `/feature load <slug>`
```

Jeśli cokolwiek poprawiłeś, napisz:
```
Audyt ukończony — poprawiłem N elementów w [lista plików].

Następny krok: `/feature load <slug>`
```
