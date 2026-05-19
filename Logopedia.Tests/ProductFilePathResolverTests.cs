using Logopedia.Tests.Helpers;
using Logopedia.Core.Common;
using Logopedia.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Moq;

namespace Logopedia.Tests;

public class ProductFilePathResolverTests : IDisposable
{
    private readonly string _webRoot;
    private readonly string _basePath;
    private readonly string _contentRoot;
    private readonly Mock<IWebHostEnvironment> _env;
    private readonly ProductFilePathResolver _resolver;

    public ProductFilePathResolverTests()
    {
        _webRoot = Path.Combine(Path.GetTempPath(), $"ds-resolver-web-{Guid.NewGuid()}");
        _basePath = Path.Combine(Path.GetTempPath(), $"ds-resolver-base-{Guid.NewGuid()}");
        _contentRoot = Path.Combine(Path.GetTempPath(), $"ds-resolver-content-{Guid.NewGuid()}");
        Directory.CreateDirectory(_webRoot);
        Directory.CreateDirectory(_basePath);
        Directory.CreateDirectory(_contentRoot);

        _env = new Mock<IWebHostEnvironment>();
        _env.Setup(e => e.WebRootPath).Returns(_webRoot);
        _env.Setup(e => e.ContentRootPath).Returns(_contentRoot);

        _resolver = new ProductFilePathResolver(_env.Object, TestFileStorageOptions.ForTempRoot(_basePath));
    }

    public void Dispose()
    {
        TryDelete(_webRoot);
        TryDelete(_basePath);
        TryDelete(_contentRoot);
    }

    private static void TryDelete(string dir)
    {
        if (Directory.Exists(dir))
            Directory.Delete(dir, recursive: true);
    }

    [Fact]
    public void Resolve_ProductsPath_ReturnsPathUnderBasePath()
    {
        var result = _resolver.Resolve("/products/abc.pdf");

        Assert.True(result.IsSuccess);
        Assert.StartsWith(Path.GetFullPath(_basePath), result.Value);
        Assert.EndsWith(Path.Combine("products", "abc.pdf"), result.Value);
    }

    [Fact]
    public void Resolve_ProductsPath_WithoutLeadingSlash_ReturnsSamePath()
    {
        var withSlash = _resolver.Resolve("/products/abc.pdf");
        var withoutSlash = _resolver.Resolve("products/abc.pdf");

        Assert.True(withoutSlash.IsSuccess);
        Assert.Equal(withSlash.Value, withoutSlash.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/")]
    public void Resolve_NullEmptyWhitespace_ReturnsValidationFailure(string? input)
    {
        var result = _resolver.Resolve(input);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Equal("Brak ścieżki pliku", result.ErrorMessage);
    }

    [Fact]
    public void Resolve_ProductsTraversal_ReturnsValidationFailure()
    {
        var result = _resolver.Resolve("/products/../../../etc/passwd");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public void Resolve_SeedItemsTraversal_ReturnsValidationFailure()
    {
        var result = _resolver.Resolve("/seed-items/../../../etc/passwd");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public void Resolve_DoesNotRequireFileToExist()
    {
        var result = _resolver.Resolve("/products/missing.pdf");

        Assert.True(result.IsSuccess);
        Assert.False(File.Exists(result.Value!));
    }

    [Fact]
    public void Resolve_allows_articles_path()
    {
        var result = _resolver.Resolve("/articles/42/cover.jpg");

        Assert.True(result.IsSuccess);
        Assert.StartsWith(Path.GetFullPath(_basePath), result.Value);
        Assert.EndsWith(Path.Combine("articles", "42", "cover.jpg"), result.Value);
    }

    [Fact]
    public void Resolve_ProductsPath_WithId_ReturnsPathUnderBasePath()
    {
        var result = _resolver.Resolve("/products/7/file.pdf");

        Assert.True(result.IsSuccess);
        Assert.StartsWith(Path.GetFullPath(_basePath), result.Value);
        Assert.EndsWith(Path.Combine("products", "7", "file.pdf"), result.Value);
    }

    [Fact]
    public void Resolve_SeedItemsPath_ReturnsPathUnderWebRoot()
    {
        var result = _resolver.Resolve("/seed-items/cat-hq.jpg");

        Assert.True(result.IsSuccess);
        Assert.StartsWith(Path.GetFullPath(_webRoot), result.Value);
        Assert.EndsWith(Path.Combine("seed-items", "cat-hq.jpg"), result.Value);
    }

    [Fact]
    public void Resolve_SeedItemsCaseInsensitive_RoutesToWebRoot()
    {
        var result = _resolver.Resolve("/SEED-ITEMS/DoPobrania.pdf");

        Assert.True(result.IsSuccess);
        Assert.StartsWith(Path.GetFullPath(_webRoot), result.Value);
    }

    [Fact]
    public void Resolve_RelativeBasePath_ResolvedAgainstContentRoot()
    {
        var resolver = new ProductFilePathResolver(_env.Object, TestFileStorageOptions.ForTempRoot("AppData/files"));

        var result = resolver.Resolve("/products/7/file.pdf");

        Assert.True(result.IsSuccess);
        var expectedRoot = Path.GetFullPath(Path.Combine(_contentRoot, "AppData", "files"));
        Assert.StartsWith(expectedRoot, result.Value);
        Assert.EndsWith(Path.Combine("products", "7", "file.pdf"), result.Value);
    }

    [Fact]
    public void Resolve_ArticlesTraversal_ReturnsValidationFailure()
    {
        var result = _resolver.Resolve("/articles/../../etc/passwd");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public void Resolve_ArticlesCaseInsensitive_RoutesToBasePath()
    {
        var result = _resolver.Resolve("/ARTICLES/123/cover.jpg");

        Assert.True(result.IsSuccess);
        Assert.StartsWith(Path.GetFullPath(_basePath), result.Value);
    }

    [Fact]
    public void Resolve_blocks_thumbnails_root()
    {
        var result = _resolver.Resolve("/thumbnails/cat_400x225.webp");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }

    [Fact]
    public void Resolve_blocks_random_path()
    {
        var result = _resolver.Resolve("/uploads/foo.txt");

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
    }
}
