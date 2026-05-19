using Logopedia.Core.Common;
using Logopedia.Infrastructure.Services.Payments;

namespace Logopedia.Tests;

public class MockPaymentServiceTests
{
    private static MockPaymentService CreateSut() => new();

    private static PaymentRequest ValidRequest(string orderId = "order-123", decimal amount = 99.99m) =>
        new(orderId, amount, "PLN", "buyer@example.com", "Konspekt treningowy", "https://example.com/continue");

    // --- InitiateAsync ---

    [Fact]
    public async Task InitiateAsync_ValidRequest_ReturnsSuccessWithMockPrefix()
    {
        var sut = CreateSut();
        var result = await sut.InitiateAsync(ValidRequest());
        Assert.True(result.IsSuccess);
        Assert.StartsWith("MOCK-", result.Value!.ExternalPaymentId);
    }

    [Fact]
    public async Task InitiateAsync_ValidRequest_RedirectUriContainsOrderIdAndPaymentId()
    {
        var sut = CreateSut();
        var request = ValidRequest("order-42");
        var result = await sut.InitiateAsync(request);
        Assert.True(result.IsSuccess);
        Assert.Contains("/payment/mock-confirm/order-42", result.Value!.RedirectUri);
        Assert.Contains(result.Value.ExternalPaymentId, result.Value.RedirectUri);
    }

    [Fact]
    public async Task InitiateAsync_EmptyOrderId_ReturnsValidationFailure()
    {
        var sut = CreateSut();
        var result = await sut.InitiateAsync(ValidRequest(orderId: ""));
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "OrderId");
    }

    [Fact]
    public async Task InitiateAsync_WhitespaceOrderId_ReturnsValidationFailure()
    {
        var sut = CreateSut();
        var result = await sut.InitiateAsync(ValidRequest(orderId: "   "));
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task InitiateAsync_ZeroAmount_ReturnsValidationFailure()
    {
        var sut = CreateSut();
        var result = await sut.InitiateAsync(ValidRequest(amount: 0));
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "Amount");
    }

    [Fact]
    public async Task InitiateAsync_NegativeAmount_ReturnsValidationFailure()
    {
        var sut = CreateSut();
        var result = await sut.InitiateAsync(ValidRequest(amount: -1));
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public async Task InitiateAsync_BothInvalid_ReturnsTwoValidationErrors()
    {
        var sut = CreateSut();
        var result = await sut.InitiateAsync(ValidRequest(orderId: "", amount: 0));
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal(2, result.ValidationErrors!.Count);
    }

    [Fact]
    public async Task InitiateAsync_EachCallGeneratesUniqueExternalPaymentId()
    {
        var sut = CreateSut();
        var r1 = await sut.InitiateAsync(ValidRequest());
        var r2 = await sut.InitiateAsync(ValidRequest());
        Assert.NotEqual(r1.Value!.ExternalPaymentId, r2.Value!.ExternalPaymentId);
    }

    // --- VerifyNotificationAsync ---

    [Fact]
    public async Task VerifyNotificationAsync_CompletedStatus_ReturnsCompleted()
    {
        var sut = CreateSut();
        var result = await sut.VerifyNotificationAsync("MOCK-abc", "COMPLETED");
        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentNotificationStatus.Completed, result.Value!.Status);
        Assert.Equal("MOCK-abc", result.Value.ExternalPaymentId);
    }

    [Fact]
    public async Task VerifyNotificationAsync_CancelledStatus_ReturnsCancelled()
    {
        var sut = CreateSut();
        var result = await sut.VerifyNotificationAsync("MOCK-abc", "CANCELLED");
        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentNotificationStatus.Cancelled, result.Value!.Status);
    }

    [Fact]
    public async Task VerifyNotificationAsync_InvalidPrefix_ReturnsUnauthorized()
    {
        var sut = CreateSut();
        var result = await sut.VerifyNotificationAsync("PAYU-abc", "COMPLETED");
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
    }

    [Fact]
    public async Task VerifyNotificationAsync_EmptyExternalId_ReturnsUnauthorized()
    {
        var sut = CreateSut();
        var result = await sut.VerifyNotificationAsync("", "COMPLETED");
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
    }

    [Fact]
    public async Task VerifyNotificationAsync_UnknownStatus_ReturnsConflict()
    {
        var sut = CreateSut();
        var result = await sut.VerifyNotificationAsync("MOCK-abc", "PENDING");
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }
}
