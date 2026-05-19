using Logopedia.Tests.Helpers;
using Logopedia.Infrastructure.Controllers;
using Logopedia.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Logopedia.Tests.Controllers;

public class ImageControllerTests : IDisposable
{
    private readonly TempWebRoot _webRoot = new();
    private readonly string _basePath;
    private readonly ImageController _controller;

    public ImageControllerTests()
    {
        _basePath = Path.Combine(Path.GetTempPath(), $"ds-test-base-{Guid.NewGuid()}");
        Directory.CreateDirectory(_basePath);

        var resolver = new ProductFilePathResolver(_webRoot, TestFileStorageOptions.ForTempRoot(_basePath));
        _controller = new ImageController(resolver)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    public void Dispose()
    {
        _webRoot.Dispose();
        if (Directory.Exists(_basePath))
            Directory.Delete(_basePath, recursive: true);
    }

    private string CreateBaseFile(string relativePath, byte[]? content = null)
    {
        var fullPath = Path.Combine(_basePath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllBytes(fullPath, content ?? [0x89, 0x50, 0x4E, 0x47]);
        return fullPath;
    }

    [Fact]
    public void Articles_ExistingFile_Returns200WithImagePngContentType()
    {
        CreateBaseFile("articles/123/cover.png");

        var result = _controller.Articles("123/cover.png");

        var fileResult = Assert.IsType<PhysicalFileResult>(result);
        Assert.Equal("image/png", fileResult.ContentType);
        Assert.True(fileResult.EnableRangeProcessing);
    }

    [Fact]
    public void Products_ExistingFile_Returns200WithImageJpegContentType()
    {
        CreateBaseFile("products/45/cover.jpg");

        var result = _controller.Products("45/cover.jpg");

        var fileResult = Assert.IsType<PhysicalFileResult>(result);
        Assert.Equal("image/jpeg", fileResult.ContentType);
    }

    [Fact]
    public void Articles_MissingFile_Returns404()
    {
        var result = _controller.Articles("999/nope.png");

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void Articles_PathTraversal_Returns400()
    {
        var result = _controller.Articles("../../etc/passwd");

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public void Products_PathTraversal_Returns400()
    {
        var result = _controller.Products("../../etc/passwd");

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public void Articles_UnknownExtension_Returns200WithOctetStream()
    {
        CreateBaseFile("articles/77/file.bin");

        var result = _controller.Articles("77/file.bin");

        var fileResult = Assert.IsType<PhysicalFileResult>(result);
        Assert.Equal("application/octet-stream", fileResult.ContentType);
    }
}
