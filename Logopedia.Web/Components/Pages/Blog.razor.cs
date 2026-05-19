using System.Globalization;
using System.Text.RegularExpressions;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Markdig;
using Microsoft.AspNetCore.Components;

namespace Logopedia.Web.Components.Pages;

public partial class Blog : ComponentBase
{
    [Inject] private IArticleService ArticleService { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "page")]
    public int CurrentPage { get; set; } = 1;

    private const int PageSize = 10;
    private const int LatestThumbCount = 6;
    private const int FetchSize = 50;

    protected static readonly CultureInfo PlCulture = new("pl-PL");

    protected List<Article>? Articles { get; private set; }
    protected int TotalPages { get; private set; }
    protected Article? MainArticle { get; private set; }
    protected List<Article> Featured { get; private set; } = new();
    protected List<Article> LatestWithThumbs { get; private set; } = new();
    protected List<Article> ArchiveArticles { get; private set; } = new();

    protected override async Task OnInitializedAsync()
    {
        if (CurrentPage < 1) CurrentPage = 1;

        MainArticle = await ArticleService.GetMainAsync();
        Featured = await ArticleService.GetFeaturedAsync(4);

        var (allPublished, totalCount) = await ArticleService.GetPublishedAsync(1, FetchSize);

        var nonFeatured = allPublished
            .Where(a => !a.IsMain && !a.IsFeatured)
            .OrderByDescending(x => x.PublishedAt)
            .ToList();

        LatestWithThumbs = nonFeatured.Take(LatestThumbCount).ToList();

        var archiveSource = nonFeatured.Skip(LatestThumbCount).ToList();
        var mainCount = MainArticle is null ? 0 : 1;
        var archiveTotal = Math.Max(0, totalCount - mainCount - Featured.Count - LatestThumbCount);
        TotalPages = (int)Math.Ceiling((double)archiveTotal / PageSize);

        ArchiveArticles = archiveSource
            .OrderByDescending(x => x.PublishedAt)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        Articles = nonFeatured;
    }

    protected string GetExcerpt(string content)
    {
        var html = Markdown.ToHtml(content);
        var plain = Regex.Replace(html, "<[^>]*>", string.Empty);
        plain = System.Net.WebUtility.HtmlDecode(plain).Trim();
        return plain.Length <= 200 ? plain : plain[..200].TrimEnd() + "…";
    }

    protected string? GetThumbnailUrl(Article article) =>
        string.IsNullOrEmpty(article.CoverImageUrl) ? null : article.CoverImageUrl;
}
