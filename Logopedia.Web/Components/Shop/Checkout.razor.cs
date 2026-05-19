using System.Security.Claims;
using Logopedia.Core.Common;
using Logopedia.Infrastructure.Services;
using Logopedia.Infrastructure.Services.Payments;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace Logopedia.Web.Components.Shop;

public partial class Checkout : ComponentBase
{
    [Inject] private ICartService CartService { get; set; } = default!;
    [Inject] private IOrderService OrderService { get; set; } = default!;
    [Inject] private IPaymentService PaymentService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = default!;

    protected List<CartItem> Items { get; set; } = [];
    protected decimal Total { get; set; }
    protected bool IsProcessing { get; set; }
    protected string? ErrorMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var result = await CartService.GetItemsAsync();
        if (result.IsSuccess && result.Value is not null)
        {
            Items = result.Value;
            Total = CartService.GetTotal(Items);
        }
    }

    protected async Task OnPayClick()
    {
        if (IsProcessing || Items.Count == 0) return;

        IsProcessing = true;
        ErrorMessage = null;

        try
        {
            var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;
            if (user.Identity?.IsAuthenticated != true)
            {
                ErrorMessage = "Musisz być zalogowany, aby dokończyć płatność.";
                return;
            }

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var email = user.FindFirstValue(ClaimTypes.Email) ?? user.Identity?.Name ?? string.Empty;

            if (string.IsNullOrWhiteSpace(userId))
            {
                ErrorMessage = "Nie udało się ustalić tożsamości użytkownika.";
                return;
            }

            var orderResult = await OrderService.CreateFromCartAsync(userId);
            if (orderResult.IsFailure || orderResult.Value is null)
            {
                ErrorMessage = orderResult.ErrorMessage ?? "Nie udało się utworzyć zamówienia.";
                return;
            }

            var order = orderResult.Value;
            var paymentRequest = new PaymentRequest(
                OrderId: order.Id.ToString(),
                Amount: Total,
                Currency: "PLN",
                BuyerEmail: email,
                Description: $"Zamówienie #{order.Id} — Logopedia",
                ContinueUrl: $"/zamowienie/{order.Id}");

            var initiation = await PaymentService.InitiateAsync(paymentRequest);
            if (initiation.IsFailure || initiation.Value is null)
            {
                ErrorMessage = initiation.ErrorMessage ?? "Nie udało się zainicjować płatności.";
                return;
            }

            await OrderService.SetExternalPaymentIdAsync(order.Id, initiation.Value.ExternalPaymentId);

            Navigation.NavigateTo(initiation.Value.RedirectUri, forceLoad: true);
        }
        finally
        {
            IsProcessing = false;
        }
    }
}
