using Logopedia.Infrastructure.Services.Email;

namespace Logopedia.Tests.Helpers;

public sealed class FakeEmailAssetProvider : IEmailAssetProvider
{
    public EmailInlineAttachment Logo { get; set; } =
        new("logo-nextstep", "image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47 });

    public EmailInlineAttachment GetLogo() => Logo;
}
