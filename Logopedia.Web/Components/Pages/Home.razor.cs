using System.Globalization;
using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Logopedia.Web.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private IArticleService ArticleService { get; set; } = default!;

    protected record ServiceCard(string Title, string Description, string Icon, string Url);
    protected record BlogCard(string? ImageUrl, string Title, string Excerpt, string Date, string Slug, bool IsHighlighted);

    private static readonly CultureInfo PlCulture = new("pl-PL");

    protected List<BlogCard> BlogPosts { get; set; } = [];

    protected static readonly List<ServiceCard> Services =
    [
        new("Testy motoryczne", "Profesjonalna ocena formy zawodników i raport indywidualny.",
            Icons.Material.Filled.Speed, "/uslugi/testy-motoryczne"),
        new("Konspekty na zamówienie", "Cykle treningowe szyte na miarę pod cel Twojego zespołu.",
            Icons.Material.Filled.MenuBook, "/uslugi/konspekty"),
        new("Obozy i pokazy na żywo", "Pokazowe zajęcia z naszymi trenerami w Twoim klubie.",
            Icons.Material.Filled.Stadium, "/uslugi/obozy"),
        new("Szkolenia dla trenerów", "Warsztaty online i stacjonarne z metodyki nauczania.",
            Icons.Material.Filled.School, "/uslugi/szkolenia"),
    ];

    protected override async Task OnInitializedAsync()
    {
        var articles = await ArticleService.GetLatestAsync(3);
        BlogPosts = articles
            .Select((a, i) => new BlogCard(
                ImageUrl: string.IsNullOrEmpty(a.CoverImageUrl) ? null : a.CoverImageUrl,
                Title: a.Title,
                Excerpt: a.Excerpt ?? "",
                Date: a.PublishedAt.ToString("d MMMM yyyy", PlCulture),
                Slug: a.Slug,
                IsHighlighted: i == 0
            ))
            .ToList();
    }
}
