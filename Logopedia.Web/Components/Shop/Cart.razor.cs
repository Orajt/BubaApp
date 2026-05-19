using Logopedia.Core.Common;
using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Components;

namespace Logopedia.Web.Components.Shop;

public partial class Cart : ComponentBase
{
    [Inject] private ICartService CartService { get; set; } = default!;

    protected List<CartItem> Items { get; set; } = [];
    protected decimal Total { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var result = await CartService.GetItemsAsync();
        if (result.IsSuccess && result.Value is not null)
        {
            Items = result.Value;
            Total = CartService.GetTotal(Items);
        }
    }
}
