using System.Globalization;
using Logopedia.Core.Common;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Markdig;
using Microsoft.AspNetCore.Components;

namespace Logopedia.Web.Components.Pages;

public partial class ProductDetail : ComponentBase
{
    [Inject] private IProductService ProductService { get; set; } = default!;

    [Parameter] public int Id { get; set; }

    protected static readonly CultureInfo PlCulture = new("pl-PL");

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    protected Product? Product { get; private set; }
    protected string HtmlContent { get; private set; } = string.Empty;
    protected bool NotFound { get; private set; }
    protected List<Product> RelatedProducts { get; private set; } = new();

    protected override async Task OnInitializedAsync()
    {
        var result = await ProductService.GetByIdAsync(Id);
        if (!result.IsSuccess || result.Value is null || !result.Value.IsActive)
        {
            NotFound = true;
            return;
        }

        Product = result.Value;
        HtmlContent = Markdown.ToHtml(Product.Content, Pipeline);

        var related = await ProductService.GetByCategoryAsync(Product.CategoryId);
        RelatedProducts = related
            .Where(p => p.Id != Product.Id && p.IsActive)
            .Take(4)
            .ToList();
    }

    protected string FileFormat =>
        Path.GetExtension(Product?.FilePath ?? string.Empty)
            .TrimStart('.')
            .ToUpperInvariant() is { Length: > 0 } ext ? ext : "PDF";

    protected static string ResolveIcon(string icon) => IconCodeHelper.Resolve(icon);
}
