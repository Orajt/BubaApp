using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Logopedia.Web.Components.Shop;

public partial class OrderConfirmation : ComponentBase
{
    [Inject] private IOrderService OrderService { get; set; } = default!;
    [Inject] private IFileDeliveryService FileDeliveryService { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;

    [Parameter] public int Id { get; set; }

    protected Order? Order { get; set; }
    protected bool NotFound { get; set; }
    protected decimal Total { get; set; }
    protected List<FileAccessToken> Tokens { get; set; } = [];

    protected override async Task OnInitializedAsync()
    {
        var result = await OrderService.GetByIdAsync(Id);
        if (result.IsFailure || result.Value is null)
        {
            NotFound = true;
            return;
        }

        Order = result.Value;
        Total = Order.OrderItems.Sum(oi => oi.UnitPrice * oi.Quantity);

        if (Order.Status == OrderStatus.Completed)
        {
            var tokensResult = await FileDeliveryService.GetTokensForOrderAsync(Id);
            if (tokensResult.IsSuccess && tokensResult.Value is not null)
            {
                Tokens = tokensResult.Value;
            }
        }
    }

    protected async Task OpenEmailDialogAsync()
    {
        var parameters = new DialogParameters<MockEmailDialog>
        {
            { x => x.Order, Order! },
            { x => x.ProductTokens, Tokens }
        };

        var options = new DialogOptions
        {
            CloseButton = true,
            MaxWidth = MaxWidth.Small,
            FullWidth = true
        };

        await DialogService.ShowAsync<MockEmailDialog>("Podgląd e-maila", parameters, options);
    }

    protected string StatusLabel() => Order?.Status switch
    {
        OrderStatus.Pending => "Oczekujące",
        OrderStatus.Completed => "Zakończone",
        OrderStatus.Cancelled => "Anulowane",
        _ => "Nieznane"
    };

    protected string StatusIcon() => Order?.Status switch
    {
        OrderStatus.Completed => Icons.Material.Filled.CheckCircle,
        OrderStatus.Cancelled => Icons.Material.Filled.Cancel,
        _ => Icons.Material.Filled.HourglassTop
    };

    protected string StatusClass() => Order?.Status switch
    {
        OrderStatus.Completed => "is-completed",
        OrderStatus.Cancelled => "is-cancelled",
        _ => "is-pending"
    };
}
