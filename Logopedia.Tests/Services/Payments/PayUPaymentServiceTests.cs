using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Logopedia.Core.Common;
using Logopedia.Infrastructure.Services.Payments;

namespace Logopedia.Tests.Services.Payments;

public class PayUPaymentServiceTests
{
    private static PaymentRequest ValidRequest(string orderId = "order-123", decimal amount = 99.99m) =>
        new(orderId, amount, "PLN", "buyer@example.com", "Konspekt treningowy", "https://example.com/continue");

    private static PayUPaymentService CreateSut(QueueHandler handler, PayUOptions? options = null)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://secure.snd.payu.com") };
        var opts = Options.Create(options ?? new PayUOptions
        {
            BaseUrl = "https://secure.snd.payu.com",
            ClientId = "test-client",
            ClientSecret = "test-secret",
            MerchantPosId = "12345",
            SecondKey = "second-key",
            NotifyUrl = "https://example.com/api/payment/notify",
            ContinueUrl = "https://example.com/zamowienie"
        });
        return new PayUPaymentService(http, opts, new HttpContextAccessor(), NullLogger<PayUPaymentService>.Instance);
    }

    // --- InitiateAsync ---

    [Fact]
    public async Task InitiateAsync_ReturnsRedirectUri_OnSuccessfulPayUResponse()
    {
        using var handler = new QueueHandler();
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new { access_token = "tok", token_type = "bearer", expires_in = 43199, grant_type = "client_credentials" }));
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new
        {
            status = new { statusCode = "SUCCESS", statusDesc = (string?)null },
            redirectUri = "https://secure.snd.payu.com/pay/?orderId=ABC123",
            orderId = "ABC123",
            extOrderId = "order-123"
        }));

        var sut = CreateSut(handler);
        var result = await sut.InitiateAsync(ValidRequest());

        Assert.True(result.IsSuccess);
        Assert.Equal("ABC123", result.Value!.ExternalPaymentId);
        Assert.Equal("https://secure.snd.payu.com/pay/?orderId=ABC123", result.Value.RedirectUri);
    }

    [Fact]
    public async Task InitiateAsync_ReturnsFailure_WhenPayUReturnsErrorStatus()
    {
        using var handler = new QueueHandler();
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new { access_token = "tok", token_type = "bearer", expires_in = 43199, grant_type = "client_credentials" }));
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new
        {
            status = new { statusCode = "ERROR_VALUE_INVALID", statusDesc = "Invalid currency code" },
            redirectUri = "",
            orderId = "",
            extOrderId = "order-123"
        }));

        var sut = CreateSut(handler);
        var result = await sut.InitiateAsync(ValidRequest());

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task InitiateAsync_ReturnsFailure_WhenTokenRequestFails()
    {
        using var handler = new QueueHandler();
        handler.Enqueue(new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var sut = CreateSut(handler);
        var result = await sut.InitiateAsync(ValidRequest());

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task InitiateAsync_ReturnsValidationFailure_WhenAmountIsZero()
    {
        using var handler = new QueueHandler();
        var sut = CreateSut(handler);

        var result = await sut.InitiateAsync(ValidRequest(amount: 0));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains(result.ValidationErrors!, e => e.Field == "Amount");
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task InitiateAsync_ReturnsValidationFailure_WhenOrderIdEmpty()
    {
        using var handler = new QueueHandler();
        var sut = CreateSut(handler);

        var result = await sut.InitiateAsync(ValidRequest(orderId: ""));

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task InitiateAsync_ConvertsPlnToGrosze()
    {
        using var handler = new QueueHandler();
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new { access_token = "tok", token_type = "bearer", expires_in = 43199, grant_type = "client_credentials" }));
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new
        {
            status = new { statusCode = "SUCCESS", statusDesc = (string?)null },
            redirectUri = "https://x/",
            orderId = "ABC",
            extOrderId = "order-123"
        }));

        var sut = CreateSut(handler);
        await sut.InitiateAsync(ValidRequest(amount: 49.99m));

        // Second call is the order creation
        var orderRequestBody = handler.SentBodies[1];
        using var doc = JsonDocument.Parse(orderRequestBody);
        var totalAmount = doc.RootElement.GetProperty("totalAmount").GetInt32();

        Assert.Equal(4999, totalAmount);
    }

    [Fact]
    public async Task InitiateAsync_UsesRequestContinueUrl_WhenAbsolute()
    {
        using var handler = new QueueHandler();
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new { access_token = "tok", token_type = "bearer", expires_in = 43199, grant_type = "client_credentials" }));
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new
        {
            status = new { statusCode = "SUCCESS", statusDesc = (string?)null },
            redirectUri = "https://x/",
            orderId = "ABC",
            extOrderId = "order-123"
        }));

        var sut = CreateSut(handler);
        var request = new PaymentRequest("order-123", 49.99m, "PLN", "buyer@example.com", "desc", ContinueUrl: "https://shop.example.com/zamowienie/42");
        await sut.InitiateAsync(request);

        using var doc = JsonDocument.Parse(handler.SentBodies[1]);
        Assert.Equal("https://shop.example.com/zamowienie/42", doc.RootElement.GetProperty("continueUrl").GetString());
    }

    [Fact]
    public async Task InitiateAsync_PrefixesRelativeContinueUrl_WithHttpContextScheme()
    {
        using var handler = new QueueHandler();
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new { access_token = "tok", token_type = "bearer", expires_in = 43199, grant_type = "client_credentials" }));
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new
        {
            status = new { statusCode = "SUCCESS", statusDesc = (string?)null },
            redirectUri = "https://x/",
            orderId = "ABC",
            extOrderId = "order-123"
        }));

        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { Request = { Scheme = "http", Host = new HostString("localhost", 5085) } }
        };
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://secure.snd.payu.com") };
        var opts = Options.Create(new PayUOptions { BaseUrl = "https://secure.snd.payu.com", ClientId = "c", ClientSecret = "s", MerchantPosId = "1", SecondKey = "k", ContinueUrl = "" });
        var sut = new PayUPaymentService(http, opts, accessor, NullLogger<PayUPaymentService>.Instance);

        var request = new PaymentRequest("order-123", 49.99m, "PLN", "buyer@example.com", "desc", ContinueUrl: "/zamowienie/42");
        await sut.InitiateAsync(request);

        using var doc = JsonDocument.Parse(handler.SentBodies[1]);
        Assert.Equal("http://localhost:5085/zamowienie/42", doc.RootElement.GetProperty("continueUrl").GetString());
    }

    [Fact]
    public async Task InitiateAsync_TokenRequest_UsesFormUrlEncoded()
    {
        using var handler = new QueueHandler();
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new { access_token = "tok", token_type = "bearer", expires_in = 43199, grant_type = "client_credentials" }));
        handler.Enqueue(JsonResponse(HttpStatusCode.OK, new
        {
            status = new { statusCode = "SUCCESS", statusDesc = (string?)null },
            redirectUri = "https://x/",
            orderId = "ABC",
            extOrderId = "order-123"
        }));

        var sut = CreateSut(handler);
        await sut.InitiateAsync(ValidRequest());

        Assert.Contains("grant_type=client_credentials", handler.SentBodies[0]);
        Assert.Contains("client_id=test-client", handler.SentBodies[0]);
        Assert.Contains("client_secret=test-secret", handler.SentBodies[0]);
    }

    // --- VerifyNotificationAsync ---

    [Fact]
    public async Task VerifyNotificationAsync_MapsCompleted()
    {
        using var handler = new QueueHandler();
        var sut = CreateSut(handler);

        var result = await sut.VerifyNotificationAsync("ABC123", "COMPLETED");

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentNotificationStatus.Completed, result.Value!.Status);
        Assert.Equal("ABC123", result.Value.ExternalPaymentId);
    }

    [Theory]
    [InlineData("CANCELED")]
    [InlineData("CANCELLED")]
    [InlineData("REJECTED")]
    public async Task VerifyNotificationAsync_MapsCanceledVariantsToCancelled(string status)
    {
        using var handler = new QueueHandler();
        var sut = CreateSut(handler);

        var result = await sut.VerifyNotificationAsync("ABC123", status);

        Assert.True(result.IsSuccess);
        Assert.Equal(PaymentNotificationStatus.Cancelled, result.Value!.Status);
    }

    [Theory]
    [InlineData("WAITING_FOR_CONFIRMATION")]
    [InlineData("PENDING")]
    [InlineData("NEW")]
    public async Task VerifyNotificationAsync_FailsOnIntermediateStatus(string status)
    {
        using var handler = new QueueHandler();
        var sut = CreateSut(handler);

        var result = await sut.VerifyNotificationAsync("ABC123", status);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task VerifyNotificationAsync_FailsOnUnknownStatus()
    {
        using var handler = new QueueHandler();
        var sut = CreateSut(handler);

        var result = await sut.VerifyNotificationAsync("ABC123", "MYSTERY");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task VerifyNotificationAsync_FailsOnEmptyExternalId()
    {
        using var handler = new QueueHandler();
        var sut = CreateSut(handler);

        var result = await sut.VerifyNotificationAsync("", "COMPLETED");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
    }

    // --- helpers ---

    private static HttpResponseMessage JsonResponse(HttpStatusCode status, object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private sealed class QueueHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new();
        public List<string> SentBodies { get; } = new();
        public int Calls { get; private set; }

        public void Enqueue(HttpResponseMessage response) => _responses.Enqueue(response);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            SentBodies.Add(body);

            if (_responses.Count == 0)
                throw new InvalidOperationException("No queued response for HTTP call");

            return _responses.Dequeue();
        }
    }
}
