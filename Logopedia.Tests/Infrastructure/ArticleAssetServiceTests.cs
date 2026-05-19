using Logopedia.Tests.Helpers;
using Logopedia.Core.Common;
using Logopedia.Infrastructure;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;
using Moq;

namespace Logopedia.Tests.Infrastructure;

public class ArticleAssetServiceTests : IDisposable
{
    private readonly TempWebRoot _webRoot = new();

    public void Dispose() => _webRoot.Dispose();

    private ArticleAssetService CreateService(
        Mock<IFileUploadService>? uploadMock = null,
        Mock<IImageResizeService>? resizeMock = null,
        Mock<ILogger<ArticleAssetService>> loggerMock = null!)
    {
        uploadMock ??= new Mock<IFileUploadService>();
        resizeMock ??= new Mock<IImageResizeService>();
        loggerMock ??= new();
        var resolverMock = new Mock<IProductFilePathResolver>();
        resolverMock.Setup(r => r.AbsoluteBasePath).Returns(_webRoot.WebRootPath);
        return new ArticleAssetService(uploadMock.Object, resizeMock.Object, resolverMock.Object, loggerMock.Object);
    }

    private static Mock<IBrowserFile> FileMock(string name = "photo.jpg")
    {
        var m = new Mock<IBrowserFile>();
        m.Setup(f => f.Name).Returns(name);
        m.Setup(f => f.Size).Returns(100);
        m.Setup(f => f.ContentType).Returns("image/jpeg");
        m.Setup(f => f.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .Returns(new MemoryStream([1, 2, 3]));
        return m;
    }

    private string CreateFile(params string[] segments)
    {
        var path = Path.Combine([_webRoot.WebRootPath, .. segments]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "dummy");
        return path;
    }

    [Fact]
    public async Task SaveCoverAsync_creates_articles_id_cover_with_correct_extension()
    {
        var uploadMock = new Mock<IFileUploadService>();
        uploadMock
            .Setup(s => s.UploadImageAsync(It.IsAny<IBrowserFile>(), "articles/42", "cover.jpg"))
            .ReturnsAsync(Result<string>.Success("/articles/42/cover.jpg"));

        var result = await CreateService(uploadMock).SaveCoverAsync(42, FileMock("photo.jpg").Object);

        Assert.True(result.IsSuccess);
        Assert.Equal("/articles/42/cover.jpg", result.Value);
        uploadMock.Verify(s => s.UploadImageAsync(It.IsAny<IBrowserFile>(), "articles/42", "cover.jpg"), Times.Once);
    }

    [Fact]
    public async Task SaveCoverAsync_when_cover_exists_archives_old_first()
    {
        var existingCover = CreateFile(WwwrootPaths.ArticlesRoot, "42", "cover.jpg");

        var uploadMock = new Mock<IFileUploadService>();
        uploadMock
            .Setup(s => s.UploadImageAsync(It.IsAny<IBrowserFile>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Result<string>.Success("/articles/42/cover.jpg"));

        var result = await CreateService(uploadMock).SaveCoverAsync(42, FileMock("photo.jpg").Object);

        Assert.True(result.IsSuccess);
        Assert.False(File.Exists(existingCover));
        var archived = Directory.GetFiles(Path.GetDirectoryName(existingCover)!, "cover_archived_*.jpg");
        Assert.Single(archived);
    }

    [Fact]
    public async Task ArchiveCoverAsync_renames_in_place_keeps_extension()
    {
        var cover = CreateFile(WwwrootPaths.ArticlesRoot, "42", "cover.jpg");

        var result = await CreateService().ArchiveCoverAsync(42, "/articles/42/cover.jpg");

        Assert.True(result.IsSuccess);
        Assert.False(File.Exists(cover));
        var archived = Directory.GetFiles(Path.GetDirectoryName(cover)!, "cover_archived_*.jpg");
        Assert.Single(archived);
    }

    [Fact]
    public async Task SaveDraftInlineAsync_writes_to_drafts_session_folder()
    {
        var sessionId = Guid.NewGuid();
        var expectedSubfolder = $"articles/{WwwrootPaths.DraftsFolder}/{sessionId}/{WwwrootPaths.InlineSubfolder}";

        var uploadMock = new Mock<IFileUploadService>();
        uploadMock
            .Setup(s => s.UploadImageAsync(
                It.IsAny<IBrowserFile>(),
                expectedSubfolder,
                It.IsAny<string>()))
            .ReturnsAsync(Result<string>.Success($"/{expectedSubfolder}/img.png"));

        var result = await CreateService(uploadMock).SaveDraftInlineAsync(sessionId, FileMock("photo.png").Object);

        Assert.True(result.IsSuccess);
        uploadMock.Verify(s => s.UploadImageAsync(It.IsAny<IBrowserFile>(), expectedSubfolder, It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task PromoteDraftInlineAsync_moves_files_and_rewrites_html()
    {
        var sessionId = Guid.NewGuid();
        var fileName = "abc.png";
        CreateFile(WwwrootPaths.ArticlesRoot, WwwrootPaths.DraftsFolder, sessionId.ToString(), WwwrootPaths.InlineSubfolder, fileName);

        var html = $"<img src=\"/articles/_drafts/{sessionId}/inline/{fileName}\">";

        var result = await CreateService().PromoteDraftInlineAsync(sessionId, 42, html);

        Assert.True(result.IsSuccess);
        var destPath = Path.Combine(_webRoot.WebRootPath, WwwrootPaths.ArticlesRoot, "42", WwwrootPaths.InlineSubfolder, fileName);
        Assert.True(File.Exists(destPath));
        Assert.Contains("/articles/42/inline/", result.Value);
        Assert.DoesNotContain($"_drafts/{sessionId}", result.Value);
    }

    [Fact]
    public async Task DeleteArticleFolderAsync_removes_recursive()
    {
        var folderPath = Path.Combine(_webRoot.WebRootPath, WwwrootPaths.ArticlesRoot, "42");
        Directory.CreateDirectory(folderPath);
        File.WriteAllText(Path.Combine(folderPath, "cover.jpg"), "dummy");

        var result = await CreateService().DeleteArticleFolderAsync(42);

        Assert.True(result.IsSuccess);
        Assert.False(Directory.Exists(folderPath));
    }

    [Fact]
    public async Task DeleteArticleFolderAsync_when_folder_missing_returns_success()
    {
        var result = await CreateService().DeleteArticleFolderAsync(999);

        Assert.True(result.IsSuccess);
    }
}
