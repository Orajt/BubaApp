using System.Globalization;
using System.Text.RegularExpressions;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace Logopedia.Web.Components.Pages;

public partial class ArticleDetail : ComponentBase
{
    [Inject] private IArticleService ArticleService { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthState { get; set; } = default!;

    [Parameter] public string Slug { get; set; } = string.Empty;

    protected static readonly CultureInfo PlCulture = new("pl-PL");

    protected Article? Article { get; private set; }
    protected string MetaDescription { get; private set; } = string.Empty;
    protected bool NotFound { get; private set; }
    protected bool IsPreviewMode { get; private set; }
    protected List<Article> RelatedArticles { get; private set; } = [];

    protected override async Task OnInitializedAsync()
    {
        var isAdmin = (await AuthState).User.IsInRole("Admin");

        Article = await ArticleService.GetBySlugAsync(Slug, includeUnpublished: isAdmin);
        if (Article is null)
        {
            NotFound = true;
            return;
        }

        IsPreviewMode = isAdmin && !Article.IsPublished;

        MetaDescription = !string.IsNullOrWhiteSpace(Article.Excerpt)
            ? Article.Excerpt!
            : BuildExcerpt(Article.Content, 160);

        if (!IsPreviewMode)
            await ArticleService.IncrementViewCountAsync(Article.Id);

        RelatedArticles = await ArticleService.GetRelatedAsync(Article.Id, Article.ArticleCategoryId);
    }

    private static string BuildExcerpt(string html, int maxLength)
    {
        var plain = Regex.Replace(html, "<[^>]*>", string.Empty);
        plain = System.Net.WebUtility.HtmlDecode(plain).Trim();
        plain = Regex.Replace(plain, @"\s+", " ");
        return plain.Length <= maxLength ? plain : plain[..maxLength].TrimEnd() + "…";
    }
}
