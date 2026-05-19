using System.Globalization;
using Logopedia.Core.Common;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Components;

namespace Logopedia.Web.Components.Pages;

public partial class Products : ComponentBase
{
    [Inject] private IProductService ProductService { get; set; } = default!;
    [Inject] private ICategoryService CategoryService { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "page")]
    public int CurrentPage { get; set; } = 1;

    [SupplyParameterFromQuery(Name = "category")]
    public int? CategoryId { get; set; }

    private const int PageSize = 12;

    protected static readonly CultureInfo PlCulture = new("pl-PL");

    protected List<Product>? Items { get; private set; }
    protected List<ProductCategory> Categories { get; private set; } = [];
    protected ProductCategory? ActiveCategory { get; private set; }
    protected int TotalPages { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        if (CurrentPage < 1) CurrentPage = 1;

        Categories = await CategoryService.GetAllAsync();

        if (CategoryId.HasValue)
        {
            ActiveCategory = Categories.FirstOrDefault(c => c.Id == CategoryId.Value);
            Items = await ProductService.GetByCategoryAsync(CategoryId.Value);
            TotalPages = 1;
            CurrentPage = 1;
        }
        else
        {
            var result = await ProductService.GetPagedAsync(CurrentPage, PageSize, isActive: true);
            Items = result.Value ?? [];
            TotalPages = result.TotalPages;
        }
    }

    protected string CurrentReturnUrl => CategoryId is null
        ? (CurrentPage > 1 ? $"/oferta?page={CurrentPage}" : "/oferta")
        : $"/oferta?category={CategoryId}";

    protected static string ResolveIcon(string icon) => IconCodeHelper.Resolve(icon);

    protected static string ResultsLabel(int count) => count switch
    {
        1 => "produkt",
        >= 2 and <= 4 => "produkty",
        _ => "produktów"
    };
}
