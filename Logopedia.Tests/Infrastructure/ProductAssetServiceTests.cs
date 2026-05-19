using Logopedia.Core.Common;
using Logopedia.Infrastructure;
using Microsoft.AspNetCore.Components.Forms;
using Moq;

namespace Logopedia.Tests.Infrastructure;

public class ProductAssetServiceTests : IDisposable
{
    private readonly string _basePath;

    public ProductAssetServiceTests()
    {
        _basePath = Path.Combine(Path.GetTempPath(), $"ds-product-base-{Guid.NewGuid()}");
        Directory.CreateDirectory(_basePath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_basePath))
            Directory.Delete(_basePath, recursive: true);
    }

    private ProductAssetService CreateService(
        Mock<IFileUploadService>? uploadMock = null,
        Mock<IImageResizeService>? resizeMock = null)
    {
        uploadMock ??= new Mock<IFileUploadService>();
        resizeMock ??= new Mock<IImageResizeService>();
        var resolverMock = new Mock<IProductFilePathResolver>();
        resolverMock.Setup(r => r.AbsoluteBasePath).Returns(_basePath);
        return new ProductAssetService(uploadMock.Object, resizeMock.Object, resolverMock.Object);
    }

    private static Mock<IBrowserFile> ImageMock(string name = "photo.jpg")
    {
        var m = new Mock<IBrowserFile>();
        m.Setup(f => f.Name).Returns(name);
        m.Setup(f => f.Size).Returns(100);
        m.Setup(f => f.ContentType).Returns("image/jpeg");
        m.Setup(f => f.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Returns(new MemoryStream([1, 2, 3]));
        return m;
    }

    private string CreateBaseFile(params string[] segments)
    {
        var path = Path.Combine([_basePath, .. segments]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "dummy");
        return path;
    }

    [Fact]
    public async Task SaveCoverAsync_creates_products_id_cover()
    {
        var uploadMock = new Mock<IFileUploadService>();
        uploadMock
            .Setup(s => s.UploadImageAsync(It.IsAny<IBrowserFile>(), "products/7", "cover.jpg"))
            .ReturnsAsync(Result<string>.Success("/products/7/cover.jpg"));

        var result = await CreateService(uploadMock).SaveCoverAsync(7, ImageMock("photo.jpg").Object);

        Assert.True(result.IsSuccess);
        Assert.Equal("/products/7/cover.jpg", result.Value);
        uploadMock.Verify(s => s.UploadImageAsync(It.IsAny<IBrowserFile>(), "products/7", "cover.jpg"), Times.Once);
    }

    [Fact]
    public async Task SaveProductFileAsync_creates_products_id_file_with_extension()
    {
        var uploadMock = new Mock<IFileUploadService>();
        uploadMock
            .Setup(s => s.UploadFileAsync(It.IsAny<IBrowserFile>(), "products/42", "file.pdf"))
            .ReturnsAsync(Result<string>.Success("/products/42/file.pdf"));

        var fileMock = new Mock<IBrowserFile>();
        fileMock.Setup(f => f.Name).Returns("training.pdf");
        fileMock.Setup(f => f.Size).Returns(100);
        fileMock.Setup(f => f.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Returns(new MemoryStream([1, 2, 3]));

        var result = await CreateService(uploadMock).SaveProductFileAsync(42, fileMock.Object);

        Assert.True(result.IsSuccess);
        Assert.Equal("/products/42/file.pdf", result.Value);
        uploadMock.Verify(s => s.UploadFileAsync(It.IsAny<IBrowserFile>(), "products/42", "file.pdf"), Times.Once);
    }

    [Fact]
    public async Task ArchiveProductFileAsync_renames_in_place_under_base_path()
    {
        var existing = CreateBaseFile(WwwrootPaths.ProductsRoot, "42", "file.pdf");

        var result = await CreateService().ArchiveProductFileAsync(42, "/products/42/file.pdf");

        Assert.True(result.IsSuccess);
        Assert.False(File.Exists(existing));
        var archived = Directory.GetFiles(Path.GetDirectoryName(existing)!, "file_archived_*.pdf");
        Assert.Single(archived);
        Assert.StartsWith(Path.GetFullPath(_basePath), archived[0]);
    }

    [Fact]
    public async Task DeleteProductFolderAsync_removes_base_folder()
    {
        var baseFolderPath = Path.Combine(_basePath, WwwrootPaths.ProductsRoot, "42");
        Directory.CreateDirectory(baseFolderPath);
        File.WriteAllText(Path.Combine(baseFolderPath, "file.pdf"), "dummy");

        var result = await CreateService().DeleteProductFolderAsync(42);

        Assert.True(result.IsSuccess);
        Assert.False(Directory.Exists(baseFolderPath));
    }

    [Fact]
    public async Task SaveProductFileAsync_ArchivesPreviousFileInBasePath()
    {
        var previous = CreateBaseFile(WwwrootPaths.ProductsRoot, "99", "file.pdf");

        var uploadMock = new Mock<IFileUploadService>();
        uploadMock
            .Setup(s => s.UploadFileAsync(It.IsAny<IBrowserFile>(), "products/99", "file.pdf"))
            .ReturnsAsync(Result<string>.Success("/products/99/file.pdf"));

        var newFile = new Mock<IBrowserFile>();
        newFile.Setup(f => f.Name).Returns("new-training.pdf");
        newFile.Setup(f => f.Size).Returns(100);
        newFile.Setup(f => f.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Returns(new MemoryStream([1, 2, 3]));

        var result = await CreateService(uploadMock).SaveProductFileAsync(99, newFile.Object);

        Assert.True(result.IsSuccess);
        Assert.False(File.Exists(previous));
        var archived = Directory.GetFiles(Path.GetDirectoryName(previous)!, "file_archived_*.pdf");
        Assert.Single(archived);
        Assert.StartsWith(Path.GetFullPath(_basePath), archived[0]);
        uploadMock.Verify(s => s.UploadFileAsync(It.IsAny<IBrowserFile>(), "products/99", "file.pdf"), Times.Once);
    }
}
