using NextStep.Core.Common;
using NextStep.Infrastructure.Services;
using Microsoft.AspNetCore.Components;

namespace NextStep.Web.Components.Shop;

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
