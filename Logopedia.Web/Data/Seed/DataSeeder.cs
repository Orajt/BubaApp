using Logopedia.Core.Common;
using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Core.Models;
using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MudBlazor;

namespace Logopedia.Web.Data.Seed;

public static class DataSeeder
{
    private const string ArticleCoverImage = "/seed-items/chiellini-hq.webp";
    private const string ProductCoverImage = "/seed-items/cat-hq.jpg";
    private const string ProductDownloadFilePath = "/seed-items/DoPobrania.pdf";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var factory = services.GetRequiredService<IDbContextFactory<ApplicationDbContext>>();
        var articleService = services.GetRequiredService<IAdminArticleService>();
        var productService = services.GetRequiredService<IProductService>();
        var logger = services.GetRequiredService<ILogger<ApplicationDbContext>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        await SeedCategoriesAsync(factory);
        await SeedArticleCategoriesAsync(factory);
        await SeedProductsAsync(factory, productService, logger);
        await SeedArticlesAsync(factory, articleService, logger);
        await SeedArticleCommentsAsync(factory, userManager, config, logger);
    }

    private static async Task SeedArticleCommentsAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        UserManager<ApplicationUser> userManager,
        IConfiguration config,
        ILogger logger)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.ArticleComments.AnyAsync())
            return;

        var article = await db.Articles.OrderBy(a => a.Id).FirstOrDefaultAsync();
        if (article is null)
        {
            logger.LogWarning("Seeder: brak artykułów — pomijam komentarze testowe.");
            return;
        }

        var adminEmail = config["AdminSeed:Email"];
        if (string.IsNullOrEmpty(adminEmail))
        {
            logger.LogWarning("Seeder: brak AdminSeed:Email — pomijam komentarze testowe.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            logger.LogWarning("Seeder: nie znaleziono konta admina '{Email}' — pomijam komentarze testowe.", adminEmail);
            return;
        }

        var bodies = new[]
        {
            "Świetny artykuł — sam stosuję podobne podejście u młodzików.",
            "Dzięki, dużo wniosło. Czekam na ciąg dalszy.",
            "Ciekawe ujęcie tematu, choć mam wątpliwości co do progresji.",
            "Wprowadziłem to na ostatnim treningu — działa.",
            "Brakuje mi przykładów dla starszych grup wiekowych.",
            "Niezła robota, polecę kolegom z klubu.",
            "Czy macie referencje do badań, na których to się opiera?",
            "Jakieś sugestie do modyfikacji dla halówki zimowej?",
        };

        var now = DateTime.UtcNow;
        var comments = Enumerable.Range(1, 28).Select(i => new ArticleComment
        {
            ArticleId = article.Id,
            UserId = admin.Id,
            Content = $"Komentarz testowy nr {i}: {bodies[(i - 1) % bodies.Length]}",
            CreatedAt = now.AddMinutes(-i * 7),
            IsEdited = false,
            IsDeleted = false,
        }).ToList();

        db.ArticleComments.AddRange(comments);
        await db.SaveChangesAsync();
        logger.LogInformation("Seeder: dodano {Count} komentarzy testowych do artykułu '{Title}'.", comments.Count, article.Title);
    }

    private static async Task SeedCategoriesAsync(IDbContextFactory<ApplicationDbContext> factory)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.ProductCategories.AnyAsync())
            return;

        var categories = new List<ProductCategory>
        {
            new()
            {
                Name = "U-12",
                IconName = "DirectionsRun",
                Icon = Icons.Material.Filled.DirectionsRun,
                ColorGradient = "linear-gradient(135deg, #1A3A1A 0%, #2E7D32 100%)"
            },
            new()
            {
                Name = "Technika",
                IconName = "SportsSoccer",
                Icon = Icons.Material.Filled.SportsSoccer,
                ColorGradient = "linear-gradient(135deg, #2E5A00 0%, #4A8B00 100%)"
            },
            new()
            {
                Name = "Taktyka",
                IconName = "Shield",
                Icon = Icons.Material.Filled.Shield,
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #3A0A08 100%)"
            },
            new()
            {
                Name = "Motoryka",
                IconName = "FitnessCenter",
                Icon = Icons.Material.Filled.FitnessCenter,
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #0D1928 100%)"
            },
            new()
            {
                Name = "Planowanie",
                IconName = "CalendarMonth",
                Icon = Icons.Material.Filled.CalendarMonth,
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #4A148C 100%)"
            }
        };

        await db.ProductCategories.AddRangeAsync(categories);
        await db.SaveChangesAsync();
    }

    private static async Task SeedArticleCategoriesAsync(IDbContextFactory<ApplicationDbContext> factory)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.ArticleCategories.AnyAsync())
            return;

        var names = new[] { "Planowanie", "Taktyka", "Fizyczność", "Technika", "Metodyka", "Motoryka" };
        await db.ArticleCategories.AddRangeAsync(names.Select(n => new ArticleCategory { Name = n }));
        await db.SaveChangesAsync();
    }

    private static async Task SeedProductsAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        IProductService productService,
        ILogger logger)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.Products.AnyAsync())
            return;

        var categories = await db.ProductCategories.ToDictionaryAsync(c => c.Name);

        var products = new List<CreateProductModel>
        {
            new()
            {
                Name = "Konspekt treningowy — pressing wysoki",
                Description = "Gotowy plan jednostki treningowej skupionej na pressingowym stylu gry. Obejmuje rozgrzewkę, ćwiczenia kształtujące i grę docelową 11v11 z instrukcją dla trenera.",
                Content = """
                    <h2>Co zawiera konspekt?</h2>
                    <p>Jednostka treningowa zaprojektowana dla drużyn seniorskich i juniorów U17–U21, które chcą wdrożyć pressing wysoki jako element stylu gry.</p>
                    <p><strong>Czas trwania:</strong> 90 minut<br/>
                    <strong>Liczba zawodników:</strong> 16–22<br/>
                    <strong>Poziom:</strong> średniozaawansowany / zaawansowany</p>
                    <h3>Struktura treningu</h3>
                    <ol>
                        <li><strong>Rozgrzewka (15 min)</strong> — aktywacja dynamiczna, ćwiczenia koordynacyjne z piłką</li>
                        <li><strong>Blok taktyczny I (20 min)</strong> — pressing 4v4+2 w małym polu; trigger pressingu</li>
                        <li><strong>Blok taktyczny II (25 min)</strong> — organizacja pressingu w bloku średnim 8v8</li>
                        <li><strong>Gra docelowa (20 min)</strong> — 11v11 na pełnym boisku z zadaniami dla linii obronnej i pomocników</li>
                        <li><strong>Cool-down (10 min)</strong> — stretching, omówienie treningu</li>
                    </ol>
                    <h3>Format pliku</h3>
                    <p>PDF (3 strony) + arkusz obserwacyjny Excel</p>
                    """,
                Price = 29.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["Taktyka"].Id,
                Rating = 4.8m,
                IsActive = true
            },
            new()
            {
                Name = "Konspekt treningowy — obrona strefowa 4-4-2",
                Description = "Jednostka treningowa poświęcona organizacji obrony w ustawieniu 4-4-2. Ćwiczenia od gry rondo przez SSG do gry docelowej z naciskiem na kompaktowość bloku obronnego.",
                Content = """
                    <h2>Co zawiera konspekt?</h2>
                    <p>Plan treningu dla trenerów pracujących nad organizacją defensywy. Dostosowany do ustawienia 4-4-2 flat, ale możliwy do adaptacji na 4-2-3-1.</p>
                    <p><strong>Czas trwania:</strong> 90 minut<br/>
                    <strong>Liczba zawodników:</strong> 14–20<br/>
                    <strong>Poziom:</strong> każdy</p>
                    <h3>Struktura treningu</h3>
                    <ol>
                        <li><strong>Rozgrzewka (15 min)</strong> — rondo 7v2, przejście między liniami</li>
                        <li><strong>Ćwiczenie kształtujące (20 min)</strong> — obrona 2 linii w grze 6v6</li>
                        <li><strong>SSG (25 min)</strong> — gra 8v8 z zadaniem: utrzymanie linii 4-4 i pressing przy utracie piłki</li>
                        <li><strong>Gra docelowa (20 min)</strong> — 11v11, ocena odległości między liniami (max 30 m)</li>
                        <li><strong>Cool-down (10 min)</strong></li>
                    </ol>
                    <h3>Format pliku</h3>
                    <p>PDF (4 strony) z diagramami pozycji i strzałkami ruchu</p>
                    """,
                Price = 29.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["Taktyka"].Id,
                Rating = 4.6m,
                IsActive = true
            },
            new()
            {
                Name = "Pakiet testów motorycznych — juniorzy U15",
                Description = "Zestaw 8 standaryzowanych testów motorycznych dla kategorii U15: sprint 10/30 m, Yo-Yo IR1, skok w dal z miejsca, Illinois Agility Test. Zawiera arkusze pomiarowe i normy wiekowe.",
                Content = """
                    <h2>Co zawiera pakiet?</h2>
                    <p>Kompletny protokół badań motorycznych dla kategorii wiekowej U15 (13–15 lat), zgodny z wytycznymi UEFA Grassroots.</p>
                    <p><strong>Liczba testów:</strong> 8<br/>
                    <strong>Czas badania:</strong> ok. 2 godziny (pełna grupa 20 zawodników)<br/>
                    <strong>Format:</strong> PDF + Excel</p>
                    <h3>Testy w pakiecie</h3>
                    <ul>
                        <li>Sprint 10 m — szybkość startowa</li>
                        <li>Sprint 30 m — szybkość maksymalna</li>
                        <li>Yo-Yo IR1 — wytrzymałość tlenowa</li>
                        <li>Illinois Agility — zwinność</li>
                        <li>Skok w dal z miejsca — siła eksplozywna nóg</li>
                        <li>CMJ (Countermovement Jump) — moc</li>
                        <li>Slalom z piłką — technika + szybkość</li>
                        <li>Beep test — VO₂max szacowane</li>
                    </ul>
                    <h3>Co otrzymujesz?</h3>
                    <ul>
                        <li>Arkusz Excel z automatycznym przeliczaniem percentyli</li>
                        <li>Normy dla U15 (dane z badań polskich akademii)</li>
                        <li>Instrukcja przeprowadzenia każdego testu (PDF)</li>
                    </ul>
                    """,
                Price = 49.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["Motoryka"].Id,
                Rating = 4.9m,
                IsActive = true
            },
            new()
            {
                Name = "Sesja treningowa — rozwijanie gry skrzydłami",
                Description = "Plan jednostki treningowej skupiony na konstruowaniu ataków przez skrzydła: rozciąganie gry, wejścia w pole karne, dośrodkowania. Format 60–90 minut, drużyna 16–22 zawodników.",
                Content = """
                    <h2>Co zawiera konspekt?</h2>
                    <p>Sesja treningowa dla drużyn grających szeroko — idealna dla systemów 4-3-3, 4-2-3-1 lub 3-4-3.</p>
                    <p><strong>Czas trwania:</strong> 75 minut<br/>
                    <strong>Liczba zawodników:</strong> 16–22<br/>
                    <strong>Poziom:</strong> średniozaawansowany</p>
                    <h3>Struktura treningu</h3>
                    <ol>
                        <li><strong>Rozgrzewka (12 min)</strong> — kombinacje podań 3v1 w małych kwadratach</li>
                        <li><strong>Ćwiczenie techniczne (18 min)</strong> — dośrodkowania ze skrzydła, wykończenie napastnika</li>
                        <li><strong>SSG (20 min)</strong> — gra 7v7 z bramkarzami, punkt za atak skrzydłem i dośrodkowanie</li>
                        <li><strong>Gra docelowa (18 min)</strong> — 11v11, dodatkowy punkt za gola po akcji skrzydłowej</li>
                        <li><strong>Cool-down (7 min)</strong></li>
                    </ol>
                    <h3>Format pliku</h3>
                    <p>PDF (3 strony) z planszami taktycznymi</p>
                    """,
                Price = 29.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["Technika"].Id,
                Rating = 4.5m,
                IsActive = true
            },
            new()
            {
                Name = "Periodyzacja taktyczna — 4-tygodniowy mikrocykl",
                Description = "Gotowy plan 4-tygodniowego mikrocyklu oparty na metodologii periodyzacji taktycznej. Obejmuje rozkład jednostek treningowych, poziomy intensywności i wskaźniki obciążenia.",
                Content = """
                    <h2>Co zawiera plan?</h2>
                    <p>Kompletny harmonogram 4-tygodniowego mezocyklu treningowego oparty na periodyzacji taktycznej (José Mourinho / Vitor Frade). Przeznaczony dla trenerów 1. i 2. ligi okręgowej oraz niższych klas rozgrywkowych.</p>
                    <p><strong>Okres:</strong> 4 tygodnie (mezocykl akumulacyjny)<br/>
                    <strong>Liczba jednostek / tydzień:</strong> 4–5<br/>
                    <strong>Format:</strong> Excel (harmonogram) + PDF (opis metodyczny)</p>
                    <h3>Zawartość</h3>
                    <ul>
                        <li>Rozplanowanie mikrocykli z podziałem na dni (MD-, MD, MD+)</li>
                        <li>Priorytety taktyczne każdej jednostki</li>
                        <li>Sugerowane ćwiczenia z oznaczeniem zasady morfocyklu</li>
                        <li>Tabela obciążeń (objętość × intensywność)</li>
                        <li>Wskazówki dotyczące regeneracji i prewencji kontuzji</li>
                    </ul>
                    <h3>Dla kogo?</h3>
                    <p>Trenerzy z licencją UEFA B i wyżej, szukający ustrukturyzowanego planu pracy.</p>
                    """,
                Price = 79.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["Planowanie"].Id,
                Rating = 4.7m,
                IsActive = true
            },
            new()
            {
                Name = "Konspekt treningowy — stałe fragmenty gry (rzuty rożne, wolne)",
                Description = "Kompletny zestaw ćwiczeń i schematów stałych fragmentów gry: rzuty rożne ofensywne i defensywne, rzuty wolne bezpośrednie i pośrednie, wrzuty z autu.",
                Content = """
                    <h2>Co zawiera konspekt?</h2>
                    <p>Stałe fragmenty gry odpowiadają za ok. 30% goli we współczesnej piłce nożnej. Ten konspekt zawiera gotowe schematy i ćwiczenia pozwalające na efektywne wdrożenie SFG w Twoim zespole.</p>
                    <p><strong>Czas trwania:</strong> 60 minut (blok SFG)<br/>
                    <strong>Liczba zawodników:</strong> 14–18<br/>
                    <strong>Poziom:</strong> każdy</p>
                    <h3>Zawartość</h3>
                    <p><strong>Ofensywne SFG:</strong></p>
                    <ul>
                        <li>4 schematy rzutu rożnego (krótki, dalekie dośrodkowanie, near post, blokowanie)</li>
                        <li>3 schematy rzutu wolnego bezpośredniego (pod murem, nad murem, wrzut)</li>
                        <li>Rzuty wolne pośrednie — kombinacje rozegrania</li>
                    </ul>
                    <p><strong>Defensywne SFG:</strong></p>
                    <ul>
                        <li>Ustawienie w murze: zasady strefowe i osobiste</li>
                        <li>Krycie przy rzucie rożnym: miks strefa/człowiek</li>
                        <li>Wyjście po przejęciu / niedokładnym dośrodkowaniu</li>
                    </ul>
                    <h3>Format pliku</h3>
                    <p>PDF (6 stron) z planszami, strzałkami i zdjęciami ćwiczeń</p>
                    """,
                Price = 39.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["Taktyka"].Id,
                Rating = 4.4m,
                IsActive = true
            },
            new()
            {
                Name = "Trening koordynacyjny dla U-12",
                Description = "20 ćwiczeń poprawiających koordynację i zwinność młodych zawodników.",
                Content = """
                    <h2>Co zawiera konspekt?</h2>
                    <p>Zestaw ćwiczeń koordynacyjnych dedykowany kategorii wiekowej U-12 (10–12 lat). Ćwiczenia są zaprojektowane tak, aby rozwijać wszystkie elementy koordynacji ruchowej.</p>
                    <p><strong>Czas trwania:</strong> 75 minut<br/>
                    <strong>Liczba zawodników:</strong> 12–18<br/>
                    <strong>Poziom:</strong> podstawowy</p>
                    <h3>Struktura treningu</h3>
                    <ol>
                        <li><strong>Rozgrzewka (10 min)</strong> — zabawy bieżne z elementami koordynacji</li>
                        <li><strong>Drabinka koordynacyjna (20 min)</strong> — 6 wzorców kroków</li>
                        <li><strong>Ćwiczenia z piłką (25 min)</strong> — prowadzenie, zwroty, żonglowanie</li>
                        <li><strong>Gra 4v4 (15 min)</strong> — mała gra z zadaniami koordynacyjnymi</li>
                        <li><strong>Cool-down (5 min)</strong></li>
                    </ol>
                    <h3>Format pliku</h3>
                    <p>PDF (3 strony) + karty ćwiczeń do wydruku</p>
                    """,
                Price = 49.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["U-12"].Id,
                Rating = 4.9m,
                IsActive = true
            },
            new()
            {
                Name = "Trening techniczny z piłką",
                Description = "Komplet 15 ćwiczeń doskonalących pierwszy kontakt, drybling i podanie.",
                Content = """
                    <h2>Co zawiera konspekt?</h2>
                    <p>Jednostka treningowa skoncentrowana wyłącznie na doskonaleniu techniki indywidualnej. Idealna jako uzupełnienie treningów taktycznych lub jako samodzielna sesja techniczna.</p>
                    <p><strong>Czas trwania:</strong> 80 minut<br/>
                    <strong>Liczba zawodników:</strong> 10–20<br/>
                    <strong>Poziom:</strong> każdy</p>
                    <h3>Ćwiczenia</h3>
                    <ul>
                        <li>Przyjęcia piłki (5 wariantów)</li>
                        <li>Podania krótkie i długie (4 ćwiczenia)</li>
                        <li>Drybling z elementami zmiany tempa (4 ćwiczenia)</li>
                        <li>Wykończenie (2 formy)</li>
                    </ul>
                    <h3>Format pliku</h3>
                    <p>PDF (4 strony) z ilustracjami każdego ćwiczenia</p>
                    """,
                Price = 59.00m,
                FilePath = ProductDownloadFilePath,
                CoverImageUrl = ProductCoverImage,
                CategoryId = categories["Technika"].Id,
                Rating = 4.8m,
                IsActive = true
            }
        };

        foreach (var model in products)
        {
            var result = await productService.CreateAsync(model);
            if (!result.IsSuccess)
            {
                logger.LogError("Seeder: nie udało się utworzyć produktu '{Name}' — {Error}", model.Name, result.ErrorMessage);
                return;
            }
        }
    }

    private static async Task SeedArticlesAsync(
        IDbContextFactory<ApplicationDbContext> factory,
        IAdminArticleService articleService,
        ILogger logger)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (await db.Articles.AnyAsync())
            return;

        var cats = await db.ArticleCategories.ToDictionaryAsync(c => c.Name);

        var articles = new List<CreateArticleModel>
        {
            new()
            {
                Title = "Jak zaplanować mikrocykl treningowy — przewodnik dla trenerów",
                Excerpt = "Mikrocykl to podstawowa jednostka planowania pracy trenera. Dowiedz się, jak rozłożyć obciążenia w tygodniu, by zawodnicy byli gotowi na mecz.",
                ArticleCategoryId = cats["Planowanie"].Id,
                Icon = "Icons.Material.Filled.CalendarMonth",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #2E7D32 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h1>Jak zaplanować mikrocykl treningowy</h1>
                    <p>Mikrocykl to podstawowa jednostka planowania treningowego — zazwyczaj odpowiada jednemu tygodniowi pracy między meczami. Dobrze zaplanowany mikrocykl pozwala zawodnikom osiągnąć szczyt formy dokładnie w dniu meczu.</p>
                    <h2>Czym jest periodyzacja taktyczna?</h2>
                    <p>Periodyzacja taktyczna to filozofia treningowa rozwinięta przez Vítora Frade w Porto. Zakłada, że wszystkie aspekty przygotowania (fizyczny, taktyczny, techniczny, psychologiczny) są nierozłączne i zawsze trenowane razem.</p>
                    <p>Kluczem jest morfocykl — wzorzec tygodniowy określający, co trenujemy każdego dnia:</p>
                    <ul>
                        <li><strong>MD-4 (poniedziałek)</strong> — regeneracja aktywna, niskie obciążenie</li>
                        <li><strong>MD-3 (wtorek)</strong> — organizacja pozycyjna, praca taktyczna</li>
                        <li><strong>MD-2 (środa)</strong> — intensywność submaksymalna, gry SSG</li>
                        <li><strong>MD-1 (czwartek)</strong> — aktywacja, stałe fragmenty gry, schemat meczu</li>
                        <li><strong>MD (piątek/sobota)</strong> — mecz</li>
                    </ul>
                    <h2>Jak dostosować mikrocykl do niższych klas rozgrywkowych?</h2>
                    <p>Przy 2–3 treningach w tygodniu musisz scalić priorytety:</p>
                    <ol>
                        <li><strong>Trening I (MD-3/MD-2)</strong> — praca taktyczna + intensywność</li>
                        <li><strong>Trening II (MD-1)</strong> — aktywacja + schemat meczu</li>
                    </ol>
                    <h2>Najczęstsze błędy trenerów</h2>
                    <ul>
                        <li>Zbyt duże obciążenie w MD-1 — zawodnicy są zmęczeni w dniu meczu</li>
                        <li>Brak regeneracji po meczu — kolejny trening zbyt szybko</li>
                        <li>Monotonia ćwiczeń — zawodnicy tracą motywację w 3. miesiącu sezonu</li>
                    </ul>
                    <p>Pobierz gotowy plan 4-tygodniowego mikrocyklu z naszego sklepu i zaoszczędź godziny planowania.</p>
                    """,
                IsFeatured = true,
                IsPublished = true
            },
            new()
            {
                Title = "Pressing wysoki: zasady, triggery i ćwiczenia",
                Excerpt = "Pressing wysoki to jeden z najskuteczniejszych sposobów na odbieranie piłki i tworzenie sytuacji bramkowych. Poznaj jego zasady i gotowe ćwiczenia.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.SportsSoccer",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #1565C0 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h1>Pressing wysoki: zasady, triggery i ćwiczenia</h1>
                    <p>Pressing wysoki to strategia gry bez piłki polegająca na natychmiastowym ataku przeciwnika bezpośrednio po utracie posiadania lub w strefie jego rozgrywania. Stosowany przez Bayern Monachium, Liverpool i Manchester City.</p>
                    <h2>Czym jest trigger pressingu?</h2>
                    <p>Trigger to konkretna sytuacja na boisku, która sygnalizuje zawodnikom, że czas zaatakować. Najczęstsze triggery:</p>
                    <ul>
                        <li><strong>Długie podanie bramkarza</strong> — zawodnik atakuje w locie</li>
                        <li><strong>Odwrócenie pleców</strong> — środkowy obrońca przyjął tyłem</li>
                        <li><strong>Zły przyjęcie</strong> — piłka oddaliła się od nogi</li>
                        <li><strong>Podanie do strefy pressingowej</strong> — wcześniej ustalony obszar boiska</li>
                    </ul>
                    <h2>Organizacja pressingu 4-3-3</h2>
                    <p>W ustawieniu 4-3-3 pressing wygląda następująco:</p>
                    <p><strong>Linia ataku (3 zawodników):</strong></p>
                    <ul>
                        <li>Środkowy napastnik atakuje CB z piłką</li>
                        <li>Lewe/prawe skrzydło blokuje podanie do bocznego obrońcy</li>
                    </ul>
                    <p><strong>Linia środka (3 zawodników):</strong></p>
                    <ul>
                        <li>Środkowi pilnują podań pomiędzy linii</li>
                        <li>Jeden przesuwa się do pomocy w linii ataku</li>
                    </ul>
                    <h2>3 ćwiczenia do wdrożenia</h2>
                    <h3>Ćwiczenie 1: Rondo 4v2 z triggerem (10 min)</h3>
                    <p>Standardowe rondo, ale przy każdym złym przyjęciu 4 zawodników atakuje natychmiast.</p>
                    <h3>Ćwiczenie 2: Pressing 3v3+GK (15 min)</h3>
                    <p>Gra na pół boiska. Drużyna bez piłki musi odzyskać ją w ciągu 6 sekund.</p>
                    <h3>Ćwiczenie 3: SSG 8v8 z zasadą (20 min)</h3>
                    <p>Punkt tylko wtedy, gdy gol pada w ciągu 8 sekund od odbioru w strefie wysokiej.</p>
                    <p>Gotowy konspekt z tym treningiem znajdziesz w naszym sklepie.</p>
                    """,
                IsFeatured = true,
                IsPublished = true
            },
            new()
            {
                Title = "Testy motoryczne dla juniorów — jak je przeprowadzić i interpretować",
                Excerpt = "Regularne testy motoryczne pozwalają śledzić postępy zawodników i wykrywać deficyty fizyczne. Sprawdź, jak je prawidłowo przeprowadzić i jak interpretować wyniki.",
                ArticleCategoryId = cats["Fizyczność"].Id,
                Icon = "Icons.Material.Filled.DirectionsRun",
                ColorGradient = "linear-gradient(135deg, #8CC800 0%, #1A2030 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h1>Testy motoryczne dla juniorów — jak je przeprowadzić i interpretować</h1>
                    <p>Regularne badania motoryczne to fundament monitoringu rozwoju zawodnika. Pozwalają wykryć deficyty fizyczne, dopasować obciążenia treningowe i śledzić postępy w czasie.</p>
                    <h2>Kiedy testować?</h2>
                    <p>Optymalny harmonogram testów:</p>
                    <ul>
                        <li><strong>Przedsezonowo</strong> — punkt startowy, diagnoza kondycji wyjściowej</li>
                        <li><strong>W połowie sezonu</strong> — kontrola postępów, ewentualna korekta planu</li>
                        <li><strong>Pokonowo</strong> — ocena efektów pracy sezonowej</li>
                    </ul>
                    <p>Unikaj testowania w ciągu 48h po meczu — wyniki będą zafałszowane zmęczeniem.</p>
                    <h2>Kluczowe testy dla kategorii U15</h2>
                    <h3>Sprint 10 i 30 metrów</h3>
                    <p>Mierzy szybkość startową (10 m) i maksymalną (30 m). Potrzeba: tyczki, stoper fotoelektryczny lub aplikacja na smartfon.</p>
                    <p><strong>Normy U15 (chłopcy):</strong></p>
                    <ul>
                        <li>Sprint 10 m: poniżej 1,80 s = bardzo dobry</li>
                        <li>Sprint 30 m: poniżej 4,20 s = bardzo dobry</li>
                    </ul>
                    <h3>Yo-Yo Intermittent Recovery Test Level 1</h3>
                    <p>Ocenia wytrzymałość tlenową specyficzną dla piłki nożnej (przerywany wysiłek). Wynik podawany w metrach.</p>
                    <p><strong>Normy U15:</strong> 1200–1600 m = dobry poziom</p>
                    <h3>Illinois Agility Test</h3>
                    <p>Testuje zwinność i zdolność do zmiany kierunku. Czas mierzony od startu do mety biegu slalomowego.</p>
                    <p><strong>Normy U15:</strong> 15,5–17,0 s = dobry poziom</p>
                    <h2>Jak interpretować wyniki?</h2>
                    <p>Nie patrz na absolutne liczby — śledź <strong>trend</strong>. Zawodnik, który poprawi sprint 30 m o 0,15 s w ciągu semestru, robi rewelacyjne postępy bez względu na poziom wyjściowy.</p>
                    <p>Skorzystaj z naszego arkusza Excel do automatycznego przeliczania percentyli w oparciu o normy polskich akademii.</p>
                    """,
                IsFeatured = false,
                IsPublished = true
            },
            new()
            {
                Title = "Stałe fragmenty gry — dlaczego warto im poświęcić osobny trening?",
                Excerpt = "Rzuty rożne i wolne odpowiadają za niemal 30% goli na najwyższym poziomie. Sprawdź, jak efektywnie wdrożyć schematy SFG w swoim zespole.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.Flag",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #B71C1C 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h1>Stałe fragmenty gry — dlaczego warto im poświęcić osobny trening?</h1>
                    <p>Analiza danych z 5 ostatnich sezonów Premier League pokazuje: ok. 28–32% goli pada po rzutach rożnych, wolnych i wrzutach z autu. Mimo to większość amatorskich drużyn poświęca SFG zaledwie 5 minut przed meczem.</p>
                    <h2>Dlaczego SFG są tak ważne?</h2>
                    <ul>
                        <li><strong>Przewidywalność</strong> — schematy można przećwiczyć dokładnie tak, jak zagrasz w meczu</li>
                        <li><strong>Brak wpływu kondycji</strong> — nawet zmęczona drużyna wykonuje SFG skutecznie</li>
                        <li><strong>Element zaskoczenia</strong> — przeciwnik rzadko ma czas przeanalizować Twoje schematy</li>
                    </ul>
                    <h2>Jak zorganizować trening SFG?</h2>
                    <h3>Blok SFG w mikrocyklu</h3>
                    <p>Zarezerwuj <strong>15–20 minut w MD-1</strong> (dzień przed meczem). Zawodnicy są świeży, skupieni i zapamiętają schematy na mecz.</p>
                    <h3>Zasada: max. 2 schematy na rzut rożny</h3>
                    <p>Zbyt wiele schematów = zamieszanie. Dwa dobrze przećwiczone schematy (np. dalekie dośrodkowanie + krótkie rozegranie) wystarczą.</p>
                    <h3>Defensywa SFG</h3>
                    <p>Nie zapomnij o kryciu obronnym. Zanim zaczniesz pracować nad atakiem, upewnij się, że Twoja obrona ma jasne zasady:</p>
                    <ul>
                        <li>Kto kryje słupek bliższy, kto dalszy?</li>
                        <li>Strefa czy człowiek? (optymalnie: miks)</li>
                        <li>Kto atakuje długą piłkę za murkiem?</li>
                    </ul>
                    <h2>Praktyczny schemat: rzut rożny „Near Post Flick"</h2>
                    <ol>
                        <li>Wykonawca dośrodkowuje na słupek bliższy</li>
                        <li>Zawodnik A (wysoki) zbiega z linii 11 metrów i odchyla głową</li>
                        <li>Zawodnik B dobiegający z tyłu domyka akcję</li>
                    </ol>
                    <p>Gotowy konspekt z 4 schematami rzutu rożnego i 3 rzutami wolnymi znajdziesz w naszym sklepie.</p>
                    """,
                IsFeatured = true,
                IsPublished = true
            },
            new()
            {
                Title = "Obrona strefowa vs. man-to-man: co wybrać dla swojego zespołu?",
                Excerpt = "Każdy system obronny ma swoje zalety i ograniczenia. Dowiedz się, kiedy wybierać obronę strefową, a kiedy krycie indywidualne, i jak łączyć oba podejścia.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.Shield",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #1565C0 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h1>Obrona strefowa vs. man-to-man: co wybrać dla swojego zespołu?</h1>
                    <p>To jedno z fundamentalnych pytań taktycznych w piłce nożnej. Odpowiedź nie jest zero-jedynkowa — współczesna piłka korzysta z obu podejść, łącząc je w zależności od sytuacji.</p>
                    <h2>Obrona strefowa</h2>
                    <p>Każdy zawodnik odpowiada za określony obszar boiska, nie za konkretnego rywala.</p>
                    <p><strong>Zalety:</strong></p>
                    <ul>
                        <li>Lepsza organizacja — kompaktowy blok</li>
                        <li>Mniejsze ryzyko przeciągnięcia zawodnika ze strefy</li>
                        <li>Łatwiejsza do wytrenowania dla juniorów</li>
                    </ul>
                    <p><strong>Wady:</strong></p>
                    <ul>
                        <li>Wrażliwość na ruch między strefami</li>
                        <li>Trudna przy znacznej przewadze fizycznej rywali</li>
                        <li>Wymaga dobrej komunikacji między liniami</li>
                    </ul>
                    <h2>Krycie indywidualne (man-to-man)</h2>
                    <p>Każdy zawodnik śledzi swojego bezpośredniego rywala.</p>
                    <p><strong>Zalety:</strong></p>
                    <ul>
                        <li>Skuteczne przy wyrównanym poziomie fizycznym</li>
                        <li>Eliminuje groźnych graczy (np. zawodnik specjalnie do krycia snajpera)</li>
                        <li>Dobra odpowiedź na zespoły grające pozycyjnie</li>
                    </ul>
                    <p><strong>Wady:</strong></p>
                    <ul>
                        <li>Ryzyko przeciągnięcia bloku</li>
                        <li>Zmęczenie zawodników śledzących dynamicznych skrzydłowych</li>
                        <li>Trudna do utrzymania przy rotacjach rywala</li>
                    </ul>
                    <h2>Hybryda: zonal marking z man-marking w box</h2>
                    <p>Nowoczesna obrona łączy oba systemy:</p>
                    <ul>
                        <li>Poza polem karnym: strefa (kompaktowy blok)</li>
                        <li>W polu karnym przy stałych fragmentach: krycie mieszane lub indywidualne</li>
                    </ul>
                    <p>Wybór systemu zależy od materiału zawodniczego — dopasuj go do swoich piłkarzy, nie odwrotnie.</p>
                    """,
                IsFeatured = false,
                IsPublished = true
            },
            new()
            {
                Title = "5 błędów młodych trenerów — i jak ich unikać",
                Excerpt = "Każdy trener na początku kariery popełnia podobne błędy. Poznaj je z wyprzedzeniem, żeby szybciej rozwijać swój warsztat i zdobywać zaufanie zawodników.",
                ArticleCategoryId = cats["Metodyka"].Id,
                Icon = "Icons.Material.Filled.Psychology",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #4A148C 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h1>5 błędów młodych trenerów — i jak ich unikać</h1>
                    <p>Pierwsze lata w roli trenera to intensywna szkoła. Wiele błędów wynika nie z braku wiedzy taktycznej, ale z braku doświadczenia w zarządzaniu grupą i planowaniu pracy.</p>
                    <h2>1. Zbyt dużo informacji naraz</h2>
                    <p>Nowi trenerzy często chcą pokazać całą swoją wiedzę w jednej jednostce treningowej. Efekt: zawodnicy są zagubieni, nie wiedzą, co jest priorytetem.</p>
                    <p><strong>Jak unikać:</strong> Jedna sesja = jeden temat. Jeśli pracujesz nad pressingiem, nie omawiaj przy okazji obrony strefowej.</p>
                    <h2>2. Zbyt mało czasu z piłką</h2>
                    <p>Długie odprawy, tłumaczenia, przerwy — zawodnicy czekają zamiast ćwiczyć. Norma: zawodnik powinien mieć kontakt z piłką min. 70% czasu treningu.</p>
                    <p><strong>Jak unikać:</strong> Przygotuj ćwiczenia z wyprzedzeniem. Ogranicz demonstrację do 2 minut.</p>
                    <h2>3. Brak indywidualnego feedbacku</h2>
                    <p>Komentarze do całej grupy nie zastępują rozmowy z konkretnym zawodnikiem. Juniorzy potrzebują wiedzieć, co robią dobrze — nie tylko co poprawiać.</p>
                    <p><strong>Jak unikać:</strong> Po każdym treningu powiedz 3–4 zawodnikom coś pozytywnego. Raz na miesiąc: indywidualna rozmowa.</p>
                    <h2>4. Ignorowanie zmęczenia i regeneracji</h2>
                    <p>Trenerzy amatorzy często planują „skoro mamy tylko 3 treningi, to intensywnie". To prosta droga do przetrenowania i kontuzji.</p>
                    <p><strong>Jak unikać:</strong> Po meczu zawsze jeden trening regeneracyjny. Obserwuj sygnały zmęczenia (apatia, błędy techniczne, bóle mięśni).</p>
                    <h2>5. Brak planu na cały sezon</h2>
                    <p>Bez planu makrocyklu trenujesz reaktywnie — robisz to, co akurat trzeba naprawić po ostatnim meczu.</p>
                    <p><strong>Jak unikać:</strong> Przed sezonem zaplanuj 3–4 priorytety taktyczne, które chcesz wdrożyć. Każdy mikrocykl powinien przybliżać Cię do tych celów.</p>
                    <p>Gotowe szablony planowania treningowego znajdziesz w naszym sklepie.</p>
                    """,
                IsFeatured = false,
                IsPublished = true
            }
        };

        foreach (var model in articles)
        {
            var result = await articleService.CreateAsync(model);
            if (!result.IsSuccess)
            {
                logger.LogError("Seeder: nie udało się utworzyć artykułu '{Title}' — {Error}", model.Title, result.ErrorMessage);
                return;
            }
        }

        var additionalArticles = BuildAdditionalArticles(cats);

        var newIds = new List<int>(additionalArticles.Count);
        foreach (var model in additionalArticles)
        {
            var result = await articleService.CreateAsync(model);
            if (!result.IsSuccess)
            {
                logger.LogError("Seeder: nie udało się utworzyć artykułu '{Title}' — {Error}", model.Title, result.ErrorMessage);
                return;
            }

            newIds.Add(result.Value!.Id);
        }

        var rng = new Random(42);
        var rangeStart = new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var dates = Enumerable.Range(0, additionalArticles.Count)
            .Select(_ => rangeStart.AddDays(rng.Next(0, 365)).AddMinutes(rng.Next(0, 1440)))
            .ToArray();

        await using (var patchDb = await factory.CreateDbContextAsync())
        {
            for (var i = 0; i < newIds.Count; i++)
            {
                var date = dates[i];
                await patchDb.Articles
                    .Where(a => a.Id == newIds[i])
                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.PublishedAt, date));
            }
        }

        var mainResult = await articleService.SetMainArticleAsync(newIds[0]);
        if (!mainResult.IsSuccess)
        {
            logger.LogError("Seeder: nie udało się ustawić artykułu głównego — {Error}", mainResult.ErrorMessage);
        }
    }

    private static List<CreateArticleModel> BuildAdditionalArticles(Dictionary<string, ArticleCategory> cats)
    {
        return new List<CreateArticleModel>
        {
            new()
            {
                Title = "Rozgrzewka FIFA 11+ — kompletny protokół prewencyjny",
                Excerpt = "FIFA 11+ to standardowa rozgrzewka prewencyjna stosowana przez kluby na całym świecie. Pokazujemy jej strukturę i jak ją wdrożyć w klubie amatorskim.",
                ArticleCategoryId = cats["Fizyczność"].Id,
                Icon = "Icons.Material.Filled.Healing",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #2E7D32 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Czym jest FIFA 11+?</h2>
                    <p>FIFA 11+ to 20-minutowa rozgrzewka opracowana przez F-MARC, redukująca kontuzje nóg nawet o 30–50%.</p>
                    <h3>Trzy bloki</h3>
                    <ul>
                        <li>Bieg z aktywacją (8 min)</li>
                        <li>Siła, plyometria, równowaga (10 min)</li>
                        <li>Bieg z akceleracją (2 min)</li>
                    </ul>
                    <p>Wprowadź protokół przed każdą jednostką treningową — efekty zauważysz po 8–10 tygodniach.</p>
                    """,
                IsPublished = true,
                IsFeatured = true
            },
            new()
            {
                Title = "Drybling — 3 ćwiczenia, które robi każdy zawodowiec",
                Excerpt = "Krótki zestaw ćwiczeń dryblingu, który możesz wpleść w każdą rozgrzewkę. Dla zawodników w każdym wieku.",
                ArticleCategoryId = cats["Technika"].Id,
                Icon = "Icons.Material.Filled.SportsSoccer",
                ColorGradient = "linear-gradient(135deg, #2E5A00 0%, #4A8B00 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>3 ćwiczenia w 10 minut</h2>
                    <ol>
                        <li><strong>Slalom z piłką</strong> — 8 tyczek, 2 powtórzenia, akcent na zmianę nogi</li>
                        <li><strong>Cruyff turn</strong> — 4 powtórzenia w obie strony</li>
                        <li><strong>Wahadło zewnętrzne / wewnętrzne</strong> — 30 s pracy, 30 s przerwy, 4 serie</li>
                    </ol>
                    <p>Stosuj 2–3 razy w tygodniu. Po miesiącu sprawdź drybling w grze 1v1 — różnica będzie widoczna.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Rondo 4v2 — dlaczego każdy trener powinien je znać",
                Excerpt = "Klasyczne rondo to nie tylko rozgrzewka. To narzędzie, które uczy podania pierwszym kontaktem, gry pod presją i odbioru piłki.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.Group",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #1565C0 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Zasady rondo 4v2</h2>
                    <p>Kwadrat 8×8 m, 4 zawodników na obwodzie, 2 w środku. Po każdym przechwycie środkowi rotują z autorem błędu.</p>
                    <h3>Czego uczy?</h3>
                    <ul>
                        <li>Pierwszy kontakt w kierunku wolnego pola</li>
                        <li>Skanowanie sytuacji przed otrzymaniem piłki</li>
                        <li>Pressing 2v4 z trigger-ami</li>
                    </ul>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Gra w wąskim polu — jak rozwijać kreatywność",
                Excerpt = "Małe gry w ciasnych przestrzeniach to najlepszy sposób na rozwijanie podejmowania decyzji. Sprawdź, jak je organizować.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.SportsSoccer",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #B71C1C 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Format 4v4 na 25×20 m</h2>
                    <p>Zmniejszone pole zmusza zawodników do szybszego myślenia. Każdy kontakt z piłką musi być świadomy.</p>
                    <h3>Wariacje</h3>
                    <ul>
                        <li>Zasada 2 kontaktów</li>
                        <li>Punkt za 3 podania z rzędu przed strzałem</li>
                        <li>Bramki na liniach bocznych zamiast krótkich końcowych</li>
                    </ul>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Skoki plyometryczne — wprowadzenie dla juniorów",
                Excerpt = "Plyometria rozwija siłę eksplozywną, ale wymaga uważnego dawkowania. Pokazujemy bezpieczny start dla zawodników 14–17 lat.",
                ArticleCategoryId = cats["Motoryka"].Id,
                Icon = "Icons.Material.Filled.Bolt",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #4A148C 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Zasady wprowadzania plyometrii</h2>
                    <ul>
                        <li>Faza I: skoki obunóż w miejscu (2 tygodnie)</li>
                        <li>Faza II: skoki na podest 20–30 cm</li>
                        <li>Faza III: skoki jednonóż i z obciążeniem</li>
                    </ul>
                    <p>Maks. 80 kontaktów / sesję, 2× w tygodniu. Zawsze po pełnej rozgrzewce.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Kontrpressing — zasada „6 sekund\"",
                Excerpt = "Kontrpressing to natychmiastowy atak po stracie piłki. Filozofia Klopp i Guardioli, którą można wdrożyć w niższych klasach.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.Bolt",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #1565C0 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Zasada</h2>
                    <p>Po stracie piłki najbliższych 3–4 zawodników atakuje rywala w ciągu 6 sekund. Jeśli się nie uda — wycofują się do bloku.</p>
                    <h3>Trening</h3>
                    <p>Gra 5v5+GK, po stracie liczymy do 6 — jeśli odzyskamy, dostajemy podwójny punkt za bramkę.</p>
                    """,
                IsPublished = true,
                IsFeatured = true
            },
            new()
            {
                Title = "Wzmacnianie głębokich mięśni brzucha — core stability",
                Excerpt = "Stabilność tułowia to fundament każdego ruchu sportowego. 5 ćwiczeń, które warto wpleść w każdy trening.",
                ArticleCategoryId = cats["Fizyczność"].Id,
                Icon = "Icons.Material.Filled.FitnessCenter",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #0D1928 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>5 ćwiczeń core</h2>
                    <ul>
                        <li>Plank przedni — 3×45 s</li>
                        <li>Plank boczny — 3×30 s na stronę</li>
                        <li>Dead bug — 3×10</li>
                        <li>Bird dog — 3×10 na stronę</li>
                        <li>Pallof press z gumą — 3×12 na stronę</li>
                    </ul>
                    <p>10 minut, 3× w tygodniu. Efekty po 6 tygodniach.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Sprint interwałowy 6×30 m — protokół rozwoju szybkości",
                Excerpt = "Klasyczny protokół rozwoju szybkości maksymalnej. Krótki, intensywny, idealny do wdrożenia raz w tygodniu.",
                ArticleCategoryId = cats["Motoryka"].Id,
                Icon = "Icons.Material.Filled.DirectionsRun",
                ColorGradient = "linear-gradient(135deg, #8CC800 0%, #1A2030 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Protokół</h2>
                    <p>6 sprintów 30 m z pełnej rozgrzewki, 3 minuty przerwy między powtórzeniami (pełna regeneracja ATP-PCr).</p>
                    <h3>Warunki</h3>
                    <ul>
                        <li>Po 48h od meczu — zawodnik wypoczęty</li>
                        <li>Pełna intensywność każdego sprintu</li>
                        <li>Mierzony czas — motywacja przez rywalizację</li>
                    </ul>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Rozegranie spod presji — zasady dla obrońców",
                Excerpt = "Wyprowadzenie piłki spod własnej bramki to umiejętność, którą trzeba świadomie trenować. Pokazujemy najważniejsze zasady.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.Shield",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #2E7D32 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Zasady rozegrania</h2>
                    <ul>
                        <li>Bramkarz jako 11. zawodnik — szerokość pola</li>
                        <li>Trójkąt podaniowy zawsze dostępny (CB-FB-DM)</li>
                        <li>Pierwszy kontakt CB skierowany w stronę wolnego skrzydła</li>
                    </ul>
                    <p>Trenuj w grze 6+GK vs 4 z punktem za przejście linii środkowej trzymając piłkę.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Komunikacja w obronie — krótkie hasła, które działają",
                Excerpt = "Dobra obrona to przede wszystkim mówiąca obrona. Lista 8 haseł, których powinien używać każdy obrońca.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.RecordVoiceOver",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #4A148C 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>8 haseł obrońcy</h2>
                    <ul>
                        <li><strong>„Mam!"</strong> — biorę pojedynek</li>
                        <li><strong>„Krok!"</strong> — linia obrony do przodu</li>
                        <li><strong>„Stop!"</strong> — linia stoi w miejscu</li>
                        <li><strong>„Wąsko!"</strong> — kompaktujemy się centralnie</li>
                        <li><strong>„Zostaw!"</strong> — niech rywal poda</li>
                        <li><strong>„Zwrot!"</strong> — rywal odwrócony</li>
                        <li><strong>„Spalony!"</strong> — pułapka ofsajdowa</li>
                        <li><strong>„Drugi!"</strong> — krycie kolegi</li>
                    </ul>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Trening bramkarza — odbicia i refleks",
                Excerpt = "Bramkarz potrzebuje innego treningu niż pole. Pokazujemy 4 stacje, które rozwiną refleks i pewność interwencji.",
                ArticleCategoryId = cats["Technika"].Id,
                Icon = "Icons.Material.Filled.SportsKabaddi",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #B71C1C 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>4 stacje treningu bramkarza</h2>
                    <ol>
                        <li>Reakcja z piłką tenisową od ściany</li>
                        <li>Strzały z 11 m z różnych kątów (10 powtórzeń)</li>
                        <li>Wyjście do dośrodkowania (5 powtórzeń z autu)</li>
                        <li>Sytuacje 1v1 — atakujący wbiega w pole</li>
                    </ol>
                    <p>Łącznie 30 minut po wspólnej rozgrzewce z drużyną.</p>
                    """,
                IsPublished = true,
                IsFeatured = true
            },
            new()
            {
                Title = "Dieta dnia meczowego — co jeść 3 godziny przed?",
                Excerpt = "Posiłek przedmeczowy może decydować o energii w drugiej połowie. Sprawdź sprawdzone zalecenia żywieniowe.",
                ArticleCategoryId = cats["Fizyczność"].Id,
                Icon = "Icons.Material.Filled.LocalDining",
                ColorGradient = "linear-gradient(135deg, #1A3A1A 0%, #2E7D32 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>3 godziny przed meczem</h2>
                    <ul>
                        <li>Węglowodany złożone (makaron, ryż) — 1,5 g/kg masy</li>
                        <li>Białko chude (kurczak, indyk) — 20–30 g</li>
                        <li>Mało tłuszczu i błonnika — wolniejsze trawienie</li>
                    </ul>
                    <p>30 min przed meczem: banan + 200 ml wody. Unikaj słodkich napojów na 60 min przed pierwszym gwizdkiem.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Plan przedsezonowy — 6 tygodni przygotowania",
                Excerpt = "Dobre przygotowanie przedsezonowe to fundament pierwszych miesięcy ligi. Schemat 6 tygodni z podziałem na bloki.",
                ArticleCategoryId = cats["Planowanie"].Id,
                Icon = "Icons.Material.Filled.Schedule",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #1565C0 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Bloki 6 tygodni</h2>
                    <ol>
                        <li><strong>Tydzień 1–2:</strong> baza tlenowa + technika indywidualna</li>
                        <li><strong>Tydzień 3–4:</strong> intensywność + organizacja taktyczna</li>
                        <li><strong>Tydzień 5–6:</strong> sparingi + dopracowanie SFG</li>
                    </ol>
                    <p>Pierwszy oficjalny mecz powinien wypaść w 7. tygodniu — zawodnicy są wówczas w optymalnej formie.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Rotacje w 4-3-3 — jak budować przewagę liczebną",
                Excerpt = "Rotacje to sposób, w jaki nowoczesne drużyny tworzą wolnego zawodnika w fazie posiadania. Zobacz typowe schematy.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.SportsSoccer",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #2E7D32 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Typowe rotacje 4-3-3</h2>
                    <ul>
                        <li><strong>FB ↔ winger</strong> — boczny obrońca w środek, skrzydłowy szeroko</li>
                        <li><strong>DM cofa się między CB</strong> — budujemy 3-2-5</li>
                        <li><strong>Number 8 między linie</strong> — szukanie podania pomiędzy</li>
                    </ul>
                    <p>Wprowadź jedną rotację na trening, dopracuj automatyzm, a potem dodaj kolejną.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Zasada szczegółowości — periodyzacja taktyczna w pigułce",
                Excerpt = "Każda jednostka treningowa ma swój priorytet taktyczny. Wyjaśniamy zasadę szczegółowości i jej praktyczne zastosowanie.",
                ArticleCategoryId = cats["Metodyka"].Id,
                Icon = "Icons.Material.Filled.Psychology",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #4A148C 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Trzy poziomy szczegółowości</h2>
                    <ol>
                        <li><strong>Makro:</strong> cała drużyna — np. organizacja pressingu</li>
                        <li><strong>Mezo:</strong> grupa zawodników — np. linia obrony</li>
                        <li><strong>Mikro:</strong> jednostka — np. indywidualne pojedynki</li>
                    </ol>
                    <p>Każdy trening powinien zaczynać się od mikro, kończyć na makro — od indywidualnej techniki do gry zespołowej.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Mobilność stawów biodrowych — 6 ćwiczeń dla piłkarza",
                Excerpt = "Sztywne biodra to częsty problem zawodników po 25. roku życia. Rutynowe ćwiczenia mobilności poprawiają zakres ruchu i zmniejszają ryzyko kontuzji.",
                ArticleCategoryId = cats["Motoryka"].Id,
                Icon = "Icons.Material.Filled.SelfImprovement",
                ColorGradient = "linear-gradient(135deg, #2E5A00 0%, #4A8B00 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>6 ćwiczeń mobilności bioder</h2>
                    <ul>
                        <li>90/90 hip switch — 10 powtórzeń</li>
                        <li>Cossack squat — 8 na stronę</li>
                        <li>World's greatest stretch — 6 na stronę</li>
                        <li>Frog stretch — 60 s</li>
                        <li>Hip airplane — 8 na stronę</li>
                        <li>Pigeon pose — 60 s na stronę</li>
                    </ul>
                    <p>10 minut, 4× w tygodniu — przed treningiem lub w dniu wolnym.</p>
                    """,
                IsPublished = true,
                IsFeatured = true
            },
            new()
            {
                Title = "Ataki pozycyjne — jak rozbijać niski blok",
                Excerpt = "Zespół ustawiony nisko to wyzwanie nawet dla dużych klubów. Sprawdź zasady gry pozycyjnej, które pomagają znaleźć rozwiązanie.",
                ArticleCategoryId = cats["Taktyka"].Id,
                Icon = "Icons.Material.Filled.SportsSoccer",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #1565C0 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Trzy zasady gry pozycyjnej</h2>
                    <ol>
                        <li>Szerokość — pełne pokrycie linii bocznych</li>
                        <li>Głębokość — minimum 3 linie pomiędzy ostatnim obrońcą a napastnikiem</li>
                        <li>Czas — szybkie odwracanie gry z boku na bok</li>
                    </ol>
                    <p>Trenuj w grze 8v8 z bramkami umieszczonymi na słupach bocznych — wymusza to szerokość ataku.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Praca z dziećmi U-8 — zasada zabawy",
                Excerpt = "Trening dzieci to przede wszystkim zabawa. Pokazujemy, jak ubrać poważne treści w grę i utrzymać uwagę grupy 6–8 lat.",
                ArticleCategoryId = cats["Metodyka"].Id,
                Icon = "Icons.Material.Filled.School",
                ColorGradient = "linear-gradient(135deg, #8CC800 0%, #1A2030 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>3 zasady pracy z U-8</h2>
                    <ul>
                        <li>Każde ćwiczenie ma narrację (np. „uciekamy przed piratami")</li>
                        <li>Nigdy więcej niż 3 minuty wyjaśnień</li>
                        <li>Każde dziecko ma piłkę przez min. 50% czasu</li>
                    </ul>
                    <p>Stosuj zabawy bieżne, berki, mini-mecze 3v3 na małych boiskach.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Analiza meczu — 5 rzeczy, które warto notować",
                Excerpt = "Notatki z meczu to baza Twojego rozwoju jako trenera. Lista 5 rzeczy, których nie powinno zabraknąć w obserwacji.",
                ArticleCategoryId = cats["Metodyka"].Id,
                Icon = "Icons.Material.Filled.Analytics",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #0D1928 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>Co notować w meczu</h2>
                    <ol>
                        <li>Posiadanie — strefy gry własnej i rywala</li>
                        <li>Akcje bramkowe — sposób ich zbudowania</li>
                        <li>Stałe fragmenty — własne i przeciwnika</li>
                        <li>Pojedynki indywidualne — kto wygrywa, kto przegrywa</li>
                        <li>Kondycja — kiedy spada intensywność</li>
                    </ol>
                    <p>Po meczu uzupełnij notatki w ciągu 24h — pamięć szybko zaciera szczegóły.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            },
            new()
            {
                Title = "Trening regeneracyjny po meczu — co i jak?",
                Excerpt = "Dzień po meczu to klucz do utrzymania formy w długim sezonie. Pokazujemy strukturę 30-minutowej sesji regeneracyjnej.",
                ArticleCategoryId = cats["Fizyczność"].Id,
                Icon = "Icons.Material.Filled.Healing",
                ColorGradient = "linear-gradient(135deg, #1A2030 0%, #2E7D32 100%)",
                CoverImageUrl = ArticleCoverImage,
                Content = """
                    <h2>30 minut regeneracji</h2>
                    <ol>
                        <li><strong>Spokojny bieg / rower</strong> — 10 min, tętno 120–130</li>
                        <li><strong>Dynamiczne stretching</strong> — 10 min</li>
                        <li><strong>Foam rolling</strong> — 10 min, każda grupa mięśniowa</li>
                    </ol>
                    <p>Bez piłki, bez intensywności. Cel: drenaż limfatyczny i przywrócenie zakresów ruchu.</p>
                    """,
                IsPublished = true,
                IsFeatured = false
            }
        };
    }
}
