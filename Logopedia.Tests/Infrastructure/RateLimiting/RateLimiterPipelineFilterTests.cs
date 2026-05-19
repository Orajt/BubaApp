using Logopedia.Infrastructure.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace Logopedia.Tests.Infrastructure.RateLimiting;

public sealed class RateLimiterPipelineFilterTests
{
    private static bool IsBypassed(string path)
        => RateLimiterPipelineFilter.IsBypassed(new PathString(path));

    [Theory]
    [InlineData("/_content/Foo/bar.js")]
    [InlineData("/_framework/blazor.web.js")]
    [InlineData("/_blazor")]
    [InlineData("/_blazor/negotiate")]
    [InlineData("/app.css")]
    [InlineData("/favicon.png")]
    [InlineData("/mainpage/MainPageMainImage.png")]
    [InlineData("/seed-items/chiellini-hq.webp")]
    [InlineData("/images/foo.jpg")]
    [InlineData("/uploads/some-pdf.pdf")]
    public void IsBypassed_ReturnsTrue_ForStaticAssetPaths(string path)
    {
        Assert.True(IsBypassed(path), $"Expected {path} to be bypassed");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/oferta")]
    [InlineData("/oferta/jakas-nazwa")]
    [InlineData("/kontakt")]
    [InlineData("/Account/Login")]
    [InlineData("/Account/Register")]
    [InlineData("/api/payment/notify")]
    [InlineData("/admin")]
    [InlineData("/blog/jakis-artykul")]
    public void IsBypassed_ReturnsFalse_ForApplicationRoutes(string path)
    {
        Assert.False(IsBypassed(path), $"Expected {path} to be rate-limited");
    }

    [Fact]
    public void IsBypassed_ReturnsFalse_ForEmptyPath()
    {
        Assert.False(IsBypassed(string.Empty));
    }
}
