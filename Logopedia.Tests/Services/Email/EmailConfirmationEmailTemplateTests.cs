using System.Net;
using Logopedia.Core.Data.Entities;
using Logopedia.Infrastructure.Services.Email;
using Logopedia.Infrastructure.Services.Email.Templates;

namespace Logopedia.Tests.Services.Email;

public sealed class EmailConfirmationEmailTemplateTests
{
    private static readonly EmailInlineAttachment Logo =
        new("logo-nextstep", "image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47 });

    [Fact]
    public void Build_ReturnsCorrectSubject()
    {
        var msg = EmailConfirmationEmailTemplate.Build("test@test.pl", "https://example.com/confirm", Logo);

        Assert.Equal("Potwierdź swój adres e-mail", msg.Subject);
    }

    [Fact]
    public void Build_ReturnsCorrectType()
    {
        const string toAddress = "test@test.pl";

        var msg = EmailConfirmationEmailTemplate.Build(toAddress, "https://example.com/confirm", Logo);

        Assert.Equal(EmailType.EmailConfirmation, msg.Type);
        Assert.Null(msg.RelatedOrderId);
        Assert.Equal(toAddress, msg.To);
    }

    [Fact]
    public void Build_HtmlBodyContainsConfirmationLink()
    {
        var link = "https://example.com/confirm?userId=abc123&code=xyz";

        var msg = EmailConfirmationEmailTemplate.Build("test@test.pl", link, Logo);

        Assert.Contains($"href=\"{WebUtility.HtmlEncode(link)}\"", msg.HtmlBody);
    }

    [Fact]
    public void Build_EncodesLinkContainingHtmlChars()
    {
        var link = "https://example.com/confirm?a=1&b=<value>";

        var msg = EmailConfirmationEmailTemplate.Build("test@test.pl", link, Logo);

        Assert.Contains("&amp;", msg.HtmlBody);
        Assert.Contains("&lt;", msg.HtmlBody);
        Assert.DoesNotContain("<value>", msg.HtmlBody);
    }

    [Fact]
    public void Build_HtmlBodyUsesBrandColors()
    {
        var msg = EmailConfirmationEmailTemplate.Build("test@test.pl", "https://example.com/confirm", Logo);

        Assert.Contains("#1A2030", msg.HtmlBody);
        Assert.Contains("#8CC800", msg.HtmlBody);
    }
}
