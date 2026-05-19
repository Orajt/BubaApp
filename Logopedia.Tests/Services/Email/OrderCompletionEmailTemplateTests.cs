using Logopedia.Core.Data;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services.Email;
using Logopedia.Infrastructure.Services.Email.Templates;

namespace Logopedia.Tests.Services.Email;

public sealed class OrderCompletionEmailTemplateTests
{
    private static readonly EmailInlineAttachment Logo =
        new("logo-nextstep", "image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47 });

    private static Order BuildOrder(string? email = "buyer@test.pl") => new()
    {
        Id = 1,
        UserId = "user-1",
        Status = OrderStatus.Completed,
        CreatedAt = DateTime.UtcNow,
        User = new ApplicationUser { Id = "user-1", Email = email, UserName = "buyer" }
    };

    private static FileAccessToken BuildToken(Guid token, string productName) => new()
    {
        Id = Guid.NewGuid(),
        Token = token,
        ExpiresAt = DateTime.UtcNow.AddDays(1),
        OrderItem = new OrderItem
        {
            Product = new Product { Name = productName }
        }
    };

    [Fact]
    public void Build_IncludesProductNamesAndDownloadLinks()
    {
        var token1 = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
        var token2 = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
        var order = BuildOrder();
        var tokens = new List<FileAccessToken>
        {
            BuildToken(token1, "KonspektA"),
            BuildToken(token2, "KonspektB")
        };

        var msg = OrderCompletionEmailTemplate.Build(order, tokens, "http://localhost:5085", Logo);

        Assert.Contains("KonspektA", msg.HtmlBody);
        Assert.Contains("KonspektB", msg.HtmlBody);
        Assert.Contains($"http://localhost:5085/download/{token1}", msg.HtmlBody);
        Assert.Contains($"http://localhost:5085/download/{token2}", msg.HtmlBody);
    }

    [Fact]
    public void Build_SetsRecipientFromOrderUserEmail()
    {
        var order = BuildOrder("buyer@test.pl");

        var msg = OrderCompletionEmailTemplate.Build(order, [], "http://localhost:5085", Logo);

        Assert.Equal("buyer@test.pl", msg.To);
    }

    [Fact]
    public void Build_HtmlEncodesProductName()
    {
        var order = BuildOrder();
        var tokens = new List<FileAccessToken>
        {
            BuildToken(Guid.NewGuid(), "<script>alert(1)</script>")
        };

        var msg = OrderCompletionEmailTemplate.Build(order, tokens, "http://localhost:5085", Logo);

        Assert.DoesNotContain("<script>", msg.HtmlBody);
        Assert.Contains("&lt;script&gt;", msg.HtmlBody);
    }

    [Fact]
    public void Build_WhenNoTokens_ShowsEmptyState()
    {
        var order = BuildOrder();

        var msg = OrderCompletionEmailTemplate.Build(order, [], "http://localhost:5085", Logo);

        Assert.Contains("Brak dostępnych linków do pobrania", msg.HtmlBody);
    }

    [Fact]
    public void Build_ThrowsWhenUserEmailMissing()
    {
        var order = BuildOrder(email: null);

        Assert.Throws<InvalidOperationException>(
            () => OrderCompletionEmailTemplate.Build(order, [], "http://localhost:5085", Logo));
    }
}
