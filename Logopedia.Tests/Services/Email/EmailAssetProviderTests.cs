using Logopedia.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Hosting;
using Moq;

namespace Logopedia.Tests.Services.Email;

public class EmailAssetProviderTests : IDisposable
{
    private readonly string _tempRoot;

    public EmailAssetProviderTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"emailassets-{Guid.NewGuid()}");
        Directory.CreateDirectory(Path.Combine(_tempRoot, "images"));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
        catch
        {
        }
    }

    private static IWebHostEnvironment CreateEnv(string webRootPath)
    {
        var env = new Mock<IWebHostEnvironment>();
        env.SetupGet(e => e.WebRootPath).Returns(webRootPath);
        return env.Object;
    }

    [Fact]
    public void GetLogo_returns_attachment_with_expected_metadata()
    {
        var expected = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x01, 0x02, 0x03 };
        File.WriteAllBytes(Path.Combine(_tempRoot, "images", "logo-nextstep.png"), expected);
        var provider = new EmailAssetProvider(CreateEnv(_tempRoot));

        var logo = provider.GetLogo();

        Assert.Equal("logo-nextstep", logo.ContentId);
        Assert.Equal("image/png", logo.MimeType);
        Assert.Equal(expected, logo.Data);
    }

    [Fact]
    public void GetLogo_caches_bytes_between_calls()
    {
        File.WriteAllBytes(
            Path.Combine(_tempRoot, "images", "logo-nextstep.png"),
            new byte[] { 0x89, 0x50, 0x4E, 0x47 });
        var provider = new EmailAssetProvider(CreateEnv(_tempRoot));

        var first = provider.GetLogo();
        var second = provider.GetLogo();

        Assert.Same(first, second);
        Assert.Same(first.Data, second.Data);
    }

    [Fact]
    public void GetLogo_throws_when_file_missing()
    {
        var provider = new EmailAssetProvider(CreateEnv(_tempRoot));

        Assert.Throws<FileNotFoundException>(() => provider.GetLogo());
    }
}
